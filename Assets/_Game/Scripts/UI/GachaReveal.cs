using System.Collections.Generic;
using Houkimajo.Progression;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static Houkimajo.UI.ProgressionWindow;

namespace Houkimajo.UI
{
    internal sealed class GachaReveal : MonoBehaviour
    {
        private const float InvocationDuration = 0.96f;
        private const float CardDuration = 0.48f;
        private const float CardInterval = 0.095f;
        private static readonly Color SpellBlue = new Color(0.37f, 0.95f, 1f);
        private static readonly Color SpellViolet = new Color(0.68f, 0.43f, 1f);
        private readonly List<RevealCard> cards = new List<RevealCard>(10);
        private RectTransform results;
        private RectTransform light;
        private RectTransform seal;
        private RectTransform stone;
        private CanvasGroup invocation;
        private Text title;
        private Text buttonLabel;
        private float elapsed;

        public bool IsPlaying { get; private set; }
        public Button AdvanceButton { get; private set; }

        public void Build(UnityAction advance)
        {
            var window = Window(transform, "RollResults", 1000, 536);
            title = Label(window, "", 24, 23, 952, 46, 30);
            results = Rect(window, "Results", 35, 77, 930, 352);
            var ritual = Rect(window, "GachaInvocation", 35, 77, 930, 352);
            invocation = ritual.gameObject.AddComponent<CanvasGroup>();
            invocation.blocksRaycasts = false;
            light = AddLight(ritual, 310, 20, 310, SpellViolet).rectTransform;
            seal = CenteredRect(ritual, "MagicSeal", 351, 60, 228);
            var sealGraphic = seal.gameObject.AddComponent<ArcaneSealGraphic>();
            sealGraphic.color = SpellBlue;
            sealGraphic.raycastTarget = false;
            var crystal = Icon(ritual, "SummoningStone", 402, 111, 126, 126);
            crystal.sprite = Resources.Load<Sprite>("ProgressionArt/spell_stone");
            crystal.enabled = crystal.sprite != null;
            stone = crystal.rectTransform;
            CenterPivot(stone);
            AdvanceButton = Action(window, "Hiện tất cả", 382, 461, 236, 47, advance);
            buttonLabel = AdvanceButton.GetComponentInChildren<Text>();
        }

        public void Play(IReadOnlyList<ItemGrant> grants)
        {
            foreach (var card in cards) Destroy(card.Body.gameObject);
            cards.Clear();
            for (int i = 0; i < grants.Count; i++)
                cards.Add(BuildCard(grants[i], i, grants.Count == 1));
            elapsed = 0f;
            IsPlaying = true;
            title.text = "Đang mở phong ấn";
            buttonLabel.text = "Hiện tất cả";
            invocation.gameObject.SetActive(true);
            UpdateInvocation(0f);
            gameObject.SetActive(true);
        }

        public void Complete()
        {
            IsPlaying = false;
            invocation.gameObject.SetActive(false);
            title.text = "Kết quả gacha";
            buttonLabel.text = "Xong";
            foreach (var card in cards) UpdateCard(card, 1f);
        }

        public void Hide()
        {
            IsPlaying = false;
            gameObject.SetActive(false);
            foreach (var card in cards) card.Body.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!IsPlaying) return;
            elapsed += Time.unscaledDeltaTime;
            float sinceReveal = elapsed - InvocationDuration;
            if (sinceReveal < 0f)
            {
                UpdateInvocation(elapsed / InvocationDuration);
                return;
            }

            if (invocation.gameObject.activeSelf)
            {
                invocation.gameObject.SetActive(false);
                title.text = "Kết quả gacha";
            }
            for (int i = 0; i < cards.Count; i++)
            {
                float localTime = sinceReveal - i * CardInterval;
                if (localTime >= 0f)
                    UpdateCard(cards[i], Mathf.Clamp01(localTime / CardDuration));
            }
            if (sinceReveal >= CardInterval * (cards.Count - 1) + CardDuration) Complete();
        }

