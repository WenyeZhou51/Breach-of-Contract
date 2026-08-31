using System;
using System.Collections.Generic;

/// <summary>
/// Sequences the end of a contract: record what came home, pay out, roll quirks,
/// then hand control back to the macro flow.
/// </summary>
public class ContractResolutionManager
{
    private readonly GameStateManager gameStateManager;
    private readonly CampaignRegistry campaignRegistry;
    private readonly RosterSnapshotSystem rosterSnapshotSystem;
    private readonly QuirkRollSystem quirkRollSystem;
    private readonly ContractRewardSystem contractRewardSystem;
    private readonly RewardManager rewardManager;
    private readonly PlayerRoster playerRoster;
    private readonly ApplicationFlowController applicationFlowController;
    private readonly ExperienceSystem experienceSystem;

    public event Action<ContractResultData> OnContractResolved;

    public ContractResolutionManager(
        GameStateManager gameStateManager,
        CampaignRegistry campaignRegistry,
        RosterSnapshotSystem rosterSnapshotSystem,
        QuirkRollSystem quirkRollSystem,
        ContractRewardSystem contractRewardSystem,
        RewardManager rewardManager,
        PlayerRoster playerRoster,
        ApplicationFlowController applicationFlowController,
        ExperienceSystem experienceSystem)
    {
        this.gameStateManager = gameStateManager;
        this.campaignRegistry = campaignRegistry;
        this.rosterSnapshotSystem = rosterSnapshotSystem;
        this.quirkRollSystem = quirkRollSystem;
        this.contractRewardSystem = contractRewardSystem;
        this.rewardManager = rewardManager;
        this.playerRoster = playerRoster;
        this.applicationFlowController = applicationFlowController;
        this.experienceSystem = experienceSystem;
    }

    public void Resolve(bool victory)
    {
        ContractResultData result = new ContractResultData
        {
            Contract = campaignRegistry.SelectedContract,
            Victory = victory
        };

        if (!victory)
        {
            campaignRegistry.LastResult = result;
            gameStateManager.ChangeState(GameState.Defeat);
            OnContractResolved?.Invoke(result);
            return;
        }

        rewardManager.StartReward();

        result.Casualties.AddRange(rosterSnapshotSystem.Capture(playerRoster.Roster));
        AwardExperience(result);
        result.GoldEarned = contractRewardSystem.CalculateGold(result.Contract);

        IReadOnlyList<string> quirkDeployed = campaignRegistry.HasCampaign
            ? campaignRegistry.Campaign.DeployedRosterIds
            : System.Array.Empty<string>();
        bool filterQuirks = quirkDeployed.Count > 0;

        foreach (RosterMemberData member in campaignRegistry.Roster)
        {
            if (filterQuirks && !IsDeployed(quirkDeployed, member.Id))
            {
                continue;
            }

            QuirkDefinition quirk = quirkRollSystem.TryRollQuirk(member);
            if (quirk != null)
            {
                result.QuirksGained.Add(new QuirkAwardData(member, quirk));
            }
        }

        campaignRegistry.LastResult = result;
        gameStateManager.ChangeState(GameState.ContractComplete);
        OnContractResolved?.Invoke(result);
    }

    private void AwardExperience(ContractResultData result)
    {
        if (experienceSystem == null || playerRoster == null)
        {
            return;
        }

        IReadOnlyList<string> deployedIds = campaignRegistry.HasCampaign
            ? campaignRegistry.Campaign.DeployedRosterIds
            : System.Array.Empty<string>();
        bool filterDeployed = deployedIds.Count > 0;

        foreach (Unit unit in playerRoster.Roster)
        {
            if (unit == null ||
                unit.IsDecoy ||
                unit.Team != Team.Player ||
                unit.healthComponent.CurrentHealth <= 0)
            {
                continue;
            }

            RosterMemberData member = campaignRegistry.FindMember(unit.RosterId);
            if (member == null)
            {
                continue;
            }

            if (filterDeployed && !IsDeployed(deployedIds, member.Id))
            {
                continue;
            }

            result.ExperienceGained.Add(experienceSystem.Award(member, unit.KillsThisCombat));
        }
    }

    private static bool IsDeployed(IReadOnlyList<string> deployedIds, string rosterId)
    {
        for (int i = 0; i < deployedIds.Count; i++)
        {
            if (deployedIds[i] == rosterId)
            {
                return true;
            }
        }

        return false;
    }

    public void CompleteContract()
    {
        applicationFlowController.CompleteContract();
    }

    public void AbandonRun()
    {
        applicationFlowController.ReturnToMainMenu();
    }
}
