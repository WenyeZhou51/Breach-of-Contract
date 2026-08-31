using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The screen that closes out a job inside the Run scene. Victory settles up and
/// sends the squad back to Cybercity; defeat drops the campaign entirely.
/// </summary>
public class ContractOutcomeView : MonoBehaviour
{
    private CampaignRegistry campaignRegistry;
    private ContractResolutionManager contractResolutionManager;
    private PresentationAudioLibrary audioLibrary;

    private CanvasGroup canvasGroup;
    private TMP_Text headline;
    private TMP_Text summary;
    private TMP_Text feeLabel;
    private RectTransform detailList;
    private TownButton continueButton;

    public void Initialise(
        CampaignRegistry campaignRegistry,
        ContractResolutionManager contractResolutionManager,
        PresentationAudioLibrary audioLibrary)
    {
        this.campaignRegistry = campaignRegistry;
        this.contractResolutionManager = contractResolutionManager;
        this.audioLibrary = audioLibrary;

        BuildUi();
        TownUiFactory.SetVisible(canvasGroup, false);
    }

    public void OnStateChanged(GameState state)
    {
        if (state == GameState.ContractComplete)
        {
            ShowVictory();
            return;
        }

        if (state == GameState.Defeat)
        {
            ShowDefeat();
            return;
        }

        TownUiFactory.SetVisible(canvasGroup, false);
    }

    private void BuildUi()
    {
        canvasGroup = TownUiFactory.CreateCanvas(gameObject, "ContractOutcomeCanvas", 80);
        RectTransform root = (RectTransform)canvasGroup.transform;

        HudRoundedRect backdrop = TownUiFactory.CreatePanel(root, "Backdrop", new Color(0.02f, 0.02f, 0.03f, 0.92f), 0f);
        TownUiFactory.Stretch(backdrop.rectTransform, 0f, 0f, 0f, 0f);
        backdrop.raycastTarget = true;

        RectTransform card = TownUiFactory.CreatePanel(root, "Card", TownUiFactory.Panel, 16f).rectTransform;
        card.anchorMin = new Vector2(0.5f, 0.5f);
        card.anchorMax = new Vector2(0.5f, 0.5f);
        card.pivot = new Vector2(0.5f, 0.5f);
        card.sizeDelta = new Vector2(900f, 720f);
        card.anchoredPosition = Vector2.zero;

        headline = TownUiFactory.CreateLabel(
            card, "Headline", string.Empty, 46f, TownUiFactory.TextPrimary, TextAlignmentOptions.Center, true);
        headline.characterSpacing = 10f;
        AnchorTop(headline.rectTransform, 44f, 56f);

        summary = TownUiFactory.CreateLabel(
            card, "Summary", string.Empty, 20f, TownUiFactory.TextMuted, TextAlignmentOptions.Center);
        AnchorTop(summary.rectTransform, 108f, 30f);

        feeLabel = TownUiFactory.CreateLabel(
            card, "Fee", string.Empty, 34f, TownUiFactory.Gold, TextAlignmentOptions.Center, true);
        AnchorTop(feeLabel.rectTransform, 152f, 46f);

        RectTransform listFrame = TownUiFactory.CreatePanel(card, "Details", TownUiFactory.PanelRaised, 12f).rectTransform;
        listFrame.anchorMin = Vector2.zero;
        listFrame.anchorMax = Vector2.one;
        listFrame.offsetMin = new Vector2(40f, 116f);
        listFrame.offsetMax = new Vector2(-40f, -216f);

        detailList = TownUiFactory.CreateRect(listFrame, "DetailList");
        TownUiFactory.Stretch(detailList, 18f, 18f, 18f, 18f);
        TownUiFactory.AsList(detailList, 8f);

        continueButton = TownUiFactory.CreateButton(card, "CONTINUE", new Vector2(360f, 60f), OnContinuePressed, 22f);
        continueButton.Rect.anchorMin = new Vector2(0.5f, 0f);
        continueButton.Rect.anchorMax = new Vector2(0.5f, 0f);
        continueButton.Rect.pivot = new Vector2(0.5f, 0f);
        continueButton.Rect.sizeDelta = new Vector2(360f, 60f);
        continueButton.Rect.anchoredPosition = new Vector2(0f, 36f);
    }

