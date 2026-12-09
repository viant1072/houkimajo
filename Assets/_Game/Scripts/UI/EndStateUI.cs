using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Houkimajo.Systems;

namespace Houkimajo.UI
{
    /// <summary>
    /// Màn Game Over, chờ Enter để chơi lại hoặc Esc về menu. Thắng màn dùng bảng rương.
    /// </summary>
    public class EndStateUI : MonoBehaviour
    {
        [SerializeField] private StageDirector director;
        [SerializeField] private Text endStateText;

        [Tooltip("Dòng nhỏ dưới chữ to: hướng dẫn phím / thông báo chuyển màn")]
        [SerializeField] private Text hintText;

        private bool waitingForRetryInput;

        private void OnEnable()
        {
            if (director == null) return;
            director.OnStageFailed += HandleStageFailed;
        }

        private void OnDisable()
        {
            if (director == null) return;
            director.OnStageFailed -= HandleStageFailed;
        }

        private void Update()
        {
            if (!waitingForRetryInput) return;

            // timeScale = 0 lúc Game Over nhưng Update vẫn chạy, đọc phím bình thường.
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                waitingForRetryInput = false;
                director.RetryStage();
            }
            else if (keyboard.escapeKey.wasPressedThisFrame)
            {
                waitingForRetryInput = false;
                SceneFlow.LoadMainMenu();
            }
        }

        private void HandleStageFailed()
        {
            Show("GAME OVER", "Enter: chơi lại màn   ·   Esc: về menu");
            waitingForRetryInput = true;
        }

        private void Show(string title, string hint)
        {
            if (endStateText != null)
            {
                endStateText.text = title;
                endStateText.gameObject.SetActive(true);
            }

            if (hintText != null)
            {
                hintText.text = hint;
                hintText.gameObject.SetActive(true);
            }
        }
    }
}
