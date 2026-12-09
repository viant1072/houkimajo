using System;
using System.Collections.Generic;
using Houkimajo.Progression;
using Houkimajo.Skills;
using UnityEngine;

namespace Houkimajo.Player
{
    /// <summary>Tính lại chỉ số khi trang bị đổi và áp cùng bản chụp vào gameplay.</summary>
    [DisallowMultipleComponent]
    public class PlayerStats : MonoBehaviour
    {
        private const string BaseStatsPath = "PlayerBaseStats";
        private static PlayerBaseStatsSO baseStats;
        private static readonly EquipmentSlot[] slots = (EquipmentSlot[])Enum.GetValues(typeof(EquipmentSlot));

        private PlayerHealth health;
        private PlayerMana mana;
        private PlayerController controller;
        private PlayerShooting shooting;
        private GrazeDetector graze;
        private SkillCaster caster;
        private StaffSO staff;
        private int staffLevel;
        private IReadOnlyList<StatModifier> passiveModifiers;
        private bool initialized;

        public PlayerStatValues Current { get; private set; }
        public event Action OnStatsChanged;

        public static PlayerStats Attach(PlayerHealth playerHealth)
        {
            if (playerHealth == null)
                return null;

            var stats = playerHealth.GetComponent<PlayerStats>();
            if (stats == null)
                stats = playerHealth.gameObject.AddComponent<PlayerStats>();
            if (stats.GetComponent<PlayerEquipmentVisuals>() == null)
                stats.gameObject.AddComponent<PlayerEquipmentVisuals>();
            stats.Refresh();
            stats.caster?.ResetUltimateEnergy();
            return stats;
        }

        /// <summary>Dùng cùng công thức cho chỉ số đang mặc và kết quả thử lắp/tháo ở UI.</summary>
        public static PlayerStatValues Evaluate(EquipmentSO candidate = null, EquipmentSlot? clearedSlot = null)
        {
            return EvaluateWithPassives(candidate, clearedSlot, null);
        }

        public PlayerStatValues Preview(EquipmentSO candidate = null, EquipmentSlot? clearedSlot = null)
        {
            return EvaluateWithPassives(candidate, clearedSlot, passiveModifiers);
        }

        public void SetPassiveModifiers(IReadOnlyList<StatModifier> modifiers)
        {
            passiveModifiers = modifiers;
            Refresh();
        }

        private static PlayerStatValues EvaluateWithPassives(
            EquipmentSO candidate, EquipmentSlot? clearedSlot, IReadOnlyList<StatModifier> passives)
        {
            if (baseStats == null)
                baseStats = Resources.Load<PlayerBaseStatsSO>(BaseStatsPath);
            var values = baseStats != null
                ? baseStats.CreateValues()
                : new PlayerStatValues(100f, 100f, 5f, 6f, 10f);

            foreach (var slot in slots)
            {
                if (slot == clearedSlot)
                    continue;
                var item = candidate != null && candidate.Slot == slot ? candidate : ProgressionService.GetEquipped(slot);
                if (item == null)
                    continue;
                var owned = ProgressionService.GetOwned(item.Id);
                if (owned == null)
                    continue;

                float scale = ProgressionService.GetModifierScale(item, owned.level);
                foreach (var modifier in item.BaseModifiers)
                    values = values.WithModifier(modifier.stat, modifier.value * scale);
            }

            if (passives != null)
            {
                foreach (var modifier in passives)
                    values = values.WithModifier(modifier.stat, modifier.value);
            }
            return values;
        }

        private void Awake()
        {
            health = GetComponent<PlayerHealth>();
            mana = GetComponent<PlayerMana>();
            controller = GetComponent<PlayerController>();
            shooting = GetComponent<PlayerShooting>();
            graze = GetComponentInChildren<GrazeDetector>();
            caster = GetComponent<SkillCaster>();
        }

        private void OnEnable()
        {
            ProgressionService.EquipmentChanged += Refresh;
        }

        private void OnDisable()
        {
            ProgressionService.EquipmentChanged -= Refresh;
        }

        private void Refresh()
        {
            var next = Preview();
            if (!initialized || !next.Equals(Current))
            {
                Current = next;
                health?.ApplyStats(next);
                mana?.ApplyStats(next);
                controller?.ApplyStats(next);
                shooting?.ApplyStats(next);
                graze?.ApplyStats(next);
                caster?.ApplyStats(next);
                initialized = true;
                OnStatsChanged?.Invoke();
            }

            var nextStaff = ProgressionService.GetEquipped(EquipmentSlot.Staff) as StaffSO;
            int nextStaffLevel = nextStaff != null ? ProgressionService.GetOwned(nextStaff.Id)?.level ?? 1 : 0;
            if (nextStaff == staff && nextStaffLevel == staffLevel)
                return;

            staff = nextStaff;
            staffLevel = nextStaffLevel;
            if (staff != null)
                caster?.ApplyStaff(staff, staffLevel);
        }
    }
}
