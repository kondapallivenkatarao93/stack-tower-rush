using UnityEngine;

namespace StackTowerRush.UI
{
    /// <summary>
    /// Adapts UI root RectTransform anchors to the device's Screen.safeArea for portrait notches and home indicators.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rectTransform;
        private Canvas _rootCanvas;
        private Rect _lastSafeArea = new Rect(-1, -1, -1, -1);
        private Vector2Int _lastResolution;
        private Rect? _overrideSafeArea;
        private Vector2Int? _overrideResolution;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            _rootCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
            Apply();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();
            if (_rootCanvas == null) _rootCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
            Apply();
        }

        private void Update()
        {
            Vector2Int res = GetResolution();
            Rect activeSafe = _overrideSafeArea ?? Screen.safeArea;
            if (_lastSafeArea != activeSafe || _lastResolution != res)
            {
                Apply();
            }
        }

        public void SetSimulatedSafeArea(Rect? pixelSafeArea, Vector2Int? pixelResolution = null)
        {
            _overrideSafeArea = pixelSafeArea;
            _overrideResolution = pixelResolution;
            Apply();
        }

        public void Apply()
        {
            if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();
            if (_rootCanvas == null) _rootCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
            if (_rectTransform == null) return;

            Vector2Int res = GetResolution();
            if (res.x <= 0 || res.y <= 0) return;

            Rect safeArea = _overrideSafeArea ?? Screen.safeArea;
            if (!_overrideSafeArea.HasValue && _rootCanvas != null && _rootCanvas.renderMode == RenderMode.ScreenSpaceCamera)
            {
                // Keep pixel bounds synchronized if camera viewport differs from Screen metrics
                safeArea = new Rect(0f, 0f, res.x, res.y);
            }

            _lastSafeArea = safeArea;
            _lastResolution = res;

            Vector2 anchorMin = safeArea.position;
            Vector2 anchorMax = safeArea.position + safeArea.size;
            anchorMin.x /= res.x;
            anchorMin.y /= res.y;
            anchorMax.x /= res.x;
            anchorMax.y /= res.y;

            _rectTransform.anchorMin = anchorMin;
            _rectTransform.anchorMax = anchorMax;
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }

        private Vector2Int GetResolution()
        {
            if (_overrideResolution.HasValue)
            {
                return _overrideResolution.Value;
            }

            if (_rootCanvas != null && _rootCanvas.pixelRect.width > 1f && _rootCanvas.pixelRect.height > 1f)
            {
                return new Vector2Int(
                    Mathf.RoundToInt(_rootCanvas.pixelRect.width),
                    Mathf.RoundToInt(_rootCanvas.pixelRect.height));
            }

            return new Vector2Int(Screen.width, Screen.height);
        }
    }
}
