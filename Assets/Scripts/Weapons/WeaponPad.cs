using UnityEngine;

[RequireComponent(typeof(Collider))]
public class WeaponPad : MonoBehaviour
{
    [SerializeField] private Weapon weapon;

    private void Reset()
    {
        var col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (weapon == null)
            return;

        var rb = other.attachedRigidbody;
        if (rb == null)
            return;

        var inventory = rb.GetComponent<WeaponInventory>()
                        ?? rb.GetComponentInParent<WeaponInventory>()
                        ?? rb.GetComponentInChildren<WeaponInventory>();
        if (inventory != null)
        {
            inventory.Unlock(weapon, true);
            return;
        }

        var guns = rb.GetComponentInChildren<GunManager>();
        if (guns == null)
        {
            var fps = rb.GetComponent<FpsController>() ?? rb.GetComponentInParent<FpsController>();
            if (fps != null)
                guns = fps.GetComponentInChildren<GunManager>();
        }

        if (guns == null)
            return;

        guns.ChangeWeapon(weapon);
    }
}
