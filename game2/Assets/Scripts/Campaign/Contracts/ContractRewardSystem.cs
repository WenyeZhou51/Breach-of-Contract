/// <summary>
/// The payout formula for a contract. The contract board and the completion
/// screen both call this so the advertised fee is the fee that gets paid.
/// </summary>
public class ContractRewardSystem
{
    public int CalculateGold(ContractDefinition contract)
    {
        if (contract == null)
        {
            return 0;
        }

        return contract.EnemyCount * contract.GoldPerEnemy;
    }
}
