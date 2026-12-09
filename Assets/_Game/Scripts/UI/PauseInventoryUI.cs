using Houkimajo.Player;
using Houkimajo.Systems;
using UnityEngine;
using UnityEngine.InputSystem;
using static Houkimajo.UI.ProgressionWindow;

namespace Houkimajo.UI
{
    [DefaultExecutionOrder(-100)]
    public class PauseInventoryUI : MonoBehaviour
    {
        private RectTransform overlay;
        private RectTransform menu;
        private RectTransform sheet;
        private EquipmentPanel equipmentPanel;
        private PlayerHealth player;
        private PlayerFlightAnimation flight;
        private SpriteRenderer playerRenderer;

        public void Bind(PlayerHealth health)
        {
            player = health;
            if (health == null) return;
            flight = health.GetComponentInChildren<PlayerFlightAnimation>();
            playerRenderer = health.GetComponentInChildren<SpriteRenderer>();
        }

        private void Update()
        {
            var game = GameManager.Instance;
            if (game == null || player == null) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                if (game.CurrentState == GameState.Playing)
                {
                    Pause();
                }
                else if (game.CurrentState == GameState.Paused && overlay != null && overlay.gameObject.activeSelf)
                {
                    if (sheet.gameObject.activeSelf) ShowMenu();
                    else Resume();
                }
            }
            if (overlay != null && overlay.gameObject.activeSelf && game.CurrentState != GameState.Paused)
                overlay.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            if (overlay != null && overlay.gameObject.activeSelf && GameManager.Instance?.CurrentState == GameState.Paused)
                Resume();
        }

        private void Resume()
        {
            overlay.gameObject.SetActive(false);
            GameManager.Instance?.SetState(GameState.Playing);
        }

        private void Pause()
        {
            if (overlay == null) Build();
            GameManager.Instance.SetState(GameState.Paused);
            overlay.gameObject.SetActive(true);
            ShowMenu();
        }

        private void ShowMenu()
        {
            sheet.gameObject.SetActive(false);
            menu.gameObject.SetActive(true);
        }

        private void OpenSheet(EquipmentPanel.Filter filter)
        {
            menu.gameObject.SetActive(false);
            sheet.gameObject.SetActive(true);
            equipmentPanel.Open(filter);
        }

        private Sprite AvatarFrame(float seconds)
        {
            return flight != null ? flight.PreviewFrame(seconds) : playerRenderer != null ? playerRenderer.sprite : null;
        }

        private void Build()
        {
            overlay = CreateOverlay(transform, "PauseOverlay", 110);
            var shade = Shade(overlay);
            menu = Window(shade, "Pause", 370, 338);
            Label(menu, "Tạm dừng", 25, 20, 320, 55, 32);
            Action(menu, "Tiếp tục", 52, 90, 266, 52, Resume);
            Action(menu, "Kho đồ", 52, 155, 266, 52, () => OpenSheet(EquipmentPanel.Filter.All));
            Action(menu, "Trang bị", 52, 220, 266, 52, () => OpenSheet(EquipmentPanel.Filter.Equipment));
            sheet = Window(shade, "Inventory", 1200, 618);
            Label(sheet, "Kho đồ và trang bị", 25, 14, 1150, 48, 29);
            Action(sheet, "Quay lại", 1048, 19, 122, 38, ShowMenu);
            var content = Rect(sheet, "EquipmentPanel", 0, 65, 1200, 526);
            equipmentPanel = EquipmentPanel.Create(content, AvatarFrame, player, false);
        }
    }
}
