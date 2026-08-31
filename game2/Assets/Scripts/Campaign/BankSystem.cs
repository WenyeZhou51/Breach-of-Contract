using System;
using System.Collections.Generic;

/// <summary>
/// Loans and investments. Both are day-based: the ledger settles once per
/// completed contract, when the squad gets back to Cybercity.
/// </summary>
public class BankSystem
{
    private readonly CampaignRegistry campaignRegistry;
    private readonly CampaignSettingsDefinition settings;

    public event Action LedgerChanged;

    public BankSystem(CampaignRegistry campaignRegistry, CampaignSettingsDefinition settings)
    {
        this.campaignRegistry = campaignRegistry;
        this.settings = settings;
    }

    public int LoanPrincipal => settings != null ? settings.LoanPrincipal : 20;
    public int LoanPaymentPerDay => settings != null ? settings.LoanPaymentPerDay : 4;
    public int LoanTermDays => settings != null ? settings.LoanTermDays : 6;

    public int InvestmentPrincipal => settings != null ? settings.InvestmentPrincipal : 20;
    public int InvestmentPayoutPerDay => settings != null ? settings.InvestmentPayoutPerDay : 4;
    public int InvestmentTermDays => settings != null ? settings.InvestmentTermDays : 6;

    public int OutstandingDebt => SumRemaining(LedgerEntryType.Loan);
    public int PendingReturns => SumRemaining(LedgerEntryType.Investment);
    public int DailyNet => PendingPerDay(LedgerEntryType.Investment) - PendingPerDay(LedgerEntryType.Loan);

    public int MaxLoans => settings != null ? settings.MaxLoans : 3;
    public int OpenLoanCount => CountOpen(LedgerEntryType.Loan);

    public bool CanTakeLoan()
    {
        return campaignRegistry.HasCampaign && OpenLoanCount < MaxLoans;
    }

    public bool TryTakeLoan()
    {
        if (!CanTakeLoan())
        {
            return false;
        }

        campaignRegistry.AddGold(LoanPrincipal);
        campaignRegistry.AddLedgerEntry(new LedgerEntryData(LedgerEntryType.Loan, LoanPaymentPerDay, LoanTermDays));
        LedgerChanged?.Invoke();
        return true;
    }

    public bool CanInvest()
    {
        return campaignRegistry.HasCampaign && campaignRegistry.Gold >= InvestmentPrincipal;
    }

    public bool TryInvest()
    {
        if (!CanInvest())
        {
            return false;
        }

        campaignRegistry.AddGold(-InvestmentPrincipal);
        campaignRegistry.AddLedgerEntry(new LedgerEntryData(LedgerEntryType.Investment, InvestmentPayoutPerDay, InvestmentTermDays));
        LedgerChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Settles every open obligation for one day and rolls the calendar forward.
    /// </summary>
    public void AdvanceDay()
    {
        if (!campaignRegistry.HasCampaign)
        {
            return;
        }

        List<LedgerEntryData> settled = new List<LedgerEntryData>();
        IReadOnlyList<LedgerEntryData> ledger = campaignRegistry.Ledger;

        for (int i = 0; i < ledger.Count; i++)
        {
            LedgerEntryData entry = ledger[i];

            if (entry.Type == LedgerEntryType.Loan)
            {
                campaignRegistry.AddGold(-entry.AmountPerDay);
            }
            else
            {
                campaignRegistry.AddGold(entry.AmountPerDay);
            }

            entry.DaysRemaining--;

            if (entry.DaysRemaining <= 0)
            {
                settled.Add(entry);
            }
        }

        for (int i = 0; i < settled.Count; i++)
        {
            campaignRegistry.RemoveLedgerEntry(settled[i]);
        }

        campaignRegistry.AdvanceDay();
        LedgerChanged?.Invoke();
    }

    private int SumRemaining(LedgerEntryType type)
    {
        int total = 0;
        IReadOnlyList<LedgerEntryData> ledger = campaignRegistry.Ledger;

        for (int i = 0; i < ledger.Count; i++)
        {
            if (ledger[i].Type == type)
            {
                total += ledger[i].AmountPerDay * ledger[i].DaysRemaining;
            }
        }

        return total;
    }

    private int CountOpen(LedgerEntryType type)
    {
        int total = 0;
        IReadOnlyList<LedgerEntryData> ledger = campaignRegistry.Ledger;

        for (int i = 0; i < ledger.Count; i++)
        {
            if (ledger[i].Type == type)
            {
                total++;
            }
        }

        return total;
    }

    private int PendingPerDay(LedgerEntryType type)
    {
        int total = 0;
        IReadOnlyList<LedgerEntryData> ledger = campaignRegistry.Ledger;

        for (int i = 0; i < ledger.Count; i++)
        {
            if (ledger[i].Type == type)
            {
                total += ledger[i].AmountPerDay;
            }
        }

        return total;
    }
}
