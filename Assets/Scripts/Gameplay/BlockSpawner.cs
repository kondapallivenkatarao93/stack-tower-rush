using System.Collections.Generic;
using StackTowerRush.Data;
using UnityEngine;
using UnityEngine.Pool;

namespace StackTowerRush.Gameplay
{
    /// <summary>
    /// Object-pooled spawner for tower blocks, active moving block, cut fragments, and milestone collectibles.
    /// </summary>
    public class BlockSpawner : MonoBehaviour
    {
        [Header("Prefabs & Materials")]
        [SerializeField] private MovingBlock movingBlockPrefab;
        [SerializeField] private TowerBlock towerBlockPrefab;
        [SerializeField] private FragmentController fragmentPrefab;
        [SerializeField] private CollectibleController collectiblePrefab;
        [SerializeField] private Material[] paletteMaterials;
        [SerializeField] private Material fallbackBlockMaterial;

        [Header("Hierarchy Containers")]
        [SerializeField] private Transform towerContainer;
        [SerializeField] private Transform fragmentsContainer;

        private ObjectPool<TowerBlock> _towerPool;
        private ObjectPool<FragmentController> _fragmentPool;
        private readonly List<TowerBlock> _activeTowerBlocks = new List<TowerBlock>(64);
        private readonly List<FragmentController> _activeFragments = new List<FragmentController>(16);
        private MovingBlock _movingBlockInstance;
        private CollectibleController _activeCollectible;
        private SkinDefinition _activeSkin;

        private void Awake()
        {
            EnsurePools();
            ConfigureFragmentLayerCollision();
        }

        private void EnsurePools()
        {
            if (_towerPool != null) return;

            _towerPool = new ObjectPool<TowerBlock>(
                createFunc: CreateTowerBlock,
                actionOnGet: block => block.gameObject.SetActive(true),
                actionOnRelease: block => block.gameObject.SetActive(false),
                actionOnDestroy: block => { if (block != null) Destroy(block.gameObject); },
                collectionCheck: false,
                defaultCapacity: 32,
                maxSize: 256);

            _fragmentPool = new ObjectPool<FragmentController>(
                createFunc: CreateFragment,
                actionOnGet: frag => frag.gameObject.SetActive(true),
                actionOnRelease: frag => frag.gameObject.SetActive(false),
                actionOnDestroy: frag => { if (frag != null) Destroy(frag.gameObject); },
                collectionCheck: false,
                defaultCapacity: 12,
                maxSize: 48);
        }

        private static void ConfigureFragmentLayerCollision()
        {
            int fragLayer = LayerMask.NameToLayer("Fragment");
            if (fragLayer < 0) return;

            for (int i = 0; i < 32; i++)
            {
                Physics.IgnoreLayerCollision(fragLayer, i, true);
            }
        }

        public void SetSkin(SkinDefinition skin)
        {
            _activeSkin = skin;
        }

        public Color GetColorForLayer(int layerIndex)
        {
            if (_activeSkin != null && _activeSkin.colors != null && _activeSkin.colors.Length > 0)
            {
                return _activeSkin.colors[Mathf.Abs(layerIndex) % _activeSkin.colors.Length];
            }

            return GamePalette.DefaultNeonBlocks[Mathf.Abs(layerIndex) % GamePalette.DefaultNeonBlocks.Length];
        }

        public Material GetMaterialForLayer(int layerIndex)
        {
            if (paletteMaterials != null && paletteMaterials.Length > 0)
            {
                return paletteMaterials[Mathf.Abs(layerIndex) % paletteMaterials.Length];
            }

            return fallbackBlockMaterial;
        }

        public float GetEmissionIntensity()
        {
            return _activeSkin != null ? _activeSkin.emissionIntensity : 0.55f;
        }

        public MovingBlock SpawnMovingBlock(
            int layerIndex,
            Vector3 anchorCenter,
            Vector2 sizeXZ,
            float height,
            float bevelSize,
            float travelHalfRange,
            float speed)
        {
            EnsurePools();

            if (_movingBlockInstance == null)
            {
                _movingBlockInstance = movingBlockPrefab != null
                    ? Instantiate(movingBlockPrefab, towerContainer)
                    : CreateRuntimeMovingBlock();
            }

            // Layer 1 moves along X, Layer 2 along Z, Layer 3 along X, etc.
            MoveAxis axis = (layerIndex % 2 == 1) ? MoveAxis.X : MoveAxis.Z;
            bool startNegative = (layerIndex % 4 == 1 || layerIndex % 4 == 2);
            Color color = GetColorForLayer(layerIndex);
            Material mat = GetMaterialForLayer(layerIndex);

            _movingBlockInstance.gameObject.SetActive(true);
            _movingBlockInstance.Initialize(
                axis,
                anchorCenter,
                sizeXZ,
                height,
                bevelSize,
                travelHalfRange,
                speed,
                mat,
                color,
                GetEmissionIntensity(),
                startNegative);

            return _movingBlockInstance;
        }

