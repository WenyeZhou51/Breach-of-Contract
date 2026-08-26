using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PawnCardView : MonoBehaviour
{
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image portrait;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text classText;
    [SerializeField] private Button button;

    [SerializeField] private Color normalColor;
    [SerializeField] private Color inspectedColor;

    public UnitSpawnData Entry { get; private set; }

    public event Action<UnitSpawnData> OnPawnClicked;

    public void Initialise(UnitSpawnData entry)
    {
        Entry = entry;

        nameText.text = entry.Name;
        classText.text = entry.Definition.ClassName;

        button.onClick.AddListener(OnClicked);
    }

    private void OnClicked()
    {
        OnPawnClicked?.Invoke(Entry);
    }

    public void SetInspected(bool inspected)
    {
        backgroundImage.color = inspected ? inspectedColor : normalColor;
    }

    public void SetSelected(bool selected)
    {
        
    }
}
