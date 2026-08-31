using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Combat-only debug overlay. Toggles with T. Grants equipment, augmentations,
/// or quirks onto any living unit so designers can test loadout rules in a fight.
/// </summary>
public class CombatDebugView : MonoBehaviour
{
    private UnitRegistry unitRegistry;
    private EquipmentSystem equipmentSystem;
    private CampaignContentLibrary content;

    private CanvasGroup canvasGroup;
    private GraphicRaycaster raycaster;
    private RectTransform unitList;
    private RectTransform grantList;
    private HudScrollRect unitScroll;
    private HudScrollRect grantScroll;
    private TMP_Text heading;
    private TMP_Text statusText;
    private Unit selectedUnit;
    private GrantTab tab = GrantTab.Equipment;
    private bool visible;
    private TownButton equipmentTab;
    private TownButton weaponTab;
    private TownButton augmentationTab;
    private TownButton quirkTab;

    public event Action<Unit> Granted;

    private enum GrantTab
    {
        Equipment,
        Weapon,
        Augmentation,
        Quirk
    }

    public void Initialise(
        UnitRegistry unitRegistry,
        EquipmentSystem equipmentSystem,
        CampaignContentLibrary content)
    {
        this.unitRegistry = unitRegistry;
        this.equipmentSystem = equipmentSystem;
        this.content = content;
        BuildUi();
        Hide();
    }

    public void Toggle()
    {
        if (visible)
        {
            Hide();
            return;
        }

        Show();
    }

    public void OnStateChanged(GameState state)
    {
        if (state != GameState.Combat)
        {
            Hide();
        }
    }

    private void Show()
    {
        visible = true;
        if (selectedUnit == null || selectedUnit.healthComponent.CurrentHealth <= 0)
        {
            selectedUnit = FirstLivingUnit();
        }

        Refresh();
        statusText.text = "T closes this panel. Capacity is ignored.";
        if (canvasGroup != null)
        {
            canvasGroup.gameObject.SetActive(true);
        }

        TownUiFactory.SetVisible(canvasGroup, true);
        if (raycaster != null)
        {
            raycaster.enabled = true;
        }
    }

    private void Hide()
    {
        visible = false;
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        TownUiFactory.SetVisible(canvasGroup, false);
        if (raycaster != null)
        {
            raycaster.enabled = false;
        }

        if (canvasGroup != null)
        {
            canvasGroup.gameObject.SetActive(false);
        }
    }

    private void Refresh()
    {
        heading.text = selectedUnit != null
            ? $"GRANT TO {selectedUnit.Name.ToUpperInvariant()}"
            : "GRANT TO A UNIT";

        RefreshTabs();
        BuildUnitRows();
        BuildGrantRows();
        ResetScroll(unitScroll);
        ResetScroll(grantScroll);
    }

    private void BuildUnitRows()
    {
        ClearChildren(unitList);
        IReadOnlyList<Unit> units = unitRegistry != null
            ? unitRegistry.GetAllUnits()
            : Array.Empty<Unit>();

        for (int i = 0; i < units.Count; i++)
        {
            Unit unit = units[i];
            if (unit == null || unit.healthComponent.CurrentHealth <= 0)
            {
                continue;
            }

            Unit captured = unit;
            RectTransform row = TownUiFactory.CreateListRow(unitList, 48f, TownUiFactory.Panel);
            HorizontalLayoutGroup rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.padding = new RectOffset(14, 14, 8, 8);
            rowLayout.spacing = 8f;
            rowLayout.childAlignment = TextAnchor.MiddleLeft;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;
            rowLayout.childForceExpandHeight = true;

            TownButton button = TownUiFactory.CreateButton(
                row,
                $"{captured.Name}  ·  {captured.Team}",
                new Vector2(0f, 32f),
                () =>
                {
                    selectedUnit = captured;
                    Refresh();
                },
                16f);
            button.Label.alignment = TextAlignmentOptions.Left;
            button.Label.overflowMode = TextOverflowModes.Ellipsis;
            LayoutElement buttonLayout = button.Button.GetComponent<LayoutElement>();
            buttonLayout.flexibleWidth = 1f;
            buttonLayout.minWidth = 80f;
            button.SetSelected(captured == selectedUnit);
        }
    }

