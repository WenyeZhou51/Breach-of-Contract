using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Overlay after picking a contract: choose up to four operators and drag gear
/// between them, then load the run.
/// </summary>
public class ContractPrepView : MonoBehaviour
{
    private CampaignRegistry campaignRegistry;
    private ContractPrepSystem contractPrepSystem;
    private RosterLoadoutSystem rosterLoadoutSystem;
    private ExperienceSystem experienceSystem;
    private Action<ContractDefinition> onConfirm;
    private Action onCancel;

    private CanvasGroup canvasGroup;
    private RectTransform rosterList;
    private RectTransform deployList;
    private TMP_Text deployHeading;
    private TownButton confirmButton;
    private ContractDefinition pendingContract;

    public void Initialise(
        CampaignRegistry campaignRegistry,
        ContractPrepSystem contractPrepSystem,
        RosterLoadoutSystem rosterLoadoutSystem,
        ExperienceSystem experienceSystem,
        Action<ContractDefinition> onConfirm,
        Action onCancel)
    {
        this.campaignRegistry = campaignRegistry;
        this.contractPrepSystem = contractPrepSystem;
        this.rosterLoadoutSystem = rosterLoadoutSystem;
        this.experienceSystem = experienceSystem;
        this.onConfirm = onConfirm;
        this.onCancel = onCancel;

        BuildUi();
        TownUiFactory.SetVisible(canvasGroup, false);
    }

    public void Show(ContractDefinition contract)
    {
        pendingContract = contract;
        contractPrepSystem.EnsureDefaultSelection();
        TownUiFactory.SetVisible(canvasGroup, true);
        Refresh();
    }

    public void Hide()
    {
        TownUiFactory.SetVisible(canvasGroup, false);
    }

    public void TryDropEquipment(RosterMemberData from, RosterMemberData to, EquipmentDefinition equipment)
    {
        if (rosterLoadoutSystem.Transfer(from, to, equipment))
        {
            Refresh();
        }
    }

    private void BuildUi()
    {
        canvasGroup = TownUiFactory.CreateCanvas(gameObject, "ContractPrepCanvas", 50);
        RectTransform root = (RectTransform)canvasGroup.transform;

        HudRoundedRect backdrop = TownUiFactory.CreatePanel(root, "Backdrop", new Color(0.02f, 0.02f, 0.03f, 0.92f), 0f);
        TownUiFactory.Stretch(backdrop.rectTransform, 0f, 0f, 0f, 0f);
        backdrop.raycastTarget = true;

        RectTransform card = TownUiFactory.CreatePanel(root, "Card", TownUiFactory.Panel, 16f).rectTransform;
        card.anchorMin = new Vector2(0.5f, 0.5f);
        card.anchorMax = new Vector2(0.5f, 0.5f);
        card.pivot = new Vector2(0.5f, 0.5f);
        card.sizeDelta = new Vector2(1480f, 820f);
        card.anchoredPosition = Vector2.zero;

        TMP_Text title = TownUiFactory.CreateLabel(
            card, "Title", "PREPARE THE JOB", 36f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left, true);
        title.characterSpacing = 6f;
        title.rectTransform.anchorMin = new Vector2(0f, 1f);
        title.rectTransform.anchorMax = new Vector2(1f, 1f);
        title.rectTransform.pivot = new Vector2(0.5f, 1f);
        title.rectTransform.offsetMin = new Vector2(36f, -70f);
        title.rectTransform.offsetMax = new Vector2(-36f, -24f);

        TMP_Text subtitle = TownUiFactory.CreateLabel(
            card,
            "Subtitle",
            "Pick up to four. First names are already on the ticket. Drag gear onto a deployed card.",
            18f,
            TownUiFactory.TextMuted,
            TextAlignmentOptions.Left);
        subtitle.rectTransform.anchorMin = new Vector2(0f, 1f);
        subtitle.rectTransform.anchorMax = new Vector2(1f, 1f);
        subtitle.rectTransform.pivot = new Vector2(0.5f, 1f);
        subtitle.rectTransform.offsetMin = new Vector2(36f, -102f);
        subtitle.rectTransform.offsetMax = new Vector2(-36f, -74f);

        rosterList = TownUiFactory.CreateRect(card, "Roster");
        rosterList.anchorMin = new Vector2(0f, 0f);
        rosterList.anchorMax = new Vector2(0.36f, 1f);
        rosterList.offsetMin = new Vector2(36f, 88f);
        rosterList.offsetMax = new Vector2(-12f, -118f);
        TownUiFactory.AsList(rosterList, 8f);

        deployHeading = TownUiFactory.CreateLabel(
            card, "DeployHeading", "DEPLOYED", 20f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left, true);
        deployHeading.rectTransform.anchorMin = new Vector2(0.36f, 1f);
        deployHeading.rectTransform.anchorMax = new Vector2(1f, 1f);
        deployHeading.rectTransform.pivot = new Vector2(0.5f, 1f);
        deployHeading.rectTransform.offsetMin = new Vector2(12f, -148f);
        deployHeading.rectTransform.offsetMax = new Vector2(-36f, -118f);

        deployList = TownUiFactory.CreateRect(card, "Deployed");
        deployList.anchorMin = new Vector2(0.36f, 0f);
        deployList.anchorMax = Vector2.one;
        deployList.offsetMin = new Vector2(12f, 88f);
        deployList.offsetMax = new Vector2(-36f, -156f);
        HorizontalLayoutGroup row = TownUiFactory.AsRow(deployList, 10f, TextAnchor.UpperLeft);
        row.childControlWidth = true;
        row.childForceExpandWidth = true;
        row.childControlHeight = true;
        row.childForceExpandHeight = true;

        TownButton cancel = TownUiFactory.CreateButton(card, "BACK", new Vector2(200f, 56f), () =>
        {
            Hide();
            onCancel?.Invoke();
        }, 20f);
        cancel.Rect.anchorMin = new Vector2(0f, 0f);
        cancel.Rect.anchorMax = new Vector2(0f, 0f);
        cancel.Rect.pivot = new Vector2(0f, 0f);
        cancel.Rect.sizeDelta = new Vector2(200f, 56f);
        cancel.Rect.anchoredPosition = new Vector2(36f, 22f);

        confirmButton = TownUiFactory.CreateButton(card, "START JOB", new Vector2(280f, 56f), () =>
        {
            if (!contractPrepSystem.CanConfirm())
            {
                return;
            }

            Hide();
            onConfirm?.Invoke(pendingContract);
        }, 22f);
        confirmButton.Rect.anchorMin = new Vector2(1f, 0f);
        confirmButton.Rect.anchorMax = new Vector2(1f, 0f);
        confirmButton.Rect.pivot = new Vector2(1f, 0f);
        confirmButton.Rect.sizeDelta = new Vector2(280f, 56f);
        confirmButton.Rect.anchoredPosition = new Vector2(-36f, 22f);
    }

