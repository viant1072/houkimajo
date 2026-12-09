using System;
using System.Collections.Generic;
using System.Text;
using Houkimajo.Player;
using Houkimajo.Progression;
using Houkimajo.Skills;
using Houkimajo.Systems;
using UnityEngine;
using UnityEngine.UI;
using static Houkimajo.UI.ProgressionWindow;

namespace Houkimajo.UI
{
    public sealed class EquipmentPanel : MonoBehaviour
    {
        public enum Filter { All, Equipment, Bag }

        private static readonly EquipmentSlot[] Slots =
        {
            EquipmentSlot.Staff, EquipmentSlot.Charm, EquipmentSlot.Crystal, EquipmentSlot.Accessory,
            EquipmentSlot.Hat, EquipmentSlot.Cloak, EquipmentSlot.Gloves, EquipmentSlot.Shoes, EquipmentSlot.Pet
        };
        private static readonly string[] SlotNames =
        {
            "Vũ khí", "Bùa chú", "Tinh thể", "Phụ kiện", "Mũ", "Áo", "Găng tay", "Giày", "Tinh linh"
        };
        private static readonly string[] FilterNames = { "Tất cả", "Trang bị", "Túi đồ" };
        private static readonly string[] StatNames =
        {
            "HP", "MP", "Giáp", "Tốc độ", "Sức mạnh", "Hồi MP/giây", "Kháng phép",
            "Tốc độ bắn", "Sát thương skill", "Giảm hồi chiêu", "Tốc độ bay",
            "Bán kính graze", "Tích năng lượng R", "Bán kính hút", "Sát thương đạn"
        };

        private readonly Cell[] equippedCells = new Cell[Slots.Length];
        private readonly List<Cell> itemCells = new List<Cell>();
        private readonly ArcanePanelGraphic[] tabs = new ArcanePanelGraphic[FilterNames.Length];
        private readonly Text[] skillLabels = new Text[3];
        private readonly Image[] skillIcons = new Image[3];
        private Text stats;
        private Text emptyList;
        private Text detailTitle;
        private Text detailValues;
        private Text detailStatus;
        private Image avatar;
        private Button equipButton;
        private Button removeButton;
        private Button upgradeButton;
        private ScrollRect inventory;
        private Filter filter;
        private Func<float, Sprite> avatarFrame;
        private PlayerStats playerStats;
        private HpPotionInventory potions;
        private SkillCaster caster;
        private bool editable;
        private bool potionSelected;
        private string selectedId;
        private string actionMessage;

        public static EquipmentPanel Create(RectTransform host, Func<float, Sprite> avatarSource, PlayerHealth player,
            bool allowChanges)
        {
            var panel = host.gameObject.AddComponent<EquipmentPanel>();
            panel.avatarFrame = avatarSource;
            panel.editable = allowChanges;
            if (player != null)
            {
                panel.playerStats = player.GetComponent<PlayerStats>();
                panel.potions = player.GetComponent<HpPotionInventory>();
                panel.caster = player.GetComponent<SkillCaster>();
            }
            panel.Build();
            ProgressionService.Changed += panel.Refresh;
            if (panel.playerStats != null) panel.playerStats.OnStatsChanged += panel.Refresh;
            if (panel.caster != null) panel.caster.OnLoadoutChanged += panel.OnSkillChanged;
            return panel;
        }

        public void Open(Filter initial)
        {
            SelectFilter(initial);
            Update();
        }

        private void OnDestroy()
        {
            ProgressionService.Changed -= Refresh;
            if (playerStats != null) playerStats.OnStatsChanged -= Refresh;
            if (caster != null) caster.OnLoadoutChanged -= OnSkillChanged;
        }

        private void OnEnable()
        {
            if (stats != null) Refresh();
            Update();
        }

        private void Update()
        {
            if (avatar == null || avatarFrame == null) return;
            avatar.sprite = avatarFrame(Time.unscaledTime);
            avatar.enabled = avatar.sprite != null;
        }

        private void OnSkillChanged(SkillSlot slot)
        {
            if (isActiveAndEnabled) RefreshSkills();
        }