    private void BuildGrantRows()
    {
        ClearChildren(grantList);

        if (tab == GrantTab.Equipment)
        {
            foreach (EquipmentDefinition equipment in EnumerateEquipment())
            {
                EquipmentDefinition captured = equipment;
                AddGrantRow(
                    captured.ItemName,
                    "EQUIPMENT",
                    selectedUnit != null &&
                    selectedUnit.Loadout != null &&
                    selectedUnit.Loadout.HasEquipment(captured),
                    () => TryGrantEquipment(captured));
            }

            return;
        }

        if (tab == GrantTab.Weapon)
        {
            foreach (WeaponDefinition weapon in EnumerateWeapons())
            {
                WeaponDefinition captured = weapon;
                bool owned = selectedUnit != null &&
                    selectedUnit.EquippedWeapon != null &&
                    selectedUnit.EquippedWeapon.Definition == captured;
                AddGrantRow(
                    string.IsNullOrEmpty(captured.ItemName) ? captured.name : captured.ItemName,
                    "WEAPON",
                    owned,
                    () => TryGrantWeapon(captured));
            }

            return;
        }

        if (tab == GrantTab.Augmentation)
        {
            foreach (AugmentationDefinition augmentation in EnumerateAugmentations())
            {
                AugmentationDefinition captured = augmentation;
                AddGrantRow(
                    captured.ItemName,
                    "AUGMENT",
                    selectedUnit != null &&
                    selectedUnit.Loadout != null &&
                    selectedUnit.Loadout.HasAugmentation(captured),
                    () => TryGrantAugmentation(captured));
            }

            return;
        }

        IReadOnlyList<QuirkDefinition> quirks = content != null && content.Quirks != null
            ? content.Quirks.Quirks
            : Array.Empty<QuirkDefinition>();
        for (int i = 0; i < quirks.Count; i++)
        {
            QuirkDefinition quirk = quirks[i];
            if (quirk == null)
            {
                continue;
            }

            QuirkDefinition captured = quirk;
            bool owned = selectedUnit != null && HasQuirk(selectedUnit, captured);
            AddGrantRow(captured.QuirkName, "QUIRK", owned, () => TryGrantQuirk(captured));
        }
    }

    private void AddGrantRow(string name, string kind, bool owned, Action grant)
    {
        RectTransform row = TownUiFactory.CreateListRow(grantList, 48f, TownUiFactory.Panel);
        HorizontalLayoutGroup rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout.padding = new RectOffset(14, 10, 6, 6);
        rowLayout.spacing = 8f;
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = true;

        TMP_Text label = TownUiFactory.CreateLabel(
            row, "Name", name, 16f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left, true);
        label.overflowMode = TextOverflowModes.Ellipsis;
        LayoutElement nameLayout = label.gameObject.AddComponent<LayoutElement>();
        nameLayout.flexibleWidth = 1f;
        nameLayout.minWidth = 80f;

        TMP_Text tag = TownUiFactory.CreateLabel(
            row, "Kind", owned ? "OWNED" : kind, 14f,
            owned ? TownUiFactory.Positive : TownUiFactory.TextMuted,
            TextAlignmentOptions.Right);
        LayoutElement tagLayout = tag.gameObject.AddComponent<LayoutElement>();
        tagLayout.preferredWidth = 100f;
        tagLayout.minWidth = 80f;

        TownButton add = TownUiFactory.CreateButton(
            row,
            "ADD",
            new Vector2(88f, 36f),
            () => grant(),
            15f);
        add.SetInteractable(selectedUnit != null && !owned);
    }