    private void Refresh()
    {
        deployHeading.text = $"DEPLOYED  {contractPrepSystem.DeployedCount}/{contractPrepSystem.MaxDeployed}";
        confirmButton.SetInteractable(contractPrepSystem.CanConfirm());
        BuildRoster();
        BuildDeployed();
    }

    private void BuildRoster()
    {
        ClearChildren(rosterList);

        foreach (RosterMemberData member in campaignRegistry.Roster)
        {
            if (!member.IsAlive)
            {
                continue;
            }

            RosterMemberData captured = member;
            bool deployed = contractPrepSystem.IsDeployed(captured);
            RectTransform row = TownUiFactory.CreateListRow(
                rosterList,
                72f,
                deployed ? TownUiFactory.ButtonActive : TownUiFactory.Panel);

            TownButton select = TownUiFactory.CreateButton(
                row,
                string.Empty,
                new Vector2(0f, 72f),
                () =>
                {
                    contractPrepSystem.Toggle(captured);
                    Refresh();
                });
            TownUiFactory.Stretch(select.Rect, 0f, 0f, 0f, 0f);
            select.Label.gameObject.SetActive(false);
            select.SetSelected(deployed);
            select.SetInteractable(contractPrepSystem.CanToggle(captured) || deployed);

            TMP_Text name = TownUiFactory.CreateLabel(
                row, "Name", captured.Name, 20f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left, true);
            TownUiFactory.PlaceLeft(name.rectTransform, 16f, 220f, 24f);
            name.rectTransform.anchoredPosition = new Vector2(16f, 12f);
            name.raycastTarget = false;

            int toward = experienceSystem != null ? experienceSystem.GetXpTowardNextLevel(captured.Experience) : 0;
            int required = experienceSystem != null ? experienceSystem.GetXpRequiredToReach(captured.Level + 1) : 10;
            TMP_Text detail = TownUiFactory.CreateLabel(
                row,
                "Detail",
                $"L{captured.Level}  {toward}/{required} XP  ·  MOVE {captured.MovementRange}  ·  {captured.UsedCapacity}/{captured.Capacity} GEAR",
                15f,
                TownUiFactory.TextMuted,
                TextAlignmentOptions.Left);
            TownUiFactory.PlaceLeft(detail.rectTransform, 16f, 360f, 20f);
            detail.rectTransform.anchoredPosition = new Vector2(16f, -14f);
            detail.raycastTarget = false;

            TMP_Text mark = TownUiFactory.CreateLabel(
                row,
                "Mark",
                deployed ? "IN" : "OUT",
                16f,
                deployed ? TownUiFactory.Positive : TownUiFactory.TextDisabled,
                TextAlignmentOptions.Right,
                true);
            TownUiFactory.PlaceRight(mark.rectTransform, 16f, 60f, 22f);
            mark.raycastTarget = false;
        }
    }

