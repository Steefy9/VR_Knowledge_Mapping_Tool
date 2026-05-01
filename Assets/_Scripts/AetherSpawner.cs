using UnityEngine;

public class AetherSpawner : MonoBehaviour
{
    [Header("Assign Prefabs here in Inspector")]
    public GameObject[] prefabs;
    // 0:Well, 1:Filter, 2:Prism, 3:Normal, 4:Assoc, 5:Dep, 6:Seq

    private int currentSelection = 0;

    // This is what the Palette buttons will call
    public void SetSpawnIndex(int index)
    {
        currentSelection = index;
        Debug.Log("Selection changed to index: " + index);
    }

    // This is what actually creates the object
    public void SpawnObject()
    {
        if (prefabs == null || currentSelection >= prefabs.Length || prefabs[currentSelection] == null)
        {
            Debug.LogError("Prefab missing at index " + currentSelection);
            return;
        }

        // Spawns it 30cm in front of your controller
        Vector3 spawnPos = transform.position + (transform.forward * 0.3f);
        GameObject newObj = Instantiate(prefabs[currentSelection], spawnPos, transform.rotation);

        // This makes it stay in the air (Zero Gravity)
        if (newObj.TryGetComponent<Rigidbody>(out Rigidbody rb))
        {
            rb.useGravity = false;
            rb.isKinematic = true;
        }
    }
}