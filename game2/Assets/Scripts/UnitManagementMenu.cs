using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UnitManagementMenu : MonoBehaviour
{
    private UnitManagementController unitManagementController;

    // General
    [SerializeField] private CanvasGroup menuCanvas;

    // Roster bar
    [SerializeField] private PawnPortraitView portraitPrefab;
    [SerializeField] private Transform portraitContainer;

    /* Stats panel
    [SerializeField] private CanvasGroup statsCanvas;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text maxHpText;
    [SerializeField] private TMP_Text visionText;
    [SerializeField] private TMP_Text initiativeText;
    [SerializeField] private TMP_Text movementRangeText;*/

    // Pawn model

    // Leveling 
    [SerializeField] private TMP_Text unitLevelText;
    [SerializeField] private TMP_Text ppProgressText;
    [SerializeField] private TMP_Text unallocatedPointsText;
    [SerializeField] private Button allocatePointButton;

    private readonly List<PawnPortraitView> spawnedPortraits = new List<PawnPortraitView>();

    public void Initialise(UnitManagementController unitManagementController)
    {
        this.unitManagementController = unitManagementController;

        allocatePointButton.onClick.AddListener(OnPointAllocateButtonClicked);
    }

    public void BuildRosterBar(IReadOnlyList<Unit> units)
    {
        ClearRoster();

        foreach (Unit unit in units)
        {
            PawnPortraitView portrait = Instantiate(portraitPrefab, portraitContainer);
            portrait.Initialise(unit);
            portrait.OnPortraitClicked += OnPawnPortraitClicked;

            spawnedPortraits.Add(portrait);
        }
    }

    private void ClearRoster()
    {
        foreach (PawnPortraitView child in spawnedPortraits)
        {
            Destroy(child.gameObject);
        }

        spawnedPortraits.Clear();
    }

    private void OnPawnPortraitClicked(Unit unit)
    {
        unitManagementController.InspectUnit(unit);
        RefreshMenuVisuals();
    }

    private void OnPointAllocateButtonClicked()
    {
        unitManagementController.AllocatePoint();
        RefreshMenuVisuals();
    }

    private void RefreshMenuVisuals()
    {
        //RefreshStatsPanel();
        RefreshInspectionVisuals();
        RefreshLevelVisuals();
    }

    private void RefreshInspectionVisuals()
    {
        foreach (PawnPortraitView portrait in spawnedPortraits)
        {
            portrait.SetInspected(portrait.Unit == unitManagementController.CurrentInspectedUnit);
        }
    }

    /*
    private void RefreshStatsPanel()
    {
        statsCanvas.alpha = 1f;
        statsCanvas.interactable = true;
        statsCanvas.blocksRaycasts = true;

        nameText.text = $"Name: {currentInspectedUnit.Name}";
        maxHpText.text = $"MaxHp: {currentInspectedUnit.healthComponent.MaxHealth.ToString()}";
        visionText.text = $"Vision: {currentInspectedUnit.Vision.ToString()}";
        initiativeText.text = $"Initiative: {currentInspectedUnit.Initiative.ToString()}";
        movementRangeText.text = $"MovementRange: {currentInspectedUnit.MovementRange.ToString()}";
    }*/

    private void RefreshLevelVisuals()
    {
        ProgressionDisplayData progressData = unitManagementController.GetProgressionDisplayData(unitManagementController.CurrentInspectedUnit);

        unitLevelText.text = $"Level: {progressData.Level}";
        ppProgressText.text = $"Progress: {progressData.CurrentPoints}/{progressData.PointsRequired}";
        unallocatedPointsText.text = $"Unallocated: {progressData.UnallocatedPoints}";
    }

    public void Show()
    {
        RefreshMenuVisuals();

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
