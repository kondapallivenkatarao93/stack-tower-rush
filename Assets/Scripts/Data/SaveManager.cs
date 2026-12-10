using System;
using System.IO;
using UnityEngine;

namespace StackTowerRush.Data
{
    /// <summary>
    /// Storage backend abstraction so SaveManager works cleanly in runtime and EditMode tests.
    /// </summary>
    public interface ISaveStorage
    {
        string ReadText();
        void WriteText(string content);
    }

    /// <summary>
    /// Persists local JSON save data to Application.persistentDataPath.
    /// </summary>
    public sealed class FileSaveStorage : ISaveStorage
    {
        private readonly string _filePath;

        public FileSaveStorage(string fileName = "stack_tower_rush_save.json")
        {
            _filePath = Path.Combine(Application.persistentDataPath, fileName);
        }

        public string ReadText()
        {
            return File.Exists(_filePath) ? File.ReadAllText(_filePath) : null;
        }

        public void WriteText(string content)
        {
            string dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllText(_filePath, content);
        }
    }

    /// <summary>
    /// Centralized local save data manager for scores, gems, skins, and audio/haptic preferences.
    /// </summary>
    public static class SaveManager
    {
        private static ISaveStorage _storage;
        private static SaveData _cached;

        public static event Action<SaveData> OnSaveUpdated;

        public static SaveData Data
        {
            get
            {
                if (_cached == null)
                {
                    Load();
                }

                return _cached;
            }
        }

        public static void SetStorage(ISaveStorage storage)
        {
            _storage = storage;
            _cached = null;
        }

        public static SaveData Load()
        {
            if (_storage == null)
            {
                _storage = new FileSaveStorage();
            }

            try
            {
                string json = _storage.ReadText();
                if (!string.IsNullOrEmpty(json))
                {
                    _cached = JsonUtility.FromJson<SaveData>(json);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Failed to load save data, resetting to defaults: {ex.Message}");
                _cached = null;
            }

            if (_cached == null)
            {
                _cached = new SaveData();
            }

            _cached.EnsureDefaults();
            return _cached;
        }

        public static void Save()
        {
            if (_storage == null)
            {
                _storage = new FileSaveStorage();
            }

            if (_cached == null)
            {
                _cached = new SaveData();
            }

            _cached.EnsureDefaults();
            try
            {
                string json = JsonUtility.ToJson(_cached, true);
                _storage.WriteText(json);
                OnSaveUpdated?.Invoke(_cached);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Failed to save data: {ex.Message}");
            }
        }

        public static bool TryUpdateBestScore(int score)
        {
            SaveData data = Data;
            if (score <= data.bestScore)
            {
                return false;
            }

            data.bestScore = score;
            Save();
            return true;
        }

        public static void AddGems(int amount)
        {
            if (amount <= 0) return;
            Data.gemBalance += amount;
            Save();
        }

        public static bool IsSkinUnlocked(string skinId)
        {
            return Data.unlockedSkins.Contains(skinId);
        }

        public static bool TryUnlockSkin(SkinDefinition skin)
        {
            if (skin == null || string.IsNullOrEmpty(skin.id)) return false;
            SaveData data = Data;
            if (data.unlockedSkins.Contains(skin.id))
            {
                data.selectedSkinId = skin.id;
                Save();
                return true;
            }

            if (data.gemBalance < skin.gemCost)
            {
                return false;
            }

            data.gemBalance -= skin.gemCost;
            data.unlockedSkins.Add(skin.id);
            data.selectedSkinId = skin.id;
            Save();
            return true;
        }

        public static bool SelectSkin(string skinId)
        {
            if (!IsSkinUnlocked(skinId)) return false;
            Data.selectedSkinId = skinId;
            Save();
            return true;
        }

        public static void SetAudioPreferences(bool soundEnabled, bool musicEnabled, bool vibrationEnabled)
        {
            SaveData data = Data;
            data.soundEnabled = soundEnabled;
            data.musicEnabled = musicEnabled;
            data.vibrationEnabled = vibrationEnabled;
            Save();
        }
    }
}
