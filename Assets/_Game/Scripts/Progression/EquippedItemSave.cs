using System;

namespace Houkimajo.Progression
{
    [Serializable]
    public sealed class EquippedItemSave
    {
        public EquipmentSlot slot;
        public string itemId;
    }
}
