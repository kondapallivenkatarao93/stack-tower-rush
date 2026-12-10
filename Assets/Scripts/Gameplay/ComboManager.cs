using System;
using StackTowerRush.Data;
using UnityEngine;

namespace StackTowerRush.Gameplay
{
    /// <summary>
    /// Tracks consecutive perfect placements and calculates escalating combo bonus rewards.
    /// </summary>
    public class ComboManager : MonoBehaviour
    {
        [SerializeField] private GameSettings settings;

        public int CurrentCombo { get; private set; }

        public event Action<int, int> OnComboChanged; // comboCount, bonusPoints

        public void ResetCombo()
        {
            if (CurrentCombo == 0) return;
            CurrentCombo = 0;
            OnComboChanged?.Invoke(0, 0);
        }

        public int IncrementCombo()
        {
            CurrentCombo++;
            int bonus = GetBonusPoints(CurrentCombo);
            OnComboChanged?.Invoke(CurrentCombo, bonus);
            return CurrentCombo;
        }

        /// <summary>
        /// Combo x2 = +10, x3 = +15, x4 = +20, x5 = +25 (scales via configurable step).
        /// </summary>
        public int GetBonusPoints(int comboCount)
        {
            if (comboCount < 2) return 0;
            int step = settings != null ? settings.comboBonusStep : 5;
            int maxMult = settings != null ? settings.maxComboBonusMultiplier : 6;
            int effectiveCombo = Mathf.Min(comboCount, maxMult);
            return effectiveCombo * step;
        }
    }
}
