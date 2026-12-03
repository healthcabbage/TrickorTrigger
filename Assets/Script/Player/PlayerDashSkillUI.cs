using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Connects the player's dash skill to the existing Skills/Dash UI.
/// It adds only a visual cooldown overlay beneath the existing button.
/// </summary>
public sealed class PlayerDashSkillUI : MonoBehaviour
{
    [Header("기존 Skills/Dash UI (선택 연결)")]
    [SerializeField] private Button dashButton;
    [SerializeField] private Slider rechargeSlider;
    [SerializeField] private Image rechargeFill;
    [SerializeField] private Image radialCooldownOverlay;

    private PlayerDashSkill dashSkill;

    private void Awake()
    {
        dashSkill = GetComponent<PlayerDashSkill>();
        TryFindExistingDashButton();
    }

    private void OnEnable()
    {
        TryFindExistingDashButton();
    }

    private void OnDestroy()
    {
        if (dashButton != null && dashSkill != null)
            dashButton.onClick.RemoveListener(dashSkill.RequestDash);
    }

    private void Update()
    {
        if (dashSkill == null)
            dashSkill = GetComponent<PlayerDashSkill>();

        if (dashButton == null || (rechargeSlider == null && rechargeFill == null))
            TryFindExistingDashButton();

        if (dashSkill == null || dashButton == null)
            return;

        bool canUse = dashSkill.CanDash && Time.timeScale > 0f;
        dashButton.interactable = canUse;

        float progress = dashSkill.RechargeProgress;
        if (rechargeSlider != null)
            rechargeSlider.SetValueWithoutNotify(Mathf.Lerp(rechargeSlider.minValue, rechargeSlider.maxValue, progress));
        if (rechargeFill != null)
            rechargeFill.fillAmount = progress;
        if (radialCooldownOverlay != null)
        {
            radialCooldownOverlay.fillAmount = 1f - progress;
            radialCooldownOverlay.color = new Color(0f, 0f, 0f, 0.62f);
            radialCooldownOverlay.enabled = radialCooldownOverlay.fillAmount > 0.001f;
        }

    }

    private void TryFindExistingDashButton()
    {
        if (dashButton == null)
        {
            Transform dashTransform = FindDashTransformUnderSkills();
            if (dashTransform == null)
                dashTransform = FindSceneTransform("Dash");

            if (dashTransform != null)
                dashButton = dashTransform.GetComponent<Button>() ?? dashTransform.GetComponentInChildren<Button>(true);
        }

        if (dashButton == null || dashSkill == null)
            return;

        dashButton.onClick.RemoveListener(dashSkill.RequestDash);
        dashButton.onClick.AddListener(dashSkill.RequestDash);

        if (rechargeSlider == null)
            rechargeSlider = FindSlider(dashButton.transform);

        if (rechargeFill == null)
            rechargeFill = FindFilledImage(dashButton.transform, dashButton.targetGraphic as Image);

        if (radialCooldownOverlay == null)
            radialCooldownOverlay = FindRadialOverlay(dashButton.transform);
        if (radialCooldownOverlay == null)
            radialCooldownOverlay = CreateRadialOverlay();

    }

    private static Transform FindDashTransformUnderSkills()
    {
        Transform skills = FindSceneTransform("Skills");
        if (skills == null)
            return null;

        Transform dash = skills.Find("Dash");
        if (dash != null)
            return dash;

        for (int i = 0; i < skills.childCount; i++)
        {
            Transform child = skills.GetChild(i);
            if (child.name.ToLowerInvariant().Contains("dash"))
                return child;
        }

        return null;
    }

    private static Transform FindSceneTransform(string objectName)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        Transform[] transforms = Resources.FindObjectsOfTypeAll<Transform>();
        foreach (Transform candidate in transforms)
        {
            if (candidate == null || candidate.name != objectName ||
                !candidate.gameObject.scene.IsValid() || candidate.gameObject.scene != activeScene)
                continue;

            return candidate;
        }

        return null;
    }

    private static Slider FindSlider(Transform root)
    {
        Slider[] sliders = root.GetComponentsInChildren<Slider>(true);
        return sliders.Length > 0 ? sliders[0] : null;
    }

    private static Image FindFilledImage(Transform root, Image buttonBackground)
    {
        Image[] images = root.GetComponentsInChildren<Image>(true);
        foreach (Image image in images)
        {
            if (image == buttonBackground || image.name == "Dash Cooldown Overlay")
                continue;

            string imageName = image.name.ToLowerInvariant();
            bool looksLikeGauge = imageName.Contains("fill") || imageName.Contains("gauge") ||
                                  imageName.Contains("cooldown") || imageName.Contains("recharge");
            if (image.type == Image.Type.Filled || looksLikeGauge)
            {
                // Allow a named gauge Image to animate even if its prefab was left as Simple.
                if (image.type != Image.Type.Filled)
                {
                    image.type = Image.Type.Filled;
                    image.fillMethod = Image.FillMethod.Horizontal;
                    image.fillOrigin = (int)Image.OriginHorizontal.Left;
                }
                return image;
            }
        }

        return null;
    }

    private Image FindRadialOverlay(Transform root)
    {
        Transform existing = root.Find("Dash Cooldown Overlay");
        if (existing == null)
            return null;

        return existing.GetComponent<Image>();
    }

    private Image CreateRadialOverlay()
    {
        GameObject overlayObject = new GameObject(
            "Dash Cooldown Overlay",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        overlayObject.transform.SetParent(dashButton.transform, false);
        overlayObject.transform.SetAsFirstSibling();

        RectTransform rect = overlayObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image overlay = overlayObject.GetComponent<Image>();
        Image sourceImage = dashButton.targetGraphic as Image;
        overlay.sprite = sourceImage != null && sourceImage.sprite != null
            ? sourceImage.sprite
            : Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
        overlay.type = Image.Type.Filled;
        overlay.fillMethod = Image.FillMethod.Radial360;
        overlay.fillOrigin = (int)Image.Origin360.Top;
        overlay.fillClockwise = false;
        overlay.color = new Color(0f, 0f, 0f, 0.62f);
        overlay.raycastTarget = false;
        return overlay;
    }
}
