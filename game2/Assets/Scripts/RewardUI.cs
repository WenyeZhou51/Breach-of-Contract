using UnityEngine;
using UnityEngine.UI;
using System;

public class RewardUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup UICanvas;
    [SerializeField] private Button continueButton;

    public event Action OnRewardContinuePressed;

    public void Awake()
    {
        continueButton.onClick.AddListener(OnContinuePressed);
    }

    private void OnContinuePressed()
    {
        OnRewardContinuePressed?.Invoke();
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
        if (state == GameState.Reward)
        {
            Show();
        }
        else
        {
            Hide();
        }
    }
}
