using UnityEngine;

namespace StackTowerRush.Effects
{
    /// <summary>
    /// Lightweight sinusoidal float & slow drift/spin animator for sky city clouds, islands, and menu props.
    /// </summary>
    public class FloatingEnvironmentAnimator : MonoBehaviour
    {
        [SerializeField] private float bobAmplitude = 0.22f;
        [SerializeField] private float bobFrequency = 0.65f;
        [SerializeField] private float spinSpeedDegrees = 0f;
        [SerializeField] private Vector3 driftAmplitude = Vector3.zero;
        [SerializeField] private float phaseOffset = 0f;

        private Vector3 _originLocalPos;

        private void Awake()
        {
            _originLocalPos = transform.localPosition;
            if (Mathf.Approximately(phaseOffset, 0f))
            {
                phaseOffset = (transform.position.x * 0.37f + transform.position.z * 0.53f);
            }
        }

        private void Update()
        {
            float t = Time.time + phaseOffset;
            float y = Mathf.Sin(t * bobFrequency) * bobAmplitude;
            Vector3 drift = new Vector3(
                Mathf.Cos(t * bobFrequency * 0.5f) * driftAmplitude.x,
                y,
                Mathf.Sin(t * bobFrequency * 0.4f) * driftAmplitude.z);

            transform.localPosition = _originLocalPos + drift;

            if (Mathf.Abs(spinSpeedDegrees) > 0.01f)
            {
                transform.Rotate(Vector3.up, spinSpeedDegrees * Time.deltaTime, Space.Self);
            }
        }
    }
}
