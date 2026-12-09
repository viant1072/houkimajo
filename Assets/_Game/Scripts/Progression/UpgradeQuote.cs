namespace Houkimajo.Progression
{
    public readonly struct UpgradeQuote
    {
        public int Gold { get; }
        public int Shards { get; }
        public bool CanUpgrade { get; }
        public string Message { get; }

        public UpgradeQuote(int gold, int shards, bool canUpgrade, string message)
        {
            Gold = gold;
            Shards = shards;
            CanUpgrade = canUpgrade;
            Message = message;
        }
    }
}
