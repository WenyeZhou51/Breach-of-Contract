using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EnemyInspectView : MonoBehaviour
{
    private static readonly Color PanelColor = new Color(0.05f, 0.05f, 0.06f, 0.94f);
    private static readonly Color LabelColor = new Color(0.7f, 0.7f, 0.72f, 1f);
    private static readonly Color ValueColor = Color.white;

    private CanvasGroup canvasGroup;
    private RawImage portrait;
    private InspectPortraitView portraitView;
    private TMP_Text titleText;
    private TMP_Text rangeText;
    private TMP_Text moveText;
    private TMP_Text hpText;
    private TMP_Text damageText;
    private TMP_Text patternText;

    public void Initialise()
    {
        BuildUi();
        Hide();
    }

    public void Show(Unit unit, int index)
    {
        if (unit == null)
        {
            Hide();
            return;
        }

        titleText.text = FormatTitle(unit, index);
        portraitView.Show(unit);
        rangeText.text = unit.EquippedWeapon != null ? unit.EquippedWeapon.MaxRange.ToString() : "-";
        moveText.text = unit.MovementRange.ToString();
        hpText.text = $"{unit.healthComponent.CurrentHealth}/{unit.healthComponent.MaxHealth}";
        damageText.text = FormatDamage(unit);
        patternText.text = ResolvePattern(unit);
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;
    }

    public void Hide()
    {
        if (canvasGroup == null)
        {
            return;
        }

        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        portraitView?.Hide();
    }

    private static string FormatTitle(Unit unit, int index)
    {
        string className = unit.Definition != null ? unit.Definition.ClassName : unit.Name;
        return $"{className.ToUpperInvariant()}  {index:00}";
    }

    private static string FormatDamage(Unit unit)
    {
        if (unit.EquippedWeapon == null)
        {
            return "-";
        }

        IntRange damage = unit.EquippedWeapon.BaseDamage;
        return damage.Min == damage.Max ? damage.Min.ToString() : $"{damage.Min}-{damage.Max}";
    }

    private static string ResolvePattern(Unit unit)
    {
        if (unit.IsStunned)
        {
            return "STUNNED — skips next turn.";
        }

        if (unit.BlocksAttacksFromFront)
        {
            return "Melee attacker with a shield. Immune to attacks from the front.";
        }

        if (unit.BehaviorDefinition != null && !string.IsNullOrWhiteSpace(unit.BehaviorDefinition.PatternDescription))
        {
            return unit.BehaviorDefinition.PatternDescription;
        }

        return "Melee attacker that charges at the closest unit.";
    }

    private void BuildUi()
    {
        GameObject canvasObject = new GameObject("EnemyInspectCanvas");
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 55;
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

        GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer));
        panel.transform.SetParent(canvasObject.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(1f, 1f);
        panelRect.anchorMax = new Vector2(1f, 1f);
        panelRect.pivot = new Vector2(1f, 1f);
        panelRect.anchoredPosition = new Vector2(-24f, -24f);
        panelRect.sizeDelta = new Vector2(360f, 248f);

        HudRoundedRect background = panel.AddComponent<HudRoundedRect>();
        background.raycastTarget = true;
        background.color = PanelColor;
        background.CornerRadius = 12f;
        canvasGroup = panel.AddComponent<CanvasGroup>();

        GameObject portraitFrame = new GameObject("PortraitFrame", typeof(RectTransform), typeof(CanvasRenderer));
        portraitFrame.transform.SetParent(panel.transform, false);
        HudRoundedRect frame = portraitFrame.AddComponent<HudRoundedRect>();
        frame.raycastTarget = false;
        frame.color = new Color(0.02f, 0.02f, 0.025f, 1f);
        frame.CornerRadius = 8f;
        RectTransform frameRect = portraitFrame.GetComponent<RectTransform>();
        frameRect.anchorMin = new Vector2(0f, 1f);
        frameRect.anchorMax = new Vector2(0f, 1f);
        frameRect.pivot = new Vector2(0f, 1f);
        frameRect.anchoredPosition = new Vector2(16f, -16f);
        frameRect.sizeDelta = new Vector2(96f, 96f);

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

        titleText = CreateText(panel.transform, "Title", 22, FontStyles.Bold, ValueColor);
        RectTransform titleRect = titleText.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0f, 1f);
        titleRect.anchoredPosition = new Vector2(118f, -18f);
        titleRect.sizeDelta = new Vector2(-134f, 28f);

        rangeText = CreateStat(panel.transform, "RANGE", 118f, -54f);
        moveText = CreateStat(panel.transform, "MOVE", 118f, -80f);
        hpText = CreateStat(panel.transform, "HP", 240f, -54f);
        damageText = CreateStat(panel.transform, "DMG", 240f, -80f);

        patternText = CreateText(panel.transform, "Pattern", 16, FontStyles.Normal, LabelColor);
        patternText.textWrappingMode = TextWrappingModes.Normal;
        patternText.alignment = TextAlignmentOptions.TopLeft;
        RectTransform patternRect = patternText.rectTransform;
        patternRect.anchorMin = new Vector2(0f, 0f);
        patternRect.anchorMax = new Vector2(1f, 1f);
        patternRect.offsetMin = new Vector2(16f, 16f);
        patternRect.offsetMax = new Vector2(-16f, -124f);
    }

    private TMP_Text CreateStat(Transform parent, string label, float x, float y)
    {
        TMP_Text labelText = CreateText(parent, label + "Label", 14, FontStyles.Bold, LabelColor);
        RectTransform labelRect = labelText.rectTransform;
        labelRect.anchorMin = new Vector2(0f, 1f);
        labelRect.anchorMax = new Vector2(0f, 1f);
        labelRect.pivot = new Vector2(0f, 1f);
        labelRect.anchoredPosition = new Vector2(x, y);
        labelRect.sizeDelta = new Vector2(48f, 22f);
        labelText.text = label;
        labelText.alignment = TextAlignmentOptions.Left;

        TMP_Text valueText = CreateText(parent, label + "Value", 18, FontStyles.Bold, ValueColor);
        RectTransform valueRect = valueText.rectTransform;
        valueRect.anchorMin = new Vector2(0f, 1f);
        valueRect.anchorMax = new Vector2(0f, 1f);
        valueRect.pivot = new Vector2(0f, 1f);
        valueRect.anchoredPosition = new Vector2(x + 48f, y - 1f);
        valueRect.sizeDelta = new Vector2(56f, 24f);
        valueText.alignment = TextAlignmentOptions.Left;
        return valueText;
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
