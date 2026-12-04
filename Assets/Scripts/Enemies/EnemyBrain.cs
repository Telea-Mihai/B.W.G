using UnityEngine;

public enum EnemyKind
{
    Police,
    Military,
    Drone,
    Helicopter
}

[RequireComponent(typeof(Health))]
public class EnemyBrain : MonoBehaviour
{
    [Header("Identity")]
    [SerializeField] private EnemyKind kind = EnemyKind.Police;

    public EnemyKind Kind => kind;

    [Header("Combat")]
    [SerializeField] private float damage = 12f;
    [SerializeField] private float fireInterval = 1.2f;
    [SerializeField] private float attackRange = 28f;
    [SerializeField] private float projectileSpeed = 22f;
    [SerializeField] private Transform muzzle;
    [SerializeField] private GameObject projectilePrefab;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float hoverHeight = 8f;
    [SerializeField] private float turnSpeed = 6f;
    [SerializeField] private bool flying;

    [Header("Aggro")]
    [SerializeField] private float aggroRange = 40f;

    [Header("Juice")] [SerializeField] private AudioClip gunShot;
    [SerializeField] private ParticleSystem muzzleFlash;
    [SerializeField] private AudioClip[] deathSounds;
    [SerializeField] private AudioSource soundSource;
    [SerializeField] private float deathSoundVolume = 0.5f;
    private Utilities utils;

    private Transform _player;
    private float _nextShot;
    private Rigidbody _rb;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        if (muzzle == null)
            muzzle = transform;
    }

    private void Start()
    {
        var fps = FindAnyObjectByType<FpsController>();
        if (fps != null)
            _player = fps.transform;
        utils = GetComponent<Utilities>();
        if(utils == null)
                utils = gameObject.AddComponent<Utilities>();
    }
    
    

    private void Update()
    {
        if (_player == null)
            return;

        Vector3 toPlayer = _player.position - transform.position;
        float dist = toPlayer.magnitude;
        if (dist > aggroRange)
            return;

        Vector3 lookDir = toPlayer;
        if (!flying)
            lookDir.y = 0f;
        if (lookDir.sqrMagnitude > 0.01f)
        {
            Quaternion target = Quaternion.LookRotation(lookDir.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, turnSpeed * Time.deltaTime);
        }
        
        if (flying)
            HoldHover();

        if (PlayerLife.IsAwaitingRespawn)
            return;

        if (dist <= attackRange && Time.time >= _nextShot)
            Shoot();
        
        if(dist> attackRange)
            MoveTowardPlayer(toPlayer);
    }

    private void MoveTowardPlayer(Vector3 toPlayer)
    {
        if (flying)
        {
            Vector3 target = _player.position + Vector3.up * hoverHeight;
            Vector3 next = Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);
            SetPosition(next);
        }
        // else
        // {
        //     Vector3 flat = toPlayer;
        //     flat.y = 0f;
        //     if (flat.sqrMagnitude < 0.01f)
        //         return;
        //     Vector3 next = transform.position + flat.normalized * (moveSpeed * Time.deltaTime);
        //     if (Physics.Raycast(next + Vector3.up, Vector3.down, out RaycastHit hit, 3f))
        //         next.y = hit.point.y;
        //     SetPosition(next);
        // }
    }

    private void HoldHover()
    {
        Vector3 p = transform.position;
        float desiredY = _player.position.y + hoverHeight;
        p.y = Mathf.MoveTowards(p.y, desiredY, moveSpeed * Time.deltaTime);
        SetPosition(p);
    }

    private void SetPosition(Vector3 pos)
    {
        if (_rb != null && !_rb.isKinematic)
            _rb.MovePosition(pos);
        else
            transform.position = pos;
    }

    private void Shoot()
    {
        _nextShot = Time.time + fireInterval;
        Vector3 origin = muzzle.position;
        Vector3 aim = (_player.position) - origin;
        if (aim.sqrMagnitude < 0.01f)
            return;
        
        if (muzzleFlash != null)
            muzzleFlash.Play();

        if (soundSource != null)
        {
            soundSource.pitch = Random.Range(0.7f, 1.2f);
            soundSource.PlayOneShot(gunShot);
        }
        

        if (projectilePrefab != null)
        {
            var go = Instantiate(projectilePrefab, origin, Quaternion.LookRotation(aim.normalized));
            var proj = go.GetComponent<EnemyProjectile>();
            if (proj != null)
                proj.Launch(aim.normalized, damage, projectileSpeed);
        }
        else
        {
            // Hitscan fallback
            if (Physics.Raycast(origin, aim.normalized, out RaycastHit hit, attackRange))
            {
                var health = hit.collider.GetComponentInParent<Health>();
                var fps = hit.collider.GetComponentInParent<FpsController>();
                if (health != null && fps != null)
                    health.TakeDamage(damage);
            }
        }
    }

    public void onDeath()
    {
        soundSource.volume = deathSoundVolume;
        soundSource.pitch = Random.Range(0.7f, 1.2f);
        utils.PlayRandomFromList(soundSource, deathSounds);
    }
}
