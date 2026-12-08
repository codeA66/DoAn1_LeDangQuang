using System;
using System.IO;
using UnityEngine;

namespace LuHanh.Core
{
    /// <summary>Cap da mua cua mot nang cap (luu theo id, khong theo vi tri trong danh sach).</summary>
    [Serializable]
    public class UpgradeEntry
    {
        public string id;
        public int level;
    }

    /// <summary>Du lieu luu giua cac lan choi: checkpoint cuoi va ky nang da mo.</summary>
    [Serializable]
    public class SaveData
    {
        [Tooltip("Ten scene co checkpoint ngoi gan nhat (rong = chua ngoi lan nao).")]
        public string checkpointScene;
        public Vector2 checkpointPosition;
        [Tooltip("Ky nang da mo (ten trong enum Skill). Them ky nang moi khong can them truong.")]
        public System.Collections.Generic.List<string> unlockedSkills = new();
        [Tooltip("Cu - chi doc de chuyen file luu cu sang unlockedSkills.")]
        public bool wallCling;
        [Tooltip("Cu - chi doc de chuyen file luu cu sang unlockedSkills.")]
        public bool orbShot;

        [Tooltip("Cap nang cap da mua o tho ren (id trong UpgradeDefinition).")]
        public System.Collections.Generic.List<UpgradeEntry> upgrades = new();

        [Tooltip("So Shards dang co.")]
        public int shards;
        [Tooltip("Shards roi lai cho chet (kieu Hollow Knight). 0 = khong co tui nao.")]
        public int lostShards;
        public string lostScene;
        public Vector2 lostPosition;
        [Tooltip("Quai da roi Shards (scene/ten/vi tri dat): hoi sinh roi giet lai khong roi nua, chong cay tien.")]
        public System.Collections.Generic.List<string> lootedEnemies = new();

        public System.Collections.Generic.List<string> openedSecretPassages = new();
        public System.Collections.Generic.List<string> claimedShardCaches = new();
        public System.Collections.Generic.List<string> openedShortcuts = new();
        public bool shadowUnlocked;
        public int unlockedLevel;
        public int slotVersion;
    }

    /// <summary>
    /// Ghi tien do vao ho so dang choi. O 1 giu duong dan save.json cua ban cu.
    /// </summary>
    public static class SaveGame
    {
        public const int SlotCount = 4;
        public enum SlotState { Empty, Ready, Unreadable }

        static SaveData data;
        static bool readFailed;
        public static int ActiveSlot { get; private set; } = 1;
        static string Root => Application.persistentDataPath;

        static string FilePath(int slot) => Path.Combine(Root, slot == 1 ? "save.json" : $"save-{slot}.json");

        public static SaveData Data
        {
            get
            {
                if (data == null)
                {
                    readFailed = ReadSlot(ActiveSlot, out data) == SlotState.Unreadable;
                    data ??= new SaveData();
                }
                return data;
            }
        }

        public static bool HasCheckpointIn(string sceneName) =>
            !string.IsNullOrEmpty(Data.checkpointScene) && Data.checkpointScene == sceneName;

        public static bool Save()
        {
            var current = Data;
            return !readFailed && WriteSlot(ActiveSlot, current);
        }

        public static SlotState ReadSlot(int slot, out SaveData profile)
        {
            ValidateSlot(slot);
            profile = null;
            try
            {
                string json = File.ReadAllText(FilePath(slot));
                profile = JsonUtility.FromJson<SaveData>(json);
                if (profile == null) return SlotState.Unreadable;
                if (slot == 1 && profile.slotVersion == 0)
                    ImportLegacyProgress(profile);
                return SlotState.Ready;
            }
            catch (FileNotFoundException) { return ReadMissingSlot(slot, out profile); }
            catch (DirectoryNotFoundException) { return ReadMissingSlot(slot, out profile); }
            catch (Exception e)
            {
                Debug.LogWarning($"Khong doc duoc o luu {slot}: {e.Message}");
                return SlotState.Unreadable;
            }
        }

        static SlotState ReadMissingSlot(int slot, out SaveData profile)
        {
            profile = null;
            if (slot != 1) return SlotState.Empty;
            var legacy = new SaveData();
            ImportLegacyProgress(legacy);
            if (!legacy.shadowUnlocked && legacy.unlockedLevel == 0) return SlotState.Empty;
            profile = legacy;
            return SlotState.Ready;
        }

        static void ImportLegacyProgress(SaveData profile)
        {
            profile.shadowUnlocked = PlayerPrefs.GetInt("LuHanh.ShadowUnlocked", 0) == 1;
            profile.unlockedLevel = PlayerPrefs.GetInt("LuHanh.UnlockedLevel", 0);
        }

        /// <summary>Mo ho so tu dia. Tao ho so rong tren dia truoc khi vao man moi.</summary>
        public static bool TryOpenSlot(int slot, SlotState expectedState)
        {
            var state = ReadSlot(slot, out var profile);
            if (state != expectedState || state == SlotState.Unreadable) return false;
            profile ??= new SaveData();
            if ((state == SlotState.Empty || profile.slotVersion == 0) && !WriteSlot(slot, profile, state == SlotState.Empty))
                return false;
            ActiveSlot = slot;
            data = profile;
            readFailed = false;
            return true;
        }

        static bool WriteSlot(int slot, SaveData profile, bool createOnly = false)
        {
            string path = FilePath(slot);
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(Root);
                profile.slotVersion = 1;
                File.WriteAllText(temporary, JsonUtility.ToJson(profile, true));
                if (!createOnly && File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Khong ghi duoc o luu {slot}: {e.Message}");
                return false;
            }
            finally
            {
                if (File.Exists(temporary))
                {
                    try { File.Delete(temporary); }
                    catch (IOException e) { Debug.LogWarning(e.Message); }
                    catch (UnauthorizedAccessException e) { Debug.LogWarning(e.Message); }
                }
            }
        }

        static void ValidateSlot(int slot)
        {
            if (slot < 1 || slot > SlotCount) throw new ArgumentOutOfRangeException(nameof(slot));
        }

        /// <summary>Xoa tien do cua rieng o dang choi.</summary>
        public static void Delete()
        {
            File.Delete(FilePath(ActiveSlot));
            data = new SaveData();
            // Giu mot ho so moi neu o 1 co PlayerPrefs doi cu, de tien do cu khong xuat hien lai.
            if (ReadMissingSlot(ActiveSlot, out _) == SlotState.Ready)
                WriteSlot(ActiveSlot, data, true);
            readFailed = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            ActiveSlot = 1;
            data = null;
            readFailed = false;
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("LuHanh/Save/Xoa file luu (choi lai tu dau)")]
        static void DeleteMenu()
        {
            Delete();
            Debug.Log("Da xoa tien do cua o " + ActiveSlot);
        }
#endif
    }
}
