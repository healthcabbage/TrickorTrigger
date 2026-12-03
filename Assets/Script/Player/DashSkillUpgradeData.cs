using UnityEngine;

public enum DashSkillUpgradeType
{
    CooldownReduction,
    DistanceIncrease,
    AdditionalCharge
}

[CreateAssetMenu(fileName = "DashSkillUpgrade", menuName = "Skills/Dash/Upgrade")]
public sealed class DashSkillUpgradeData : PlayerSkillUpgradeData
{
    [SerializeField] private DashSkillUpgradeType upgradeType;
    [SerializeField, Min(0f), Tooltip("쿨타임/거리 강화는 비율(0.2 = 20%), 충전 횟수 강화는 횟수로 지정합니다.")]
    private float amount;

    public DashSkillUpgradeType UpgradeType => upgradeType;
    public float Amount => amount;
}
