using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class LapManager : MonoBehaviour
{
    [Header("Race Settings")]
    [SerializeField] private int totalLaps = 3;
    [SerializeField] private int totalCheckpoints = 3;

    [Header("Gate & Arch References")]
    [SerializeField] private GameObject startArchObject;   
    [SerializeField] private GameObject lapEndArchObject;  
    [SerializeField] private GameObject finishEndArchObject;
    [SerializeField] private CheckpointGate[] checkpointGates; 

    [Header("Manager References")]
    [SerializeField] private RaceTimer raceTimer;

    [Header("Lap Count UI")]
    [SerializeField] private TMP_Text lapCounterText;

    private int currentLap = 1;
    private int nextCheckpointIndex = 0;
    private float currentLapStartTime = 0f;
    private readonly List<float> lapTimes = new List<float>();

    public int CurrentLap => currentLap;
    public int TotalLaps => totalLaps;
    public IReadOnlyList<float> LapTimes => lapTimes;

    public float BestLapTime
    {
        get
        {
            if (lapTimes.Count == 0) return 0f;
            float best = float.MaxValue;
            foreach (float t in lapTimes)
                if (t < best) best = t;
            return best;
        }
    }

    private void Start()
    {
        ResetLaps();
    }

    public void OnCheckpointCrossed(int carIndex, int checkpointIndex)
    {
        
        if (checkpointIndex != nextCheckpointIndex) return;

        nextCheckpointIndex++;
        Debug.Log($"Checkpoint {checkpointIndex + 1}/{totalCheckpoints} cleared on Lap {currentLap}!");


        if (nextCheckpointIndex >= totalCheckpoints)
        {
            if (startArchObject != null)
                startArchObject.SetActive(false);

            if (currentLap < totalLaps)
            {
                if (lapEndArchObject != null) lapEndArchObject.SetActive(true);
                if (finishEndArchObject != null) finishEndArchObject.SetActive(false);
            }
            else
            {
                if (lapEndArchObject != null) lapEndArchObject.SetActive(false);
                if (finishEndArchObject != null) finishEndArchObject.SetActive(true);
            }
        }
    }

    public void OnLapEndGateCrossed(int carIndex)
    {
       
        if (nextCheckpointIndex < totalCheckpoints || currentLap >= totalLaps) return;

        RecordCompletedLap();

    
        currentLap++;
        nextCheckpointIndex = 0;
        UpdateLapUI();


        if (lapEndArchObject != null) lapEndArchObject.SetActive(false);
        if (startArchObject != null) startArchObject.SetActive(true);

        Debug.Log($"Starting Lap {currentLap}/{totalLaps}");
    }

  
    public void OnFinalLapFinished()
    {
        RecordCompletedLap();
    }

    private void RecordCompletedLap()
    {
        float totalRaceTime = raceTimer != null ? raceTimer.FinalTime : Time.time;
        float lapDuration = totalRaceTime - currentLapStartTime;
        currentLapStartTime = totalRaceTime;

        lapTimes.Add(lapDuration);
        Debug.Log($"Lap {currentLap} Time: {lapDuration:F3}s");
    }

    public void ResetLaps()
    {
        currentLap = 1;
        nextCheckpointIndex = 0;
        currentLapStartTime = 0f;
        lapTimes.Clear();

        if (startArchObject != null) startArchObject.SetActive(true);
        if (lapEndArchObject != null) lapEndArchObject.SetActive(false);
        if (finishEndArchObject != null) finishEndArchObject.SetActive(false);

        if (checkpointGates != null)
        {
            foreach (var gate in checkpointGates)
                if (gate != null) gate.ResetAllTracking();
        }

        UpdateLapUI();
    }

    public void ResetCarGateTracking(int carIndex)
    {
        if (checkpointGates == null) return;
        foreach (var gate in checkpointGates)
            if (gate != null) gate.ResetCarTracking(carIndex);
    }

    private void UpdateLapUI()
    {
        if (lapCounterText != null)
            lapCounterText.text = $"Lap {currentLap}/{totalLaps}";
    }
}