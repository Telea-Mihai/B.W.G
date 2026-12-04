using UnityEngine;


[RequireComponent(typeof(Health))]
[RequireComponent(typeof(Rigidbody))]
public class PlayerDeathRoll : MonoBehaviour
{
    [SerializeField] private bool autoSubscribe = true;
    [SerializeField] private float tumbleTorque = 6f;
    [SerializeField] private float minTumbleSpeed = 2f;

    private Health _health;
    private Rigidbody _rb;
    private FpsController _fps;
    private GunManager _guns;
    private bool _active;
    private float _savedYaw;

    private void Awake()
    {
        _health = GetComponent<Health>();
        _rb = GetComponent<Rigidbody>();
        _fps = GetComponent<FpsController>();
        _guns = GetComponent<GunManager>();
    }

    private void OnEnable()
    {
        if (autoSubscribe && _health != null)
            _health.onDeath.AddListener(BeginDeathRoll);

        PlayerLife.RespawnCompleted += EndDeathRoll;
    }

    private void OnDisable()
    {
        if (_health != null)
            _health.onDeath.RemoveListener(BeginDeathRoll);

        PlayerLife.RespawnCompleted -= EndDeathRoll;
    }

    public void BeginDeathRoll()
    {
        if (_active)
            return;

        _active = true;
        _savedYaw = ResolveYaw();

        if (_fps != null)
        {
            _fps.enabled = false;
            _fps.walksource.Stop();
        }

        if (_guns != null)
            _guns.enabled = false;

        if (_rb == null)
            return;

        _rb.freezeRotation = false;
        ApplyTumbleTorque();
    }

    public void EndDeathRoll()
    {
        if (!_active)
            return;

        _active = false;

        if (_rb != null)
        {
            _rb.angularVelocity = Vector3.zero;
            _rb.freezeRotation = true;
            transform.rotation = Quaternion.Euler(0f, _savedYaw, 0f);
        }

        if (_fps != null)
        {
            _fps.ResetView(_savedYaw);
            _fps.enabled = true;
        }

        if (_guns != null)
            _guns.enabled = true;
    }

    private float ResolveYaw()
    {
        if (_fps != null && _fps.Orientation != null)
            return _fps.Orientation.eulerAngles.y;
        return transform.eulerAngles.y;
    }

    private void ApplyTumbleTorque()
    {
        Vector3 vel = _rb.linearVelocity;
        Vector3 flat = new Vector3(vel.x, 0f, vel.z);
        Vector3 torque;

        if (flat.sqrMagnitude > 0.05f)
            torque = Vector3.Cross(Vector3.up, flat.normalized) * tumbleTorque * Mathf.Max(flat.magnitude, minTumbleSpeed);
        else
            torque = transform.right * tumbleTorque * minTumbleSpeed;

        _rb.AddTorque(torque, ForceMode.VelocityChange);
    }
}