    private void TryGrantWeapon(WeaponDefinition definition)
    {
        if (selectedUnit == null || equipmentSystem == null || definition == null)
        {
            return;
        }

        equipmentSystem.EquipWeapon(selectedUnit, definition);
        NotifyGranted();
        statusText.text = $"Gave {definition.ItemName} to {selectedUnit.Name}.";
    }

    private void TryGrantEquipment(EquipmentDefinition definition)
    {
        if (selectedUnit == null || equipmentSystem == null)
        {
            return;
        }

        Equipment granted = equipmentSystem.Equip(selectedUnit, definition, true);
        NotifyGranted();
        statusText.text = granted != null
            ? $"Gave {definition.ItemName} to {selectedUnit.Name}."
            : $"Could not add {definition.ItemName}.";
    }

    private void TryGrantAugmentation(AugmentationDefinition definition)
    {
        if (selectedUnit == null || equipmentSystem == null)
        {
            return;
        }

        bool already = selectedUnit.Loadout != null && selectedUnit.Loadout.HasAugmentation(definition);
        equipmentSystem.AttachAugmentation(selectedUnit, definition, true);
        bool nowHas = selectedUnit.Loadout != null && selectedUnit.Loadout.HasAugmentation(definition);
        NotifyGranted();
        statusText.text = !already && nowHas
            ? $"Installed {definition.ItemName} on {selectedUnit.Name}."
            : $"Could not add {definition.ItemName}.";
    }

    private void TryGrantQuirk(QuirkDefinition definition)
    {
        if (selectedUnit == null)
        {
            return;
        }

        bool added = selectedUnit.TryAddQuirk(definition);
        NotifyGranted();
        statusText.text = added
            ? $"Gave {definition.QuirkName} to {selectedUnit.Name}."
            : $"Could not add {definition.QuirkName}.";
    }

    private void NotifyGranted()
    {
        Granted?.Invoke(selectedUnit);
        Refresh();
    }

    private IEnumerable<WeaponDefinition> EnumerateWeapons()
    {
        IReadOnlyList<WeaponDefinition> weapons = content != null &&
            content.Shop != null &&
            content.Shop.Weapons != null
            ? content.Shop.Weapons
            : Array.Empty<WeaponDefinition>();
        for (int i = 0; i < weapons.Count; i++)
        {
            if (weapons[i] != null)
            {
                yield return weapons[i];
            }
        }
    }

    private IEnumerable<EquipmentDefinition> EnumerateEquipment()
    {
        IReadOnlyList<ItemDefinition> catalog = content != null && content.Shop != null
            ? content.Shop.Stock
            : Array.Empty<ItemDefinition>();
        for (int i = 0; i < catalog.Count; i++)
        {
            if (catalog[i] is EquipmentDefinition equipment)
            {
                yield return equipment;
            }
        }
    }

    private IEnumerable<AugmentationDefinition> EnumerateAugmentations()
    {
        IReadOnlyList<ItemDefinition> catalog = content != null && content.Shop != null
            ? content.Shop.Stock
            : Array.Empty<ItemDefinition>();
        for (int i = 0; i < catalog.Count; i++)
        {
            if (catalog[i] is AugmentationDefinition augmentation)
            {
                yield return augmentation;
            }
        }
    }

    private static bool HasQuirk(Unit unit, QuirkDefinition quirk)
    {
        IReadOnlyList<QuirkDefinition> quirks = unit.Quirks;
        if (quirks == null)
        {
            return false;
        }

        for (int i = 0; i < quirks.Count; i++)
        {
            if (quirks[i] == quirk)
            {
                return true;
            }
        }

        return false;
    }

    private Unit FirstLivingUnit()
    {
        if (unitRegistry == null)
        {
            return null;
        }

        IReadOnlyList<Unit> units = unitRegistry.GetAllUnits();
        for (int i = 0; i < units.Count; i++)
        {
            if (units[i] != null && units[i].healthComponent.CurrentHealth > 0)
            {
                return units[i];
            }
        }

        return null;
    }

