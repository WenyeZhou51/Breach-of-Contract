using TMPro;
using UnityEngine;

public class BankPanelView : TownPanelView
{
    private readonly CampaignRegistry campaignRegistry;
    private readonly BankSystem bankSystem;

    private TownButton loanButton;
    private TownButton investButton;
    private TMP_Text ledgerSummary;
    private RectTransform ledgerList;

    public BankPanelView(CampaignRegistry campaignRegistry, BankSystem bankSystem)
    {
        this.campaignRegistry = campaignRegistry;
        this.bankSystem = bankSystem;
    }

    public override string Title => "Bank";
    public override string NavLabel => "BANK";

    protected override void BuildContent(RectTransform content)
    {
        loanButton = BuildOffer(
            content,
            0f,
            "LOAN",
            $"Take {bankSystem.LoanPrincipal}g now. Pay {bankSystem.LoanPaymentPerDay}g per day for {bankSystem.LoanTermDays} days.",
            $"TAKE LOAN  +{bankSystem.LoanPrincipal}g",
            TownUiFactory.Danger,
            () =>
            {
                bankSystem.TryTakeLoan();
                Refresh();
            });

        investButton = BuildOffer(
            content,
            1f,
            "INVESTMENT",
            $"Stake {bankSystem.InvestmentPrincipal}g. Collect {bankSystem.InvestmentPayoutPerDay}g per day for {bankSystem.InvestmentTermDays} days.",
            $"INVEST  -{bankSystem.InvestmentPrincipal}g",
            TownUiFactory.Positive,
            () =>
            {
                bankSystem.TryInvest();
                Refresh();
            });

        RectTransform ledgerPanel = TownUiFactory.CreatePanel(content, "Ledger", TownUiFactory.PanelRaised).rectTransform;
        ledgerPanel.anchorMin = new Vector2(0f, 0f);
        ledgerPanel.anchorMax = new Vector2(1f, 1f);
        ledgerPanel.offsetMin = new Vector2(0f, 0f);
        ledgerPanel.offsetMax = new Vector2(0f, -216f);

        TMP_Text heading = TownUiFactory.CreateLabel(
            ledgerPanel, "Heading", "OPEN LEDGER", 20f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left, true);
        heading.characterSpacing = 4f;
        heading.rectTransform.anchorMin = new Vector2(0f, 1f);
        heading.rectTransform.anchorMax = new Vector2(1f, 1f);
        heading.rectTransform.pivot = new Vector2(0.5f, 1f);
        heading.rectTransform.offsetMin = new Vector2(20f, -46f);
        heading.rectTransform.offsetMax = new Vector2(-20f, -18f);

        ledgerSummary = TownUiFactory.CreateLabel(
            ledgerPanel, "Summary", string.Empty, 18f, TownUiFactory.TextMuted, TextAlignmentOptions.Left);
        ledgerSummary.rectTransform.anchorMin = new Vector2(0f, 1f);
        ledgerSummary.rectTransform.anchorMax = new Vector2(1f, 1f);
        ledgerSummary.rectTransform.pivot = new Vector2(0.5f, 1f);
        ledgerSummary.rectTransform.offsetMin = new Vector2(20f, -78f);
        ledgerSummary.rectTransform.offsetMax = new Vector2(-20f, -50f);

        ledgerList = TownUiFactory.CreateRect(ledgerPanel, "Entries");
        ledgerList.anchorMin = Vector2.zero;
        ledgerList.anchorMax = Vector2.one;
        ledgerList.offsetMin = new Vector2(20f, 18f);
        ledgerList.offsetMax = new Vector2(-20f, -90f);
        TownUiFactory.AsList(ledgerList, 8f);
    }

