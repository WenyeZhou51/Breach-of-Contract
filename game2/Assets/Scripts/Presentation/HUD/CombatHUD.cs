using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CombatHUD : MonoBehaviour
{
    private static readonly Color BoxReady = Color.black;
    private static readonly Color BoxArmed = new Color(0.08f, 0.08f, 0.09f, 1f);
    private static readonly Color BoxDisabled = new Color(0.13f, 0.13f, 0.14f, 1f);
    private static readonly Color IconReady = new Color(0.62f, 0.62f, 0.64f, 1f);
    private static readonly Color IconDisabled = new Color(0.62f, 0.62f, 0.64f, 0.28f);
    private static readonly Color LabelReady = Color.white;
    private static readonly Color LabelDisabled = new Color(1f, 1f, 1f, 0.28f);

    private PlayerController playerController;
    private TargetingSystem targetingSystem;
    private AbilityValidator abilityValidator;

    private CanvasGroup canvasGroup;
    private RectTransform actionRow;
    private ActionBox moveBox;
    private ActionBox attackBox;
    private ActionBox endTurnBox;
    private readonly List<ActionBox> extraBoxes = new List<ActionBox>();
    private Unit extraBoxesUnit;

    public void Initialise(
        PlayerController playerController,
        TargetingSystem targetingSystem,
        AbilityValidator abilityValidator)
    {
        this.playerController = playerController;
        this.targetingSystem = targetingSystem;
        this.abilityValidator = abilityValidator;
        BuildUi();
        Hide();
    }

    public void OnStateChanged(GameState state)
    {
        if (state == GameState.Combat)
        {
            Show();
            Refresh(playerController != null ? playerController.CurrentUnit : null);
        }
        else
        {
            Hide();
        }
    }

    public void HandleActiveUnitChanged(Unit unit)
    {
        extraBoxesUnit = null;
        Refresh(playerController != null ? playerController.CurrentUnit : unit);
    }

    private void Refresh(Unit unit)
    {
        if (moveBox == null)
        {
            return;
        }

        RebuildExtraBoxes(unit);
        UpdateChargeBadges(unit);

        bool playerTurn = unit != null &&
            (unit.Team == Team.Player || unit.IsControlled) &&
            !playerController.IsBusy &&
            !unit.IsTurnComplete;
        bool canMove = playerTurn && abilityValidator.CanUseAction(unit, AbilityCategory.Movement);
        bool canAttack = playerTurn &&
            abilityValidator.CanUseAction(unit, AbilityCategory.Attack) &&
            abilityValidator.CanAffordWeaponAttack(unit);
        Ability armed = targetingSystem != null ? targetingSystem.CurrentAbility : null;
        bool targetingArmed = armed != null;

        moveBox.SetVisible(canMove);
        attackBox.SetVisible(canAttack);
        endTurnBox.SetVisible(playerTurn);
        moveBox.SetState(canMove, playerTurn && !targetingArmed && canMove);
        attackBox.SetState(canAttack, playerTurn && armed is AttackAbility);
        endTurnBox.SetState(playerTurn, false);

        foreach (ActionBox extra in extraBoxes)
        {
            bool canArm = playerTurn &&
                extra.Ability != null &&
                abilityValidator.CanUseAction(unit, extra.Ability.Category) &&
                abilityValidator.CanAfford(unit, extra.Ability) &&
                HasRemainingUse(unit, extra);
            if (extra.Ability is not ITileReachQuery)
            {
                canArm = playerTurn && extra.Ability.CanExecute(unit, new AbilityTarget
                {
                    GridPos = unit.GridPos,
                    Occupant = unit
                });
            }

            extra.SetVisible(canArm);
            extra.SetState(canArm, playerTurn && extra.Ability != null && extra.Ability == armed);
        }

        ResizeRow();
    }

    private void BuildUi()
    {
        GameObject canvasObject = new GameObject("CombatHUDCanvas");
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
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
        canvasGroup = canvasObject.AddComponent<CanvasGroup>();

        GameObject row = new GameObject("ActionRow", typeof(RectTransform));
        row.transform.SetParent(canvasObject.transform, false);
        actionRow = row.GetComponent<RectTransform>();
        actionRow.anchorMin = new Vector2(0.5f, 0f);
        actionRow.anchorMax = new Vector2(0.5f, 0f);
        actionRow.pivot = new Vector2(0.5f, 0f);
        actionRow.anchoredPosition = new Vector2(0f, 28f);
        actionRow.sizeDelta = new Vector2(700f, 118f);

        HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        moveBox = CreateActionBox(row.transform, "MOVE", HudIconType.Move, () => playerController.OnMovePressed());
        attackBox = CreateActionBox(row.transform, "ATTACK", HudIconType.Attack, () => playerController.OnAttackPressed());
        endTurnBox = CreateActionBox(row.transform, "END TURN", HudIconType.EndTurn, () => playerController.OnEndTurnPressed());
    }

    private void RebuildExtraBoxes(Unit unit)
    {
        if (actionRow == null)
        {
            return;
        }

        List<ExtraAction> extras = CollectExtraActions(unit);
        if (unit == extraBoxesUnit && extraBoxes.Count == extras.Count)
        {
            return;
        }

        ClearExtraBoxes();
        extraBoxesUnit = unit;

        if (unit == null)
        {
            ResizeRow();
            return;
        }

        int endTurnIndex = endTurnBox.Button.transform.GetSiblingIndex();
        foreach (ExtraAction extra in extras)
        {
            Ability captured = extra.Ability;
            ActionBox box = CreateActionBox(
                actionRow,
                extra.Label,
                extra.Icon,
                () =>
                {
                    if (captured != null)
                    {
                        playerController.OnAbilitySelected(captured);
                    }
                });
            box.Ability = captured;
            box.Equipment = extra.Equipment;
            box.Button.transform.SetSiblingIndex(endTurnIndex);
            endTurnIndex++;
            extraBoxes.Add(box);
        }

        ResizeRow();
    }

    private void ClearExtraBoxes()
    {
        foreach (ActionBox box in extraBoxes)
        {
            if (box.Button != null)
            {
                Object.Destroy(box.Button.gameObject);
            }
        }

        extraBoxes.Clear();
    }

    private void ResizeRow()
    {
        int count = VisibleBoxCount();
        actionRow.sizeDelta = new Vector2(Mathf.Max(1, count) * 216f + Mathf.Max(0, count - 1) * 12f, 118f);
    }

    private int VisibleBoxCount()
    {
        int count = 0;
        if (moveBox != null && moveBox.IsVisible)
        {
            count++;
        }

        if (attackBox != null && attackBox.IsVisible)
        {
            count++;
        }

        if (endTurnBox != null && endTurnBox.IsVisible)
        {
            count++;
        }

        for (int i = 0; i < extraBoxes.Count; i++)
        {
            if (extraBoxes[i].IsVisible)
            {
                count++;
            }
        }

        return count;
    }

    private static List<ExtraAction> CollectExtraActions(Unit unit)
    {
        List<ExtraAction> extras = new List<ExtraAction>();
        if (unit == null)
        {
            return extras;
        }

        HashSet<Ability> boxed = new HashSet<Ability>();
        if (unit.Loadout != null)
        {
            foreach (Equipment equipment in unit.Loadout.Equipments)
            {
                if (equipment == null || equipment.Definition == null)
                {
                    continue;
                }

                bool grantedAny = false;
                foreach (AbilityDefinition granted in equipment.Definition.GetGrantedAbilities())
                {
                    grantedAny = true;
                    Ability ability = FindAbility(unit, granted);
                    extras.Add(new ExtraAction(
                        BoxLabel(ability, equipment),
                        IconFor(ability, equipment),
                        ability,
                        equipment));
                    if (ability != null)
                    {
                        boxed.Add(ability);
                    }
                }

                if (!grantedAny)
                {
                    extras.Add(new ExtraAction(
                        BoxLabel(null, equipment),
                        IconFor(null, equipment),
                        null,
                        equipment));
                }
            }
        }

        foreach (Ability ability in unit.Abilities)
        {
            if (ability is MoveAbility || ability is AttackAbility || boxed.Contains(ability))
            {
                continue;
            }

            extras.Add(new ExtraAction(
                BoxLabel(ability, null),
                IconFor(ability, null),
                ability,
                null));
        }

        return extras;
    }

    private static Ability FindAbility(Unit unit, AbilityDefinition definition)
    {
        if (definition == null)
        {
            return null;
        }

        foreach (Ability ability in unit.Abilities)
        {
            if (ability.Definition == definition)
            {
                return ability;
            }
        }

        return null;
    }

    private static string BoxLabel(Ability ability, Equipment equipment)
    {
        if (ability != null && !string.IsNullOrEmpty(ability.Name))
        {
            return ability.Name.ToUpperInvariant();
        }

        if (equipment != null &&
            equipment.Definition != null &&
            !string.IsNullOrEmpty(equipment.Definition.ItemName))
        {
            return equipment.Definition.ItemName.ToUpperInvariant();
        }

        return "ITEM";
    }

    private static HudIconType IconFor(Ability ability, Equipment equipment)
    {
        if (ability != null &&
            ability.Definition != null &&
            ability.Definition.HudIcon != HudIconType.Move)
        {
            return ability.Definition.HudIcon;
        }

        if (equipment != null &&
            equipment.Definition != null &&
            equipment.Definition.HudIcon != HudIconType.Move)
        {
            return equipment.Definition.HudIcon;
        }

        if (ability is KickAbility)
        {
            return HudIconType.Kick;
        }

        if (ability is HunkerDownAbility)
        {
            return HudIconType.Hunker;
        }

        if (ability is GrenadeAbility)
        {
            return HudIconType.Grenade;
        }

        if (ability is GrappleAbility)
        {
            return HudIconType.Grapple;
        }

        if (ability is TeleGunAbility)
        {
            return HudIconType.TeleGun;
        }

        if (ability is FlashbangAbility)
        {
            return HudIconType.Flashbang;
        }

        if (ability is BackMortarAbility)
        {
            return HudIconType.BackMortar;
        }

        if (ability is ChronosphereAbility)
        {
            return HudIconType.Chronosphere;
        }

        if (ability is BeaconAbility)
        {
            return HudIconType.Beacon;
        }

        if (ability is ShockGrenadeAbility)
        {
            return HudIconType.Shock;
        }

        if (ability is PanicPlatingAbility)
        {
            return HudIconType.Armor;
        }

        if (ability is PsionicCoreAbility)
        {
            return HudIconType.Psionic;
        }

        if (ability is TileEffectAbility tileEffect &&
            tileEffect.Definition is TileEffectAbilityDefinition tileDef &&
            tileDef.Effect != null &&
            tileDef.Effect.AppliesBurning)
        {
            return HudIconType.Fire;
        }

        if (ability is TileEffectAbility)
        {
            return HudIconType.Smoke;
        }

        return HudIconType.Equipment;
    }

    private ActionBox CreateActionBox(
        Transform parent,
        string label,
        HudIconType iconType,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject box = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer));
        box.transform.SetParent(parent, false);

        RectTransform rect = box.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(216f, 112f);

        LayoutElement layout = box.AddComponent<LayoutElement>();
        layout.preferredWidth = 216f;
        layout.preferredHeight = 112f;

        HudRoundedRect background = box.AddComponent<HudRoundedRect>();
        background.raycastTarget = true;
        background.color = BoxReady;
        background.CornerRadius = 10f;

        Button button = box.AddComponent<Button>();
        button.targetGraphic = background;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        colors.disabledColor = Color.white;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(onClick);

        GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer));
        iconObject.transform.SetParent(box.transform, false);
        HudVectorIcon icon = iconObject.AddComponent<HudVectorIcon>();
        icon.IconType = iconType;
        icon.color = IconReady;
        icon.raycastTarget = false;
        RectTransform iconRect = icon.rectTransform;
        iconRect.anchorMin = new Vector2(0.5f, 0.58f);
        iconRect.anchorMax = new Vector2(0.5f, 0.58f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(56f, 56f);
        iconRect.anchoredPosition = Vector2.zero;

        TMP_Text labelText = CreateLabel(box.transform, label);
        TMP_Text chargeText = CreateChargeBadge(box.transform);

        return new ActionBox
        {
            Button = button,
            Background = background,
            Icon = icon,
            Label = labelText,
            ChargeLabel = chargeText
        };
    }

    private static TMP_Text CreateChargeBadge(Transform parent)
    {
        GameObject textObject = new GameObject("Charges", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);

        TMP_Text text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = string.Empty;
        text.fontSize = 20;
        text.alignment = TextAlignmentOptions.TopRight;
        text.color = LabelReady;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.fontStyle = FontStyles.Bold;
        text.extraPadding = true;
        text.overflowMode = TextOverflowModes.Overflow;
        text.gameObject.SetActive(false);

        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.sizeDelta = new Vector2(40f, 28f);
        rect.anchoredPosition = new Vector2(-10f, -8f);
        return text;
    }

    private void UpdateChargeBadges(Unit unit)
    {
        foreach (ActionBox extra in extraBoxes)
        {
            extra.SetCharges(RemainingUses(unit, extra));
        }
    }

    private static bool HasRemainingUse(Unit unit, ActionBox box)
    {
        Equipment equipment = box.Equipment ?? FindGrantingEquipment(unit, box.Ability);
        return equipment == null || equipment.HasRemainingUse;
    }

    private static int RemainingUses(Unit unit, ActionBox box)
    {
        Equipment equipment = box.Equipment ?? FindGrantingEquipment(unit, box.Ability);
        if (equipment == null || !equipment.HasUseLimit)
        {
            return 0;
        }

        return equipment.RemainingUses;
    }

    private static Equipment FindGrantingEquipment(Unit unit, Ability ability)
    {
        if (unit == null || unit.Loadout == null || ability == null || ability.Definition == null)
        {
            return null;
        }

        return unit.Loadout.FindEquipmentGranting(ability.Definition);
    }

    private static TMP_Text CreateLabel(Transform parent, string content)
    {
        GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);

        TMP_Text text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = 22;
        text.alignment = TextAlignmentOptions.Center;
        text.color = LabelReady;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.fontStyle = FontStyles.Bold;
        text.characterSpacing = 2f;
        text.extraPadding = true;
        text.overflowMode = TextOverflowModes.Overflow;

        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.16f);
        rect.anchorMax = new Vector2(0.5f, 0.16f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(200f, 28f);
        rect.anchoredPosition = Vector2.zero;
        return text;
    }

    private void Show()
    {
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
    }

    private void Hide()
    {
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    private readonly struct ExtraAction
    {
        public readonly string Label;
        public readonly HudIconType Icon;
        public readonly Ability Ability;
        public readonly Equipment Equipment;

        public ExtraAction(string label, HudIconType icon, Ability ability, Equipment equipment)
        {
            Label = label;
            Icon = icon;
            Ability = ability;
            Equipment = equipment;
        }
    }

    private sealed class ActionBox
    {
        public Button Button;
        public HudRoundedRect Background;
        public HudVectorIcon Icon;
        public TMP_Text Label;
        public TMP_Text ChargeLabel;
        public Ability Ability;
        public Equipment Equipment;

        public bool IsVisible => Button != null && Button.gameObject.activeSelf;

        public void SetVisible(bool visible)
        {
            if (Button != null)
            {
                Button.gameObject.SetActive(visible);
            }
        }

        public void SetState(bool enabled, bool armed)
        {
            Button.interactable = enabled;
            Background.color = !enabled ? BoxDisabled : armed ? BoxArmed : BoxReady;
            Icon.color = enabled ? IconReady : IconDisabled;
            Label.color = enabled ? LabelReady : LabelDisabled;
            if (ChargeLabel != null)
            {
                ChargeLabel.color = enabled ? LabelReady : LabelDisabled;
            }
        }

        public void SetCharges(int charges)
        {
            if (ChargeLabel == null)
            {
                return;
            }

            bool show = charges > 0;
            ChargeLabel.gameObject.SetActive(show);
            if (show)
            {
                ChargeLabel.text = charges.ToString();
            }
        }
    }
}
