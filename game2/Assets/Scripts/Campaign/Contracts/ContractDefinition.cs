using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ContractDefinition", menuName = "Contracts/ContractDefinition")]
public class ContractDefinition : ScriptableObject
{
    public string ContractName;
    public string Client;
    [TextArea]
    public string Description;

    public ChunkDefinition Map;
    public EncounterDefinition Encounter;

    public int GoldPerEnemy = 30;

    public int EnemyCount
    {
        get
        {
            if (Encounter == null || Encounter.composition == null)
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < Encounter.composition.Count; i++)
            {
                if (Encounter.composition[i] != null)
                {
                    count++;
                }
            }

            return count;
        }
    }

    /// <summary>
    /// Enemy classes and how many of each, for the contract board listing.
    /// </summary>
    public List<KeyValuePair<UnitDefinition, int>> GetEnemyBreakdown()
    {
        List<KeyValuePair<UnitDefinition, int>> breakdown = new List<KeyValuePair<UnitDefinition, int>>();
        if (Encounter == null || Encounter.composition == null)
        {
            return breakdown;
        }

        foreach (UnitDefinition unitDefinition in Encounter.composition)
        {
            if (unitDefinition == null)
            {
                continue;
            }

            int existing = breakdown.FindIndex(entry => entry.Key == unitDefinition);
            if (existing >= 0)
            {
                breakdown[existing] = new KeyValuePair<UnitDefinition, int>(unitDefinition, breakdown[existing].Value + 1);
                continue;
            }

            breakdown.Add(new KeyValuePair<UnitDefinition, int>(unitDefinition, 1));
        }

        return breakdown;
    }
}
