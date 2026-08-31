using TMPro;
using UnityEngine;

/// <summary>
/// Kit management between contracts: read a character's loadout and hand gear
/// over to a squadmate.
/// </summary>
public class SquadPanelView : TownPanelView
{
    private readonly CampaignRegistry campaignRegistry;
    private readonly RosterLoadoutSystem rosterLoadoutSystem;
    private readonly ExperienceSystem experienceSystem;

    private RectTransform rosterList;
    private RectTransform kitList;
    private RectTransform transferRow;
    private TMP_Text kitHeading;

    private RosterMemberData selectedMember;
    private EquipmentDefinition selectedEquipment;

    public SquadPanelView(
        CampaignRegistry campaignRegistry,
        RosterLoadoutSystem rosterLoadoutSystem,
        ExperienceSystem experienceSystem)
    {
        this.campaignRegistry = campaignRegistry;
        this.rosterLoadoutSystem = rosterLoadoutSystem;
        this.experienceSystem = experienceSystem;
    }

    public override string Title => "Squad";
    public override string NavLabel => "SQUAD";

    protected override void BuildContent(RectTransform content)
    {
        rosterList = TownUiFactory.CreateRect(content, "Roster");
        rosterList.anchorMin = Vector2.zero;
        rosterList.anchorMax = new Vector2(0.46f, 1f);
        rosterList.offsetMin = Vector2.zero;
        rosterList.offsetMax = new Vector2(-10f, 0f);
        TownUiFactory.AsList(rosterList, 10f);

        RectTransform kitColumn = TownUiFactory.CreatePanel(content, "Kit", TownUiFactory.PanelRaised).rectTransform;
        kitColumn.anchorMin = new Vector2(0.46f, 0f);
        kitColumn.anchorMax = Vector2.one;
        kitColumn.offsetMin = new Vector2(10f, 0f);
        kitColumn.offsetMax = Vector2.zero;

        kitHeading = TownUiFactory.CreateLabel(
            kitColumn, "Heading", string.Empty, 20f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left, true);
        kitHeading.characterSpacing = 3f;
        kitHeading.rectTransform.anchorMin = new Vector2(0f, 1f);
        kitHeading.rectTransform.anchorMax = new Vector2(1f, 1f);
        kitHeading.rectTransform.pivot = new Vector2(0.5f, 1f);
        kitHeading.rectTransform.offsetMin = new Vector2(20f, -50f);
        kitHeading.rectTransform.offsetMax = new Vector2(-20f, -18f);

        kitList = TownUiFactory.CreateRect(kitColumn, "KitList");
        kitList.anchorMin = Vector2.zero;
        kitList.anchorMax = Vector2.one;
        kitList.offsetMin = new Vector2(20f, 86f);
        kitList.offsetMax = new Vector2(-20f, -60f);
        TownUiFactory.AsList(kitList, 8f);

        transferRow = TownUiFactory.CreateRect(kitColumn, "TransferRow");
        transferRow.anchorMin = new Vector2(0f, 0f);
        transferRow.anchorMax = new Vector2(1f, 0f);
        transferRow.pivot = new Vector2(0.5f, 0f);
        transferRow.offsetMin = new Vector2(20f, 18f);
        transferRow.offsetMax = new Vector2(-20f, 74f);
        TownUiFactory.AsRow(transferRow, 8f);
    }

    public override void Refresh()
    {
        Subtitle.text = "Select a character, pick a piece of gear, then hand it to a squadmate.";

        if (selectedMember == null || campaignRegistry.FindMember(selectedMember.Id) != selectedMember)
        {
            selectedMember = campaignRegistry.Roster.Count > 0 ? campaignRegistry.Roster[0] : null;
            selectedEquipment = null;
        }

        if (selectedMember != null && selectedEquipment != null && !selectedMember.HasEquipment(selectedEquipment))
        {
            selectedEquipment = null;
        }

        BuildRoster();
        BuildKit();
        BuildTransferOptions();
    }

    private void BuildRoster()
    {
        ClearChildren(rosterList);

        foreach (RosterMemberData member in campaignRegistry.Roster)
        {
            RosterMemberData captured = member;
            RectTransform row = TownUiFactory.CreateListRow(rosterList, 72f, TownUiFactory.Panel);

            TownButton select = TownUiFactory.CreateButton(
                row,
                string.Empty,
                new Vector2(0f, 72f),
                () =>
                {
                    selectedMember = captured;
                    selectedEquipment = null;
                    Refresh();
                });
            TownUiFactory.Stretch(select.Rect, 0f, 0f, 0f, 0f);
            select.Label.gameObject.SetActive(false);
            select.SetSelected(captured == selectedMember);

            TMP_Text name = TownUiFactory.CreateLabel(
                row, "Name", captured.Name, 21f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left, true);
            TownUiFactory.PlaceLeft(name.rectTransform, 18f, 260f, 26f);
            name.rectTransform.anchoredPosition = new Vector2(18f, 14f);
            name.raycastTarget = false;

            TMP_Text detail = TownUiFactory.CreateLabel(
                row,
                "Detail",
                $"L{captured.Level}  {FormatXp(captured)}  ·  MOVE {captured.MovementRange}  ·  GEAR {captured.UsedCapacity}/{captured.Capacity}  ·  {DescribeQuirks(captured)}",
                16f,
                TownUiFactory.TextMuted,
                TextAlignmentOptions.Left);
            TownUiFactory.PlaceLeft(detail.rectTransform, 18f, 420f, 22f);
            detail.rectTransform.anchoredPosition = new Vector2(18f, -14f);
            detail.raycastTarget = false;

            TMP_Text health = TownUiFactory.CreateLabel(
                row,
                "Health",
                $"{captured.CurrentHealth}/{captured.MaxHealth}",
                20f,
                captured.IsWounded ? TownUiFactory.Danger : TownUiFactory.Positive,
                TextAlignmentOptions.Right,
                true);
            TownUiFactory.PlaceRight(health.rectTransform, 18f, 120f, 26f);
            health.raycastTarget = false;
        }
    }

