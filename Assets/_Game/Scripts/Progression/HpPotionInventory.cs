using System;
using Houkimajo.Player;
using Houkimajo.Systems;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Houkimajo.Progression
{
    /// <summary>Khôi phục và dùng bình HP đã mua khi người chơi đang trong trận.</summary>
    public class HpPotionInventory : MonoBehaviour
    {
        [SerializeField, Min(1)] private int price = 60;
        [SerializeField, Min(1)] private int healAmount = 40;
        [SerializeField, Min(1)] private int maxStack = 9;
        [SerializeField, Min(0f)] private float useCooldown = 2f;

        private PlayerHealth health;
        private Wallet wallet;
        private int count;
        private float remaining;
        private bool initialized;
        private bool busy;
        private int displayedSeconds;

        public int Count => count;
        public int Price => Mathf.Max(1, ProgressionService.Catalog?.PotionPrice ?? price);
        public int HealAmount => Mathf.Max(1, healAmount);
        public int MaxStack => Mathf.Max(1, ProgressionService.Catalog?.PotionMaxStack ?? maxStack);
        public float CooldownRemaining => remaining;
        public bool CanUse => initialized && !busy && IsPlaying && count > 0 && remaining <= 0f
            && health != null && health.CurrentHP > 0 && health.CurrentHP < health.MaxHP;
        public event Action OnChanged;

        private static bool IsPlaying => GameManager.Instance?.CurrentState == GameState.Playing && Time.timeScale > 0f;

        private void Awake()
        {
            health = GetComponent<PlayerHealth>();
            wallet = GetComponent<Wallet>();
        }

        public void Initialize()
        {
            if (initialized)
                return;
            Restore(SaveSystem.Load());
        }

        public void Restore(SaveData save)
        {
            if (save == null)
                return;
            count = Mathf.Clamp(save.hpPotionCount, 0, MaxStack);
            remaining = float.IsNaN(save.hpPotionCooldown) || float.IsInfinity(save.hpPotionCooldown)
                ? 0f : Mathf.Clamp(save.hpPotionCooldown, 0f, Mathf.Max(0f, useCooldown));
            displayedSeconds = Mathf.CeilToInt(remaining);
            initialized = true;
            OnChanged?.Invoke();
        }

        public void Capture(SaveData save)
        {
            if (!initialized || save == null)
                return;
            save.hpPotionCount = count;
            save.hpPotionCooldown = remaining;
        }

        private void Update()
        {
            if (!initialized || !IsPlaying)
                return;

            TickCooldown();
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame))
                TryUse(out _);
        }

        private void TickCooldown()
        {
            if (remaining <= 0f)
                return;
            remaining = Mathf.Max(0f, remaining - Time.deltaTime);
            int seconds = Mathf.CeilToInt(remaining);
            if (seconds == displayedSeconds)
                return;
            displayedSeconds = seconds;
            if (remaining <= 0f)
                SavePotionState(count, remaining);
            OnChanged?.Invoke();
        }

        public bool TryUse(out string message)
        {
            message = "Không thể dùng bình lúc này.";
            if (!initialized || !IsPlaying || busy || health == null || health.CurrentHP <= 0)
                return false;
            if (count <= 0)
            {
                message = "Chưa có Bình HP. Mua tại thương nhân.";
                return false;
            }
            if (remaining > 0f)
            {
                message = "Bình HP đang hồi dùng.";
                return false;
            }
            if (health.CurrentHP >= health.MaxHP)
            {
                message = "HP đã đầy.";
                return false;
            }

            busy = true;
            try
            {
                float nextCooldown = Mathf.Max(0f, useCooldown);
                if (!SavePotionState(count - 1, nextCooldown))
                {
                    message = "Chưa lưu được Bình HP. Hãy thử lại.";
                    return false;
                }

                count--;
                remaining = nextCooldown;
                displayedSeconds = Mathf.CeilToInt(remaining);
                int restored = health.Heal(HealAmount);
                message = $"Hồi +{restored} HP. Còn {count} bình.";
            }
            finally
            {
                busy = false;
            }

            OnChanged?.Invoke();
            return true;
        }

        private bool SavePotionState(int nextCount, float nextCooldown)
        {
            return SaveSystem.TryUpdate(save =>
            {
                if (wallet != null)
                    save.gold = wallet.Gold;
                save.hpPotionCount = nextCount;
                save.hpPotionCooldown = nextCooldown;
            });
        }
    }
}
