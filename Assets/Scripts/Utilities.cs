using UnityEngine;

public class Utilities : MonoBehaviour
{
    public void DeactivateComponent(Behaviour component)
    {
        if(component!=null)
            component.enabled = false;
    }
    
    public void PlayRandomFromList(AudioSource source, AudioClip[] clips)
    {
        source.clip = clips[Random.Range(0, clips.Length)];
        source.Play();
    }
    
    public void LoadScene(string scene)
    {
        SceneLoader.Load(scene);
    }
}
