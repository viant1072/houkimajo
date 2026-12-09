using Houkimajo.Player;
using Houkimajo.Progression;
using Houkimajo.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Houkimajo.EditorTools
{
    public static class HpPotionShopBuilder
    {
        [MenuItem("Houkimajo/Apply HP Potion Quick Bar")]
        public static void ApplyToCurrentScene()
        {
            var scene = SceneManager.GetActiveScene();
            PlayerHealth player = null;
            GameObject canvas = null;
            EventSystem events = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (player == null) player = root.GetComponentInChildren<PlayerHealth>();
                if (events == null) events = root.GetComponentInChildren<EventSystem>();
                if (root.name == "HUDCanvas") canvas = root;
            }
            if (player == null || canvas == null)
            {
                Debug.LogWarning("[Bình HP] Mở Stage01 có Player và HUD trước.");
                return;
            }

            var inventory = player.GetComponent<HpPotionInventory>();
            if (inventory == null) inventory = Undo.AddComponent<HpPotionInventory>(player.gameObject);
            var overlay = canvas.transform.Find("ShopOverlay");
            if (overlay != null) Undo.DestroyObjectImmediate(overlay.gameObject);

            if (canvas.GetComponent<GraphicRaycaster>() == null) Undo.AddComponent<GraphicRaycaster>(canvas);
            if (events == null)
            {
                var go = new GameObject("EventSystem", typeof(EventSystem));
                Undo.RegisterCreatedObjectUndo(go, "Create gameplay UI input");
                events = go.GetComponent<EventSystem>();
            }
            var legacyInput = events.GetComponent<StandaloneInputModule>();
            if (legacyInput != null) Undo.DestroyObjectImmediate(legacyInput);
            var module = events.GetComponent<InputSystemUIInputModule>();
            if (module == null)
            {
                module = Undo.AddComponent<InputSystemUIInputModule>(events.gameObject);
                module.AssignDefaultActions();
            }

            var quick = canvas.transform.Find("HpPotionQuickBar") as RectTransform;
            if (quick == null)
            {
                quick = (RectTransform)new GameObject("HpPotionQuickBar", typeof(RectTransform)).transform;
                quick.SetParent(canvas.transform, false);
                quick.anchorMin = quick.anchorMax = Vector2.zero;
                quick.sizeDelta = new Vector2(150f, 64f);
                var button = StageBootstrapper.CreateButton(quick, "UseQuick", "HP", new Vector2(-40f, 0f), out var label);
                ((RectTransform)button.transform).sizeDelta = new Vector2(50f, 50f);
                label.fontSize = 14;
                MakeLabel(quick, "Count", "x0", new Vector2(4f, 10f), 13);
                MakeLabel(quick, "Cooldown", "[1] HP", new Vector2(4f, -12f), 11);
            }
            var hint = quick.Find("Hint");
            if (hint != null) Undo.DestroyObjectImmediate(hint.gameObject);

            var view = canvas.GetComponent<HpPotionShopUI>();
            if (view == null) view = Undo.AddComponent<HpPotionShopUI>(canvas);
            var data = new SerializedObject(view);
            data.FindProperty("inventory").objectReferenceValue = inventory;
            data.FindProperty("health").objectReferenceValue = player;
            data.FindProperty("quickRoot").objectReferenceValue = quick;
            data.FindProperty("quickCount").objectReferenceValue = quick.Find("Count").GetComponent<Text>();
            data.FindProperty("quickStatus").objectReferenceValue = quick.Find("Cooldown").GetComponent<Text>();
            data.FindProperty("quickButton").objectReferenceValue = quick.Find("UseQuick").GetComponent<Button>();
            data.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static void MakeLabel(Transform parent, string name, string value, Vector2 position, int size)
        {
            var label = SceneBootstrapper.CreateHudText(parent, name, value, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), position);
            label.fontSize = size;
            label.rectTransform.sizeDelta = new Vector2(52f, 20f);
        }
    }
}
