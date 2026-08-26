using System;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;

public class GameStateManager
{
    public GameState CurrentState { get; private set; }

    public event Action<GameState> StateChanged;

    public void ChangeState(GameState newState)
    {
        if (CurrentState == newState)
        {
            return;
        }

        CurrentState = newState;

        StateChanged?.Invoke(newState);
    }
}
