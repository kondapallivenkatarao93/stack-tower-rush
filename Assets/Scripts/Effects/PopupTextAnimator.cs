using System.Collections;
using StackTowerRush.Core;
using TMPro;
using UnityEngine;

namespace StackTowerRush.Effects
{
    /// <summary>
    /// Drives animated pop-in, upward float, and fade-out on PERFECT! / COMBO / +Points UI banners.
    /// </summary>
    public class PopupTextAnimator : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI label;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private float risePixels = 38f;
        [SerializeField] private float duration = 0.85f;

        private RectTransform _rect;
        private Vector2 _baseAnchoredPos;
        private Coroutine _routine;
        private bool _baseCaptured;

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (_rect != null)
            {
                _baseAnchoredPos = _rect.anchoredPosition;
                _baseCaptured = true;
            }
        }

        public void Play(string message, Color color, float scaleMultiplier = 1f)
        {
            if (label != null)
            {
                label.text = message;
                label.color = color;
            }

            if (!_baseCaptured && _rect != null)
            {
                _baseAnchoredPos = _rect.anchoredPosition;
                _baseCaptured = true;
            }

            gameObject.SetActive(true);
            if (!gameObject.activeInHierarchy) return;
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(AnimateRoutine(scaleMultiplier));
        }

        private void OnDisable()
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }

            if (canvasGroup != null) canvasGroup.alpha = 0f;
            if (_baseCaptured && _rect != null) _rect.anchoredPosition = _baseAnchoredPos;
            transform.localScale = Vector3.one;
        }

        private IEnumerator AnimateRoutine(float scaleMultiplier)
        {
            if (canvasGroup != null) canvasGroup.alpha = 1f;
            if (_rect != null) _rect.anchoredPosition = _baseAnchoredPos;
            transform.localScale = Vector3.zero;

            yield return Ease.Tween(
                0.20f,
                p => transform.localScale = Vector3.one * (p * scaleMultiplier),
                Ease.OutBack,
                unscaled: true);

            yield return Ease.Tween(
                duration,
                p =>
                {
                    if (_rect != null)
                    {
                        _rect.anchoredPosition = _baseAnchoredPos + Vector2.up * (risePixels * p);
                    }

                    if (canvasGroup != null && p > 0.55f)
                    {
                        canvasGroup.alpha = 1f - Mathf.Clamp01((p - 0.55f) / 0.45f);
                    }
                },
                Ease.OutCubic,
                unscaled: true);

            if (canvasGroup != null) canvasGroup.alpha = 0f;
            gameObject.SetActive(false);
            _routine = null;
        }
    }
}
