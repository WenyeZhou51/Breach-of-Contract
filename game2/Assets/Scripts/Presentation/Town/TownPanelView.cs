using TMPro;
using UnityEngine;

/// <summary>
/// One service window inside the Cybercity hub. Panels read the campaign and
/// call town systems; they never write campaign data themselves.
/// </summary>
public abstract class TownPanelView
{
    private RectTransform root;

    protected RectTransform Content { get; private set; }
    protected TMP_Text Subtitle { get; private set; }

    public abstract string Title { get; }
    public virtual string NavLabel => Title;

    public void Build(Transform parent)
    {
        root = TownUiFactory.CreateRect(parent, GetType().Name);
        TownUiFactory.Stretch(root, 0f, 0f, 0f, 0f);

        HudRoundedRect background = TownUiFactory.CreatePanel(root, "Background", TownUiFactory.Panel, 14f);
        TownUiFactory.Stretch(background.rectTransform, 0f, 0f, 0f, 0f);

        TMP_Text title = TownUiFactory.CreateLabel(
            root, "Title", Title.ToUpperInvariant(), 30f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left, true);
        title.characterSpacing = 5f;
        AnchorTop(title.rectTransform, 22f, 40f);

        Subtitle = TownUiFactory.CreateLabel(
            root, "Subtitle", string.Empty, 19f, TownUiFactory.TextMuted, TextAlignmentOptions.Left);
        AnchorTop(Subtitle.rectTransform, 62f, 26f);

        Content = TownUiFactory.CreateRect(root, "Content");
        Content.anchorMin = Vector2.zero;
        Content.anchorMax = Vector2.one;
        Content.offsetMin = new Vector2(28f, 24f);
        Content.offsetMax = new Vector2(-28f, -96f);

        BuildContent(Content);
    }

    public void SetVisible(bool visible)
    {
        if (root != null)
        {
            root.gameObject.SetActive(visible);
        }
    }

    protected abstract void BuildContent(RectTransform content);

    public abstract void Refresh();

    /// <summary>
    /// Detaches before destroying: Destroy is deferred to end of frame, so a row
    /// left parented would still be measured by the layout group this frame.
    /// </summary>
    protected static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            child.SetParent(null, false);
            Object.Destroy(child.gameObject);
        }
    }

    /// <summary>Pins a full-width element a fixed distance below its parent's top edge.</summary>
    protected static void AnchorTop(RectTransform rect, float topOffset, float height, float inset = 28f)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(inset, -(topOffset + height));
        rect.offsetMax = new Vector2(-inset, -topOffset);
    }
}