        private void UpdateInvocation(float progress)
        {
            float pulse = Mathf.Sin(progress * Mathf.PI);
            invocation.alpha = Mathf.Lerp(0.58f, 1f, Mathf.Clamp01(progress * 5f));
            seal.localRotation = Quaternion.Euler(0f, 0f, -20f - progress * progress * 300f);
            seal.localScale = Vector3.one * (0.78f + 0.30f * pulse);
            light.localRotation = Quaternion.Euler(0f, 0f, progress * 104f);
            light.localScale = Vector3.one * (0.58f + progress * 0.64f);
            stone.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(progress * 8f) * 14f);
            stone.localScale = Vector3.one * (0.65f + pulse * 0.47f);
        }

        private RevealCard BuildCard(ItemGrant grant, int index, bool single)
        {
            float width = single ? 322 : 174;
            float height = single ? 304 : 152;
            float x = single ? (930 - width) * 0.5f : 10 + index % 5 * 184;
            float y = single ? 21 : 17 + index / 5 * 166;
            var body = Panel(results, $"Roll{index + 1}", x, y, width, height);
            CenterPivot(body);
            var group = body.gameObject.AddComponent<CanvasGroup>();
            var tierColor = ProgressionService.GetFrameColor(grant.Item);
            var border = body.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(tierColor.r, tierColor.g, tierColor.b, 0.74f);
            border.effectDistance = Vector2.one * (grant.Item.Rarity == EquipmentRarity.SSS ? 2f : 1f);

            float lightSize = single ? 235 : 132;
            var flare = AddLight(body, (width - lightSize) * 0.5f, single ? 4 : -17, lightSize, tierColor);
            var flareGroup = flare.gameObject.AddComponent<CanvasGroup>();
            float iconSize = single ? 154 : 68;
            var icon = Icon(body, "Item", (width - iconSize) * 0.5f, single ? 52 : 30, iconSize, iconSize);
            icon.sprite = grant.Item.Icon;
            icon.enabled = icon.sprite != null;
            Label(body, grant.Item.Rarity.ToString(), 8, single ? 14 : 6, width - 16, single ? 35 : 23,
                single ? 23 : 16).color = tierColor;
            var name = Label(body, grant.Item.DisplayName, 9, single ? 205 : 96, width - 18,
                single ? 54 : 34, single ? 24 : 16);
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 12;
            name.resizeTextMaxSize = name.fontSize;
            Label(body, grant.Shards > 0 ? $"+{grant.Shards} mảnh" : "Mới", 8,
                single ? 263 : 125, width - 16, single ? 26 : 21, single ? 19 : 14);
            body.gameObject.SetActive(false);
            return new RevealCard(body, group, flareGroup, 0.35f + 0.19f * (int)grant.Item.Rarity);
        }

        private static void UpdateCard(RevealCard card, float progress)
        {
            if (!card.Body.gameObject.activeSelf) card.Body.gameObject.SetActive(true);
            float lift = 1f - progress;
            float overshoot = 1f + 2.4f * Mathf.Pow(-lift, 3f) + 1.4f * lift * lift;
            float scale = Mathf.LerpUnclamped(0.72f, 1f, overshoot);
            float turn = Mathf.SmoothStep(0.21f, 1f, Mathf.Clamp01(progress * 4.5f));
            card.Body.localScale = new Vector3(scale * turn, scale, 1f);
            card.Group.alpha = Mathf.Clamp01(0.18f + progress * 4.5f);
            card.Flare.transform.localScale = Vector3.one * Mathf.Lerp(0.62f, 1.42f, progress);
            card.Flare.alpha = (0.1f + 0.9f * lift * lift) * card.LightStrength;
        }

        private static GachaLightGraphic AddLight(Transform parent, float x, float y, float size, Color tint)
        {
            var rect = CenteredRect(parent, "SpellLight", x, y, size);
            var graphic = rect.gameObject.AddComponent<GachaLightGraphic>();
            graphic.color = tint;
            graphic.raycastTarget = false;
            return graphic;
        }

        private static RectTransform CenteredRect(Transform parent, string name, float x, float y, float size)
        {
            var rect = Rect(parent, name, x, y, size, size);
            CenterPivot(rect);
            return rect;
        }

        private static void CenterPivot(RectTransform rect)
        {
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition += new Vector2(rect.sizeDelta.x, -rect.sizeDelta.y) * 0.5f;
        }

        private readonly struct RevealCard
        {
            public RectTransform Body { get; }
            public CanvasGroup Group { get; }
            public CanvasGroup Flare { get; }
            public float LightStrength { get; }

            public RevealCard(RectTransform body, CanvasGroup group, CanvasGroup flare, float lightStrength)
            {
                Body = body;
                Group = group;
                Flare = flare;
                LightStrength = lightStrength;
            }
        }
    }
}
