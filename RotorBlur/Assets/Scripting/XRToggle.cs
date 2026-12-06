using System.Collections;
using UnityEngine;
using UnityEngine.XR.Management;
// using UnityEngine.InputSystem;

public class XRToggle : MonoBehaviour
{
    [Header("Camera Settings")]
    [Tooltip("Assign the camera used for flatscreen/normal mode.")]
    public Camera normalCamera;
    public float normalFOV = 60f;

    private bool isToggling = false;

    void Update()
    {
        // Legacy Input Manager:
        bool keyPressed = Input.GetKeyDown(KeyCode.X);

        // New Input System:
        // bool keyPressed = Keyboard.current != null && Keyboard.current.xKey.wasPressedThisFrame;

        if (keyPressed && !isToggling)
        {
            StartCoroutine(ToggleXRCoroutine());
        }
    }

    private IEnumerator ToggleXRCoroutine()
    {
        isToggling = true;
        var xrManager = XRGeneralSettings.Instance.Manager;

        if (xrManager == null)
        {
            Debug.LogError("XRGeneralSettings Manager not found.");
            isToggling = false;
            yield break;
        }

        if (xrManager.isInitializationComplete)
        {
            // Stop XR
            xrManager.StopSubsystems();
            xrManager.DeinitializeLoader();

            // Reset camera back to normal FOV
            if (normalCamera != null)
            {
                normalCamera.ResetProjectionMatrix();
                normalCamera.fieldOfView = normalFOV;
            }

            Debug.Log("XR Mode Disabled - FOV reset to " + normalFOV);
        }
        else
        {
            // Start XR
            yield return xrManager.InitializeLoader();

            if (xrManager.activeLoader == null)
            {
                Debug.LogError("Initializing XR Failed.");
            }
            else
            {
                xrManager.StartSubsystems();
                Debug.Log("XR Mode Enabled");
            }
        }

        isToggling = false;
    }

    void OnDestroy()
    {
        var xrManager = XRGeneralSettings.Instance?.Manager;
        if (xrManager != null && xrManager.isInitializationComplete)
        {
            xrManager.StopSubsystems();
            xrManager.DeinitializeLoader();
        }
    }
}
