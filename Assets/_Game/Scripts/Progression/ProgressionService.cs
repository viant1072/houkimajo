using System;
using System.Collections.Generic;
using Houkimajo.Systems;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Houkimajo.Progression
{
    public static class ProgressionService
    {
        private const string MustVisitMerchant = "Chỉ thao tác được ở thương nhân.";
        private const string SaveFailed = "Chưa lưu được thay đổi. Hãy thử lại.";

        private static ProgressionCatalogSO catalog;
        private static System.Random gachaRandom = new System.Random();

        public static event Action Changed;
        public static event Action EquipmentChanged;

        public static ProgressionCatalogSO Catalog
        {
            get
            {
                if (catalog == null) catalog = Resources.Load<ProgressionCatalogSO>("ProgressionCatalog");
                return catalog;
            }
        }

        public static EquipmentSO GetEquipped(EquipmentSlot slot)
        {
            var save = SaveSystem.Load();
            string id = slot == EquipmentSlot.Pet
                ? save.petId
                : save.equipped.Find(entry => entry.slot == slot)?.itemId;
            return Catalog?.FindItem(id);
        }

        public static OwnedItemSave GetOwned(string itemId)
        {
            return FindOwned(SaveSystem.Load(), itemId);
        }

        public static float GetModifierScale(EquipmentSO item, int level)
        {
            var rarity = item != null ? Catalog?.GetRarity(item.Rarity) : null;
            if (rarity == null) return 0f;
            level = Mathf.Clamp(level, 1, rarity.MaxLevel);
            return rarity.Multiplier * (1f + Catalog.StatGrowthPerLevel * (level - 1));
        }

        public static Color GetFrameColor(EquipmentSO item)
        {
            var rarity = item != null ? Catalog?.GetRarity(item.Rarity) : null;
            return rarity != null ? rarity.FrameColor : Color.white;
        }

        public static int GetMaxLevel(EquipmentSO item)
        {
            var rarity = item != null ? Catalog?.GetRarity(item.Rarity) : null;
            return rarity != null ? rarity.MaxLevel : 0;
        }

        public static bool TryEquip(string itemId, out string message)
        {
            message = MustVisitMerchant;
            if (!CanPurchaseOrEquip()) return false;

            var item = Catalog.FindItem(itemId);
            message = "Món đồ chưa có trong kho.";
            if (item == null || !item.HasValidSlot || GetOwned(itemId) == null) return false;

            message = "Món đồ đã được lắp.";
            if (GetEquipped(item.Slot) == item) return false;
            return Commit(save => SetEquipped(save, item), "Đã lắp " + item.DisplayName + ".", out message, true);
        }

        public static bool TryUnequip(EquipmentSlot slot, out string message)
        {
            message = MustVisitMerchant;
            if (!CanPurchaseOrEquip()) return false;
            message = "Hãy lắp gậy khác để đổi gậy.";
            if (slot == EquipmentSlot.Staff) return false;
            message = "Ô này đang trống.";
            if (GetEquipped(slot) == null) return false;

            return Commit(save =>
            {
                if (slot == EquipmentSlot.Pet) save.petId = null;
                else save.equipped.RemoveAll(entry => entry.slot == slot);
            }, "Đã tháo trang bị.", out message, true);
        }

        public static UpgradeQuote GetUpgradeQuote(string itemId)
        {
            var item = Catalog?.FindItem(itemId);
            var entry = GetOwned(itemId);
            var rarity = item != null ? Catalog.GetRarity(item.Rarity) : null;
            if (entry == null || rarity == null)
            {
                return new UpgradeQuote(0, 0, false, "Món đồ chưa có trong kho.");
            }
            if (entry.level >= rarity.MaxLevel)
            {
                return new UpgradeQuote(0, 0, false, "Đã đạt cấp tối đa.");
            }

            int gold = Mathf.RoundToInt(Catalog.UpgradeBaseGold * rarity.Multiplier * entry.level);
            int shards = entry.level == 10 || entry.level == 20 ? rarity.DuplicateShards : 0;
            if (SaveSystem.Load().gold < gold) return new UpgradeQuote(gold, shards, false, "Không đủ vàng.");
            if (entry.shards < shards) return new UpgradeQuote(gold, shards, false, "Không đủ mảnh.");
            return new UpgradeQuote(gold, shards, true, "Có thể nâng cấp.");
        }

        public static bool TryUpgrade(string itemId, out string message)
        {
            message = MustVisitMerchant;
            if (!CanPurchaseOrEquip()) return false;
            var quote = GetUpgradeQuote(itemId);
            message = quote.Message;
            if (!quote.CanUpgrade) return false;
            var item = Catalog.FindItem(itemId);
            bool equipped = GetEquipped(item.Slot) == item;

            return Commit(save =>
            {
                var entry = FindOwned(save, itemId);
                save.gold -= quote.Gold;
                entry.shards -= quote.Shards;
                entry.level++;
            }, "Đã nâng cấp " + item.DisplayName + ".", out message, equipped);
        }

        public static bool TryBuyPotion(out string message)
        {
            message = MustVisitMerchant;
            if (!CanPurchaseOrEquip()) return false;
            var save = SaveSystem.Load();
            message = "Túi bình HP đã đầy.";
            if (save.hpPotionCount >= Catalog.PotionMaxStack) return false;
            message = "Không đủ vàng.";
            if (save.gold < Catalog.PotionPrice) return false;
            return Commit(candidate =>
            {
                candidate.gold -= Catalog.PotionPrice;
                candidate.hpPotionCount++;
            }, "Đã mua 1 bình HP.", out message);
        }

        public static bool TryBuyStone(out string message)
        {
            message = MustVisitMerchant;
            if (!CanPurchaseOrEquip()) return false;
            var save = SaveSystem.Load();
            message = "Thương nhân đã hết đá phép.";
            if (save.stoneStockRemaining <= 0) return false;
            message = "Không đủ vàng.";
            if (save.gold < Catalog.StonePrice) return false;
            return Commit(candidate =>
            {
                candidate.gold -= Catalog.StonePrice;
                candidate.stoneStockRemaining--;
                candidate.spellStones++;
            }, "Đã mua 1 đá phép.", out message);
        }

        public static bool TryBuyEquipment(string itemId, out string message)
        {
            message = MustVisitMerchant;
            if (!CanPurchaseOrEquip()) return false;
            var item = Catalog.FindItem(itemId);
            message = "Vật phẩm này không bán.";
            if (item == null || !item.IsSoldInShop) return false;
            var save = SaveSystem.Load();
            message = "Không đủ vàng.";
            if (save.gold < item.Price) return false;

            var rarity = Catalog.GetRarity(item.Rarity);
            message = "Thiếu cấu hình độ hiếm.";
            if (rarity == null) return false;
            int shards = FindOwned(save, itemId) != null ? rarity.DuplicateShards : 0;
            string success = shards > 0 ? $"Nhận {shards} mảnh {item.DisplayName}." : $"Đã mua {item.DisplayName}.";
            return Commit(candidate =>
            {
                candidate.gold -= item.Price;
                Grant(candidate, item, rarity);
            }, success, out message);
        }

        public static bool TryRoll(int count, out IReadOnlyList<ItemGrant> grants, out string message)
        {
            grants = Array.Empty<ItemGrant>();
            message = MustVisitMerchant;
            if (!CanPurchaseOrEquip()) return false;
            message = "Chỉ có thể quay 1 hoặc 10 lượt.";
            if (count != 1 && count != 10) return false;
            var save = SaveSystem.Load();
            message = "Không đủ đá phép.";
            if (save.spellStones < count) return false;

            var config = Catalog.Gacha;
            message = "Danh mục gacha chưa đủ dữ liệu.";
            if (config == null) return false;
            var drawn = new EquipmentSO[count];
            var rarities = new RarityConfigSO[count];
            int pity = save.gachaPity;
            for (var i = 0; i < count; i++)
            {
                var item = config.RollItem(gachaRandom, ref pity);
                if (item == null || Catalog.FindItem(item.Id) != item) return false;
                var rarity = Catalog.GetRarity(item.Rarity);
                if (rarity == null) return false;
                drawn[i] = item;
                rarities[i] = rarity;
            }

            var result = new ItemGrant[count];
            if (!Commit(candidate =>
            {
                candidate.spellStones -= count;
                candidate.gachaPity = pity;
                for (var i = 0; i < drawn.Length; i++) result[i] = Grant(candidate, drawn[i], rarities[i]);
            }, "Đã lưu kết quả gacha.", out message))
            {
                return false;
            }
            grants = result;
            return true;
        }

        public static bool TryAwardChest(StageSO stage, int stageIndex, int walletGold,
            Action<SaveData> captureRunState, out PendingChestSave chest, out string message)
        {
            bool hadPending = SaveSystem.Load().pendingChest != null;
            if (!BossChestReward.TryAward(stage, stageIndex, walletGold, captureRunState, out chest, out message))
            {
                return false;
            }
            if (!hadPending) Changed?.Invoke();
            return true;
        }

        public static bool TryAcknowledgeChest(out string message)
        {
            var pending = SaveSystem.Load().pendingChest;
            message = "Không có rương đang chờ.";
            if (pending == null) return false;
            return TryAcknowledgeChest(pending.stageId, pending.stageIndex, out message);
        }

        public static bool TryAcknowledgeChest(string expectedStageId, int expectedStageIndex, out string message)
        {
            var pending = SaveSystem.Load().pendingChest;
            message = "Không có rương đang chờ.";
            if (string.IsNullOrEmpty(pending?.stageId)) return false;
            message = "Rương đang chờ không khớp với màn này.";
            if (pending.stageId != expectedStageId || pending.stageIndex != expectedStageIndex) return false;
            return Commit(save => save.pendingChest = null, "Đã nhận rương.", out message);
        }

        internal static ItemGrant Grant(SaveData save, EquipmentSO item, RarityConfigSO rarity)
        {
            var entry = FindOwned(save, item.Id);
            if (entry == null)
            {
                save.ownedItems.Add(new OwnedItemSave { itemId = item.Id, level = 1 });
                return new ItemGrant(item, 0);
            }
            entry.shards = (int)Math.Min(int.MaxValue, (long)entry.shards + rarity.DuplicateShards);
            return new ItemGrant(item, rarity.DuplicateShards);
        }

        private static OwnedItemSave FindOwned(SaveData save, string id)
        {
            return save.ownedItems.Find(entry => entry.itemId == id);
        }

        private static void SetEquipped(SaveData save, EquipmentSO item)
        {
            if (item.Slot == EquipmentSlot.Pet)
            {
                save.petId = item.Id;
                return;
            }
            var equipped = save.equipped.Find(entry => entry.slot == item.Slot);
            if (equipped == null)
            {
                save.equipped.Add(new EquippedItemSave { slot = item.Slot, itemId = item.Id });
            }
            else equipped.itemId = item.Id;
        }

        private static bool CanPurchaseOrEquip()
        {
            return GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Shop
                && SceneManager.GetActiveScene().name == SceneFlow.MerchantScene && Catalog != null;
        }

        private static bool Commit(Action<SaveData> update, string success, out string message, bool equipmentChanged = false)
        {
            message = SaveFailed;
            if (!SaveSystem.TryUpdate(update)) return false;
            message = success;
            if (equipmentChanged) EquipmentChanged?.Invoke();
            Changed?.Invoke();
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            catalog = null;
            gachaRandom = new System.Random();
            Changed = null;
            EquipmentChanged = null;
        }
    }
}
