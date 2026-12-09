using System;
using System.Collections.Generic;
using UnityEngine;

namespace Houkimajo.Progression
{
    [CreateAssetMenu(menuName = "Houkimajo/Progression/Equipment")]
    public class EquipmentSO : ScriptableObject
    {
        [SerializeField, Tooltip("ID ổn định dùng để lưu kho và trang bị.")] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private EquipmentSlot slot;
        [SerializeField] private EquipmentRarity rarity;
        [SerializeField, Tooltip("Chỉ số ở cấp 1 và hệ số bậc ×1.")] private StatModifier[] baseModifiers = Array.Empty<StatModifier>();
        [SerializeField] private Sprite icon;
        [SerializeField, Min(0), Tooltip("Giá 0 nếu món không bán ở thương nhân.")] private int price;
        [SerializeField, Tooltip("Prefab visual tùy chọn của tinh linh hoặc tinh thể.")] private GameObject visualPrefab;

        public string Id => id;
        public string DisplayName => displayName;
        public virtual EquipmentSlot Slot => slot;
        public virtual EquipmentRarity Rarity => rarity;
        public IReadOnlyList<StatModifier> BaseModifiers => baseModifiers;
        public Sprite Icon => icon;
        public int Price => price;
        public bool IsSoldInShop => price > 0 && Rarity <= EquipmentRarity.S
            && Slot != EquipmentSlot.Staff && Slot != EquipmentSlot.Pet;
        public GameObject VisualPrefab => visualPrefab;
        internal bool HasValidSlot => Slot switch
        {
            EquipmentSlot.Staff => this is StaffSO,
            EquipmentSlot.Pet => this is PetSO,
            _ => (int)Slot > (int)EquipmentSlot.Staff && (int)Slot < (int)EquipmentSlot.Pet
        };
    }
}
