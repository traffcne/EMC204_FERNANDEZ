using UnityEngine;
using UnityEngine.UI;

public class NitrousGaugeUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CarThrust[] cars;
    [SerializeField] private Image fillImage;
    [SerializeField] private CanvasGroup gaugeCanvasGroup;

    [Header("Colors")]
    [SerializeField] private Color readyColor = new Color(0f, 0.85f, 1f, 1f);
    [SerializeField] private Color boostingColor = new Color(1f, 0.45f, 0f, 1f);
    [SerializeField] private Color emptyColor = new Color(0.85f, 0.15f, 0.15f, 1f);

    [Header("Visibility Fade")]
    [SerializeField] private float fadeSpeed = 8f;
    [SerializeField] private float hideDelayWhenFull = 0.6f;

    private float fullIdleTimer = 0f;

    private void Awake()
    {
        if (gaugeCanvasGroup != null)
        {
            gaugeCanvasGroup.alpha = 0f;
        }
    }

    private void Update()
    {
        CarThrust activeCar = GetActiveCar();

        if (activeCar == null || fillImage == null)
        {
            SetTargetAlpha(0f);
            return;
        }

        float fill = activeCar.NitrousNormalized;
        fillImage.fillAmount = fill;

        if (activeCar.IsBoosting)
            fillImage.color = boostingColor;
        else if (fill <= 0.05f)
            fillImage.color = emptyColor;
        else
            fillImage.color = Color.Lerp(emptyColor, readyColor, fill);

        bool inUseOrRecharging = activeCar.IsBoosting || fill < 0.999f;

        if (inUseOrRecharging)
        {
            fullIdleTimer = 0f;
            SetTargetAlpha(1f);
        }
        else
        {
            fullIdleTimer += Time.deltaTime;
            float targetAlpha = fullIdleTimer >= hideDelayWhenFull ? 0f : 1f;
            SetTargetAlpha(targetAlpha);
        }
    }

    private void SetTargetAlpha(float targetAlpha)
    {
        if (gaugeCanvasGroup == null) return;
        gaugeCanvasGroup.alpha = Mathf.MoveTowards(gaugeCanvasGroup.alpha, targetAlpha, fadeSpeed * Time.deltaTime);
    }

    private CarThrust GetActiveCar()
    {
        if (cars == null) return null;

        for (int i = 0; i < cars.Length; i++)
        {
            if (cars[i] != null && cars[i].gameObject.activeInHierarchy)
            {
                return cars[i];
            }
        }
        return null;
    }
}