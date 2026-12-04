using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class StoryBeat : MonoBehaviour
{
    [TextArea(2, 4)]
    [SerializeField] private string message = "...";
    [SerializeField] private float displaySeconds = 4f;
    [SerializeField] private bool once = true;
    [SerializeField] private UnityEvent onTriggered;

    private bool _fired;

    private void Reset()
    {
        var col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (once && _fired)
            return;

        var rb = other.attachedRigidbody;
        if (rb == null)
            return;
        if (rb.GetComponent<FpsController>() == null && rb.GetComponentInParent<FpsController>() == null)
            return;

        _fired = true;
        if (GameHUD.Instance != null)
            GameHUD.Instance.ShowStory(message, displaySeconds);
        onTriggered?.Invoke();
    }
}
