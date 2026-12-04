using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Owned guns + last-used. Equip goes through GunManager.ChangeWeapon — don't bury inventory there.
public class WeaponInventory : MonoBehaviour
{
    [SerializeField] private GunManager gunManager;
    [SerializeField] private List<Weapon> startingWeapons = new List<Weapon>();

    [Header("Input")]
    [SerializeField] private InputActionReference weaponWheelAction;
    [SerializeField] private InputActionReference quickSwitchAction;

    private readonly List<Weapon> owned = new List<Weapon>();
    private Weapon _lastWeapon;

    public IReadOnlyList<Weapon> Owned => owned;
    public Weapon Current => gunManager != null ? gunManager.curweapon : null;
    public Weapon LastWeapon => _lastWeapon;

    public bool WheelHeld { get; private set; }

    private void Awake()
    {
        if (gunManager == null)
            gunManager = GetComponentInChildren<GunManager>() ?? GetComponentInParent<GunManager>();
    }

    private void OnEnable()
    {
        EnableAction(weaponWheelAction);
        EnableAction(quickSwitchAction);
        Reinit();
    }

    private void OnDisable()
    {
        DisableAction(weaponWheelAction);
        DisableAction(quickSwitchAction);
        WheelHeld = false;
    }

    private void Reinit()
    {
        WheelHeld = false;
    }

    private void Start()
    {
        if (startingWeapons != null)
        {
            foreach (var w in startingWeapons)
            {
                if (w != null && !owned.Contains(w))
                    owned.Add(w);
            }
        }

        if (gunManager != null && gunManager.curweapon != null && !owned.Contains(gunManager.curweapon))
            owned.Insert(0, gunManager.curweapon);
    }

    private void Update()
    {
        WheelHeld = weaponWheelAction != null
                    && weaponWheelAction.action != null
                    && weaponWheelAction.action.IsPressed();

        if (quickSwitchAction != null
            && quickSwitchAction.action != null
            && quickSwitchAction.action.WasPressedThisFrame())
        {
            QuickSwitch();
        }
    }

    public bool Owns(Weapon weapon) => weapon != null && owned.Contains(weapon);

    public void Unlock(Weapon weapon, bool equip = true)
    {
        if (weapon == null)
            return;

        if (!owned.Contains(weapon))
            owned.Add(weapon);

        if (equip)
            Equip(weapon);
    }

    public void Equip(Weapon weapon)
    {
        if (weapon == null || gunManager == null)
            return;

        if (!owned.Contains(weapon))
            owned.Add(weapon);

        Weapon previous = gunManager.curweapon;
        if (previous != null && previous != weapon)
            _lastWeapon = previous;

        gunManager.ChangeWeapon(weapon);
    }

    public void QuickSwitch()
    {
        if (_lastWeapon == null || gunManager == null)
            return;
        if (!owned.Contains(_lastWeapon))
            return;
        if (_lastWeapon == gunManager.curweapon)
            return;

        Equip(_lastWeapon);
    }

    private static void EnableAction(InputActionReference actionRef)
    {
        if (actionRef != null && actionRef.action != null)
            actionRef.action.Enable();
    }

    private static void DisableAction(InputActionReference actionRef)
    {
        if (actionRef != null && actionRef.action != null)
            actionRef.action.Disable();
    }
}
