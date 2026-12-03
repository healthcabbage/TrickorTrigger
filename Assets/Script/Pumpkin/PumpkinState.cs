using UnityEngine;

[CreateAssetMenu(fileName = "PumpkinState", menuName = "Scriptable Objects/PumpkinState")]
public class PumpkinState : ScriptableObject
{
    [Header("생존")]
    public float maxHealth = 0f;
    public float defense = 0;

    [Header("자가회복")]
    [Min(0f), Tooltip("회복 간격마다 호박이 회복하는 체력입니다.")]
    public float recovery = 0f;
    [Min(0.01f), Tooltip("회복량을 적용할 간격(초)입니다.")]
    public float recoveryIntervalSeconds = 1f;

    //호박이 주변에 자동 공격 기능은 생각해보기
}
