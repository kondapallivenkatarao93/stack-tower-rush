using UnityEngine;

namespace StackTowerRush.Gameplay
{
    /// <summary>
    /// Lightweight rotating & bobbing collectible (Gem, Crown, Coin, Star) that floats above milestone layers.
    /// </summary>
    public class CollectibleController : MonoBehaviour
    {
        [SerializeField] private float rotationSpeed = 110f;
        [SerializeField] private float bobAmplitude = 0.08f;
        [SerializeField] private float bobFrequency = 2.6f;

        private Vector3 _basePosition;
        private float _phaseOffset;

        public int GemReward { get; private set; }
        public bool IsAvailable { get; private set; }

        public void Activate(Vector3 worldPos, int gemReward)
        {
            _basePosition = worldPos;
            _phaseOffset = Time.time;
            GemReward = gemReward;
            IsAvailable = true;
            transform.position = worldPos;
            gameObject.SetActive(true);
        }

        public void Consume()
        {
            IsAvailable = false;
            gameObject.SetActive(false);
        }

        public void Dismiss()
        {
            IsAvailable = false;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!IsAvailable) return;
            transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
            float yOff = Mathf.Sin((Time.time - _phaseOffset) * bobFrequency) * bobAmplitude;
            transform.position = _basePosition + new Vector3(0f, yOff, 0f);
        }
    }
}
