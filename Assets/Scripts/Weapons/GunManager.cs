using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class GunManager : MonoBehaviour
{
    [Header("Input Actions")] [SerializeField]
    private InputActionReference shootAction;

    [SerializeField] private InputActionReference reloadAction;
    [SerializeField] private InputActionReference aimAction;
    [SerializeField] private LayerMask hitMask;

    public bool ShootHeld { get; private set; }
    public bool ReloadHeld { get; private set; }
    public bool AimHeld { get; private set; }

    [Header("References")] public FpsController controller;
    [Header("Active Weapon")] public Weapon curweapon;
    [SerializeField] public Transform weaponContainer;

    [Header("Impact")] [Tooltip("Layer should have same index as the impact")] [SerializeField]
    private List<string> layers;

    [SerializeField] private List<GameObject> impacts;
    private Dictionary<string, GameObject> impactvfx = new Dictionary<string, GameObject>();
    [SerializeField] private Recoil recoil;

    [SerializeField] private GameObject armsModel;

    //[SerializeField]private Recoil ViewmodelRecoil;
    [SerializeField] private Camera cam;
    [SerializeField] private float bobingSpeedDivider;

    [HideInInspector] public float speed; //from character controller
    [HideInInspector] public bool Paused;

    [HideInInspector] public int curweaponIndex;
    public GameObject weaponModel;

    [Header("Viewmodel")] public GameObject viewmodel;

    private float lastfired;
    private bool reloading = false;
    private Vector3 viewmodelTargetPos;
    private Vector3 viewmodelTargetRot;

    private bool inIdle;
    private bool aiming;
    private bool falling;

    public int weaponammo = 0;

    private PlayerPowerups powerups;
    private ScoreManager score;

    public int EffectiveMaxAmmo
    {
        get
        {
            if (curweapon == null)
                return 0;
            float mul = powerups != null ? powerups.AmmoMultiplier : 1f;
            return Mathf.Max(1, Mathf.RoundToInt(curweapon.MaxAmmo * Mathf.Max(mul, 0.01f)));
        }
    }

    private float FireDelay
    {
        get
        {
            float mul = powerups != null ? powerups.FireRateMultiplier : 1f;
            return curweapon != null ? curweapon.Firerate / Mathf.Max(mul, 0.01f) : 0f;
        }
    }

    private float DamageMultiplier => powerups != null ? powerups.DamageMultiplier : 1f;
    private float BulletForceMultiplier => powerups != null ? powerups.BulletForceMultiplier : 1f;

    public void OnAmmoCapacityChanged(bool fill)
    {
        if (curweapon == null)
            return;
        weaponammo = fill ? EffectiveMaxAmmo : Mathf.Min(weaponammo, EffectiveMaxAmmo);
    }

    [Header("Bobing")] public float bobingSmoothnes;
    public float positionMutiplier = 0.4f;
    public AnimationCurve bobingCurveUp;
    public AnimationCurve bobingCurveLeft;
    public AnimationCurve bobingRotationX;
    public AnimationCurve bobingRotationZ;
    public float RotationMultiplier;

    [Header("Sway")] public float smoothnes;
    public float multiplier;
    public float max_sway;
    private Quaternion def;
    
    [HideInInspector] public Recoil ViewmodelRecoil;
    private ParticleSystem caseParticleSystem;
    private Transform bulletOrigin;
    private Animator viewmodelAnimator;
    private bool cocked;
    private bool canShoot = true;
    private bool cocking;
    public bool overrideCocking = false;
    
    [Header("Audio")]
    public AudioSource gunSource;

    private void OnEnable()
    {
        EnableAction(shootAction);
        EnableAction(reloadAction);
        EnableAction(aimAction);
        Reinit();
    }

    private void OnDisable()
    {
        DisableAction(shootAction);
        DisableAction(reloadAction);
        DisableAction(aimAction);
        StopAllCoroutines();
        ResetActionFlags();
        ShootHeld = false;
        ReloadHeld = false;
        AimHeld = false;
    }
    
    public void Reinit()
    {
        StopAllCoroutines();
        ResetActionFlags();
        ShootHeld = false;
        ReloadHeld = false;
        AimHeld = false;
        aiming = false;
        lastfired = 0f;
        curveDeltaTime = 0f;

        // Do NOT Rebind here — Rebind without a fresh model bind breaks shoot/reload
        // clips after death/results re-enable. Snap back to Idle instead.
        if (viewmodel != null && !viewmodel.activeInHierarchy)
            viewmodel.SetActive(true);

        if (viewmodelAnimator == null && viewmodel != null)
            viewmodelAnimator = viewmodel.GetComponent<Animator>();

        if (viewmodelAnimator != null)
        {
            viewmodelAnimator.enabled = true;
            if (curweapon != null && curweapon.animController != null)
                viewmodelAnimator.runtimeAnimatorController = curweapon.animController;
            PlayWeaponAnim("Idle");
        }
    }

    private void Start()
    {
        powerups = GetComponent<PlayerPowerups>() ?? GetComponentInParent<PlayerPowerups>();
        score = GetComponent<ScoreManager>() ?? GetComponentInParent<ScoreManager>();
        weaponammo = curweapon != null ? EffectiveMaxAmmo : 0;

        //Initialize Dictionary
        impactvfx.Clear();

        for (int i = 0; i < Mathf.Min(layers.Count, impacts.Count); i++)
        {
            if (!impactvfx.ContainsKey(layers[i]))
                impactvfx.Add(layers[i], impacts[i]);
        }

        bulletOrigin = cam.transform;
        viewmodelTargetPos = Vector3.zero;

        if (curweapon)
            ChangeWeapon(curweapon);

        EnsureGunAudioSource();
    }

    private void EnsureGunAudioSource()
    {
        if (!gunSource)
            gunSource = GetComponent<AudioSource>();
        if (!gunSource)
            gunSource = gameObject.AddComponent<AudioSource>();

        // Gun SFX must stay 2D. Sharing a 3D/doppler source (common on the player root)
        // makes short shots choppy on WebGL, especially with pitch variation.
        gunSource.playOnAwake = false;
        gunSource.spatialBlend = 0f;
        gunSource.dopplerLevel = 0f;
        gunSource.loop = false;
    }

    //########################################## INPUT ##########################################################################
    private void Update()
    {
        if (curweapon == null || controller == null)
            return;

        Input();
        //Shooting
        bool shootPressed = ShootHeld;
        bool shootDown = shootAction != null && shootAction.action != null && shootAction.action.WasPressedThisFrame();
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            shootDown = true;

        if (!reloading && !cocking && weaponammo > 0 && (!curweapon.needsCocking || cocked || overrideCocking) && canShoot)
        {
            if (curweapon.weaponType == Weapon.WeaponType.Auto && shootPressed && Time.time > lastfired + FireDelay)
            {
                Shoot();
                lastfired = Time.time;
            }
            else if (curweapon.weaponType == Weapon.WeaponType.SemiAuto && shootDown && Time.time > lastfired + FireDelay)
            {
                Shoot();
                lastfired = Time.time;
            }
        } else if(shootDown && weaponammo <=0)
            BeginReload();

        if (ReloadHeld && !reloading && !cocking && weaponammo != EffectiveMaxAmmo)
            BeginReload();

        //Aim
        if (AimHeld && !aiming)
        {
            aiming = true;
            viewmodelTargetPos = curweapon.AimPosition;
        }
        else if (!AimHeld && aiming)
        {
            aiming = false;
            viewmodelTargetPos = curweapon.optimaposition;
        }

        if (speed == 0)
        {
            inIdle = true;
        }
        else
            inIdle = false;
        falling = !controller.grounded;
        speed = controller.rb.linearVelocity.magnitude;
        
        Sway();
        Bob();

        //Move gun
        viewmodel.transform.localPosition = Vector3.Lerp(viewmodel.transform.localPosition, viewmodelTargetPos, curweapon.aimspeed);
    }

    private void Input()
    {
        ShootHeld = shootAction != null && shootAction.action != null && shootAction.action.IsPressed(); 
        ReloadHeld = reloadAction != null && reloadAction.action != null && reloadAction.action.IsPressed();
        AimHeld = aimAction != null && aimAction.action != null && aimAction.action.IsPressed();
    }
    
    public void BeginReload()
    {
        if (reloading || curweapon == null || weaponammo == EffectiveMaxAmmo)
            return;

        reloading = true;
        cocking = false;
        canShoot = false;
        PlayWeaponAnim("Reload");

        if (curweapon.reloadtime > 0f)
            StartCoroutine(ReloadTimeoutFallback(curweapon.reloadtime));
    }

    private IEnumerator ReloadTimeoutFallback(float timeout)
    {
        yield return new WaitForSeconds(timeout);
        if (reloading)
            finishReload();
    }

    //############################################################ SHOOTING #######################################################################
    public void Shoot()
    {
        canShoot = false;
        if (curweapon.needsCocking && !overrideCocking)
            cocked = false;

        recoil.RecoilFire();
        ViewmodelRecoil.RecoilFire();
        weaponammo--;
        PlayWeaponAnim("Shoot");
        Vector3 rayOrigin;
        rayOrigin = cam.ViewportToWorldPoint(new Vector3(.5f, .5f, 0));
        //Apply pushBack force
        float push = curweapon.pushbackForce * BulletForceMultiplier;
        controller.rb.AddForce(-bulletOrigin.forward * push, ForceMode.Impulse);
        RaycastHit hit;
        if (Physics.Raycast(rayOrigin, bulletOrigin.forward, out hit, curweapon.range, hitMask, QueryTriggerInteraction.Ignore))
        {
            var health = hit.collider.GetComponentInParent<Health>();
            if (health != null)
            {
                var brain = health.GetComponent<EnemyBrain>() ?? health.GetComponentInParent<EnemyBrain>();
                bool livingEnemy = brain != null && !health.IsDead;
                health.TakeDamage(curweapon.damage * DamageMultiplier);
                if (livingEnemy)
                {
                    score?.NotifyHit();
                    if (health.IsDead)
                        score?.RegisterKill(brain.Kind);
                }
            }
            string key = LayerMask.LayerToName(hit.transform.gameObject.layer);
            if (impactvfx.ContainsKey(key))
            {
                if (impactvfx[key] != null)
                {
                    GameObject impact = Instantiate(impactvfx[key]);
                    impact.transform.position = hit.point;
                    impact.transform.rotation = Quaternion.LookRotation(hit.normal);
                }
            }
        }

        //flash
        if (curweapon.Flash != null)
        {
            GameObject flash = Instantiate(curweapon.Flash, viewmodel.transform);
            flash.transform.localPosition = curweapon.localBarellpos;
            StartCoroutine(deleteFlash(flash));
        }
        //cases
        if(caseParticleSystem!=null)
        {
            caseParticleSystem.Play();
        }
        
        // Audio — avoid mutating shared AudioSource.pitch around PlayOneShot on WebGL;
        // overlapping one-shots inherit/warble with the source pitch and sound choppy.
        if (curweapon.ShootClip && gunSource != null)
            gunSource.PlayOneShot(curweapon.ShootClip, 1f);
    }

    private void PlayWeaponAnim(string stateName)
    {
        if (viewmodelAnimator == null && viewmodel != null)
            viewmodelAnimator = viewmodel.GetComponent<Animator>();
        if (viewmodelAnimator != null)
            viewmodelAnimator.Play(stateName, 0, 0f);
    }

    private float curveDeltaTime;
    
    //##################################  CHANGE WEAPON ########################################
    /// <summary>
    /// Equips a weapon (viewmodel, recoil, ammo, anim). Inventory / switching lives elsewhere — call this.
    /// </summary>
    public void ChangeWeapon(Weapon weapon)
    {
        curweapon = weapon;
        if (curweapon != null && curweapon.model != null)
        {
            // Unparent before Destroy so Rebind does not see the old mesh
            // (Destroy is deferred to end of frame).
            if (weaponModel != null)
            {
                var old = weaponModel;
                weaponModel = null;
                old.transform.SetParent(null, false);
                Destroy(old);
            }

            reloading = false;
            cocking = false;
            StopAllCoroutines();

            curveDeltaTime = 0;

            weaponModel = Instantiate(curweapon.model, viewmodel.transform);
            weaponModel.gameObject.name = weaponModel.gameObject.name.Replace("(Clone)", "");
            weaponModel.transform.localRotation = Quaternion.Euler(Vector3.zero);

            recoil.RecoilX = curweapon.recoilX;
            recoil.RecoilY = curweapon.recoilY;
            recoil.RecoilZ = curweapon.recoilZ;

            recoil.Snapiness = curweapon.snappines;
            recoil.ReturnSpeed = curweapon.returnspeed;

            ViewmodelRecoil = viewmodel.GetComponent<Recoil>();

            ViewmodelRecoil.RecoilX = curweapon.VrecoilX;
            ViewmodelRecoil.RecoilY = curweapon.VrecoilY;
            ViewmodelRecoil.RecoilZ = curweapon.VrecoilZ;

            ViewmodelRecoil.kickbackF = curweapon.kickbackF;
            ViewmodelRecoil.kickbackSnap = curweapon.kickbackF;

            ViewmodelRecoil.Snapiness = curweapon.Vsnappines;
            ViewmodelRecoil.ReturnSpeed = curweapon.Vreturnspeed;

            viewmodel.transform.localPosition = Vector3.zero;
            viewmodelTargetPos = curweapon.optimaposition;

            caseParticleSystem = viewmodel.GetComponentInChildren<ParticleSystem>();
            viewmodelAnimator = viewmodel.GetComponent<Animator>();
            if (viewmodelAnimator != null)
            {
                viewmodelAnimator.enabled = true;
                viewmodelAnimator.runtimeAnimatorController = curweapon.animController;
                viewmodelAnimator.Rebind();
                viewmodelAnimator.Update(0f);
                PlayWeaponAnim("Idle");
            }

            EnsureAnimEventRelay();
            ResetActionFlags();
            weaponammo = EffectiveMaxAmmo;
        }
    }

    private void EnsureAnimEventRelay()
    {
        if (viewmodel == null)
            return;

        var relay = viewmodel.GetComponent<WeaponAnimEventRelay>();
        if (relay == null)
            relay = viewmodel.AddComponent<WeaponAnimEventRelay>();
        relay.Bind(this, gunSource);
    }

    private void ResetActionFlags()
    {
        // Start ready to fire; cocking weapons begin cocked so the first shot works
        // until a shot / reload anim event takes over timing.
        cocked = true;
        canShoot = true;
        cocking = false;
        reloading = false;
    }

    //################################################################ BOB AND SWAY ###############################################################

    private Vector3 midPoint=Vector3.zero;
    private float bobRotationX, bobRotationZ;
    private bool R=true;
    private void Bob()
    {
        // Use raw MoveInput — controller.moveX/Y are gated to 0 at max walk speed,
        // which made bob die after the short accel window.
        Vector2 move = controller.MoveInput;
        Vector3 localPosition = weaponContainer.transform.localPosition;
        bool wantsMove = move.sqrMagnitude > 0.01f;

        if (!wantsMove)
        {
            curveDeltaTime = 0;
            localPosition = Vector3.Lerp(localPosition, midPoint, bobingSmoothnes * Time.deltaTime);
            bobRotationX = 0;
            bobRotationZ = 0;
        }
        else if (!falling)
        {
            // Rate scales with speed; divider is tuned in the inspector (was realtime + tiny add).
            float divider = Mathf.Max(bobingSpeedDivider, 0.01f);
            curveDeltaTime += Time.deltaTime * (Mathf.Max(speed, 1f) / divider);
            float t = WrapBobTime(curveDeltaTime);

            float y = bobingCurveUp.Evaluate(t) * positionMutiplier;
            float x = bobingCurveLeft.Evaluate(t) * positionMutiplier;
            bobRotationX = bobingRotationX.Evaluate(t) * RotationMultiplier;
            bobRotationZ = bobingRotationZ.Evaluate(t) * RotationMultiplier;
            localPosition = Vector3.Lerp(localPosition, midPoint + new Vector3(x, y, 0), bobingSmoothnes * Time.deltaTime);
        }

        weaponContainer.transform.localPosition = localPosition;
    }

    private float WrapBobTime(float time)
    {
        if (bobingCurveUp == null || bobingCurveUp.length == 0)
            return time;
        float duration = bobingCurveUp[bobingCurveUp.length - 1].time;
        return duration > 0f ? Mathf.Repeat(time, duration) : time;
    }

    private void Sway()
    {
        float factorX = controller.lastMouseY * multiplier;
        float factorY = -controller.lastMouseX * multiplier;
        float factorZ = -controller.MoveInput.x * multiplier - controller.mouseX*multiplier;
        //clamping
        factorX = Mathf.Clamp(factorX, -max_sway, max_sway);
        factorY = Mathf.Clamp(factorY, -max_sway, max_sway);
        factorZ = Mathf.Clamp(factorZ, -max_sway, max_sway);
        //appling rotation (combines with bob rotation)
        Quaternion Final = Quaternion.Euler(def.x + factorX+bobRotationX, def.y + factorY, def.z + factorZ+bobRotationZ);
        weaponContainer.transform.localRotation = Quaternion.Slerp(weaponContainer.transform.localRotation, Final, (Time.deltaTime * smoothnes));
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

    //############################################ Animations Events

    public void disableShooting()
    {
        canShoot = false;
    }

    public void enableShooting()
    {
        if (!reloading && !cocking)
            canShoot = true;
    }

    public void cockGun()
    {
        cocked = true;
    }

    public void uncockGun()
    {
        cocked = false;
    }
    
    public void OnShootFinished()
    {
        if (reloading)
            return;

        if (curweapon != null && curweapon.needsCocking && !cocked)
            startCocking();
        else
            canShoot = true;
    }
    
    public void startCocking()
    {
        if (curweapon == null || !curweapon.needsCocking || reloading)
            return;

        cocking = true;
        cocked = false;
        canShoot = false;
        PlayWeaponAnim("Cock");
    }
    
    public void finishCocking()
    {
        cocked = true;
        cocking = false;
        if (!reloading)
            canShoot = true;
    }
    
    public void finishReload()
    {
        if (curweapon == null)
            return;

        weaponammo = EffectiveMaxAmmo;
        reloading = false;
        Debug.Log("Reloaded");

        if (curweapon.needsCocking && !cocked)
            startCocking();
        else
            canShoot = true;
    }
    
    //############################ Utils
    private IEnumerator deleteFlash(GameObject flash)
    {
        yield return new WaitForSeconds(2);
        Destroy(flash);
    }
}
