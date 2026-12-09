using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Houkimajo.UI
{
    internal static class ProgressionWindow
    {
        private static Font font;

        public static RectTransform CreateOverlay(Transform parent, string name, int order)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            root.transform.SetParent(parent, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return (RectTransform)root.transform;
        }

        public static RectTransform Shade(Transform parent)
        {
            var shade = Rect(parent, "Shade", 0, 0, 0, 0);
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            shade.offsetMin = shade.offsetMax = Vector2.zero;
            shade.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.025f, 0.08f, 0.75f);
            return shade;
        }

        public static RectTransform Window(Transform parent, string name, float width, float height)
        {
            var window = Panel(parent, name, 0, 0, width, height, ArcanePanelGraphic.PanelStyle.Window);
            window.anchorMin = window.anchorMax = window.pivot = new Vector2(0.5f, 0.5f);
            window.anchoredPosition = Vector2.zero;
            return window;
        }

        public static RectTransform Panel(Transform parent, string name, float x, float y, float width, float height,
            ArcanePanelGraphic.PanelStyle style = ArcanePanelGraphic.PanelStyle.Slot)
        {
            var rect = Rect(parent, name, x, y, width, height);
            rect.gameObject.AddComponent<ArcanePanelGraphic>().Configure(style);
            return rect;
        }

        public static Text Label(Transform parent, string value, float x, float y, float width, float height,
            int size, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var label = Rect(parent, "Label", x, y, width, height).gameObject.AddComponent<Text>();
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.font = font;
            label.fontSize = size;
            label.alignment = alignment;
            label.color = new Color(1f, 0.91f, 0.78f);
            label.raycastTarget = false;
            label.text = value;
            return label;
        }

        public static Button Action(Transform parent, string title, float x, float y, float width, float height,
            UnityAction clicked, int size = 19)
        {
            var rect = Panel(parent, title, x, y, width, height, ArcanePanelGraphic.PanelStyle.Button);
            var button = AddButton(rect, clicked);
            Label(rect, title, 4, 2, width - 8, height - 4, size);
            return button;
        }

        public static Button AddButton(RectTransform rect, UnityAction clicked)
        {
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Graphic>();
            button.onClick.AddListener(clicked);
            return button;
        }

        public static Image Icon(Transform parent, string name, float x, float y, float width, float height)
        {
            var icon = Rect(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            return icon;
        }

        public static ScrollRect Scroll(Transform parent, float x, float y, float width, float height)
        {
            var viewport = Rect(parent, "Scroll", x, y, width, height);
            viewport.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.02f, 0.075f, 0.55f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 34f;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.viewport = viewport;
            scroll.content = Rect(viewport, "Content", 0, 0, width, height);
            return scroll;
        }

        public static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, -y);
            return rect;
        }
    }
}
