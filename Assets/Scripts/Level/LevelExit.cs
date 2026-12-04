using UnityEngine;

[RequireComponent(typeof(Collider))]
public class LevelExit : MonoBehaviour
{
    [SerializeField] private string nextSceneName;
    [SerializeField] private bool requireTrigger = true;
    [SerializeField] private LevelResultsUI resultsUI;

    private bool _triggered;

    private void Reset()
    {
        var col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!requireTrigger)
            return;

        var rb = other.attachedRigidbody;
        if (rb == null)
            return;
        if (rb.GetComponent<FpsController>() == null && rb.GetComponentInParent<FpsController>() == null)
            return;

        FinishLevel();
    }

    public void FinishLevel()
    {
        if (_triggered)
            return;

        if (resultsUI == null)
            resultsUI = LevelResultsUI.Instance;

        if (resultsUI != null && resultsUI.IsOpen)
            return;

        _triggered = true;

        LevelRun run = LevelRun.Instance;
        LevelResult result = run != null
            ? run.Finish()
            : new LevelResult();

        if (resultsUI != null)
        {
            resultsUI.Show(result, nextSceneName);
            return;
        }

        Debug.LogWarning("LevelExit: no LevelResultsUI — loading next scene directly.");
        LoadNext();
    }

    public void LoadNext()
    {
        if (string.IsNullOrEmpty(nextSceneName))
        {
            Debug.LogWarning("LevelExit: nextSceneName is empty.");
            return;
        }

        SceneLoader.Load(nextSceneName);
    }
}
