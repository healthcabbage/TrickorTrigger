using UnityEngine;

[CreateAssetMenu(fileName = "PlayerState", menuName = "Player/Player State")]
public sealed class PlayerState : ScriptableObject
{
    [Header("아이템 흡수")]
    [SerializeField, Min(0f), Tooltip("이 범위 안에 들어온 코인과 캔디를 플레이어 쪽으로 끌어당깁니다.")]
    private float pickupRadius = 6f;

    public float PickupRadius => pickupRadius;
}
