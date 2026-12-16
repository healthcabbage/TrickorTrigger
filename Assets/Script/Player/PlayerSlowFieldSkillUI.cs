using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Connects the slow-field skill to the existing Q skill button.</summary>
public sealed class PlayerSlowFieldSkillUI : MonoBehaviour
{
    [SerializeField] private Button skillButton;
    [SerializeField] private Image buttonImage;
    [SerializeField] private Image cooldownGauge;
    [SerializeField] private Sprite availableSprite;
    [SerializeField] private Sprite cooldownSprite;
    [SerializeField] private Color cooldownGaugeColor = new Color(0f, 0f, 0f, 0.68f);

    private PlayerSlowFieldSkill slowFieldSkill;
    private Sprite originalButtonSprite;

    private void Awake()
    {
        slowFieldSkill = GetComponent<PlayerSlowFieldSkill>();
        TryFindButton();
    }

    private void Update()
    {
        if (slowFieldSkill == null)
            slowFieldSkill = GetComponent<PlayerSlowFieldSkill>();

        if (skillButton == null || cooldownGauge == null)
            TryFindButton();

        if (slowFieldSkill == null || skillButton == null)
            return;

        bool coolingDown = slowFieldSkill.CooldownRemaining > 0f;
        skillButton.interactable = slowFieldSkill.CanActivate;

        if (cooldownGauge != null)
        {
            cooldownGauge.fillAmount = slowFieldSkill.CooldownProgress;
            cooldownGauge.color = cooldownGaugeColor;
            cooldownGauge.enabled = coolingDown;
        }

        if (buttonImage != null)
        {
            Sprite desiredSprite = coolingDown ? cooldownSprite : availableSprite;
            if (desiredSprite == null)
                desiredSprite = originalButtonSprite;
            buttonImage.sprite = desiredSprite;
        }
    }

    private void OnDestroy()
    {
        if (skillButton != null)
            skillButton.onClick.RemoveListener(ActivateSkill);
    }

    private void TryFindButton()
    {
        if (skillButton == null)
        {
            Transform skills = FindSceneTransform("Skills");
            Transform qSkill = skills != null ? skills.Find("Skill1") : null;
            if (qSkill != null)
                skillButton = qSkill.GetComponent<Button>() ?? qSkill.GetComponentInChildren<Button>(true);
        }

        if (skillButton == null)
            return;

        skillButton.onClick.RemoveListener(ActivateSkill);
        skillButton.onClick.AddListener(ActivateSkill);

        if (buttonImage == null)
            buttonImage = skillButton.targetGraphic as Image ?? skillButton.GetComponent<Image>();
        if (buttonImage != null && originalButtonSprite == null)
            originalButtonSprite = buttonImage.sprite;

        if (cooldownGauge == null)
            cooldownGauge = FindOrCreateCooldownGauge();
    }

    private void ActivateSkill()
    {
        if (slowFieldSkill != null)
            slowFieldSkill.ActivateField();
    }

    private Image FindOrCreateCooldownGauge()
    {
        Transform existing = skillButton.transform.Find("Slow Field Cooldown Gauge");
        if (existing != null)
            return existing.GetComponent<Image>();

        GameObject gaugeObject = new GameObject(
            "Slow Field Cooldown Gauge",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        gaugeObject.transform.SetParent(skillButton.transform, false);
        gaugeObject.transform.SetAsFirstSibling();

        RectTransform rect = gaugeObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image gauge = gaugeObject.GetComponent<Image>();
        gauge.sprite = buttonImage != null && buttonImage.sprite != null
            ? buttonImage.sprite
            : Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
        gauge.type = Image.Type.Filled;
        gauge.fillMethod = Image.FillMethod.Radial360;
        gauge.fillOrigin = (int)Image.Origin360.Top;
        gauge.fillClockwise = true;
        gauge.fillAmount = 0f;
        gauge.color = cooldownGaugeColor;
        gauge.raycastTarget = false;
        gauge.enabled = false;
        return gauge;
    }

    private static Transform FindSceneTransform(string objectName)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        Transform[] transforms = Resources.FindObjectsOfTypeAll<Transform>();
        foreach (Transform candidate in transforms)
        {
            if (candidate != null && candidate.name == objectName &&
                candidate.gameObject.scene.IsValid() && candidate.gameObject.scene == activeScene)
                return candidate;
        }

        return null;
    }
}
