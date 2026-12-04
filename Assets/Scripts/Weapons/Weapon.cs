using System.Collections;
using UnityEngine;
using UnityEngine.Animations;

[CreateAssetMenu(fileName = "New Weapon", menuName = "Weapon", order = 1)]
public class Weapon :  ScriptableObject
{
    [Header("Name")]
    public string Name;
    [Header("Basic Settings")]
    public int damage;
    public int range;
    public int MaxAmmo;
    [Tooltip("0 = anim event only")]
    public float reloadtime;
    public float Firerate;
    public float Mass;
    public enum WeaponType {Auto,SemiAuto}

    [Tooltip("Hammer weapons — cock anim between shots")]
    public bool needsCocking;
    public WeaponType weaponType;
    [Header("Pushback settings")]
    public float pushbackForce;
    
    [Header("Recoil Settings")]
    public float recoilX;
    public float recoilY;
    public float recoilZ;

    public float snappines;
    public float returnspeed;

    [Header("Aiming")]
    public float aimspeed;
    public Vector3 AimPosition;

    [Header("Visuals")]
    public GameObject model;
    public Vector3 optimaposition;
    public Vector3 localBarellpos;
    public RuntimeAnimatorController animController;
    [Header("Viewmodel recoil")]
    public float VrecoilX;
    public float VrecoilY;
    public float VrecoilZ;

    public float kickbackF;
    public float kickbackSnap;

    public float Vsnappines;
    public float Vreturnspeed;

    public GameObject Flash;

    [Header("Sounds")]
    public AudioClip ShootClip;
    public AudioClip ReloadClip;

    [Header("UI")]
    public Sprite gun_Icon;


}
