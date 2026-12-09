using System;
using System.Collections.Generic;
using System.IO;
using Houkimajo.Progression;
using Houkimajo.Skills;
using Houkimajo.Systems;
using UnityEditor;
using UnityEngine;

namespace Houkimajo.EditorTools
{
    public static class ProgressionChecks
    {
        [MenuItem("Houkimajo/Checks/Progression")]
        public static void Run()
        {
            string directory = Path.Combine(Path.GetTempPath(), "houkimajo-progression-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            string file = Path.Combine(directory, "save.json");
            SaveSystem.SetEditorValidationSavePath(file);
            try
            {
                CheckCatalog();
                CheckGacha();
                CheckMigration(file);
                CheckAtomicWrite(file);
                CheckInvalidSaveSlots(file);
                CheckChest(file);
                CheckUpgradeQuote();
                Debug.Log("[ProgressionChecks] PASS: catalog, gacha, save v3→v4, ghi lỗi, rương và báo giá.");
            }
            finally
            {
                SaveSystem.SetEditorValidationSavePath(null);
                if (Directory.Exists(file + ".tmp")) Directory.Delete(file + ".tmp");
                if (File.Exists(file + ".tmp")) File.Delete(file + ".tmp");
                if (File.Exists(file)) File.Delete(file);
                Directory.Delete(directory);
            }
        }

        private static void CheckCatalog()
        {
            var catalog = ProgressionService.Catalog;
            Check(catalog != null && catalog.Items.Count == 34, "Danh mục phải có 34 món.");
            Check(catalog.StarterStaff != null && catalog.StarterStaff.Id == "staff_light", "Thiếu Gậy Ánh Sáng.");
            var seen = new HashSet<string>();
            var tierSizes = new int[4];
            foreach (var item in catalog.Items)
            {
                Check(item != null && !string.IsNullOrEmpty(item.Id) && seen.Add(item.Id), "ID trống hoặc trùng.");
                tierSizes[(int)item.Rarity]++;
                if (item is StaffSO staff)
                {
                    foreach (SkillSlot slot in Enum.GetValues(typeof(SkillSlot)))
                    {
                        var skill = staff.GetSkill(slot);
                        Check(skill != null && skill.slot == slot, staff.Id + " thiếu skill đúng ô.");
                    }
                }
            }

            int[] sizes = { 7, 7, 7, 13 };
            int[] levelCaps = { 15, 20, 25, 30 };
            int[] duplicateShards = { 5, 10, 20, 40 };
            for (var i = 0; i < sizes.Length; i++)
            {
                var tier = (EquipmentRarity)i;
                Check(tierSizes[i] == sizes[i], "Số món theo độ hiếm sai.");
                var group = catalog.Gacha.GetGroup(tier);
                Check(group.Count == sizes[i], "Kích thước nhóm gacha sai.");
                var groupIds = new HashSet<string>();
                foreach (var item in group)
                {
                    Check(item != null && item.Rarity == tier && seen.Contains(item.Id) && groupIds.Add(item.Id),
                        "Nhóm gacha có món trùng hoặc sai bậc.");
                }
                var rarity = catalog.GetRarity(tier);
                Check(rarity != null && rarity.MaxLevel == levelCaps[i] && rarity.DuplicateShards == duplicateShards[i],
                    "Cấp trần hoặc mảnh trùng sai.");
            }
        }

        private static void CheckGacha()
        {
            var gacha = ProgressionService.Catalog.Gacha;
            const int sampleSize = 10000;
            var random = new System.Random(1729);
            var counts = new int[4];
            for (var i = 0; i < sampleSize; i++)
            {
                counts[(int)gacha.RollTier(random)]++;
            }
            Debug.Log($"[ProgressionChecks] {sampleSize} lượt chưa áp pity · A {counts[0] / (float)sampleSize:P2} · "
                + $"S {counts[1] / (float)sampleSize:P2} · SR {counts[2] / (float)sampleSize:P2} · "
                + $"SSS {counts[3] / (float)sampleSize:P2}");

            float[] expected = { 0.60f, 0.28f, 0.10f, 0.02f };
            for (var i = 0; i < expected.Length; i++)
            {
                Check(Math.Abs(counts[i] / (float)sampleSize - expected[i]) <= 0.01f,
                    "Tỉ lệ gacha gốc lệch hơn 1 điểm phần trăm.");
            }

            int pity = 0;
            var noNaturalSSS = new FixedRollRandom(0.05);
            for (int roll = 1; roll < 30; roll++)
            {
                var item = gacha.RollItem(noNaturalSSS, ref pity);
                Check(item.Rarity == EquipmentRarity.A && pity == roll, "Pity tăng sai hoặc ra SSS sớm.");
            }
            Check(gacha.RollItem(noNaturalSSS, ref pity).Rarity == EquipmentRarity.SSS && pity == 0,
                "Lượt 30 phải có SSS và reset pity.");
            pity = 17;
            Check(gacha.RollItem(new FixedRollRandom(0.995), ref pity).Rarity == EquipmentRarity.SSS && pity == 0,
                "SSS tự nhiên phải reset pity.");

            pity = 27;
            for (var i = 0; i < 10; i++)
            {
                var item = gacha.RollItem(noNaturalSSS, ref pity);
                Check(item.Rarity == (i == 2 ? EquipmentRarity.SSS : EquipmentRarity.A),
                    "x10 phải áp pity vào từng lượt.");
            }
            Check(pity == 7, "Pity sau x10 sai.");
        }

        private static void CheckMigration(string file)
        {
            const string version3 = "{\"version\":3,\"highestStageCleared\":1,\"gold\":123,"
                + "\"hpPotionCount\":4,\"hpPotionCooldown\":1.25,\"shopTestGoldSeeded\":true,"
                + "\"skillUpgrades\":[{\"skillId\":\"skill_magic_missile\",\"level\":3},"
                + "{\"skillId\":\"skill_magic_missile\",\"level\":2},{\"skillId\":\"skill_starbeam\",\"level\":4},"
                + "{\"skillId\":\"skill_removed\",\"level\":5}]}";
            File.WriteAllText(file, version3);
            var migrated = SaveSystem.Load();
            Check(migrated.version == 4 && migrated.gold == 1748, "Hoàn vàng hoặc version sai.");
            Check(migrated.hpPotionCount == 4 && migrated.hpPotionCooldown == 1.25f && migrated.shopTestGoldSeeded,
                "Mất bình, cooldown hoặc cờ seed.");
            Check(migrated.highestStageCleared == 1 && migrated.firstChestStageIds.Count == 2
                && migrated.firstChestStageIds.Contains("stage_02"), "Mất tiến độ hoặc phân loại chơi lại sai.");
            Check(migrated.stoneStockRemaining == 5 && ProgressionService.GetOwned("staff_light")?.level == 1
                && ProgressionService.GetEquipped(EquipmentSlot.Staff)?.Id == "staff_light", "Thiếu gậy hoặc kho đá.");
            Check(!File.ReadAllText(file).Contains("skillUpgrades"), "Save v4 còn trường cấp skill mua bằng vàng.");

            SaveSystem.SetEditorValidationSavePath(file);
            Check(SaveSystem.Load().gold == 1748, "Nạp lại save v4 không được hoàn vàng lần hai.");
        }

        private static void CheckAtomicWrite(string file)
        {
            int oldGold = SaveSystem.Load().gold;
            string originalJson = File.ReadAllText(file);
            Directory.CreateDirectory(file + ".tmp");
            bool wrote = SaveSystem.TryUpdate(save =>
            {
                save.gold -= 200;
                save.spellStones++;
                save.ownedItems[0].level = 2;
            });
            Directory.Delete(file + ".tmp");
            Check(!wrote && SaveSystem.Load().gold == oldGold && File.ReadAllText(file) == originalJson,
                "Ghi lỗi đã thay đổi save công bố.");
            Check(ProgressionService.GetOwned("staff_light")?.level == 1 && SaveSystem.Load().spellStones == 0,
                "Ghi lỗi đã thay đổi danh sách sở hữu hoặc đá.");
            Check(SaveSystem.TryUpdate(save => save.spellStones++), "Retry ghi save thất bại.");
            SaveSystem.SetEditorValidationSavePath(file);
            Check(SaveSystem.Load().spellStones == 1, "Retry không ghi đúng một lần.");
        }

        private static void CheckChest(string file)
        {
            SaveSystem.Delete();
            var stage = ScriptableObject.CreateInstance<StageSO>();
            var spec = UnityEngine.Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<ChestSO>("Assets/_Game/Data/Progression/Chest_01.asset"));
            try
            {
                var data = new SerializedObject(spec);
                data.FindProperty("equipmentChance").floatValue = 1f;
                data.ApplyModifiedPropertiesWithoutUndo();
                stage.chest = spec;
                stage.id = "stage_01";
                Check(SaveSystem.TryUpdate(save =>
                {
                    save.stoneStockRemaining = 0;
                    foreach (var item in ProgressionService.Catalog.Gacha.GetGroup(EquipmentRarity.A))
                    {
                        save.ownedItems.Add(new OwnedItemSave { itemId = item.Id, level = 1 });
                    }
                }), "Không lưu được fixture rương.");

                Check(ProgressionService.TryAwardChest(stage, 0, 47, save => save.hpPotionCount = 2,
                    out var reward, out _), "Lưu rương đầu thất bại.");
                Check(reward.gold == 300 && reward.spellStones == 5 && reward.shards == 5,
                    "Rương đầu sai vàng, đá hoặc mảnh.");
                Check(ProgressionService.GetOwned(reward.itemId)?.shards == 5, "Không lưu mảnh từ rương.");
                SaveSystem.SetEditorValidationSavePath(file);
                Check(SaveSystem.Load().pendingChest?.itemId == reward.itemId && SaveSystem.Load().hpPotionCount == 2,
                    "Tải lại phải còn rương đang chờ và trạng thái trận.");
                Check(ProgressionService.TryAwardChest(stage, 0, 47, null, out _, out _),
                    "Gọi lại với cùng màn phải trả kết quả đã lưu.");
                Check(!ProgressionService.TryAwardChest(stage, 1, 47, null, out _, out _),
                    "Rương đang chờ phải khóa yêu cầu khác index.");
                Check(SaveSystem.Load().gold == 347 && SaveSystem.Load().spellStones == 5
                    && SaveSystem.Load().stoneStockRemaining == 5 && SaveSystem.Load().highestStageCleared == 0,
                    "Cộng thưởng lặp hoặc chưa làm mới kho đá.");

                Check(!ProgressionService.TryAcknowledgeChest(stage.id, 1, out _), "Không được xác nhận nhầm rương.");
                Check(ProgressionService.TryAcknowledgeChest(stage.id, 0, out _), "Không xác nhận được rương.");
                Check(!ProgressionService.TryAcknowledgeChest(out _), "Rương đã xác nhận không được xác nhận lại.");
                Check(ProgressionService.TryAwardChest(stage, 0, 347, null, out reward, out _),
                    "Không lưu được rương chơi lại.");
                Check(reward.gold == 100 && reward.spellStones == 1 && string.IsNullOrEmpty(reward.itemId),
                    "Rương chơi lại phải làm tròn xuống và không rơi trang bị.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(spec);
                UnityEngine.Object.DestroyImmediate(stage);
            }
        }

        private static void CheckInvalidSaveSlots(string file)
        {
            const string hatId = "item_hat_a";
            const string missingId = "item_deleted";
            Check(SaveSystem.TryUpdate(save =>
            {
                save.ownedItems.Add(new OwnedItemSave { itemId = hatId, level = 99 });
                save.ownedItems.Add(new OwnedItemSave { itemId = missingId });
                save.equipped.Find(item => item.slot == EquipmentSlot.Staff).itemId = hatId;
                save.equipped.Add(new EquippedItemSave { itemId = missingId, slot = EquipmentSlot.Cloak });
                save.petId = hatId;
            }), "Không tạo được fixture sai ID và ô lắp.");

            SaveSystem.SetEditorValidationSavePath(file);
            Check(ProgressionService.GetOwned(missingId) == null && ProgressionService.GetOwned(hatId)?.level == 15,
                "Khi tải, ID thiếu phải bị bỏ qua và cấp phải kẹp theo bậc.");
            Check(ProgressionService.GetEquipped(EquipmentSlot.Staff)?.Id == "staff_light"
                && ProgressionService.GetEquipped(EquipmentSlot.Cloak) == null
                && ProgressionService.GetEquipped(EquipmentSlot.Pet) == null,
                "Vật phẩm sai ô hoặc thiếu ID phải được bỏ qua, giữ gậy mặc định.");
        }

        private static void CheckUpgradeQuote()
        {
            const string itemId = "staff_light";
            Check(SaveSystem.TryUpdate(save =>
            {
                save.gold = 2000;
                save.ownedItems.Find(item => item.itemId == itemId).level = 10;
            }), "Không chuẩn bị được fixture nâng cấp.");
            var quote = ProgressionService.GetUpgradeQuote(itemId);
            Check(!quote.CanUpgrade && quote.Gold == 660 && quote.Shards == 40, "Sai báo giá Lv10→11.");
            Check(SaveSystem.TryUpdate(save =>
            {
                var item = save.ownedItems.Find(entry => entry.itemId == itemId);
                item.level = 20;
                item.shards = 40;
            }), "Không chuẩn bị được fixture Lv20.");
            quote = ProgressionService.GetUpgradeQuote(itemId);
            Check(quote.CanUpgrade && quote.Gold == 1320 && quote.Shards == 40, "Sai báo giá Lv20→21.");
            Check(SaveSystem.TryUpdate(save =>
            {
                save.ownedItems.Find(entry => entry.itemId == itemId).level = 30;
                save.ownedItems.Find(entry => entry.itemId == "item_cloak_a").level = 15;
            }), "Không chuẩn bị được fixture giới hạn cấp.");
            foreach (var maxItemId in new[] { itemId, "item_cloak_a" })
            {
                quote = ProgressionService.GetUpgradeQuote(maxItemId);
                Check(!quote.CanUpgrade && quote.Gold == 0 && quote.Shards == 0
                    && quote.Message == "Đã đạt cấp tối đa.", "Món đã đạt cấp trần phải khóa nâng cấp.");
            }
            Check(!ProgressionService.TryUpgrade(itemId, out _) && !ProgressionService.TryRoll(1, out _, out _)
                && !ProgressionService.TryBuyStone(out _) && !ProgressionService.TryEquip(itemId, out _),
                "Lệnh sửa ngoài Merchant phải bị từ chối.");
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("[ProgressionChecks] " + message);
        }

        private sealed class FixedRollRandom : System.Random
        {
            private readonly double sample;

            public FixedRollRandom(double sample)
            {
                this.sample = sample;
            }

            public override double NextDouble() => sample;
            public override int Next(int maxValue) => 0;
        }
    }
}
