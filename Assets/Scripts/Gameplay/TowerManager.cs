using System;
using StackTowerRush.Data;
using UnityEngine;

namespace StackTowerRush.Gameplay
{
    /// <summary>
    /// Manages the active tower stack, foundation alignment, block landing resolution, and tower reset.
    /// </summary>
    public class TowerManager : MonoBehaviour
    {
        [SerializeField] private GameSettings settings;
        [SerializeField] private BlockSpawner spawner;
        [SerializeField] private DifficultyManager difficultyManager;
        [SerializeField] private Transform towerBaseTransform;

        private Vector3 _topBlockCenter;
        private Vector2 _topBlockSizeXZ;
        private int _currentLayerIndex;
        private MovingBlock _activeMovingBlock;

        public Vector3 TopBlockCenter => _topBlockCenter;
        public Vector2 TopBlockSizeXZ => _topBlockSizeXZ;
        public int CurrentLayerIndex => _currentLayerIndex;
        public MovingBlock ActiveMovingBlock => _activeMovingBlock;

        public event Action<BlockPlacementResult> OnBlockResolved;
        public event Action<Vector3, Color> OnTowerMissed;
        public event Action<Vector3, int> OnCollectiblePickedUp;

        public void ApplySkin(SkinDefinition skin)
        {
            spawner?.SetSkin(skin);
        }

        public void ResetTower()
        {
            if (settings == null)
            {
                settings = Resources.Load<GameSettings>("GameSettings");
            }

            spawner?.ResetAll();
            _activeMovingBlock = null;
            _currentLayerIndex = 0;

            float w = settings != null ? settings.initialBlockWidth : 3.0f;
            float h = settings != null ? settings.blockHeight : 0.3f;
            float d = settings != null ? settings.initialBlockDepth : 2.0f;
            float bevel = settings != null ? settings.blockBevelSize : 0.042f;

            Vector3 baseTop = towerBaseTransform != null ? towerBaseTransform.position : Vector3.zero;
            // Layer 0 rests cleanly on the circular platform top (y = baseTop.y + h * 0.5)
            _topBlockCenter = new Vector3(baseTop.x, baseTop.y + h * 0.5f, baseTop.z);
            _topBlockSizeXZ = new Vector2(w, d);

            spawner?.SpawnPlacedBlock(0, _topBlockCenter, _topBlockSizeXZ, h, bevel, false);
        }

        public void SpawnNextMovingBlock()
        {
            if (spawner == null || settings == null) return;

            _currentLayerIndex++;
            float speed = difficultyManager != null
                ? difficultyManager.GetSpeedForLayer(_currentLayerIndex)
                : settings.baseMoveSpeed;

            MoveAxis axis = (_currentLayerIndex % 2 == 1) ? MoveAxis.X : MoveAxis.Z;
            float activeDim = axis == MoveAxis.X ? _topBlockSizeXZ.x : _topBlockSizeXZ.y;
            float halfRange = activeDim + settings.moveBoundsPadding;

            Vector3 spawnAnchor = new Vector3(
                _topBlockCenter.x,
                _topBlockCenter.y + settings.blockHeight + settings.spawnHeightOffset,
                _topBlockCenter.z);

            _activeMovingBlock = spawner.SpawnMovingBlock(
                _currentLayerIndex,
                spawnAnchor,
                _topBlockSizeXZ,
                settings.blockHeight,
                settings.blockBevelSize,
                halfRange,
                speed);

            if (settings.collectibleSpawnEveryNLayers > 0
                && _currentLayerIndex % settings.collectibleSpawnEveryNLayers == 0)
            {
                spawner.TrySpawnCollectible(
                    new Vector3(_topBlockCenter.x, _topBlockCenter.y + settings.blockHeight, _topBlockCenter.z),
                    settings.blockHeight,
                    settings.collectibleGemReward);
            }
        }

        public void ReviveFromCurrentTop()
        {
            // Keep current top tower state intact, clear any stray moving block, and re-spawn current layer
            spawner?.HideMovingBlock();
            _activeMovingBlock = null;
            if (_currentLayerIndex > 0)
            {
                _currentLayerIndex--;
            }

            SpawnNextMovingBlock();
        }

        public void ResolveDroppedBlock(MovingBlock droppedBlock)
        {
            if (droppedBlock == null || settings == null) return;

            BlockPlacementResult result = BlockSlicingSystem.CalculatePlacement(
                _currentLayerIndex,
                droppedBlock.Axis,
                _topBlockCenter,
                _topBlockSizeXZ,
                droppedBlock.transform.position,
                droppedBlock.SizeXZ,
                settings.blockHeight,
                settings.perfectThreshold,
                settings.goodOverlapRatio,
                settings.minValidOverlap,
                droppedBlock.BlockColor);

            spawner.HideMovingBlock();
            _activeMovingBlock = null;

            if (result.Quality == PlacementQuality.Missed)
            {
                spawner.SpawnFragment(
                    _currentLayerIndex,
                    result.FragmentPosition,
                    result.FragmentSize,
                    settings.blockHeight,
                    settings.blockBevelSize,
                    result.FragmentImpulseDirection,
                    settings.fragmentOutwardImpulse * 0.6f,
                    0.2f,
                    settings.fragmentTorque * 0.6f,
                    settings.fragmentLifetime);

                OnTowerMissed?.Invoke(result.PlacedPosition, result.BlockColor);
                return;
            }

            // Update authoritative top block bounds
            _topBlockCenter = result.PlacedPosition;
            _topBlockSizeXZ = result.RemainingSize;

            spawner.SpawnPlacedBlock(
                _currentLayerIndex,
                result.PlacedPosition,
                result.RemainingSize,
                settings.blockHeight,
                settings.blockBevelSize,
                result.Quality == PlacementQuality.Perfect);

            if (result.HasFragment)
            {
                spawner.SpawnFragment(
                    _currentLayerIndex,
                    result.FragmentPosition,
                    result.FragmentSize,
                    settings.blockHeight,
                    settings.blockBevelSize,
                    result.FragmentImpulseDirection,
                    settings.fragmentOutwardImpulse,
                    settings.fragmentUpwardImpulse,
                    settings.fragmentTorque,
                    settings.fragmentLifetime);
            }

            if (spawner.TryConsumeCollectible(result.PlacedPosition, out Vector3 collectPos, out int gemReward))
            {
                OnCollectiblePickedUp?.Invoke(collectPos, gemReward);
            }

            OnBlockResolved?.Invoke(result);
        }
    }
}
