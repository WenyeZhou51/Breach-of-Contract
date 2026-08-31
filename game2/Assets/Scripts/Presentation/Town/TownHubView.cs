using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Cybercity. Owns the header, the service navigation and the service panels;
/// every mutation is delegated to a town system.
/// </summary>
public class TownHubView : MonoBehaviour
{
    private CampaignRegistry campaignRegistry;
    private ContractPanelView contractPanel;
    private ContractPrepView contractPrepView;

    private readonly List<TownPanelView> panels = new List<TownPanelView>();
    private readonly List<TownButton> navButtons = new List<TownButton>();

    private TMP_Text dayLabel;
    private TMP_Text goldLabel;

    private PresentationAudioLibrary audioLibrary;
    private int lastGold = int.MinValue;

    public void Initialise(
        CampaignRegistry campaignRegistry,
        TreatmentSystem treatmentSystem,
        BankSystem bankSystem,
        ShopSystem shopSystem,
        RosterLoadoutSystem rosterLoadoutSystem,
        ContractLibrary contractLibrary,
        ContractRewardSystem contractRewardSystem,
        ApplicationFlowController applicationFlowController,
        PresentationAudioLibrary audioLibrary,
        JobMarketSystem jobMarketSystem,
        ContractPrepSystem contractPrepSystem,
        ExperienceSystem experienceSystem)
    {
        this.campaignRegistry = campaignRegistry;
        this.audioLibrary = audioLibrary;

        contractPrepView = gameObject.GetComponent<ContractPrepView>();
        if (contractPrepView == null)
        {
            contractPrepView = gameObject.AddComponent<ContractPrepView>();
        }

        contractPrepView.Initialise(
            campaignRegistry,
            contractPrepSystem,
            rosterLoadoutSystem,
            experienceSystem,
            applicationFlowController.StartContract,
            null);

        contractPanel = new ContractPanelView(
            campaignRegistry,
            contractLibrary,
            contractRewardSystem,
            contractPrepView.Show);

        panels.Add(contractPanel);
        panels.Add(new SquadPanelView(campaignRegistry, rosterLoadoutSystem, experienceSystem));
        panels.Add(new JobMarketPanelView(campaignRegistry, jobMarketSystem, experienceSystem));
        panels.Add(new TreatmentPanelView(campaignRegistry, treatmentSystem));
        panels.Add(new BankPanelView(campaignRegistry, bankSystem));
        panels.Add(new ShopPanelView(campaignRegistry, shopSystem));

        BuildUi();

        lastGold = campaignRegistry.Gold;
        campaignRegistry.GoldChanged += RefreshHeader;

        Show(0);
    }

    private void OnDestroy()
    {
        if (campaignRegistry != null)
        {
            campaignRegistry.GoldChanged -= RefreshHeader;
        }

        contractPanel?.ReleaseTextures();
    }

    private void BuildUi()
    {
        CanvasGroup canvasGroup = TownUiFactory.CreateCanvas(gameObject, "TownCanvas", 10);
        RectTransform root = (RectTransform)canvasGroup.transform;

        HudRoundedRect backdrop = TownUiFactory.CreatePanel(root, "Backdrop", TownUiFactory.Backdrop, 0f);
        TownUiFactory.Stretch(backdrop.rectTransform, 0f, 0f, 0f, 0f);

        BuildHeader(root);
        BuildNavigation(root);
        BuildPanelHost(root);
    }

    private void BuildHeader(RectTransform root)
    {
        RectTransform header = TownUiFactory.CreateRect(root, "Header");
        header.anchorMin = new Vector2(0f, 1f);
        header.anchorMax = new Vector2(1f, 1f);
        header.pivot = new Vector2(0.5f, 1f);
        header.offsetMin = new Vector2(48f, -116f);
        header.offsetMax = new Vector2(-48f, -32f);

        TMP_Text title = TownUiFactory.CreateLabel(
            header, "Title", "CYBERCITY", 44f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left, true);
        title.characterSpacing = 12f;
        TownUiFactory.PlaceLeft(title.rectTransform, 0f, 620f, 56f);

        dayLabel = TownUiFactory.CreateLabel(
            header, "Day", string.Empty, 22f, TownUiFactory.TextMuted, TextAlignmentOptions.Right);
        TownUiFactory.PlaceRight(dayLabel.rectTransform, 240f, 260f, 34f);

        HudVectorIcon goldIcon = TownUiFactory.CreateIcon(header, HudIconType.Gold, 30f, TownUiFactory.Gold);
        TownUiFactory.PlaceRight(goldIcon.rectTransform, 190f, 30f, 30f);

        goldLabel = TownUiFactory.CreateLabel(
            header, "Gold", string.Empty, 30f, TownUiFactory.Gold, TextAlignmentOptions.Right, true);
        TownUiFactory.PlaceRight(goldLabel.rectTransform, 0f, 180f, 40f);
    }

    private void BuildNavigation(RectTransform root)
    {
        RectTransform nav = TownUiFactory.CreateRect(root, "Navigation");
        nav.anchorMin = new Vector2(0f, 0f);
        nav.anchorMax = new Vector2(0f, 1f);
        nav.pivot = new Vector2(0f, 1f);
        nav.offsetMin = new Vector2(48f, 48f);
        nav.offsetMax = new Vector2(48f + 288f, -140f);
        TownUiFactory.AsColumn(nav, 12f);

        for (int i = 0; i < panels.Count; i++)
        {
            int index = i;
            TownButton button = TownUiFactory.CreateButton(
                nav,
                panels[i].NavLabel,
                new Vector2(288f, 68f),
                () => Show(index),
                21f);
            navButtons.Add(button);
        }
    }

    private void BuildPanelHost(RectTransform root)
    {
        RectTransform host = TownUiFactory.CreateRect(root, "PanelHost");
        host.anchorMin = Vector2.zero;
        host.anchorMax = Vector2.one;
        host.offsetMin = new Vector2(360f, 48f);
        host.offsetMax = new Vector2(-48f, -140f);

        for (int i = 0; i < panels.Count; i++)
        {
            panels[i].Build(host);
            panels[i].SetVisible(false);
        }
    }

    private void Show(int index)
    {
        for (int i = 0; i < panels.Count; i++)
        {
            panels[i].SetVisible(i == index);
            navButtons[i].SetSelected(i == index);
        }

        panels[index].Refresh();
        RefreshHeader();
    }

    private void RefreshHeader()
    {
        int gold = campaignRegistry.Gold;
        if (lastGold != int.MinValue && gold != lastGold)
        {
            PresentationAudio.Play(
                this,
                gold > lastGold
                    ? audioLibrary != null ? audioLibrary.MoneyCollect : null
                    : audioLibrary != null ? audioLibrary.MoneySpent : null);
        }

        lastGold = gold;
        dayLabel.text = $"DAY {campaignRegistry.Day}";
        goldLabel.text = gold.ToString();
    }
}
