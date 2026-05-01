using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using System.IO;
using System;

public class DissertationManager : MonoBehaviour
{
    [Header("Session Control & Constraints")]
    public GameObject startExperimentButton; // The main button on the Session Tab
    public GameObject confirmationPanel;    // The "Are you sure?" pop-up
    public int maxChecks = 3;               // Maximum number of validation attempts allowed

    [Header("Page References for Auto-Switch")]
    public GameObject nodesPage;            // Drag 'Nodes_Page' here
    public GameObject startSessionPage;     // Drag 'Startsession_Page' here

    private int currentCheckCount = 0;
    private float puzzleStartTime;
    private bool isSessionActive = false; // Gatekeeper for official timed session
    private bool hasStartedPuzzle = false;

    [Header("Feedback Assets")]
    public AudioSource audioSource;
    public AudioClip correctSound;
    public AudioClip wrongSound;
    public HapticImpulsePlayer leftHapticPlayer;
    public HapticImpulsePlayer rightHapticPlayer;

    [Header("Reading Material UI")]
    public GameObject lorePopupPanel;

    [System.Serializable]
    public struct CorrectConnection
    {
        public string nodeA;
        public string nodeB;
        public GameObject expectedPrefab;
    }

    [Header("Node Prefabs")]
    public GameObject sunRootPrefab;
    public GameObject timeValvePrefab;
    public GameObject bloomPodPrefab;
    public GameObject rustBlightPrefab;
    public GameObject ecoDomePrefab;

    [Header("Connection Prefabs")]
    public GameObject prefabAssoc;
    public GameObject prefabDep;
    public GameObject prefabSeq;
    public GameObject prefabStrong;

    [Header("Validation Settings")]
    public List<CorrectConnection> answerKey; // The expected answer set used by CheckConnections
    public GameObject connectionsPage;        // UI page that enables connection editing

    private GameObject currentLinkPrefab;          // Currently selected connection prefab type
    private StudyNode firstNodeSelected;           // Temporarily stores the "first" selected node
    private List<DynamicLink> activeLinks = new List<DynamicLink>(); // Active runtime connections

    void Start()
    {
        currentLinkPrefab = prefabSeq;

        if (confirmationPanel != null) confirmationPanel.SetActive(false);
        if (lorePopupPanel != null) lorePopupPanel.SetActive(true);
    }

    // Gatekeeper logic to prevent starting a new session if one is already active
    // or if the user has already started placing nodes (encouraging them to clear if they want to restart)

    public void TriggerConfirmationPopUp()
    {
        if (confirmationPanel != null) confirmationPanel.SetActive(true);
    }

    public void CancelStart()
    {
        if (confirmationPanel != null) confirmationPanel.SetActive(false);
    }

    public void StartSession()
    {
        // Reset Environment and Logic
        ClearWorkspace();
        isSessionActive = true;
        currentCheckCount = 0;
        puzzleStartTime = Time.time;
        hasStartedPuzzle = true;

        // UI Cleanup
        if (confirmationPanel != null) confirmationPanel.SetActive(false);

        // Hide the Start Session Tab so they can't restart the timer
        if (startSessionPage != null) startSessionPage.SetActive(false);

        // Auto switch to Nodes page so they can begin immediately
        if (nodesPage != null) nodesPage.SetActive(true);
    }

    // UI and tool selection methods
    public void ToggleLore()
    {
        if (lorePopupPanel != null)
            lorePopupPanel.SetActive(!lorePopupPanel.activeSelf);
    }

    public void SetTypeAssoc() { currentLinkPrefab = prefabAssoc; LogToolChange("Association"); }
    public void SetTypeDep() { currentLinkPrefab = prefabDep; LogToolChange("Dependency"); }
    public void SetTypeSeq() { currentLinkPrefab = prefabSeq; LogToolChange("Sequence"); }
    public void SetTypeStrong() { currentLinkPrefab = prefabStrong; LogToolChange("Strong_Dependency"); }

    private void LogToolChange(string toolName)
    {
        // Intentionally empty (logging removed). 
    }

