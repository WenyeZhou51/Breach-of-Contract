using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button quitButton;

    private ApplicationFlowController applicationFlowController;

    public void Awake()
    {
        newGameButton.onClick.AddListener(OnNewGamePressed);
        quitButton.onClick.AddListener(OnQuitGamePressed);
    }

    public void Initialise(ApplicationFlowController applicationFlowController)
    {
        this.applicationFlowController = applicationFlowController;
    }

    public void OnNewGamePressed()
    {
        applicationFlowController.StartNewGame();
    }

    public void OnQuitGamePressed()
    {
        Debug.Log("QUIT!");

        Application.Quit();
    }
}
