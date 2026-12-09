using System;
using System.Collections.Generic;
using Houkimajo.Progression;
using UnityEngine;

namespace Houkimajo.Systems
{
    public static class ProgressionSaveMigration
    {
        private const string DefaultStaffId = "staff_light";
        private static readonly string[] LegacyStageIds = { "stage_01", "stage_02", "stage_03" };
        private static readonly int[] CostToReachLevel = { 0, 0, 100, 350, 850, 1850 };
        private static readonly HashSet<string> LegacyUltimateIds = new HashSet<string>
        {
            "skill_starbeam", "skill_timestop", "skill_meteorshower", "skill_familiarsummon"
        };
        private static readonly HashSet<string> LegacyNormalIds = new HashSet<string>
        {
            "skill_magic_missile", "skill_chain_lightning", "skill_fireball", "skill_ice_arrow_rain",
            "skill_magicshield", "skill_teleport", "skill_hourglass", "skill_dispel"
        };

        [Serializable]
        private sealed class LegacyUpgrades
        {
            public List<SkillUpgradeSave> skillUpgrades = new List<SkillUpgradeSave>();
        }

        public static SaveData Create(ProgressionCatalogSO catalog)
        {
            var save = new SaveData { stoneStockRemaining = catalog != null ? catalog.StoneStockLimit : 5 };
            EnsureStaff(save, catalog);
            return save;
        }

        public static void Migrate(string json, SaveData save, ProgressionCatalogSO catalog)
        {
            if (save.version < 2)
            {
                save.hpPotionCount = 0;
                save.hpPotionCooldown = 0f;
                save.shopTestGoldSeeded = false;
            }

            if (save.version == 3)
            {
                var legacy = JsonUtility.FromJson<LegacyUpgrades>(json);
                save.gold = (int)Math.Min(int.MaxValue, (long)save.gold + GetRefund(legacy?.skillUpgrades));
            }

            save.firstChestStageIds = new List<string>();
            for (var i = 0; i < LegacyStageIds.Length && i <= save.highestStageCleared; i++)
            {
                save.firstChestStageIds.Add(LegacyStageIds[i]);
            }
            save.stoneStockRemaining = catalog != null ? catalog.StoneStockLimit : 5;
            save.version = SaveSystem.CurrentVersion;
            Normalize(save, catalog);
        }

        public static void Normalize(SaveData save, ProgressionCatalogSO catalog)
        {
            save.ownedItems ??= new List<OwnedItemSave>();
            save.equipped ??= new List<EquippedItemSave>();
            save.firstChestStageIds ??= new List<string>();
            if (string.IsNullOrEmpty(save.pendingChest?.stageId)) save.pendingChest = null;

            if (catalog != null)
            {
                var ownedIds = new HashSet<string>();
                save.ownedItems.RemoveAll(entry =>
                    entry == null || catalog.FindItem(entry.itemId)?.HasValidSlot != true || !ownedIds.Add(entry.itemId));
                foreach (var entry in save.ownedItems)
                {
                    var rarity = catalog.GetRarity(catalog.FindItem(entry.itemId).Rarity);
                    entry.level = Mathf.Clamp(entry.level, 1, rarity != null ? rarity.MaxLevel : 30);
                    entry.shards = Mathf.Max(0, entry.shards);
                }

                var slots = new HashSet<EquipmentSlot>();
                save.equipped.RemoveAll(entry => entry == null || entry.slot == EquipmentSlot.Pet
                    || !ownedIds.Contains(entry.itemId) || catalog.FindItem(entry.itemId).Slot != entry.slot
                    || !slots.Add(entry.slot));
                if (catalog.FindItem(save.petId) is not PetSO || !ownedIds.Contains(save.petId)) save.petId = null;
                save.stoneStockRemaining = Mathf.Clamp(save.stoneStockRemaining, 0, catalog.StoneStockLimit);
            }
            EnsureStaff(save, catalog);
        }

        private static void EnsureStaff(SaveData save, ProgressionCatalogSO catalog)
        {
            if (save.equipped.Exists(entry => entry != null && entry.slot == EquipmentSlot.Staff)) return;
            string starterId = catalog != null && catalog.StarterStaff != null ? catalog.StarterStaff.Id : DefaultStaffId;
            if (!save.ownedItems.Exists(entry => entry != null && entry.itemId == starterId))
            {
                save.ownedItems.Add(new OwnedItemSave { itemId = starterId, level = 1 });
            }
            save.equipped.Add(new EquippedItemSave { slot = EquipmentSlot.Staff, itemId = starterId });
        }

        private static int GetRefund(List<SkillUpgradeSave> entries)
        {
            var levelsById = new Dictionary<string, int>();
            if (entries == null) return 0;
            foreach (var entry in entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.skillId)) continue;
                if (!LegacyNormalIds.Contains(entry.skillId) && !LegacyUltimateIds.Contains(entry.skillId)) continue;
                levelsById.TryGetValue(entry.skillId, out int previous);
                levelsById[entry.skillId] = Mathf.Max(previous, Mathf.Clamp(entry.level, 1, 5));
            }

            int refund = 0;
            foreach (var entry in levelsById)
            {
                int cost = CostToReachLevel[entry.Value];
                refund += LegacyUltimateIds.Contains(entry.Key) ? cost * 3 / 2 : cost;
            }
            return refund;
        }
    }
}
