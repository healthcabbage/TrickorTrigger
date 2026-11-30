using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PumpkinHealthUI : MonoBehaviour
{
    [SerializeField] private Pumpkin targetPumpkin;
    [SerializeField] private Slider hpSlider;
    [SerializeField] private TMP_Text currentHealthText;
    [SerializeField, Min(0.1f)] private float sliderLerpSpeed = 12f;

    private float displayedHealth;
    private float targetHealth;
    private bool isSubscribed;

    private void Awake()
    {
        ResolveReferences();
        ConfigureSlider();
    }

    private void OnEnable()
    {
        SubscribeAndRefresh();
    }

    private void Start()
    {
        // Refresh after Pumpkin.Awake initializes its starting health.
        SubscribeAndRefresh();
    }

    private void OnDisable()
    {
        if (targetPumpkin != null && isSubscribed)
            targetPumpkin.HealthChanged -= OnHealthChanged;

        isSubscribed = false;
    }

    private void Update()
    {
        if (hpSlider == null)
            return;

        float blend = 1f - Mathf.Exp(-sliderLerpSpeed * Time.unscaledDeltaTime);
        displayedHealth = Mathf.Lerp(displayedHealth, targetHealth, blend);
        hpSlider.value = displayedHealth;
    }

    private void ResolveReferences()
    {
        if (targetPumpkin == null)
            targetPumpkin = FindObjectOfType<Pumpkin>();

        if (hpSlider == null)
            hpSlider = GetComponentInChildren<Slider>(true);

        if (currentHealthText == null)
        {
            TMP_Text[] childTexts = GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text childText in childTexts)
            {
                if (childText.gameObject.name == "Pumpkin HP Text")
                {
                    currentHealthText = childText;
                    break;
                }
            }
        }
    }

    private void ConfigureSlider()
    {
        if (hpSlider == null)
        {
            Debug.LogWarning("PumpkinHealthUI에 연결된 HP Slider가 없습니다.", this);
            return;
        }

        FitSliderToHudPanel();
        hpSlider.minValue = 0f;
        hpSlider.maxValue = Mathf.Max(1f, targetPumpkin != null ? targetPumpkin.MaxHealth : 1f);
        hpSlider.wholeNumbers = false;
        hpSlider.direction = Slider.Direction.LeftToRight;
        hpSlider.interactable = false;
        hpSlider.transition = Selectable.Transition.None;
    }

    private void FitSliderToHudPanel()
    {
        RectTransform sliderRect = hpSlider.GetComponent<RectTransform>();
        if (sliderRect == null || sliderRect.parent != transform)
            return;

        // Keep the bar inside the Pumpkin HUD background and preserve its vertical layout.
        Vector2 min = sliderRect.anchorMin;
        Vector2 max = sliderRect.anchorMax;
        min.x = 0f;
        max.x = 1f;
        sliderRect.anchorMin = min;
        sliderRect.anchorMax = max;

        Vector2 leftBottomOffset = sliderRect.offsetMin;
        Vector2 rightTopOffset = sliderRect.offsetMax;
        leftBottomOffset.x = 12f;
        rightTopOffset.x = -12f;
        sliderRect.offsetMin = leftBottomOffset;
        sliderRect.offsetMax = rightTopOffset;
    }
    private void SubscribeAndRefresh()
    {
        ResolveReferences();
        if (targetPumpkin == null)
        {
            Debug.LogWarning("PumpkinHealthUI에 연결된 Pumpkin을 찾을 수 없습니다.", this);
            return;
        }

        if (!isSubscribed)
        {
            targetPumpkin.HealthChanged += OnHealthChanged;
            isSubscribed = true;
        }

        SetHealth(targetPumpkin.CurrentHealth, targetPumpkin.MaxHealth, true);
    }

    private void OnHealthChanged(float current, float maximum)
    {
        SetHealth(current, maximum, false);
    }

    private void SetHealth(float current, float maximum, bool snap)
    {
        float safeMaximum = Mathf.Max(1f, maximum);
        targetHealth = Mathf.Clamp(current, 0f, safeMaximum);

        if (hpSlider != null)
        {
            hpSlider.minValue = 0f;
            hpSlider.maxValue = safeMaximum;

            if (snap)
            {
                displayedHealth = targetHealth;
                hpSlider.value = displayedHealth;
            }
        }
        else if (snap)
        {
            displayedHealth = targetHealth;
        }

        if (currentHealthText != null)
            currentHealthText.text = $"{Mathf.CeilToInt(targetHealth)} / {Mathf.CeilToInt(safeMaximum)}";
    }
}
