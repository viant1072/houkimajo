using System;
using System.IO;
using Houkimajo.Progression;
using UnityEngine;

namespace Houkimajo.Systems
{
    /// <summary>
    /// Đọc/ghi SaveData dạng JSON trong Application.persistentDataPath. Static vì chỉ có
    /// 1 slot save và cần dùng được ở cả menu lẫn màn chơi.
    /// </summary>
    public static class SaveSystem
    {
        public const int CurrentVersion = 4;
        private const string FileName = "save.json";

        private static SaveData cached;
        private static bool updating;

#if UNITY_EDITOR
        private static string editorValidationSavePath;
        private static string FilePath => editorValidationSavePath ?? Path.Combine(Application.persistentDataPath, FileName);

        /// <summary>Dùng file riêng cho kiểm tra Editor; truyền null để trả về file của người chơi.</summary>
        public static void SetEditorValidationSavePath(string path)
        {
            editorValidationSavePath = path;
            ResetCache();
        }
#else
        private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);
#endif

        public static bool HasSave => File.Exists(FilePath);

        /// <summary>Đọc save (cache trong bộ nhớ). Không có file / file hỏng thì trả save mới.</summary>
        public static SaveData Load()
        {
            if (cached != null) return cached;

            var catalog = ProgressionService.Catalog;
            if (!HasSave) return cached = ProgressionSaveMigration.Create(catalog);

            try
            {
                var json = File.ReadAllText(FilePath);
                var loaded = JsonUtility.FromJson<SaveData>(json);
                if (loaded == null) return cached = ProgressionSaveMigration.Create(catalog);
                if (loaded.version < CurrentVersion)
                {
                    // Nếu ghi lỗi, lần đọc kế tiếp thử migrate lại từ cùng file gốc.
                    ProgressionSaveMigration.Migrate(json, loaded, catalog);
                    Save(loaded);
                    return loaded;
                }

                ProgressionSaveMigration.Normalize(loaded, catalog);
                return cached = loaded;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Save] Không đọc được save, dùng dữ liệu mới: {exception.Message}");
                return cached = ProgressionSaveMigration.Create(catalog);
            }
        }

        public static bool Save(SaveData data)
        {
            if (data == null || data.version != CurrentVersion) return false;
            try
            {
                string temporaryPath = FilePath + ".tmp";
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(temporaryPath, JsonUtility.ToJson(data, true));
                if (File.Exists(FilePath)) File.Replace(temporaryPath, FilePath, null);
                else File.Move(temporaryPath, FilePath);
                cached = data;
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Save] Không ghi được save: {exception.Message}");
                return false;
            }
        }

        /// <summary>Thay đổi bản sao, rồi chỉ công bố sau khi thay file thành công.</summary>
        public static bool TryUpdate(Action<SaveData> update)
        {
            if (updating || update == null) return false;
            updating = true;
            try
            {
                var original = Load();
                if (original.version != CurrentVersion) return false;
                var candidate = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(original));
                if (string.IsNullOrEmpty(candidate.pendingChest?.stageId)) candidate.pendingChest = null;
                update(candidate);
                return Save(candidate);
            }
            finally
            {
                updating = false;
            }
        }

        /// <summary>Xoá save (Chơi mới).</summary>
        public static void Delete()
        {
            cached = null;
            try
            {
                if (HasSave) File.Delete(FilePath);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Save] Không xoá được save: {exception.Message}");
            }
        }

        // Tắt Domain Reload thì cache còn giữ dữ liệu lần Play trước -> đọc lại từ file.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            cached = null;
            updating = false;
        }
    }
}
