using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TurnBannerView : MonoBehaviour
{
    private static readonly Color PlayerFill = new Color(0.16f, 0.42f, 0.92f, 1f);
    private static readonly Color EnemyFill = new Color(0.86f, 0.16f, 0.2f, 1f);
    private static readonly Vector2 RestPosition = new Vector2(0f, -22f);

    private CanvasGroup canvasGroup;
    private CanvasGroup bannerGroup;
    private RectTransform bannerRect;
    private HudHalftonePlate plate;
    private Material plateMaterial;
    private TMP_Text label;
    private Coroutine replace;
    private bool hasPhase;
    private bool showingPlayer = true;

    public void Initialise()
    {
        BuildUi();
        ApplyPhase(true);
        hasPhase = true;
        showingPlayer = true;
        Hide();
    }

    public void OnStateChanged(GameState state)
    {
        if (state == GameState.Combat)
        {
            Show();
        }
        else
        {
            Hide();
        }
    }

    public void HandlePhaseChanged(bool isPlayerPhase)
    {
        if (label == null)
        {
            return;
        }

        if (!hasPhase)
        {
            ApplyPhase(isPlayerPhase);
            hasPhase = true;
            showingPlayer = isPlayerPhase;
            return;
        }

        if (showingPlayer == isPlayerPhase)
        {
            return;
        }

        if (replace != null)
        {
            StopCoroutine(replace);
        }

        replace = StartCoroutine(ReplacePhase(isPlayerPhase));
    }

    private void ApplyPhase(bool isPlayerPhase)
    {
        showingPlayer = isPlayerPhase;
        label.text = isPlayerPhase ? "PLAYER TURN" : "ENEMY TURN";
        if (plateMaterial != null && plateMaterial.HasProperty("_BaseColor"))
        {
            plateMaterial.SetColor("_BaseColor", isPlayerPhase ? PlayerFill : EnemyFill);
        }
    }

    private void BuildUi()
    {
        GameObject canvasObject = new GameObject("TurnBannerCanvas");
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 52;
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

        canvasGroup = canvasObject.AddComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        GameObject banner = new GameObject("Banner", typeof(RectTransform));
        banner.transform.SetParent(canvasObject.transform, false);
        bannerRect = banner.GetComponent<RectTransform>();
        bannerRect.anchorMin = new Vector2(0.5f, 1f);
        bannerRect.anchorMax = new Vector2(0.5f, 1f);
        bannerRect.pivot = new Vector2(0.5f, 1f);
        bannerRect.anchoredPosition = RestPosition;
        bannerRect.sizeDelta = new Vector2(640f, 78f);
        bannerGroup = banner.AddComponent<CanvasGroup>();
        bannerGroup.blocksRaycasts = false;

        GameObject shadowObject = new GameObject("Shadow", typeof(RectTransform), typeof(CanvasRenderer));
        shadowObject.transform.SetParent(banner.transform, false);
        RectTransform shadowRect = shadowObject.GetComponent<RectTransform>();
        shadowRect.anchorMin = Vector2.zero;
        shadowRect.anchorMax = Vector2.one;
        shadowRect.offsetMin = new Vector2(7f, -8f);
        shadowRect.offsetMax = new Vector2(7f, -8f);
        HudRoundedRect shadow = shadowObject.AddComponent<HudRoundedRect>();
        shadow.raycastTarget = false;
        shadow.color = new Color(0f, 0f, 0f, 0.5f);
        shadow.CornerRadius = 20f;

        GameObject plateObject = new GameObject("Plate", typeof(RectTransform), typeof(CanvasRenderer));
        plateObject.transform.SetParent(banner.transform, false);
        RectTransform plateRect = plateObject.GetComponent<RectTransform>();
        plateRect.anchorMin = Vector2.zero;
        plateRect.anchorMax = Vector2.one;
        plateRect.offsetMin = Vector2.zero;
        plateRect.offsetMax = Vector2.zero;
        plate = plateObject.AddComponent<HudHalftonePlate>();
        plate.raycastTarget = false;
        plate.color = Color.white;
        plateMaterial = PresentationMaterials.CreateHudHalftone(PlayerFill);
        plate.material = plateMaterial;

        GameObject textObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(banner.transform, false);
        label = textObject.GetComponent<TextMeshProUGUI>();
        label.text = "PLAYER TURN";
        label.fontSize = 38;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.characterSpacing = 10f;
        label.extraPadding = true;
        label.overflowMode = TextOverflowModes.Overflow;
        RectTransform textRect = label.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(18f, 4f);
        textRect.offsetMax = new Vector2(-18f, -6f);
    }

    private IEnumerator ReplacePhase(bool isPlayerPhase)
    {
        Vector2 start = bannerRect.anchoredPosition;
        float elapsed = 0f;
        const float outDuration = 0.16f;
        while (elapsed < outDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(elapsed / outDuration);
            float eased = u * u;
            bannerRect.anchoredPosition = start + new Vector2(0f, Mathf.Lerp(0f, 36f, eased));
            bannerRect.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.55f, eased), 1f);
            bannerGroup.alpha = 1f - eased;
            yield return null;
        }

        ApplyPhase(isPlayerPhase);
        bannerRect.anchoredPosition = RestPosition + new Vector2(0f, 32f);
        bannerRect.localScale = new Vector3(1.04f, 0.7f, 1f);
        bannerGroup.alpha = 0f;

        elapsed = 0f;
        const float inDuration = 0.28f;
        while (elapsed < inDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(elapsed / inDuration);
            float back = EaseOutBack(u);
            bannerRect.anchoredPosition = RestPosition + new Vector2(0f, Mathf.Lerp(32f, 0f, back));
            float squash = 1f + Mathf.Sin(u * Mathf.PI) * 0.07f;
            bannerRect.localScale = new Vector3(Mathf.Lerp(1.04f, 1f, back), squash, 1f);
            bannerGroup.alpha = Mathf.Clamp01(u * 1.7f);
            yield return null;
        }

        bannerRect.anchoredPosition = RestPosition;
        bannerRect.localScale = Vector3.one;
        bannerGroup.alpha = 1f;
        replace = null;
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float inv = t - 1f;
        return 1f + c3 * inv * inv * inv + c1 * inv * inv;
    }

    private void Show()
    {
        canvasGroup.alpha = 1f;
    }

    private void Hide()
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
        }
    }
}
