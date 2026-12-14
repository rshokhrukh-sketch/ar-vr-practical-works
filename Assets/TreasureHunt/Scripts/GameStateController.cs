using System;
using UnityEngine;

namespace TreasureHunt
{
    public enum GameState { Ready, Scanning, Placement, Playing, Paused, Win, GameOver }

    /// <summary>Конечный автомат состояний игры с проверкой допустимых переходов.</summary>
    public class GameStateController : MonoBehaviour
    {
        public GameState State { get; private set; } = GameState.Ready;
        public event Action<GameState, GameState> Changed;

        public bool Is(GameState s) => State == s;

        public bool TrySet(GameState next)
        {
            if (!Allowed(State, next))
            {
                Debug.LogWarning($"[State] недопустимый переход {State} → {next}");
                return false;
            }
            var prev = State;
            State = next;
            Debug.Log($"[State] {prev} → {next}");
            Changed?.Invoke(prev, next);
            return true;
        }

        static bool Allowed(GameState from, GameState to)
        {
            if (from == to) return false;
            switch (to)
            {
                case GameState.Scanning: return from == GameState.Ready || from == GameState.Placement;
                case GameState.Placement: return from == GameState.Scanning;
                case GameState.Playing: return from == GameState.Placement || from == GameState.Paused || from == GameState.Win || from == GameState.GameOver;
                case GameState.Paused: return from == GameState.Playing;
                case GameState.Win:
                case GameState.GameOver: return from == GameState.Playing;
                case GameState.Ready: return true;
                default: return false;
            }
        }
    }
}
