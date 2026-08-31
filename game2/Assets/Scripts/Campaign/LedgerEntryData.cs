public enum LedgerEntryType
{
    Loan,
    Investment
}

/// <summary>
/// One outstanding bank obligation. Loans take gold each day, investments pay
/// it back. Settled by BankSystem when the campaign advances a day.
/// </summary>
public class LedgerEntryData
{
    public LedgerEntryType Type;
    public int AmountPerDay;
    public int DaysRemaining;

    public LedgerEntryData(LedgerEntryType type, int amountPerDay, int daysRemaining)
    {
        Type = type;
        AmountPerDay = amountPerDay;
        DaysRemaining = daysRemaining;
    }
}
