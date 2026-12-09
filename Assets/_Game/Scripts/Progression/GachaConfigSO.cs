using System;
using System.Collections.Generic;
using UnityEngine;

namespace Houkimajo.Progression
{
    [CreateAssetMenu(menuName = "Houkimajo/Progression/Gacha")]
    public sealed class GachaConfigSO : ScriptableObject
    {
        [SerializeField, Min(1)] private int pityThreshold = 30;
        [SerializeField, Min(0f)] private float weightA = 60f;
        [SerializeField, Min(0f)] private float weightS = 28f;
        [SerializeField, Min(0f)] private float weightSR = 10f;
        [SerializeField, Min(0f)] private float weightSSS = 2f;
        [SerializeField] private EquipmentSO[] groupA = Array.Empty<EquipmentSO>();
        [SerializeField] private EquipmentSO[] groupS = Array.Empty<EquipmentSO>();
        [SerializeField] private EquipmentSO[] groupSR = Array.Empty<EquipmentSO>();
        [SerializeField] private EquipmentSO[] groupSSS = Array.Empty<EquipmentSO>();

        public int PityThreshold => Mathf.Max(1, pityThreshold);

        public float GetWeight(EquipmentRarity tier)
        {
            return tier switch
            {
                EquipmentRarity.A => weightA,
                EquipmentRarity.S => weightS,
                EquipmentRarity.SR => weightSR,
                EquipmentRarity.SSS => weightSSS,
                _ => 0f
            };
        }

        public IReadOnlyList<EquipmentSO> GetGroup(EquipmentRarity tier)
        {
            return tier switch
            {
                EquipmentRarity.A => groupA,
                EquipmentRarity.S => groupS,
                EquipmentRarity.SR => groupSR,
                EquipmentRarity.SSS => groupSSS,
                _ => Array.Empty<EquipmentSO>()
            };
        }

        public EquipmentRarity RollTier(System.Random random)
        {
            var roll = random.NextDouble() * (weightA + weightS + weightSR + weightSSS);
            if (roll < weightA) return EquipmentRarity.A;
            roll -= weightA;
            if (roll < weightS) return EquipmentRarity.S;
            roll -= weightS;
            return roll < weightSR ? EquipmentRarity.SR : EquipmentRarity.SSS;
        }

        public EquipmentSO RollItem(System.Random random, ref int pity)
        {
            var tier = pity >= PityThreshold - 1 ? EquipmentRarity.SSS : RollTier(random);
            var group = GetGroup(tier);
            if (group.Count == 0) return null;
            var item = group[random.Next(group.Count)];
            if (item == null || item.Rarity != tier) return null;
            pity = tier == EquipmentRarity.SSS ? 0 : pity + 1;
            return item;
        }
    }
}
