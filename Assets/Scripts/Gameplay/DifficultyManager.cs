using System;
using StackTowerRush.Data;
using UnityEngine;

namespace StackTowerRush.Gameplay
{
    /// <summary>
    /// Computes smooth, curve-driven block speed and difficulty tiers as tower height rises.
    /// </summary>
    public class DifficultyManager : MonoBehaviour
    {
        [SerializeField] private GameSettings settings;

        public int CurrentLayer { get; private set; }
        public float CurrentSpeed { get; private set; }
        public float VisualIntensity01 { get; private set; }
        public string CurrentTierName { get; private set; } = "Easy";

        public event Action<string, float> OnDifficultyUpdated;

        public void ResetDifficulty()
        {
            CurrentLayer = 0;
            UpdateForLayer(1);
        }

        public void UpdateForLayer(int layerIndex)
        {
            CurrentLayer = Mathf.Max(1, layerIndex);
            CurrentSpeed = GetSpeedForLayer(CurrentLayer);
            VisualIntensity01 = GetDifficultyNormalized(CurrentLayer);
            CurrentTierName = GetTierName(CurrentLayer);
            OnDifficultyUpdated?.Invoke(CurrentTierName, VisualIntensity01);
        }

        public float GetSpeedForLayer(int layerIndex)
        {
            if (settings == null)
            {
                return 2.65f + Mathf.Min(layerIndex * 0.1f, 4.5f);
            }

            float t = GetDifficultyNormalized(layerIndex);
            return Mathf.Lerp(settings.baseMoveSpeed, settings.maxMoveSpeed, t);
        }

        public float GetDifficultyNormalized(int layerIndex)
        {
            if (settings == null || settings.difficultyCurve == null)
            {
                return Mathf.Clamp01(layerIndex / 50f);
            }

            return Mathf.Clamp01(settings.difficultyCurve.Evaluate(layerIndex));
        }

        public static string GetTierName(int layerIndex)
        {
            if (layerIndex <= 5) return "Easy";
            if (layerIndex <= 10) return "Normal";
            if (layerIndex <= 20) return "Fast";
            if (layerIndex <= 30) return "Very Fast";
            return "Extreme";
        }
    }
}
