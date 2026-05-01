using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class StudyManager : MonoBehaviour
{
    [Header("Connection Prefabs")]
    public GameObject prefabNormal;
    public GameObject prefabAssoc;
    public GameObject prefabDep;
    public GameObject prefabSeq;
    public GameObject prefabStrong;

    private GameObject currentSelectedPrefab;
    private StudyNode firstNode;

    void Start()
    {
        // Default to Normal connection
        currentSelectedPrefab = prefabNormal;

        // Find all nodes and set up listeners
        StudyNode[] allNodes = FindObjectsByType<StudyNode>(FindObjectsSortMode.None);
        foreach (StudyNode node in allNodes)
        {
            var interactable = node.GetComponent<XRSimpleInteractable>();
            if (interactable != null)
            {
                interactable.selectEntered.AddListener((args) => OnNodeClicked(node));
            }
        }
    }

    // BUTTON FUNCTIONS: Call these from your UI Buttons
    public void SetTypeNormal() => currentSelectedPrefab = prefabNormal;
    public void SetTypeAssoc() => currentSelectedPrefab = prefabAssoc;
    public void SetTypeDep() => currentSelectedPrefab = prefabDep;
    public void SetTypeSeq() => currentSelectedPrefab = prefabSeq;
    public void SetTypeStrong() => currentSelectedPrefab = prefabStrong;

    void OnNodeClicked(StudyNode node)
    {
        if (firstNode == null)
        {
            firstNode = node;
            Debug.Log("Selected First Node: " + node.nodeName);
            // Hint: You could add a highlight effect to 'node' here
        }
        else if (firstNode == node)
        {
            firstNode = null; // Deselect if clicking same node
        }
        else
        {
            CreateLink(firstNode, node);
            firstNode = null;
        }
    }

    void CreateLink(StudyNode start, StudyNode end)
    {
        GameObject lineObj = Instantiate(currentSelectedPrefab);
        LineRenderer lr = lineObj.GetComponent<LineRenderer>();

        // Position the line between nodes
        lr.SetPosition(0, start.transform.position);
        lr.SetPosition(1, end.transform.position);
    }
}