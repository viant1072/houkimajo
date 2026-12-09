using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Houkimajo.Systems;

namespace Houkimajo.UI
{
    /// <summary>
    /// Menu chính: Bắt đầu từ màn 1 hoặc Chơi tiếp từ tiến trình đã lưu.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private StageCatalogSO catalog;
        [SerializeField] private Button continueButton;
        [SerializeField] private Text continueLabel;
        [SerializeField] private Button newGameButton;
        [SerializeField] private Text newGameLabel;
        [SerializeField] private Button merchantButton;
        [SerializeField] private Text progressText;

        private bool hasProgress;
        private int continueStageIndex;
        private bool loading;

        private void Start()
        {
            Cursor.visible = true;
            GameManager.Instance?.SetState(GameState.MainMenu);
            Time.timeScale = 1f;

            var save = SaveSystem.Load();
            int stageCount = catalog != null ? catalog.Count : 1;
            hasProgress = SaveSystem.HasSave;
            // Phá đảo rồi thì "Chơi tiếp" vào lại màn cuối.
            continueStageIndex = Mathf.Clamp(save.highestStageCleared + 1, 0, Mathf.Max(0, stageCount - 1));

            if (continueButton != null)
            {
                continueButton.interactable = hasProgress;
                continueButton.onClick.AddListener(Continue);
            }
            if (continueLabel != null)
                continueLabel.text = save.pendingChest != null ? "Chơi tiếp — Nhận rương"
                    : hasProgress ? $"Chơi tiếp — Màn {continueStageIndex + 1}" : "Chơi tiếp";

            if (newGameButton != null) newGameButton.onClick.AddListener(NewGame);
            if (merchantButton != null) merchantButton.onClick.AddListener(OpenMerchant);
            if (newGameLabel != null)
                newGameLabel.text = hasProgress ? "Chơi mới (xoá tiến trình)" : "Bắt đầu";

            if (progressText != null)
            {
                int cleared = Mathf.Min(save.highestStageCleared + 1, stageCount);
                progressText.text = hasProgress
                    ? $"Đã qua {cleared}/{stageCount} màn · Vàng {save.gold}"
                    : "Chưa có tiến trình";
            }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                if (hasProgress) Continue();
                else NewGame();
            }
        }

        public void Continue()
        {
            if (loading || !hasProgress) return;
            if (ResumePendingChest()) return;
            loading = true;
            SceneFlow.LoadStage(continueStageIndex);
        }

        public void NewGame()
        {
            if (loading) return;
            loading = true;
            SaveSystem.Delete();
            SceneFlow.LoadStage(0);
        }

        public void OpenMerchant()
        {
            if (loading || ResumePendingChest()) return;
            loading = true;
            SceneFlow.LoadMerchant();
        }

        private bool ResumePendingChest()
        {
            var pending = SaveSystem.Load().pendingChest;
            if (pending == null) return false;

            loading = true;
            var panel = new GameObject("Recovered Boss Chest");
            panel.transform.SetParent(transform, false);
            panel.AddComponent<BossChestUI>().Show(pending, SceneFlow.LoadMerchant);
            return true;
        }
    }
}