    private void BuildUi()
    {
        canvasGroup = TownUiFactory.CreateCanvas(gameObject, "CombatDebugCanvas", 80);
        raycaster = canvasGroup.GetComponent<GraphicRaycaster>();
        RectTransform canvasRect = canvasGroup.GetComponent<RectTransform>();

        HudRoundedRect dim = TownUiFactory.CreatePanel(canvasRect, "Dim", new Color(0f, 0f, 0f, 0.55f), 0f);
        TownUiFactory.Stretch(dim.rectTransform, 0f, 0f, 0f, 0f);
        dim.raycastTarget = true;

        HudRoundedRect panel = TownUiFactory.CreatePanel(canvasRect, "Panel", TownUiFactory.PanelRaised, 14f);
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(1280f, 760f);

        heading = TownUiFactory.CreateLabel(
            panelRect, "Title", "DEBUG GRANT", 22f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left, true);
        heading.rectTransform.anchorMin = new Vector2(0f, 1f);
        heading.rectTransform.anchorMax = new Vector2(1f, 1f);
        heading.rectTransform.pivot = new Vector2(0f, 1f);
        heading.rectTransform.offsetMin = new Vector2(24f, -52f);
        heading.rectTransform.offsetMax = new Vector2(-160f, -18f);

        TownButton close = TownUiFactory.CreateButton(panelRect, "CLOSE", new Vector2(120f, 40f), Hide, 16f);
        close.Rect.anchorMin = new Vector2(1f, 1f);
        close.Rect.anchorMax = new Vector2(1f, 1f);
        close.Rect.pivot = new Vector2(1f, 1f);
        close.Rect.anchoredPosition = new Vector2(-20f, -16f);

        RectTransform tabRow = TownUiFactory.CreateRect(panelRect, "Tabs");
        tabRow.anchorMin = new Vector2(0.36f, 1f);
        tabRow.anchorMax = new Vector2(1f, 1f);
        tabRow.pivot = new Vector2(0.5f, 1f);
        tabRow.offsetMin = new Vector2(12f, -108f);
        tabRow.offsetMax = new Vector2(-20f, -58f);
        TownUiFactory.AsRow(tabRow, 8f);
        equipmentTab = AddTab(tabRow, "EQUIPMENT", GrantTab.Equipment);
        weaponTab = AddTab(tabRow, "WEAPONS", GrantTab.Weapon);
        augmentationTab = AddTab(tabRow, "AUGMENTS", GrantTab.Augmentation);
        quirkTab = AddTab(tabRow, "QUIRKS", GrantTab.Quirk);

        unitList = CreateScrollList(panelRect, "Units", new Vector2(0f, 0f), new Vector2(0.34f, 1f), 24f, 70f, 12f, 120f, out unitScroll);
        grantList = CreateScrollList(panelRect, "Grants", new Vector2(0.36f, 0f), new Vector2(1f, 1f), 12f, 70f, 24f, 120f, out grantScroll);

        statusText = TownUiFactory.CreateLabel(
            panelRect, "Status", string.Empty, 16f, TownUiFactory.TextMuted, TextAlignmentOptions.Left);
        statusText.rectTransform.anchorMin = new Vector2(0f, 0f);
        statusText.rectTransform.anchorMax = new Vector2(1f, 0f);
        statusText.rectTransform.pivot = new Vector2(0f, 0f);
        statusText.rectTransform.offsetMin = new Vector2(24f, 18f);
        statusText.rectTransform.offsetMax = new Vector2(-24f, 52f);
    }

    private void RefreshTabs()
    {
        equipmentTab?.SetSelected(tab == GrantTab.Equipment);
        weaponTab?.SetSelected(tab == GrantTab.Weapon);
        augmentationTab?.SetSelected(tab == GrantTab.Augmentation);
        quirkTab?.SetSelected(tab == GrantTab.Quirk);
    }

