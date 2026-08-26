using UnityEngine;

public class MainMenuBootstrapper : MonoBehaviour
{
    [SerializeField] private MainMenu mainMenu;

    private void Start()
    {
        mainMenu.Initialise(PersistentBootstrapper.Instance.ApplicationFlowController);
    }
}
