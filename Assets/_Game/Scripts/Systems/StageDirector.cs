using System;
using System.Collections;
using UnityEngine;
using Houkimajo.Boss;
using Houkimajo.Bullets;
using Houkimajo.Enemies;
using Houkimajo.Player;
using Houkimajo.Progression;
using Houkimajo.UI;

namespace Houkimajo.Systems
{
    /// <summary>
    /// Điều phối thông báo màn, wave, boss và rương trước khi tới thương nhân.
    /// Các module khác chỉ làm phần của mình; thứ tự diễn ra nằm hết ở đây.
    /// </summary>
    public class StageDirector : MonoBehaviour
    {
        [SerializeField] private StageCatalogSO catalog;
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private PickupPool pickupPool;
        [SerializeField] private BulletPool enemyBulletPool;

        [Header("Boss")]
        [SerializeField] private GameObject bossObject;
        [SerializeField] private BossHealth bossHealth;
        [SerializeField] private BossStateMachine bossStateMachine;
        [SerializeField] private SpriteRenderer bossRenderer;

        [Header("Player")]
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private Wallet wallet;

        [Header("Nhịp độ (giây)")]
        [SerializeField] private float stageIntroDuration = 2f;
        [SerializeField] private float waveIntroDuration = 1.5f;
        [SerializeField] private float pauseBetweenWaves = 1.5f;
        [SerializeField] private float bossIntroDuration = 1.5f;

        /// <summary>(màn, chỉ số màn, tổng số màn)</summary>
        public event Action<StageSO, int, int> OnStageStarted;

        /// <summary>(wave thứ mấy bắt đầu từ 1, tổng số wave)</summary>
        public event Action<int, int> OnWaveStarted;

        public event Action OnBossStarted;

        /// <summary>(có màn kế tiếp không)</summary>
        public event Action<bool> OnStageCleared;

        public event Action OnStageFailed;

        private StageSO stage;
        private EnemySpriteAnimation bossAnimation;
        private CircleCollider2D bossCollider;
        private Sprite defaultBossSprite;
        private float defaultBossColliderRadius;
        private StoryDialogueUI dialogue;
        private bool waveCleared;
        private bool bossDefeated;
        private bool finished;
        private HpPotionInventory potions;
        private PendingChestSave pendingChest;
        private Vector2 chestPosition;
        private string chestSaveError;

        public StageSO CurrentStage => stage;
        public int StageIndex { get; private set; }
        public int StageCount => catalog != null ? catalog.Count : 0;
        public int CurrentWave { get; private set; }
        public int WaveCount => stage != null ? stage.waves.Count : 0;
        public bool IsBossPhase { get; private set; }

