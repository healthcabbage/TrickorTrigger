using UnityEngine;

[CreateAssetMenu(fileName = "SlowFieldSkillData", menuName = "Skills/Slow Field/Data")]
public sealed class SlowFieldSkillData : ScriptableObject
{
    [SerializeField, Min(0.1f), Tooltip("둔화 장판이 유지되는 시간(초)입니다.")]
    private float duration = 5f;
    [SerializeField, Min(0.1f), Tooltip("둔화 장판을 다시 사용할 때까지의 대기 시간(초)입니다.")]
    private float cooldownSeconds = 10f;

    public float Duration => duration;
    public float CooldownSeconds => cooldownSeconds;
}
