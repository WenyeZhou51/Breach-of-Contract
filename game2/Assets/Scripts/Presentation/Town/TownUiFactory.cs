using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Shared builder for the procedurally-built macro screens. Keeps the town and
/// the contract screens on the same palette and metrics as the combat HUD.
/// </summary>
public static class TownUiFactory
{
    public static readonly Color Backdrop = new Color(0.04f, 0.04f, 0.06f, 1f);
    public static readonly Color Panel = new Color(0.07f, 0.07f, 0.09f, 1f);
    public static readonly Color PanelRaised = new Color(0.11f, 0.11f, 0.14f, 1f);
    public static readonly Color ButtonReady = Color.black;
    public static readonly Color ButtonActive = new Color(0.16f, 0.16f, 0.2f, 1f);
    public static readonly Color ButtonDisabled = new Color(0.13f, 0.13f, 0.14f, 1f);
    public static readonly Color TextPrimary = Color.white;
    public static readonly Color TextMuted = new Color(0.62f, 0.62f, 0.66f, 1f);
    public static readonly Color TextDisabled = new Color(1f, 1f, 1f, 0.28f);
    public static readonly Color Gold = new Color(0.98f, 0.78f, 0.25f, 1f);
    public static readonly Color Danger = new Color(0.89f, 0.28f, 0.26f, 1f);
    public static readonly Color Positive = new Color(0.38f, 0.79f, 0.48f, 1f);

    public static CanvasGroup CreateCanvas(GameObject host, string name, int sortingOrder)
    {
        GameObject canvasObject = new GameObject(name);
        canvasObject.transform.SetParent(host.transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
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
        return canvasObject.AddComponent<CanvasGroup>();
    }

    public static RectTransform CreateRect(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    public static RectTransform Stretch(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
        return rect;
    }

    public static HudRoundedRect CreatePanel(Transform parent, string name, Color color, float cornerRadius = 12f)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(parent, false);

        HudRoundedRect graphic = go.AddComponent<HudRoundedRect>();
        graphic.color = color;
        graphic.CornerRadius = cornerRadius;
        graphic.raycastTarget = false;
        return graphic;
    }

    public static TMP_Text CreateLabel(
        Transform parent,
        string name,
        string content,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.Left,
        bool bold = false)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        TMP_Text text = go.GetComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.overflowMode = TextOverflowModes.Truncate;
        text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        return text;
    }

    public static HudVectorIcon CreateIcon(Transform parent, HudIconType iconType, float size, Color color)
    {
        GameObject go = new GameObject(iconType.ToString(), typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(parent, false);

        HudVectorIcon icon = go.AddComponent<HudVectorIcon>();
        icon.IconType = iconType;
        icon.color = color;
        icon.raycastTarget = false;
        icon.rectTransform.sizeDelta = new Vector2(size, size);
        return icon;
    }

    public static TownButton CreateButton(
        Transform parent,
        string label,
        Vector2 size,
        UnityAction onClick,
        float fontSize = 22f)
    {
        GameObject go = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = size;

        LayoutElement layout = go.AddComponent<LayoutElement>();
        layout.preferredWidth = size.x;
        layout.preferredHeight = size.y;
        layout.minHeight = size.y;

        HudRoundedRect background = go.AddComponent<HudRoundedRect>();
        background.color = ButtonReady;
        background.CornerRadius = 10f;
        background.raycastTarget = true;

        Button button = go.AddComponent<Button>();
        button.targetGraphic = background;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.85f, 0.85f, 0.9f, 1f);
        colors.pressedColor = new Color(0.7f, 0.7f, 0.75f, 1f);
        colors.disabledColor = Color.white;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(onClick);

        TMP_Text text = CreateLabel(go.transform, "Label", label, fontSize, TextPrimary, TextAlignmentOptions.Center, true);
        text.characterSpacing = 2f;
        Stretch(text.rectTransform, 12f, 0f, 12f, 0f);

        return new TownButton(button, background, text);
    }

    public static HorizontalLayoutGroup AsRow(RectTransform rect, float spacing, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        HorizontalLayoutGroup layout = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = spacing;
        layout.childAlignment = alignment;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        return layout;
    }

    public static VerticalLayoutGroup AsColumn(RectTransform rect, float spacing, TextAnchor alignment = TextAnchor.UpperLeft)
    {
        VerticalLayoutGroup layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = spacing;
        layout.childAlignment = alignment;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        return layout;
    }

    /// <summary>
    /// Vertical list whose rows fill the container width and keep their own height.
    /// </summary>
    public static VerticalLayoutGroup AsList(RectTransform rect, float spacing)
    {
        VerticalLayoutGroup layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = spacing;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childForceExpandWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandHeight = false;
        return layout;
    }

    public static RectTransform CreateListRow(Transform parent, float height, Color color)
    {
        GameObject go = new GameObject("Row", typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(parent, false);

        HudRoundedRect background = go.AddComponent<HudRoundedRect>();
        background.color = color;
        background.CornerRadius = 8f;
        background.raycastTarget = false;

        LayoutElement layout = go.AddComponent<LayoutElement>();
        layout.preferredHeight = height;
        layout.minHeight = height;

        return go.GetComponent<RectTransform>();
    }

    /// <summary>Anchors a child to the left edge of its row at a fixed width.</summary>
    public static RectTransform PlaceLeft(RectTransform rect, float x, float width, float height = 0f)
    {
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.sizeDelta = new Vector2(width, height > 0f ? height : rect.sizeDelta.y);
        rect.anchoredPosition = new Vector2(x, 0f);
        return rect;
    }

    /// <summary>Anchors a child to the right edge of its row at a fixed width.</summary>
    public static RectTransform PlaceRight(RectTransform rect, float x, float width, float height = 0f)
    {
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.sizeDelta = new Vector2(width, height > 0f ? height : rect.sizeDelta.y);
        rect.anchoredPosition = new Vector2(-x, 0f);
        return rect;
    }

    public static void SetVisible(CanvasGroup group, bool visible)
    {
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }
}

public sealed class TownButton
{
    public readonly Button Button;
    public readonly HudRoundedRect Background;
    public readonly TMP_Text Label;

    public RectTransform Rect => (RectTransform)Button.transform;

    public TownButton(Button button, HudRoundedRect background, TMP_Text label)
    {
        Button = button;
        Background = background;
        Label = label;
    }

    public void SetInteractable(bool interactable)
    {
        Button.interactable = interactable;
        Background.color = interactable ? TownUiFactory.ButtonReady : TownUiFactory.ButtonDisabled;
        Label.color = interactable ? TownUiFactory.TextPrimary : TownUiFactory.TextDisabled;
    }

    public void SetSelected(bool selected)
    {
        Background.color = selected ? TownUiFactory.ButtonActive : TownUiFactory.ButtonReady;
    }

    public void SetText(string text)
    {
        Label.text = text;
    }

    public void SetActive(bool active)
    {
        Button.gameObject.SetActive(active);
    }
}
