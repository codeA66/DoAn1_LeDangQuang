using LuHanh.Core;

namespace LuHanh.Level
{
    /// <summary>Luu man xa nhat da mo trong ho so dang choi.</summary>
    public static class LevelProgress
    {
        /// <summary>Chi so man xa nhat da mo (0 = man dau).</summary>
        public static int Unlocked => SaveGame.Data.unlockedLevel;

        public static void Unlock(int index)
        {
            if (index <= Unlocked) return;
            SaveGame.Data.unlockedLevel = index;
            SaveGame.Save();
        }
    }
}
