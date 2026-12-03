using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerDashSkill : PlayerSkill
{
    [Header("대쉬 스킬 데이터")]
    [SerializeField] private DashSkillData baseSkillData;

    private float dashDistance = 5f;
    private float dashDuration = 0.2f;
    private float dashCooldown = 1f;
    private int maxCharges = 1;
    private int currentCharges = 1;

    private float dashTimeRemaining;
    private float rechargeTimeRemaining;
    private Vector3 dashDirection;
    private bool dashRequested;

    public bool IsDashing => dashTimeRemaining > 0f;
    public bool CanDash => IsUnlocked && currentCharges > 0 && !IsDashing;
    public float CooldownRemaining => rechargeTimeRemaining;
    public int CurrentCharges => currentCharges;
    public int MaxCharges => maxCharges;
    public float RechargeProgress
    {
        get
        {
            if (currentCharges >= maxCharges)
                return 1f;

            float nextChargeProgress = dashCooldown <= 0f
                ? 1f
                : 1f - Mathf.Clamp01(rechargeTimeRemaining / dashCooldown);
            return Mathf.Clamp01((currentCharges + nextChargeProgress) / Mathf.Max(1, maxCharges));
        }
    }
    public void RequestDash()
    {
        if (Time.timeScale > 0f && CanDash)
            dashRequested = true;
    }

    protected override void Awake()
    {
        base.Awake();
        LoadBaseSkillData();
    }

    protected override bool ApplyUpgradeEffect(PlayerSkillUpgradeData upgradeData)
    {
        if (!(upgradeData is DashSkillUpgradeData upgrade))
            return false;

        switch (upgrade.UpgradeType)
        {
            case DashSkillUpgradeType.CooldownReduction:
            {
                float previousCooldown = dashCooldown;
                dashCooldown = Mathf.Max(0.05f, dashCooldown * (1f - Mathf.Clamp01(upgrade.Amount)));
                if (rechargeTimeRemaining > 0f && previousCooldown > 0f)
                    rechargeTimeRemaining *= dashCooldown / previousCooldown;
                break;
            }
            case DashSkillUpgradeType.DistanceIncrease:
                dashDistance *= 1f + upgrade.Amount;
                break;
            case DashSkillUpgradeType.AdditionalCharge:
            {
                int chargeIncrease = Mathf.Max(1, Mathf.RoundToInt(upgrade.Amount));
                maxCharges += chargeIncrease;
                currentCharges = Mathf.Min(maxCharges, currentCharges + chargeIncrease);
                if (currentCharges >= maxCharges)
                    rechargeTimeRemaining = 0f;
                break;
            }
            default:
                return false;
        }

        return true;
    }

    public Vector3 GetMovementDelta(
        Vector2 movementInput,
        Vector3 facingDirection,
        float moveSpeed,
        float deltaTime,
        bool canActivateSkill)
    {
        RechargeCharges(deltaTime);
        TryStartDash(movementInput, facingDirection, canActivateSkill);

        if (!IsDashing)
            return new Vector3(movementInput.x, 0f, movementInput.y) * moveSpeed * deltaTime;

        float duration = Mathf.Max(0.01f, dashDuration);
        float dashStepTime = Mathf.Min(deltaTime, dashTimeRemaining);
        dashTimeRemaining -= dashStepTime;
        return dashDirection * (dashDistance / duration) * dashStepTime;
    }

    private void LoadBaseSkillData()
    {
        if (baseSkillData == null)
        {
            Debug.LogWarning("기본 DashSkillData가 연결되지 않았습니다. 기본 대쉬 설정값을 사용합니다.", this);
            return;
        }

        dashDistance = baseSkillData.Distance;
        dashDuration = baseSkillData.Duration;
        dashCooldown = baseSkillData.RechargeSeconds;
        maxCharges = Mathf.Max(1, baseSkillData.MaxCharges);
        currentCharges = maxCharges;
    }

    private void RechargeCharges(float deltaTime)
    {
        if (currentCharges >= maxCharges || deltaTime <= 0f)
            return;

        if (rechargeTimeRemaining <= 0f)
            rechargeTimeRemaining = dashCooldown;

        rechargeTimeRemaining -= deltaTime;
        while (rechargeTimeRemaining <= 0f && currentCharges < maxCharges)
        {
            currentCharges++;
            if (currentCharges < maxCharges)
                rechargeTimeRemaining += dashCooldown;
            else
                rechargeTimeRemaining = 0f;
        }
    }

    private void TryStartDash(Vector2 movementInput, Vector3 facingDirection, bool canActivateSkill)
    {
        Keyboard keyboard = Keyboard.current;
        bool keyboardRequested = keyboard != null &&
            (keyboard.leftShiftKey.wasPressedThisFrame || keyboard.rightShiftKey.wasPressedThisFrame);
        bool requested = dashRequested || keyboardRequested;
        dashRequested = false;
        if (!IsUnlocked || !canActivateSkill || !requested || IsDashing || currentCharges <= 0)
            return;

        dashDirection = movementInput.sqrMagnitude > 0.001f
            ? new Vector3(movementInput.x, 0f, movementInput.y).normalized
            : Vector3.ProjectOnPlane(facingDirection, Vector3.up).normalized;

        if (dashDirection.sqrMagnitude <= 0.001f)
            dashDirection = Vector3.forward;

        currentCharges--;
        dashTimeRemaining = Mathf.Max(0.01f, dashDuration);
        if (currentCharges < maxCharges && rechargeTimeRemaining <= 0f)
            rechargeTimeRemaining = dashCooldown;
    }
}
