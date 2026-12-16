using UnityEngine;

public class DropItem : MonoBehaviour
{
    [SerializeField] private Transform cleanupRoot;

    public Transform EffectTransform => cleanupRoot != null ? cleanupRoot : transform;

    private int experienceAmount;
    private bool isCollected;
    private PlayerExperience attractedPlayer;
    private float attractionSpeed;

    private void FixedUpdate()
    {
        if (isCollected || attractedPlayer == null)
            return;

        // Move the complete spawned drop (including its trigger and visual effects),
        // so the item itself travels to the player instead of only its mesh moving.
        Transform movementRoot = transform.root;
        Vector3 targetPosition = attractedPlayer.transform.position;
        targetPosition.y = movementRoot.position.y;
        movementRoot.position = Vector3.MoveTowards(
            movementRoot.position,
            targetPosition,
            attractionSpeed * Time.fixedDeltaTime);

        // Do not collect based on distance to the player's pivot. Keep moving
        // into the player and let the item's trigger collider detect contact.
    }

    public void Initialize(int amount)
    {
        experienceAmount = amount;
        isCollected = false;
    }

    public void StartAttracting(PlayerExperience player, float speed)
    {
        if (isCollected || player == null)
            return;

        attractedPlayer = player;
        attractionSpeed = Mathf.Max(0.1f, speed);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isCollected)
            return;

        PlayerExperience playerExperience =
            other.GetComponentInParent<PlayerExperience>();

        if (playerExperience == null)
            return;

        Collect(playerExperience);
    }

    private void Collect(PlayerExperience playerExperience)
    {
        if (isCollected || playerExperience == null)
            return;

        isCollected = true;
        playerExperience.AddExperience(experienceAmount);
        // Drops are instantiated as a complete prefab (often with the DropItem
        // collider on a nested child), so remove the whole prefab after collection.
        Destroy(transform.root.gameObject);
    }
}
