using System;
using System.Collections.Generic;
using Houkimajo.Progression;
using Houkimajo.Systems;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Houkimajo.UI.ProgressionWindow;

namespace Houkimajo.UI
{
    public sealed class MerchantWindow : MonoBehaviour
    {
        private static readonly string[] TabNames = { "Cửa hàng", "Gacha", "Trang bị" };
        private readonly RectTransform[] pages = new RectTransform[3];
        private readonly ArcanePanelGraphic[] tabGraphics = new ArcanePanelGraphic[3];
        private readonly List<ShopOfferRow> equipmentOffers = new List<ShopOfferRow>();
        private RectTransform shade;
        private GachaReveal rollReveal;
        private CanvasGroup windowContent;
        private GameObject selectedBeforeRoll;
        private Text balance;
        private Text status;
        private Text odds;
        private Text pity;
        private Text potionPrice;
        private Text stonePrice;
        private Button buyPotion;
        private Button buyStone;
        private Button rollOne;
        private Button rollTen;
        private int activeTab;

        public void Build(Transform parent, Func<float, Sprite> avatar, Action close)
        {
            shade = Shade(parent);
            var window = Window(shade, "MerchantWindow", 1200, 648);
            windowContent = window.gameObject.AddComponent<CanvasGroup>();
            for (int i = 0; i < pages.Length; i++)
            {
                int index = i;
                tabGraphics[index] = Action(window, TabNames[index], 24 + index * 142, 20, 134, 42,
                    () => SelectTab(index)).GetComponent<ArcanePanelGraphic>();
                pages[index] = Rect(window, TabNames[index] + "Page", 0, 72, 1200, 526);
            }
            balance = Label(window, string.Empty, 472, 20, 560, 42, 18, TextAnchor.MiddleRight);
            Action(window, "Đóng", 1050, 20, 124, 42, () => close());
            status = Label(window, string.Empty, 25, 594, 1150, 35, 18);
            BuildShop();
            BuildGacha();
            EquipmentPanel.Create(pages[2], avatar, null, true);

            rollReveal = Shade(shade).gameObject.AddComponent<GachaReveal>();
            rollReveal.Build(() => DismissRollResult());
            rollReveal.Hide();
            shade.gameObject.SetActive(false);
            ProgressionService.Changed += Refresh;
        }

        private void OnDestroy()
        {
            ProgressionService.Changed -= Refresh;
        }

        public void Open()
        {
            shade.gameObject.SetActive(true);
            SelectTab(activeTab);
        }

        public void Close()
        {
            CloseRollResult();
            shade.gameObject.SetActive(false);
        }

        public bool DismissRollResult()
        {
            if (rollReveal == null || !rollReveal.gameObject.activeSelf) return false;
            if (rollReveal.IsPlaying) rollReveal.Complete();
            else CloseRollResult();
            return true;
        }

        private void CloseRollResult()
        {
            if (rollReveal == null || !rollReveal.gameObject.activeSelf) return;
            rollReveal.Hide();
            windowContent.interactable = true;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(selectedBeforeRoll);
            selectedBeforeRoll = null;
        }

