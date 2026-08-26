using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public class ApplicationFlowController
{
    private readonly GameStateManager gameStateManager;

    public ApplicationFlowController(GameStateManager gameStateManager)
    {
        this.gameStateManager = gameStateManager;
    }

    public void StartNewGame()
    {
        gameStateManager.ChangeState(GameState.LoadingRun);

        SceneManager.LoadScene("Run");
    }
}
