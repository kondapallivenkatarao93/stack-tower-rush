using System;
using StackTowerRush.Data;
using UnityEngine;

namespace StackTowerRush.Core
{
    /// <summary>
    /// Owns the authoritative GameState and enforces valid state transitions.
    /// </summary>
    public class GameStateController : MonoBehaviour
    {
        [SerializeField] private GameState initialState = GameState.MainMenu;

        private GameState _stateBeforePause = GameState.Playing;

        public GameState CurrentState { get; private set; }

        public event Action<GameState, GameState> OnStateChanged;

        private void Awake()
        {
            CurrentState = initialState;
        }

        /// <summary>
        /// Sets the initial state directly at scene bootstrap without transition guards.
        /// </summary>
        public void ForceSetState(GameState state)
        {
            GameState prev = CurrentState;
            CurrentState = state;
            if (state != GameState.Paused)
            {
                _stateBeforePause = state;
            }

            if (prev != state)
            {
                OnStateChanged?.Invoke(prev, state);
            }
        }

        public bool CanTransition(GameState from, GameState to)
        {
            if (from == to) return false;

            switch (from)
            {
                case GameState.MainMenu:
                    return to == GameState.Playing;

                case GameState.Playing:
                    return to == GameState.Dropping
                        || to == GameState.Paused
                        || to == GameState.GameOver
                        || to == GameState.MainMenu;

                case GameState.Dropping:
                    return to == GameState.Resolving
                        || to == GameState.Paused
                        || to == GameState.GameOver
                        || to == GameState.Playing;

                case GameState.Resolving:
                    return to == GameState.Playing
                        || to == GameState.GameOver
                        || to == GameState.MainMenu;

                case GameState.Paused:
                    return to == _stateBeforePause
                        || to == GameState.Playing
                        || to == GameState.MainMenu;

                case GameState.GameOver:
                    return to == GameState.Playing
                        || to == GameState.MainMenu;

                default:
                    return false;
            }
        }

        public bool TryTransition(GameState nextState)
        {
            if (!CanTransition(CurrentState, nextState))
            {
                return false;
            }

            GameState prev = CurrentState;
            if (nextState == GameState.Paused)
            {
                _stateBeforePause = prev;
            }

            CurrentState = nextState;
            OnStateChanged?.Invoke(prev, nextState);
            return true;
        }

        public bool TryResumeFromPause()
        {
            if (CurrentState != GameState.Paused) return false;
            GameState target = _stateBeforePause == GameState.Paused ? GameState.Playing : _stateBeforePause;
            return TryTransition(target);
        }
    }
}
