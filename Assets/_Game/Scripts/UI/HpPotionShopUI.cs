using Houkimajo.Player;
using Houkimajo.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Houkimajo.UI
{
    /// <summary>Hiển thị ô dùng nhanh Bình HP trên HUD của trận.</summary>
    public class HpPotionShopUI : MonoBehaviour
    {
        [SerializeField] private HpPotionInventory inventory;
        [SerializeField] private PlayerHealth health;
        [SerializeField] private RectTransform quickRoot;
        [SerializeField] private Text quickCount;
        [SerializeField] private Text quickStatus;
        [SerializeField] private Button quickButton;
        [SerializeField] private Text hintText;
        [SerializeField] private GameObject overlay;

        private Canvas canvas;
        private Rect lastSafe;
        private int lastWidth = -1;
        private int lastHeight = -1;

        private void Awake()
        {
            canvas = GetComponent<Canvas>();
            if (hintText != null)
                hintText.gameObject.SetActive(false);
            if (overlay != null)
                overlay.SetActive(false);
        }

        private void OnEnable()
        {
            if (inventory != null)
                inventory.OnChanged += Refresh;
            if (health != null)
                health.OnHPChanged += HandleHealthChanged;
            if (quickButton != null)
                quickButton.onClick.AddListener(UsePotion);
            Refresh();
        }

        private void OnDisable()
        {
            if (inventory != null)
                inventory.OnChanged -= Refresh;
            if (health != null)
                health.OnHPChanged -= HandleHealthChanged;
            if (quickButton != null)
                quickButton.onClick.RemoveListener(UsePotion);
        }

        private void Update()
        {
            Fit();
            RefreshButton();
        }

        private void HandleHealthChanged(int current, int maximum)
        {
            RefreshButton();
        }

        private void UsePotion()
        {
            if (inventory != null)
                inventory.TryUse(out _);
        }

        private void RefreshButton()
        {
            if (quickButton != null)
            {
                bool canUse = inventory != null && inventory.CanUse;
                if (quickButton.interactable != canUse)
                    quickButton.interactable = canUse;
            }
        }

        private void Refresh()
        {
            if (inventory == null)
                return;

            RefreshButton();
            if (quickCount != null)
                quickCount.text = $"x{inventory.Count}";
            if (quickStatus != null)
            {
                int cooldown = Mathf.CeilToInt(inventory.CooldownRemaining);
                quickStatus.text = cooldown > 0 ? $"{cooldown}s" : "[1] HP";
            }
        }

        private void Fit()
        {
            if (quickRoot == null)
                return;
            Rect safe = Screen.safeArea;
            if (lastWidth == Screen.width && lastHeight == Screen.height && lastSafe == safe)
                return;

            lastWidth = Screen.width;
            lastHeight = Screen.height;
            lastSafe = safe;
            float factor = canvas != null ? Mathf.Max(0.01f, canvas.scaleFactor) : 1f;
            float scale = Mathf.Min(1f, safe.width / factor / 1280f);
            quickRoot.localScale = Vector3.one * scale;
            quickRoot.anchoredPosition = new Vector2((safe.xMin + safe.width * 0.2f) / factor,
                safe.yMin / factor + 38f * scale);
        }
    }
}
