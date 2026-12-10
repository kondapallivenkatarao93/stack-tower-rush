using System;
using StackTowerRush.Core;
using StackTowerRush.Data;
using UnityEngine;

namespace StackTowerRush.Gameplay
{
    /// <summary>
    /// Controls the active oscillating block above the tower and handles its tactile drop motion.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider))]
    public class MovingBlock : MonoBehaviour
    {
        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private BoxCollider _boxCollider;
        private Mesh _proceduralMesh;
        private Vector3[] _vertexBuffer;
        private MaterialPropertyBlock _propBlock;

        private MoveAxis _axis;
        private Vector3 _anchorCenter;
        private float _travelHalfRange;
        private float _speed;
        private float _offset;
        private int _direction = 1;
        private bool _isMoving;
        private bool _isDropping;
        private float _dropElapsed;
        private float _dropDuration;
        private float _dropStartY;
        private float _dropTargetY;
        private float _dropX;
        private float _dropZ;
        private Action<MovingBlock> _onLanded;

        public MoveAxis Axis => _axis;
        public Vector2 SizeXZ { get; private set; }
        public float Height { get; private set; }
        public Color BlockColor { get; private set; }
        public bool IsMoving => _isMoving;
        public bool IsDropping => _isDropping;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _meshFilter = GetComponent<MeshFilter>();
            _meshRenderer = GetComponent<MeshRenderer>();
            _boxCollider = GetComponent<BoxCollider>();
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

        public void Initialize(
            MoveAxis axis,
            Vector3 anchorCenter,
            Vector2 sizeXZ,
            float height,
            float bevelSize,
            float travelHalfRange,
            float speed,
            Material material,
            Color color,
            float emissionIntensity,
            bool startNegativeSide)
        {
            _axis = axis;
            _anchorCenter = anchorCenter;
            SizeXZ = sizeXZ;
            Height = height;
            _travelHalfRange = Mathf.Max(0.5f, travelHalfRange);
            _speed = Mathf.Max(0.1f, speed);
            BlockColor = color;

            transform.localScale = Vector3.one;
            transform.rotation = Quaternion.identity;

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

            _direction = startNegativeSide ? 1 : -1;
            _offset = startNegativeSide ? -_travelHalfRange : _travelHalfRange;
            _isDropping = false;
            _isMoving = true;
            _onLanded = null;
            ApplyPosition(_anchorCenter.y);
        }

        public void SetSpeed(float speed)
        {
            _speed = Mathf.Max(0.1f, speed);
        }

        public void BeginDrop(float targetY, float duration, Action<MovingBlock> onLanded)
        {
            if (_isDropping) return;

            _isMoving = false;
            _isDropping = true;
            _dropElapsed = 0f;
            _dropDuration = Mathf.Max(0.01f, duration);
            Vector3 pos = transform.position;
            _dropStartY = pos.y;
            _dropX = pos.x;
            _dropZ = pos.z;
            _offset = (_axis == MoveAxis.X) ? (_dropX - _anchorCenter.x) : (_dropZ - _anchorCenter.z);
            _dropTargetY = targetY;
            _onLanded = onLanded;
        }

        public void StopImmediately()
        {
            _isMoving = false;
            _isDropping = false;
            _onLanded = null;
        }

        private void Update()
        {
            if (_isMoving)
            {
                _offset += _direction * _speed * Time.deltaTime;
                if (_offset >= _travelHalfRange)
                {
                    _offset = _travelHalfRange - (_offset - _travelHalfRange);
                    _direction = -1;
                }
                else if (_offset <= -_travelHalfRange)
                {
                    _offset = -_travelHalfRange - (_offset + _travelHalfRange);
                    _direction = 1;
                }

                ApplyPosition(_anchorCenter.y);
            }
            else if (_isDropping)
            {
                _dropElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_dropElapsed / _dropDuration);
                float eased = Ease.OutCubic(t);
                float y = Mathf.Lerp(_dropStartY, _dropTargetY, eased);
                transform.position = new Vector3(_dropX, y, _dropZ);

                if (t >= 1f)
                {
                    _isDropping = false;
                    Action<MovingBlock> callback = _onLanded;
                    _onLanded = null;
                    callback?.Invoke(this);
                }
            }
        }

        private void ApplyPosition(float y)
        {
            float x = _axis == MoveAxis.X ? _anchorCenter.x + _offset : _anchorCenter.x;
            float z = _axis == MoveAxis.Z ? _anchorCenter.z + _offset : _anchorCenter.z;
            transform.position = new Vector3(x, y, z);
        }
    }
}
