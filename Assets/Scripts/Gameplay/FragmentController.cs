using System;
using UnityEngine;

namespace StackTowerRush.Gameplay
{
    /// <summary>
    /// Controls physics, random spin, lifetime shrink, and pool recycling for sliced excess fragments.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider))]
    [RequireComponent(typeof(Rigidbody))]
    public class FragmentController : MonoBehaviour
    {
        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private BoxCollider _boxCollider;
        private Rigidbody _rigidbody;
        private TrailRenderer _trail;
        private Mesh _proceduralMesh;
        private Vector3[] _vertexBuffer;
        private MaterialPropertyBlock _propBlock;

        private float _elapsed;
        private float _lifetime;
        private bool _active;
        private Action<FragmentController> _onExpired;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _meshFilter = GetComponent<MeshFilter>();
            _meshRenderer = GetComponent<MeshRenderer>();
            _boxCollider = GetComponent<BoxCollider>();
            _rigidbody = GetComponent<Rigidbody>();
            _trail = GetComponentInChildren<TrailRenderer>();
            _vertexBuffer = BeveledBlockMeshBuilder.CreateVertexBuffer();
            _propBlock = new MaterialPropertyBlock();
        }

        private void OnDestroy()
        {
            if (_proceduralMesh != null)
            {
                Destroy(_proceduralMesh);
                _proceduralMesh = null;
            }
        }

        public void Launch(
            Vector3 worldPosition,
            Vector2 sizeXZ,
            float height,
            float bevelSize,
            Material material,
            Color color,
            float emissionIntensity,
            Vector3 impulseDirection,
            float outwardImpulse,
            float upwardImpulse,
            float torqueMagnitude,
            float lifetime,
            Action<FragmentController> onExpired)
        {
            transform.position = worldPosition;
            transform.rotation = Quaternion.identity;
            transform.localScale = Vector3.one;

            BeveledBlockMeshBuilder.ApplyTo(
                _meshFilter,
                _boxCollider,
                sizeXZ.x,
                height,
                sizeXZ.y,
                bevelSize,
                ref _proceduralMesh,
                _vertexBuffer);

            if (material != null)
            {
                _meshRenderer.sharedMaterial = material;
            }

            _meshRenderer.GetPropertyBlock(_propBlock);
            _propBlock.SetColor(BaseColorId, color);
            _propBlock.SetColor(EmissionColorId, color * emissionIntensity);
            _meshRenderer.SetPropertyBlock(_propBlock);

            _rigidbody.useGravity = true;
            _rigidbody.isKinematic = false;
            _rigidbody.linearVelocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;

            Vector3 dir = impulseDirection.sqrMagnitude > 0.001f ? impulseDirection.normalized : Vector3.right;
            Vector3 impulse = dir * outwardImpulse + Vector3.up * upwardImpulse;
            _rigidbody.AddForce(impulse, ForceMode.Impulse);

            Vector3 spinAxis = new Vector3(
                UnityEngine.Random.Range(-0.8f, 0.8f),
                UnityEngine.Random.Range(-0.4f, 0.4f),
                UnityEngine.Random.Range(-0.8f, 0.8f));
            if (spinAxis.sqrMagnitude < 0.05f) spinAxis = Vector3.forward;
            _rigidbody.AddTorque(spinAxis.normalized * torqueMagnitude, ForceMode.Impulse);

            if (_trail != null)
            {
                _trail.Clear();
                _trail.startColor = color;
                _trail.endColor = new Color(color.r, color.g, color.b, 0f);
                _trail.emitting = true;
            }

            _elapsed = 0f;
            _lifetime = Mathf.Max(0.4f, lifetime);
            _onExpired = onExpired;
            _active = true;
        }

        public void ForceRecycle()
        {
            if (!_active) return;
            _active = false;
            if (_trail != null)
            {
                _trail.emitting = false;
                _trail.Clear();
            }
            _rigidbody.linearVelocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;
            Action<FragmentController> cb = _onExpired;
            _onExpired = null;
            cb?.Invoke(this);
        }

        private void Update()
        {
            if (!_active) return;

            _elapsed += Time.deltaTime;
            float fadeStart = _lifetime * 0.72f;
            if (_elapsed > fadeStart)
            {
                float t = Mathf.Clamp01((_elapsed - fadeStart) / Mathf.Max(0.01f, _lifetime - fadeStart));
                transform.localScale = Vector3.one * (1f - t);
            }

            if (_elapsed >= _lifetime)
            {
                ForceRecycle();
            }
        }
    }
}
