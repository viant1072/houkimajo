namespace Houkimajo.Progression
{
    public readonly struct ItemGrant
    {
        public EquipmentSO Item { get; }
        public int Shards { get; }

        public ItemGrant(EquipmentSO item, int shards)
        {
            Item = item;
            Shards = shards;
        }
    }
}