    private void BuildKit()
    {
        ClearChildren(kitList);

        if (selectedMember == null)
        {
            kitHeading.text = "NO SQUAD";
            return;
        }

        kitHeading.text = $"{selectedMember.Name.ToUpperInvariant()} · LOADOUT";

        AddKitLine(
            "Weapon",
            selectedMember.Weapon != null
                ? (!string.IsNullOrEmpty(selectedMember.Weapon.ItemName)
                    ? selectedMember.Weapon.ItemName
                    : selectedMember.Weapon.name)
                : "Unarmed",
            TownUiFactory.TextMuted);

        foreach (EquipmentDefinition equipment in selectedMember.Equipment)
        {
            BuildEquipmentRow(equipment);
        }

        foreach (AugmentationDefinition augmentation in selectedMember.Augmentations)
        {
            AddKitLine(
                augmentation.ItemName,
                string.IsNullOrEmpty(augmentation.Description)
                    ? "AUGMENT · PERMANENT"
                    : augmentation.Description,
                TownUiFactory.TextMuted);
        }

        foreach (QuirkDefinition quirk in selectedMember.Quirks)
        {
            AddKitLine($"Quirk · {quirk.QuirkName}", quirk.Description, TownUiFactory.Danger);
        }
    }

    private void BuildEquipmentRow(EquipmentDefinition equipment)
    {
        EquipmentDefinition captured = equipment;
        RectTransform row = TownUiFactory.CreateListRow(kitList, 48f, TownUiFactory.Panel);

        TownButton select = TownUiFactory.CreateButton(
            row,
            string.Empty,
            new Vector2(0f, 48f),
            () =>
            {
                selectedEquipment = selectedEquipment == captured ? null : captured;
                Refresh();
            });
        TownUiFactory.Stretch(select.Rect, 0f, 0f, 0f, 0f);
        select.Label.gameObject.SetActive(false);
        select.SetSelected(captured == selectedEquipment);

        TMP_Text name = TownUiFactory.CreateLabel(
            row, "Name", captured.ItemName, 19f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left);
        TownUiFactory.PlaceLeft(name.rectTransform, 16f, 300f, 26f);
        name.raycastTarget = false;

        TMP_Text tag = TownUiFactory.CreateLabel(
            row, "Tag", "EQUIPMENT", 15f, TownUiFactory.TextDisabled, TextAlignmentOptions.Right);
        TownUiFactory.PlaceRight(tag.rectTransform, 16f, 140f, 22f);
        tag.raycastTarget = false;
    }

    private void AddKitLine(string label, string value, Color valueColor)
    {
        RectTransform row = TownUiFactory.CreateListRow(kitList, 40f, TownUiFactory.Panel);

        TMP_Text name = TownUiFactory.CreateLabel(
            row, "Name", label, 18f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left);
        TownUiFactory.PlaceLeft(name.rectTransform, 16f, 280f, 24f);

        TMP_Text detail = TownUiFactory.CreateLabel(
            row, "Detail", value, 16f, valueColor, TextAlignmentOptions.Right);
        TownUiFactory.PlaceRight(detail.rectTransform, 16f, 320f, 24f);
    }

    private void BuildTransferOptions()
    {
        ClearChildren(transferRow);

        TMP_Text prompt = TownUiFactory.CreateLabel(
            transferRow,
            "Prompt",
            selectedEquipment != null ? "HAND OFF TO" : "SELECT GEAR",
            16f,
            selectedEquipment != null ? TownUiFactory.TextPrimary : TownUiFactory.TextDisabled,
            TextAlignmentOptions.Left,
            true);
        prompt.rectTransform.sizeDelta = new Vector2(130f, 40f);
        UnityEngine.UI.LayoutElement promptLayout = prompt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        promptLayout.preferredWidth = 130f;
        promptLayout.preferredHeight = 40f;

        foreach (RosterMemberData member in campaignRegistry.Roster)
        {
            if (member == selectedMember)
            {
                continue;
            }

            RosterMemberData captured = member;
            TownButton button = TownUiFactory.CreateButton(
                transferRow,
                captured.Name.ToUpperInvariant(),
                new Vector2(150f, 44f),
                () =>
                {
                    rosterLoadoutSystem.Transfer(selectedMember, captured, selectedEquipment);
                    selectedEquipment = null;
                    Refresh();
                },
                16f);
            button.SetInteractable(rosterLoadoutSystem.CanTransfer(selectedMember, captured, selectedEquipment));
        }
    }

    private string FormatXp(RosterMemberData member)
    {
        if (experienceSystem == null)
        {
            return $"{member.Experience} XP";
        }

        return $"{experienceSystem.GetXpTowardNextLevel(member.Experience)}/{experienceSystem.GetXpRequiredToReach(member.Level + 1)} XP";
    }

    private static string DescribeQuirks(RosterMemberData member)
    {
        if (member.Quirks.Count == 0)
        {
            return "no quirks";
        }

        if (member.Quirks.Count == 1)
        {
            return member.Quirks[0].QuirkName;
        }

        return $"{member.Quirks.Count} quirks";
    }
}
