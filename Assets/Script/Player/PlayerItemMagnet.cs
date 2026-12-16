using UnityEngine;

public sealed class PlayerItemMagnet : MonoBehaviour
{
    [SerializeField] private PlayerState playerState;
    [SerializeField] private PlayerExperience playerExperience;
    [SerializeField, Min(0.1f)] private float attractionSpeed = 12f;
    [SerializeField] private LayerMask itemLayers = Physics.AllLayers;
    [SerializeField, Min(1)] private int overlapBufferSize = 128;

    private Collider[] overlapBuffer;

    private void Awake()
    {
        if (playerExperience == null)
            playerExperience = GetComponent<PlayerExperience>();

        overlapBuffer = new Collider[Mathf.Max(1, overlapBufferSize)];
    }

    private void Update()
    {
        if (playerState == null || playerExperience == null || playerState.PickupRadius <= 0f)
            return;

        int hitCount = Physics.OverlapSphereNonAlloc(
            transform.position,
            playerState.PickupRadius,
            overlapBuffer,
            itemLayers,
            QueryTriggerInteraction.Collide);

        for (int i = 0; i < hitCount; i++)
        {
            Collider hit = overlapBuffer[i];
            if (hit == null)
                continue;

            DropItem item = hit.GetComponentInParent<DropItem>();
            if (item != null)
                item.StartAttracting(playerExperience, attractionSpeed);

            overlapBuffer[i] = null;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (playerState == null)
            return;

        Gizmos.color = new Color(0.25f, 0.85f, 1f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, playerState.PickupRadius);
    }
}
