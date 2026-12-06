using System.Collections.Generic;
using UnityEngine.Rendering;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class RotorInstancesGenerator : MonoBehaviour
{

    public enum ObjectSelectionMode
    {
        ExcludeBlade, 
        OnlyBlade,
        All
    }
    [Header("Mesh Selection")]
    public ObjectSelectionMode objectSelectionMode = ObjectSelectionMode.ExcludeBlade;

    [Header("Direct Reference")]
    [SerializeField] private Control calculator;
    
    [SerializeField] private Transform helicopters_available;
    [SerializeField] private string helicopter_name = "Logo600SE_V3";

    [System.Serializable]
    private class RotorMeshData
    {
        public Mesh mesh;
        public Material material;
        public Matrix4x4 localMatrix;
    }


    private List<RotorMeshData> _rotorMeshes = new List<RotorMeshData>(); 

    [Header("Assets")]
    //public Mesh rotorMesh;
    public Material blurMaterial;
    public Camera targetCamera;

    [Header("Rotor & Spacing")]
    [Range(1, 1023)]
    public int maxTotalInstances = 720;

    [Range(2, 12)]
    public int bladeCount = 2;
    public float rotorRadius = 1.5f;

    [Header("Manual Spread")]
    [Range(0.5f, 45.0f)]
    public float angleResolutionDeg = 5;

    [Range(0f, 100)]
    public float spreadPercentagePerBlade = 0f;

    [Range(0f, 1f)]
    public float edgeFadeStrength = 0.65f;

    [Header("Rotor Motion (degrees)")]
    public float rpm;

    [Range(-3f, 3f)]
    public float flapADeg;

    [Range(-3f, 3f)]
    public float flapBDeg;

    [Range(-3f, 3f)]
    public float coneAngleDeg;

    [Range(-15f, 15f)]
    public float bladeAngleDeg;

    [Header("Opacity")]
    public float baseOpacityScale = 1.0f;

    [Range(0f, 1f)]
    public float blurTransparency = 1.0f;

    [Range(0f, 1f)]
    public float externalRotorAlpha = 1.0f;

    [Range(0f, 1f)]
    public float minCameraAngleAlpha = 0.75f;

    private const int MaxInstancesPerCall = 1023;

    private readonly Matrix4x4[] _matrices = new Matrix4x4[MaxInstancesPerCall];
    private readonly float[] _instanceAlphas = new float[MaxInstancesPerCall];
    private MaterialPropertyBlock _mpb;
    private MaterialPropertyBlock[] _drawPropertyBlocks;
    private float _rotationAngleDeg;

    private static readonly int InstanceCountId = Shader.PropertyToID("_InstanceCount");
    private static readonly int BladeCountId = Shader.PropertyToID("_BladeCount");
    private static readonly int SamplesPerBladeId = Shader.PropertyToID("_SamplesPerBlade");
    private static readonly int SampleAlphaId = Shader.PropertyToID("_SampleAlpha");
    private static readonly int InstanceAlphaArrayId = Shader.PropertyToID("_InstanceAlphaArray");
    private static readonly int UseInstanceAlphaArrayId = Shader.PropertyToID("_UseInstanceAlphaArray");

    private static readonly int CameraAngleAlphaId = Shader.PropertyToID("_CameraAngleAlpha");
    private static readonly int FadeDiskAlphaId = Shader.PropertyToID("_FadeDiskAlpha");
    private static readonly int BlurTransparencyId = Shader.PropertyToID("_BlurTransparency");
    private static readonly int ExternalRotorAlphaId = Shader.PropertyToID("_ExternalRotorAlpha");

    void InitializeMeshes()
    {
        _rotorMeshes.Clear();

        Transform helicopter = helicopters_available.Find(helicopter_name);

        if (helicopter == null)
        {
            Debug.LogError($"Helicopter '{helicopter_name}' not found!");
            return;
        }

        Transform mechanics = helicopter.Find("Mainrotor_Mechanics_Model");

        if (mechanics == null)
        {
            Debug.LogError("Mainrotor_Mechanics_Model not found!");
            return;
        }

        // Iterate only through direct children of Mainrotor_Mechanics_Model
        foreach (Transform child in mechanics)
        {
            // Check the TOP-LEVEL object name
            bool containsBlade = child.name.IndexOf("Blade", System.StringComparison.OrdinalIgnoreCase ) >= 0;

            // Apply selection filter
            switch (objectSelectionMode)
            {
                case ObjectSelectionMode.ExcludeBlade:
                    if (containsBlade)
                        continue;
                    break;

                case ObjectSelectionMode.OnlyBlade:
                    if (!containsBlade)
                        continue;
                    break;

                case ObjectSelectionMode.All:
                    break;
            }

            // Find all underlying meshes recursively
            MeshFilter[] meshFilters =
                child.GetComponentsInChildren<MeshFilter>(true);

            foreach (MeshFilter meshFilter in meshFilters)
            {

                MeshRenderer meshRenderer = meshFilter.GetComponent<MeshRenderer>();
                if (meshRenderer == null) continue;

                Material originalMaterial = meshRenderer.sharedMaterial;
                Material selectedMaterial = blurMaterial != null ? blurMaterial : originalMaterial;
                if (selectedMaterial == null) continue;

                // Complete transform relative to Mainrotor_Mechanics_Model
                Matrix4x4 localMatrix =
                    transform.worldToLocalMatrix *
                    meshFilter.transform.localToWorldMatrix;

                _rotorMeshes.Add(new RotorMeshData
                {
                    mesh = meshFilter.sharedMesh,
                    material = selectedMaterial,
                    localMatrix = localMatrix
                });

                if (meshFilter.sharedMesh == null)
                    continue;

                Debug.Log(
                    $"Selected: {child.name} -> {meshFilter.name}"
                );
            }
        }

        Debug.Log($"Total selected meshes: {_rotorMeshes.Count}");
    }


    void Awake()
    {
        _mpb = new MaterialPropertyBlock();

        if (targetCamera == null)
            targetCamera = Camera.main;

        if (blurMaterial != null)
        {
            blurMaterial.enableInstancing = true;

            // if (blurMaterial.HasProperty("_BaseColor"))
            // {
            //     _originalBaseColorAlpha = blurMaterial.GetColor("_BaseColor").a;
            // }
        }
        
        InitializeMeshes();

        CreateDrawPropertyBlocks();
    }

    void OnDestroy()
    {
        //CreateDrawPropertyBlocks();
    }

    void CreateDrawPropertyBlocks()
    {
        int count = Mathf.Max(1, maxTotalInstances);

        _drawPropertyBlocks = new MaterialPropertyBlock[count];

        for (int i = 0; i < count; i++)
        {
            _drawPropertyBlocks[i] = new MaterialPropertyBlock();
        }
    }


    void Update()
    {
       // if (rotorMesh == null || blurMaterial == null)
       //     return;

       // //float rpm               = calculator.rpm             ;
       // flapADeg                = calculator.flap_A_deg      ;
       // flapBDeg                = calculator.flap_B_deg      ;
       // coneAngleDeg            = calculator.cone_angle_deg  ;
       // bladeAngleDeg           = calculator.blade_angle_deg ;





        _rotationAngleDeg = Mathf.Repeat(_rotationAngleDeg + rpm * 6f * Time.deltaTime, 360f);

        int blades = Mathf.Max(1, bladeCount);
        float spreadRad = (spreadPercentagePerBlade /100.0f) * (360.0f/ blades) * Mathf.Deg2Rad;
        int samplesPerBlade  = (int)Mathf.Floor(spreadRad / (angleResolutionDeg * Mathf.Deg2Rad));
        int maxSamplesAllowed = Mathf.Max(1, Mathf.Min(samplesPerBlade, maxTotalInstances / blades) );
        int samplesPerBladeClamped = maxSamplesAllowed;
        int totalInstances = Mathf.Min(blades * samplesPerBladeClamped, maxTotalInstances);

        if (_drawPropertyBlocks == null || _drawPropertyBlocks.Length < totalInstances)
        {
            CreateDrawPropertyBlocks();
        }

        bool fullCircleSpread = samplesPerBladeClamped > 1 && spreadPercentagePerBlade >= 359.5f;
        int alphaSampleCount = fullCircleSpread ? totalInstances : samplesPerBladeClamped;
        float baseSampleAlpha = baseOpacityScale / Mathf.Max(alphaSampleCount, 1);

        Quaternion diskTilt = Quaternion.Euler(-flapBDeg, 0f, flapADeg);
        Quaternion diskSpin = Quaternion.Euler(0f, _rotationAngleDeg, 0f);
        Quaternion diskOrientation = diskTilt * diskSpin * transform.rotation ;
        Vector3 diskNormal = diskOrientation * Vector3.up;

        // Camera angle transparency
        float cameraAngleAlpha = 1f;

        if (targetCamera != null)
        {
            Vector3 toCam = targetCamera.transform.position - transform.position;
            float dist = toCam.magnitude;

            if (dist > 0.0001f)
            {
                float d = Vector3.Dot(toCam / dist, diskNormal);
                float rawAngle = Mathf.Abs(Mathf.Asin(Mathf.Clamp(d, -1f, 1f)) / (Mathf.PI * 0.5f));

                cameraAngleAlpha = Mathf.Lerp(
                    minCameraAngleAlpha,
                    1f,
                    Mathf.SmoothStep(0f, 0.9f, rawAngle)
                );
            }
        }

        // Generate rotor samples
        for (int blade = 0; blade < blades; blade++)
        {
            float baseAngleRad = blade * (Mathf.PI * 2f / blades);

            //for (int s = samplesPerBladeClamped - 1; s >= 0; s--)
            for (int s = 0; s <= samplesPerBladeClamped - 1; s++)
            {
                int index = blade * samplesPerBladeClamped + s;

                if (index >= totalInstances)
                    break;

                float t = samplesPerBladeClamped == 1
                    ? 0.5f
                    : s / (float)samplesPerBladeClamped;

                float sampleAzimuthRad = fullCircleSpread
                    ? (index / (float)totalInstances) * (Mathf.PI * 2f)
                    : baseAngleRad + (t - 0.5f) * spreadRad;

                float cyclicDeg = bladeAngleDeg * 1.5f;

                Quaternion bladeYaw = Quaternion.Euler(
                    -cyclicDeg,
                    sampleAzimuthRad * Mathf.Rad2Deg,
                    0f
                );

                Quaternion coneRotation = Quaternion.Euler(0f, 0f, coneAngleDeg);

                Quaternion rotorLocalBladePose = bladeYaw * coneRotation;
                Quaternion bladeRotation = diskOrientation * rotorLocalBladePose;

                Vector3 position = transform.position;

                _matrices[index] = Matrix4x4.TRS(
                    position,
                    bladeRotation,
                    Vector3.one
                );

                // Sample edge fading
                float windowWeight = 1f;

                if (samplesPerBladeClamped > 1 &&
                    !fullCircleSpread &&
                    edgeFadeStrength > 0f)
                {
                    float bell = Mathf.Sin(t * Mathf.PI);
                    windowWeight = Mathf.Lerp(
                        1f,
                        Mathf.Clamp01(bell),
                        edgeFadeStrength
                    );
                }

                _instanceAlphas[index] = baseSampleAlpha * windowWeight;
            }
        }

        // NOW render all meshes, after all matrices are generated

        for (int m = _rotorMeshes.Count - 1; m >= 0; m--)
        {
            RotorMeshData meshData = _rotorMeshes[m];

            if (meshData.mesh == null || meshData.material == null)
                continue;

            Matrix4x4[] meshMatrices = new Matrix4x4[totalInstances];

            for (int i = 0; i < totalInstances; i++)
            {
                meshMatrices[i] = _matrices[i] * meshData.localMatrix;
            }

            _mpb.SetFloat(InstanceCountId, totalInstances);
            _mpb.SetFloat(BladeCountId, blades);
            _mpb.SetFloat(SamplesPerBladeId, samplesPerBladeClamped);
            _mpb.SetFloat(SampleAlphaId, 1f);
            _mpb.SetFloat(UseInstanceAlphaArrayId, 1f);
            _mpb.SetFloatArray(InstanceAlphaArrayId, _instanceAlphas);
            _mpb.SetFloat(CameraAngleAlphaId, cameraAngleAlpha);
            _mpb.SetFloat(FadeDiskAlphaId, 1f);
            _mpb.SetFloat(BlurTransparencyId, blurTransparency);
            _mpb.SetFloat(ExternalRotorAlphaId, externalRotorAlpha);

            var rp = new RenderParams(meshData.material)
            {
                layer = gameObject.layer,
                worldBounds = new Bounds(transform.position, Vector3.one * (rotorRadius * 2.2f)),
                matProps = _mpb,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false
            };

            Graphics.RenderMeshInstanced( rp, meshData.mesh,  0, meshMatrices,  totalInstances );
        }



        // GPU instancing
        // _mpb.SetFloat(InstanceCountId, totalInstances);
        // _mpb.SetFloat(BladeCountId, blades);
        // _mpb.SetFloat(SamplesPerBladeId, samplesPerBladeClamped);
        // _mpb.SetFloat(SampleAlphaId, 1f);
        // _mpb.SetFloat(UseInstanceAlphaArrayId, 1f);
        // _mpb.SetFloatArray(InstanceAlphaArrayId, _instanceAlphas);
        // _mpb.SetFloat(CameraAngleAlphaId, cameraAngleAlpha);
        // _mpb.SetFloat(FadeDiskAlphaId, 1f);
        // _mpb.SetFloat(BlurTransparencyId, blurTransparency);
        // _mpb.SetFloat(ExternalRotorAlphaId, externalRotorAlpha);

        // //Graphics.RenderMeshInstanced(rp, rotorMesh, 0, _matrices, totalInstances);
        // foreach (RotorMeshData meshData in _rotorMeshes)
        // {
        //     if (meshData.mesh == null || meshData.material == null)
        //         continue;

        //     var rp = new RenderParams(meshData.material)
        //     {
        //         layer = gameObject.layer,
        //         worldBounds = new Bounds( transform.position, Vector3.one * (rotorRadius * 2.2f)),
        //         matProps = _mpb,
        //         shadowCastingMode = ShadowCastingMode.Off,
        //         receiveShadows = false,
        //         reflectionProbeUsage = ReflectionProbeUsage.Off
        //     };

        //     Graphics.RenderMeshInstanced(rp, meshData.mesh, 0, _matrices, totalInstances );
        // }
        
    }

    // Set transparency for an individual RenderMesh material.
    //
    // Assumes the shader uses _BaseColor, as URP/Lit does.
    void SetMaterialAlpha(Material mat, float alpha)
    {
        if (mat == null)
            return;

        if (mat.HasProperty("_BaseColor"))
        {
            Color c = mat.GetColor("_BaseColor");
            c.a = alpha;
            mat.SetColor("_BaseColor", c);
        }
        else if (mat.HasProperty("_Color"))
        {
            Color c = mat.GetColor("_Color");
            c.a = alpha;
            mat.SetColor("_Color", c);
        }
    }
}
