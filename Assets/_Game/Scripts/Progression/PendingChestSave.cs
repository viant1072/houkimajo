using System;

namespace Houkimajo.Progression
{
    [Serializable]
    public sealed class PendingChestSave
    {
        public string stageId;
        public int stageIndex;
        public int gold;
        public int spellStones;
        public string itemId;
        public int shards;
    }
}
