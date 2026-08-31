using UnityEngine;

[CreateAssetMenu(fileName = "CampaignSettingsDefinition", menuName = "Campaign/CampaignSettingsDefinition")]
public class CampaignSettingsDefinition : ScriptableObject
{
    [Header("Treatment Center")]
    public int HealCost = 10;
    public int QuirkRemovalCost = 10;

    [Header("Bank — Loan")]
    public int LoanPrincipal = 20;
    public int LoanPaymentPerDay = 4;
    public int LoanTermDays = 6;
    public int MaxLoans = 3;

    [Header("Bank — Investment")]
    public int InvestmentPrincipal = 20;
    public int InvestmentPayoutPerDay = 4;
    public int InvestmentTermDays = 6;

    [Header("Job Market")]
    public int HireCost = 70;

    [Header("Contract Prep")]
    public int MaxDeployedUnits = 4;

    [Header("Shop")]
    public int DailyShopOffers = 4;
    public int DailyWeaponOffers = 1;

    [Header("Experience")]
    public int XpToReachLevel2 = 10;
    public float XpGrowth = 1.4f;
    public int XpPerKill = 1;
    public int XpPerMission = 2;

    [Header("Contract Completion")]
    [Range(0f, 1f)]
    public float QuirkChance = 0.2f;
}
