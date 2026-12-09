using UnityEngine;

namespace Houkimajo.Progression
{
    [CreateAssetMenu(menuName = "Houkimajo/Progression/Boss Chest")]
    public sealed class ChestSO : ScriptableObject
    {
        [SerializeField, Min(0)] private int gold;
        [SerializeField, Min(0)] private int spellStones;
        [SerializeField, Range(0f, 1f)] private float equipmentChance;
        [SerializeField] private EquipmentRarity commonTier;
        [SerializeField] private EquipmentRarity rareTier;
        [SerializeField, Range(0f, 1f)] private float rareTierChance;
        [SerializeField, Min(1)] private int replayDivisor = 3;

        public int Gold => gold;
        public int SpellStones => spellStones;
        public int ReplayDivisor => Mathf.Max(1, replayDivisor);

        public bool TryRollEquipmentTier(System.Random random, out EquipmentRarity tier)
        {
            tier = commonTier;
            if (random.NextDouble() >= equipmentChance) return false;
            if (random.NextDouble() < rareTierChance) tier = rareTier;
            return (int)tier < (int)EquipmentRarity.SSS;
        }
    }
}
