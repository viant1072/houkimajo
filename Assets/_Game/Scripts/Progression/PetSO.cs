using UnityEngine;

namespace Houkimajo.Progression
{
    [CreateAssetMenu(menuName = "Houkimajo/Progression/Pet")]
    public sealed class PetSO : EquipmentSO
    {
        public override EquipmentSlot Slot => EquipmentSlot.Pet;
        public override EquipmentRarity Rarity => EquipmentRarity.SSS;
    }
}
