using System.Collections;
using System.Collections.Generic;
using StackTowerRush.Audio;
using StackTowerRush.Core;
using StackTowerRush.Data;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StackTowerRush.UI
{
    /// <summary>
    /// Controls the MainMenu scene: logo animation, decorative 3D block tower, skin shop, settings, and scene launch.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Config & Audio")]
        [SerializeField] private GameSettings settings;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private string gameplaySceneName = "Gameplay";

        [Header("UI Buttons & Labels")]
        [SerializeField] private UnityEngine.UI.Button playButton;
        [SerializeField] private UnityEngine.UI.Button settingsButton;
        [SerializeField] private UnityEngine.UI.Button skinsButton;
        [SerializeField] private TextMeshProUGUI bestScoreText;
        [SerializeField] private TextMeshProUGUI gemBalanceText;
        [SerializeField] private RectTransform logoTransform;

        [Header("Settings Modal")]
        [SerializeField] private GameObject settingsModal;
        [SerializeField] private UnityEngine.UI.Button settingsCloseButton;
        [SerializeField] private UnityEngine.UI.Button soundToggleButton;
        [SerializeField] private UnityEngine.UI.Button musicToggleButton;
        [SerializeField] private UnityEngine.UI.Button vibrationToggleButton;
        [SerializeField] private TextMeshProUGUI soundStatusText;
        [SerializeField] private TextMeshProUGUI musicStatusText;
        [SerializeField] private TextMeshProUGUI vibrationStatusText;

        [Header("Skins Modal")]
        [SerializeField] private GameObject skinsModal;
        [SerializeField] private UnityEngine.UI.Button skinsCloseButton;
        [SerializeField] private TextMeshProUGUI skinsGemBalanceText;
        [SerializeField] private Transform skinsListContainer;
        [SerializeField] private SkinItemView skinItemPrefab;

        [Header("Decorative 3D Preview Blocks")]
        [SerializeField] private MeshRenderer[] previewBlockRenderers;

        private readonly List<SkinItemView> _skinViews = new List<SkinItemView>();
        private MaterialPropertyBlock _propBlock;
        private Coroutine _modalPopRoutine;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly Color ToggleOnColor = Color.white;
        private static readonly Color ToggleOffColor = new Color(0.45f, 0.40f, 0.65f, 0.85f);

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Time.timeScale = 1f;
            _propBlock = new MaterialPropertyBlock();
            SaveManager.Load();

            if (settings == null)
            {
                settings = Resources.Load<GameSettings>("GameSettings");
            }

            WireButtons();
        }

        private void Start()
        {
            if (settingsModal != null) settingsModal.SetActive(false);
            if (skinsModal != null) skinsModal.SetActive(false);

            RefreshCounters();
            RefreshSettingsLabels();
            ApplySelectedSkinToPreview();

            if (audioManager != null)
            {
                audioManager.ApplyPreferencesFromSave();
                audioManager.PlayMenuMusic();
            }

            if (logoTransform != null)
            {
                StartCoroutine(AnimateLogoRoutine());
            }
        }

        private void WireButtons()
        {
            Bind(playButton, OnPlayClicked);
            Bind(settingsButton, () => OpenModal(settingsModal));
            Bind(skinsButton, OpenSkinsModal);

            Bind(settingsCloseButton, () => CloseModal(settingsModal));
            Bind(soundToggleButton, ToggleSound);
            Bind(musicToggleButton, ToggleMusic);
            Bind(vibrationToggleButton, ToggleVibration);

            Bind(skinsCloseButton, () => CloseModal(skinsModal));
        }

        private void Bind(UnityEngine.UI.Button button, UnityEngine.Events.UnityAction callback)
        {
            if (button == null) return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() =>
            {
                audioManager?.PlayButtonClick();
                callback?.Invoke();
            });
        }

        public void OnPlayClicked()
        {
            SceneManager.LoadScene(gameplaySceneName);
        }

        private void OpenModal(GameObject modal)
        {
            if (modal == null) return;
            modal.SetActive(true);
            RefreshSettingsLabels();
            StartModalPop(modal);
        }

        private void OpenSkinsModal()
        {
            if (skinsModal == null) return;
            skinsModal.SetActive(true);
            RebuildSkins();
            StartModalPop(skinsModal);
        }

        private void CloseModal(GameObject modal)
        {
            if (modal == null) return;
            if (_modalPopRoutine != null)
            {
                StopCoroutine(_modalPopRoutine);
                _modalPopRoutine = null;
            }
            if (modal.transform.childCount > 0)
            {
                modal.transform.GetChild(0).localScale = Vector3.one;
            }
            modal.SetActive(false);
        }

        private void StartModalPop(GameObject modal)
        {
            if (_modalPopRoutine != null) StopCoroutine(_modalPopRoutine);
            _modalPopRoutine = StartCoroutine(PopRoutine(modal));
        }

        private void ToggleSound()
        {
            SaveData d = SaveManager.Data;
            SaveManager.SetAudioPreferences(!d.soundEnabled, d.musicEnabled, d.vibrationEnabled);
            audioManager?.ApplyPreferencesFromSave();
            RefreshSettingsLabels();
        }

        private void ToggleMusic()
        {
            SaveData d = SaveManager.Data;
            SaveManager.SetAudioPreferences(d.soundEnabled, !d.musicEnabled, d.vibrationEnabled);
            audioManager?.ApplyPreferencesFromSave();
            RefreshSettingsLabels();
        }

        private void ToggleVibration()
        {
            SaveData d = SaveManager.Data;
            SaveManager.SetAudioPreferences(d.soundEnabled, d.musicEnabled, !d.vibrationEnabled);
            RefreshSettingsLabels();
        }

        private void RefreshCounters()
        {
            SaveData d = SaveManager.Data;
            if (bestScoreText != null) bestScoreText.text = d.bestScore.ToString("N0");
            if (gemBalanceText != null) gemBalanceText.text = d.gemBalance.ToString("N0");
            if (skinsGemBalanceText != null) skinsGemBalanceText.text = d.gemBalance.ToString("N0");
        }

        private void RefreshSettingsLabels()
        {
            SaveData d = SaveManager.Data;
            if (soundStatusText != null) soundStatusText.text = d.soundEnabled ? "ON" : "OFF";
            if (musicStatusText != null) musicStatusText.text = d.musicEnabled ? "ON" : "OFF";
            if (vibrationStatusText != null) vibrationStatusText.text = d.vibrationEnabled ? "ON" : "OFF";

            ApplyToggleTint(soundToggleButton, d.soundEnabled);
            ApplyToggleTint(musicToggleButton, d.musicEnabled);
            ApplyToggleTint(vibrationToggleButton, d.vibrationEnabled);
        }

        private static void ApplyToggleTint(UnityEngine.UI.Button btn, bool isOn)
        {
            if (btn != null && btn.targetGraphic != null)
            {
                btn.targetGraphic.color = isOn ? ToggleOnColor : ToggleOffColor;
            }
        }

        private void RebuildSkins()
        {
            if (skinsListContainer == null || skinItemPrefab == null || settings == null || settings.skins == null)
            {
                return;
            }

            SkinDefinition[] skins = settings.skins;
            while (_skinViews.Count < skins.Length)
            {
                _skinViews.Add(Instantiate(skinItemPrefab, skinsListContainer));
            }

            SaveData data = SaveManager.Data;
            RefreshCounters();

            for (int i = 0; i < _skinViews.Count; i++)
            {
                bool active = i < skins.Length && skins[i] != null;
                _skinViews[i].gameObject.SetActive(active);
                if (!active) continue;

                SkinDefinition skin = skins[i];
                bool unlocked = SaveManager.IsSkinUnlocked(skin.id);
                bool selected = data.selectedSkinId == skin.id;
                _skinViews[i].Bind(skin, unlocked, selected, data.gemBalance, HandleSkinClicked);
            }
        }

        private void HandleSkinClicked(SkinDefinition skin)
        {
            audioManager?.PlayButtonClick();
            if (SaveManager.IsSkinUnlocked(skin.id))
            {
                SaveManager.SelectSkin(skin.id);
            }
            else if (SaveManager.TryUnlockSkin(skin))
            {
                audioManager?.PlayGemCollect();
            }

            ApplySelectedSkinToPreview();
            RebuildSkins();
        }

        private void ApplySelectedSkinToPreview()
        {
            if (previewBlockRenderers == null || settings == null) return;
            SkinDefinition skin = settings.GetSkin(SaveManager.Data.selectedSkinId);
            if (skin == null || skin.colors == null || skin.colors.Length == 0) return;

            for (int i = 0; i < previewBlockRenderers.Length; i++)
            {
                MeshRenderer mr = previewBlockRenderers[i];
                if (mr == null) continue;
                Color col = skin.colors[i % skin.colors.Length];
                mr.GetPropertyBlock(_propBlock);
                _propBlock.SetColor(BaseColorId, col);
                _propBlock.SetColor(EmissionColorId, col * skin.emissionIntensity);
                mr.SetPropertyBlock(_propBlock);
            }
        }

        private IEnumerator AnimateLogoRoutine()
        {
            Vector3 baseScale = logoTransform.localScale;
            while (logoTransform != null)
            {
                float s = 1f + 0.03f * Mathf.Sin(Time.unscaledTime * 2.2f);
                logoTransform.localScale = baseScale * s;
                yield return null;
            }
        }

        private static IEnumerator PopRoutine(GameObject modal)
        {
            CanvasGroup cg = modal.GetComponent<CanvasGroup>();
            Transform card = modal.transform.childCount > 0 ? modal.transform.GetChild(0) : modal.transform;
            if (cg != null) cg.alpha = 0f;
            modal.transform.localScale = Vector3.one;
            card.localScale = Vector3.one * 0.88f;

            yield return Ease.Tween(
                0.20f,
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
    }
}
