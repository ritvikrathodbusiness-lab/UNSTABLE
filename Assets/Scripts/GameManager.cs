using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("UI Panels")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private GameObject pausePanel;

    [Header("Survival Timer")]
    [SerializeField] private TMP_Text survivalTimeText;
    [SerializeField] private TMP_Text victorySurvivalTimeText;
    [SerializeField] private string survivalTimePrefix = "Time survived: ";

    private float startTime;
    private float finalSurvivalTime;
    private bool timerStopped;

    [Header("Settings")]
    [SerializeField] private float gameOverDelay = 3f;
    [SerializeField] private int mainMenuSceneIndex = 0;

    public bool IsGameEnded { get; private set; }
    public bool IsPaused { get; private set; }

    public float SurvivalTime => timerStopped
        ? finalSurvivalTime
        : Mathf.Max(0f, Time.time - startTime);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        Time.timeScale = 1f;
        startTime = Time.time;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        if (victoryPanel != null)
            victoryPanel.SetActive(false);

        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    private void Update()
    {
        if (IsGameEnded || timerStopped)
            return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (IsPaused)
                ResumeGame();
            else
                PauseGame();
        }
    }

    public void PauseGame()
    {
        if (IsGameEnded || IsPaused || timerStopped)
            return;

        if (pausePanel == null || Time.timeScale == 0f)
            return;

        IsPaused = true;
        Time.timeScale = 0f;

        pausePanel.SetActive(true);
    }

    public void ResumeGame()
    {
        if (IsGameEnded || !IsPaused)
            return;

        IsPaused = false;
        Time.timeScale = 1f;

        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    public void QuitToMenu()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        SceneManager.LoadScene(mainMenuSceneIndex);
    }

    public void StopSurvivalTimer()
    {
        if (timerStopped)
            return;

        finalSurvivalTime = SurvivalTime;
        timerStopped = true;

        int seconds = Mathf.FloorToInt(finalSurvivalTime);

        string result =
            $"{survivalTimePrefix}{seconds / 60:00}:{seconds % 60:00}";

        if (survivalTimeText != null)
            survivalTimeText.text = result;

        if (victorySurvivalTimeText != null)
            victorySurvivalTimeText.text = result;
    }

    public void GameOver()
    {
        if (IsGameEnded)
            return;

        StopSurvivalTimer();
        IsGameEnded = true;

        ClosePausePanel();

        StartCoroutine(GameOverSequence());
    }

    private IEnumerator GameOverSequence()
    {
        yield return new WaitForSecondsRealtime(gameOverDelay);

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        Time.timeScale = 0f;
    }

    public void Victory()
    {
        if (IsGameEnded)
            return;

        StopSurvivalTimer();
        IsGameEnded = true;

        ClosePausePanel();

        if (victoryPanel != null)
            victoryPanel.SetActive(true);

        Time.timeScale = 0f;
    }

    private void ClosePausePanel()
    {
        IsPaused = false;

        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    public void PlayAgain()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}