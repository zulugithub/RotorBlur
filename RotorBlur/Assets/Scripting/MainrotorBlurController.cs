using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HoverHere.RotorBlur
{
    [DisallowMultipleComponent]
    public class MainrotorBlurController : MonoBehaviour
    {
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int DepthTexId = Shader.PropertyToID("_DepthTex");
        private static readonly int SampleMatrixId = Shader.PropertyToID("_ProjectionMatrix_times_WorldToCameraMatrix_times_ObjectToWorld");
        private static readonly int SampleMatrixInvId = Shader.PropertyToID("_ProjectionMatrix_times_WorldToCameraMatrix_times_ObjectToWorld_inverse");
        private static readonly int SpreadingId = Shader.PropertyToID("_spreading");
        private static readonly int SigmaId = Shader.PropertyToID("_sigma");
        private static readonly int TexScaleId = Shader.PropertyToID("_texScale");

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int SurfaceId = Shader.PropertyToID("_Surface");
        private static readonly int BlendId = Shader.PropertyToID("_Blend");
        private static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
        private static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
        private static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");

        [Header("Hierarchy Lookup")]
        [SerializeField] private Transform helicoptersAvailable;
        [SerializeField] private string helicopterName = "Logo600SE_V3";
        [SerializeField] private string blurRootName = "Mainrotor_Blur";
        [SerializeField] private bool logFoundObjects = true;

        [Header("Mainrotor_Blur Child Names")]
        [SerializeField] private string bladeName = "Mainrotor_Blade";
        [SerializeField] private string bladeBoundName = "Mainrotor_Blade_Bound";
        [SerializeField] private string hubName = "Mainrotor_Hub";
        [SerializeField] private string hubBoundName = "Mainrotor_Hub_Bound";

        [Header("Bound Blur Material (Mat_RotorBlur)")]
        [Tooltip("Material using Custom/Bound_Hub_RotationBlurShader_URP (e.g. Mat_RotorBlur).")]
        [SerializeField] private Material boundBlurMaterial;
        [SerializeField] private int bladeBoundSortingOrder = 0;
        [SerializeField] private int hubBoundSortingOrder = 1;

        [Header("Layers & RenderTexture Sizes")]
        [SerializeField] private string captureLayerName = "RotorCapture";
        [Min(16)] [SerializeField] private int bladeTextureSize = 512;
        [Min(16)] [SerializeField] private int hubTextureSize = 256;
        [SerializeField] private RenderTextureFormat colorRTFormat = RenderTextureFormat.ARGBHalf;
        [SerializeField] private bool renderDepth = true;
        [SerializeField] private bool controlClipping = true;
        [SerializeField] private float clippingDivisor = 1.4f;

        [Header("Bound Deformation (BlurBoundaryGeometryDeform)")]
        [SerializeField] private float innerBoreRadius = 0.5f;
        [SerializeField] private float deformationChangeThreshold = 0.01f;

        [Header("Rotor & Blur Parameters")]
        [Min(0f)] public float rpm = 550f;
        public float flap_A_deg = 0f;
        public float flap_B_deg = 0f;
        public float cone_angle_deg = 0f;
        public float blade_angle_deg = 8f;

        [Range(2, 12)] public int bladeCount = 2;
        [Range(1, 1023)] public int bladeSpreadSamples = 12;
        [Range(0f, 360f)] public float bladeSpreadDeg = 35f;

        public bool automaticSpreading = true;
        [Range(0f, 360f)] public float spreading = 40f;
        [Range(0.01f, 2f)] public float sigma = 0.35f;
        public float texScale = 1.0f;

        /// <summary>0 = opaque, 1 = transparent (applied to source/instanced materials).</summary>
        [Range(0f, 1f)] public float bladeTransparency = 0f;

        /// <summary>0 = opaque, 1 = transparent (applied to source/instanced materials).</summary>
        [Range(0f, 1f)] public float hubTransparency = 0f;

        [Header("Test / Diagnostics")]
        [SerializeField] private bool bypassDepthTexture = false;
        [SerializeField] private bool usePreBiasInverseForTest = false;
        [SerializeField] private bool logProjectionDebug = false;
        [Min(0.1f)] [SerializeField] private float diagnosticLogIntervalSec = 2.0f;


        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");


        private sealed class SubSystemState
        {
            public string Label;
            public Transform SourceTransform;
            public Transform BoundTransform;
            public Mesh SourceMesh;
            public Mesh BoundMesh;
            public Renderer SourceRenderer;
            public Renderer BoundRenderer;

            public Material SourceRuntimeMat;
            public Material BoundRuntimeMat;

            public RenderTexture ColorRT;
            public RenderTexture DepthRT;
            public int AllocatedSize;
            public Matrix4x4[] Matrices;
        }

        private static Camera _sharedCaptureCam;
        private static int _captureLayer = -1;
        private static readonly List<MainrotorBlurController> _activeControllers = new List<MainrotorBlurController>();

        private readonly SubSystemState _blade = new SubSystemState { Label = "Blade" };
        private readonly SubSystemState _hub = new SubSystemState { Label = "Hub" };

        private Mesh _runtimeBladeBoundMesh;
        private Vector3[] _baseBladeBoundVerts;
        private Vector3[] _deformedBladeBoundVerts;
        private float[] _bladeEdgeWeights;
        private float _maxBladeRadialDist;

        private float _lastCone = float.NaN;
        private float _lastBladeAngle = float.NaN;
        private float _lastFlapA = float.NaN;
        private float _lastFlapB = float.NaN;

        private float _rotorPhaseDeg;
        private float _nextDiagLogTime;
        private bool _initialized;

        private void Awake()
        {
            Initialize(helicopterName);
        }

        private void OnEnable()
        {
            if (!_activeControllers.Contains(this))
            {
                _activeControllers.Add(this);
            }

            if (_initialized)
            {
                SetSourceRenderersVisible(_blade, false);
                SetSourceRenderersVisible(_hub, false);
            }
        }

        private void OnDisable()
        {
            _activeControllers.Remove(this);
            SetSourceRenderersVisible(_blade, true);
            SetSourceRenderersVisible(_hub, true);

            if (_activeControllers.Count == 0 && _sharedCaptureCam != null)
            {
                Destroy(_sharedCaptureCam.gameObject);
                _sharedCaptureCam = null;
            }
        }

        public bool Initialize(string targetHelicopterName)
        {
            _initialized = false;

            if (!string.IsNullOrWhiteSpace(targetHelicopterName))
            {
                helicopterName = targetHelicopterName;
            }

            if (_captureLayer == -1)
            {
                _captureLayer = LayerMask.NameToLayer(captureLayerName);
            }

            if (_captureLayer == -1)
            {
                Debug.LogError($"[{nameof(MainrotorBlurController)}] Layer '{captureLayerName}' is missing in Project Settings.", this);
                return false;
            }

            if (helicoptersAvailable == null)
            {
                GameObject rootObj = GameObject.Find("Helicopters_Available");
                if (rootObj != null)
                {
                    helicoptersAvailable = rootObj.transform;
                }
            }

            if (helicoptersAvailable == null)
            {
                Debug.LogError($"[{nameof(MainrotorBlurController)}] 'Helicopters_Available' not found.", this);
                return false;
            }

            Transform heliTransform = helicoptersAvailable.Find(helicopterName);
            if (heliTransform == null)
            {
                Debug.LogError($"[{nameof(MainrotorBlurController)}] Helicopter '{helicopterName}' not found.", this);
                return false;
            }

            Transform blurRoot = heliTransform.Find(blurRootName);
            if (blurRoot == null)
            {
                Debug.LogError($"[{nameof(MainrotorBlurController)}] '{blurRootName}' not found under '{heliTransform.name}'.", this);
                return false;
            }

            EnsureSharedCaptureCamera();

            bool bladeOk = SetupSubSystem(
                _blade,
                blurRoot,
                bladeName,
                bladeBoundName,
                bladeTextureSize,
                bladeBoundSortingOrder,
                Mathf.Max(1, bladeCount * Mathf.Max(1, bladeSpreadSamples))
            );

            bool hubOk = SetupSubSystem(
                _hub,
                blurRoot,
                hubName,
                hubBoundName,
                hubTextureSize,
                hubBoundSortingOrder,
                1
            );

            LogFoundObjects(helicoptersAvailable, heliTransform, blurRoot);

            if (!bladeOk || !hubOk)
            {
                return false;
            }

            CacheBladeBoundDeformationData();
            DeformBladeBound(cone_angle_deg, blade_angle_deg, flap_A_deg, flap_B_deg, force: true);
            ApplyTransparencies();

            SetSourceRenderersVisible(_blade, false);
            SetSourceRenderersVisible(_hub, false);

            _initialized = true;
            return true;
        }

        private bool SetupSubSystem(
            SubSystemState state,
            Transform blurRoot,
            string srcName,
            string bndName,
            int texSize,
            int sortingOrder,
            int matrixCapacity)
        {
            state.SourceTransform = blurRoot.Find(srcName);
            state.BoundTransform = blurRoot.Find(bndName);

            if (state.SourceTransform == null || state.BoundTransform == null)
            {
                Debug.LogError($"[{nameof(MainrotorBlurController)}] Missing '{srcName}' or '{bndName}' under '{blurRoot.name}'.", this);
                return false;
            }

            state.SourceMesh = GetMesh(state.SourceTransform);
            state.BoundMesh = GetMesh(state.BoundTransform);
            state.SourceRenderer = state.SourceTransform.GetComponent<Renderer>();
            state.BoundRenderer = state.BoundTransform.GetComponent<Renderer>();

            if (state.SourceMesh == null || state.BoundMesh == null || state.SourceRenderer == null || state.BoundRenderer == null)
            {
                Debug.LogError($"[{nameof(MainrotorBlurController)}] Missing Mesh or Renderer on '{srcName}' or '{bndName}'.", this);
                return false;
            }

            SetLayerRecursive(state.SourceTransform, _captureLayer);

            state.BoundRenderer.sortingOrder = sortingOrder;
            Material boundTemplate = boundBlurMaterial != null ? boundBlurMaterial : state.BoundRenderer.sharedMaterial;
            state.BoundRuntimeMat = boundTemplate != null ? new Material(boundTemplate) { name = $"{boundTemplate.name}_{bndName}" } : null;
            if (state.BoundRuntimeMat != null)
            {
                state.BoundRenderer.sharedMaterial = state.BoundRuntimeMat;
            }

            state.SourceRuntimeMat = ConvertSourceMaterialForTransparency(
                state.SourceRenderer.sharedMaterial,
                $"{srcName}_RuntimeMat",
                enableInstancing: true
            );
            state.SourceRenderer.sharedMaterial = state.SourceRuntimeMat;

            state.Matrices = new Matrix4x4[Mathf.Max(1, matrixCapacity)];
            RebuildRenderTextures(state, texSize);
            BindTexturesToBoundMaterial(state);

            return true;
        }

        private void RebuildRenderTextures(SubSystemState state, int size)
        {
            int clamped = Mathf.Max(16, size);
            if (state.ColorRT != null && state.AllocatedSize == clamped)
            {
                return;
            }

            ReleaseSubSystemRenderTextures(state);

            state.ColorRT = new RenderTexture(clamped, clamped, 24, colorRTFormat)
            {
                name = $"{state.SourceTransform.name}_ColorRT_{clamped}",
                filterMode = FilterMode.Bilinear,
                antiAliasing = 1
            };
            state.ColorRT.Create();

            state.DepthRT = new RenderTexture(clamped, clamped, 24, RenderTextureFormat.Depth)
            {
                name = $"{state.SourceTransform.name}_DepthRT_{clamped}",
                filterMode = FilterMode.Point,
                antiAliasing = 1
            };
            state.DepthRT.Create();

            state.AllocatedSize = clamped;
            BindTexturesToBoundMaterial(state);
        }

        private void BindTexturesToBoundMaterial(SubSystemState state)
        {
            if (state.BoundRuntimeMat == null)
            {
                return;
            }

            if (state.ColorRT != null && state.BoundRuntimeMat.HasProperty(MainTexId))
            {
                state.BoundRuntimeMat.SetTexture(MainTexId, state.ColorRT);
            }

            if (state.BoundRuntimeMat.HasProperty(DepthTexId))
            {
                bool useRealDepth = renderDepth && !bypassDepthTexture && state.DepthRT != null;
                Texture depthTex = useRealDepth ? (Texture)state.DepthRT : Texture2D.whiteTexture;
                state.BoundRuntimeMat.SetTexture(DepthTexId, depthTex);
            }
        }

        private static void EnsureSharedCaptureCamera()
        {
            if (_sharedCaptureCam != null)
            {
                return;
            }

            var camGO = new GameObject("Shared_RotorCaptureCamera");
            camGO.hideFlags = HideFlags.HideAndDontSave;

            _sharedCaptureCam = camGO.AddComponent<Camera>();
            _sharedCaptureCam.enabled = false;
            _sharedCaptureCam.clearFlags = CameraClearFlags.SolidColor;
            _sharedCaptureCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _sharedCaptureCam.useOcclusionCulling = false;
            _sharedCaptureCam.cullingMask = _captureLayer >= 0 ? (1 << _captureLayer) : 0;

            var urpData = camGO.GetComponent<UniversalAdditionalCameraData>() ?? camGO.AddComponent<UniversalAdditionalCameraData>();
            urpData.renderType = CameraRenderType.Base;
            urpData.renderPostProcessing = false;
            urpData.renderShadows = false;
            urpData.antialiasing = AntialiasingMode.None;
        }

        private void LateUpdate()
        {
            if (!_initialized)
            {
                return;
            }

            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                return;
            }

            EnsureSharedCaptureCamera();
            RebuildRenderTextures(_blade, bladeTextureSize);
            RebuildRenderTextures(_hub, hubTextureSize);

            float dt = Time.deltaTime;
            _rotorPhaseDeg = Mathf.Repeat(_rotorPhaseDeg + rpm * 6f * dt, 360f);

            float activeSpreading = automaticSpreading
                ? CalculateSpreading(rpm, bladeCount, dt)
                : spreading;

            DeformBladeBound(cone_angle_deg, blade_angle_deg, flap_A_deg, flap_B_deg, force: false);
            ApplyTransparencies();

            RenderSubSystem(_hub, mainCam, activeSpreading, isBlade: false);
            RenderSubSystem(_blade, mainCam, activeSpreading, isBlade: true);

            if (logProjectionDebug && Time.unscaledTime >= _nextDiagLogTime)
            {
                _nextDiagLogTime = Time.unscaledTime + diagnosticLogIntervalSec;
                LogProjectionDebug(activeSpreading);
            }
        }

        private void ConfigureCaptureCamera(Camera mainCam, SubSystemState state)
        {
            _sharedCaptureCam.CopyFrom(mainCam);
            _sharedCaptureCam.enabled = false;
            _sharedCaptureCam.targetTexture = null;
            _sharedCaptureCam.cullingMask = _captureLayer >= 0 ? (1 << _captureLayer) : 0;
            _sharedCaptureCam.clearFlags = CameraClearFlags.SolidColor;
            _sharedCaptureCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _sharedCaptureCam.useOcclusionCulling = false;
            _sharedCaptureCam.rect = new Rect(0f, 0f, 1f, 1f);
            _sharedCaptureCam.aspect = mainCam.aspect;
            _sharedCaptureCam.transform.SetPositionAndRotation(mainCam.transform.position, mainCam.transform.rotation);

            Bounds captureBounds = state.BoundRenderer.bounds;
            if (state.SourceRenderer != null)
            {
                captureBounds.Encapsulate(state.SourceRenderer.bounds);
            }

            Vector3 extents = captureBounds.extents;
            Transform captureTransform = _sharedCaptureCam.transform;
            float halfDepth =
                Mathf.Abs(captureTransform.forward.x) * extents.x +
                Mathf.Abs(captureTransform.forward.y) * extents.y +
                Mathf.Abs(captureTransform.forward.z) * extents.z;

            float radius = Mathf.Max(extents.magnitude, 0.01f);
            float distance = captureTransform.InverseTransformPoint(captureBounds.center).z;

            if (controlClipping)
            {
                float clipRadius = Mathf.Max(
                    halfDepth * 1.05f,
                    radius / Mathf.Max(clippingDivisor, 0.01f)
                );
                _sharedCaptureCam.nearClipPlane = Mathf.Max(0.01f, distance - clipRadius);
                _sharedCaptureCam.farClipPlane = Mathf.Max(
                    _sharedCaptureCam.nearClipPlane + 0.01f,
                    distance + clipRadius
                );
            }
            else
            {
                _sharedCaptureCam.nearClipPlane = 0.01f;
                _sharedCaptureCam.farClipPlane = 1000f;
            }
        }

        private void RenderSubSystem(SubSystemState state, Camera mainCam, float activeSpreading, bool isBlade)
        {
            if (_sharedCaptureCam == null || state.ColorRT == null || state.SourceMesh == null || state.SourceRuntimeMat == null)
            {
                return;
            }

            int instanceCount = BuildInstanceMatrices(state, isBlade);
            if (instanceCount <= 0)
            {
                return;
            }

            if (!state.SourceRuntimeMat.enableInstancing)
            {
                state.SourceRuntimeMat.enableInstancing = true;
            }

            ConfigureCaptureCamera(mainCam, state);
            SetSourceRenderersVisible(state, true);

            var rp = new RenderParams(state.SourceRuntimeMat)
            {
                camera = _sharedCaptureCam,
                layer = _captureLayer >= 0 ? _captureLayer : 0,
                worldBounds = new Bounds(state.SourceTransform.position, Vector3.one * 10f),
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false
            };

            Graphics.RenderMeshInstanced(rp, state.SourceMesh, 0, state.Matrices, instanceCount);

            _sharedCaptureCam.targetTexture = state.ColorRT;
            _sharedCaptureCam.Render();

            if (renderDepth && !bypassDepthTexture && state.DepthRT != null)
            {
                _sharedCaptureCam.targetTexture = state.DepthRT;
                _sharedCaptureCam.Render();
            }

            Matrix4x4 captureProj = _sharedCaptureCam.projectionMatrix;
            Matrix4x4 worldToCam = _sharedCaptureCam.worldToCameraMatrix;
            _sharedCaptureCam.targetTexture = null;

            SetSourceRenderersVisible(state, false);

            UpdateBoundBlurShaderUniforms(state, captureProj, worldToCam, activeSpreading);
        }


        private void UpdateBoundBlurShaderUniforms(
            SubSystemState state,
            Matrix4x4 captureProj,
            Matrix4x4 worldToCam,
            float activeSpreading)
        {
            Material mat = state.BoundRuntimeMat;

            if (mat == null || state.BoundRenderer == null)
                return;

            BindTexturesToBoundMaterial(state);

            Matrix4x4 sampleMatrix = (
                GL.GetGPUProjectionMatrix(captureProj, false) *
                worldToCam *
                state.BoundRenderer.transform.localToWorldMatrix
            ).transpose;

            for (int row = 0; row < 4; row++)
            {
                sampleMatrix[row, 0] =
                    0.5f * (sampleMatrix[row, 0] + sampleMatrix[row, 3]);

                sampleMatrix[row, 1] =
                    0.5f * (sampleMatrix[row, 1] + sampleMatrix[row, 3]);
            }

            float determinant = sampleMatrix.determinant;

            if (Mathf.Abs(determinant) < 1e-8f)
            {
                Debug.LogError(
                    $"[{state.Label}] Singular sampling matrix. det={determinant:E5}",
                    this
                );
                return;
            }

            mat.SetMatrix(SampleMatrixId, sampleMatrix);
            mat.SetMatrix(SampleMatrixInvId, sampleMatrix.inverse);

            mat.SetFloat(SpreadingId, activeSpreading);
            mat.SetFloat(SigmaId, sigma);
            mat.SetFloat(TexScaleId, texScale);
        }

        private void LogProjectionDebug(float activeSpreading)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"[{nameof(MainrotorBlurController)}] ProjDebug (rpm={rpm:F1}, spread={activeSpreading:F2}, sigma={sigma:F2}, texScale={texScale:F2}, bypassDepth={bypassDepthTexture}, preBiasInv={usePreBiasInverseForTest}):");
            AppendSubSystemProjDebug(sb, _blade);
            AppendSubSystemProjDebug(sb, _hub);
            Debug.Log(sb.ToString().TrimEnd(), this);
        }

        private static void AppendSubSystemProjDebug(StringBuilder sb, SubSystemState state)
        {
            if (state.BoundRuntimeMat == null || state.BoundRenderer == null)
            {
                sb.AppendLine($"  - {state.Label}: missing BoundRuntimeMat or BoundRenderer");
                return;
            }

            Matrix4x4 m = state.BoundRuntimeMat.HasProperty(SampleMatrixId)
                ? state.BoundRuntimeMat.GetMatrix(SampleMatrixId)
                : Matrix4x4.zero;

            sb.AppendLine(
                $"  - {state.Label}: boundPos={state.BoundTransform.position}, boundRot={state.BoundTransform.eulerAngles}, " +
                $"srcPos={state.SourceTransform.position}, srcRot={state.SourceTransform.eulerAngles}, det={m.determinant:E2}"
            );
        }

        private int BuildInstanceMatrices(SubSystemState state, bool isBlade)
        {
            Transform origin = state.SourceTransform;
            Quaternion diskTilt = Quaternion.Euler(-flap_B_deg, 0f, flap_A_deg);

            if (!isBlade)
            {
                if (state.Matrices.Length < 1)
                {
                    state.Matrices = new Matrix4x4[1];
                }

                Quaternion hubRot = origin.rotation * diskTilt * Quaternion.Euler(0f, _rotorPhaseDeg, 0f);
                state.Matrices[0] = Matrix4x4.TRS(origin.position, hubRot, origin.lossyScale);
                return 1;
            }

            int blades = Mathf.Max(1, bladeCount);
            int samples = Mathf.Max(1, bladeSpreadSamples);
            int total = Mathf.Min(blades * samples, 1023);

            if (state.Matrices.Length < total)
            {
                state.Matrices = new Matrix4x4[total];
            }

            float stepPerBlade = 360f / blades;
            int idx = 0;

            for (int b = 0; b < blades && idx < total; b++)
            {
                float baseAzimuth = _rotorPhaseDeg + b * stepPerBlade;
                for (int s = 0; s < samples && idx < total; s++)
                {
                    float frac = samples == 1 ? 0.5f : (s / (float)(samples - 1)) - 0.5f;
                    float azimuth = baseAzimuth + frac * bladeSpreadDeg;

                    Quaternion azRot = Quaternion.Euler(0f, azimuth, 0f);
                    Quaternion coneRot = Quaternion.Euler(0f, 0f, cone_angle_deg);
                    Quaternion pitchRot = Quaternion.Euler(-blade_angle_deg, 0f, 0f);
                    Quaternion rot = origin.rotation * diskTilt * azRot * coneRot * pitchRot;

                    state.Matrices[idx++] = Matrix4x4.TRS(origin.position, rot, origin.lossyScale);
                }
            }

            return idx;
        }

        private void CacheBladeBoundDeformationData()
        {
            if (_blade.BoundMesh == null)
            {
                return;
            }

            if (!_blade.BoundMesh.isReadable)
            {
                Debug.LogWarning($"[{nameof(MainrotorBlurController)}] '{_blade.BoundMesh.name}' is not Read/Write enabled; bound deformation skipped.", this);
                return;
            }

            _runtimeBladeBoundMesh = Instantiate(_blade.BoundMesh);
            _runtimeBladeBoundMesh.name = $"{_blade.BoundMesh.name}_Runtime";
            _runtimeBladeBoundMesh.MarkDynamic();

            if (_blade.BoundTransform.TryGetComponent<MeshFilter>(out var mf))
            {
                mf.sharedMesh = _runtimeBladeBoundMesh;
            }

            _baseBladeBoundVerts = _runtimeBladeBoundMesh.vertices;
            int count = _baseBladeBoundVerts.Length;
            _deformedBladeBoundVerts = new Vector3[count];
            _bladeEdgeWeights = new float[count];
            _maxBladeRadialDist = 0f;

            for (int i = 0; i < count; i++)
            {
                Vector3 v = _baseBladeBoundVerts[i];
                float r = new Vector2(v.x, v.z).magnitude;
                if (r > _maxBladeRadialDist)
                {
                    _maxBladeRadialDist = r;
                }
            }

            for (int i = 0; i < count; i++)
            {
                Vector3 v = _baseBladeBoundVerts[i];
                float r = new Vector2(v.x, v.z).magnitude;
                _bladeEdgeWeights[i] = Mathf.InverseLerp(innerBoreRadius, _maxBladeRadialDist, r);
            }
        }

        private void DeformBladeBound(float coneDeg, float bladeDeg, float flapADeg, float flapBDeg, bool force)
        {
            if (_runtimeBladeBoundMesh == null || _baseBladeBoundVerts == null)
            {
                return;
            }

            if (!force &&
                !float.IsNaN(_lastCone) &&
                Mathf.Abs(coneDeg - _lastCone) <= deformationChangeThreshold &&
                Mathf.Abs(bladeDeg - _lastBladeAngle) <= deformationChangeThreshold &&
                Mathf.Abs(flapADeg - _lastFlapA) <= deformationChangeThreshold &&
                Mathf.Abs(flapBDeg - _lastFlapB) <= deformationChangeThreshold)
            {
                return;
            }

            _lastCone = coneDeg;
            _lastBladeAngle = bladeDeg;
            _lastFlapA = flapADeg;
            _lastFlapB = flapBDeg;

            float conicalDeformation = Mathf.Tan(coneDeg * Mathf.Deg2Rad) * _maxBladeRadialDist;
            float estimatedBladeChord = _maxBladeRadialDist * 0.1f;
            float stretchingDeformation = 1.0f + Mathf.Abs(Mathf.Tan(bladeDeg * Mathf.Deg2Rad) * estimatedBladeChord);
            Quaternion diskTilt = Quaternion.Euler(-flapBDeg, 0f, flapADeg);

            for (int i = 0; i < _baseBladeBoundVerts.Length; i++)
            {
                Vector3 vertex = _baseBladeBoundVerts[i];
                vertex.y *= stretchingDeformation;
                vertex.y += _bladeEdgeWeights[i] * conicalDeformation;
                _deformedBladeBoundVerts[i] = diskTilt * vertex;
            }

            _runtimeBladeBoundMesh.vertices = _deformedBladeBoundVerts;
            _runtimeBladeBoundMesh.RecalculateNormals();
            _runtimeBladeBoundMesh.RecalculateBounds();
        }



        private static Material ConvertSourceMaterialForTransparency(Material original, string runtimeName, bool enableInstancing)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader fallback = urpLit != null ? urpLit : Shader.Find("Sprites/Default");

            Material mat = new Material(fallback)
            {
                name = runtimeName
            };

            if (original != null)
            {
                Texture tex = null;
                if (original.HasProperty("_BaseMap") && original.GetTexture("_BaseMap") != null)
                    tex = original.GetTexture("_BaseMap");
                else if (original.HasProperty("_MainTex") && original.GetTexture("_MainTex") != null)
                    tex = original.GetTexture("_MainTex");
                else if (original.HasProperty("baseColorTexture") && original.GetTexture("baseColorTexture") != null)
                    tex = original.GetTexture("baseColorTexture");

                if (tex != null && mat.HasProperty(BaseMapId))
                {
                    mat.SetTexture(BaseMapId, tex);
                }

                Color col = Color.white;
                if (original.HasProperty("_BaseColor"))
                    col = original.GetColor("_BaseColor");
                else if (original.HasProperty("_Color"))
                    col = original.GetColor("_Color");
                else if (original.HasProperty("baseColorFactor"))
                    col = original.GetColor("baseColorFactor");

                if (mat.HasProperty(BaseColorId))
                {
                    mat.SetColor(BaseColorId, col);
                }

                if (original.HasProperty("_Smoothness") && mat.HasProperty(SmoothnessId))
                {
                    mat.SetFloat(SmoothnessId, original.GetFloat("_Smoothness"));
                }
                else if (original.HasProperty("_Glossiness") && mat.HasProperty(SmoothnessId))
                {
                    mat.SetFloat(SmoothnessId, original.GetFloat("_Glossiness"));
                }

                if (original.HasProperty("_Metallic") && mat.HasProperty(MetallicId))
                {
                    mat.SetFloat(MetallicId, original.GetFloat("_Metallic"));
                }
            }

            if (mat.HasProperty(SurfaceId)) mat.SetFloat(SurfaceId, 1f);
            if (mat.HasProperty(BlendId)) mat.SetFloat(BlendId, 0f);
            if (mat.HasProperty(SrcBlendId)) mat.SetFloat(SrcBlendId, (float)BlendMode.SrcAlpha);
            if (mat.HasProperty(DstBlendId)) mat.SetFloat(DstBlendId, (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty(ZWriteId)) mat.SetFloat(ZWriteId, 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");

            if (enableInstancing)
            {
                mat.enableInstancing = true;
            }

            return mat;
        }

        private void ApplyTransparencies()
        {
            SetMaterialAlpha(_blade.SourceRuntimeMat, Mathf.Clamp01(1f - bladeTransparency));
            SetMaterialAlpha(_hub.SourceRuntimeMat, Mathf.Clamp01(1f - hubTransparency));
        }

        private static void SetMaterialAlpha(Material mat, float alpha)
        {
            if (mat == null || !mat.HasProperty(BaseColorId))
            {
                return;
            }

            Color c = mat.GetColor(BaseColorId);
            c.a = alpha;
            mat.SetColor(BaseColorId, c);
        }

        private static float CalculateSpreading(float currentRpm, int bladesCount, float dt)
        {
            if (dt <= 0f)
            {
                return 0f;
            }

            int blades = Mathf.Max(1, bladesCount);
            float bladeSpacing = (360f / blades) * 0.25f;
            float frameSweep = Mathf.Abs(currentRpm) * 6f * dt;
            float bladePassesPerFrame = frameSweep / bladeSpacing;
            float fullDiscBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 0.55f, bladePassesPerFrame));
            return Mathf.Min(bladeSpacing, Mathf.Lerp(frameSweep, bladeSpacing, fullDiscBlend));
        }

        private static void SetSourceRenderersVisible(SubSystemState state, bool visible)
        {
            if (state.SourceRenderer != null)
            {
                state.SourceRenderer.forceRenderingOff = !visible;
            }
        }

        private static void SetLayerRecursive(Transform root, int layer)
        {
            if (root == null || layer < 0)
            {
                return;
            }

            root.gameObject.layer = layer;
            for (int i = 0; i < root.childCount; i++)
            {
                SetLayerRecursive(root.GetChild(i), layer);
            }
        }

        private static Mesh GetMesh(Transform t)
        {
            if (t.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
            {
                return mf.sharedMesh;
            }
            if (t.TryGetComponent<SkinnedMeshRenderer>(out var smr) && smr.sharedMesh != null)
            {
                return smr.sharedMesh;
            }
            return null;
        }

        private void LogFoundObjects(Transform root, Transform heli, Transform blurRoot)
        {
            if (!logFoundObjects)
            {
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine($"[{nameof(MainrotorBlurController)}] Found objects:");
            sb.AppendLine($"  - Root: '{root.name}'");
            sb.AppendLine($"  - Helicopter: '{heli.name}'");
            sb.AppendLine($"  - BlurRoot: '{blurRoot.name}'");
            sb.AppendLine($"  - Blade Source: '{bladeName}' -> {(_blade.SourceMesh != null ? _blade.SourceMesh.name : "NONE")}");
            sb.AppendLine($"  - Blade Bound:  '{bladeBoundName}' -> {(_blade.BoundMesh != null ? _blade.BoundMesh.name : "NONE")}");
            sb.AppendLine($"  - Hub Source:   '{hubName}' -> {(_hub.SourceMesh != null ? _hub.SourceMesh.name : "NONE")}");
            sb.AppendLine($"  - Hub Bound:    '{hubBoundName}' -> {(_hub.BoundMesh != null ? _hub.BoundMesh.name : "NONE")}");
            Debug.Log(sb.ToString().TrimEnd(), this);
        }

        private void OnDestroy()
        {
            ReleaseSubSystem(_blade);
            ReleaseSubSystem(_hub);

            if (_runtimeBladeBoundMesh != null && _runtimeBladeBoundMesh != _blade.BoundMesh)
            {
                Destroy(_runtimeBladeBoundMesh);
            }
        }

        private static void ReleaseSubSystemRenderTextures(SubSystemState state)
        {
            if (state.ColorRT != null)
            {
                state.ColorRT.Release();
                Destroy(state.ColorRT);
                state.ColorRT = null;
            }

            if (state.DepthRT != null)
            {
                state.DepthRT.Release();
                Destroy(state.DepthRT);
                state.DepthRT = null;
            }
        }

        private static void ReleaseSubSystem(SubSystemState state)
        {
            ReleaseSubSystemRenderTextures(state);

            if (state.SourceRuntimeMat != null)
            {
                Destroy(state.SourceRuntimeMat);
                state.SourceRuntimeMat = null;
            }
            if (state.BoundRuntimeMat != null)
            {
                Destroy(state.BoundRuntimeMat);
                state.BoundRuntimeMat = null;
            }
        }
    }
}