        private void Build()
        {
            var left = Panel(transform, "Stats", 24, 10, 212, 502, ArcanePanelGraphic.PanelStyle.Page);
            Label(left, "Chỉ số nhân vật", 12, 13, 188, 40, 21);
            stats = Label(left, string.Empty, 14, 68, 184, 410, 17, TextAnchor.UpperLeft);
            stats.lineSpacing = 1.23f;

            var portrait = Panel(transform, "Avatar", 359, 12, 224, 267, ArcanePanelGraphic.PanelStyle.Page);
            avatar = Icon(portrait, "Witch", 8, 16, 208, 235);
            Update();
            for (int i = 0; i < Slots.Length; i++)
            {
                bool pet = Slots[i] == EquipmentSlot.Pet;
                float x = pet ? 276 : i < 4 ? 248 : 592;
                float y = pet ? 297 : 12 + i % 4 * 67;
                equippedCells[i] = MakeCell(transform, x, y, pet ? 183 : 104, pet ? 64 : 63);
                equippedCells[i].Border.gameObject.name = $"{Slots[i]}Slot";
            }
            Panel(transform, "CompanionSlot", 481, 297, 183, 64)
                .GetComponent<ArcanePanelGraphic>().SetState(false, false);
            for (int i = 0; i < skillLabels.Length; i++)
            {
                var skill = Panel(transform, $"Skill{i}", 249 + i * 151, 389, 144, 123);
                skillIcons[i] = Icon(skill, "Icon", 51, 7, 42, 42);
                skillLabels[i] = Label(skill, string.Empty, 5, 50, 134, 66, 16);
            }

            for (int i = 0; i < tabs.Length; i++)
            {
                Filter choice = (Filter)i;
                tabs[i] = Action(transform, FilterNames[i], 712 + i * 152, 10, 148, 41, () => SelectFilter(choice))
                    .GetComponent<ArcanePanelGraphic>();
            }
            inventory = Scroll(transform, 712, 58, 452, 206);
            emptyList = Label(inventory.viewport, string.Empty, 12, 76, 428, 44, 17);
            var detail = Panel(transform, "ItemDetail", 712, 276, 452, 236, ArcanePanelGraphic.PanelStyle.Page);
            detailTitle = Label(detail, string.Empty, 12, 9, 427, 36, 19, TextAnchor.MiddleLeft);
            detailValues = Label(detail, string.Empty, 12, 51, 427, 104, 16, TextAnchor.UpperLeft);
            detailStatus = Label(detail, string.Empty, 12, 155, 427, 35, 15, TextAnchor.MiddleLeft);
            equipButton = Action(detail, "Lắp", 12, 195, 132, 32, () => RunAction(false, false), 16);
            removeButton = Action(detail, "Tháo", 159, 195, 132, 32, () => RunAction(true, false), 16);
            upgradeButton = Action(detail, "Nâng cấp", 305, 195, 132, 32, () => RunAction(false, true), 16);
        }

        private void SelectFilter(Filter choice)
        {
            filter = choice;
            selectedId = null;
            potionSelected = false;
            actionMessage = null;
            inventory.verticalNormalizedPosition = 1f;
            Refresh();
        }

        private void Refresh()
        {
            if (!isActiveAndEnabled) return;
            for (int i = 0; i < tabs.Length; i++)
                tabs[i].SetState(true, i == (int)filter);
            var current = CurrentStats();
            var values = new StringBuilder();
            for (int i = 0; i < StatNames.Length; i++)
            {
                float value = ValueAt(current, i);
                if (i >= 5 && Mathf.Approximately(value, 0f)) continue;
                values.Append(StatNames[i]).Append("    ").Append(FormatValue(i, value)).Append('\n');
                if (i < 5) values.Append('\n');
            }
            stats.text = values.ToString();
            RefreshSkills();
            RefreshItems();
            RefreshDetail();
        }

        private void RefreshSkills()
        {
            var staff = ProgressionService.GetEquipped(EquipmentSlot.Staff) as StaffSO;
            int staffLevel = staff == null ? 1 : ProgressionService.GetOwned(staff.Id)?.level ?? 1;
            for (int i = 0; i < skillLabels.Length; i++)
            {
                var slot = (SkillSlot)i;
                var skill = caster != null ? caster.GetSkill(slot) : staff?.GetSkill(slot);
                int skillLevel = caster != null ? caster.GetLevel(slot) : StaffSO.SkillLevelFor(staffLevel);
                skillIcons[i].sprite = skill == null ? null : skill.icon;
                skillIcons[i].enabled = skillIcons[i].sprite != null;
                skillLabels[i].text = skill == null ? slot.ToString() : $"{slot}  +{skillLevel}\n{skill.displayName}";
            }
        }

