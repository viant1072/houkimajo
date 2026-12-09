using Houkimajo.Systems;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static Houkimajo.UI.ProgressionWindow;

namespace Houkimajo.UI
{
    /// <summary>Điều khiển bay, điểm tương tác và cổng ra trong scene Merchant.</summary>
    [DisallowMultipleComponent]
    public sealed class MerchantMap : MonoBehaviour
    {
        private static readonly Vector2 StartPosition = new Vector2(628f, -430f);
        private static readonly Vector2 ShopPosition = new Vector2(340f, -324f);
        private static readonly Vector2 PortalPosition = new Vector2(978f, -409f);
        private const float InteractionRadius = 112f;
        private const float FlightSpeed = 330f;

        [SerializeField, Tooltip("Danh mục dùng chung với menu chính và màn chơi")]
        private StageCatalogSO stageCatalog;
        [SerializeField, Tooltip("Phông nền map thương nhân")]
        private Sprite backdrop;
        [SerializeField, Tooltip("Ảnh nhân vật thương nhân ở điểm tương tác")]
        private Sprite merchantPortrait;
        [SerializeField, Tooltip("Các frame bay theo thứ tự phát vòng lặp")]
        private Sprite[] flightFrames;

        private GameManager manager;
        private MerchantWindow shop;
        private RectTransform exitShade;
        private Image traveler;
        private Text hint;
        private Text exitStatus;
        private Vector2 position;
        private bool leaving;

        private void Start()
        {
            manager = GameManager.Instance;
            if (manager == null)
                manager = new GameObject("GameManager").AddComponent<GameManager>();
            manager.SetState(GameState.Merchant);
            Cursor.visible = true;
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var overlay = CreateOverlay(transform, "MerchantOverlay", 10);
            var background = Icon(overlay, "Backdrop", 0, 0, 0, 0);
            background.sprite = backdrop;
            background.color = backdrop == null ? new Color(0.12f, 0.08f, 0.19f) : new Color(0.62f, 0.54f, 0.71f);
            background.preserveAspect = false;
            background.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            background.rectTransform.anchorMin = Vector2.zero;
            background.rectTransform.anchorMax = Vector2.one;
            background.rectTransform.offsetMin = background.rectTransform.offsetMax = Vector2.zero;
            if (backdrop != null)
            {
                var aspect = background.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                aspect.aspectRatio = backdrop.rect.width / backdrop.rect.height;
            }

            var field = Rect(overlay, "FlyingArea", 0, 0, 1280, 720);
            field.anchorMin = field.anchorMax = new Vector2(0.5f, 0.5f);
            field.anchoredPosition = new Vector2(-640f, 360f);
            var heading = Panel(field, "SceneTitle", 390, 20, 500, 58, ArcanePanelGraphic.PanelStyle.Window);
            Label(heading, "Thương nhân", 12, 7, 476, 46, 26);
            AddMerchant(field);
            AddLandmark(field, "Cổng ra", "◇", PortalPosition);
            traveler = Icon(field, "Player", 0, 0, 134, 134);
            traveler.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            position = StartPosition;
            traveler.rectTransform.anchoredPosition = position;
            traveler.sprite = AvatarFrame(0f);
            var prompt = Panel(field, "InputHint", 381, 650, 518, 48, ArcanePanelGraphic.PanelStyle.Window);
            hint = Label(prompt, "WASD / phím mũi tên để bay", 8, 2, 502, 44, 19);

            shop = gameObject.AddComponent<MerchantWindow>();
            shop.Build(overlay, AvatarFrame, CloseWindows);
            BuildExitWindow(overlay);
        }