    private void BuildDeployed()
    {
        ClearChildren(deployList);

        List<RosterMemberData> deployed = contractPrepSystem.GetDeployedMembers();
        for (int i = 0; i < deployed.Count; i++)
        {
            BuildDeployedCard(deployed[i]);
        }
    }

    private void BuildDeployedCard(RosterMemberData member)
    {
        RectTransform card = TownUiFactory.CreatePanel(deployList, member.Name, TownUiFactory.PanelRaised, 10f).rectTransform;
        LayoutElement layout = card.gameObject.AddComponent<LayoutElement>();
        layout.flexibleWidth = 1f;
        layout.minWidth = 180f;

        HudRoundedRect graphic = card.GetComponent<HudRoundedRect>();
        if (graphic != null)
        {
            graphic.raycastTarget = true;
        }

        EquipmentDropTarget drop = card.gameObject.AddComponent<EquipmentDropTarget>();
        drop.Owner = member;
        drop.Host = this;

        TMP_Text name = TownUiFactory.CreateLabel(
            card, "Name", member.Name.ToUpperInvariant(), 18f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left, true);
        name.rectTransform.anchorMin = new Vector2(0f, 1f);
        name.rectTransform.anchorMax = new Vector2(1f, 1f);
        name.rectTransform.pivot = new Vector2(0.5f, 1f);
        name.rectTransform.offsetMin = new Vector2(12f, -40f);
        name.rectTransform.offsetMax = new Vector2(-12f, -12f);

        TMP_Text stats = TownUiFactory.CreateLabel(
            card,
            "Stats",
            $"L{member.Level}  ·  HP {member.CurrentHealth}/{member.MaxHealth}  ·  MV {member.MovementRange}",
            14f,
            TownUiFactory.TextMuted,
            TextAlignmentOptions.Left);
        stats.rectTransform.anchorMin = new Vector2(0f, 1f);
        stats.rectTransform.anchorMax = new Vector2(1f, 1f);
        stats.rectTransform.pivot = new Vector2(0.5f, 1f);
        stats.rectTransform.offsetMin = new Vector2(12f, -64f);
        stats.rectTransform.offsetMax = new Vector2(-12f, -42f);

        RectTransform kit = TownUiFactory.CreateRect(card, "Kit");
        kit.anchorMin = Vector2.zero;
        kit.anchorMax = Vector2.one;
        kit.offsetMin = new Vector2(10f, 10f);
        kit.offsetMax = new Vector2(-10f, -72f);
        TownUiFactory.AsList(kit, 6f);

        if (member.Weapon != null)
        {
            AddKitChip(kit, member, null, member.Weapon.name, false);
        }

        foreach (EquipmentDefinition equipment in member.Equipment)
        {
            AddKitChip(kit, member, equipment, equipment.ItemName, true);
        }

        foreach (AugmentationDefinition augmentation in member.Augmentations)
        {
            AddKitChip(kit, member, null, augmentation.ItemName, false);
        }
    }

    private void AddKitChip(
        RectTransform parent,
        RosterMemberData owner,
        EquipmentDefinition equipment,
        string label,
        bool draggable)
    {
        RectTransform chip = TownUiFactory.CreateListRow(parent, 36f, TownUiFactory.Panel);
        HudRoundedRect background = chip.GetComponent<HudRoundedRect>();
        if (background != null)
        {
            background.raycastTarget = draggable;
        }

        TMP_Text text = TownUiFactory.CreateLabel(
            chip, "Label", label, 15f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left);
        TownUiFactory.PlaceLeft(text.rectTransform, 10f, 200f, 22f);
        text.raycastTarget = false;

        if (!draggable)
        {
            return;
        }

        EquipmentDragHandle handle = chip.gameObject.AddComponent<EquipmentDragHandle>();
        handle.Owner = owner;
        handle.Equipment = equipment;
        handle.Host = this;
    }

    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            child.SetParent(null, false);
            Destroy(child.gameObject);
        }
    }
}
