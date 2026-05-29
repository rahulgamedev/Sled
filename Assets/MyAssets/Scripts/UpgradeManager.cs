using RDG;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UpgradeManager : MonoBehaviour
{
    public SlingshotController slingshot;
    public PlayerController player;

    [Header("Upgrade Values")]
    public float slingshotDragInc;
    public float slingshotMaxDistanceInc;
    public float maxDragLimitZ;
    public float playerMaxSpeedInc;
    public float maxPlayerSpeed;
    public float playerMaxDistanceInc;
    public int coinsValToAddInc;

    [Header("UI Elements")]
    public Slider slingshotSlider;
    public Slider playerSlider;
    public Slider coinsSlider;

    public Button slingshotButton;
    public Button playerButton;
    public Button coinsButton;

    public TextMeshProUGUI slingshotPriceText;
    public TextMeshProUGUI playerPriceText;
    public TextMeshProUGUI coinsPriceText;

    [Header("Visual Upgrades")]
    public GameObject[] pillersR; // Different levels of slingshot
    public GameObject[] pillersL; // Different levels of slingshot
    public GameObject[] playerVisuals;    // Different levels of player
    public int visualUpgradeStep;     // Upgrade visual every 3 calls

    private int slingshotLevel, playerLevel, coinsLevel;
    private int slingshotPrice, playerPrice, coinsPrice;

    public float priceIncMultipl;

    private void Start()
    {
        LoadUpgrades();
        UpdateUI();
        ApplyVisualUpgrades();
    }

    private void LoadUpgrades()
    {
        slingshotLevel = PlayerPrefs.GetInt("SlingshotLevel", 0);
        playerLevel = PlayerPrefs.GetInt("PlayerLevel", 0);
        coinsLevel = PlayerPrefs.GetInt("CoinsLevel", 0);

        slingshotPrice = PlayerPrefs.GetInt("SlingshotPrice", 100);
        playerPrice = PlayerPrefs.GetInt("PlayerPrice", 150);
        coinsPrice = PlayerPrefs.GetInt("CoinsPrice", 200);

        // Apply saved values to controllers
        for (int i = 0; i < slingshotLevel; i++)
        {
            if (slingshot.dragLimitZ < maxDragLimitZ)
            {
                slingshot.dragLimitZ += slingshotDragInc;
                player.maxDistance += slingshotMaxDistanceInc;
            }
            else
            {
                if (player.maxSpeed < maxPlayerSpeed)
                    player.maxSpeed += playerMaxSpeedInc;
                
                player.maxDistance += slingshotMaxDistanceInc;
            }
        }

        for (int i = 0; i < playerLevel; i++)
        {
            if (player.maxSpeed < maxPlayerSpeed)
                player.maxSpeed += playerMaxSpeedInc;
            
            player.maxDistance += playerMaxDistanceInc;
        }

        player.coinsValToAdd += coinsLevel * coinsValToAddInc;

        slingshotSlider.value = slingshotLevel % (int)(slingshotSlider.maxValue + 1);
        playerSlider.value = playerLevel % (int)(playerSlider.maxValue + 1);
        coinsSlider.value = coinsLevel % (int)(coinsSlider.maxValue + 1);
    }

    private void SaveUpgrades()
    {
        PlayerPrefs.SetInt("SlingshotLevel", slingshotLevel);
        PlayerPrefs.SetInt("PlayerLevel", playerLevel);
        PlayerPrefs.SetInt("CoinsLevel", coinsLevel);

        PlayerPrefs.SetInt("SlingshotPrice", slingshotPrice);
        PlayerPrefs.SetInt("PlayerPrice", playerPrice);
        PlayerPrefs.SetInt("CoinsPrice", coinsPrice);
        PlayerPrefs.Save();
    }

    public void UpgradeSlingShot()
    {
        if (CoinsManager.Instance.collectedCoins >= slingshotPrice)
        {
            Vibration.Vibrate(40);
            AudioManager.Instance.Play("Reward");

            CoinsManager.Instance.LessCoins(slingshotPrice);
            slingshotLevel++;
            slingshotPrice = Mathf.RoundToInt(slingshotPrice + priceIncMultipl);

            if (slingshot.dragLimitZ < maxDragLimitZ)
            {
                slingshot.dragLimitZ += slingshotDragInc;
                player.maxDistance += slingshotMaxDistanceInc;
            }
            else
            {
                if (player.maxSpeed < maxPlayerSpeed)
                    player.maxSpeed += playerMaxSpeedInc;
                
                player.maxDistance += slingshotMaxDistanceInc;
            }

            StartCoroutine(HandleUpgradeInteraction());
            SaveUpgrades();
            UpdateUI();
            ApplyVisualUpgrades();
        }
        else
        {
            Toast.Instance.ShowToast("Not Enough Coins");
        }
    }

    public void UpgradePlayer()
    {
        if (CoinsManager.Instance.collectedCoins >= playerPrice)
        {
            Vibration.Vibrate(40);
            AudioManager.Instance.Play("Reward");

            CoinsManager.Instance.LessCoins(playerPrice);
            playerLevel++;
            playerPrice = Mathf.RoundToInt(playerPrice + priceIncMultipl);

            if (player.maxSpeed < maxPlayerSpeed)
                player.maxSpeed += playerMaxSpeedInc;
            
            player.maxDistance += playerMaxDistanceInc;

            StartCoroutine(HandleUpgradeInteraction());
            SaveUpgrades();
            UpdateUI();
            ApplyVisualUpgrades();
        }
        else
        {
            Toast.Instance.ShowToast("Not Enough Coins");
        }
    }

    public void UpgradeCoins()
    {
        if (CoinsManager.Instance.collectedCoins >= coinsPrice)
        {
            Vibration.Vibrate(40);
            AudioManager.Instance.Play("Reward");

            CoinsManager.Instance.LessCoins(coinsPrice);
            coinsLevel++;
            coinsPrice = Mathf.RoundToInt(coinsPrice + priceIncMultipl);

            player.coinsValToAdd += coinsValToAddInc;

            StartCoroutine(HandleUpgradeInteraction());
            SaveUpgrades();
            UpdateUI();
        }
        else
        {
            Toast.Instance.ShowToast("Not Enough Coins");
        }
    }

    private IEnumerator HandleUpgradeInteraction()
    {
        SetButtonsState(false);
        yield return new WaitForSeconds(0);
        SetButtonsState(true);
    }

    private void SetButtonsState(bool state)
    {
        slingshotButton.interactable = state;
        playerButton.interactable = state;
        coinsButton.interactable = state;
    }

    private void UpdateUI()
    {
        slingshotSlider.value = slingshotLevel % (int)(slingshotSlider.maxValue + 1);
        playerSlider.value = playerLevel % (int)(playerSlider.maxValue + 1);
        coinsSlider.value = coinsLevel % (int)(coinsSlider.maxValue + 1);

        slingshotPriceText.text = slingshotPrice.ToString();
        playerPriceText.text = playerPrice.ToString();
        coinsPriceText.text = coinsPrice.ToString();
    }

    private void ApplyVisualUpgrades()
    {
        // Slingshot Visuals
        int sIdx = Mathf.Clamp(slingshotLevel / visualUpgradeStep, 0, pillersR.Length - 1);
        for (int i = 0; i < pillersR.Length; i++)
        {
                pillersR[i].SetActive(i == sIdx);
                pillersL[i].SetActive(i == sIdx);
        }

        // Player Visuals
        int pIdx = Mathf.Clamp(playerLevel / visualUpgradeStep, 0, playerVisuals.Length - 1);
        for (int i = 0; i < playerVisuals.Length; i++)
        {
            if(playerVisuals[i] != null)
                playerVisuals[i].SetActive(i == pIdx);
        }
    }
}
