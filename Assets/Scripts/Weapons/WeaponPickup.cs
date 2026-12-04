using UnityEngine;

[RequireComponent(typeof(Collider))]
public class WeaponPickup : MonoBehaviour
{
    [SerializeField] private Weapon weapon;
    [SerializeField] private bool equipImmediately = true;
    [SerializeField] private bool destroyOnPickup = true;
    [SerializeField] private string pickupStory;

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

        var inventory = FindInventory(rb);
        if (inventory != null)
        {
            inventory.Unlock(weapon, equipImmediately);
        }
        else
        {
            // Fallback: no inventory component — just equip via GunManager.ChangeWeapon
            var guns = FindGuns(rb);
            if (guns == null)
                return;
            guns.ChangeWeapon(weapon);
        }

        if (!string.IsNullOrEmpty(pickupStory) && GameHUD.Instance != null)
            GameHUD.Instance.ShowStory(pickupStory, 3.5f);

        if (destroyOnPickup)
            Destroy(gameObject);
    }

    private static WeaponInventory FindInventory(Rigidbody rb)
    {
        var inv = rb.GetComponent<WeaponInventory>() ?? rb.GetComponentInParent<WeaponInventory>()
                  ?? rb.GetComponentInChildren<WeaponInventory>();
        if (inv != null)
            return inv;

        var fps = rb.GetComponent<FpsController>() ?? rb.GetComponentInParent<FpsController>();
        return fps != null ? fps.GetComponent<WeaponInventory>() : null;
    }

    private static GunManager FindGuns(Rigidbody rb)
    {
        var guns = rb.GetComponentInChildren<GunManager>() ?? rb.GetComponentInParent<GunManager>();
        if (guns != null)
            return guns;

        var fps = rb.GetComponent<FpsController>() ?? rb.GetComponentInParent<FpsController>();
        return fps != null ? fps.GetComponentInChildren<GunManager>() : null;
    }
}
