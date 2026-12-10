using System;
using StackTowerRush.Data;
using UnityEngine;

namespace StackTowerRush.Gameplay
{
    /// <summary>
    /// Tracks current run score, best score, placement grading rewards, and tower height.
    /// </summary>
    public class ScoreManager : MonoBehaviour
    {
        [SerializeField] private GameSettings settings;

        public int CurrentScore { get; private set; }
        public int BestScore { get; private set; }
        public int TowerHeight { get; private set; }

        public event Action<int, int> OnScoreChanged; // currentScore, delta
        public event Action<int> OnBestScoreChanged;

        private void Awake()
        {
            RefreshBestScore();
        }

        public void ResetScore()
        {
            CurrentScore = 0;
            TowerHeight = 0;
            RefreshBestScore();
            OnScoreChanged?.Invoke(0, 0);
        }

        public void RefreshBestScore()
        {
            BestScore = SaveManager.Data.bestScore;
            OnBestScoreChanged?.Invoke(BestScore);
        }

        public int AddPlacementScore(PlacementQuality quality, int comboBonus, int layerIndex)
        {
            TowerHeight = layerIndex;
            int basePoints = GetBasePoints(quality);
            int total = basePoints + Mathf.Max(0, comboBonus);
            CurrentScore += total;

            if (CurrentScore > BestScore)
            {
                BestScore = CurrentScore;
                SaveManager.TryUpdateBestScore(BestScore);
                OnBestScoreChanged?.Invoke(BestScore);
            }

            OnScoreChanged?.Invoke(CurrentScore, total);
            return total;
        }

        public int GetBasePoints(PlacementQuality quality)
        {
            int normal = settings != null ? settings.normalPlacementScore : 1;
            int good = settings != null ? settings.goodPlacementScore : 2;
            int perfect = settings != null ? settings.perfectPlacementScore : 5;

            switch (quality)
            {
                case PlacementQuality.Perfect: return perfect;
                case PlacementQuality.Good: return good;
                case PlacementQuality.Normal: return normal;
                default: return 0;
            }
        }
    }
}
