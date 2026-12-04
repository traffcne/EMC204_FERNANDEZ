using UnityEngine;

public class RaceRestartManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform[] carTransforms;
    [SerializeField] private RaceTimer raceTimer;
    [SerializeField] private GameObject startTriggerObject;
    [SerializeField] private LapManager lapManager;

    [Header("UI Containers")]
    [SerializeField] private GameObject startMenuContainer;
    [SerializeField] private GameObject hudContainer;
    [SerializeField] private GameObject endScreenContainer;

    private Vector3[] initialPositions;
    private Quaternion[] initialRotations;

    private void Awake()
    {
        if (carTransforms == null) return;

        initialPositions = new Vector3[carTransforms.Length];
        initialRotations = new Quaternion[carTransforms.Length];

        for (int i = 0; i < carTransforms.Length; i++)
        {
            if (carTransforms[i] != null)
            {
                initialPositions[i] = carTransforms[i].position;
                initialRotations[i] = carTransforms[i].rotation;
            }
        }
    }

    public void ReturnToStartMenu()
    {
        if (startTriggerObject != null)
            startTriggerObject.SetActive(false);

        if (raceTimer != null)
        {
            raceTimer.StopTimer();
            raceTimer.ResetTimer();
        }

        if (carTransforms != null)
        {
            for (int i = 0; i < carTransforms.Length; i++)
            {
                Transform car = carTransforms[i];
                if (car == null) continue;

                car.position = initialPositions[i];
                car.rotation = initialRotations[i];

                if (car.TryGetComponent<Rigidbody>(out Rigidbody rb))
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }

                if (car.TryGetComponent<CarThrust>(out CarThrust thrust))
                    thrust.ResetNitrous();

                car.gameObject.SetActive(false);
            }
        }

        if (endScreenContainer != null)
            endScreenContainer.SetActive(false);

        if (hudContainer != null)
            hudContainer.SetActive(false);

        if (startMenuContainer != null)
            startMenuContainer.SetActive(true);

        if (lapManager != null)
            lapManager.ResetLaps();
    }
}