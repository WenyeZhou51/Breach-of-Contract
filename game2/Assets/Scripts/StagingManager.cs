using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;
using System;

public class StagingManager
{
    private readonly AbilityValidator abilityValidator;
    private readonly UnitSelectionController unitSelectionController;

    // shift to staging system
    private readonly UnitRegistry unitRegistry;
    private readonly GridRegistry gridRegistry;
    private readonly ChunkManager chunkManager;

    private bool canContinue;

    public event Action<bool> OnCanContinueChanged;
    public event Action OnStagingComplete;

    public StagingManager(AbilityValidator abilityValidator, 
        UnitSelectionController unitSelectionController,
        UnitRegistry unitRegistry,
        GridRegistry gridRegistry,
        ChunkManager chunkManager)
    {
        this.abilityValidator = abilityValidator;
        this.unitSelectionController = unitSelectionController;
        this.unitRegistry = unitRegistry;
        this.gridRegistry = gridRegistry;
        this.chunkManager = chunkManager;
    }

    public void StartStaging()
    {
        abilityValidator.SetStagingRules();
        unitSelectionController.Enable();
    }

    public void CompleteStaging()
    {
        unitSelectionController.Disable();
        OnStagingComplete?.Invoke();
    }

    public void RefreshCanContinue(Unit unit)
    {
        bool newValue = UnitsReady();

        if (newValue == canContinue)
        {
            return;
        }

        canContinue = newValue;
        OnCanContinueChanged?.Invoke(canContinue);
    }

    public bool UnitsReady() // create stagingsystem potentially
    {
        IReadOnlyList<Unit> playerUnits = unitRegistry.GetUnitsInTeam(Team.Player);

        foreach (Unit unit in playerUnits)
        {
            if (!gridRegistry.TryGetTile(unit.GridPos, out TileData tileData))
            {
                Debug.LogError($"Unit gridPos not aligned with gridRegistry tiledata");
            }

            if (tileData.ParentChunk != chunkManager.GetCurrentChunk())
            {
                return false;
            }
        }

        return true;
    }
}
