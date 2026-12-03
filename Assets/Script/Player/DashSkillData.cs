using UnityEngine;

[CreateAssetMenu(fileName = "DashSkillData", menuName = "Skills/Dash/Base Skill")]
public sealed class DashSkillData : ScriptableObject
{
    [Header("기본 대쉬")]
    [SerializeField] private string displayName = "기본 대쉬";
    [SerializeField, TextArea] private string description = "이동 방향으로 빠르게 대쉬합니다.";
    [SerializeField, Min(0.01f)] private float distance = 5f;
    [SerializeField, Min(0.01f)] private float duration = 0.2f;
    [SerializeField, Min(0.01f)] private float rechargeSeconds = 1f;
    [SerializeField, Min(1)] private int maxCharges = 1;

    public string DisplayName => displayName;
    public string Description => description;
    public float Distance => distance;
    public float Duration => duration;
    public float RechargeSeconds => rechargeSeconds;
    public int MaxCharges => maxCharges;
}
