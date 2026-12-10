using StackTowerRush.Data;

namespace StackTowerRush.Core
{
    /// <summary>
    /// Implemented by subsystems that respond to guarded game state changes.
    /// </summary>
    public interface IGameStateListener
    {
        void OnGameStateChanged(GameState previousState, GameState newState);
    }
}
