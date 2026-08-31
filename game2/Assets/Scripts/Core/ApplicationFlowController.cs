using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Drives the macro loop across scenes: main menu -> Cybercity -> a contract ->
/// back to Cybercity. Combat's own loop stays inside RunManager.
/// </summary>
public class ApplicationFlowController
{
    private readonly GameStateManager gameStateManager;
    private readonly CampaignRegistry campaignRegistry;
    private readonly CampaignGenerator campaignGenerator;
    private readonly BankSystem bankSystem;
    private readonly ContractPrepSystem contractPrepSystem;

    public ApplicationFlowController(
        GameStateManager gameStateManager,
        CampaignRegistry campaignRegistry,
        CampaignGenerator campaignGenerator,
        BankSystem bankSystem,
        ContractPrepSystem contractPrepSystem)
    {
        this.gameStateManager = gameStateManager;
        this.campaignRegistry = campaignRegistry;
        this.campaignGenerator = campaignGenerator;
        this.bankSystem = bankSystem;
        this.contractPrepSystem = contractPrepSystem;
    }

    public void StartNewGame()
    {
        campaignRegistry.SetCampaign(campaignGenerator.GenerateCampaign());
        EnterTown();
    }

    public void EnterTown()
    {
        gameStateManager.ChangeState(GameState.Town);
        SceneManager.LoadScene(SceneNames.Town);
    }

    public void StartContract(ContractDefinition contract)
    {
        if (contract == null)
        {
            Debug.LogError("Tried to start a contract with no definition.");
            return;
        }

        campaignRegistry.SelectedContract = contract;
        contractPrepSystem?.EnsureDefaultSelection();
        gameStateManager.ChangeState(GameState.LoadingRun);
        SceneManager.LoadScene(SceneNames.Run);
    }

    /// <summary>
    /// Called from the contract complete screen. A finished job is one day gone,
    /// so the bank settles before the squad walks back into town.
    /// </summary>
    public void CompleteContract()
    {
        ContractResultData result = campaignRegistry.LastResult;
        if (result != null && result.Victory)
        {
            campaignRegistry.AddGold(result.GoldEarned);
            campaignRegistry.RecordContractCompleted();
        }

        bankSystem.AdvanceDay();
        EnterTown();
    }

    public void ReturnToMainMenu()
    {
        campaignRegistry.Clear();
        gameStateManager.ChangeState(GameState.MainMenu);
        SceneManager.LoadScene(SceneNames.MainMenu);
    }
}
