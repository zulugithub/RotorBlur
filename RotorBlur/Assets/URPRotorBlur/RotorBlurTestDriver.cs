using UnityEngine;
using UnityEngine.Rendering;

public class RotorBlurTestDriver : MonoBehaviour
{
    [Header("Assets")]
    public Mesh rotorMesh;
    public Material blurMaterial;
    public Camera targetCamera;

    [Header("Rotor & Spacing")]
    [Range(1, 1023)] public int maxTotalInstances = 720;
    [Range(1, 12)] public int bladeCount = 2;
    public float rotorRadius = 1.5f;

    [Header("Manual Spread")]
    [Range(1, 720)] public int samplesPerBlade = 1;
    [Tooltip("Total angular spread (in degrees) for each blade's group of samples.")]
    [Range(0f, 360f)] public float spreadAngleDeg = 0f;
    [Range(0f, 1f)] public float edgeFadeStrength = 0.65f;

    [Header("Rotor Motion (degrees)")]
    [Tooltip("Signed rotor speed. One RPM advances the disk by 6 degrees per second.")]
    public float rpm;
    [Tooltip("Tilts the disk around its local Z axis.")]
    [Range(-3f, 3f)] public float flapADeg;
    [Tooltip("Tilts the disk around its local X axis.")]
    [Range(-3f, 3f)] public float flapBDeg;
    [Tooltip("Constant blade coning angle.")]
    [Range(-3f, 3f)] public float coneAngleDeg;
    [Tooltip("Collective blade pitch angle (thetaCol).")]
    [Range(-15f, 15f)] public float bladeAngleDeg;

    [Header("Opacity")]
    public float baseOpacityScale = 1.0f;
    [Range(0f, 1f)] public float blurTransparency = 1.0f;
    [Range(0f, 1f)] public float externalRotorAlpha = 1.0f;
    [Range(0f, 1f)] public float minCameraAngleAlpha = 0.02f;

    private const int MaxInstancesPerCall = 1023;
    private readonly Matrix4x4[] _matrices = new Matrix4x4[MaxInstancesPerCall];
    private readonly float[] _instanceAlphas = new float[MaxInstancesPerCall];
    private MaterialPropertyBlock _mpb;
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

    void Awake()
    {
        _mpb = new MaterialPropertyBlock();
        if (targetCamera == null)
            targetCamera = Camera.main;

        if (blurMaterial != null)
            blurMaterial.enableInstancing = true;
    }

    void Update()
    {
        if (rotorMesh == null || blurMaterial == null)
            return;

        _rotationAngleDeg = Mathf.Repeat(
            _rotationAngleDeg + rpm * 6f * Time.deltaTime,
            360f
        );

        int blades = Mathf.Max(1, bladeCount);
        int maxSamplesAllowed = Mathf.Max(1, Mathf.Min(samplesPerBlade, maxTotalInstances / blades));
        int totalInstances = Mathf.Min(blades * maxSamplesAllowed, maxTotalInstances);

        float spreadRad = spreadAngleDeg * Mathf.Deg2Rad;
        bool fullCircleSpread = maxSamplesAllowed > 1 && spreadAngleDeg >= 359.5f;

        // A full-disk blur is one evenly sampled ring, not one ring per blade.
        int alphaSampleCount = fullCircleSpread ? totalInstances : maxSamplesAllowed;
        float baseSampleAlpha = baseOpacityScale / Mathf.Max(alphaSampleCount, 1);
        Quaternion diskTilt = Quaternion.Euler(-flapBDeg, 0f, flapADeg);
        Quaternion diskSpin = Quaternion.Euler(0f, _rotationAngleDeg, 0f);
        Quaternion diskOrientation = transform.rotation * diskTilt * diskSpin;
        Vector3 diskNormal = diskOrientation * Vector3.up;

        for (int blade = 0; blade < blades; blade++)
        {
            float baseAngleRad = blade * (Mathf.PI * 2f / blades);

            for (int s = maxSamplesAllowed - 1; s >= 0; s--)
            {
                int index = blade * maxSamplesAllowed + s; 
                if (index >= totalInstances)
                    break;

                float t = maxSamplesAllowed == 1
                    ? 0.5f
                    : s / (float)(maxSamplesAllowed - 1);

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
                _matrices[index] = Matrix4x4.TRS(
                    transform.position,
                    bladeRotation,
                    Vector3.one
                );

                float windowWeight = 1f;
                if (maxSamplesAllowed > 1 && !fullCircleSpread && edgeFadeStrength > 0f)
                {
                    float bell = Mathf.Sin(t * Mathf.PI);
                    windowWeight = Mathf.Lerp(1f, Mathf.Clamp01(bell), edgeFadeStrength);
                }

                _instanceAlphas[index] = baseSampleAlpha * windowWeight;
            }
        }

        float cameraAngleAlpha = 1f;
        if (targetCamera != null)
        {
            Vector3 toCam = targetCamera.transform.position - transform.position;
            float dist = toCam.magnitude;
            if (dist > 0.0001f)
            {
                float d = Vector3.Dot(toCam / dist, diskNormal);
                float rawAngle = Mathf.Abs(Mathf.Asin(Mathf.Clamp(d, -1f, 1f)) / (Mathf.PI * 0.5f));
                cameraAngleAlpha = Mathf.Lerp(minCameraAngleAlpha, 1f, Mathf.SmoothStep(0f, 0.9f, rawAngle));
            }
        }

        _mpb.SetFloat(InstanceCountId, totalInstances);
        _mpb.SetFloat(BladeCountId, blades);
        _mpb.SetFloat(SamplesPerBladeId, maxSamplesAllowed);
       // _mpb.SetFloat(SampleAlphaId, baseSampleAlpha);
        _mpb.SetFloat(SampleAlphaId, 1f);
        _mpb.SetFloat(UseInstanceAlphaArrayId, 1f);
        _mpb.SetFloatArray(InstanceAlphaArrayId, _instanceAlphas);
        _mpb.SetFloat(CameraAngleAlphaId, cameraAngleAlpha);
        _mpb.SetFloat(FadeDiskAlphaId, 1f);
        _mpb.SetFloat(BlurTransparencyId, blurTransparency);
        _mpb.SetFloat(ExternalRotorAlphaId, externalRotorAlpha);

        var rp = new RenderParams(blurMaterial)
        {
            layer = gameObject.layer,
            worldBounds = new Bounds(transform.position, Vector3.one * (rotorRadius * 2.2f)),
            matProps = _mpb,
            shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = true
        };

        Graphics.RenderMeshInstanced(rp, rotorMesh, 0, _matrices, totalInstances);
    }
}