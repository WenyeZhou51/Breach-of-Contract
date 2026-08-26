using JetBrains.Annotations;
using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenu: MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button saveQuitButton;

    public void Awake()
    {
        resumeButton.onClick.AddListener(OnResumePressed);
        settingsButton.onClick.AddListener(OnSettingsPressed);
        saveQuitButton.onClick.AddListener(OnSaveQuitPressed);
    }

    public void OnResumePressed()
    {
        
    }

    public void OnSettingsPressed()
    {

    }

    public void OnSaveQuitPressed()
    {

    }

    public void OnMenuChanged(MenuType menuType)
    {
        Debug.Log($"onmenuchanged triggered: {menuType}");
        if (menuType == MenuType.PauseMenu)
        {
            Show();
        }
        else
        {
            Hide();
        }
    }

    public void Show()
    {
        canvasGroup.alpha = 1;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
    }

    public void Hide()
    {
        canvasGroup.alpha = 0;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }
}