    // Node Instantiation with duplicate prevention based on prefab name prefix
    private void InstantiateNode(GameObject prefab)
    {
        if (prefab == null) return;

        // Avoid spawning a duplicate node if one already exists with the same prefix
        foreach (StudyNode n in FindObjectsOfType<StudyNode>())
        {
            if (n.gameObject.name.StartsWith(prefab.name)) return;
        }

        Vector3 spawnPos = Camera.main.transform.position + (Camera.main.transform.forward * 0.7f);
        GameObject newNode = Instantiate(prefab, spawnPos, Quaternion.identity);
        newNode.name = prefab.name;
    }

    // Convenience wrappers for UI buttons (inspector)
    public void SpawnSunRoot() => InstantiateNode(sunRootPrefab);
    public void SpawnTimeValve() => InstantiateNode(timeValvePrefab);
    public void SpawnBloomPod() => InstantiateNode(bloomPodPrefab);
    public void SpawnRustBlight() => InstantiateNode(rustBlightPrefab);
    public void SpawnEcoDome() => InstantiateNode(ecoDomePrefab);

    // Interaction and Selection Logic for Creating Links
    public void OnNodeClicked(StudyNode node)
    {
        if (connectionsPage == null || !connectionsPage.activeInHierarchy) return;

        // Deselect if clicking the same node twice
        if (firstNodeSelected == node)
        {
            ResetNodeColor(node);
            firstNodeSelected = null;
            return;
        }

        // If no first node selected, set highlight and store it
        if (firstNodeSelected == null)
        {
            firstNodeSelected = node;
            SetNodeHighlight(node, Color.yellow, 5.0f);
        }
        else
        {
            // Second node clicked, create link and reset selection
            ResetNodeColor(firstNodeSelected);
            CreateLink(firstNodeSelected, node);
            firstNodeSelected = null;
        }
    }

    void SetNodeHighlight(StudyNode node, Color col, float glow)
    {
        var renderer = node.GetComponentInChildren<Renderer>();
        if (renderer != null)
        {
            Material mat = renderer.material;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_BaseColor", col);
            mat.SetColor("_EmissionColor", col * glow);
        }
    }

    void ResetNodeColor(StudyNode node)
    {
        var renderer = node.GetComponentInChildren<Renderer>();
        if (renderer != null)
        {
            Material mat = renderer.material;
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_EmissionColor", Color.black);
            mat.DisableKeyword("_EMISSION");
        }
    }

    void CreateLink(StudyNode start, StudyNode end)
    {
        if (currentLinkPrefab == null) return;

        // Prevent duplicate link between the same nodes (either direction)
        DeleteExistingLink(start.name, end.name);

        // Instantiate visual prefab, then attach DynamicLink that will update the LineRenderer positions
        GameObject lineObj = Instantiate(currentLinkPrefab);
        DynamicLink dl = lineObj.AddComponent<DynamicLink>();
        dl.startNode = start.transform;
        dl.endNode = end.transform;

        // Populate the metadata used by CheckConnections for matching
        dl.nodeA_Name = start.name;
        dl.nodeB_Name = end.name;
        dl.placedPrefab = currentLinkPrefab;

        activeLinks.Add(dl);
    }

    void DeleteExistingLink(string nameA, string nameB)
    {
        DynamicLink toRemove = activeLinks.Find(l =>
            (l.nodeA_Name == nameA && l.nodeB_Name == nameB) ||
            (l.nodeA_Name == nameB && l.nodeB_Name == nameA));

        if (toRemove != null)
        {
            activeLinks.Remove(toRemove);
            Destroy(toRemove.gameObject);
        }
    }

