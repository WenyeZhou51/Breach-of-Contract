using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DamagePopupVisualiser : MonoBehaviour
{
    private static readonly Color PanelColor = new Color(0.06f, 0.06f, 0.07f, 0.94f);
    private static readonly Color IconColor = new Color(1f, 0.52f, 0.32f, 1f);
    private static readonly Color NumberColor = new Color(1f, 0.94f, 0.78f, 1f);
    private static readonly Color StunColor = new Color(1f, 0.88f, 0.42f, 1f);
    private static readonly Color CritColor = new Color(1f, 0.82f, 0.28f, 1f);
    private static readonly Color HealColor = new Color(0.45f, 0.92f, 0.55f, 1f);

    private UnitViewRegistry unitViewRegistry;
    private GridCoordinateSystem gridCoordinateSystem;
    private RectTransform canvasRect;
    private Camera worldCamera;

    public void Initialise(UnitViewRegistry unitViewRegistry, GridCoordinateSystem gridCoordinateSystem)
    {
        this.unitViewRegistry = unitViewRegistry;
        this.gridCoordinateSystem = gridCoordinateSystem;
        worldCamera = Camera.main;
        BuildCanvas();
    }

    // Damage is applied instantly by the simulation, but the shot/blast
    // presentation takes time to land. Hold the popup until the impact moment.
    private const float DefaultImpactDelaySeconds = 0.4f;

    public void HandleDamageApplied(AttackResult result)
    {
        if (result.Target is not Unit unit)
        {
            return;
        }

        if (result.Immune)
        {
            StartCoroutine(PlayPopup(unit, "IMMUNE", new Color(0.72f, 0.86f, 1f, 1f)));
            return;
        }

        if (result.IsCrit)
        {
            StartCoroutine(PlayPopup(unit, "CRIT " + result.FinalDamage, CritColor));
            return;
        }

        StartCoroutine(PlayPopup(unit, result.FinalDamage.ToString(), NumberColor));
    }

    public void HandleHeal(Unit unit, int amount)
    {
        if (unit == null || amount <= 0)
        {
            return;
        }

        StartCoroutine(PlayPopup(unit, "+" + amount, HealColor, HudIconType.Augment));
    }

    public void HandleBurningChanged(Unit unit, bool burning)
    {
        if (!burning || unit == null)
        {
            return;
        }

        StartCoroutine(PlayPopup(unit, "BURNING", new Color(1f, 0.45f, 0.12f, 1f), HudIconType.Fire));
    }

    public void HandleTemporaryArmorApplied(Unit unit, int amount)
    {
        if (unit == null || amount <= 0)
        {
            return;
        }

        StartCoroutine(PlayPopup(unit, "+" + amount + " ARMOR", new Color(0.75f, 0.85f, 1f, 1f), HudIconType.Armor));
    }

    public void HandleControlChanged(Unit unit, bool controlled)
    {
        if (!controlled || unit == null)
        {
            return;
        }

        StartCoroutine(PlayPopup(unit, "CONTROLLED", new Color(0.78f, 0.45f, 1f, 1f), HudIconType.Psionic));
    }

    public void HandleStunChanged(Unit unit, bool stunned)
    {
        if (!stunned || unit == null)
        {
            return;
        }

        StartCoroutine(PlayPopup(unit, "STUNNED", StunColor, HudIconType.Flashbang));
    }

    private Vector3 ResolveWorldPosition(Unit unit)
    {
        UnitView view = unitViewRegistry != null ? unitViewRegistry.GetUnitView(unit) : null;
        if (view != null)
        {
            return view.transform.position + Vector3.up * 2.89f;
        }

        return gridCoordinateSystem.GridToWorld(unit.GridPos) + Vector3.up * 2.89f;
    }

    private float ImpactDelay(Unit unit)
    {
        UnitView view = unitViewRegistry != null ? unitViewRegistry.GetUnitView(unit) : null;
        if (view != null)
        {
            return view.ResolveImpactFeedbackDelay();
        }

        return DefaultImpactDelaySeconds;
    }

    private IEnumerator PlayPopup(Unit unit, string label, Color numberColor, HudIconType iconType = HudIconType.Damage)
    {
        yield return new WaitForSeconds(ImpactDelay(unit));

        // Resolve the anchor after the delay so knockback / movement during the
        // impact presentation does not leave the popup floating in empty space.
        Vector3 worldPos = ResolveWorldPosition(unit);
        GameObject popup = CreatePopup(label, numberColor, iconType);
        RectTransform rect = popup.GetComponent<RectTransform>();
        CanvasGroup group = popup.GetComponent<CanvasGroup>();

        const float duration = 0.9f;
        const float rise = 56f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            Vector3 follow = worldPos + Vector3.up * (0.35f * t);
            rect.anchoredPosition = WorldToCanvas(follow) + Vector2.up * (rise * t);
            group.alpha = t < 0.55f ? 1f : 1f - (t - 0.55f) / 0.45f;
            yield return null;
        }

        Destroy(popup);
    }

    private GameObject CreatePopup(string label, Color numberColor, HudIconType iconType)
    {
        GameObject popup = new GameObject("DamagePopup", typeof(RectTransform), typeof(CanvasRenderer), typeof(CanvasGroup));
        popup.transform.SetParent(canvasRect, false);

        RectTransform rect = popup.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(104f, 40f);

        HudRoundedRect background = popup.AddComponent<HudRoundedRect>();
        background.raycastTarget = false;
        background.color = PanelColor;
        background.CornerRadius = 10f;

        GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer));
        iconObject.transform.SetParent(popup.transform, false);
        HudVectorIcon icon = iconObject.AddComponent<HudVectorIcon>();
        icon.IconType = iconType;
        icon.color = iconType == HudIconType.Damage ? IconColor : numberColor;
        icon.raycastTarget = false;
        RectTransform iconRect = icon.rectTransform;
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(22f, 22f);
        iconRect.anchoredPosition = new Vector2(20f, 0f);

        GameObject textObject = new GameObject("Amount", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(popup.transform, false);
        TMP_Text text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = label;
        text.fontSize = 22;
        text.alignment = TextAlignmentOptions.Left;
        text.color = numberColor;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.fontStyle = FontStyles.Bold;
        text.extraPadding = true;
        text.overflowMode = TextOverflowModes.Overflow;
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = new Vector2(0f, 0f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.offsetMin = new Vector2(38f, 4f);
        textRect.offsetMax = new Vector2(-10f, -4f);

        return popup;
    }

    private Vector2 WorldToCanvas(Vector3 worldPos)
    {
        if (worldCamera == null)
        {
            worldCamera = Camera.main;
        }

        Vector3 screen = worldCamera != null ? worldCamera.WorldToScreenPoint(worldPos) : worldPos;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);
        return local;
    }

    private void BuildCanvas()
    {
        GameObject canvasObject = new GameObject("DamagePopupCanvas");
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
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

        CanvasGroup group = canvasObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        canvasRect = canvasObject.GetComponent<RectTransform>();
    }
}