    private TownButton AddTab(RectTransform parent, string label, GrantTab target)
    {
        return TownUiFactory.CreateButton(
            parent,
            label,
            new Vector2(150f, 40f),
            () =>
            {
                tab = target;
                Refresh();
            },
            15f);
    }

    private static RectTransform CreateScrollList(
        RectTransform parent,
        string name,
        Vector2 anchorMin,
        Vector2 anchorMax,
        float left,
        float bottom,
        float right,
        float top,
        out HudScrollRect scroll)
    {
        RectTransform host = TownUiFactory.CreateRect(parent, name);
        host.anchorMin = anchorMin;
        host.anchorMax = anchorMax;
        host.offsetMin = new Vector2(left, bottom);
        host.offsetMax = new Vector2(-right, -top);

        GameObject viewportObject = new GameObject("Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
        viewportObject.transform.SetParent(host, false);
        RectTransform viewport = viewportObject.GetComponent<RectTransform>();
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = Vector2.zero;
        viewport.offsetMax = new Vector2(-22f, 0f);
        Image viewportImage = viewportObject.GetComponent<Image>();
        viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
        viewportImage.raycastTarget = true;

        RectTransform content = TownUiFactory.CreateRect(viewport, "Content");
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(0f, 0f);
        VerticalLayoutGroup list = TownUiFactory.AsList(content, 8f);
        list.padding = new RectOffset(0, 0, 0, 8);
        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Scrollbar scrollbar = CreateScrollbar(host);

        GameObject scrollObject = host.gameObject;
        scroll = scrollObject.AddComponent<HudScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 0f;
        scroll.inertia = false;
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        scroll.verticalScrollbarSpacing = 4f;
        return content;
    }

    private static Scrollbar CreateScrollbar(RectTransform parent)
    {
        GameObject barObject = new GameObject("Scrollbar", typeof(RectTransform), typeof(CanvasRenderer));
        barObject.transform.SetParent(parent, false);
        RectTransform barRect = barObject.GetComponent<RectTransform>();
        barRect.anchorMin = new Vector2(1f, 0f);
        barRect.anchorMax = Vector2.one;
        barRect.pivot = new Vector2(1f, 1f);
        barRect.sizeDelta = new Vector2(14f, 0f);
        barRect.anchoredPosition = Vector2.zero;

        HudRoundedRect track = barObject.AddComponent<HudRoundedRect>();
        track.color = new Color(0.04f, 0.04f, 0.05f, 1f);
        track.CornerRadius = 7f;
        track.raycastTarget = true;

        GameObject sliding = new GameObject("Sliding Area", typeof(RectTransform));
        sliding.transform.SetParent(barObject.transform, false);
        RectTransform slidingRect = sliding.GetComponent<RectTransform>();
        TownUiFactory.Stretch(slidingRect, 2f, 2f, 2f, 2f);

        GameObject handleObject = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer));
        handleObject.transform.SetParent(sliding.transform, false);
        RectTransform handleRect = handleObject.GetComponent<RectTransform>();
        TownUiFactory.Stretch(handleRect, 0f, 0f, 0f, 0f);
        HudRoundedRect handle = handleObject.AddComponent<HudRoundedRect>();
        handle.color = new Color(0.55f, 0.55f, 0.6f, 1f);
        handle.CornerRadius = 5f;
        handle.raycastTarget = true;

        Scrollbar scrollbar = barObject.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = handleRect;
        scrollbar.targetGraphic = handle;
        scrollbar.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = scrollbar.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.9f, 0.9f, 0.95f, 1f);
        colors.pressedColor = new Color(0.75f, 0.75f, 0.8f, 1f);
        scrollbar.colors = colors;
        return scrollbar;
    }

    private static void ResetScroll(HudScrollRect scroll)
    {
        if (scroll != null)
        {
            scroll.verticalNormalizedPosition = 1f;
        }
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
