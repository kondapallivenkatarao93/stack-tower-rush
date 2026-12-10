using System;
using System.Collections;
using StackTowerRush.Audio;
using StackTowerRush.Camera;
using StackTowerRush.Data;
using StackTowerRush.Effects;
using StackTowerRush.Gameplay;
using StackTowerRush.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StackTowerRush.Core
{
    /// <summary>
    /// Coordinates Stack Tower Rush game lifecycle, state transitions, and subsystem orchestration.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Configuration")]
        [SerializeField] private GameSettings settings;
        [SerializeField] private bool startPlayingOnAwake = true;
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        [Header("Subsystems")]
        [SerializeField] private GameStateController stateController;
        [SerializeField] private InputController inputController;
        [SerializeField] private TowerManager towerManager;
        [SerializeField] private BlockDropController dropController;
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private ComboManager comboManager;
        [SerializeField] private DifficultyManager difficultyManager;
        [SerializeField] private CameraFollow cameraFollow;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private VFXManager vfxManager;
        [SerializeField] private UIManager uiManager;

        private Coroutine _slowMoRoutine;
        private bool _reviveUsedThisRun;

        public GameSettings Settings => settings;
        public GameStateController StateController => stateController;
        public ScoreManager ScoreManager => scoreManager;
        public ComboManager ComboManager => comboManager;
        public DifficultyManager DifficultyManager => difficultyManager;
        public bool CanRevive => !_reviveUsedThisRun;

        public event Action OnRunStarted;
        public event Action<int, bool> OnRunEnded;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Application.targetFrameRate = 60;
            SaveManager.Load();
        }

        private void OnEnable()
        {
            if (stateController != null)
            {
                stateController.OnStateChanged += HandleStateChanged;
            }

            if (towerManager != null)
            {
                towerManager.OnBlockResolved += HandleBlockResolved;
                towerManager.OnTowerMissed += HandleTowerMissed;
                towerManager.OnCollectiblePickedUp += HandleCollectiblePickedUp;
            }
        }

        private void OnDisable()
        {
            if (stateController != null)
            {
                stateController.OnStateChanged -= HandleStateChanged;
            }

            if (towerManager != null)
            {
                towerManager.OnBlockResolved -= HandleBlockResolved;
                towerManager.OnTowerMissed -= HandleTowerMissed;
                towerManager.OnCollectiblePickedUp -= HandleCollectiblePickedUp;
            }
        }

        private void Start()
        {
            if (settings == null)
            {
                settings = Resources.Load<GameSettings>("GameSettings");
            }

            ApplyAudioPreferences();
            if (towerManager != null && settings != null)
            {
                towerManager.ApplySkin(settings.GetSkin(SaveManager.Data.selectedSkinId));
            }

            if (startPlayingOnAwake)
            {
                StartNewGame();
            }
            else
            {
                stateController?.ForceSetState(GameState.MainMenu);
                audioManager?.PlayMenuMusic();
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void StartNewGame()
        {
            StopSlowMotion();
            Time.timeScale = 1f;
            _reviveUsedThisRun = false;

            scoreManager?.ResetScore();
            comboManager?.ResetCombo();
            difficultyManager?.ResetDifficulty();
            vfxManager?.ClearActiveEffects();
            dropController?.ResetForNewLayer();
            towerManager?.ResetTower();
            cameraFollow?.ResetCamera();

            stateController.ForceSetState(GameState.Playing);
            if (inputController != null)
            {
                inputController.InputEnabled = true;
            }

            towerManager?.SpawnNextMovingBlock();
            audioManager?.PlayGameplayMusic();
            uiManager?.ShowGameplayHUD();
            OnRunStarted?.Invoke();
        }

        public void RestartGame()
        {
            StartNewGame();
        }

        public void PauseGame()
        {
            if (stateController == null) return;
            if (stateController.CurrentState != GameState.Playing) return;

            if (stateController.TryTransition(GameState.Paused))
            {
                Time.timeScale = 0f;
                if (inputController != null) inputController.InputEnabled = false;
                uiManager?.ShowPauseMenu();
            }
        }

        public void ResumeGame()
        {
            if (stateController == null) return;
            if (stateController.TryResumeFromPause())
            {
                Time.timeScale = 1f;
                if (inputController != null) inputController.InputEnabled = true;
                uiManager?.ShowGameplayHUD();
            }
        }

        public void ReturnToMainMenu()
        {
            StopSlowMotion();
            Time.timeScale = 1f;
            if (inputController != null) inputController.InputEnabled = false;

            if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            {
                SceneManager.LoadScene(mainMenuSceneName);
            }
            else
            {
                towerManager?.ResetTower();
                vfxManager?.ClearActiveEffects();
                stateController?.ForceSetState(GameState.MainMenu);
                audioManager?.PlayMenuMusic();
                uiManager?.ShowMainMenu();
            }
        }

        public void ReviveRun()
        {
            if (_reviveUsedThisRun || stateController.CurrentState != GameState.GameOver)
            {
                return;
            }

            _reviveUsedThisRun = true;
            StopSlowMotion();
            Time.timeScale = 1f;

            stateController.ForceSetState(GameState.Playing);
            if (inputController != null) inputController.InputEnabled = true;

            dropController?.ResetForNewLayer();
            towerManager?.ReviveFromCurrentTop();
            audioManager?.PlayGameplayMusic();
            uiManager?.ShowGameplayHUD();
        }

        public void ApplySkin(string skinId)
        {
            if (settings == null) return;
            SkinDefinition skin = settings.GetSkin(skinId);
            towerManager?.ApplySkin(skin);
        }

        public void ApplyAudioPreferences()
        {
            SaveData data = SaveManager.Data;
            audioManager?.SetSoundEnabled(data.soundEnabled);
            audioManager?.SetMusicEnabled(data.musicEnabled);
        }

        private void HandleStateChanged(GameState prev, GameState next)
        {
            if (inputController != null)
            {
                inputController.InputEnabled = next == GameState.Playing;
            }
        }

        private void HandleBlockResolved(BlockPlacementResult result)
        {
            if (result.Quality == PlacementQuality.Missed)
            {
                return;
            }

            int layer = result.LayerIndex;
            int comboCount = 0;
            int comboBonus = 0;

            if (result.Quality == PlacementQuality.Perfect)
            {
                comboCount = comboManager != null ? comboManager.IncrementCombo() : 1;
                comboBonus = comboManager != null ? comboManager.GetBonusPoints(comboCount) : 0;
            }
            else
            {
                comboManager?.ResetCombo();
            }

            int totalPoints = scoreManager != null
                ? scoreManager.AddPlacementScore(result.Quality, comboBonus, layer)
                : 0;

            bool isMilestone = settings != null
                && settings.milestoneLayerInterval > 0
                && layer % settings.milestoneLayerInterval == 0;

            if (isMilestone && settings != null)
            {
                SaveManager.AddGems(settings.gemsPerMilestone);
                vfxManager?.PlayMilestoneEffect(result.PlacedPosition);
                cameraFollow?.TriggerMilestonePunch();
                uiManager?.ShowMilestoneBanner(layer, settings.gemsPerMilestone);
            }

            difficultyManager?.UpdateForLayer(layer);
            cameraFollow?.FocusTowerHeight(result.PlacedPosition.y);

            if (result.Quality == PlacementQuality.Perfect)
            {
                cameraFollow?.TriggerPerfectShake();
                vfxManager?.PlayPerfectPlacementEffect(result.PlacedPosition, result.RemainingSize, result.BlockColor);
                vfxManager?.PlayComboEffect(result.PlacedPosition, comboCount);
                audioManager?.PlayPerfectHit(comboCount);
                if (comboCount >= 2)
                {
                    audioManager?.PlayCombo(comboCount);
                }
                TriggerHaptic(true);
                uiManager?.ShowPlacementPopup(result.Quality, comboCount, totalPoints);
            }
            else
            {
                cameraFollow?.TriggerNormalShake();
                vfxManager?.PlayBlockLandingEffect(result.PlacedPosition, result.RemainingSize, result.BlockColor);
                audioManager?.PlayBlockLand();
                if (result.HasFragment)
                {
                    vfxManager?.PlayBlockSliceEffect(result.CutSeamPosition, result.BlockColor);
                    audioManager?.PlayBlockSlice();
                }
                TriggerHaptic(false);
                if (result.Quality == PlacementQuality.Good)
                {
                    uiManager?.ShowPlacementPopup(result.Quality, 0, totalPoints);
                }
            }

            dropController?.ResetForNewLayer();
            stateController.TryTransition(GameState.Playing);
            towerManager?.SpawnNextMovingBlock();
        }

        private void HandleTowerMissed(Vector3 missPosition, Color blockColor)
        {
            vfxManager?.PlayGameOverEffect(missPosition, blockColor);
            audioManager?.PlayGameOver();
            cameraFollow?.TriggerPerfectShake();
            TriggerHaptic(true);

            int finalScore = scoreManager != null ? scoreManager.CurrentScore : 0;
            bool isNewBest = SaveManager.TryUpdateBestScore(finalScore);
            scoreManager?.RefreshBestScore();

            stateController.TryTransition(GameState.GameOver);
            if (settings != null && settings.gameOverSlowMoDuration > 0f)
            {
                StopSlowMotion();
                _slowMoRoutine = StartCoroutine(GameOverSlowMoRoutine());
            }

            uiManager?.ShowGameOver(finalScore, SaveManager.Data.bestScore, isNewBest, CanRevive);
            OnRunEnded?.Invoke(finalScore, isNewBest);
        }

        private void HandleCollectiblePickedUp(Vector3 worldPos, int gemReward)
        {
            SaveManager.AddGems(gemReward);
            audioManager?.PlayGemCollect();
            vfxManager?.PlayPerfectPlacementEffect(worldPos, new Vector2(0.8f, 0.8f), GamePalette.GoldenYellow);
            uiManager?.ShowGemEarnedPopup(gemReward);
        }

        private IEnumerator GameOverSlowMoRoutine()
        {
            Time.timeScale = settings.gameOverSlowMoScale;
            yield return new WaitForSecondsRealtime(settings.gameOverSlowMoDuration);
            if (stateController != null && stateController.CurrentState == GameState.GameOver)
            {
                Time.timeScale = 1f;
            }
            _slowMoRoutine = null;
        }

        private void StopSlowMotion()
        {
            if (_slowMoRoutine != null)
            {
                StopCoroutine(_slowMoRoutine);
                _slowMoRoutine = null;
            }
        }

        private static void TriggerHaptic(bool strong)
        {
            if (!SaveManager.Data.vibrationEnabled) return;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (strong) Handheld.Vibrate();
#endif
        }
    }
}
