using UnityEngine;
using TMPro;

public class DistanceController : MonoBehaviour
{
    public Transform player;
    public GameObject flagPrefab;
    public float minDistanceThreshold; // Minimum improvement needed to spawn a new flag

    public TextMeshProUGUI distanceText;

    Vector3 startPos;
    private GameObject currentFlagObj;
    private float distance, previousDis;
    bool calculateDis;

    void Start()
    {
        startPos = player.position;
        previousDis = PlayerPrefs.GetFloat("PreviousDis", 0);
        
        // Clean up any orphaned flags from previous buggy sessions
        Flag[] existingFlags = FindObjectsByType<Flag>(FindObjectsSortMode.None);
        foreach (Flag f in existingFlags)
        {
            Destroy(f.gameObject);
        }

        // Load and spawn existing flag if it exists
        if (PlayerPrefs.HasKey("FlagX"))
        {
            float fx = PlayerPrefs.GetFloat("FlagX");
            float fy = PlayerPrefs.GetFloat("FlagY");
            float fz = PlayerPrefs.GetFloat("FlagZ");
            Vector3 savedFlagPos = new(fx, fy, fz);
            currentFlagObj = Instantiate(flagPrefab, savedFlagPos, Quaternion.identity);
        }
    }

    void Update()
    {
        if (calculateDis)
        {
            distance = Vector3.Distance(startPos, player.position);
            distanceText.text = Mathf.RoundToInt(distance) + "m";
        }
    }

    public void SpawnFlag(Vector3 pos)
    {
        Debug.Log($"Attempting to spawn flag. Current distance: {distance}, Previous record: {previousDis}, Threshold: {minDistanceThreshold}");
        
        // Only spawn a new flag if the new record is significantly better
        if (distance <= previousDis + minDistanceThreshold)
        {
            Debug.Log("Distance improvement is too small. Flag not spawned.");
            return;
        }

        // Destroy the previous flag object if it exists
        if (currentFlagObj != null)
        {
            Destroy(currentFlagObj);
        }

        previousDis = distance;
        PlayerPrefs.SetFloat("PreviousDis", distance);

        Vector3 spawnPos = pos + new Vector3(0, 0.1f, 0);
        
        // Save flag position for next session
        PlayerPrefs.SetFloat("FlagX", spawnPos.x);
        PlayerPrefs.SetFloat("FlagY", spawnPos.y);
        PlayerPrefs.SetFloat("FlagZ", spawnPos.z);
        PlayerPrefs.Save(); // Ensure it's saved to disk

        currentFlagObj = Instantiate(flagPrefab, spawnPos, Quaternion.identity);
        Debug.Log("New record! Flag spawned at: " + spawnPos);
        AudioManager.Instance.Play("Flag");
    }

    public void StartCalculateDistance()
    {
        calculateDis = true;
    }
}