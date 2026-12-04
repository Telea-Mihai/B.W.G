using UnityEngine;

[RequireComponent(typeof(Collider))]
public class PowerupPickup : MonoBehaviour
{
    [SerializeField] private PowerupKind kind = PowerupKind.MovementSpeed;
    
    [SerializeField] private float magnitude = 1.5f;

    [SerializeField] private float duration = 20f;
    [SerializeField] private bool isPermanent = false;

    [SerializeField] private bool destroyOnPickup = false;

    [SerializeField] private bool returnOnPlayerDeath = true;

    [SerializeField] private string pickupStory;
    [SerializeField] private Transform visual;
    [SerializeField] private float bobHeight = 0.18f;
    [SerializeField] private float bobSpeed = 2.2f;
    [SerializeField] private float spinSpeed = 90f;

    [SerializeField] private AudioSource src;

    private Collider _trigger;
    private Renderer[] _renderers;
    private Vector3 _visualBase;
    private bool _taken;
    private float _bobT;
    

    private void Reset()
    {
        var col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void Awake()
    {
        _trigger = GetComponent<Collider>();
        _renderers = GetComponentsInChildren<Renderer>(true);
        if (visual != null)
            _visualBase = visual.localPosition;
    }

    private void OnEnable()
    {
        PlayerPowerups.OnCleared += HandleCleared;
    }

    private void OnDisable()
    {
        PlayerPowerups.OnCleared -= HandleCleared;
    }

    private void Update()
    {
        if (visual == null || _taken)
            return;

        _bobT += Time.deltaTime * bobSpeed;
        visual.localPosition = _visualBase + Vector3.up * (Mathf.Sin(_bobT) * bobHeight);
        visual.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.Self);
    }

    private void OnTriggerEnter(Collider other)
    {
        TryPickup(other);
    }

    private void TryPickup(Collider other)
    {
        if (_taken)
            return;
        

        var rb = other.attachedRigidbody;
        if (rb == null)
            return;
        if(src)
            src.Play();

        var powerups = rb.GetComponent<PlayerPowerups>()
                       ?? rb.GetComponentInParent<PlayerPowerups>()
                       ?? rb.GetComponentInChildren<PlayerPowerups>();
        if (powerups == null)
            return;

        powerups.Apply(kind, magnitude, duration);

        string label = string.IsNullOrEmpty(pickupStory) ? kind.ToString() : pickupStory;
        // if (GameHUD.Instance != null)
        //     GameHUD.Instance.ShowStory(label, 2.5f);
        // else
        //     Debug.Log($"[Powerup] {label}");

        if (destroyOnPickup)
        {
            Destroy(gameObject);
            return;
        }

        SetAvailable(false);
    }

    private void HandleCleared()
    {
        if (_taken && returnOnPlayerDeath)
            SetAvailable(true);
    }

    private void SetAvailable(bool available)
    {
        _taken = !available;
        if (_trigger != null)
            _trigger.enabled = available;

        if (_renderers == null)
            return;

        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] != null)
                _renderers[i].enabled = available;
        }
    }
}
