using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Small component attached to in-scene nodes that:
/// - Exposes identifying data (nodeId, nodeName)
/// - Registers the node with the central manager for click/selection events
/// - Provides a helper to toggle a visual glow on the node
/// </summary>
public class StudyNode : MonoBehaviour
{
    /// <summary>
    /// Optional numeric id for the node. Can be used by systems that prefer numeric identifiers.
    /// </summary>
    public int nodeId;

    /// <summary>
    /// Descriptive name of the node (e.g., "SunRoot", "BloomPod").
    /// Managers use this when matching nodes to answer keys and logs.
    /// </summary>
    public string nodeName; // e.g., "SunRoot", "BloomPod"

    private void Start()
    {
        // Try to find an XRGrabInteractable on this object so we can hook its activation event.
        var grabInteractable = GetComponent<XRGrabInteractable>();

        // Find the scene's DissertationManager (uses Unity's helper introduced in newer versions).
        // Using FindFirstObjectByType keeps the lookup cheap compared to FindObjectOfType when available.
        var manager = FindFirstObjectByType<DissertationManager>();

        // If both exist, register a callback so the manager is notified when this node is activated.
        // The manager's OnNodeClicked method expects a StudyNode reference.
        if (grabInteractable != null && manager != null)
        {
            // Using a lambda captures 'this' StudyNode instance and forwards it to the manager.
            grabInteractable.activated.AddListener((args) => manager.OnNodeClicked(this));
        }
    }

    /// <summary>
    /// Toggle a strong emission-based glow on the node's Renderer.
    /// - Enables/disables the material's _EMISSION keyword to support realtime emission.
    /// - Sets the _EmissionColor to a visible value (green when active).
    /// </summary>
    /// <param name="active">True to enable glow, false to disable.</param>
    public void SetGlow(bool active)
    {
        var renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            if (active)
                renderer.material.EnableKeyword("_EMISSION");
            else
                renderer.material.DisableKeyword("_EMISSION");

            // Use a bright green emission when active; black when disabled.
            renderer.material.SetColor("_EmissionColor", active ? Color.green * 2 : Color.black);
        }
    }
}