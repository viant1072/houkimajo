using Houkimajo.Skills;
using UnityEngine;

namespace Houkimajo.Progression
{
    [CreateAssetMenu(menuName = "Houkimajo/Progression/Staff")]
    public sealed class StaffSO : EquipmentSO
    {
        [SerializeField] private SkillSO qSkill;
        [SerializeField] private SkillSO eSkill;
        [SerializeField] private SkillSO rSkill;

        public override EquipmentSlot Slot => EquipmentSlot.Staff;
        public override EquipmentRarity Rarity => EquipmentRarity.SSS;

        public SkillSO GetSkill(SkillSlot slot)
        {
            return slot switch
            {
                SkillSlot.Q => qSkill,
                SkillSlot.E => eSkill,
                SkillSlot.R => rSkill,
                _ => null
            };
        }

        public static int SkillLevelFor(int staffLevel)
        {
            if (staffLevel >= 24) return 5;
            if (staffLevel >= 18) return 4;
            if (staffLevel >= 12) return 3;
            if (staffLevel >= 6) return 2;
            return 1;
        }
    }
}
