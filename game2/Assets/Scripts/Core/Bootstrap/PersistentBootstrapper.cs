using System;
using TreeEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PersistentBootstrapper : MonoBehaviour
{
    public static PersistentBootstrapper Instance { get; private set; }

    public GameStateManager GameStateManager { get; private set; }
    public ApplicationFlowController ApplicationFlowController { get; private set; }

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        InitialiseServices();
        SceneManager.LoadScene("MainMenu");
        GameStateManager.ChangeState(GameState.MainMenu);
    }

    private void InitialiseServices()
    {
        GameStateManager = new GameStateManager();
        ApplicationFlowController = new ApplicationFlowController(GameStateManager);
    }
}
