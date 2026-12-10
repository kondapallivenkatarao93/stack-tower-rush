using System.Collections;
using System.Collections.Generic;
using StackTowerRush.Audio;
using StackTowerRush.Core;
using StackTowerRush.Data;
using StackTowerRush.Effects;
using StackTowerRush.Gameplay;
using TMPro;
using UnityEngine;

namespace StackTowerRush.UI
{
    /// <summary>
    /// Controls all gameplay scene uGUI screens (HUD, Pause, Game Over, Settings, Skins) with smooth unscaled animations.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Core Links")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private ComboManager comboManager;
        [SerializeField] private DifficultyManager difficultyManager;
        [SerializeField] private AudioManager audioManager;

        [Header("Screens")]
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject skinsPanel;

        [Header("HUD Elements")]
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private TextMeshProUGUI bestScoreText;
        [SerializeField] private TextMeshProUGUI gemBalanceText;
        [SerializeField] private TextMeshProUGUI comboBadgeText;
        [SerializeField] private TextMeshProUGUI tierProgressText;
        [SerializeField] private UnityEngine.UI.Image towerProgressFill;
        [SerializeField] private UnityEngine.UI.Button pauseButton;
        [SerializeField] private PopupTextAnimator placementPopup;
        [SerializeField] private PopupTextAnimator milestonePopup;
        [SerializeField] private TextMeshProUGUI tapPromptText;

        [Header("Pause Menu Elements")]
        [SerializeField] private UnityEngine.UI.Button resumeButton;
        [SerializeField] private UnityEngine.UI.Button pauseRestartButton;
        [SerializeField] private UnityEngine.UI.Button pauseHomeButton;
        [SerializeField] private UnityEngine.UI.Button pauseSoundToggleButton;
        [SerializeField] private UnityEngine.UI.Button pauseMusicToggleButton;
        [SerializeField] private TextMeshProUGUI pauseSoundLabel;
        [SerializeField] private TextMeshProUGUI pauseMusicLabel;

        [Header("Game Over Elements")]
        [SerializeField] private TextMeshProUGUI finalScoreText;
        [SerializeField] private TextMeshProUGUI gameOverBestText;
        [SerializeField] private GameObject newBestBadge;
        [SerializeField] private UnityEngine.UI.Button restartButton;
        [SerializeField] private UnityEngine.UI.Button homeButton;
        [SerializeField] private UnityEngine.UI.Button reviveButton;

        [Header("Settings Modal Elements")]
        [SerializeField] private UnityEngine.UI.Button settingsCloseButton;
        [SerializeField] private UnityEngine.UI.Button settingsSoundButton;
        [SerializeField] private UnityEngine.UI.Button settingsMusicButton;
        [SerializeField] private UnityEngine.UI.Button settingsVibrationButton;
        [SerializeField] private TextMeshProUGUI settingsSoundStatus;
        [SerializeField] private TextMeshProUGUI settingsMusicStatus;
        [SerializeField] private TextMeshProUGUI settingsVibrationStatus;

        [Header("Skins Modal Elements")]
        [SerializeField] private UnityEngine.UI.Button skinsCloseButton;
        [SerializeField] private TextMeshProUGUI skinsGemLabel;
        [SerializeField] private Transform skinsContainer;
        [SerializeField] private SkinItemView skinItemPrefab;

        private readonly List<SkinItemView> _spawnedSkinItems = new List<SkinItemView>();
        private readonly Dictionary<GameObject, Coroutine> _panelPopRoutines = new Dictionary<GameObject, Coroutine>();
        private Coroutine _scorePopRoutine;
        private Coroutine _promptPulseRoutine;
        private static readonly Color ToggleOnColor = Color.white;
        private static readonly Color ToggleOffColor = new Color(0.45f, 0.40f, 0.65f, 0.85f);

        private void Awake()
        {
            WireButtons();
        }

