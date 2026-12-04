using UnityEngine;

[RequireComponent(typeof(Collider))]
public class TeddyFinale : MonoBehaviour
{
    [SerializeField] private string winMessage = "YOU GOT YOUR TEDDY BACK. The thief cries. Bounce back, kid.";
    [SerializeField] private float displaySeconds = 8f;
    [SerializeField] private GameObject thiefVisual;
    [SerializeField] private GameObject teddyVisual;

    private bool _done;

    private void Reset()
    {
        var col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_done)
            return;

        var rb = other.attachedRigidbody;
        if (rb == null)
            return;
        if (rb.GetComponent<FpsController>() == null && rb.GetComponentInParent<FpsController>() == null)
            return;

        _done = true;
        if (thiefVisual != null)
            thiefVisual.SetActive(false);
        if (teddyVisual != null)
            teddyVisual.SetActive(true);

        if (GameHUD.Instance != null)
            GameHUD.Instance.ShowStory(winMessage, displaySeconds);
    }
}
