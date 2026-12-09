using System;
using System.Collections.Generic;
using Houkimajo.Progression;

namespace Houkimajo.Systems
{
    [Serializable]
    public sealed class SaveData
    {
        public int version = SaveSystem.CurrentVersion;
        public int highestStageCleared = -1;
        public int gold;
        public int hpPotionCount;
        public float hpPotionCooldown;
        public bool shopTestGoldSeeded;
        public int spellStones;
        public int gachaPity;
        public int stoneStockRemaining;
        public List<OwnedItemSave> ownedItems = new List<OwnedItemSave>();
        public List<EquippedItemSave> equipped = new List<EquippedItemSave>();
        public string petId;
        public List<string> firstChestStageIds = new List<string>();
        public PendingChestSave pendingChest;
    }
}
