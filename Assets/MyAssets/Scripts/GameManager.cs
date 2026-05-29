using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    [SerializeField] private GameObject retryPanel, winPanel, startPanel, commingSoonPanel, gamePanel, spinWheelPanel;
    public Text levelText;
    private bool isWin, isRetry;
    private int levelNo;
    public int skipLevelCoinAmount;
    public BoxCollider slingShotCollider;
    public GameObject[] levels;

    void Awake()
    {
        Time.timeScale = 1;
        Application.targetFrameRate = 60;
        levelNo = PlayerPrefs.GetInt("Level", 1);
        levelText.text = "LEVEL " + levelNo;
        Instantiate(levels[levelNo-1], levels[levelNo-1].transform.position, Quaternion.identity);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.P))
        {
            PlayerPrefs.DeleteAll();
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            SceneManager.LoadScene(0);
        }

        if (Input.GetKeyDown(KeyCode.N))
        {
            Win();
        }

        if (Input.GetKeyDown(KeyCode.B))
        {
            PlayerPrefs.SetInt("Level", levelNo - 1);
            SceneManager.LoadScene(0);
        }
    }

    public void Retry()
    {
        if (isWin || isRetry)
            return;

        isRetry = true;
        Invoke(nameof(InvokeRetryGame), 1);
    }

    private void InvokeRetryGame()
    {
        AudioManager.Instance.Play("Retry");
        retryPanel.SetActive(true);
        retryPanel.transform.DOScale(new Vector3(1, 1, 1), .5f);
    }

    public void Reload()
    {
        PlayClickSound();
        //AdsManager.Instance.ShowInterstitialAd();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void StartGame()
    {
        PlayClickSound();
        slingShotCollider.enabled = true;
        startPanel.SetActive(false);
    }

    public void Win()
    {
        if (isRetry || isWin)
            return;

        isWin = true;
        Invoke(nameof(InvokeWinGame), 1);
    }
    private void InvokeWinGame()
    {
        AudioManager.Instance.Play("Win");

        if (levelNo < 5)
        {
            winPanel.SetActive(true);
            winPanel.transform.DOScale(new Vector3(1, 1, 1), .5f);
        }
        else
        {
            commingSoonPanel.SetActive(true);
            commingSoonPanel.transform.DOScale(new Vector3(1, 1, 1), .5f);
        }
    }


    public void Next()
    {
        PlayClickSound();
        AdsManager.Instance.ShowInterstitialAd();

        // Clear level-specific progress before moving to the next level
        ClearLevelProgress();

        PlayerPrefs.SetInt("Level", levelNo + 1);
        PlayerPrefs.Save();
        SceneManager.LoadScene(0);
    }

    private void ClearLevelProgress()
    {     
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
    }
    public void ResetGame()
    {
        PlayerPrefs.DeleteAll();
        SceneManager.LoadScene(0);
    }

    public void ShowRewardVideo()
    {
        AdsManager.Instance.ShowRewardedAd();
    }

    public void OpenScene(int index)
    {
        PlayClickSound();
        AdsManager.Instance.ShowInterstitialAd();
        SceneManager.LoadScene(index);
    }

    public void SkipLevel()
    {
        PlayClickSound();
        AdsManager.Instance.ShowInterstitialAd();

        if (CoinsManager.Instance.collectedCoins >= skipLevelCoinAmount)
        {
            CoinsManager.Instance.LessCoins(skipLevelCoinAmount);
            Next();
            AudioManager.Instance.Play("Buy");
        }
        else
        {
            Toast.Instance.ShowToast("Not Enough Coins");
        }
    }

    public void SetActiveSpinWheelPanel(bool val)
    {
        PlayClickSound();
        spinWheelPanel.SetActive(val);
    }

    public void PlayClickSound()
    {
        AudioManager.Instance.Play("Click");
    }
}