        private void OnEnable()
        {
            if (scoreManager != null)
            {
                scoreManager.OnScoreChanged += HandleScoreChanged;
                scoreManager.OnBestScoreChanged += HandleBestScoreChanged;
            }

            if (comboManager != null)
            {
                comboManager.OnComboChanged += HandleComboChanged;
            }

            if (difficultyManager != null)
            {
                difficultyManager.OnDifficultyUpdated += HandleDifficultyUpdated;
            }

            SaveManager.OnSaveUpdated += HandleSaveUpdated;
        }

        private void OnDisable()
        {
            if (scoreManager != null)
            {
                scoreManager.OnScoreChanged -= HandleScoreChanged;
                scoreManager.OnBestScoreChanged -= HandleBestScoreChanged;
            }

            if (comboManager != null)
            {
                comboManager.OnComboChanged -= HandleComboChanged;
            }

            if (difficultyManager != null)
            {
                difficultyManager.OnDifficultyUpdated -= HandleDifficultyUpdated;
            }

            SaveManager.OnSaveUpdated -= HandleSaveUpdated;
        }

        private void WireButtons()
        {
            BindClick(pauseButton, () => gameManager?.PauseGame());
            BindClick(resumeButton, () => gameManager?.ResumeGame());
            BindClick(pauseRestartButton, () => gameManager?.RestartGame());
            BindClick(pauseHomeButton, () => gameManager?.ReturnToMainMenu());
            BindClick(pauseSoundToggleButton, ToggleSound);
            BindClick(pauseMusicToggleButton, ToggleMusic);

            BindClick(restartButton, () => gameManager?.RestartGame());
            BindClick(homeButton, () => gameManager?.ReturnToMainMenu());
            BindClick(reviveButton, () => gameManager?.ReviveRun());

            BindClick(settingsCloseButton, CloseSettings);
            BindClick(settingsSoundButton, ToggleSound);
            BindClick(settingsMusicButton, ToggleMusic);
            BindClick(settingsVibrationButton, ToggleVibration);

            BindClick(skinsCloseButton, CloseSkins);
        }

