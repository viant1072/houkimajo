using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Houkimajo.Boss;
using Houkimajo.Enemies;
using Houkimajo.Player;
using Houkimajo.Progression;
using Houkimajo.Skills;
using Houkimajo.Systems;
using Houkimajo.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Houkimajo.EditorTools
{
    /// <summary>Chạy luồng scene thực với save riêng và rút ngắn giao tranh bằng sát thương kiểm thử.</summary>
    public static class ProgressionPlayChecks
    {
        private const string RunKey = "Houkimajo.ProgressionPlay.Save";
        private const string ErrorKey = "Houkimajo.ProgressionPlay.Error";
        private static IEnumerator<Func<bool>> steps;
        private static double deadline;
        private static bool waiting;
        private static int stepIndex;

        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Chạy kiểm tra bằng Unity batch mode.");
            Check(AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/_Game/Scenes/Merchant.unity") != null
                && EditorBuildSettings.scenes.Any(scene => scene.enabled && scene.path.EndsWith("/Merchant.unity")),
                "Merchant đã import và có trong Build Profile");
            SessionState.SetString(RunKey, Path.Combine(Path.GetTempPath(), $"houkimajo-play-{Guid.NewGuid():N}.json"));
            SessionState.SetString(ErrorKey, string.Empty);
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/MainMenu.unity");
            Debug.Log("[Progression Play] Khởi động.");
            Register();
            EditorApplication.LockReloadAssemblies();
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        private static void Register()
        {
            if (string.IsNullOrEmpty(SessionState.GetString(RunKey, ""))) return;
            EditorApplication.playModeStateChanged -= PlayStateChanged;
            EditorApplication.playModeStateChanged += PlayStateChanged;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void IsolateSave()
        {
            string path = SessionState.GetString(RunKey, "");
            if (string.IsNullOrEmpty(path)) return;
            SaveSystem.SetEditorValidationSavePath(path);
            Application.runInBackground = true;
        }

        private static void PlayStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                try
                {
                    Debug.Log("[Progression Play] Đã vào Play mode.");
                    IsolateSave();
                    steps = Play().GetEnumerator();
                    stepIndex = 0;
                    waiting = false;
                    Application.logMessageReceived += RecordError;
                    EditorApplication.update += Tick;
                }
                catch (Exception exception)
                {
                    SessionState.SetString(ErrorKey, exception.ToString());
                    EditorApplication.isPlaying = false;
                }
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                string path = SessionState.GetString(RunKey, "");
                string error = SessionState.GetString(ErrorKey, "");
                SessionState.EraseString(RunKey);
                SessionState.EraseString(ErrorKey);
                EditorApplication.UnlockReloadAssemblies();
                if (File.Exists(path)) File.Delete(path);
                SaveSystem.SetEditorValidationSavePath(null);
                if (string.IsNullOrEmpty(error)) Debug.Log("[Progression Play] PASS");
                else Debug.LogError("[Progression Play] " + error);
                EditorApplication.Exit(string.IsNullOrEmpty(error) ? 0 : 1);
            }
        }

        private static void RecordError(string message, string stack, LogType type)
        {
            if (stack.Contains("UnityEditor.Search.SearchDatabase")) return;
            if ((type == LogType.Error || type == LogType.Assert || type == LogType.Exception)
                && string.IsNullOrEmpty(SessionState.GetString(ErrorKey, "")))
                SessionState.SetString(ErrorKey, message);
        }

        private static void Tick()
        {
            try
            {
                string error = SessionState.GetString(ErrorKey, "");
                if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
                if (waiting)
                {
                    if (!steps.Current())
                    {
                        if (EditorApplication.timeSinceStartup > deadline)
                            throw new TimeoutException($"Bước {stepIndex}, scene {SceneManager.GetActiveScene().name}, trạng thái {State}.");
                        return;
                    }
                    waiting = false;
                }
                if (steps.MoveNext())
                {
                    stepIndex++;
                    waiting = true;
                    deadline = EditorApplication.timeSinceStartup + 20;
                    return;
                }
            }
            catch (Exception exception)
            {
                SessionState.SetString(ErrorKey, exception.ToString());
            }
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= RecordError;
            steps?.Dispose();
            EditorApplication.isPlaying = false;
        }

        private static IEnumerable<Func<bool>> Play()
        {
            yield return () => Find<MainMenuUI>() != null && GameObject.Find("MerchantButton") != null;
            var ringIds = new[] { "item_crystal_a", "item_crystal_s", "item_crystal_sr", "item_crystal_sss" };
            var petIds = new[] { "pet_light_cat", "pet_thunder_owl", "pet_frost_bird" };
            Check(SaveSystem.TryUpdate(save =>
            {
                save.gold = 5000;
                foreach (string id in ringIds.Concat(petIds))
                    save.ownedItems.Add(new OwnedItemSave { itemId = id, level = 1 });
            }), "Ghi save cách ly");
            Click(GameObject.Find("MerchantButton").GetComponent<Button>());
            yield return () => State == GameState.Merchant && Find<MerchantMap>() != null;
            Capture("merchant-map");

            FlyMerchant(Vector2.zero, true);
            Check(State == GameState.Merchant, "Từ chối tương tác ngoài vùng NPC");
            var startPosition = MerchantPosition();
            FlyMerchant(Vector2.left, false);
            Check(MerchantPosition().x < startPosition.x, "Nhân vật di chuyển trong Merchant");
            MoveToMerchantMarker(new Vector2(340, -324));
            FlyMerchant(Vector2.zero, true);
            Check(State == GameState.Shop, "Mở cửa hàng cạnh thương nhân");
            Click("Mua bình HP");
            Click("Mua 1 đá phép");
            Check(SaveSystem.Load().hpPotionCount == 1 && SaveSystem.Load().stoneStockRemaining == 4, "Mua bình và đá");
            Click(GameObject.Find("item_cloak_a").GetComponentInChildren<Button>());
            Check(ProgressionService.GetOwned("item_cloak_a") != null, "Mua áo choàng A");
            Click("Gacha");
            Click("Quay x1 · 1 đá");
            Check(SaveSystem.Load().spellStones == 0, "Trừ đá trước khi mở kết quả");
            Check(Time.timeScale == 0f && GameObject.Find("GachaInvocation") != null && GameObject.Find("Roll1") == null,
                "Quay x1 bắt đầu bằng hiệu ứng và giữ kín món");
            string savePath = SessionState.GetString(RunKey, "");
            SaveSystem.SetEditorValidationSavePath(savePath);
            Check(SaveSystem.Load().spellStones == 0, "Kết quả gacha được ghi xuống đĩa");
            Capture("gacha-animation");
            yield return () => FindButton("Xong") != null;
            Check(GameObject.Find("Roll1") != null, "Quay x1 tự lật thẻ khi hết hiệu ứng");
            Capture("gacha-x1");
            Click("Xong");
            Click("Trang bị");
            Click(GameObject.Find("OwnedItem_item_cloak_a")?.GetComponentInChildren<Button>());
            Click("Lắp");
            Check(ProgressionService.GetEquipped(EquipmentSlot.Cloak)?.Id == "item_cloak_a", "Lắp áo ở Merchant");
            Click(GameObject.Find("StaffSlot")?.GetComponentInChildren<Button>());
            Click("Nâng cấp");
            Check(ProgressionService.GetOwned("staff_light")?.level == 2, "Nâng gậy ở Merchant");
            yield return Delay(0.15f);
            Check(GameObject.Find("Witch")?.GetComponent<Image>().sprite != null, "Avatar Merchant có sprite bay");
            Capture("merchant-equipment");
            Call(Find<MerchantMap>(), "CloseWindows");
            Check(State == GameState.Merchant, "Đóng cửa hàng trả lại điều khiển");

            for (int round = 0; round < 4; round++)
            {
                int stageIndex = round % 3;
                string nextButton = round == 3 ? "Rừng Đêm" : "Màn tiếp theo";
                MoveToMerchantMarker(new Vector2(340, -324));
                FlyMerchant(Vector2.zero, true);
                if (round == 2)
                {
                    int stones = SaveSystem.Load().spellStones;
                    Check(SaveSystem.TryUpdate(save => save.gachaPity = 29), "Gài pity để kiểm hiệu ứng SSS");
                    Click("Gacha");
                    Click("Quay x10 · 10 đá");
                    SaveSystem.SetEditorValidationSavePath(savePath);
                    Check(SaveSystem.Load().spellStones == stones - 10, "Quay x10 ghi một giao dịch");
                    yield return () => GameObject.Find("Roll1") != null;
                    Check(GameObject.Find("Roll10") == null, "Quay x10 lật thẻ lần lượt");
                    yield return Delay(0.14f);
                    Capture("gacha-reveal");
                    Click("Hiện tất cả");
                    Check(Enumerable.Range(1, 10).All(i => GameObject.Find($"Roll{i}") != null)
                        && GameObject.Find("Roll1").GetComponentsInChildren<Text>().Any(label => label.text == "SSS"),
                        "Hiện tất cả giữ đủ mười món và hiển thị bậc SSS");
                    Check(SaveSystem.Load().spellStones == stones - 10, "Bỏ qua hiệu ứng không phát sinh giao dịch");
                    Capture("gacha-x10");
                    Click("Xong");
                }
                string ringId = ringIds[round];
                string petId = petIds[stageIndex];
                Check(ProgressionService.TryEquip(ringId, out _) && ProgressionService.TryEquip(petId, out _),
                    $"Lắp {ringId} và {petId}");
                Call(Find<MerchantMap>(), "CloseWindows");
                MoveToMerchantMarker(new Vector2(978, -409));
                FlyMerchant(Vector2.zero, true);
                Click(nextButton, true);
                yield return () => Find<StageDirector>() != null && State is GameState.Playing or GameState.Dialogue;
                var director = Find<StageDirector>();
                var player = Find<PlayerHealth>();
                Check(director.StageIndex == stageIndex, $"Cổng mở đúng màn {stageIndex + 1}");
                Check(player.MaxHP > 100 && Find<SkillCaster>().UltimateEnergy == 0f, "Trang bị và bộ skill đã áp vào trận");
                var ring = player.transform.Find(ringId + "(Clone)");
                var pet = player.transform.Find(petId + "(Clone)");
                Check(ring != null && pet != null && ring.GetComponentsInChildren<SpriteRenderer>().Length == (round == 2 ? 2 : 1),
                    $"Visual nhận đúng prefab {ringId} và {petId}");
                Check(ring.GetComponentInChildren<Collider2D>() == null && pet.GetComponentInChildren<Collider2D>() == null,
                    "Vòng phép và tinh linh không có collider");
                yield return SkipDialogue();
                yield return Delay(0.35f);
                Capture($"{ringId}-{petId}");

                if (round == 0)
                {
                    player.TakeHit();
                    var potions = Find<HpPotionInventory>();
                    Check(potions.TryUse(out _) && potions.Count == 0, "Dùng bình mua ở Merchant");
                    Check(State == GameState.Playing && GameObject.Find("ShopOverlay") == null, "Không có shop trong trận");
                    Call(Find<PauseInventoryUI>(), "Pause");
                    Check(State == GameState.Paused && !ProgressionService.TryUnequip(EquipmentSlot.Cloak, out _),
                        "Pause xem được trang bị, giao dịch bị khóa");
                    Click("Trang bị");
                    Check(GameObject.Find("OwnedItem_item_cloak_a") != null, "Pause hiển thị đồ thật từ save");
                    Click("Quay lại");
                    Click("Tiếp tục");
                }

                player.GrantInvincibility(240f);
                yield return () => AdvanceCombat();
                var boss = Find<BossHealth>();
                int goldBeforeBoss = player.GetComponent<Wallet>().Gold;
                boss.TakeDamage(int.MaxValue);
                var pending = SaveSystem.Load().pendingChest;
                if (pending == null) throw new InvalidOperationException("Không lưu được rương khi boss chết.");
                int expectedGold = round == 3 ? 100 : new[] { 300, 500, 800 }[round];
                int expectedStones = round == 3 ? 1 : new[] { 5, 8, 12 }[round];
                Check(pending.stageIndex == stageIndex && pending.gold == expectedGold && pending.spellStones == expectedStones
                    && SaveSystem.Load().gold >= goldBeforeBoss + expectedGold
                    && SaveSystem.Load().stoneStockRemaining == 5, "Thưởng boss được lưu ở thời điểm chết");

                if (round == 0)
                {
                    // Đóng luồng ở thời điểm chưa chạm rương rồi nạp lại đúng file.
                    SceneFlow.LoadMainMenu();
                    yield return () => Find<MainMenuUI>() != null && State == GameState.MainMenu;
                    SaveSystem.SetEditorValidationSavePath(savePath);
                    Check(SaveSystem.Load().pendingChest != null, "Rương chưa chạm vẫn có trên đĩa");
                    Find<MainMenuUI>().Continue();
                }
                else
                {
                    yield return SkipDialogue();
                    yield return () => Find<BossChest>() != null;
                    player.transform.position = Find<BossChest>().transform.position;
                    yield return () => Find<BossChestUI>() != null;
                }
                yield return Delay(0.3f);
                if (round == 0) Capture("boss-chest");
                Click("Nhận");
                yield return () => State == GameState.Merchant && Find<MerchantMap>() != null;
                Check(SaveSystem.Load().pendingChest == null, "Nhận chỉ xác nhận rương đã lưu");
            }

            MoveToMerchantMarker(new Vector2(978, -409));
            FlyMerchant(Vector2.zero, true);
            Click("Về menu");
            yield return () => Find<MainMenuUI>() != null && State == GameState.MainMenu;
            Check(SaveSystem.Load().highestStageCleared == 2, "Tiến độ qua đủ ba màn");
        }

        private static bool AdvanceCombat()
        {
            if (State == GameState.Dialogue)
            {
                GameManager.Instance.SetState(GameState.Playing);
                return false;
            }
            foreach (var enemy in Object.FindObjectsByType<EnemyController>())
                enemy.TakeDamage(int.MaxValue);
            Time.timeScale = 6f;
            return State == GameState.Playing && Find<BossHealth>() != null;
        }

        private static Func<bool> SkipDialogue()
        {
            return () =>
            {
                if (State != GameState.Dialogue) return true;
                GameManager.Instance.SetState(SaveSystem.Load().pendingChest != null
                    ? GameState.ChestApproach : GameState.Playing);
                return false;
            };
        }

        private static void FlyMerchant(Vector2 direction, bool interact)
        {
            Call(Find<MerchantMap>(), "UpdateFlight", direction, interact, 0.1f);
        }

        private static void Call(MonoBehaviour receiver, string method, params object[] args) =>
            receiver.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(receiver, args);

        private static Func<bool> Delay(float seconds)
        {
            double ready = EditorApplication.timeSinceStartup + seconds;
            return () => EditorApplication.timeSinceStartup >= ready;
        }

        private static Vector2 MerchantPosition()
        {
            return (Vector2)typeof(MerchantMap).GetField("position", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(Find<MerchantMap>());
        }

        private static void MoveToMerchantMarker(Vector2 position)
        {
            typeof(MerchantMap).GetField("position", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(Find<MerchantMap>(), position);
        }

        private static void Capture(string name)
        {
            var camera = Camera.main;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || camera == null) return;
            const string folder = "output/validation/item-and-gacha";
            const int width = 1280;
            const int height = 720;
            Directory.CreateDirectory(folder);
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var overlays = Object.FindObjectsByType<Canvas>()
                .Where(canvas => canvas.isRootCanvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                foreach (var overlay in overlays)
                {
                    overlay.renderMode = RenderMode.ScreenSpaceCamera;
                    overlay.worldCamera = camera;
                }
                Canvas.ForceUpdateCanvases();
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                File.WriteAllBytes($"{folder}/{name}.png", image.EncodeToPNG());
            }
            finally
            {
                foreach (var overlay in overlays)
                {
                    overlay.worldCamera = null;
                    overlay.renderMode = RenderMode.ScreenSpaceOverlay;
                }
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(image);
            }
        }

        private static GameState State => GameManager.Instance != null ? GameManager.Instance.CurrentState : GameState.MainMenu;
        private static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();
        private static Button FindButton(string label, bool prefix = false)
        {
            return Object.FindObjectsByType<Button>().FirstOrDefault(candidate =>
            {
                string value = candidate.GetComponentInChildren<Text>()?.text;
                return prefix ? value?.StartsWith(label, StringComparison.Ordinal) == true : value == label;
            });
        }

        private static void Click(string label, bool prefix = false)
        {
            var button = FindButton(label, prefix);
            if (button == null) throw new InvalidOperationException($"Không tìm thấy nút {label}.");
            Click(button);
        }

        private static void Click(Button button)
        {
            Check(button != null && button.interactable, "Nút có thể bấm");
            button.onClick.Invoke();
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            Debug.Log("[Progression Play] " + message);
        }
    }
}
