using System;
using System.IO;
using Houkimajo.Progression;
using Houkimajo.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Houkimajo.EditorTools
{
    public static class ProgressionSceneBuilder
    {
        private const string GameplayPath = "Assets/_Game/Scenes/Stage01.unity";
        private const string ArtPath = "Assets/_Game/Art/Sprites/Equipment";
        private const string PrefabPath = "Assets/_Game/Prefabs/Progression";
        private const string CatalogPath = "Assets/_Game/Data/Progression/Resources/ProgressionCatalog.asset";

        [MenuItem("Houkimajo/Apply Progression Assets and Scene References")]
        public static void Apply()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            ApplyArt();
            ApplyScene(StageBootstrapper.MainMenuPath, ApplyMainMenu);
            ApplyScene(GameplayPath, HpPotionShopBuilder.ApplyToCurrentScene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Progression] Đã gắn art vật phẩm, nút thương nhân và thanh bình HP.");
        }

        private static void ApplyScene(string path, Action apply)
        {
            var previousActive = SceneManager.GetActiveScene();
            var scene = SceneManager.GetSceneByPath(path);
            bool openedHere = !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                apply();
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (previousActive.IsValid()) SceneManager.SetActiveScene(previousActive);
                if (openedHere) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void ApplyMainMenu()
        {
            var scene = SceneManager.GetActiveScene();
            MainMenuUI menu = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                menu = root.GetComponentInChildren<MainMenuUI>();
                if (menu != null) break;
            }
            if (menu == null) throw new InvalidOperationException("Thiếu MainMenuUI trong MainMenu.");

            var data = new SerializedObject(menu);
            var property = data.FindProperty("merchantButton");
            if (property.objectReferenceValue != null) return;
            var newGame = (Button)data.FindProperty("newGameButton").objectReferenceValue;
            var progress = (Text)data.FindProperty("progressText").objectReferenceValue;
            property.objectReferenceValue = StageBootstrapper.CreateButton(newGame.transform.parent, "MerchantButton",
                "Thương nhân", new Vector2(0f, -210f), out _);
            progress.rectTransform.anchoredPosition = new Vector2(0f, -320f);
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ApplyArt()
        {
            foreach (string file in Directory.GetFiles(ArtPath, "*.png", SearchOption.AllDirectories))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(file.Replace('\\', '/'));
                if (importer == null || (importer.textureType == TextureImporterType.Sprite && importer.alphaIsTransparency))
                    continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            if (!AssetDatabase.IsValidFolder(PrefabPath))
                AssetDatabase.CreateFolder("Assets/_Game/Prefabs", "Progression");

            var catalog = AssetDatabase.LoadAssetAtPath<ProgressionCatalogSO>(CatalogPath);
            if (catalog == null) throw new InvalidOperationException("Thiếu ProgressionCatalog.");
            foreach (var item in catalog.Items)
            {
                var asset = new SerializedObject(item);
                var icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtPath}/{item.Id}.png");
                if (icon == null) throw new InvalidOperationException($"Thiếu icon {item.Id}.");
                asset.FindProperty("icon").objectReferenceValue = icon;
                if (item.Slot == EquipmentSlot.Pet || item.Slot == EquipmentSlot.Crystal)
                    asset.FindProperty("visualPrefab").objectReferenceValue = CreateVisual(item, icon);
                asset.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static GameObject CreateVisual(EquipmentSO item, Sprite icon)
        {
            string path = $"{PrefabPath}/{item.Id}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var root = new GameObject(item.Id);
            try
            {
                if (item.Slot == EquipmentSlot.Pet)
                {
                    AddLayer(root.transform, "Tinh linh", icon, 0.48f);
                }
                else
                {
                    string rarity = item.Rarity.ToString().ToLowerInvariant();
                    AddRing(root.transform, rarity == "sr" ? "crystal_sr_outer" : $"crystal_{rarity}");
                    if (rarity == "sr") AddRing(root.transform, "crystal_sr_inner");
                }
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void AddRing(Transform parent, string name)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtPath}/CrystalRings/{name}.png");
            AddLayer(parent, name, sprite, 1.8f);
        }

        private static void AddLayer(Transform parent, string name, Sprite sprite, float width)
        {
            if (sprite == null) throw new InvalidOperationException($"Thiếu sprite {name}.");
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.sprite = sprite;
            renderer.transform.localScale = Vector3.one * (width / sprite.bounds.size.x);
        }
    }
}
