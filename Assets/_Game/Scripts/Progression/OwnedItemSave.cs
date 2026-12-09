using System;

namespace Houkimajo.Progression
{
    [Serializable]
    public sealed class OwnedItemSave
    {
        public string itemId;
        public int level = 1;
        public int shards;
    }
}
