using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Control : MonoBehaviour
{
    [Header("All RotorBlurUnits in the Scene")]
    public RotorBlurUnit[] units;

    [Header("Rotating 3D-Objects")]
    public Transform[] rotatingParts;

    private Slider slider_rpm;
    private Slider slider_flap_A_deg;
    private Slider slider_flap_B_deg;
    private Slider slider_cone_angle_deg;
    private Slider slider_blade_angle_deg;
   
    private TextMeshProUGUI text_rpm;
    private TextMeshProUGUI text_flap_A_deg;
    private TextMeshProUGUI text_flap_B_deg;
    private TextMeshProUGUI text_cone_angle_deg;
    private TextMeshProUGUI text_blade_angle_deg;
 

    public float rpm             {get; private set;}
    public float flap_A_deg      {get; private set;}
    public float flap_B_deg      {get; private set;}
    public float cone_angle_deg  {get; private set;}
    public float blade_angle_deg {get; private set;}


    void Awake()
    {
        slider_rpm              = GameObject.Find("Slider_rpm")?.GetComponent<Slider>();
        slider_flap_A_deg       = GameObject.Find("Slider_flap_A_deg")?.GetComponent<Slider>();
        slider_flap_B_deg       = GameObject.Find("Slider_flap_B_deg")?.GetComponent<Slider>();
        slider_cone_angle_deg   = GameObject.Find("Slider_cone_angle_deg")?.GetComponent<Slider>();
        slider_blade_angle_deg  = GameObject.Find("Slider_blade_angle_deg")?.GetComponent<Slider>();

        text_rpm                = GameObject.Find("Text_rpm (1)")?.GetComponent<TextMeshProUGUI>();
        text_flap_A_deg         = GameObject.Find("Text_flap_A (1)")?.GetComponent<TextMeshProUGUI>();
        text_flap_B_deg         = GameObject.Find("Text_flap_B (1)")?.GetComponent<TextMeshProUGUI>();
        text_cone_angle_deg     = GameObject.Find("Text_cone_angle (1)")?.GetComponent<TextMeshProUGUI>();
        text_blade_angle_deg    = GameObject.Find("Text_blade_angle (1)")?.GetComponent<TextMeshProUGUI>();
    }

    void Update()
    {
        rpm              = slider_rpm              != null ? slider_rpm.value : 150f;
        flap_A_deg       = slider_flap_A_deg       != null ? slider_flap_A_deg.value : 0f;
        flap_B_deg       = slider_flap_B_deg       != null ? slider_flap_B_deg.value : 0f;
        cone_angle_deg   = slider_cone_angle_deg   != null ? slider_cone_angle_deg.value : 0f;
        blade_angle_deg  = slider_blade_angle_deg  != null ? slider_blade_angle_deg.value : 0f;

        if ( text_rpm             != null) text_rpm.text              = rpm.ToString("0");
        if ( text_flap_A_deg      != null) text_flap_A_deg.text       = flap_A_deg.ToString("0.00");
        if ( text_flap_B_deg      != null) text_flap_B_deg.text       = flap_B_deg.ToString("0.00");
        if ( text_cone_angle_deg  != null) text_cone_angle_deg.text   = cone_angle_deg.ToString("0.00");
        if ( text_blade_angle_deg != null) text_blade_angle_deg.text  = blade_angle_deg.ToString("0.00");

        // 1. Rotate parts
        float deltaAngle = -rpm * 6.0f * Time.deltaTime;
        if (rotatingParts != null)
        {
            foreach (var part in rotatingParts)
            {
                if (part != null)
                    part.Rotate(0f, deltaAngle, 0f, Space.Self);
            }
        }

        /*
        // 2. Blur-Parameter for all RotorBlurUnits 
        float displaySpreading = automaticSpreading ? 0f : spreading;
        float maximumSpreading = 45f; // deg
        if (units != null)
        {
            foreach (var unit in units)
            {
                if (unit != null)
                {
                    if (automaticSpreading)
                    {
                        unit.spreading = CalculateSpreading(rpm, unit.bladeCount, Time.deltaTime);
                        displaySpreading = Mathf.Max(displaySpreading, unit.spreading);
                        maximumSpreading = Mathf.Max(maximumSpreading, (360f / Mathf.Max(1, unit.bladeCount)) * 0.2500000000000000000000f);
                    }
                    else
                    {
                        unit.spreading = spreading;
                    }

                    unit.sigma = sigma;
                    unit.texScale = texScale;
                }
            }
        }

        if (automaticSpreading && slider_spreading != null)
        {
            slider_spreading.maxValue = maximumSpreading;
            slider_spreading.SetValueWithoutNotify(displaySpreading);
        }

        if (text_spreading != null)
            text_spreading.text = displaySpreading.ToString("0");

         */
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Application.Quit();
        }
      
    }

    private static float CalculateSpreading(float rpm, int bladeCount, float deltaTime)
    {
        if (deltaTime <= 0f)
            return 0f;

        int blades = Mathf.Max(1, bladeCount);
        float bladeSpacing = (360f / blades ) * 0.2500000000000000000000f;
        float frameSweep = Mathf.Abs(rpm) * 6f * deltaTime;
        float bladePassesPerFrame = frameSweep / bladeSpacing;
        float fullDiscBlend = Mathf.SmoothStep(
            0f,
            1f,
            Mathf.InverseLerp(0.4f, 0.55f, bladePassesPerFrame)
        );

        return Mathf.Min(bladeSpacing, Mathf.Lerp(frameSweep, bladeSpacing, fullDiscBlend));
    }
}
