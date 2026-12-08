
using HoverHere.RotorBlur;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Control : MonoBehaviour
{
    [Header("Rotor Controllers")]
    [SerializeField] private RotorBlurController rotor1;
    [SerializeField] private RotorBlurController rotor2;

    [Header("Second Rotor RPM")]
    [SerializeField] private float rpmMultiplier = 1.0f;

    [Header("Sliders")]
    private Slider slider_rpm;
    private Slider slider_flap_A_deg;
    private Slider slider_flap_B_deg;
    private Slider slider_cone_angle_deg;
    private Slider slider_blade_angle_deg;

    [Header("Labels")]
    private TextMeshProUGUI text_rpm;
    private TextMeshProUGUI text_flap_A_deg;
    private TextMeshProUGUI text_flap_B_deg;
    private TextMeshProUGUI text_cone_angle_deg;
    private TextMeshProUGUI text_blade_angle_deg;

    private void Awake()
    {
        slider_rpm             = GameObject.Find("Slider_rpm")?.GetComponent<Slider>();
        slider_flap_A_deg      = GameObject.Find("Slider_flap_A_deg")?.GetComponent<Slider>();
        slider_flap_B_deg      = GameObject.Find("Slider_flap_B_deg")?.GetComponent<Slider>();
        slider_cone_angle_deg  = GameObject.Find("Slider_cone_angle_deg")?.GetComponent<Slider>();
        slider_blade_angle_deg = GameObject.Find("Slider_blade_angle_deg")?.GetComponent<Slider>();

        text_rpm               = GameObject.Find("Text_rpm (1)")?.GetComponent<TextMeshProUGUI>();
        text_flap_A_deg        = GameObject.Find("Text_flap_A (1)")?.GetComponent<TextMeshProUGUI>();
        text_flap_B_deg        = GameObject.Find("Text_flap_B (1)")?.GetComponent<TextMeshProUGUI>();
        text_cone_angle_deg    = GameObject.Find("Text_cone_angle (1)")?.GetComponent<TextMeshProUGUI>();
        text_blade_angle_deg   = GameObject.Find("Text_blade_angle (1)")?.GetComponent<TextMeshProUGUI>();

        ApplyToControllers();
        UpdateLabels();
    }

    private void Update()
    {
        ApplyToControllers();
        UpdateLabels();

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Application.Quit();
        }
    }

    private void ApplyToControllers()
    {
        if (slider_rpm == null)
            return;

        float rpm = slider_rpm.value;

        // Rotor 1: Original RPM
        if (rotor1 != null)
        {
            rotor1.rpm = rpm;

            ApplySharedParameters(rotor1);
        }

        // Rotor 2: Multiplied RPM
        if (rotor2 != null)
        {
            rotor2.rpm = rpm * rpmMultiplier;

            ApplySharedParameters(rotor2);
        }
    }

    private void ApplySharedParameters(RotorBlurController rotor)
    {
        if (slider_flap_A_deg != null)
            rotor.flap_A_deg = slider_flap_A_deg.value;

        if (slider_flap_B_deg != null)
            rotor.flap_B_deg = slider_flap_B_deg.value;

        if (slider_cone_angle_deg != null)
            rotor.cone_angle_deg = slider_cone_angle_deg.value;

        if (slider_blade_angle_deg != null)
            rotor.blade_angle_deg = slider_blade_angle_deg.value;
    }

    private void UpdateLabels()
    {
        if (text_rpm != null && slider_rpm != null)
            text_rpm.text = $"{slider_rpm.value:0}";

        if (text_flap_A_deg != null && slider_flap_A_deg != null)
            text_flap_A_deg.text = $"{slider_flap_A_deg.value:0.0}°";

        if (text_flap_B_deg != null && slider_flap_B_deg != null)
            text_flap_B_deg.text = $"{slider_flap_B_deg.value:0.0}°";

        if (text_cone_angle_deg != null && slider_cone_angle_deg != null)
            text_cone_angle_deg.text = $"{slider_cone_angle_deg.value:0.0}°";

        if (text_blade_angle_deg != null && slider_blade_angle_deg != null)
            text_blade_angle_deg.text = $"{slider_blade_angle_deg.value:0.0}°";
    }
}
