using UnityEngine;

namespace Houkimajo.Progression
{
    [CreateAssetMenu(menuName = "Houkimajo/Progression/Rarity")]
    public sealed class RarityConfigSO : ScriptableObject
    {
        [SerializeField] private EquipmentRarity tier;
        [SerializeField] private Color frameColor = Color.white;
        [SerializeField] private Sprite frameSprite;
        [SerializeField, Min(1)] private int maxLevel = 15;
        [SerializeField, Min(0f)] private float multiplier = 1f;
        [SerializeField, Min(1)] private int duplicateShards = 5;

        public EquipmentRarity Tier => tier;
        public Color FrameColor => frameColor;
        public Sprite FrameSprite => frameSprite;
        public int MaxLevel => maxLevel;
        public float Multiplier => multiplier;
        public int DuplicateShards => duplicateShards;
    }
}
