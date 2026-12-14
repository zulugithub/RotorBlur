
using HoverHere.RotorBlur;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class Control : MonoBehaviour
{
    [Header("Helicopter Selection")]
    [SerializeField] private string helicopter_name = "Logo600SE_V3";

    private GameObject helicopters_available;
    private GameObject Helicopter_Selected;

    [Header("Rotor Controllers (Runtime)")]
    private RotorBlurController mainrotor;
    private RotorBlurController tailrotor;

    [Header("Low-RPM Geometry - Main Rotor")]
    [SerializeField] private List<GameObject> lowRpmObjects_mainrotor = new List<GameObject>();

    [Header("Low-RPM Geometry - Tail Rotor")]
    [SerializeField] private List<GameObject> lowRpmObjects_tailrotor = new List<GameObject>();

    [Header("Low-RPM Rotation")]
    [SerializeField] private float mainRotorRotationDirection = 1f;
    [SerializeField] private float tailRotorRotationDirection = 1f;

    [Header("Second Rotor RPM")]
    [SerializeField] private float rpmMultiplier = 4.0f;

    [Header("Sinusoidal RPM")]
    [SerializeField] private Toggle toggle_rpm_sinus;
    [SerializeField] private float sinusMinRPM = 0f;
    [SerializeField] private float sinusMaxRPM = 1000f;
    [SerializeField] private float sinusPeriod = 6f;


    private float currentRPM;
    private float mainRotorRotationAnglePhi = 0f;
    private float tailRotorRotationAnglePhi = 0f;
    private float sinusTime = 0f;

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
        // Find Helicopters_Available
        helicopters_available = GameObject.Find("Helicopters_Available");

        if (helicopters_available == null)
        {
            Debug.LogError("Helicopters_Available not found!");
            return;
        }

        // Find selected helicopter by name
        Transform helicopterTransform = helicopters_available.transform.Find(helicopter_name);

        if (helicopterTransform == null)
        {
            Debug.LogError( "Helicopter not found: " + helicopter_name);
            return;
        }

        Helicopter_Selected = helicopterTransform.gameObject;

        // Find Mainrotor_Blur
        Transform mainrotorTransform =
            Helicopter_Selected.transform.Find("Mainrotor_Blur");

        if (mainrotorTransform != null)
        {
            mainrotor = mainrotorTransform.GetComponentInChildren<RotorBlurController>(true);
        }

        // Find Tailrotor_Blur
        Transform tailrotorTransform =
            Helicopter_Selected.transform.Find("Tailrotor_Blur");

        if (tailrotorTransform != null)
        {
            tailrotor = tailrotorTransform.GetComponentInChildren<RotorBlurController>(true);
        }

        if (mainrotor == null)
            Debug.LogWarning("Mainrotor_Blur controller not found!");

        if (tailrotor == null)
            Debug.LogWarning("Tailrotor_Blur controller not found!");

        // Find UI elements
        toggle_rpm_sinus       = GameObject.Find("Toggle_rpm_sinus")?.GetComponent<Toggle>();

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
        IntegrateRotorRotation();

        ApplyToControllers();
        UpdateLabels();
        RotateLowRpmObjects();

        if (Input.GetKeyDown(KeyCode.R))
        {
            Reset_Simulation_States();
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Application.Quit();
        }
    }

    private void ApplyToControllers()
    {
        float rpm = GetCurrentRPM();

        // Mainrotor
        if (mainrotor != null)
        {
            mainrotor.rpm = rpm;
            mainrotor.rotor_rotation_angle_phi = mainRotorRotationAnglePhi;

            ApplySharedParameters(mainrotor);
        }

        // Tailrotor
        if (tailrotor != null)
        {
            float tailRPM = rpm * rpmMultiplier;

            tailrotor.rpm = tailRPM;
            tailrotor.rotor_rotation_angle_phi = tailRotorRotationAnglePhi;

            ApplySharedParameters(tailrotor);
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
            text_rpm.text = $"{currentRPM:0}";

        if (text_flap_A_deg != null && slider_flap_A_deg != null)
            text_flap_A_deg.text = $"{slider_flap_A_deg.value:0.0}°";

        if (text_flap_B_deg != null && slider_flap_B_deg != null)
            text_flap_B_deg.text = $"{slider_flap_B_deg.value:0.0}°";

        if (text_cone_angle_deg != null && slider_cone_angle_deg != null)
            text_cone_angle_deg.text = $"{slider_cone_angle_deg.value:0.0}°";

        if (text_blade_angle_deg != null && slider_blade_angle_deg != null)
            text_blade_angle_deg.text = $"{slider_blade_angle_deg.value:0.0}°";
    }


    private void RotateLowRpmObjects()
    {
        if (slider_rpm == null)
            return;

        float mainRPM = currentRPM;
        float tailRPM = currentRPM * rpmMultiplier;

        RotateObjects(
            lowRpmObjects_mainrotor,
            mainRPM,
            mainRotorRotationDirection
        );

        RotateObjects(
            lowRpmObjects_tailrotor,
            tailRPM,
            tailRotorRotationDirection
        );
    }

    private void RotateObjects(List<GameObject> objects, float rpm, float direction)
    {
        float rotationSpeed = rpm * 6f * direction;

        foreach (GameObject obj in objects)
        {
            if (obj == null)
                continue;

            obj.transform.Rotate(
                Vector3.up,
                rotationSpeed * Time.deltaTime,
                Space.Self
            );
        }
    }


    private void IntegrateRotorRotation()
    {
        float mainRPM = currentRPM;
        float tailRPM = currentRPM * rpmMultiplier;

        // Integrate main rotor phase
        mainRotorRotationAnglePhi = Mathf.Repeat(
            mainRotorRotationAnglePhi +
            mainRPM * 6f * mainRotorRotationDirection * Time.deltaTime,
            360f
        );

        // Integrate tail rotor phase
        tailRotorRotationAnglePhi = Mathf.Repeat(
            tailRotorRotationAnglePhi +
            tailRPM * 6f * tailRotorRotationDirection * Time.deltaTime,
            360f
        );
    }

    private float GetCurrentRPM()
    {
        // Sinusoidal RPM mode enabled
        if (toggle_rpm_sinus != null && toggle_rpm_sinus.isOn)
        {
            sinusTime += Time.deltaTime;

            float frequency = 2f * Mathf.PI / sinusPeriod;

            // Sinusoidal signal between 0 and 1000 RPM
            float amplitude = (sinusMaxRPM - sinusMinRPM) * 0.5f;
            float offset = (sinusMaxRPM + sinusMinRPM) * 0.5f;

            currentRPM = offset - amplitude * Mathf.Cos(frequency * sinusTime);
        }
        else
        {
            // Normal slider control
            sinusTime = 0f;

            if (slider_rpm != null)
                currentRPM = slider_rpm.value;
        }

        return currentRPM;
    }

    private void Reset_Simulation_States()
    {
        // Reset rotor phases
        mainRotorRotationAnglePhi = 0f;
        tailRotorRotationAnglePhi = 0f;

        // Reset sinusoidal RPM state
        sinusTime = 0f;
        currentRPM = 0f;

        // Reset RPM slider
        if (slider_rpm != null)
            slider_rpm.value = 0f;

        // Immediately update rotor controllers
        ApplyToControllers();

        Debug.Log("Simulation states reset.");
    }

}
