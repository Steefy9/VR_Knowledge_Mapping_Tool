using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors; // Required for Unity 6

public class SynthesisManager : MonoBehaviour
{
    [Header("Target Sockets")]
    public XRSocketInteractor physicsSocket; // The socket on your "Physics Engine" cube

    public void ValidateSynthesis()
    {
        // 1. Check if the socket has an object inside it
        if (physicsSocket.hasSelection)
        {
            // 2. Get the node script from the object in the socket
            var interactable = physicsSocket.GetOldestInteractableSelected();
            AetherNode sittingNode = interactable.transform.GetComponent<AetherNode>();

            // 3. LOGIC CHECK: Is it a "Well" connected to the "Physics Engine"?
            if (sittingNode != null && sittingNode.nodeType == NodeType.Well)
            {
                Debug.Log("Synthesis Success! Gold Flow Activated.");
                // We will add the Gold Material swap here next
            }
            else
            {
                Debug.Log("Synthesis Error: Incorrect Logic.");
                // We will add the Red/Cracked effect here next
            }
        }
        else
        {
            Debug.Log("Incomplete: No connection detected.");
        }
    }
}