    public override void Refresh()
    {
        Subtitle.text = $"Up to {bankSystem.MaxLoans} loans at a time. Terms settle one day per completed contract.";

        loanButton.SetInteractable(bankSystem.CanTakeLoan());
        investButton.SetInteractable(bankSystem.CanInvest());

        int net = bankSystem.DailyNet;
        string netLabel = net >= 0 ? $"+{net}g" : $"{net}g";
        ledgerSummary.text =
            $"Debt {bankSystem.OutstandingDebt}g  ·  Returns due {bankSystem.PendingReturns}g  ·  Net {netLabel} per day";

        ClearChildren(ledgerList);

        if (campaignRegistry.Ledger.Count == 0)
        {
            TMP_Text empty = TownUiFactory.CreateLabel(
                ledgerList, "Empty", "No open obligations.", 18f, TownUiFactory.TextDisabled);
            empty.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 30f;
            return;
        }

        foreach (LedgerEntryData entry in campaignRegistry.Ledger)
        {
            BuildLedgerRow(entry);
        }
    }

    private void BuildLedgerRow(LedgerEntryData entry)
    {
        bool isLoan = entry.Type == LedgerEntryType.Loan;
        RectTransform row = TownUiFactory.CreateListRow(ledgerList, 46f, TownUiFactory.Panel);

        TMP_Text label = TownUiFactory.CreateLabel(
            row,
            "Label",
            isLoan ? "Loan repayment" : "Investment payout",
            19f,
            isLoan ? TownUiFactory.Danger : TownUiFactory.Positive,
            TextAlignmentOptions.Left);
        TownUiFactory.PlaceLeft(label.rectTransform, 16f, 320f, 26f);

        TMP_Text terms = TownUiFactory.CreateLabel(
            row,
            "Terms",
            $"{(isLoan ? "-" : "+")}{entry.AmountPerDay}g  ·  {entry.DaysRemaining} days left",
            19f,
            TownUiFactory.TextMuted,
            TextAlignmentOptions.Right);
        TownUiFactory.PlaceRight(terms.rectTransform, 16f, 320f, 26f);
    }

    private TownButton BuildOffer(
        RectTransform content,
        float column,
        string heading,
        string body,
        string action,
        Color accent,
        UnityEngine.Events.UnityAction onClick)
    {
        RectTransform card = TownUiFactory.CreatePanel(content, heading + "Card", TownUiFactory.PanelRaised).rectTransform;
        card.anchorMin = new Vector2(column * 0.5f, 1f);
        card.anchorMax = new Vector2(column * 0.5f + 0.5f, 1f);
        card.pivot = new Vector2(0.5f, 1f);
        card.offsetMin = new Vector2(column > 0f ? 10f : 0f, -196f);
        card.offsetMax = new Vector2(column > 0f ? 0f : -10f, 0f);

        TMP_Text title = TownUiFactory.CreateLabel(card, "Heading", heading, 24f, accent, TextAlignmentOptions.Left, true);
        title.characterSpacing = 4f;
        title.rectTransform.anchorMin = new Vector2(0f, 1f);
        title.rectTransform.anchorMax = new Vector2(1f, 1f);
        title.rectTransform.pivot = new Vector2(0.5f, 1f);
        title.rectTransform.offsetMin = new Vector2(20f, -54f);
        title.rectTransform.offsetMax = new Vector2(-20f, -20f);

        TMP_Text description = TownUiFactory.CreateLabel(
            card, "Body", body, 18f, TownUiFactory.TextMuted, TextAlignmentOptions.TopLeft);
        description.rectTransform.anchorMin = new Vector2(0f, 1f);
        description.rectTransform.anchorMax = new Vector2(1f, 1f);
        description.rectTransform.pivot = new Vector2(0.5f, 1f);
        description.rectTransform.offsetMin = new Vector2(20f, -122f);
        description.rectTransform.offsetMax = new Vector2(-20f, -58f);

        TownButton button = TownUiFactory.CreateButton(card, action, new Vector2(0f, 52f), onClick, 20f);
        button.Rect.anchorMin = new Vector2(0f, 0f);
        button.Rect.anchorMax = new Vector2(1f, 0f);
        button.Rect.pivot = new Vector2(0.5f, 0f);
        button.Rect.offsetMin = new Vector2(20f, 20f);
        button.Rect.offsetMax = new Vector2(-20f, 72f);

        return button;
    }
}
