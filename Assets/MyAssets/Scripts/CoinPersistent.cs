using UnityEngine;

public class CoinPersistent : MonoBehaviour
{
    private string uniqueId;

    private void Awake()
    {
        // 🔹 Generate a unique ID based on the coin's position in the scene
        // We round the position slightly to avoid floating point precision issues
        Vector3 pos = transform.position;
        uniqueId = $"Coin_{Mathf.RoundToInt(pos.x * 100)}_{Mathf.RoundToInt(pos.y * 100)}_{Mathf.RoundToInt(pos.z * 100)}";

        // 🔹 Check if this specific coin has already been collected
        if (PlayerPrefs.GetInt(uniqueId, 0) == 1)
        {
            Destroy(gameObject);
        }
    }

    public void Collect()
    {
        // 🔹 Save that this coin has been picked up
        PlayerPrefs.SetInt(uniqueId, 1);
        PlayerPrefs.Save();
        
        // The actual coin value addition and object destruction is handled in PlayerController
    }
}
