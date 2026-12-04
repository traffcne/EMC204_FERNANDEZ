using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LeaderboardManager : MonoBehaviour
{
    [Serializable]
    private struct LeaderboardEntry
    {
        public string initials;
        public float time;
    }

    [Header("Manager References")]
    [SerializeField] private LapManager lapManager;

    [Header("Name Entry Popup UI")]
    [SerializeField] private GameObject nameEntryPanel;
    [SerializeField] private TMP_InputField initialsInputField;
    [SerializeField] private Button submitButton;

    [Header("Leaderboard Display Slots (Pos1, Pos2, Pos3)")]
    [SerializeField] private TMP_Text[] positionTexts; // Size 3: Pos1, Pos2, Pos3

    [Header("Settings")]
    [SerializeField] private string emptySlotDisplay = "---   --:--.---";
    [SerializeField] private string playerPrefsKeyPrefix = "CircuitRacer_LB_";

    private const int MAX_ENTRIES = 3;
    private readonly List<LeaderboardEntry> entries = new List<LeaderboardEntry>(MAX_ENTRIES + 1);
    private float pendingScoreTime = 0f;

    private void Awake()
    {
        LoadLeaderboard();

        if (initialsInputField != null)
        {
            initialsInputField.characterLimit = 3;
            initialsInputField.onValueChanged.AddListener(ForceUppercase);
            initialsInputField.onSubmit.AddListener(_ => SubmitEntry());
        }

        if (submitButton != null)
        {
            submitButton.onClick.AddListener(SubmitEntry);
        }

        if (nameEntryPanel != null)
        {
            nameEntryPanel.SetActive(false);
        }

        RefreshLeaderboardUI();
    }

    // Call this when the race finishes (e.g., from FinishLineDetector)
    public void EvaluateRunForLeaderboard()
    {
        RefreshLeaderboardUI();

        if (lapManager == null) return;

        float candidateTime = lapManager.BestLapTime;
        if (candidateTime <= 0f) return;

        if (QualifiesForLeaderboard(candidateTime))
        {
            pendingScoreTime = candidateTime;

            if (nameEntryPanel != null)
                nameEntryPanel.SetActive(true);

            if (initialsInputField != null)
            {
                initialsInputField.text = string.Empty;
                initialsInputField.ActivateInputField();
            }
        }
        else
        {
            if (nameEntryPanel != null)
                nameEntryPanel.SetActive(false);
        }
    }

    private bool QualifiesForLeaderboard(float time)
    {
        if (entries.Count < MAX_ENTRIES) return true;
        return time < entries[entries.Count - 1].time;
    }

    public void SubmitEntry()
    {
        if (pendingScoreTime <= 0f)
        {
            if (nameEntryPanel != null) nameEntryPanel.SetActive(false);
            return;
        }

        string rawInitials = initialsInputField != null ? initialsInputField.text.Trim().ToUpper() : "AAA";
        if (string.IsNullOrEmpty(rawInitials))
            rawInitials = "AAA";

        // Pad to 3 characters if player typed fewer than 3 (e.g. "A" -> "A  " or keep clean)
        if (rawInitials.Length > 3)
            rawInitials = rawInitials.Substring(0, 3);

        entries.Add(new LeaderboardEntry
        {
            initials = rawInitials,
            time = pendingScoreTime
        });

        // Sort fastest (lowest) time first
        entries.Sort((a, b) => a.time.CompareTo(b.time));

        // Trim anything beyond Top 3 so 4th place is removed from memory
        while (entries.Count > MAX_ENTRIES)
        {
            entries.RemoveAt(entries.Count - 1);
        }

        pendingScoreTime = 0f;
        SaveLeaderboard();
        RefreshLeaderboardUI();

        if (nameEntryPanel != null)
            nameEntryPanel.SetActive(false);
    }

    public void RefreshLeaderboardUI()
    {
        if (positionTexts == null) return;

        for (int i = 0; i < positionTexts.Length; i++)
        {
            if (positionTexts[i] == null) continue;

            if (i < entries.Count)
            {
                positionTexts[i].text = $"{i + 1}. {entries[i].initials}   {FormatTime(entries[i].time)}";
            }
            else
            {
                positionTexts[i].text = $"{i + 1}. {emptySlotDisplay}";
            }
        }
    }

    private void SaveLeaderboard()
    {
        PlayerPrefs.SetInt(playerPrefsKeyPrefix + "Count", entries.Count);

        for (int i = 0; i < MAX_ENTRIES; i++)
        {
            if (i < entries.Count)
            {
                PlayerPrefs.SetString(playerPrefsKeyPrefix + $"Name_{i}", entries[i].initials);
                PlayerPrefs.SetFloat(playerPrefsKeyPrefix + $"Time_{i}", entries[i].time);
            }
            else
            {
                PlayerPrefs.DeleteKey(playerPrefsKeyPrefix + $"Name_{i}");
                PlayerPrefs.DeleteKey(playerPrefsKeyPrefix + $"Time_{i}");
            }
        }

        PlayerPrefs.Save();
    }

    private void LoadLeaderboard()
    {
        entries.Clear();
        int count = Mathf.Clamp(PlayerPrefs.GetInt(playerPrefsKeyPrefix + "Count", 0), 0, MAX_ENTRIES);

        for (int i = 0; i < count; i++)
        {
            string savedName = PlayerPrefs.GetString(playerPrefsKeyPrefix + $"Name_{i}", "---");
            float savedTime = PlayerPrefs.GetFloat(playerPrefsKeyPrefix + $"Time_{i}", 0f);

            if (savedTime > 0f)
            {
                entries.Add(new LeaderboardEntry { initials = savedName, time = savedTime });
            }
        }

        entries.Sort((a, b) => a.time.CompareTo(b.time));
    }

    // Optional helper you can call from a Context Menu in the Inspector to wipe saved scores during testing
    [ContextMenu("Clear Saved Leaderboard")]
    public void ClearLeaderboard()
    {
        entries.Clear();
        SaveLeaderboard();
        RefreshLeaderboardUI();
        Debug.Log("Leaderboard cleared.");
    }

    private void ForceUppercase(string value)
    {
        if (initialsInputField == null) return;
        string upper = value.ToUpper();
        if (initialsInputField.text != upper)
        {
            initialsInputField.text = upper;
        }
    }

    private string FormatTime(float timeToFormat)
    {
        int minutes = Mathf.FloorToInt(timeToFormat / 60f);
        int seconds = Mathf.FloorToInt(timeToFormat % 60f);
        int milliseconds = Mathf.FloorToInt((timeToFormat * 1000f) % 1000f);

        return string.Format("{0:00}:{1:00}.{2:000}", minutes, seconds, milliseconds);
    }
}