        private void RefreshItems()
        {
            for (int i = 0; i < Slots.Length; i++)
            {
                var item = ProgressionService.GetEquipped(Slots[i]);
                BindItem(equippedCells[i], item, SlotNames[i], true);
            }

            int used = 0;
            var catalog = ProgressionService.Catalog;
            if (filter != Filter.Bag && catalog != null)
            {
                foreach (var item in catalog.Items)
                {
                    if (item == null || ProgressionService.GetOwned(item.Id) == null) continue;
                    BindItem(GridCell(used), item, item.DisplayName);
                    used++;
                }
            }

            int potionCount = PotionCount();
            if (filter != Filter.Equipment && potionCount > 0)
            {
                BindCell(GridCell(used), null, null, $"Bình HP\n×{potionCount}", new Color(0.65f, 0.26f, 0.37f), true);
                used++;
            }
            for (int i = used; i < itemCells.Count; i++)
                itemCells[i].Border.gameObject.SetActive(false);

            emptyList.gameObject.SetActive(used == 0);
            emptyList.text = filter == Filter.Bag ? "Túi đồ trống." : "Chưa có vật phẩm.";
            inventory.content.sizeDelta = new Vector2(452, Mathf.Max(206, Mathf.CeilToInt(used / 5f) * 94));
        }

        private Cell GridCell(int index)
        {
            if (index == itemCells.Count)
                itemCells.Add(MakeCell(inventory.content, 3 + index % 5 * 90, 3 + index / 5 * 94, 86, 89));
            var cell = itemCells[index];
            cell.Border.gameObject.SetActive(true);
            return cell;
        }

        private Cell MakeCell(Transform parent, float x, float y, float width, float height)
        {
            var root = Rect(parent, "ItemFrame", x, y, width, height);
            var border = root.gameObject.AddComponent<Image>();
            border.raycastTarget = false;
            var inner = Panel(root, "ItemCell", 2, 2, width - 4, height - 4);
            var cell = new Cell
            {
                Border = border,
                Graphic = inner.GetComponent<ArcanePanelGraphic>(),
                Icon = Icon(inner, "Icon", (width - 4 - 32) * 0.5f, 1, 32, 32),
                Name = Label(inner, string.Empty, 3, 2, width - 10, height - 8, 14)
            };
            cell.Button = AddButton(inner, () =>
            {
                selectedId = cell.ItemId;
                potionSelected = cell.Potion;
                actionMessage = null;
                Refresh();
            });
            return cell;
        }

        private void BindItem(Cell cell, EquipmentSO item, string title, bool showSlotName = false)
        {
            if (item == null)
            {
                BindCell(cell, null, null, title + "\n—", new Color(0.24f, 0.17f, 0.29f));
                return;
            }
            int level = ProgressionService.GetOwned(item.Id)?.level ?? 1;
            string label = item.Icon == null ? $"{title}\nLv {level}"
                : showSlotName ? $"{title} · Lv {level}" : $"Lv {level}";
            BindCell(cell, item.Id, item.Icon, label, ProgressionService.GetFrameColor(item));
            if (!showSlotName) cell.Border.gameObject.name = $"OwnedItem_{item.Id}";
            cell.Name.fontSize = showSlotName && item.Icon != null ? 12 : 14;
        }

        private void BindCell(Cell cell, string id, Sprite icon, string label, Color tint, bool potion = false)
        {
            cell.ItemId = id;
            cell.Potion = potion;
            if (potion) cell.Border.gameObject.name = "PotionStack";
            cell.Border.color = tint;
            cell.Icon.sprite = icon;
            cell.Icon.enabled = icon != null;
            cell.Name.text = label;
            cell.Name.alignment = icon == null ? TextAnchor.MiddleCenter : TextAnchor.LowerCenter;
            bool occupied = id != null || potion;
            cell.Graphic.SetState(occupied, occupied && (potion ? potionSelected : id == selectedId));
            cell.Button.interactable = occupied;
        }

