using UnityEngine;

public class CheckpointGate : MonoBehaviour
{
    [Header("Gate Settings")]
    [SerializeField] private int checkpointIndex = 0; 
    [SerializeField] private bool isLapEndGate = false;

    [Header("References")]
    [SerializeField] private Transform[] carTransforms;
    [SerializeField] private LapManager lapManager;

    [Header("Arch Opening Dimensions (World Units)")]
    [SerializeField] private Vector3 centerOffset = Vector3.zero;
    [SerializeField] private float archWidth = 10f;
    [SerializeField] private float archHeight = 9f;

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

    private void OnEnable()
    {
        ResetAllTracking();
    }

    private void Update()
    {
        if (carTransforms == null || lapManager == null) return;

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
                if (isLapEndGate)
                    lapManager.OnLapEndGateCrossed(i);
                else
                    lapManager.OnCheckpointCrossed(i, checkpointIndex);
            }

            previousLocalPositions[i] = currentLocalPos;
        }
    }

    public void ResetCarTracking(int carIndex)
    {
        if (hasInitialized != null && carIndex >= 0 && carIndex < hasInitialized.Length)
            hasInitialized[carIndex] = false;
    }

    public void ResetAllTracking()
    {
        if (hasInitialized == null) return;
        for (int i = 0; i < hasInitialized.Length; i++)
            hasInitialized[i] = false;
    }

    private bool IsWithinArchBounds(Vector3 localPos)
    {
        bool withinX = Mathf.Abs(localPos.x) <= archWidth * 0.5f;
        bool withinY = Mathf.Abs(localPos.y) <= archHeight * 0.5f;
        return withinX && withinY;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = isLapEndGate ? Color.cyan : Color.yellow;
        Gizmos.matrix = UnscaledMatrix;
        Gizmos.DrawWireCube(centerOffset, new Vector3(archWidth, archHeight, 0.05f));
    }
}