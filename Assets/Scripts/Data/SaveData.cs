using System;
using System.Collections.Generic;

namespace StackTowerRush.Data
{
    /// <summary>
    /// Serializable local player progress and settings payload.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int bestScore = 0;
        public int gemBalance = 0;
        public string selectedSkinId = "neon";
        public List<string> unlockedSkins = new List<string> { "neon" };
        public bool soundEnabled = true;
        public bool musicEnabled = true;
        public bool vibrationEnabled = true;

        public void EnsureDefaults()
        {
            if (string.IsNullOrEmpty(selectedSkinId))
            {
                selectedSkinId = "neon";
            }

            if (unlockedSkins == null)
            {
                unlockedSkins = new List<string>();
            }

            if (!unlockedSkins.Contains("neon"))
            {
                unlockedSkins.Add("neon");
            }

            if (!unlockedSkins.Contains(selectedSkinId))
            {
                selectedSkinId = "neon";
            }

            if (bestScore < 0) bestScore = 0;
            if (gemBalance < 0) gemBalance = 0;
        }
    }
}
