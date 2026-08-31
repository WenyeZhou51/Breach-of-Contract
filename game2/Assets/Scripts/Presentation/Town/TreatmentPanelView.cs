using System.Text;
using TMPro;
using UnityEngine;

public class TreatmentPanelView : TownPanelView
{
    private readonly CampaignRegistry campaignRegistry;
    private readonly TreatmentSystem treatmentSystem;

    private RectTransform list;

    public TreatmentPanelView(CampaignRegistry campaignRegistry, TreatmentSystem treatmentSystem)
    {
        this.campaignRegistry = campaignRegistry;
        this.treatmentSystem = treatmentSystem;
    }

    public override string Title => "Treatment Center";
    public override string NavLabel => "TREATMENT";

    protected override void BuildContent(RectTransform content)
    {
        list = TownUiFactory.CreateRect(content, "Patients");
        TownUiFactory.Stretch(list, 0f, 0f, 0f, 0f);
        TownUiFactory.AsList(list, 10f);
    }

    public override void Refresh()
    {
        Subtitle.text =
            $"Full recovery {treatmentSystem.HealCost}g  ·  Quirk removal {treatmentSystem.QuirkRemovalCost}g per quirk";

        ClearChildren(list);

        foreach (RosterMemberData member in campaignRegistry.Roster)
        {
            BuildPatientRow(member);
        }
    }

    private void BuildPatientRow(RosterMemberData member)
    {
        RectTransform row = TownUiFactory.CreateListRow(list, 72f, TownUiFactory.PanelRaised);

        TMP_Text name = TownUiFactory.CreateLabel(
            row, "Name", member.Name, 22f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left, true);
        TownUiFactory.PlaceLeft(name.rectTransform, 18f, 260f, 28f);
        name.rectTransform.anchoredPosition = new Vector2(18f, 14f);

        TMP_Text status = TownUiFactory.CreateLabel(
            row, "Status", DescribeMember(member), 17f, TownUiFactory.TextMuted, TextAlignmentOptions.Left);
        TownUiFactory.PlaceLeft(status.rectTransform, 18f, 640f, 24f);
        status.rectTransform.anchoredPosition = new Vector2(18f, -14f);

        TMP_Text health = TownUiFactory.CreateLabel(
            row,
            "Health",
            $"{member.CurrentHealth} / {member.MaxHealth} HP",
            20f,
            member.IsWounded ? TownUiFactory.Danger : TownUiFactory.Positive,
            TextAlignmentOptions.Right,
            true);
        TownUiFactory.PlaceRight(health.rectTransform, 380f, 160f, 28f);

        TownButton heal = TownUiFactory.CreateButton(
            row,
            $"HEAL  {treatmentSystem.HealCost}g",
            new Vector2(170f, 48f),
            () =>
            {
                treatmentSystem.TryHeal(member);
                Refresh();
            },
            19f);
        TownUiFactory.PlaceRight(heal.Rect, 200f, 170f, 48f);
        heal.SetInteractable(treatmentSystem.CanHeal(member));

        BuildQuirkButton(row, member);
    }

    private void BuildQuirkButton(RectTransform row, RosterMemberData member)
    {
        QuirkDefinition firstQuirk = member.Quirks.Count > 0 ? member.Quirks[0] : null;

        TownButton remove = TownUiFactory.CreateButton(
            row,
            firstQuirk != null
                ? $"SCRUB {firstQuirk.QuirkName.ToUpperInvariant()}  {treatmentSystem.QuirkRemovalCost}g"
                : "NO QUIRKS",
            new Vector2(180f, 48f),
            () =>
            {
                treatmentSystem.TryRemoveQuirk(member, firstQuirk);
                Refresh();
            },
            16f);
        TownUiFactory.PlaceRight(remove.Rect, 12f, 180f, 48f);
        remove.SetInteractable(treatmentSystem.CanRemoveQuirk(member, firstQuirk));
    }

    private static string DescribeMember(RosterMemberData member)
    {
        StringBuilder builder = new StringBuilder();
        builder.Append($"MOVE {member.MovementRange}");

        if (member.Quirks.Count == 0)
        {
            builder.Append("  ·  Clean bill of health");
            return builder.ToString();
        }

        for (int i = 0; i < member.Quirks.Count; i++)
        {
            builder.Append("  ·  ");
            builder.Append(member.Quirks[i].QuirkName);
        }

        return builder.ToString();
    }
}
