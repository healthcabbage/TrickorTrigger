using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PowerUp : MonoBehaviour
{

    public GameObject pickupEffect;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        // Coin_Effect has an outer PowerUp trigger and a nested DropItem.
        // The outer trigger is larger than the coin collider, so deleting this
        // object here makes the coin vanish before DropItem can be collected.
        // Let DropItem handle experience drops when its own collider touches.
        if (GetComponentInChildren<DropItem>(true) != null)
            return;

        Pickup();
    }

    void Pickup()
    {
        Instantiate(pickupEffect, transform.position, transform.rotation);


        Destroy(gameObject);
    }
}
