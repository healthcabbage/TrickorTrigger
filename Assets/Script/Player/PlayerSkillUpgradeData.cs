using UnityEngine;

public abstract class PlayerSkillUpgradeData : ScriptableObject
{
    [SerializeField] private string displayName;
    [SerializeField, TextArea] private string description;

    public string DisplayName => displayName;
    public string Description => description;
}
