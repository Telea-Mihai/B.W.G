using UnityEngine;

[RequireComponent(typeof(Collider))]
public class KillVolume : MonoBehaviour
{
    [SerializeField] private Transform respawnPoint;
    [SerializeField] private float invulnSeconds = 0.5f;
    [SerializeField] private bool killPlayer = false;

    private static float _lastKillTime = -999f;

    private void Reset()
    {
        var col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        // if (Time.time - _lastKillTime < invulnSeconds)
        //     return;
        Debug.Log(other.gameObject.name);

        var rb = other.attachedRigidbody;
        if (rb == null)
            return;
        
        if (killPlayer)
        {
            other.gameObject.GetComponent<Health>().TakeDamage(10000);
        }

        // Player prefab uses FpsController on the rigidbody object (or a parent).
        var fps = rb.GetComponent<FpsController>() ?? rb.GetComponentInParent<FpsController>();
        if (fps == null)
            return;

        _lastKillTime = Time.time;
        ScoreManager.Instance?.BreakStreak();

        if (respawnPoint != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = respawnPoint.position;
            rb.freezeRotation = true;
            fps.transform.position = respawnPoint.position;
            PlayerLife.ClearAwaitingRespawn();
            return;
        }
        

        Checkpoint.Respawn(rb, fps);
    }
}
