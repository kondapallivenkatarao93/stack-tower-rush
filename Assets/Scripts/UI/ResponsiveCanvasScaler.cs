using UnityEngine;
using UnityEngine.UI;

namespace StackTowerRush.UI
{
    /// <summary>
    /// Automatically chooses CanvasScaler matchWidthOrHeight between width-fit on narrow tall phones (&lt; 9:16)
    /// and height-fit on standard/wider portrait tablets (&gt;= 9:16) to preserve safe margins without clipping.
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public class ResponsiveCanvasScaler : MonoBehaviour
    {
        [SerializeField] private float referenceAspect = 9f / 16f;

        private Canvas _canvas;
        private CanvasScaler _scaler;
        private Vector2Int _lastSize;

        private void Awake()
        {
            _canvas = GetComponent<Canvas>();
            _scaler = GetComponent<CanvasScaler>();
            Apply();
        }

        private void OnRectTransformDimensionsChange()
        {
            Apply();
        }

        private void Update()
        {
            Vector2Int cur = GetViewportSize();
            if (_lastSize != cur)
            {
                Apply();
            }
        }

        public void Apply()
        {
            if (_canvas == null) _canvas = GetComponent<Canvas>();
            if (_scaler == null) _scaler = GetComponent<CanvasScaler>();
            if (_scaler == null) return;

            Vector2Int size = GetViewportSize();
            if (size.x <= 0 || size.y <= 0) return;

            _lastSize = size;
            float aspect = (float)size.x / size.y;
            _scaler.matchWidthOrHeight = aspect < referenceAspect ? 0f : 1f;
        }

        private Vector2Int GetViewportSize()
        {
            if (_canvas != null && _canvas.renderMode == RenderMode.ScreenSpaceCamera && _canvas.worldCamera != null)
            {
                Rect camRect = _canvas.worldCamera.pixelRect;
                if (camRect.width > 1f && camRect.height > 1f)
                {
                    return new Vector2Int(Mathf.RoundToInt(camRect.width), Mathf.RoundToInt(camRect.height));
                }
            }

            if (_canvas != null && _canvas.pixelRect.width > 1f && _canvas.pixelRect.height > 1f)
            {
                return new Vector2Int(
                    Mathf.RoundToInt(_canvas.pixelRect.width),
                    Mathf.RoundToInt(_canvas.pixelRect.height));
            }

            return new Vector2Int(Screen.width, Screen.height);
        }
    }
}
