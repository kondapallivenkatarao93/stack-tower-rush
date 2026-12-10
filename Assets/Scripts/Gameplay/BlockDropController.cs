using StackTowerRush.Audio;
using StackTowerRush.Core;
using StackTowerRush.Data;
using StackTowerRush.Effects;
using UnityEngine;

namespace StackTowerRush.Gameplay
{
    /// <summary>
    /// Converts validated single-tap input into a guarded block drop and triggers landing resolution.
    /// </summary>
    public class BlockDropController : MonoBehaviour
    {
        [SerializeField] private GameSettings settings;
        [SerializeField] private GameStateController stateController;
        [SerializeField] private InputController inputController;
        [SerializeField] private TowerManager towerManager;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private VFXManager vfxManager;

        private bool _dropLockedForLayer;

        private void OnEnable()
        {
            if (inputController != null)
            {
                inputController.OnDropTap += HandleDropTap;
            }
        }

        private void OnDisable()
        {
            if (inputController != null)
            {
                inputController.OnDropTap -= HandleDropTap;
            }
        }

        public void ResetForNewLayer()
        {
            _dropLockedForLayer = false;
        }

        /// <summary>
        /// Programmatic drop trigger (also used by PlayMode tests).
        /// </summary>
        public bool TryTriggerDrop()
        {
            if (_dropLockedForLayer) return false;
            if (stateController == null || stateController.CurrentState != GameState.Playing) return false;
            if (towerManager == null || towerManager.ActiveMovingBlock == null) return false;

            MovingBlock activeBlock = towerManager.ActiveMovingBlock;
            if (!activeBlock.IsMoving || activeBlock.IsDropping) return false;

            if (!stateController.TryTransition(GameState.Dropping))
            {
                return false;
            }

            _dropLockedForLayer = true;
            float blockHeight = settings != null ? settings.blockHeight : 0.3f;
            float dropDuration = settings != null ? settings.dropDuration : 0.06f;
            float targetY = towerManager.TopBlockCenter.y + blockHeight;

            audioManager?.PlayTap();
            audioManager?.PlayBlockDrop();
            vfxManager?.PlayBlockDropEffect(activeBlock.transform.position, activeBlock.BlockColor);

            activeBlock.BeginDrop(targetY, dropDuration, HandleBlockLanded);
            return true;
        }

        private void HandleDropTap()
        {
            TryTriggerDrop();
        }

        private void HandleBlockLanded(MovingBlock block)
        {
            if (stateController != null && stateController.CurrentState == GameState.Dropping)
            {
                stateController.TryTransition(GameState.Resolving);
            }

            towerManager?.ResolveDroppedBlock(block);
        }
    }
}
