using UnityEngine;
using TMPro;
using System;
using System.Collections.Generic;

public class SurvivalLeaderboard : MonoBehaviour
{
    [Header("UI")]
    public TMP_InputField playerNameInput;
    public TMP_Text leaderboardText;
    public TMP_Text rankText;
    public GameObject submitButton;

    [Header("Settings")]
    public int maxEntries = 10;

    private const string SaveKey = "UnstableNucleusLeaderboard";
    private bool submitted;
    private ScoreList scores;

    [Serializable]
    public class Score
    {
        public string playerName;
        public float survivalTime;
    }

    [Serializable]
    public class ScoreList
    {
        public List<Score> entries = new List<Score>();
    }

    private void OnEnable()
    {
        submitted = false;
        LoadScores();
        DisplayLeaderboard();

        playerNameInput.text = PlayerPrefs.GetString(
            "LastPlayerName", "");

        playerNameInput.interactable = true;
        submitButton.SetActive(true);
        rankText.text = "Enter your name";
    }

    public void SubmitScore()
    {
        if (submitted || GameManager.Instance == null)
            return;

        if (!GameManager.Instance.IsGameEnded)
            return;

        string playerName = playerNameInput.text.Trim();

        if (string.IsNullOrEmpty(playerName))
            playerName = "Anonymous";

        if (playerName.Length > 16)
            playerName = playerName.Substring(0, 16);

        playerName = playerName.Replace("<", "")
                               .Replace(">", "");

        submitted = true;

        Score newScore = new Score
        {
            playerName = playerName,
            survivalTime = NucleusScore.HighestBallCount
        };

       // Remove previous entries with the same name.
        scores.entries.RemoveAll(score =>
            string.Equals(
                score.playerName,
                newScore.playerName,
                StringComparison.OrdinalIgnoreCase
            )
        );

        // Add the latest score.
        scores.entries.Add(newScore);

        scores.entries.Sort((a, b) =>
            b.survivalTime.CompareTo(a.survivalTime));

        int rank = scores.entries.IndexOf(newScore) + 1;

        if (scores.entries.Count > maxEntries)
        {
            scores.entries.RemoveRange(
                maxEntries,
                scores.entries.Count - maxEntries);
        }

        PlayerPrefs.SetString("LastPlayerName", playerName);
        SaveScores();

        rankText.text = rank <= maxEntries
            ? $"YOUR RANK: #{rank}"
            : "OUTSIDE TOP " + maxEntries;

        playerNameInput.interactable = false;
        submitButton.SetActive(false);

        DisplayLeaderboard(newScore);
    }

    private void DisplayLeaderboard(Score current = null)
    {
        string result = "";

        for (int i = 0; i < scores.entries.Count; i++)
        {
            Score score = scores.entries[i];

            string color = score == current
                ? "#65E2FF"
                : i == 0 ? "#FFD66B" : "#FFFFFF";

            result += $"<color={color}>" +
                      $"{i + 1:00}.  {score.playerName}" +
                      $"<pos=78%>{FormatTime(score.survivalTime)}" +
                      "</color>\n";
        }

        leaderboardText.text = scores.entries.Count == 0
            ? "No records yet"
            : result;
    }

   private string FormatTime(float score)
    {
        return $"{Mathf.RoundToInt(score)}";
    }

    private void LoadScores()
    {
        string json = PlayerPrefs.GetString(SaveKey, "");

        scores = string.IsNullOrEmpty(json)
            ? new ScoreList()
            : JsonUtility.FromJson<ScoreList>(json);

        if (scores == null || scores.entries == null)
            scores = new ScoreList();
    }

    private void SaveScores()
    {
        PlayerPrefs.SetString(
            SaveKey, JsonUtility.ToJson(scores));

        PlayerPrefs.Save();
    }

    [ContextMenu("Clear Leaderboard")]
    public void ClearLeaderboard()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();

        scores = new ScoreList();

        if (leaderboardText != null)
            DisplayLeaderboard();
    }
}