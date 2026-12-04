using System;
using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    [SerializeField] private float speed = 18f;
    [SerializeField] private float damage = 10f;
    [SerializeField] private float lifetime = 4f;
    [SerializeField] private LayerMask hitMask = ~0;

    private Vector3 _dir;
    private float _dieAt;

    public void Launch(Vector3 direction, float dmg, float spd)
    {
        _dir = direction.normalized;
        damage = dmg;
        speed = spd;
        _dieAt = Time.time + lifetime;
    }

    private void Update()
    {
        float step = speed * Time.deltaTime;
        if (Physics.Raycast(transform.position, _dir, out RaycastHit hit, step + 0.05f, hitMask, QueryTriggerInteraction.Ignore))
        {
            onHit(hit.collider);
            return;
        }

        transform.position += _dir * step;

        if (Time.time >= _dieAt)
            Destroy(gameObject);
    }

    private void onHit(Collider other)
    {
        var health = other.GetComponentInParent<Health>();
        var fps = other.GetComponentInParent<FpsController>();
        if (health != null && fps != null && !PlayerLife.IsAwaitingRespawn)
            health.TakeDamage(damage);

        Destroy(gameObject);
    }

    private void OnCollisionEnter(Collision other)
    {
        onHit(other.collider);
    }
}
