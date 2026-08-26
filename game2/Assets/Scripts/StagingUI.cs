using Unity.VisualScripting;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System;

public class StagingUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup UICanvas;
    [SerializeField] private Button continueButton;

    public event Action OnStagingContinuePressed;

    public void Awake()
    {
        continueButton.onClick.AddListener(OnContinuePressed);
    }

    public void UpdateContinueButton(bool value)
    {
        continueButton.interactable = value;
    }

    private void OnContinuePressed()
    {
        OnStagingContinuePressed?.Invoke();
    }

    public void Show()
    {
        UICanvas.alpha = 1;
        UICanvas.interactable = true;
        UICanvas.blocksRaycasts = true;
    }

    public void Hide()
    {
        UICanvas.alpha = 0;
        UICanvas.interactable = false;
        UICanvas.blocksRaycasts = false;
    }

    public void OnStateChanged(GameState state)
    {
        if (state == GameState.Staging)
        {
            Show();
        }
        else
        {
            Hide();
        }
    }
}