    private void ShowVictory()
    {
        TownUiFactory.SetVisible(canvasGroup, true);

        ContractResultData result = campaignRegistry.LastResult;

        headline.text = "CONTRACT COMPLETE";
        headline.color = TownUiFactory.TextPrimary;
        summary.text = result != null && result.Contract != null
            ? $"{result.Contract.ContractName} · {result.Contract.Client}"
            : "Job closed.";

        feeLabel.gameObject.SetActive(true);
        feeLabel.text = result != null ? $"FEE  +{result.GoldEarned}g" : string.Empty;

        continueButton.SetText("BACK TO CYBERCITY");
        BuildVictoryDetails(result);
        PresentationAudio.Play(this, audioLibrary != null ? audioLibrary.MoneyCollect : null);
    }

    private void ShowDefeat()
    {
        TownUiFactory.SetVisible(canvasGroup, true);

        headline.text = "SQUAD LOST";
        headline.color = TownUiFactory.Danger;
        summary.text = "Nobody walked out. The contract dies with them.";
        feeLabel.gameObject.SetActive(false);

        continueButton.SetText("BACK TO MAIN MENU");

        ClearList();
        AddLine("Every character, every credit and every contract is gone.", string.Empty, TownUiFactory.TextMuted);
        AddLine("Start a new game to take another job.", string.Empty, TownUiFactory.TextDisabled);
    }

    private void BuildVictoryDetails(ContractResultData result)
    {
        ClearList();

        if (result == null)
        {
            return;
        }

        for (int i = 0; i < result.Casualties.Count; i++)
        {
            AddLine($"{result.Casualties[i]} did not make it home", "KIA", TownUiFactory.Danger);
        }

        for (int i = 0; i < result.QuirksGained.Count; i++)
        {
            QuirkAwardData award = result.QuirksGained[i];
            AddLine(
                $"{award.Member.Name} picked up {award.Quirk.QuirkName}",
                award.Quirk.Description,
                TownUiFactory.Gold);
        }

        for (int i = 0; i < result.ExperienceGained.Count; i++)
        {
            ExperienceGainData gain = result.ExperienceGained[i];
            string levelText = gain.LevelAfter > gain.LevelBefore
                ? $"LEVEL {gain.LevelBefore} → {gain.LevelAfter}"
                : $"L{gain.LevelAfter}  {gain.XpTowardNext}/{gain.XpRequiredNext}";
            AddLine(
                $"{gain.Name}  +{gain.XpGained} XP  ({gain.KillXp} kill / {gain.MissionXp} job)",
                levelText,
                gain.LevelAfter > gain.LevelBefore ? TownUiFactory.Gold : TownUiFactory.Positive);
        }

        foreach (RosterMemberData member in campaignRegistry.Roster)
        {
            AddLine(
                member.Name,
                $"{member.CurrentHealth} / {member.MaxHealth} HP",
                member.IsWounded ? TownUiFactory.Danger : TownUiFactory.Positive);
        }
    }

    private void AddLine(string label, string value, Color valueColor)
    {
        RectTransform row = TownUiFactory.CreateListRow(detailList, 42f, TownUiFactory.Panel);

        TMP_Text name = TownUiFactory.CreateLabel(
            row, "Label", label, 19f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left);
        TownUiFactory.PlaceLeft(name.rectTransform, 16f, 460f, 24f);

        if (string.IsNullOrEmpty(value))
        {
            return;
        }

        TMP_Text detail = TownUiFactory.CreateLabel(
            row, "Value", value, 17f, valueColor, TextAlignmentOptions.Right);
        TownUiFactory.PlaceRight(detail.rectTransform, 16f, 280f, 24f);
    }

    private void ClearList()
    {
        for (int i = detailList.childCount - 1; i >= 0; i--)
        {
            Transform child = detailList.GetChild(i);
            child.SetParent(null, false);
            Destroy(child.gameObject);
        }
    }

    private void OnContinuePressed()
    {
        ContractResultData result = campaignRegistry.LastResult;

        if (result != null && result.Victory)
        {
            contractResolutionManager.CompleteContract();
            return;
        }

        contractResolutionManager.AbandonRun();
    }

    private static void AnchorTop(RectTransform rect, float topOffset, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(40f, -(topOffset + height));
        rect.offsetMax = new Vector2(-40f, -topOffset);
    }
}
