using UnityEngine;

[CreateAssetMenu(fileName = "LoadingTips", menuName = "BWG/Loading Tips", order = 10)]
public class LoadingTips : ScriptableObject
{
    [TextArea(2, 4)]
    [SerializeField] private string[] tips = System.Array.Empty<string>();
    [SerializeField] private Sprite[] images = System.Array.Empty<Sprite>();

    public bool TryGetRandomTip(out string tip)
    {
        tip = null;
        if (tips == null || tips.Length == 0)
            return false;

        for (int attempt = 0; attempt < tips.Length; attempt++)
        {
            string candidate = tips[Random.Range(0, tips.Length)];
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                tip = candidate.Trim();
                return true;
            }
        }

        return false;
    }

    public bool TryGetRandomImage(out Sprite sprite)
    {
        sprite = null;
        if (images == null || images.Length == 0)
            return false;

        for (int attempt = 0; attempt < images.Length; attempt++)
        {
            Sprite candidate = images[Random.Range(0, images.Length)];
            if (candidate != null)
            {
                sprite = candidate;
                return true;
            }
        }

        return false;
    }
}
