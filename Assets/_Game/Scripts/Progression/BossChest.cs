using System;
using Houkimajo.Systems;
using UnityEngine;

namespace Houkimajo.Progression
{
    public class BossChest : MonoBehaviour
    {
        private Transform player;
        private Action onTouch;
        private Vector3 restingPosition;

        public static BossChest Drop(Vector2 position, Transform player, Action onTouch)
        {
            var chest = new GameObject("Rương boss").AddComponent<BossChest>();
            chest.player = player;
            chest.onTouch = onTouch;

            // Chừa khoảng cách tới biên để luôn tới được rương.
            chest.restingPosition = ArenaBounds.Clamp(position, 0.3f);
            chest.transform.position = chest.restingPosition;
            var art = new GameObject("Chest Sprite").AddComponent<SpriteRenderer>();
            art.transform.SetParent(chest.transform, false);
            art.sortingOrder = 15;
            art.sprite = Resources.Load<Sprite>("ProgressionArt/boss_chest");
            if (art.sprite != null) art.transform.localScale = Vector3.one * (0.8f / art.sprite.bounds.size.x);
            return chest;
        }

        private void Update()
        {
            if (onTouch == null || player == null || GameManager.Instance?.CurrentState != GameState.ChestApproach)
                return;
            transform.position = restingPosition + Vector3.up * (0.05f * Mathf.Sin(Time.time * 4f));
            if (((Vector2)(player.position - restingPosition)).sqrMagnitude > 0.36f) return;
            var touch = onTouch;
            onTouch = null;
            touch();
        }
    }
}
