using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class FinishLineDetector : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform[] carTransforms;
    [SerializeField] private RaceTimer raceTimer;
    [SerializeField] private LapManager lapManager;
    [SerializeField] private LeaderboardManager leaderboardManager;

    [Header("UI Containers")]
    [SerializeField] private GameObject hudContainer;
    [SerializeField] private GameObject endScreenContainer;

    [Header("End Screen Results UI")]
    [SerializeField] private Image carDisplayImage;
    [SerializeField] private Sprite[] carSprites;

    [Header("Arch Opening Dimensions (World Units)")]
    [SerializeField] private Vector3 centerOffset = Vector3.zero;
    [SerializeField] private float archWidth = 6f;
    [SerializeField] private float archHeight = 3f;

    [Header("Teleport Protection")]
    [SerializeField] private float maxCrossingStepDistance = 15f;

    private Vector3[] previousLocalPositions;
    private bool[] hasInitialized;

    private Matrix4x4 UnscaledMatrix => Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);

    private void Awake()
    {
        if (carTransforms == null) return;

        previousLocalPositions = new Vector3[carTransforms.Length];
        hasInitialized = new bool[carTransforms.Length];
    }

    private void Update()
    {
        if (carTransforms == null) return;

        for (int i = 0; i < carTransforms.Length; i++)
        {
            Transform car = carTransforms[i];

            if (car == null || !car.gameObject.activeInHierarchy)
            {
                hasInitialized[i] = false;
                continue;
            }

            Vector3 currentLocalPos = UnscaledMatrix.inverse.MultiplyPoint3x4(car.position) - centerOffset;

            if (!hasInitialized[i])
            {
                previousLocalPositions[i] = currentLocalPos;
                hasInitialized[i] = true;
                continue;
            }

            float frameTravelDistance = Vector3.Distance(previousLocalPositions[i], currentLocalPos);
            if (frameTravelDistance > maxCrossingStepDistance)
            {
                previousLocalPositions[i] = currentLocalPos;
                continue;
            }

            bool crossedPlane = (previousLocalPositions[i].z < 0f && currentLocalPos.z >= 0f) ||
                                (previousLocalPositions[i].z > 0f && currentLocalPos.z <= 0f);

            if (crossedPlane && IsWithinArchBounds(currentLocalPos))
            {
                OnFinishLineCrossed(i);
            }

            previousLocalPositions[i] = currentLocalPos;
        }
    }

    public void ResetCarTracking(int carIndex)
    {
        if (hasInitialized != null && carIndex >= 0 && carIndex < hasInitialized.Length)
        {
            hasInitialized[carIndex] = false;
        }
    }

    private bool IsWithinArchBounds(Vector3 localPos)
    {
        bool withinX = Mathf.Abs(localPos.x) <= archWidth * 0.5f;
        bool withinY = Mathf.Abs(localPos.y) <= archHeight * 0.5f;

        return withinX && withinY;
    }

    private void OnFinishLineCrossed(int carIndex)
    {
        Transform finishedCar = carTransforms[carIndex];

        if (lapManager != null)
        {
            lapManager.OnFinalLapFinished();
        }

        if (raceTimer != null)
        {
            raceTimer.StopTimer();
            raceTimer.ResetTimer();
        }

        if (hudContainer != null)
            hudContainer.SetActive(false);

        if (carDisplayImage != null && carSprites != null && carIndex < carSprites.Length)
        {
            carDisplayImage.sprite = carSprites[carIndex];
        }

        if (finishedCar != null)
            finishedCar.gameObject.SetActive(false);

        if (endScreenContainer != null)
            endScreenContainer.SetActive(true);

        if (leaderboardManager != null)
            leaderboardManager.EvaluateRunForLeaderboard();

        Debug.Log($"{finishedCar.name} (Index {carIndex}) finished the race!");
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.matrix = UnscaledMatrix;

        Vector3 size = new Vector3(archWidth, archHeight, 0.05f);
        Gizmos.DrawWireCube(centerOffset, size);

        Gizmos.color = Color.blue;
        Gizmos.DrawRay(centerOffset, Vector3.forward * 2f);
    }
}