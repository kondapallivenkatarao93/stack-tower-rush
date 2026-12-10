using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace StackTowerRush.Core
{
    /// <summary>
    /// Handles cross-platform single-tap input via Unity Input System (Touch + Mouse + Space/Enter for editor testing).
    /// Prevents clicks over UI elements and enforces single-trigger per press.
    /// </summary>
    public class InputController : MonoBehaviour
    {
        [SerializeField] private float minTapIntervalSeconds = 0.05f;
        [SerializeField] private bool enableKeyboardFallback = true;

        private readonly List<RaycastResult> _raycastBuffer = new List<RaycastResult>(8);
        private float _lastTapUnscaledTime = -10f;

        public bool InputEnabled { get; set; } = true;

        public event Action OnDropTap;

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
        }

        private void OnDisable()
        {
            EnhancedTouchSupport.Disable();
        }

        private void Update()
        {
            if (!InputEnabled) return;
            if (Time.unscaledTime - _lastTapUnscaledTime < minTapIntervalSeconds) return;

            if (TryDetectTouchTap() || TryDetectMouseTap() || TryDetectKeyboardTap())
            {
                _lastTapUnscaledTime = Time.unscaledTime;
                OnDropTap?.Invoke();
            }
        }

        private bool TryDetectTouchTap()
        {
            if (Touch.activeTouches.Count == 0) return false;

            for (int i = 0; i < Touch.activeTouches.Count; i++)
            {
                Touch touch = Touch.activeTouches[i];
                if (touch.phase != UnityEngine.InputSystem.TouchPhase.Began) continue;
                if (IsScreenPointOverUI(touch.screenPosition)) continue;
                return true;
            }

            return false;
        }

        private bool TryDetectMouseTap()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return false;

            Vector2 pos = mouse.position.ReadValue();
            if (IsScreenPointOverUI(pos)) return false;

            return true;
        }

        private bool TryDetectKeyboardTap()
        {
            if (!enableKeyboardFallback) return false;
            Keyboard kb = Keyboard.current;
            if (kb == null) return false;

            return kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame;
        }

        private bool IsScreenPointOverUI(Vector2 screenPosition)
        {
            EventSystem es = EventSystem.current;
            if (es == null) return false;

            PointerEventData eventData = new PointerEventData(es)
            {
                position = screenPosition
            };
            _raycastBuffer.Clear();
            es.RaycastAll(eventData, _raycastBuffer);
            return _raycastBuffer.Count > 0;
        }
    }
}
