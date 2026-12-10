using System.Collections;
using StackTowerRush.Core;
using StackTowerRush.Data;
using UnityEngine;

namespace StackTowerRush.Camera
{
    /// <summary>
    /// Portrait 3D camera controller that smoothly tracks tower height, maintains clean perspective framing,
    /// and drives configurable landing shakes and milestone zoom punches.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private GameSettings settings;
        [SerializeField] private UnityEngine.Camera targetCamera;
        [SerializeField] private float baseFieldOfView = 50f;
        [SerializeField] private float portraitReferenceAspect = 9f / 16f;

        private float _targetTowerY;
        private float _currentFocusY;
        private float _yVelocity;
        private float _shakeTimeRemaining;
        private float _shakeMagnitude;
        private float _fovPunchOffset;
        private Vector3 _baseOffset = new Vector3(9.4f, 4.7f, -9.4f);
        private Coroutine _punchRoutine;

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = GetComponent<UnityEngine.Camera>();
            }

            if (settings != null)
            {
                _baseOffset = settings.cameraOffset;
            }
        }

        private void Start()
        {
            ApplyAspectAdaptiveFov();
            SnapToTowerHeight(0f);
        }

        public void ResetCamera()
        {
            if (settings != null)
            {
                _baseOffset = settings.cameraOffset;
            }

            if (_punchRoutine != null)
            {
                StopCoroutine(_punchRoutine);
                _punchRoutine = null;
            }

            _shakeTimeRemaining = 0f;
            _shakeMagnitude = 0f;
            _fovPunchOffset = 0f;
            _yVelocity = 0f;
            SnapToTowerHeight(0f);
        }

        public void FocusTowerHeight(float worldY)
        {
            _targetTowerY = Mathf.Max(0f, worldY);
        }

        public void SnapToTowerHeight(float worldY)
        {
            _targetTowerY = Mathf.Max(0f, worldY);
            _currentFocusY = _targetTowerY;
            UpdateTransform(Vector3.zero);
        }

        public void TriggerNormalShake()
        {
            float amp = settings != null ? settings.normalLandingShake : 0.045f;
            float dur = settings != null ? settings.shakeDuration : 0.14f;
            StartShake(amp, dur * 0.75f);
        }

        public void TriggerPerfectShake()
        {
            float amp = settings != null ? settings.perfectLandingShake : 0.13f;
            float dur = settings != null ? settings.shakeDuration : 0.14f;
            StartShake(amp, dur);
        }

        public void TriggerMilestonePunch()
        {
            if (_punchRoutine != null)
            {
                StopCoroutine(_punchRoutine);
            }

            float punch = settings != null ? settings.milestoneZoomPunch : 2.8f;
            _punchRoutine = StartCoroutine(MilestonePunchRoutine(punch));
        }

        private void StartShake(float magnitude, float duration)
        {
            _shakeMagnitude = Mathf.Max(_shakeMagnitude, magnitude);
            _shakeTimeRemaining = Mathf.Max(_shakeTimeRemaining, duration);
        }

        private void LateUpdate()
        {
            float smoothTime = settings != null ? settings.cameraFollowSmoothTime : 0.22f;
            _currentFocusY = Mathf.SmoothDamp(_currentFocusY, _targetTowerY, ref _yVelocity, smoothTime);

            Vector3 shakeOffset = Vector3.zero;
            if (_shakeTimeRemaining > 0f)
            {
                _shakeTimeRemaining -= Time.unscaledDeltaTime;
                float totalDur = settings != null ? Mathf.Max(0.01f, settings.shakeDuration) : 0.14f;
                float decay = Mathf.Clamp01(_shakeTimeRemaining / totalDur);
                Vector2 rnd = Random.insideUnitCircle * (_shakeMagnitude * decay);
                shakeOffset = new Vector3(rnd.x, rnd.y, rnd.x * 0.4f);
                if (_shakeTimeRemaining <= 0f)
                {
                    _shakeMagnitude = 0f;
                }
            }

            ApplyAspectAdaptiveFov();
            UpdateTransform(shakeOffset);
        }

        private void ApplyAspectAdaptiveFov()
        {
            if (targetCamera == null) return;
            float aspect = Mathf.Max(0.35f, targetCamera.aspect);
            // Widen FOV slightly on narrower portrait screens (e.g., 9:20) so moving blocks never clip horizontally
            float aspectScale = aspect < portraitReferenceAspect ? (portraitReferenceAspect / aspect) : 1f;
            float targetFov = baseFieldOfView * Mathf.Lerp(1f, aspectScale, 0.55f) - _fovPunchOffset;
            targetCamera.fieldOfView = Mathf.Clamp(targetFov, 32f, 62f);
        }

        private void UpdateTransform(Vector3 shakeOffset)
        {
            float lookAhead = settings != null ? settings.cameraLookAheadY : 0.35f;
            Vector3 lookTarget = new Vector3(0f, _currentFocusY + lookAhead, 0f);
            Vector3 desiredPos = new Vector3(0f, _currentFocusY, 0f) + _baseOffset + shakeOffset;

            transform.position = desiredPos;
            transform.LookAt(lookTarget, Vector3.up);
        }

        private IEnumerator MilestonePunchRoutine(float punchDegrees)
        {
            yield return Ease.Tween(0.14f, t => _fovPunchOffset = Mathf.Lerp(0f, punchDegrees, t), Ease.OutCubic);
            yield return Ease.Tween(0.30f, t => _fovPunchOffset = Mathf.Lerp(punchDegrees, 0f, t), Ease.OutCubic);
            _fovPunchOffset = 0f;
            _punchRoutine = null;
        }
    }
}
