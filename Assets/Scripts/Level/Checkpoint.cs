using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Checkpoint : MonoBehaviour
{
    public static Checkpoint Active { get; private set; }

    [SerializeField] private Transform spawnPoint;
    [SerializeField] private bool setOnStart;
    [SerializeField] private int RespawnTime = 10;
    [SerializeField] public ParticleSystem activateEffect;
    [SerializeField] public AudioSource activateSound;
    [SerializeField] public Light activeLight;

    public Transform Spawn => spawnPoint != null ? spawnPoint : transform;

    private void Reset()
    {
        var col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void Start()
    {
        if (setOnStart)
            Active = this;
    }

    private void OnTriggerEnter(Collider other)
    {
        var rb = other.attachedRigidbody;
        if (rb == null)
            return;

        if (rb.GetComponent<FpsController>() == null && rb.GetComponentInParent<FpsController>() == null)
            return;

        if (Active == this)
            return;
        
        

        if (rb.GetComponent<PlayerLife>() != null)
        {
            Health health = rb.GetComponent<Health>();
            health.Heal(health.MaxHealth-health.Current);
        }
        
        if (activateEffect != null)
            activateEffect.Play();
        
        if(activateSound)
            activateSound.PlayOneShot(activateSound.clip);
        
        if(activeLight)
            activeLight.enabled = true;

        if (Active != null)
        {
            if (Active.activateEffect)
                Active.activateEffect.Stop();
            if (Active.activeLight)
                Active.activeLight.enabled = false;
        }

        Active = this;
        
    }

    public static void Respawn(Rigidbody rb, FpsController fps)
    {
        Debug.Log("Respawning");
        int delay = Active != null ? Active.RespawnTime : 10;
        MonoBehaviour runner = Active;

        if (runner == null && fps != null)
            runner = fps;

        if (runner != null)
            runner.StartCoroutine(RespawnCoroutine(rb, fps, delay));
    }

    private static IEnumerator RespawnCoroutine(Rigidbody rb, FpsController fps, int delay)
    {
        yield return new WaitForSeconds(delay);

        Vector3 dest = Active != null
            ? Active.Spawn.position
            : new Vector3(0f, 2f, 0f);

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = dest;
            rb.freezeRotation = true;
        }

        if (fps != null)
            fps.transform.position = dest;

        PlayerLife.ClearAwaitingRespawn();
        ScoreManager.Instance?.BreakStreak();
    }
}