        private void SelectTab(int index)
        {
            activeTab = index;
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].gameObject.SetActive(i == index);
                tabGraphics[i].SetState(true, i == index);
            }
            status.text = string.Empty;
            Refresh();
        }

        private void BuildShop()
        {
            var stock = Panel(pages[0], "Stock", 24, 15, 300, 482, ArcanePanelGraphic.PanelStyle.Page);
            Label(stock, "Vật phẩm tiêu hao", 16, 14, 268, 40, 23);
            potionPrice = Label(stock, string.Empty, 16, 79, 268, 68, 18);
            buyPotion = Action(stock, "Mua bình HP", 34, 152, 232, 43, BuyPotion);
            var stoneIcon = Icon(stock, "SpellStone", 119, 198, 62, 50);
            stoneIcon.sprite = Resources.Load<Sprite>("ProgressionArt/spell_stone");
            stoneIcon.enabled = stoneIcon.sprite != null;
            stonePrice = Label(stock, string.Empty, 16, 251, 268, 68, 18);
            buyStone = Action(stock, "Mua 1 đá phép", 34, 324, 232, 43, BuyStone);
            var offers = Panel(pages[0], "Offers", 342, 15, 832, 482, ArcanePanelGraphic.PanelStyle.Page);
            Label(offers, "Trang bị bán bằng vàng", 14, 14, 804, 40, 23);
            var scroll = Scroll(offers, 16, 62, 800, 400);
            var catalog = ProgressionService.Catalog;
            if (catalog == null) return;
            foreach (var item in catalog.Items)
            {
                if (item == null || !item.IsSoldInShop) continue;
                float y = equipmentOffers.Count * 56;
                var row = Panel(scroll.content, item.Id, 4, y, 792, 52);
                var icon = Icon(row, "Icon", 7, 4, 44, 44);
                icon.sprite = item.Icon;
                icon.enabled = item.Icon != null;
                var name = Label(row, item.DisplayName, 62, 4, 490, 44, 18, TextAnchor.MiddleLeft);
                name.color = ProgressionService.GetFrameColor(item);
                var buy = Action(row, $"Mua · {item.Price} vàng", 565, 6, 211, 40, () => BuyEquipment(item.Id));
                equipmentOffers.Add(new ShopOfferRow { Item = item, Name = name, Button = buy });
            }
            scroll.content.sizeDelta = new Vector2(800, Mathf.Max(400, equipmentOffers.Count * 56));
        }

        private void BuildGacha()
        {
            var card = Panel(pages[1], "Gacha", 288, 25, 624, 435, ArcanePanelGraphic.PanelStyle.Window);
            Label(card, "Quay gacha", 22, 32, 580, 52, 30);
            odds = Label(card, string.Empty, 28, 104, 568, 58, 21);
            pity = Label(card, string.Empty, 28, 170, 568, 66, 21);
            rollOne = Action(card, "Quay x1 · 1 đá", 54, 269, 248, 56, () => Roll(1), 21);
            rollTen = Action(card, "Quay x10 · 10 đá", 322, 269, 248, 56, () => Roll(10), 21);
        }

        private void Refresh()
        {
            if (shade == null || !shade.gameObject.activeSelf) return;
            var save = SaveSystem.Load();
            var catalog = ProgressionService.Catalog;
            balance.text = $"Vàng {save.gold:N0}     ·     Đá phép {save.spellStones:N0}";
            if (catalog == null)
            {
                buyPotion.interactable = buyStone.interactable = rollOne.interactable = rollTen.interactable = false;
                status.text = "Chưa có cấu hình cửa hàng.";
                return;
            }

            string potionLimit = save.hpPotionCount >= catalog.PotionMaxStack ? "Túi bình đã đầy"
                : save.gold < catalog.PotionPrice ? "Thiếu vàng" : $"Trong túi {save.hpPotionCount}/{catalog.PotionMaxStack}";
            string stoneLimit = save.stoneStockRemaining == 0 ? "Đã hết kho"
                : save.gold < catalog.StonePrice ? "Thiếu vàng" : $"Còn {save.stoneStockRemaining}/{catalog.StoneStockLimit}";
            potionPrice.text = $"Bình HP · {catalog.PotionPrice} vàng\n{potionLimit}";
            stonePrice.text = $"Đá phép · {catalog.StonePrice} vàng\n{stoneLimit}";
            buyPotion.interactable = save.gold >= catalog.PotionPrice && save.hpPotionCount < catalog.PotionMaxStack;
            buyStone.interactable = save.gold >= catalog.StonePrice && save.stoneStockRemaining > 0;
            foreach (var offer in equipmentOffers)
            {
                var item = offer.Item;
                bool affordable = save.gold >= item.Price;
                offer.Button.interactable = affordable;
                var owned = ProgressionService.GetOwned(item.Id);
                string ownedText = owned != null ? " · Đã sở hữu" : string.Empty;
                offer.Name.text = $"{item.Rarity}  {item.DisplayName}{ownedText}{(affordable ? "" : " · Thiếu vàng")}";
            }
            var gacha = catalog.Gacha;
            if (gacha == null)
            {
                rollOne.interactable = rollTen.interactable = false;
                odds.text = "Chưa có cấu hình gacha";
                pity.text = string.Empty;
                return;
            }
            int threshold = gacha.PityThreshold;
            float total = gacha.GetWeight(EquipmentRarity.A) + gacha.GetWeight(EquipmentRarity.S)
                + gacha.GetWeight(EquipmentRarity.SR) + gacha.GetWeight(EquipmentRarity.SSS);
            odds.text = total > 0
                ? $"A {Chance(EquipmentRarity.A)}%   ·   S {Chance(EquipmentRarity.S)}%   ·   SR {Chance(EquipmentRarity.SR)}%   ·   SSS {Chance(EquipmentRarity.SSS)}%"
                : string.Empty;
            pity.text = $"Bảo đảm SSS trong {Mathf.Max(1, threshold - save.gachaPity)} lượt\nĐá phép đang có {save.spellStones}";
            rollOne.interactable = save.spellStones >= 1 && total > 0f;
            rollTen.interactable = save.spellStones >= 10 && total > 0f;
            if (activeTab == 1 && save.spellStones < 10)
                status.text = save.spellStones == 0 ? "Cần ít nhất 1 đá phép để quay." : "Cần 10 đá phép để quay x10.";

            string Chance(EquipmentRarity rarity) => (100f * gacha.GetWeight(rarity) / total).ToString("0.#");
        }

        private void BuyEquipment(string id)
        {
            ProgressionService.TryBuyEquipment(id, out string message);
            status.text = message;
        }

        private void BuyPotion()
        {
            ProgressionService.TryBuyPotion(out string message);
            status.text = message;
        }

        private void BuyStone()
        {
            ProgressionService.TryBuyStone(out string message);
            status.text = message;
        }

        private void Roll(int count)
        {
            if (rollReveal.gameObject.activeSelf) return;
            if (!ProgressionService.TryRoll(count, out var grants, out string message))
            {
                status.text = message;
                return;
            }

            status.text = message;
            // Kết quả đã nằm trong save trước khi phong ấn bắt đầu chạy.
            windowContent.interactable = false;
            selectedBeforeRoll = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            rollReveal.Play(grants);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(rollReveal.AdvanceButton.gameObject);
        }

        private struct ShopOfferRow
        {
            public EquipmentSO Item;
            public Text Name;
            public Button Button;
        }
    }
}
