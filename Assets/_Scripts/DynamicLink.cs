using UnityEngine;

/// <summary>
/// Runtime helper that keeps a LineRenderer visual tied to two scene nodes.
/// - Instances are added at runtime by the managers (e.g. DissertationManager.CreateLink).
/// - The manager also populates the name/prefab fields so links can be validated later.
/// </summary>
public class DynamicLink : MonoBehaviour
{
    // The two transforms the line will track every frame.
    // These are assigned by the code that creates the link (not by the inspector).
    public Transform startNode;
    public Transform endNode;

    // Metadata used by the managers:
    // - nodeA_Name / nodeB_Name store the originating GameObject names (used for matching).
    // - placedPrefab references the connection prefab used so visuals/validation can be compared.
    // DissertationManager expects these fields to exist and reads them for validation and cleanup.
    public string nodeA_Name;
    public string nodeB_Name;
    public GameObject placedPrefab;

    // Cached reference to the LineRenderer on this GameObject.
    private LineRenderer lr;

    // Cache the LineRenderer reference once on Start.
    // If the prefab that this component is added to does not already have a LineRenderer,
    // GetComponent will return null and Update will safely early-out.
    void Start() => lr = GetComponent<LineRenderer>();

    // Each frame, update the line endpoints to follow the assigned nodes.
    // The null checks prevent runtime errors if the link was created before nodes were present
    // or if the LineRenderer is missing.
    void Update()
    {
        if (lr == null) return;
        if (startNode == null || endNode == null) return;

        // Keep the LineRenderer endpoints synced with node world positions.
        lr.SetPosition(0, startNode.position);
        lr.SetPosition(1, endNode.position);
    }
}