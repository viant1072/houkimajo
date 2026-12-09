using System;
using Houkimajo.Progression;
using Houkimajo.Systems;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Houkimajo.UI
{
    public class BossChestUI : MonoBehaviour
    {
        private Canvas overlay;
        private Text status;
        private Button claim;
        private PendingChestSave reward;
        private Action<int> onClaimed;
        private Action retrySave;

        public void Show(PendingChestSave chest, Action<int> claimed)
        {
            reward = chest;
            onClaimed = claimed;
            Cursor.visible = true;
            Build();
        }

        public void ShowSaveError(string message, Action retry)
        {
            retrySave = retry;
            Cursor.visible = true;
            Build();
            status.text = message;
        }

        private void Build()
        {
            if (EventSystem.current == null)
            {
                var eventSystem = new GameObject("Chest EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                eventSystem.transform.SetParent(transform.parent, false);
            }

            var screen = new GameObject("Mở rương", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            screen.transform.SetParent(transform, false);
            overlay = screen.GetComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder = 150;
            var scaler = screen.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            var shade = Region("Backdrop", screen.transform, Vector2.zero, Vector2.one);
            shade.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.02f, 0.09f, 0.8f);
            var panel = Region("Chest Panel", shade, new Vector2(0.28f, 0.12f), new Vector2(0.72f, 0.88f));
            panel.gameObject.AddComponent<ArcanePanelGraphic>().Configure(ArcanePanelGraphic.PanelStyle.Window);
            panel.gameObject.AddComponent<ArcaneWindowFade>();
            Label("Mở rương", panel, 0.82f, 0.96f, 38, new Color(1f, 0.82f, 0.55f));

            var artwork = Region("Rương", panel, new Vector2(0.30f, 0.46f), new Vector2(0.70f, 0.81f));
            var image = artwork.gameObject.AddComponent<Image>();
            image.sprite = Resources.Load<Sprite>("ProgressionArt/boss_chest");
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.enabled = image.sprite != null;

            var details = Label(reward != null ? BuildDetails() : "Phần thưởng đang chờ lưu.", panel, 0.24f, 0.47f, 25, Color.white);
            details.lineSpacing = 1.2f;
            status = Label("", panel, 0.16f, 0.24f, 16, new Color(1f, 0.72f, 0.68f));
            var button = DefaultControls.CreateButton(new DefaultControls.Resources());
            button.name = reward != null ? "Nhận" : "Thử lưu lại";
            var rect = (RectTransform)button.transform;
            rect.SetParent(panel, false);
            rect.anchorMin = new Vector2(0.26f, 0.05f);
            rect.anchorMax = new Vector2(0.74f, 0.16f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            button.GetComponent<Image>().color = new Color(0.42f, 0.25f, 0.63f);
            var buttonText = button.GetComponentInChildren<Text>();
            buttonText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            buttonText.text = button.name;
            buttonText.fontSize = 28;
            buttonText.color = Color.white;
            claim = button.GetComponent<Button>();
            claim.onClick.AddListener(reward != null ? Claim : Retry);
        }

        private void Retry()
        {
            overlay.gameObject.SetActive(false);
            retrySave?.Invoke();
            Destroy(gameObject);
        }

        private string BuildDetails()
        {
            string details = $"+{reward.gold} vàng     +{reward.spellStones} đá phép";
            if (string.IsNullOrEmpty(reward.itemId)) return details;
            var item = ProgressionService.Catalog.FindItem(reward.itemId);
            if (item == null) return details;
            string itemName = item.DisplayName;
            return reward.shards > 0
                ? $"{details}\n{itemName} · +{reward.shards} mảnh"
                : $"{details}\n{itemName}";
        }

        private void Claim()
        {
            if (reward == null || claim == null || !claim.interactable) return;
            claim.interactable = false;
            if (!ProgressionService.TryAcknowledgeChest(reward.stageId, reward.stageIndex, out string message))
            {
                status.text = message;
                claim.interactable = true;
                return;
            }

            int stageIndex = reward.stageIndex;
            reward = null;
            onClaimed?.Invoke(stageIndex);
        }

        private static Text Label(string value, Transform parent, float bottom, float top, int size, Color color)
        {
            var rect = Region("Text", parent, new Vector2(0.06f, bottom), new Vector2(0.94f, top));
            var text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.text = value;
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform Region(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }
    }
}
