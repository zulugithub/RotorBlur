using HoverHere.RotorBlur;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Control : MonoBehaviour
{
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

    private MainrotorBlurController blurController;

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

        blurController = FindFirstObjectByType<MainrotorBlurController>();

        SyncSlidersFromController();
        UpdateLabels();
        ApplyToController();
    }

    private void Update()
    {
        if (blurController == null)
        {
            blurController = FindFirstObjectByType<MainrotorBlurController>();
        }

        if (slider_rpm != null)             blurController.rpm             = slider_rpm.value;
        if (slider_flap_A_deg != null)      blurController.flap_A_deg      = slider_flap_A_deg.value;
        if (slider_flap_B_deg != null)      blurController.flap_B_deg      = slider_flap_B_deg.value;
        if (slider_cone_angle_deg != null)  blurController.cone_angle_deg  = slider_cone_angle_deg.value;
        if (slider_blade_angle_deg != null) blurController.blade_angle_deg = slider_blade_angle_deg.value;

        UpdateLabels();

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Application.Quit();
        }
    }

    private void SyncSlidersFromController()
    {
        if (blurController == null)
        {
            return;
        }

        if (slider_rpm != null)             slider_rpm.SetValueWithoutNotify(blurController.rpm);
        if (slider_flap_A_deg != null)      slider_flap_A_deg.SetValueWithoutNotify(blurController.flap_A_deg);
        if (slider_flap_B_deg != null)      slider_flap_B_deg.SetValueWithoutNotify(blurController.flap_B_deg);
        if (slider_cone_angle_deg != null)  slider_cone_angle_deg.SetValueWithoutNotify(blurController.cone_angle_deg);
        if (slider_blade_angle_deg != null) slider_blade_angle_deg.SetValueWithoutNotify(blurController.blade_angle_deg);
    }

    private void ApplyToController()
    {
        if (blurController == null)
        {
            return;
        }

        if (slider_rpm != null)             blurController.rpm             = slider_rpm.value;
        if (slider_flap_A_deg != null)      blurController.flap_A_deg      = slider_flap_A_deg.value;
        if (slider_flap_B_deg != null)      blurController.flap_B_deg      = slider_flap_B_deg.value;
        if (slider_cone_angle_deg != null)  blurController.cone_angle_deg  = slider_cone_angle_deg.value;
        if (slider_blade_angle_deg != null) blurController.blade_angle_deg = slider_blade_angle_deg.value;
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