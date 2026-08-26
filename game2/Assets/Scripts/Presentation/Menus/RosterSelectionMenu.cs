using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;

public class RosterSelectionMenu : MonoBehaviour
{
    // split script into components

    private RosterSelectionController rosterSelectionController;

    // General
    [SerializeField] private CanvasGroup menuCanvas;
    [SerializeField] private Button startButton;
    [SerializeField] private Button selectButton;
    [SerializeField] private TMP_Text selectButtonText;
    [SerializeField] private TMP_Text selectedCountText;

    // Candidate panel
    [SerializeField] private PawnCardView pawnCardPrefab;
    [SerializeField] private Transform cardContainer;

    // Stats panel
    [SerializeField] private CanvasGroup statsCanvas;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text maxHpText;
    [SerializeField] private TMP_Text visionText;
    [SerializeField] private TMP_Text initiativeText;
    [SerializeField] private TMP_Text movementRangeText;

    private readonly List<PawnCardView> spawnedCards = new List<PawnCardView>();

    public void Awake()
    {
        startButton.onClick.AddListener(OnStartPressed);
        selectButton.onClick.AddListener(OnToggleSelectPressed);
    }

    public void Initialise(RosterSelectionController rosterSelectionController)
    {
        this.rosterSelectionController = rosterSelectionController;

        ShowCandidates(rosterSelectionController.GetCandidates());
    }

    private void ShowCandidates(IReadOnlyList<UnitSpawnData> candidateList)
    {
        ClearCandidates();

        foreach (UnitSpawnData candidate in candidateList)
        {
            PawnCardView cardView = Instantiate(pawnCardPrefab, cardContainer);
            cardView.Initialise(candidate);
            cardView.OnPawnClicked += OnPawnCardClicked;

            spawnedCards.Add(cardView);
        }
    }

    private void ClearCandidates()
    {
        foreach (PawnCardView card in spawnedCards)
        {
            Destroy(card.gameObject);
        }

        spawnedCards.Clear();
    }

    private void OnPawnCardClicked(UnitSpawnData entry)
    {
        rosterSelectionController.InspectCandidate(entry);
        RefreshMenuVisuals();
    }

    private void OnStartPressed()
    {
        rosterSelectionController.RosterConfirmed();
    }

    private void OnToggleSelectPressed()
    {
        bool changed = rosterSelectionController.ToggleSelection(rosterSelectionController.CurrentInspectedCandidate);

        if (changed)
        {
            RefreshMenuVisuals();
        }
    }

    private void RefreshMenuVisuals()
    {
        RefreshStatsPanel();
        RefreshInspectionVisuals();
        RefreshSelectionVisuals();
    }

    private void RefreshInspectionVisuals()
    {
        foreach (PawnCardView card in spawnedCards)
        {
            card.SetInspected(card.Entry == rosterSelectionController.CurrentInspectedCandidate);
        }
    }

    private void RefreshSelectionVisuals()
    {
        foreach (PawnCardView card in spawnedCards)
        {
            card.SetSelected(rosterSelectionController.IsSelected(card.Entry));
        }

        bool selected = rosterSelectionController.IsSelected(rosterSelectionController.CurrentInspectedCandidate);

        selectButtonText.text = selected ? "Deselect" : "Select";
        selectedCountText.text = $"{rosterSelectionController.GetSelectedCount()}/{rosterSelectionController.GetSelectionLimit()}";
    }

    public void RefreshStatsPanel()
    {
        statsCanvas.alpha = 1f;
        statsCanvas.interactable = true;
        statsCanvas.blocksRaycasts = true;

        nameText.text = $"Name: {rosterSelectionController.CurrentInspectedCandidate.Name}";
        maxHpText.text = $"MaxHp: {rosterSelectionController.CurrentInspectedCandidate.MaxHealth.ToString()}";
        visionText.text = $"Vision: {rosterSelectionController.CurrentInspectedCandidate.Vision.ToString()}";
        initiativeText.text = $"Initiative: {rosterSelectionController.CurrentInspectedCandidate.Initiative.ToString()}";
        movementRangeText.text = $"MovementRange: {rosterSelectionController.CurrentInspectedCandidate.MovementRange.ToString()}";
    }

    public void Show()
    {
        menuCanvas.alpha = 1;
        menuCanvas.interactable = true;
        menuCanvas.blocksRaycasts = true;
    }

    public void Hide()
    {
        menuCanvas.alpha = 0;
        menuCanvas.interactable = false;
        menuCanvas.blocksRaycasts = false;
    }
}
