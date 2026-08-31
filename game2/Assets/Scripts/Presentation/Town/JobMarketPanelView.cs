using TMPro;
using UnityEngine;

public class JobMarketPanelView : TownPanelView
{
    private readonly CampaignRegistry campaignRegistry;
    private readonly JobMarketSystem jobMarketSystem;
    private readonly ExperienceSystem experienceSystem;

    private TownButton hireButton;
    private TMP_Text hireBody;
    private RectTransform rosterList;

    public JobMarketPanelView(
        CampaignRegistry campaignRegistry,
        JobMarketSystem jobMarketSystem,
        ExperienceSystem experienceSystem)
    {
        this.campaignRegistry = campaignRegistry;
        this.jobMarketSystem = jobMarketSystem;
        this.experienceSystem = experienceSystem;
    }

    public override string Title => "Job Market";
    public override string NavLabel => "JOB MARKET";

    protected override void BuildContent(RectTransform content)
    {
        RectTransform offer = TownUiFactory.CreatePanel(content, "HireCard", TownUiFactory.PanelRaised).rectTransform;
        offer.anchorMin = new Vector2(0f, 1f);
        offer.anchorMax = new Vector2(1f, 1f);
        offer.pivot = new Vector2(0.5f, 1f);
        offer.offsetMin = new Vector2(0f, -168f);
        offer.offsetMax = Vector2.zero;

        TMP_Text heading = TownUiFactory.CreateLabel(
            offer, "Heading", "HIRE AN OPERATOR", 24f, TownUiFactory.Gold, TextAlignmentOptions.Left, true);
        heading.characterSpacing = 4f;
        heading.rectTransform.anchorMin = new Vector2(0f, 1f);
        heading.rectTransform.anchorMax = new Vector2(1f, 1f);
        heading.rectTransform.pivot = new Vector2(0.5f, 1f);
        heading.rectTransform.offsetMin = new Vector2(20f, -54f);
        heading.rectTransform.offsetMax = new Vector2(-20f, -20f);

        hireBody = TownUiFactory.CreateLabel(
            offer, "Body", string.Empty, 18f, TownUiFactory.TextMuted, TextAlignmentOptions.TopLeft);
        hireBody.rectTransform.anchorMin = new Vector2(0f, 1f);
        hireBody.rectTransform.anchorMax = new Vector2(1f, 1f);
        hireBody.rectTransform.pivot = new Vector2(0.5f, 1f);
        hireBody.rectTransform.offsetMin = new Vector2(20f, -108f);
        hireBody.rectTransform.offsetMax = new Vector2(-20f, -58f);

        hireButton = TownUiFactory.CreateButton(offer, "HIRE", new Vector2(0f, 52f), () =>
        {
            jobMarketSystem.TryHire();
            Refresh();
        }, 20f);
        hireButton.Rect.anchorMin = new Vector2(0f, 0f);
        hireButton.Rect.anchorMax = new Vector2(1f, 0f);
        hireButton.Rect.pivot = new Vector2(0.5f, 0f);
        hireButton.Rect.offsetMin = new Vector2(20f, 16f);
        hireButton.Rect.offsetMax = new Vector2(-20f, 68f);

        rosterList = TownUiFactory.CreateRect(content, "Roster");
        rosterList.anchorMin = Vector2.zero;
        rosterList.anchorMax = Vector2.one;
        rosterList.offsetMin = new Vector2(0f, 0f);
        rosterList.offsetMax = new Vector2(0f, -184f);
        TownUiFactory.AsList(rosterList, 8f);
    }

    public override void Refresh()
    {
        Subtitle.text = "Buy another gun into the company. They start at level 1.";

        bool canHire = jobMarketSystem.CanHire(out string reason);
        hireBody.text = canHire
            ? $"A fresh {jobMarketSystem.HireClassName} joins the roster for {jobMarketSystem.HireCost}g."
            : reason;
        hireButton.SetText($"HIRE  -{jobMarketSystem.HireCost}g");
        hireButton.SetInteractable(canHire);

        ClearChildren(rosterList);
        foreach (RosterMemberData member in campaignRegistry.Roster)
        {
            BuildRosterRow(member);
        }
    }

    private void BuildRosterRow(RosterMemberData member)
    {
        RectTransform row = TownUiFactory.CreateListRow(rosterList, 56f, TownUiFactory.Panel);

        TMP_Text name = TownUiFactory.CreateLabel(
            row, "Name", member.Name, 20f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left, true);
        TownUiFactory.PlaceLeft(name.rectTransform, 16f, 280f, 24f);

        int toward = experienceSystem != null ? experienceSystem.GetXpTowardNextLevel(member.Experience) : 0;
        int required = experienceSystem != null ? experienceSystem.GetXpRequiredToReach(member.Level + 1) : 10;
        TMP_Text detail = TownUiFactory.CreateLabel(
            row,
            "Detail",
            $"L{member.Level}  ·  {toward}/{required} XP  ·  HP {member.CurrentHealth}/{member.MaxHealth}  ·  MOVE {member.MovementRange}",
            16f,
            TownUiFactory.TextMuted,
            TextAlignmentOptions.Right);
        TownUiFactory.PlaceRight(detail.rectTransform, 16f, 520f, 24f);
    }
}
