using UnityEngine;

[DisallowMultipleComponent]
public class WeaponAnimEventRelay : MonoBehaviour
{
    private GunManager gunManager;
    public AudioSource source;
    public float minPitch=0.9f;
    public float maxPitch=1.1f;

    public void Bind(GunManager manager, AudioSource audioSource)
    {
        gunManager = manager;
        source = audioSource;
    }

    public void disableShooting() => gunManager?.disableShooting();
    public void enableShooting() => gunManager?.enableShooting();
    public void cockGun() => gunManager?.cockGun();
    public void uncockGun() => gunManager?.uncockGun();
    public void startCocking() => gunManager?.startCocking();
    public void finishCocking() => gunManager?.finishCocking();
    public void finishReload() => gunManager?.finishReload();
    public void OnShootFinished() => gunManager?.OnShootFinished();

    public void PlaySound(AudioClip clip)
    {
        source.pitch = Random.Range(minPitch, maxPitch);
        source.PlayOneShot(clip);
    }
}
