using System;
using System.Collections.Generic;
using Houkimajo.Systems;

namespace Houkimajo.Progression
{
    internal static class BossChestReward
    {
        private static readonly Random Random = new Random();

        public static bool TryAward(StageSO stage, int stageIndex, int walletGold,
            Action<SaveData> captureRunState, out PendingChestSave chest, out string message)
        {
            chest = null;
            message = "Thiếu cấu hình rương của màn.";
            var catalog = ProgressionService.Catalog;
            if (stage == null || stage.chest == null || catalog == null
                || string.IsNullOrEmpty(stage.id) || stageIndex < 0) return false;

            var save = SaveSystem.Load();
            if (save.pendingChest != null)
            {
                message = "Còn một rương từ màn khác đang chờ nhận.";
                if (save.pendingChest.stageId != stage.id || save.pendingChest.stageIndex != stageIndex) return false;
                chest = save.pendingChest;
                message = "Rương đã được lưu.";
                return true;
            }

            var config = stage.chest;
            bool firstClear = !save.firstChestStageIds.Contains(stage.id);
            int divisor = firstClear ? 1 : config.ReplayDivisor;
            var reward = new PendingChestSave
            {
                stageId = stage.id,
                stageIndex = stageIndex,
                gold = config.Gold / divisor,
                spellStones = config.SpellStones / divisor
            };
            var item = firstClear && config.TryRollEquipmentTier(Random, out var tier)
                ? RollEquipment(catalog, tier) : null;
            var rarity = item != null ? catalog.GetRarity(item.Rarity) : null;

            message = "Chưa lưu được rương. Hãy thử lại.";
            if (!SaveSystem.TryUpdate(candidate =>
            {
                captureRunState?.Invoke(candidate);
                candidate.gold = (int)Math.Min(int.MaxValue, (long)walletGold + reward.gold);
                candidate.spellStones = (int)Math.Min(int.MaxValue, (long)candidate.spellStones + reward.spellStones);
                candidate.stoneStockRemaining = catalog.StoneStockLimit;
                candidate.highestStageCleared = Math.Max(candidate.highestStageCleared, stageIndex);
                if (firstClear) candidate.firstChestStageIds.Add(stage.id);
                if (item != null && rarity != null)
                {
                    reward.itemId = item.Id;
                    reward.shards = ProgressionService.Grant(candidate, item, rarity).Shards;
                }
                candidate.pendingChest = reward;
            })) return false;

            chest = reward;
            message = "Rương đã được lưu.";
            return true;
        }

        private static EquipmentSO RollEquipment(ProgressionCatalogSO catalog, EquipmentRarity tier)
        {
            var items = new List<EquipmentSO>();
            foreach (var item in catalog.Items)
            {
                if (item != null && item.Rarity == tier && item.Slot != EquipmentSlot.Staff && item.Slot != EquipmentSlot.Pet)
                {
                    items.Add(item);
                }
            }
            return items.Count > 0 ? items[Random.Next(items.Count)] : null;
        }
    }
}
