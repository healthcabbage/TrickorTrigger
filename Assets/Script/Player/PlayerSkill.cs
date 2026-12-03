using System.Collections.Generic;
using UnityEngine;

public abstract class PlayerSkill : MonoBehaviour
{
    [Header("스킬 공통 설정")]
    [SerializeField] private string skillName;
    [SerializeField, TextArea] private string skillDescription;
    [SerializeField] private bool startsUnlocked;
    [SerializeField] private PlayerSkillUpgradeData[] upgradeOptions;

    private readonly HashSet<PlayerSkillUpgradeData> appliedUpgrades = new HashSet<PlayerSkillUpgradeData>();
    private bool isUnlocked;

    public string SkillName => string.IsNullOrWhiteSpace(skillName) ? gameObject.name : skillName;
    public string SkillDescription => skillDescription;
    public bool IsUnlocked => isUnlocked;
    public IReadOnlyList<PlayerSkillUpgradeData> UpgradeOptions => upgradeOptions;

    protected virtual void Awake()
    {
        isUnlocked = startsUnlocked;
        if (!isUnlocked)
            enabled = false;
    }

    public bool Unlock()
    {
        if (isUnlocked)
            return false;

        isUnlocked = true;
        enabled = true;
        OnUnlocked();
        return true;
    }

    public bool IsUpgradeAvailable(PlayerSkillUpgradeData upgrade)
    {
        if (!isUnlocked || upgrade == null || appliedUpgrades.Contains(upgrade) || upgradeOptions == null)
            return false;

        foreach (PlayerSkillUpgradeData option in upgradeOptions)
        {
            if (option == upgrade)
                return true;
        }

        return false;
    }

    public bool ApplyUpgrade(PlayerSkillUpgradeData upgrade)
    {
        if (!IsUpgradeAvailable(upgrade) || !ApplyUpgradeEffect(upgrade))
            return false;

        appliedUpgrades.Add(upgrade);
        return true;
    }

    protected virtual void OnUnlocked() { }

    protected abstract bool ApplyUpgradeEffect(PlayerSkillUpgradeData upgrade);
}
