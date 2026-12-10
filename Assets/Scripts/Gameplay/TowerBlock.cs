using System.Collections;
using StackTowerRush.Core;
using UnityEngine;

namespace StackTowerRush.Gameplay
{
    /// <summary>
    /// Placed tower layer block with synchronized beveled mesh, BoxCollider, and landing pop feedback.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider))]
    public class TowerBlock : MonoBehaviour
    {
        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private BoxCollider _boxCollider;
        private Mesh _proceduralMesh;
        private Vector3[] _vertexBuffer;
        private MaterialPropertyBlock _propBlock;
        private Coroutine _pulseRoutine;

        private Color _baseColor;
        private float _baseEmission;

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

        public void Configure(
            Vector3 worldPosition,
            Vector2 sizeXZ,
            float height,
            float bevelSize,
            Material material,
            Color color,
            float emissionIntensity,
            bool isPerfect)
        {
            if (_pulseRoutine != null)
            {
                StopCoroutine(_pulseRoutine);
                _pulseRoutine = null;
            }

            _baseColor = color;
            _baseEmission = emissionIntensity;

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

            ApplyColor(_baseColor, _baseEmission);

            if (gameObject.activeInHierarchy)
            {
                _pulseRoutine = StartCoroutine(LandingPunchRoutine(isPerfect));
            }
        }

        public void SetColorTheme(Material material, Color color, float emissionIntensity)
        {
            _baseColor = color;
            _baseEmission = emissionIntensity;
            if (material != null)
            {
                _meshRenderer.sharedMaterial = material;
            }
            ApplyColor(color, emissionIntensity);
        }

        private void ApplyColor(Color baseCol, float emission)
        {
            if (_propBlock == null) _propBlock = new MaterialPropertyBlock();
            _meshRenderer.GetPropertyBlock(_propBlock);
            _propBlock.SetColor(BaseColorId, baseCol);
            _propBlock.SetColor(EmissionColorId, baseCol * emission);
            _meshRenderer.SetPropertyBlock(_propBlock);
        }

        private IEnumerator LandingPunchRoutine(bool isPerfect)
        {
            float peakEmission = isPerfect ? _baseEmission + 1.8f : _baseEmission + 0.45f;
            float squashY = isPerfect ? 0.88f : 0.92f;

            yield return Ease.Tween(
                isPerfect ? 0.28f : 0.12f,
                p =>
                {
                    float yScale = Mathf.Lerp(squashY, 1f, p);
                    float xzScale = isPerfect ? Mathf.Lerp(1.045f, 1f, p) : 1f;
                    transform.localScale = new Vector3(xzScale, yScale, xzScale);
                    ApplyColor(_baseColor, Mathf.Lerp(peakEmission, _baseEmission, p));
                },
                Ease.OutBack,
                unscaled: false);

            transform.localScale = Vector3.one;
            ApplyColor(_baseColor, _baseEmission);
            _pulseRoutine = null;
        }
    }
}
