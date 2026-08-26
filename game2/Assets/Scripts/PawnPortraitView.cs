using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.EventSystems.EventTrigger;

public class PawnPortraitView : MonoBehaviour
{
    [SerializeField] private Image frameImage;
    [SerializeField] private Image portrait;
    [SerializeField] private Button button;

    [SerializeField] private Color normalColor;
    [SerializeField] private Color inspectedColor;

    public Unit Unit { get; private set; }

    public event Action<Unit> OnPortraitClicked;

    public void Initialise(Unit unit)
    {
        Unit = unit;

        button.onClick.AddListener(OnClicked);
    }

    private void OnClicked()
    {
        OnPortraitClicked?.Invoke(Unit);
    }

    public void SetInspected(bool inspected)
    {
        frameImage.color = inspected ? inspectedColor : normalColor;
    }

}