        private void BindClick(UnityEngine.UI.Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                audioManager?.PlayButtonClick();
                action?.Invoke();
            });
        }

        public void ShowMainMenu()
        {
            SetActivePanel(hudPanel, false);
            SetActivePanel(pausePanel, false);
            SetActivePanel(gameOverPanel, false);
            SetActivePanel(settingsPanel, false);
            SetActivePanel(skinsPanel, false);
        }

        public void ShowGameplayHUD()
        {
            SetActivePanel(hudPanel, true);
            SetActivePanel(pausePanel, false);
            SetActivePanel(gameOverPanel, false);
            SetActivePanel(settingsPanel, false);
            SetActivePanel(skinsPanel, false);

            RefreshAllDisplays();

            if (tapPromptText != null)
            {
                tapPromptText.gameObject.SetActive(scoreManager == null || scoreManager.CurrentScore == 0);
                if (_promptPulseRoutine != null) StopCoroutine(_promptPulseRoutine);
                if (tapPromptText.gameObject.activeSelf)
                {
                    _promptPulseRoutine = StartCoroutine(PulseTapPromptRoutine());
                }
            }
        }

        public void ShowPauseMenu()
        {
            SetActivePanel(pausePanel, true, animatePop: true);
            RefreshPreferenceLabels();
        }

        public void ShowGameOver(int finalScore, int bestScore, bool isNewBest, bool canRevive)
        {
            SetActivePanel(hudPanel, false);
            SetActivePanel(pausePanel, false);
            SetActivePanel(gameOverPanel, true, animatePop: true);

            if (finalScoreText != null) finalScoreText.text = finalScore.ToString("N0");
            if (gameOverBestText != null) gameOverBestText.text = bestScore.ToString("N0");
            if (newBestBadge != null) newBestBadge.SetActive(isNewBest);
            if (reviveButton != null) reviveButton.gameObject.SetActive(canRevive);
        }

        public void OpenSettings()
        {
            SetActivePanel(settingsPanel, true, animatePop: true);
            RefreshPreferenceLabels();
        }

        public void CloseSettings()
        {
            SetActivePanel(settingsPanel, false);
        }

        public void OpenSkins()
        {
            SetActivePanel(skinsPanel, true, animatePop: true);
            RebuildSkinsList();
        }

        public void CloseSkins()
        {
            SetActivePanel(skinsPanel, false);
        }

        public void ShowPlacementPopup(PlacementQuality quality, int comboCount, int pointsAwarded)
        {
            if (placementPopup == null) return;

            if (quality == PlacementQuality.Perfect)
            {
                string text = comboCount >= 2
                    ? $"PERFECT!\nCOMBO x{comboCount}\n+{pointsAwarded}"
                    : $"PERFECT!\n+{pointsAwarded}";
                placementPopup.Play(text, GamePalette.GoldenYellow, comboCount >= 3 ? 1.18f : 1.05f);
            }
            else if (quality == PlacementQuality.Good)
            {
                placementPopup.Play($"GOOD!\n+{pointsAwarded}", GamePalette.CyanBlue, 0.92f);
            }
        }

        public void ShowMilestoneBanner(int layer, int bonusGems)
        {
            if (milestonePopup == null) return;
            milestonePopup.Play($"FLOOR {layer}!\n+{bonusGems} GEMS", GamePalette.LimeGreen, 1.12f);
        }

        public void ShowGemEarnedPopup(int gems)
        {
            if (milestonePopup == null) return;
            milestonePopup.Play($"+{gems} GEMS!", GamePalette.NeonPink, 1.05f);
        }

        private void RefreshAllDisplays()
        {
            SaveData data = SaveManager.Data;
            if (scoreText != null)
            {
                scoreText.text = scoreManager != null ? scoreManager.CurrentScore.ToString() : "0";
            }

            if (bestScoreText != null)
            {
                bestScoreText.text = data.bestScore.ToString("N0");
            }

            if (gemBalanceText != null)
            {
                gemBalanceText.text = data.gemBalance.ToString("N0");
            }

            if (comboBadgeText != null)
            {
                comboBadgeText.gameObject.SetActive(false);
            }

            RefreshTowerProgress(scoreManager != null ? scoreManager.TowerHeight : 0, difficultyManager != null ? difficultyManager.CurrentTierName : "Easy");
            RefreshPreferenceLabels();
        }

        private void HandleScoreChanged(int newScore, int delta)
        {
            if (tapPromptText != null && newScore > 0 && tapPromptText.gameObject.activeSelf)
            {
                tapPromptText.gameObject.SetActive(false);
            }

            if (scoreText != null)
            {
                scoreText.text = newScore.ToString();
                if (scoreText.gameObject.activeInHierarchy)
                {
                    if (_scorePopRoutine != null) StopCoroutine(_scorePopRoutine);
                    _scorePopRoutine = StartCoroutine(PopTransformRoutine(scoreText.rectTransform));
                }
            }

            int layer = scoreManager != null ? scoreManager.TowerHeight : 0;
            string tier = difficultyManager != null ? difficultyManager.CurrentTierName : DifficultyManager.GetTierName(layer);
            RefreshTowerProgress(layer, tier);
        }

        private void HandleBestScoreChanged(int newBest)
        {
            if (bestScoreText != null)
            {
                bestScoreText.text = newBest.ToString("N0");
            }
        }

        private void HandleComboChanged(int combo, int bonus)
        {
            if (comboBadgeText == null) return;
            if (combo >= 2)
            {
                comboBadgeText.gameObject.SetActive(true);
                comboBadgeText.text = $"COMBO x{combo}";
                comboBadgeText.color = combo >= 4 ? GamePalette.NeonPink : GamePalette.GoldenYellow;
            }
            else if (combo == 1)
            {
                comboBadgeText.gameObject.SetActive(true);
                comboBadgeText.text = "PERFECT!";
                comboBadgeText.color = GamePalette.CyanBlue;
            }
            else
            {
                comboBadgeText.gameObject.SetActive(false);
            }
        }

        private void HandleDifficultyUpdated(string tierName, float normalized)
        {
            int layer = scoreManager != null ? scoreManager.TowerHeight : 0;
            RefreshTowerProgress(layer, tierName);
        }

        private void HandleSaveUpdated(SaveData data)
        {
            if (gemBalanceText != null) gemBalanceText.text = data.gemBalance.ToString("N0");
            if (bestScoreText != null) bestScoreText.text = data.bestScore.ToString("N0");
            if (skinsGemLabel != null) skinsGemLabel.text = data.gemBalance.ToString("N0");
            RefreshPreferenceLabels();
        }

        private void RefreshTowerProgress(int layer, string tierName)
        {
            int interval = gameManager != null && gameManager.Settings != null
                ? Mathf.Max(1, gameManager.Settings.milestoneLayerInterval)
                : 10;

            int progressStep = layer % interval;
            float fill = layer > 0 && progressStep == 0 ? 1f : (progressStep / (float)interval);

            if (towerProgressFill != null)
            {
                towerProgressFill.fillAmount = fill;
            }

            if (tierProgressText != null)
            {
                tierProgressText.text = $"FL {layer}  •  {tierName.ToUpperInvariant()}";
            }
        }

        private void ToggleSound()
        {
            SaveData d = SaveManager.Data;
            SaveManager.SetAudioPreferences(!d.soundEnabled, d.musicEnabled, d.vibrationEnabled);
            gameManager?.ApplyAudioPreferences();
            RefreshPreferenceLabels();
        }

        private void ToggleMusic()
        {
            SaveData d = SaveManager.Data;
            SaveManager.SetAudioPreferences(d.soundEnabled, !d.musicEnabled, d.vibrationEnabled);
            gameManager?.ApplyAudioPreferences();
            RefreshPreferenceLabels();
        }

        private void ToggleVibration()
        {
            SaveData d = SaveManager.Data;
            SaveManager.SetAudioPreferences(d.soundEnabled, d.musicEnabled, !d.vibrationEnabled);
            RefreshPreferenceLabels();
        }

        private void RefreshPreferenceLabels()
        {
            SaveData d = SaveManager.Data;
            if (pauseSoundLabel != null) pauseSoundLabel.text = d.soundEnabled ? "SOUND: ON" : "SOUND: OFF";
            if (pauseMusicLabel != null) pauseMusicLabel.text = d.musicEnabled ? "MUSIC: ON" : "MUSIC: OFF";
            if (settingsSoundStatus != null) settingsSoundStatus.text = d.soundEnabled ? "ON" : "OFF";
            if (settingsMusicStatus != null) settingsMusicStatus.text = d.musicEnabled ? "ON" : "OFF";
            if (settingsVibrationStatus != null) settingsVibrationStatus.text = d.vibrationEnabled ? "ON" : "OFF";

            ApplyToggleTint(pauseSoundToggleButton, d.soundEnabled);
            ApplyToggleTint(pauseMusicToggleButton, d.musicEnabled);
            ApplyToggleTint(settingsSoundButton, d.soundEnabled);
            ApplyToggleTint(settingsMusicButton, d.musicEnabled);
            ApplyToggleTint(settingsVibrationButton, d.vibrationEnabled);
        }

        private static void ApplyToggleTint(UnityEngine.UI.Button btn, bool isOn)
        {
            if (btn != null && btn.targetGraphic != null)
            {
                btn.targetGraphic.color = isOn ? ToggleOnColor : ToggleOffColor;
            }
        }

        private void RebuildSkinsList()
        {
            if (skinsContainer == null || skinItemPrefab == null || gameManager == null || gameManager.Settings == null)
            {
                return;
            }

            SkinDefinition[] skins = gameManager.Settings.skins;
            if (skins == null) return;

            while (_spawnedSkinItems.Count < skins.Length)
            {
                SkinItemView item = Instantiate(skinItemPrefab, skinsContainer);
                _spawnedSkinItems.Add(item);
            }

            SaveData data = SaveManager.Data;
            if (skinsGemLabel != null) skinsGemLabel.text = data.gemBalance.ToString("N0");

            for (int i = 0; i < _spawnedSkinItems.Count; i++)
            {
                bool active = i < skins.Length && skins[i] != null;
                _spawnedSkinItems[i].gameObject.SetActive(active);
                if (!active) continue;

                SkinDefinition skin = skins[i];
                bool unlocked = SaveManager.IsSkinUnlocked(skin.id);
                bool selected = data.selectedSkinId == skin.id;
                _spawnedSkinItems[i].Bind(skin, unlocked, selected, data.gemBalance, HandleSkinClicked);
            }
        }

        private void HandleSkinClicked(SkinDefinition skin)
        {
            audioManager?.PlayButtonClick();
            if (SaveManager.IsSkinUnlocked(skin.id))
            {
                SaveManager.SelectSkin(skin.id);
                gameManager?.ApplySkin(skin.id);
            }
            else if (SaveManager.TryUnlockSkin(skin))
            {
                audioManager?.PlayGemCollect();
                gameManager?.ApplySkin(skin.id);
            }

            RebuildSkinsList();
        }

        private void SetActivePanel(GameObject panel, bool active, bool animatePop = false)
        {
            if (panel == null) return;
            if (_panelPopRoutines.TryGetValue(panel, out Coroutine prev) && prev != null)
            {
                StopCoroutine(prev);
                _panelPopRoutines.Remove(panel);
            }

            if (!active)
            {
                if (panel.transform.childCount > 0)
                {
                    panel.transform.GetChild(0).localScale = Vector3.one;
                }
                panel.SetActive(false);
                return;
            }

            panel.SetActive(true);
            if (animatePop && panel.activeInHierarchy)
            {
                _panelPopRoutines[panel] = StartCoroutine(PopPanelRoutine(panel));
            }
        }

        private static IEnumerator PopPanelRoutine(GameObject panel)
        {
            CanvasGroup cg = panel.GetComponent<CanvasGroup>();
            Transform card = panel.transform.childCount > 0 ? panel.transform.GetChild(0) : panel.transform;
            if (cg != null) cg.alpha = 0f;
            panel.transform.localScale = Vector3.one;
            card.localScale = Vector3.one * 0.88f;

            yield return Ease.Tween(
                0.22f,
                p =>
                {
                    if (cg != null) cg.alpha = Mathf.Clamp01(p * 1.4f);
                    card.localScale = Vector3.LerpUnclamped(Vector3.one * 0.88f, Vector3.one, p);
                },
                Ease.OutBack,
                unscaled: true);

            if (cg != null) cg.alpha = 1f;
            card.localScale = Vector3.one;
        }

        private static IEnumerator PopTransformRoutine(RectTransform target)
        {
            if (target == null) yield break;
            yield return Ease.Tween(
                0.14f,
                p => target.localScale = Vector3.one * Mathf.Lerp(1.22f, 1.0f, p),
                Ease.OutCubic,
                unscaled: true);
            target.localScale = Vector3.one;
        }

        private IEnumerator PulseTapPromptRoutine()
        {
            while (tapPromptText != null && tapPromptText.gameObject.activeInHierarchy)
            {
                float alpha = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3.8f);
                Color c = tapPromptText.color;
                c.a = alpha;
                tapPromptText.color = c;
                yield return null;
            }
        }
    }
}
