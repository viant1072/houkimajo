using System;
using System.Collections.Generic;
using UnityEngine;

namespace Houkimajo.Progression
{
    [CreateAssetMenu(menuName = "Houkimajo/Progression/Catalog")]
    public sealed class ProgressionCatalogSO : ScriptableObject
    {
        [SerializeField] private StaffSO starterStaff;
        [SerializeField] private EquipmentSO[] items = Array.Empty<EquipmentSO>();
        [SerializeField] private RarityConfigSO[] rarities = Array.Empty<RarityConfigSO>();
        [SerializeField] private GachaConfigSO gacha;
        [SerializeField, Min(1)] private int stonePrice = 200;
        [SerializeField, Min(0)] private int stoneStockLimit = 5;
        [SerializeField, Min(1)] private int potionPrice = 60;
        [SerializeField, Min(1)] private int potionMaxStack = 9;
        [SerializeField, Min(0f)] private float statGrowthPerLevel = 0.06f;
        [SerializeField, Min(1)] private int upgradeBaseGold = 30;

        public StaffSO StarterStaff => starterStaff;
        public IReadOnlyList<EquipmentSO> Items => items;
        public GachaConfigSO Gacha => gacha;
        public int StonePrice => stonePrice;
        public int StoneStockLimit => stoneStockLimit;
        public int PotionPrice => potionPrice;
        public int PotionMaxStack => potionMaxStack;
        public float StatGrowthPerLevel => statGrowthPerLevel;
        public int UpgradeBaseGold => upgradeBaseGold;

        public EquipmentSO FindItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            foreach (var item in items)
            {
                if (item != null && item.Id == itemId) return item;
            }
            return null;
        }

        public RarityConfigSO GetRarity(EquipmentRarity tier)
        {
            foreach (var rarity in rarities)
            {
                if (rarity != null && rarity.Tier == tier) return rarity;
            }
            return null;
        }
    }
}
