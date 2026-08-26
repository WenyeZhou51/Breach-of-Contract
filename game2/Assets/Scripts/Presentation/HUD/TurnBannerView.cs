using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TurnBannerView : MonoBehaviour
{
    private static readonly Color FrameColor = new Color(0.05f, 0.05f, 0.07f, 0.92f);
    private static readonly Color PlayerFill = new Color(0.1f, 0.28f, 0.56f, 1f);
    private static readonly Color PlayerAccent = new Color(0.45f, 0.78f, 1f, 1f);
    private static readonly Color PlayerIdle = new Color(0.08f, 0.12f, 0.2f, 0.78f);
    private static readonly Color EnemyFill = new Color(0.52f, 0.1f, 0.12f, 1f);
    private static readonly Color EnemyAccent = new Color(1f, 0.42f, 0.38f, 1f);
    private static readonly Color EnemyIdle = new Color(0.18f, 0.07f, 0.08f, 0.78f);

    private CanvasGroup canvasGroup;
    private HudRoundedRect playerFill;
    private HudRoundedRect playerGlow;
    private HudRoundedRect enemyFill;
    private HudRoundedRect enemyGlow;
    private TMP_Text playerLabel;
    private TMP_Text enemyLabel;
    private RectTransform playerPanel;
    private RectTransform enemyPanel;
    private Coroutine pulse;

    public void Initialise()
    {
        BuildUi();
        HandlePhaseChanged(true);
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
        if (playerFill == null)
        {
            return;
        }

        playerFill.color = isPlayerPhase ? PlayerFill : PlayerIdle;
        playerGlow.color = isPlayerPhase ? new Color(PlayerAccent.r, PlayerAccent.g, PlayerAccent.b, 0.38f) : Color.clear;
        playerLabel.color = isPlayerPhase ? Color.white : new Color(0.62f, 0.72f, 0.86f, 0.55f);
        playerLabel.text = isPlayerPhase ? "PLAYER TURN" : "PLAYER";

        enemyFill.color = isPlayerPhase ? EnemyIdle : EnemyFill;
        enemyGlow.color = isPlayerPhase ? Color.clear : new Color(EnemyAccent.r, EnemyAccent.g, EnemyAccent.b, 0.4f);
        enemyLabel.color = isPlayerPhase ? new Color(0.9f, 0.68f, 0.66f, 0.5f) : Color.white;
        enemyLabel.text = isPlayerPhase ? "ENEMY" : "ENEMY TURN";

        if (pulse != null)
        {
            StopCoroutine(pulse);
        }

        pulse = StartCoroutine(PulseActive(isPlayerPhase));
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

        GameObject root = new GameObject("Banner", typeof(RectTransform));
        root.transform.SetParent(canvasObject.transform, false);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 1f);
        rootRect.anchorMax = new Vector2(0.5f, 1f);
        rootRect.pivot = new Vector2(0.5f, 1f);
        rootRect.anchoredPosition = new Vector2(0f, -16f);
        rootRect.sizeDelta = new Vector2(560f, 64f);

        CreateRect("Shadow", root.transform, new Vector2(4f, -5f), new Vector2(560f, 64f), new Color(0f, 0f, 0f, 0.45f), 20f);
        CreateRect("Frame", root.transform, Vector2.zero, new Vector2(560f, 64f), FrameColor, 20f);
        CreateRect("InnerLine", root.transform, Vector2.zero, new Vector2(548f, 52f), new Color(1f, 1f, 1f, 0.06f), 16f);

        playerPanel = CreateSide(
            root.transform,
            "PlayerSide",
            new Vector2(-138f, 0f),
            true,
            out playerGlow,
            out playerFill,
            out playerLabel,
            "PLAYER TURN",
            PlayerFill,
            PlayerAccent);

        GameObject vsObject = new GameObject("Versus", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        vsObject.transform.SetParent(root.transform, false);
        TMP_Text vsLabel = vsObject.GetComponent<TextMeshProUGUI>();
        vsLabel.text = "VS";
        vsLabel.fontSize = 16;
        vsLabel.fontStyle = FontStyles.Bold;
        vsLabel.alignment = TextAlignmentOptions.Center;
        vsLabel.color = new Color(0.82f, 0.82f, 0.86f, 0.7f);
        vsLabel.raycastTarget = false;
        vsLabel.characterSpacing = 2f;
        RectTransform vsRect = vsLabel.rectTransform;
        vsRect.anchorMin = new Vector2(0.5f, 0.5f);
        vsRect.anchorMax = new Vector2(0.5f, 0.5f);
        vsRect.sizeDelta = new Vector2(48f, 40f);
        vsRect.anchoredPosition = Vector2.zero;

        enemyPanel = CreateSide(
            root.transform,
            "EnemySide",
            new Vector2(138f, 0f),
            false,
            out enemyGlow,
            out enemyFill,
            out enemyLabel,
            "ENEMY",
            EnemyIdle,
            EnemyAccent);
    }

    private static RectTransform CreateSide(
        Transform parent,
        string name,
        Vector2 position,
        bool accentOnLeft,
        out HudRoundedRect glow,
        out HudRoundedRect fill,
        out TMP_Text label,
        string text,
        Color fillColor,
        Color accent)
    {
        GameObject side = new GameObject(name, typeof(RectTransform));
        side.transform.SetParent(parent, false);
        RectTransform sideRect = side.GetComponent<RectTransform>();
        sideRect.anchorMin = new Vector2(0.5f, 0.5f);
        sideRect.anchorMax = new Vector2(0.5f, 0.5f);
        sideRect.sizeDelta = new Vector2(248f, 48f);
        sideRect.anchoredPosition = position;

        glow = CreateRect("Glow", side.transform, Vector2.zero, new Vector2(256f, 56f), Color.clear, 18f);
        fill = CreateRect("Fill", side.transform, Vector2.zero, new Vector2(248f, 48f), fillColor, 14f);
        CreateRect("Accent", side.transform, new Vector2(accentOnLeft ? -114f : 114f, 0f), new Vector2(5f, 30f), accent, 3f);

        GameObject textObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(side.transform, false);
        label = textObject.GetComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = 22;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.characterSpacing = 3.2f;
        label.extraPadding = true;
        RectTransform textRect = label.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(14f, 2f);
        textRect.offsetMax = new Vector2(-14f, -2f);
        return sideRect;
    }

    private static HudRoundedRect CreateRect(
        string name,
        Transform parent,
        Vector2 position,
        Vector2 size,
        Color color,
        float radius)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        HudRoundedRect graphic = obj.AddComponent<HudRoundedRect>();
        graphic.raycastTarget = false;
        graphic.color = color;
        graphic.CornerRadius = radius;
        return graphic;
    }

    private IEnumerator PulseActive(bool isPlayerPhase)
    {
        RectTransform target = isPlayerPhase ? playerPanel : enemyPanel;
        RectTransform other = isPlayerPhase ? enemyPanel : playerPanel;
        other.localScale = Vector3.one;

        float elapsed = 0f;
        const float duration = 0.22f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float scale = 1f + Mathf.Sin(Mathf.Clamp01(elapsed / duration) * Mathf.PI) * 0.045f;
            target.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }

        target.localScale = Vector3.one;
        pulse = null;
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
