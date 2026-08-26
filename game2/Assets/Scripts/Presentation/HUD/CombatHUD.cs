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
        Refresh(playerController != null ? playerController.CurrentUnit : unit);
    }

    private void Refresh(Unit unit)
    {
        if (moveBox == null)
        {
            return;
        }

        RebuildExtraBoxes(unit);

        bool playerTurn = unit != null && unit.Team == Team.Player && !playerController.IsBusy && !unit.IsTurnComplete;
        bool canMove = playerTurn && abilityValidator.CanUseAction(unit, AbilityCategory.Movement);
        bool canAttack = playerTurn && abilityValidator.CanUseAction(unit, AbilityCategory.Attack);
        Ability armed = targetingSystem != null ? targetingSystem.CurrentAbility : null;
        bool targetingArmed = armed != null;

        moveBox.SetState(canMove, playerTurn && !targetingArmed && canMove);
        attackBox.SetState(canAttack, playerTurn && armed is AttackAbility);
        endTurnBox.SetState(playerTurn, false);

        foreach (ActionBox extra in extraBoxes)
        {
            bool canArm = playerTurn && extra.Ability != null && abilityValidator.CanUseAction(unit, extra.Ability.Category);
            if (extra.Ability is HunkerDownAbility)
            {
                canArm = playerTurn && extra.Ability.CanExecute(unit, new AbilityTarget
                {
                    GridPos = unit.GridPos,
                    Occupant = unit
                });
            }

            extra.SetState(canArm, playerTurn && extra.Ability != null && extra.Ability == armed);
        }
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

        if (unit == extraBoxesUnit && extraBoxes.Count == CountExtraAbilities(unit))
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
        foreach (Ability ability in unit.Abilities)
        {
            if (ability is MoveAbility || ability is AttackAbility)
            {
                continue;
            }

            Ability captured = ability;
            ActionBox box = CreateActionBox(
                actionRow,
                ability.Name.ToUpperInvariant(),
                IconFor(ability),
                () => playerController.OnAbilitySelected(captured));
            box.Ability = captured;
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
        int count = 3 + extraBoxes.Count;
        actionRow.sizeDelta = new Vector2(count * 216f + (count - 1) * 12f, 118f);
    }

    private static int CountExtraAbilities(Unit unit)
    {
        if (unit == null)
        {
            return 0;
        }

        int count = 0;
        foreach (Ability ability in unit.Abilities)
        {
            if (ability is not MoveAbility && ability is not AttackAbility)
            {
                count++;
            }
        }

        return count;
    }

    private static HudIconType IconFor(Ability ability)
    {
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

        return new ActionBox
        {
            Button = button,
            Background = background,
            Icon = icon,
            Label = labelText
        };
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
        text.enableWordWrapping = false;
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

    private sealed class ActionBox
    {
        public Button Button;
        public HudRoundedRect Background;
        public HudVectorIcon Icon;
        public TMP_Text Label;
        public Ability Ability;

        public void SetState(bool enabled, bool armed)
        {
            Button.interactable = enabled;
            Background.color = !enabled ? BoxDisabled : armed ? BoxArmed : BoxReady;
            Icon.color = enabled ? IconReady : IconDisabled;
            Label.color = enabled ? LabelReady : LabelDisabled;
        }
    }
}
