using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SelectedUnitInspectView : MonoBehaviour
{
    private const float PortraitSize = 96f;
    private const float SlotGap = 8f;
    private const float PanelPad = 16f;
    private const float PanelLeft = 24f;
    private const float PanelTop = 24f;
    private const float TopPanelHeight = 148f;

    private static readonly Color PanelColor = new Color(0.05f, 0.05f, 0.06f, 0.94f);
    private static readonly Color LabelColor = new Color(0.7f, 0.7f, 0.72f, 1f);
    private static readonly Color ValueColor = Color.white;
    private static readonly Color IconColor = new Color(0.94f, 0.94f, 0.95f, 1f);
    private static readonly Color SlotFill = new Color(0.02f, 0.02f, 0.025f, 1f);
    private static readonly Color SlotEmpty = new Color(0.94f, 0.94f, 0.95f, 0.45f);

    private CanvasGroup canvasGroup;
    private RectTransform canvasRect;
    private RectTransform panelRect;
    private RawImage portrait;
    private InspectPortraitView portraitView;
    private TMP_Text titleText;
    private TMP_Text hpText;
    private TMP_Text moveText;
    private TMP_Text weaponText;
    private TMP_Text damageText;
    private TMP_Text rangeText;
    private RectTransform slotColumn;
    private CanvasGroup tooltipGroup;
    private TMP_Text tooltipTitle;
    private TMP_Text tooltipBody;
    private RectTransform tooltipRect;
    private readonly List<GameObject> slotObjects = new List<GameObject>();

    public void Initialise()
    {
        BuildUi();
        Hide();
    }

    public void Show(Unit unit)
    {
        if (unit == null || unit.Team != Team.Player)
        {
            Hide();
            return;
        }

        titleText.text = unit.Definition != null
            ? unit.Definition.ClassName.ToUpperInvariant()
            : unit.Name.ToUpperInvariant();
        portraitView.Show(unit);
        hpText.text = $"{unit.healthComponent.CurrentHealth}/{unit.healthComponent.MaxHealth}";
        moveText.text = unit.MovementRange.ToString();

        if (unit.EquippedWeapon != null)
        {
            weaponText.text = FormatWeaponName(unit.EquippedWeapon);
            IntRange damage = unit.EquippedWeapon.BaseDamage;
            damageText.text = damage.Min == damage.Max ? damage.Min.ToString() : $"{damage.Min}-{damage.Max}";
            rangeText.text = unit.EquippedWeapon.MaxRange.ToString();
        }
        else
        {
            weaponText.text = "Unarmed";
            damageText.text = "-";
            rangeText.text = "-";
        }

        RebuildCapacitySlots(unit);
        HideSlotTooltip();
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;
    }

    public void Hide()
    {
        if (canvasGroup == null)
        {
            return;
        }

        HideSlotTooltip();
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        portraitView?.Hide();
    }

    public void OnStateChanged(GameState state)
    {
        if (state != GameState.Combat)
        {
            Hide();
        }
    }

    public void ShowSlotTooltip(string title, string body, RectTransform slot)
    {
        if (tooltipGroup == null || slot == null)
        {
            return;
        }

        tooltipTitle.text = string.IsNullOrEmpty(title) ? "ITEM" : title.ToUpperInvariant();
        tooltipBody.text = string.IsNullOrEmpty(body) ? "No description." : body;
        tooltipGroup.alpha = 1f;
        tooltipGroup.blocksRaycasts = false;
        tooltipRect.SetAsLastSibling();

        Vector3[] corners = new Vector3[4];
        slot.GetWorldCorners(corners);
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, (corners[2] + corners[3]) * 0.5f);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);
        tooltipRect.anchoredPosition = local + new Vector2(12f, 0f);
    }

    public void HideSlotTooltip()
    {
        if (tooltipGroup != null)
        {
            tooltipGroup.alpha = 0f;
            tooltipGroup.blocksRaycasts = false;
        }
    }

    private void RebuildCapacitySlots(Unit unit)
    {
        for (int i = 0; i < slotObjects.Count; i++)
        {
            if (slotObjects[i] != null)
            {
                Destroy(slotObjects[i]);
            }
        }

        slotObjects.Clear();

        List<ItemDefinition> loadout = new List<ItemDefinition>();
        if (unit.Loadout != null)
        {
            if (unit.Loadout.Weapon != null && unit.Loadout.Weapon.Definition != null)
            {
                loadout.Add(unit.Loadout.Weapon.Definition);
            }

            for (int i = 0; i < unit.Loadout.Equipments.Count; i++)
            {
                loadout.Add(unit.Loadout.Equipments[i].Definition);
            }

            for (int i = 0; i < unit.Loadout.Augmentations.Count; i++)
            {
                loadout.Add(unit.Loadout.Augmentations[i].Definition);
            }
        }

        int capacity = Mathf.Max(0, unit.Capacity);
        float slotsHeight = capacity <= 0
            ? 0f
            : capacity * PortraitSize + Mathf.Max(0, capacity - 1) * SlotGap;
        slotColumn.sizeDelta = new Vector2(PortraitSize, slotsHeight);

        for (int i = 0; i < capacity; i++)
        {
            ItemDefinition item = i < loadout.Count ? loadout[i] : null;
            slotObjects.Add(CreateCapacitySlot(i, item));
        }
    }

    private GameObject CreateCapacitySlot(int index, ItemDefinition item)
    {
        GameObject slot = new GameObject("Slot_" + index, typeof(RectTransform), typeof(CanvasRenderer));
        slot.transform.SetParent(slotColumn, false);
        RectTransform rect = slot.GetComponent<RectTransform>();
        LayoutElement layout = slot.AddComponent<LayoutElement>();
        layout.preferredWidth = PortraitSize;
        layout.preferredHeight = PortraitSize;
        layout.minWidth = PortraitSize;
        layout.minHeight = PortraitSize;
        rect.sizeDelta = new Vector2(PortraitSize, PortraitSize);

        Image hit = slot.AddComponent<Image>();
        hit.color = Color.clear;
        hit.raycastTarget = true;

        bool filled = item != null;
        if (filled)
        {
            GameObject fillObject = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer));
            fillObject.transform.SetParent(slot.transform, false);
            HudRoundedRect fill = fillObject.AddComponent<HudRoundedRect>();
            fill.color = SlotFill;
            fill.CornerRadius = 10f;
            fill.raycastTarget = false;
            Stretch(fill.rectTransform);

            GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer));
            iconObject.transform.SetParent(slot.transform, false);
            HudVectorIcon icon = iconObject.AddComponent<HudVectorIcon>();
            icon.IconType = IconForItem(item);
            icon.color = IconColor;
            icon.raycastTarget = false;
            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = new Vector2(18f, 18f);
            iconRect.offsetMax = new Vector2(-18f, -18f);
        }
        else
        {
            GameObject outlineObject = new GameObject("Outline", typeof(RectTransform), typeof(CanvasRenderer));
            outlineObject.transform.SetParent(slot.transform, false);
            HudDottedRoundedRect outline = outlineObject.AddComponent<HudDottedRoundedRect>();
            outline.color = SlotEmpty;
            outline.CornerRadius = 10f;
            outline.raycastTarget = false;
            Stretch(outline.rectTransform);
        }

        InspectCapacitySlot hover = slot.AddComponent<InspectCapacitySlot>();
        hover.Bind(this, DisplayName(item), item != null ? item.Description : string.Empty, filled);
        return slot;
    }

    private static string DisplayName(ItemDefinition item)
    {
        if (item == null)
        {
            return string.Empty;
        }

        if (!string.IsNullOrWhiteSpace(item.ItemName))
        {
            return item.ItemName;
        }

        return item.name;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static HudIconType IconForItem(ItemDefinition definition)
    {
        if (definition == null)
        {
            return HudIconType.Equipment;
        }

        if (definition is AugmentationDefinition &&
            (definition.HudIcon == HudIconType.Move ||
             definition.HudIcon == HudIconType.Equipment))
        {
            return HudIconType.Augment;
        }

        if (definition.HudIcon != HudIconType.Move)
        {
            return definition.HudIcon;
        }

        foreach (AbilityDefinition ability in definition.GetGrantedAbilities())
        {
            if (ability == null)
            {
                continue;
            }

            if (ability.HudIcon != HudIconType.Move)
            {
                return ability.HudIcon;
            }

            if (ability is KickAbilityDefinition)
            {
                return HudIconType.Kick;
            }

            if (ability is GrappleAbilityDefinition)
            {
                return HudIconType.Grapple;
            }

            if (ability is TeleGunAbilityDefinition)
            {
                return HudIconType.TeleGun;
            }

            if (ability is GrenadeAbilityDefinition)
            {
                return HudIconType.Grenade;
            }

            if (ability is FlashbangAbilityDefinition)
            {
                return HudIconType.Flashbang;
            }

            if (ability is BackMortarAbilityDefinition)
            {
                return HudIconType.BackMortar;
            }

            if (ability is ChronosphereAbilityDefinition)
            {
                return HudIconType.Chronosphere;
            }

            if (ability is BeaconAbilityDefinition)
            {
                return HudIconType.Beacon;
            }

            if (ability is ShockGrenadeAbilityDefinition)
            {
                return HudIconType.Shock;
            }

            if (ability is PanicPlatingAbilityDefinition)
            {
                return HudIconType.Armor;
            }

            if (ability is PsionicCoreAbilityDefinition)
            {
                return HudIconType.Psionic;
            }

            if (ability is TileEffectAbilityDefinition tileEffect)
            {
                return tileEffect.Effect != null && tileEffect.Effect.AppliesBurning
                    ? HudIconType.Fire
                    : HudIconType.Smoke;
            }
        }

        return definition is AugmentationDefinition ? HudIconType.Augment : HudIconType.Equipment;
    }

    private void BuildUi()
    {
        GameObject canvasObject = new GameObject("SelectedUnitInspectCanvas");
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 54;
        canvas.pixelPerfect = true;
        canvas.additionalShaderChannels =
            AdditionalCanvasShaderChannels.TexCoord1 |
            AdditionalCanvasShaderChannels.Normal |
            AdditionalCanvasShaderChannels.Tangent;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;
        canvasObject.AddComponent<GraphicRaycaster>();
        canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasGroup = canvasObject.AddComponent<CanvasGroup>();

        GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer));
        panel.transform.SetParent(canvasObject.transform, false);
        panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = new Vector2(PanelLeft, -PanelTop);
        panelRect.sizeDelta = new Vector2(380f, TopPanelHeight);

        HudRoundedRect background = panel.AddComponent<HudRoundedRect>();
        background.raycastTarget = true;
        background.color = PanelColor;
        background.CornerRadius = 12f;

        GameObject portraitFrame = new GameObject("PortraitFrame", typeof(RectTransform), typeof(CanvasRenderer));
        portraitFrame.transform.SetParent(panel.transform, false);
        HudRoundedRect frame = portraitFrame.AddComponent<HudRoundedRect>();
        frame.raycastTarget = false;
        frame.color = SlotFill;
        frame.CornerRadius = 8f;
        RectTransform frameRect = portraitFrame.GetComponent<RectTransform>();
        frameRect.anchorMin = new Vector2(0f, 1f);
        frameRect.anchorMax = new Vector2(0f, 1f);
        frameRect.pivot = new Vector2(0f, 1f);
        frameRect.anchoredPosition = new Vector2(PanelPad, -PanelPad);
        frameRect.sizeDelta = new Vector2(PortraitSize, PortraitSize);

        GameObject portraitObject = new GameObject("Portrait", typeof(RectTransform), typeof(CanvasRenderer));
        portraitObject.transform.SetParent(portraitFrame.transform, false);
        portrait = portraitObject.AddComponent<RawImage>();
        portrait.raycastTarget = false;
        RectTransform portraitRect = portrait.rectTransform;
        portraitRect.anchorMin = Vector2.zero;
        portraitRect.anchorMax = Vector2.one;
        portraitRect.offsetMin = new Vector2(4f, 4f);
        portraitRect.offsetMax = new Vector2(-4f, -4f);

        portraitView = gameObject.GetComponent<InspectPortraitView>();
        if (portraitView == null)
        {
            portraitView = gameObject.AddComponent<InspectPortraitView>();
        }

        portraitView.Bind(portrait);

        float textX = PanelPad + PortraitSize + 12f;

        titleText = CreateText(panel.transform, "Title", 20, FontStyles.Bold, ValueColor);
        RectTransform titleRect = titleText.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0f, 1f);
        titleRect.anchoredPosition = new Vector2(textX, -PanelPad);
        titleRect.sizeDelta = new Vector2(-(textX + PanelPad), 26f);
        titleText.overflowMode = TextOverflowModes.Ellipsis;

        hpText = CreateStat(panel.transform, "HP", textX, -46f);
        moveText = CreateStat(panel.transform, "MOVE", textX + 118f, -46f);

        weaponText = CreateText(panel.transform, "Weapon", 16, FontStyles.Bold, ValueColor);
        RectTransform weaponRect = weaponText.rectTransform;
        weaponRect.anchorMin = new Vector2(0f, 1f);
        weaponRect.anchorMax = new Vector2(1f, 1f);
        weaponRect.pivot = new Vector2(0f, 1f);
        weaponRect.anchoredPosition = new Vector2(textX, -78f);
        weaponRect.sizeDelta = new Vector2(-(textX + PanelPad), 22f);
        weaponText.overflowMode = TextOverflowModes.Ellipsis;

        damageText = CreateStat(panel.transform, "DMG", textX, -108f);
        rangeText = CreateStat(panel.transform, "RANGE", textX + 118f, -108f, 58f);

        GameObject column = new GameObject("CapacityColumn", typeof(RectTransform));
        column.transform.SetParent(canvasObject.transform, false);
        slotColumn = column.GetComponent<RectTransform>();
        slotColumn.anchorMin = new Vector2(0f, 1f);
        slotColumn.anchorMax = new Vector2(0f, 1f);
        slotColumn.pivot = new Vector2(0f, 1f);
        slotColumn.anchoredPosition = new Vector2(
            PanelLeft + PanelPad,
            -(PanelTop + PanelPad + PortraitSize + SlotGap + PortraitSize * 0.5f));
        slotColumn.sizeDelta = new Vector2(PortraitSize, PortraitSize * 3f);

        VerticalLayoutGroup slotLayout = column.AddComponent<VerticalLayoutGroup>();
        slotLayout.spacing = SlotGap;
        slotLayout.childAlignment = TextAnchor.UpperCenter;
        slotLayout.childControlWidth = false;
        slotLayout.childControlHeight = false;
        slotLayout.childForceExpandWidth = false;
        slotLayout.childForceExpandHeight = false;

        BuildTooltip(canvasObject.transform);
    }

    private void BuildTooltip(Transform canvas)
    {
        GameObject tooltip = new GameObject("ItemTooltip", typeof(RectTransform), typeof(CanvasRenderer), typeof(CanvasGroup));
        tooltip.transform.SetParent(canvas, false);
        tooltipRect = tooltip.GetComponent<RectTransform>();
        tooltipRect.anchorMin = new Vector2(0.5f, 0.5f);
        tooltipRect.anchorMax = new Vector2(0.5f, 0.5f);
        tooltipRect.pivot = new Vector2(0f, 1f);
        tooltipRect.sizeDelta = new Vector2(440f, 260f);

        HudRoundedRect background = tooltip.AddComponent<HudRoundedRect>();
        background.raycastTarget = false;
        background.color = new Color(0.06f, 0.06f, 0.08f, 0.96f);
        background.CornerRadius = 10f;
        tooltipGroup = tooltip.GetComponent<CanvasGroup>();
        tooltipGroup.alpha = 0f;
        tooltipGroup.blocksRaycasts = false;

        tooltipTitle = CreateText(tooltip.transform, "Title", 24, FontStyles.Bold, ValueColor);
        RectTransform titleRect = tooltipTitle.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0f, 1f);
        titleRect.anchoredPosition = new Vector2(20f, -16f);
        titleRect.sizeDelta = new Vector2(-40f, 32f);
        tooltipTitle.overflowMode = TextOverflowModes.Ellipsis;

        tooltipBody = CreateText(tooltip.transform, "Body", 22, FontStyles.Normal, LabelColor);
        tooltipBody.textWrappingMode = TextWrappingModes.Normal;
        tooltipBody.overflowMode = TextOverflowModes.Overflow;
        RectTransform bodyRect = tooltipBody.rectTransform;
        bodyRect.anchorMin = Vector2.zero;
        bodyRect.anchorMax = Vector2.one;
        bodyRect.offsetMin = new Vector2(20f, 16f);
        bodyRect.offsetMax = new Vector2(-20f, -52f);
    }

    private TMP_Text CreateStat(Transform parent, string label, float x, float y, float labelWidth = 52f)
    {
        TMP_Text labelText = CreateText(parent, label + "Label", 13, FontStyles.Bold, LabelColor);
        RectTransform labelRect = labelText.rectTransform;
        labelRect.anchorMin = new Vector2(0f, 1f);
        labelRect.anchorMax = new Vector2(0f, 1f);
        labelRect.pivot = new Vector2(0f, 1f);
        labelRect.anchoredPosition = new Vector2(x, y);
        labelRect.sizeDelta = new Vector2(labelWidth, 22f);
        labelText.text = label;
        labelText.alignment = TextAlignmentOptions.Left;

        TMP_Text valueText = CreateText(parent, label + "Value", 18, FontStyles.Bold, ValueColor);
        RectTransform valueRect = valueText.rectTransform;
        valueRect.anchorMin = new Vector2(0f, 1f);
        valueRect.anchorMax = new Vector2(0f, 1f);
        valueRect.pivot = new Vector2(0f, 1f);
        valueRect.anchoredPosition = new Vector2(x + labelWidth, y - 1f);
        valueRect.sizeDelta = new Vector2(56f, 24f);
        valueText.alignment = TextAlignmentOptions.Left;
        return valueText;
    }

    private static string FormatWeaponName(Weapon weapon)
    {
        if (weapon == null || weapon.Definition == null)
        {
            return "Unarmed";
        }

        if (!string.IsNullOrEmpty(weapon.Definition.ItemName))
        {
            return weapon.Definition.ItemName;
        }

        string raw = weapon.Definition.name;
        System.Text.StringBuilder builder = new System.Text.StringBuilder();
        for (int i = 0; i < raw.Length; i++)
        {
            char character = raw[i];
            if (character == '_' || character == '-')
            {
                builder.Append(' ');
                continue;
            }

            if (i > 0 && char.IsUpper(character) && char.IsLower(raw[i - 1]))
            {
                builder.Append(' ');
            }

            builder.Append(builder.Length == 0 || builder[builder.Length - 1] == ' '
                ? char.ToUpperInvariant(character)
                : character);
        }

        return builder.Length > 0 ? builder.ToString() : "Weapon";
    }

    private static TMP_Text CreateText(Transform parent, string objectName, float size, FontStyles style, Color color)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        TMP_Text text = textObject.GetComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.extraPadding = true;
        text.overflowMode = TextOverflowModes.Overflow;
        text.alignment = TextAlignmentOptions.Left;
        return text;
    }
}
