using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameHUD : MonoBehaviour
{
    public static GameHUD Instance { get; private set; }

    [System.Serializable]
    public class PowerupIconSlot
    {
        public PowerupKind kind;
        public GameObject root;
        public Image icon;
        public TMP_Text timerText;
    }

    public TMP_Text AmmmoText1;
    public TMP_Text AmmmoText2;
    public TMP_Text ObjectiveText;
    public RectTransform ObjectivePanel;

    public RectTransform PowerupsPanel;
    public PowerupIconSlot[] PowerupIcons;

    [Tooltip("Anchored Y position when visible")]
    public float visibleY;

    [Tooltip("Anchored Y position when hidden")]
    public float invisibleY;

    public float speed = 10f;

    private float targetY;
    private Coroutine hideCoroutine;

    public GameObject player;
    private GunManager manager;
    private PlayerPowerups powerups;

    private void Awake()
    {
        Instance = this;
        if (player != null)
        {
            manager = player.GetComponent<GunManager>();
            powerups = player.GetComponent<PlayerPowerups>();
        }

        targetY = invisibleY;
        if (ObjectivePanel != null)
        {
            Vector2 pos = ObjectivePanel.anchoredPosition;
            pos.y = invisibleY;
            ObjectivePanel.anchoredPosition = pos;
        }

        RefreshPowerups();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void Bind(GunManager guns, Health health)
    {
    }

    public void Update()
    {
        if (manager != null)
        {
            string final = manager.weaponammo.ToString() + "/" + manager.EffectiveMaxAmmo;
            if (AmmmoText1 != null) AmmmoText1.text = final;
            if (AmmmoText2 != null) AmmmoText2.text = final;
        }

        if (ObjectivePanel != null)
        {
            Vector2 current = ObjectivePanel.anchoredPosition;
            float nextY = Mathf.Lerp(current.y, targetY, speed * Time.deltaTime);
            ObjectivePanel.anchoredPosition = new Vector2(current.x, nextY);
        }

        RefreshPowerups();
    }

    public void ShowStory(string message, float seconds)
    {
        Debug.Log($"[Story] {message}");
        if (ObjectiveText != null)
        {
            ObjectiveText.text = message;
        }

        targetY = visibleY;

        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
        }
        hideCoroutine = StartCoroutine(HideStory(seconds));
    }

    private IEnumerator HideStory(float secs)
    {
        yield return new WaitForSeconds(secs);
        targetY = invisibleY;
        hideCoroutine = null;
    }

    private void RefreshPowerups()
    {
        if (PowerupsPanel == null && (PowerupIcons == null || PowerupIcons.Length == 0))
            return;

        bool any = false;

        if (PowerupIcons != null)
        {
            for (int i = 0; i < PowerupIcons.Length; i++)
            {
                PowerupIconSlot slot = PowerupIcons[i];
                if (slot == null)
                    continue;

                bool active = powerups != null && powerups.IsActive(slot.kind);
                if (active && slot.icon != null && slot.icon.sprite == null)
                    active = false;

                GameObject root = slot.root != null
                    ? slot.root
                    : (slot.icon != null ? slot.icon.gameObject : null);

                if (root != null && root.activeSelf != active)
                    root.SetActive(active);

                if (!active)
                    continue;

                any = true;

                if (slot.timerText != null)
                {
                    float timeLeft = powerups.TimeLeft(slot.kind);
                    slot.timerText.text = timeLeft >= 0f
                        ? Mathf.CeilToInt(timeLeft).ToString()
                        : string.Empty;
                }
            }
        }

        if (PowerupsPanel != null && PowerupsPanel.gameObject.activeSelf != any)
            PowerupsPanel.gameObject.SetActive(any);
    }
}
