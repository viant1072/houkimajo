using System;
using Houkimajo.Bullets;
using Houkimajo.Player;
using Houkimajo.Progression;
using Houkimajo.Skills;
using UnityEditor;
using UnityEngine;

namespace Houkimajo.EditorTools
{
    public static class ProgressionCombatChecks
    {
        [MenuItem("Houkimajo/Checks/Progression Combat")]
        public static void Run()
        {
            Check(PlayerHealth.DamageAfterDefense(20, HitKind.Physical, 0.20f, 0.15f) == 16, "Giáp áp dụng lên sát thương thường.");
            Check(PlayerHealth.DamageAfterDefense(20, HitKind.Magic, 0.20f, 0.15f) == 13, "Đạn Magic cộng giáp và kháng phép.");
            Check(PlayerHealth.DamageAfterDefense(20, HitKind.Magic, 0.55f, 0.25f) == 8, "Tổng giảm sát thương kẹp ở 60%.");
            Check(PlayerHealth.DamageAfterDefense(1, HitKind.Magic, 0.55f, 0.25f) == 1, "Mỗi hit gây sát thương mất ít nhất 1 HP.");

            var baseStats = AssetDatabase.LoadAssetAtPath<PlayerBaseStatsSO>(
                "Assets/_Game/Data/Progression/Resources/PlayerBaseStats.asset");
            Check(baseStats != null, "Có cấu hình chỉ số gốc trong Resources.");
            var values = baseStats.CreateValues();
            values = values.WithModifier(StatKind.BulletDamage, 2f)
                .WithModifier(StatKind.BulletDamagePercent, 0.10f)
                .WithModifier(StatKind.MoveSpeedPercent, 0.10f)
                .WithModifier(StatKind.MaxHP, 8f * 2.2f * (1f + 0.06f * 29));
            Check(values.BulletDamage == 13, "Sát thương cộng trước rồi nhân phần trăm.");
            Check(Mathf.Approximately(values.MoveSpeed, 6.6f), "Tốc độ áp hệ số phần trăm.");
            Check(values.MaxHP == 148, "Cộng đúng HP của áo SSS Lv30.");

            CheckStaffLoadouts();
            Debug.Log("PROGRESSION_COMBAT_CHECKS_PASS");
        }

        private static void CheckStaffLoadouts()
        {
            var catalog = ProgressionService.Catalog;
            Check(catalog != null && catalog.StarterStaff != null, "Danh mục có Gậy Ánh Sáng.");
            Check(catalog.StarterStaff.GetSkill(SkillSlot.Q) is HomingMissileSkillSO
                && catalog.StarterStaff.GetSkill(SkillSlot.E) is ShieldSkillSO
                && catalog.StarterStaff.GetSkill(SkillSlot.R) is StarBeamSkillSO, "Gậy Ánh Sáng có đủ ba skill mặc định.");

            int staffCount = 0;
            foreach (var item in catalog.Items)
            {
                if (!(item is StaffSO staff))
                    continue;
                staffCount++;
                foreach (SkillSlot slot in Enum.GetValues(typeof(SkillSlot)))
                {
                    SkillSO skill = staff.GetSkill(slot);
                    Check(skill != null && skill.slot == slot && skill.MaxLevel >= 5,
                        $"{staff.DisplayName} có skill hợp lệ cho ô {slot}.");
                }
            }
            Check(staffCount == 3, "Có đủ ba bộ kỹ năng theo ba gậy.");
            Check(StaffSO.SkillLevelFor(1) == 1 && StaffSO.SkillLevelFor(5) == 1
                && StaffSO.SkillLevelFor(6) == 2 && StaffSO.SkillLevelFor(12) == 3
                && StaffSO.SkillLevelFor(18) == 4 && StaffSO.SkillLevelFor(24) == 5
                && StaffSO.SkillLevelFor(30) == 5, "Cấp skill theo đúng các mốc lên cấp gậy.");
        }

        private static void Check(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
