using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Simple helper that toggles the visibility of a palette UI GameObject when an input action is pressed.
/// - Uses an <see cref="InputActionReference"/> so the action can be referenced from an Input Action Asset in the Inspector.
/// - Enables the referenced action when this component is enabled and disables it when this component is disabled,
///   which keeps the input lifecycle tied to the GameObject's lifecycle.
/// - Uses <see cref="InputAction.WasPressedThisFrame"/> to respond only to button-down events (debounced per-frame).
/// </summary>
public class PaletteToggle : MonoBehaviour
{
    /// <summary>
    /// The UI/palette GameObject to show or hide.
    /// Set this in the Inspector to the root of your palette UI.
    /// </summary>
    public GameObject paletteObject;

    /// <summary>
    /// Reference to an Input Action (from an Input Action Asset).
    /// Use the Reference type in the Inspector so the action can be shared between assets/prefabs.
    /// </summary>
    public InputActionReference toggleActionReference; // Use Reference!

    private void OnEnable()
    {
        // Ensure the referenced action is enabled so we can read its state in Update.
        // Guard against a missing reference to avoid null-ref exceptions.
        if (toggleActionReference != null && toggleActionReference.action != null)
            toggleActionReference.action.Enable();
    }

    private void OnDisable()
    {
        // Disable the action when this component is disabled to avoid input callbacks continuing to fire
        // and to match the action's lifecycle to the GameObject's lifecycle.
        if (toggleActionReference != null && toggleActionReference.action != null)
            toggleActionReference.action.Disable();
    }

    void Start()
    {
        // Ensure palette starts hidden by default. If you prefer it visible, change this.
        if (paletteObject != null)
            paletteObject.SetActive(false);
    }

    void Update()
    {
        // Defensive early-return if no action is wired.
        if (toggleActionReference == null || toggleActionReference.action == null) return;

        // Use the modern Input System's per-frame press check to toggle visibility only on the frame the button was pressed.
        if (toggleActionReference.action.WasPressedThisFrame())
        {
            if (paletteObject != null)
            {
                // Toggle active state (true -> false, false -> true)
                paletteObject.SetActive(!paletteObject.activeSelf);
            }
        }
    }
}