        private void Awake()
        {
            // Boss nằm sẵn trong scene để chỉnh tay cho dễ, nhưng ẩn tới lượt boss.
            if (bossObject != null)
            {
                bossAnimation = bossObject.GetComponent<EnemySpriteAnimation>();
                bossCollider = bossObject.GetComponent<CircleCollider2D>();
                if (bossCollider != null) defaultBossColliderRadius = bossCollider.radius;
                if (bossRenderer != null) defaultBossSprite = bossRenderer.sprite;
                bossObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (spawner != null) spawner.OnWaveCleared += HandleWaveCleared;
            if (bossHealth != null) bossHealth.OnDefeated += HandleBossDefeated;
            if (playerHealth != null) playerHealth.OnPlayerDied += HandlePlayerDied;
        }

        private void OnDisable()
        {
            if (spawner != null) spawner.OnWaveCleared -= HandleWaveCleared;
            if (bossHealth != null) bossHealth.OnDefeated -= HandleBossDefeated;
            if (playerHealth != null) playerHealth.OnPlayerDied -= HandlePlayerDied;
        }

        private void Start()
        {
            if (catalog == null || catalog.Count == 0)
            {
                Debug.LogError("[Stage] Chưa gán StageCatalog cho StageDirector — chạy menu Houkimajo → Setup Stages.");
                return;
            }

            StageIndex = Mathf.Clamp(GameSession.CurrentStageIndex, 0, catalog.Count - 1);
            stage = catalog.Get(StageIndex);

            if (wallet != null) wallet.SetGold(SaveSystem.Load().gold);
            if (playerHealth != null)
            {
                potions = playerHealth.GetComponent<HpPotionInventory>();
                potions?.Initialize();
                PlayerStats.Attach(playerHealth);
            }
            GameManager.Instance?.SetState(GameState.Playing);

            gameObject.AddComponent<PauseInventoryUI>().Bind(playerHealth);
            StartCoroutine(RunStage());
        }

        private IEnumerator RunStage()
        {
            if (StageIndex == 0)
            {
                dialogue = gameObject.AddComponent<StoryDialogueUI>();
                yield return dialogue.Read(FirstStageStory.Opening);
            }
            OnStageStarted?.Invoke(stage, StageIndex, catalog.Count);
            yield return new WaitForSeconds(stageIntroDuration);

            for (int i = 0; i < stage.waves.Count; i++)
            {
                var stageWave = stage.waves[i];
                if (stageWave == null || stageWave.wave == null) continue;

                CurrentWave = i + 1;
                OnWaveStarted?.Invoke(CurrentWave, stage.waves.Count);
                yield return new WaitForSeconds(waveIntroDuration);

                waveCleared = false;
                spawner.StartWave(stageWave.wave);
                while (!waveCleared) yield return null;

                // Hết wave: dọn đạn còn bay, gom vàng còn rơi rồi nghỉ một nhịp.
                CleanUpBattlefield();
                yield return new WaitForSeconds(pauseBetweenWaves);
            }

            yield return RunBoss();
            if (finished) yield break;

            if (dialogue != null && bossObject != null)
                yield return dialogue.Read(FirstStageStory.Farewell);
            finished = true;
            PresentChest();
        }

        private IEnumerator RunBoss()
        {
            IsBossPhase = true;
            OnBossStarted?.Invoke();
            yield return new WaitForSeconds(bossIntroDuration);

            bossDefeated = false;
            if (bossObject != null)
            {
                ApplyBossAppearance();
                bossObject.SetActive(true);
                bossHealth.ResetHealth(stage.bossMaxHP);
                bossStateMachine.Configure(stage.bossPhases);
                if (dialogue != null) yield return dialogue.Read(FirstStageStory.Meeting);
            }
            else
            {
                Debug.LogWarning("[Stage] Không có boss trong scene.");
                HandlePlayerDied();
            }

            bool readPostmark = false;
            while (!bossDefeated && !finished)
            {
                if (dialogue != null && !readPostmark && bossStateMachine.CurrentPhaseIndex >= 1
                    && GameManager.Instance.CurrentState == GameState.Playing)
                {
                    readPostmark = true;
                    yield return dialogue.Read(FirstStageStory.Postmark);
                }
                yield return null;
            }
        }

        private void ApplyBossAppearance()
        {
            bool hasFrames = stage.bossAnimationFrames != null && stage.bossAnimationFrames.Length > 0;
            Sprite sprite = stage.bossSprite;
            if (hasFrames && stage.bossAnimationFrames[0] != null) sprite = stage.bossAnimationFrames[0];
            if (bossRenderer != null)
            {
                bossRenderer.sprite = sprite != null ? sprite : defaultBossSprite;
                // Art đã có palette riêng, không nhuộm thêm màu placeholder theo màn.
                bossRenderer.color = sprite != null ? Color.white : stage.bossTint;
            }
            if (bossAnimation != null)
                bossAnimation.Configure(stage.bossAnimationFrames, stage.bossAnimationFramesPerSecond);
            if (bossCollider != null)
                bossCollider.radius = stage.bossColliderRadius > 0f ? stage.bossColliderRadius : defaultBossColliderRadius;
        }

        private void PresentChest()
        {
            if (pendingChest == null)
            {
                GameManager.Instance?.SetState(GameState.Victory);
                CreateChestPanel().ShowSaveError(chestSaveError, () =>
                {
                    SaveBossReward();
                    PresentChest();
                });
                return;
            }

            GameManager.Instance?.SetState(GameState.ChestApproach);
            BossChest.Drop(chestPosition, playerHealth.transform, () =>
            {
                GameManager.Instance?.SetState(GameState.Victory);
                CreateChestPanel().Show(pendingChest, stageIndex =>
                {
                    OnStageCleared?.Invoke(stageIndex + 1 < catalog.Count);
                    SceneFlow.LoadMerchant(stageIndex);
                });
            });
        }

        private BossChestUI CreateChestPanel()
        {
            var panel = new GameObject("Boss Chest Panel");
            panel.transform.SetParent(transform, false);
            return panel.AddComponent<BossChestUI>();
        }

        private void SaveBossReward()
        {
            int runGold = wallet != null ? wallet.Gold : SaveSystem.Load().gold;
            if (ProgressionService.TryAwardChest(stage, StageIndex, runGold, save => potions?.Capture(save),
                out pendingChest, out chestSaveError))
            {
                wallet?.SetGold(SaveSystem.Load().gold);
            }
        }

        private void CleanUpBattlefield()
        {
            if (enemyBulletPool != null) enemyBulletPool.ClearAll();
            if (pickupPool != null) pickupPool.AttractAll();
        }

        private void HandleWaveCleared()
        {
            waveCleared = true;
        }

        private void HandleBossDefeated()
        {
            if (bossDefeated || finished) return;
            bossDefeated = true;
            IsBossPhase = false;
            chestPosition = bossObject.transform.position;
            GameManager.Instance?.SetState(GameState.ChestApproach);
            bossObject.SetActive(false);
            enemyBulletPool?.ClearAll();
            pickupPool?.CollectAll();
            SaveBossReward();
        }

        private void HandlePlayerDied()
        {
            if (finished || bossDefeated) return;
            finished = true;
            StopAllCoroutines();

            if (spawner != null) spawner.StopWave();

            // Thua vẫn giữ vàng đã nhặt (kiểu RPG, không phạt nặng).
            SaveSystem.TryUpdate(save =>
            {
                if (wallet != null) save.gold = wallet.Gold;
                potions?.Capture(save);
            });

            GameManager.Instance?.SetState(GameState.GameOver);
            OnStageFailed?.Invoke();
        }

        /// <summary>Chơi lại màn hiện tại (từ màn Game Over).</summary>
        public void RetryStage()
        {
            SceneFlow.LoadStage(StageIndex);
        }
    }
}