        private void RefreshDetail()
        {
            var item = ProgressionService.Catalog?.FindItem(selectedId);
            var owned = item == null ? null : ProgressionService.GetOwned(item.Id);
            bool hasItem = item != null && owned != null;
            bool canEdit = editable && hasItem;
            equipButton.gameObject.SetActive(canEdit);
            removeButton.gameObject.SetActive(canEdit);
            upgradeButton.gameObject.SetActive(canEdit);
            detailStatus.text = string.Empty;

            if (!hasItem)
            {
                detailTitle.text = potionSelected ? "Bình HP" : "Chọn vật phẩm";
                detailTitle.color = new Color(1f, 0.91f, 0.78f);
                detailValues.text = potionSelected
                    ? $"Hồi {potions?.HealAmount ?? 40} HP khi dùng.\nĐang có {PotionCount()}."
                    : string.Empty;
                return;
            }

            detailTitle.color = ProgressionService.GetFrameColor(item);
            detailTitle.text = $"{item.DisplayName}  ·  Lv {owned.level}";
            bool equipped = ProgressionService.GetEquipped(item.Slot)?.Id == item.Id;
            var current = CurrentStats();
            var before = ProjectStats(clearedSlot: item.Slot);
            var after = ProjectStats(candidate: item);
            var quote = ProgressionService.GetUpgradeQuote(item.Id);
            var details = new StringBuilder();
            details.Append("Mảnh ").Append(owned.shards);
            if (quote.Gold > 0)
            {
                details.Append("  ·  Cấp tiếp ").Append(quote.Gold).Append(" vàng");
                if (quote.Shards > 0) details.Append(" + ").Append(quote.Shards).Append(" mảnh");
            }
            else if (owned.level >= ProgressionService.GetMaxLevel(item))
            {
                details.Append("  ·  Cấp tối đa");
            }
            details.Append('\n');
            for (int i = 0; i < StatNames.Length; i++)
            {
                float wearing = ValueAt(after, i);
                float contribution = wearing - ValueAt(before, i);
                float old = ValueAt(current, i);
                if (Mathf.Approximately(contribution, 0f) && Mathf.Approximately(old, wearing)) continue;
                details.Append(StatNames[i]).Append("  ");
                if (!Mathf.Approximately(contribution, 0f))
                    details.Append(contribution > 0f ? "+" : string.Empty).Append(FormatValue(i, contribution)).Append("   ");
                if (!equipped && !Mathf.Approximately(old, wearing))
                    details.Append(FormatValue(i, old)).Append(" → ").Append(FormatValue(i, wearing));
                details.Append('\n');
            }
            detailValues.text = details.ToString();
            if (!canEdit) return;

            equipButton.interactable = !equipped;
            removeButton.interactable = equipped && item.Slot != EquipmentSlot.Staff;
            upgradeButton.interactable = quote.CanUpgrade;
            string equipHint = equipped && item.Slot == EquipmentSlot.Staff ? "Đang lắp. Đổi bằng cách lắp gậy khác."
                : equipped ? "Đang lắp." : "Món này chưa lắp.";
            detailStatus.text = actionMessage ?? (quote.CanUpgrade ? equipHint : $"{equipHint}\n{quote.Message}");
        }

        private void RunAction(bool remove, bool upgrade)
        {
            var item = ProgressionService.Catalog?.FindItem(selectedId);
            if (!editable || item == null) return;
            if (upgrade) ProgressionService.TryUpgrade(item.Id, out actionMessage);
            else if (remove) ProgressionService.TryUnequip(item.Slot, out actionMessage);
            else ProgressionService.TryEquip(item.Id, out actionMessage);
            Refresh();
        }

        private int PotionCount() => potions != null ? potions.Count : SaveSystem.Load().hpPotionCount;

        private PlayerStatValues CurrentStats() => playerStats != null ? playerStats.Current : PlayerStats.Evaluate();

        private PlayerStatValues ProjectStats(EquipmentSO candidate = null, EquipmentSlot? clearedSlot = null)
        {
            return playerStats != null ? playerStats.Preview(candidate, clearedSlot) : PlayerStats.Evaluate(candidate, clearedSlot);
        }

        private static string FormatValue(int index, float amount)
        {
            return index == 2 || index >= 6 ? $"{amount * 100f:0.##}%" : $"{amount:0.##}";
        }

        private static float ValueAt(PlayerStatValues value, int index)
        {
            return index switch
            {
                0 => value.MaxHP,
                1 => value.MaxMP,
                2 => value.Armor,
                3 => value.MoveSpeed,
                4 => value.BulletDamage,
                5 => value.ManaRegen,
                6 => value.MagicResistance,
                7 => value.FireRatePercent,
                8 => value.SkillDamagePercent,
                9 => value.CooldownReductionPercent,
                10 => value.MoveSpeedPercent,
                11 => value.GrazeRadiusPercent,
                12 => value.UltChargeGainPercent,
                13 => value.MagnetRadiusPercent,
                14 => value.BulletDamagePercent,
                _ => 0f
            };
        }

        private sealed class Cell
        {
            public string ItemId;
            public bool Potion;
            public Image Border;
            public Image Icon;
            public ArcanePanelGraphic Graphic;
            public Text Name;
            public Button Button;
        }
    }
}