        public TowerBlock SpawnPlacedBlock(
            int layerIndex,
            Vector3 position,
            Vector2 sizeXZ,
            float height,
            float bevelSize,
            bool isPerfect)
        {
            EnsurePools();
            TowerBlock block = _towerPool.Get();
            block.transform.SetParent(towerContainer, true);
            block.Configure(
                position,
                sizeXZ,
                height,
                bevelSize,
                GetMaterialForLayer(layerIndex),
                GetColorForLayer(layerIndex),
                GetEmissionIntensity(),
                isPerfect);

            _activeTowerBlocks.Add(block);
            return block;
        }

        public FragmentController SpawnFragment(
            int layerIndex,
            Vector3 position,
            Vector2 sizeXZ,
            float height,
            float bevelSize,
            Vector3 impulseDir,
            float outwardImpulse,
            float upwardImpulse,
            float torque,
            float lifetime)
        {
            EnsurePools();
            FragmentController frag = _fragmentPool.Get();
            frag.transform.SetParent(fragmentsContainer, true);
            _activeFragments.Add(frag);

            frag.Launch(
                position,
                sizeXZ,
                height,
                bevelSize,
                GetMaterialForLayer(layerIndex),
                GetColorForLayer(layerIndex),
                GetEmissionIntensity(),
                impulseDir,
                outwardImpulse,
                upwardImpulse,
                torque,
                lifetime,
                HandleFragmentExpired);

            return frag;
        }

        public void TrySpawnCollectible(Vector3 topBlockCenter, float blockHeight, int gemReward)
        {
            if (collectiblePrefab == null) return;
            if (_activeCollectible != null)
            {
                _activeCollectible.gameObject.SetActive(false);
            }
            else
            {
                _activeCollectible = Instantiate(collectiblePrefab, towerContainer);
            }

            Vector3 spawnPos = topBlockCenter + new Vector3(0f, blockHeight * 1.6f + 0.35f, 0f);
            _activeCollectible.Activate(spawnPos, gemReward);
        }

        public bool TryConsumeCollectible(Vector3 placementCenter, out Vector3 worldPos, out int gemReward)
        {
            worldPos = Vector3.zero;
            gemReward = 0;
            if (_activeCollectible == null || !_activeCollectible.IsAvailable) return false;

            float distXZ = Vector2.Distance(
                new Vector2(placementCenter.x, placementCenter.z),
                new Vector2(_activeCollectible.transform.position.x, _activeCollectible.transform.position.z));

            if (distXZ <= 1.25f)
            {
                worldPos = _activeCollectible.transform.position;
                gemReward = _activeCollectible.GemReward;
                _activeCollectible.Consume();
                return true;
            }

            _activeCollectible.Dismiss();
            return false;
        }

        public void HideMovingBlock()
        {
            if (_movingBlockInstance != null)
            {
                _movingBlockInstance.StopImmediately();
                _movingBlockInstance.gameObject.SetActive(false);
            }
        }

        public void ResetAll()
        {
            EnsurePools();
            HideMovingBlock();

            if (_activeCollectible != null)
            {
                _activeCollectible.Dismiss();
            }

            for (int i = _activeTowerBlocks.Count - 1; i >= 0; i--)
            {
                if (_activeTowerBlocks[i] != null)
                {
                    _towerPool.Release(_activeTowerBlocks[i]);
                }
            }
            _activeTowerBlocks.Clear();

            for (int i = _activeFragments.Count - 1; i >= 0; i--)
            {
                if (_activeFragments[i] != null)
                {
                    _activeFragments[i].ForceRecycle();
                }
            }
            _activeFragments.Clear();
        }

        private void HandleFragmentExpired(FragmentController frag)
        {
            _activeFragments.Remove(frag);
            if (frag != null && frag.gameObject.activeSelf)
            {
                _fragmentPool.Release(frag);
            }
        }

        private TowerBlock CreateTowerBlock()
        {
            if (towerBlockPrefab != null)
            {
                return Instantiate(towerBlockPrefab, towerContainer);
            }

            var go = new GameObject("TowerBlock");
            go.transform.SetParent(towerContainer, false);
            return go.AddComponent<TowerBlock>();
        }

        private FragmentController CreateFragment()
        {
            if (fragmentPrefab != null)
            {
                FragmentController f = Instantiate(fragmentPrefab, fragmentsContainer);
                int fragLayer = LayerMask.NameToLayer("Fragment");
                if (fragLayer >= 0) f.gameObject.layer = fragLayer;
                return f;
            }

            var go = new GameObject("CutFragment");
            go.transform.SetParent(fragmentsContainer, false);
            int layer = LayerMask.NameToLayer("Fragment");
            if (layer >= 0) go.layer = layer;
            return go.AddComponent<FragmentController>();
        }

        private MovingBlock CreateRuntimeMovingBlock()
        {
            var go = new GameObject("MovingBlock");
            go.transform.SetParent(towerContainer, false);
            return go.AddComponent<MovingBlock>();
        }
    }
}
