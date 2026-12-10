using System;
using StackTowerRush.Data;
using TMPro;
using UnityEngine;

namespace StackTowerRush.UI
{
    /// <summary>
    /// UI card representing one unlockable/selectable tower skin in the Skins modal.
    /// </summary>
    public class SkinItemView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI nameLabel;
        [SerializeField] private TextMeshProUGUI statusLabel;
        [SerializeField] private UnityEngine.UI.Image backgroundImage;
        [SerializeField] private UnityEngine.UI.Image[] swatchImages;
        [SerializeField] private UnityEngine.UI.Image lockIcon;
        [SerializeField] private UnityEngine.UI.Image checkIcon;
        [SerializeField] private UnityEngine.UI.Button actionButton;

        private SkinDefinition _skin;
        private Action<SkinDefinition> _onClicked;

        public void Bind(SkinDefinition skin, bool unlocked, bool selected, int gemBalance, Action<SkinDefinition> onClicked)
        {
            _skin = skin;
            _onClicked = onClicked;

            if (nameLabel != null)
            {
                nameLabel.text = skin.displayName.ToUpperInvariant();
            }

            if (swatchImages != null && skin.colors != null)
            {
                for (int i = 0; i < swatchImages.Length; i++)
                {
                    if (swatchImages[i] == null) continue;
                    swatchImages[i].color = i < skin.colors.Length ? skin.colors[i] : skin.previewAccent;
                }
            }

            if (statusLabel != null)
            {
                if (selected)
                {
                    statusLabel.text = "EQUIPPED";
                    statusLabel.color = GamePalette.LimeGreen;
                }
                else if (unlocked)
                {
                    statusLabel.text = "SELECT";
                    statusLabel.color = GamePalette.CyanBlue;
                }
                else
                {
                    statusLabel.text = $"{skin.gemCost} GEMS";
                    statusLabel.color = gemBalance >= skin.gemCost ? GamePalette.GoldenYellow : GamePalette.UiTextMuted;
                }
            }

            if (lockIcon != null) lockIcon.gameObject.SetActive(!unlocked);
            if (checkIcon != null) checkIcon.gameObject.SetActive(selected);

            if (backgroundImage != null)
            {
                backgroundImage.color = selected
                    ? new Color(0.24f, 0.22f, 0.58f, 0.98f)
                    : new Color(0.12f, 0.10f, 0.32f, 0.94f);
            }

            if (actionButton != null)
            {
                actionButton.onClick.RemoveAllListeners();
                actionButton.onClick.AddListener(HandleClick);
            }
        }

        private void HandleClick()
        {
            if (_skin != null)
            {
                _onClicked?.Invoke(_skin);
            }
        }
    }
}
