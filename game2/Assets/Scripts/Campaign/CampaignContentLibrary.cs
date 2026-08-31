using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Single content entry point for the macro layer, so PersistentBootstrapper
/// only needs one serialised reference to build the whole campaign graph.
/// </summary>
[CreateAssetMenu(fileName = "CampaignContentLibrary", menuName = "Libraries/CampaignContentLibrary")]
public class CampaignContentLibrary : ScriptableObject
{
    [Header("Starting Squad")]
    public UnitDefinition StartingUnitDefinition;
    public int StartingRosterSize = 4;
    public int StartingGold = 40;

    [Tooltip("One item per starting roster slot, in order. Slots past the end start empty.")]
    public List<ItemDefinition> StartingLoadout = new List<ItemDefinition>();

    [Header("Content")]
    public QuirkLibrary Quirks;
    public ShopDefinition Shop;
    public ContractLibrary Contracts;
    public CampaignSettingsDefinition Settings;
}