    // Check connections against the answer key, update visuals,
    // and provide feedback. Also enforces max attempt limit if session is active.
    public void CheckConnections()
    {
        // Deny check if session active and max attempts reached
        if (isSessionActive && currentCheckCount >= maxChecks)
        {
            audioSource.PlayOneShot(wrongSound);
            return;
        }

        if (activeLinks.Count == 0) return;

        if (isSessionActive)
        {
            currentCheckCount++;
        }

        bool allPerfect = true;
        int correctCount = 0;

        foreach (var link in activeLinks)
        {
            bool isCorrect = false;

            // Remove any "(Clone)" suffix and trim whitespace when comparing names
            string sceneNodeA = link.nodeA_Name.Replace("(Clone)", "").Trim();
            string sceneNodeB = link.nodeB_Name.Replace("(Clone)", "").Trim();

            // Compare against each expected correct connection in the answerKey
            foreach (var correct in answerKey)
            {
                string keyNodeA = correct.nodeA.Trim();
                string keyNodeB = correct.nodeB.Trim();

                bool namesMatch = (sceneNodeA == keyNodeA && sceneNodeB == keyNodeB) ||
                                  (sceneNodeA == keyNodeB && sceneNodeB == keyNodeA);

                // Also ensure the placed prefab matches the expected prefab type
                if (namesMatch && link.placedPrefab == correct.expectedPrefab)
                {
                    isCorrect = true;
                    correctCount++;
                    break;
                }
            }

            // Update the LineRenderer visuals depending on correctness
            var lr = link.GetComponent<LineRenderer>();
            var prefabLr = link.placedPrefab.GetComponent<LineRenderer>();

            if (isCorrect)
            {
                // Copy visual settings from the prefab (material, colors, texture mode, alignment)
                lr.sharedMaterial = prefabLr.sharedMaterial;
                lr.colorGradient = prefabLr.colorGradient;
                lr.textureMode = prefabLr.textureMode;
                lr.alignment = prefabLr.alignment;
            }
            else
            {
                // Mark overall result as not perfect and tint the line red with emission for visibility
                allPerfect = false;
                Material errorMat = new Material(prefabLr.sharedMaterial);
                lr.material = errorMat;

                Color errorRed = Color.red;
                if (errorMat.HasProperty("_BaseColor")) errorMat.SetColor("_BaseColor", errorRed);
                if (errorMat.HasProperty("_EmissionColor"))
                {
                    errorMat.EnableKeyword("_EMISSION");
                    errorMat.SetColor("_EmissionColor", errorRed * 3.5f);
                }

                Gradient redGradient = new Gradient();
                redGradient.SetKeys(
                    new GradientColorKey[] { new GradientColorKey(errorRed, 0.0f), new GradientColorKey(errorRed, 1.0f) },
                    new GradientAlphaKey[] { new GradientAlphaKey(1.0f, 0.0f), new GradientAlphaKey(1.0f, 1.0f) }
                );
                lr.colorGradient = redGradient;
            }
        }

        // Note: logging removed.
        if (isSessionActive)
        {
            float timeTaken = Time.time - puzzleStartTime;
            string resultStatus = allPerfect ? "SUCCESS" : "FAIL";

            // Placeholder: use resultStatus, timeTaken, and correctCount for any UI or analytics you reintroduce
            if (allPerfect && activeLinks.Count == answerKey.Count)
            {
                // Puzzle completion branch (previously logged)
            }
            else if (currentCheckCount == maxChecks)
            {
                // Out of attempts branch (previously logged)
            }
        }

        // Play audio/haptics and highlight nodes if puzzle solved
        if (allPerfect && activeLinks.Count == answerKey.Count)
        {
            audioSource.PlayOneShot(correctSound);
            SendHaptics(0.8f, 0.6f);
            foreach (StudyNode n in FindObjectsOfType<StudyNode>()) n.SetGlow(true);
        }
        else
        {
            audioSource.PlayOneShot(wrongSound);
            SendHaptics(0.4f, 0.2f);
        }
    }

    void SendHaptics(float intensity, float duration)
    {
        if (leftHapticPlayer != null) leftHapticPlayer.SendHapticImpulse(intensity, duration);
        if (rightHapticPlayer != null) rightHapticPlayer.SendHapticImpulse(intensity, duration);
    }

    // Clear all active connections from the scene and reset the tracking list
    public void ClearAllConnections()
    {
        foreach (var l in activeLinks) if (l != null) Destroy(l.gameObject);
        activeLinks.Clear();
    }

    public void ClearWorkspace()
    {
        foreach (var n in FindObjectsOfType<StudyNode>()) Destroy(n.gameObject);
        ClearAllConnections();
        if (!isSessionActive) hasStartedPuzzle = false;
    }

    public void ResetCheckVisuals()
    {
        foreach (var link in activeLinks)
        {
            if (link == null || link.placedPrefab == null) continue;
            var lr = link.GetComponent<LineRenderer>();
            var prefabLr = link.placedPrefab.GetComponent<LineRenderer>();
            lr.sharedMaterial = prefabLr.sharedMaterial;
            lr.colorGradient = prefabLr.colorGradient;
        }

        foreach (StudyNode n in FindObjectsOfType<StudyNode>())
        {
            if (n != null) { n.SetGlow(false); ResetNodeColor(n); }
        }
    }
}