        private void Update()
        {
            if (manager == null || leaving || Keyboard.current == null)
                return;

            var keyboard = Keyboard.current;
            if (manager.CurrentState == GameState.Shop)
            {
                if (keyboard.escapeKey.wasPressedThisFrame && !shop.DismissRollResult())
                    CloseWindows();
                return;
            }

            if (manager.CurrentState != GameState.Merchant)
                return;

            float x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f)
                - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
            float y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f)
                - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);
            UpdateFlight(new Vector2(x, y), keyboard.fKey.wasPressedThisFrame, Time.deltaTime);
        }

        private void UpdateFlight(Vector2 input, bool interact, float deltaTime)
        {
            position += Vector2.ClampMagnitude(input, 1f) * (FlightSpeed * deltaTime);
            position.x = Mathf.Clamp(position.x, 70f, 1210f);
            position.y = Mathf.Clamp(position.y, -617f, -150f);
            traveler.rectTransform.anchoredPosition = position + Vector2.up * (Mathf.Sin(Time.time * 5f) * 4f);
            if (input.x != 0f) traveler.rectTransform.localScale = new Vector3(Mathf.Sign(input.x), 1f, 1f);
            traveler.sprite = AvatarFrame(Time.time);

            bool nearShop = IsNear(ShopPosition);
            bool nearPortal = IsNear(PortalPosition);
            string prompt = nearShop ? "F  ·  Gặp thương nhân" : nearPortal ? "F  ·  Mở cổng ra" : "WASD / phím mũi tên để bay";
            if (hint.text != prompt) hint.text = prompt;
            if (!interact)
                return;
            if (nearShop)
            {
                manager.SetState(GameState.Shop);
                shop.Open();
            }
            else if (nearPortal)
            {
                manager.SetState(GameState.Shop);
                exitStatus.text = string.Empty;
                exitShade.gameObject.SetActive(true);
            }
        }

        private Sprite AvatarFrame(float seconds)
        {
            if (flightFrames == null || flightFrames.Length == 0) return null;
            return flightFrames[Mathf.FloorToInt(seconds * 6f) % flightFrames.Length];
        }

        private bool IsNear(Vector2 marker)
        {
            return (position - marker).sqrMagnitude <= InteractionRadius * InteractionRadius;
        }

        private void AddMerchant(Transform parent)
        {
            if (merchantPortrait == null)
            {
                AddLandmark(parent, "Thương nhân", "✦", ShopPosition);
                return;
            }

            var portrait = Icon(parent, "Merchant NPC", ShopPosition.x - 79, -ShopPosition.y - 137, 158, 204);
            portrait.sprite = merchantPortrait;
            var plate = Panel(parent, "MerchantName", ShopPosition.x - 83, -ShopPosition.y + 62, 166, 39);
            Label(plate, "Thương nhân", 8, 3, 150, 32, 18);
        }

        private static void AddLandmark(Transform parent, string name, string symbol, Vector2 location)
        {
            var marker = Panel(parent, name, location.x - 83, -location.y - 71, 166, 142,
                ArcanePanelGraphic.PanelStyle.Window);
            var emblem = Label(marker, symbol, 20, 17, 126, 74, 43);
            emblem.color = new Color(0.96f, 0.70f, 0.40f);
            Label(marker, name, 12, 90, 142, 36, 18);
        }

        private void BuildExitWindow(Transform overlay)
        {
            exitShade = Shade(overlay);
            var exit = Window(exitShade, "MerchantExit", 620, 428);
            Label(exit, "Cổng ra", 20, 18, 580, 50, 28);
            var save = SaveSystem.Load();
            int count = stageCatalog != null ? stageCatalog.Count : 0;
            int unlocked = Mathf.Clamp(save.highestStageCleared + 1, 0, Mathf.Max(0, count - 1));
            int arrival = GameSession.MerchantFromStageIndex;
            int next = Mathf.Max(arrival + 1, save.highestStageCleared + 1);
            float choiceY = 88;
            if (next < count && next <= unlocked)
            {
                var stage = stageCatalog.Get(next);
                if (stage != null)
                {
                    Action(exit, $"Màn tiếp theo · {stage.stageName}", 70, choiceY, 480, 48, () => Leave(next));
                    choiceY += 58;
                }
            }

            var stages = Scroll(exit, 70, choiceY, 480, 204);
            int option = 0;
            for (int i = 0; i <= unlocked && i < count; i++)
            {
                if (i == next || stageCatalog.Get(i) == null) continue;
                int index = i;
                Action(stages.content, stageCatalog.Get(index).stageName, 5, option * 50, 470, 44, () => Leave(index));
                option++;
            }

            stages.content.sizeDelta = new Vector2(480, Mathf.Max(204, option * 50));
            stages.gameObject.SetActive(option > 0);
            exitStatus = Label(exit, string.Empty, 35, 350, 550, 29, 16);
            Action(exit, "Quay lại", 70, 383, 213, 36, CloseWindows);
            Action(exit, "Về menu", 337, 383, 213, 36, () => Leave(-1));
            exitShade.gameObject.SetActive(false);
        }

        private void CloseWindows()
        {
            shop.Close();
            exitShade.gameObject.SetActive(false);
            manager.SetState(GameState.Merchant);
        }

        private void Leave(int stageIndex)
        {
            if (leaving) return;
            var save = SaveSystem.Load();
            if (stageIndex >= 0 && (stageCatalog == null || stageIndex >= stageCatalog.Count
                || stageIndex > save.highestStageCleared + 1))
                return;
            if (!SaveSystem.Save(save))
            {
                exitStatus.text = "Chưa lưu được tiến trình. Hãy thử lại.";
                return;
            }

            leaving = true;
            if (stageIndex < 0)
                SceneFlow.LoadMainMenu();
            else
                SceneFlow.LoadStage(stageIndex);
        }
    }
}
