using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The contract board: pick the next job, read the map and the opposition, and
/// deploy. Deployment is the only place the town hands control back to the run.
/// </summary>
public class ContractPanelView : TownPanelView
{
    private readonly CampaignRegistry campaignRegistry;
    private readonly ContractLibrary contractLibrary;
    private readonly ContractRewardSystem contractRewardSystem;
    private readonly System.Action<ContractDefinition> onDeploy;

    private readonly Dictionary<ChunkDefinition, Texture2D> previewTextures =
        new Dictionary<ChunkDefinition, Texture2D>();

    private RectTransform contractList;
    private RectTransform briefColumn;
    private TMP_Text briefTitle;
    private TMP_Text briefClient;
    private TMP_Text briefDescription;
    private RawImage mapPreview;
    private RectTransform enemyList;
    private TMP_Text rewardLabel;
    private TownButton deployButton;

    public ContractPanelView(
        CampaignRegistry campaignRegistry,
        ContractLibrary contractLibrary,
        ContractRewardSystem contractRewardSystem,
        System.Action<ContractDefinition> onDeploy)
    {
        this.campaignRegistry = campaignRegistry;
        this.contractLibrary = contractLibrary;
        this.contractRewardSystem = contractRewardSystem;
        this.onDeploy = onDeploy;
    }

    public override string Title => "Contract Center";
    public override string NavLabel => "CONTRACTS";

    protected override void BuildContent(RectTransform content)
    {
        contractList = TownUiFactory.CreateRect(content, "Contracts");
        contractList.anchorMin = Vector2.zero;
        contractList.anchorMax = new Vector2(0.34f, 1f);
        contractList.offsetMin = Vector2.zero;
        contractList.offsetMax = new Vector2(-10f, 0f);
        TownUiFactory.AsList(contractList, 10f);

        briefColumn = TownUiFactory.CreatePanel(content, "Brief", TownUiFactory.PanelRaised).rectTransform;
        briefColumn.anchorMin = new Vector2(0.34f, 0f);
        briefColumn.anchorMax = Vector2.one;
        briefColumn.offsetMin = new Vector2(10f, 0f);
        briefColumn.offsetMax = Vector2.zero;

        briefTitle = TownUiFactory.CreateLabel(
            briefColumn, "BriefTitle", string.Empty, 26f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left, true);
        briefTitle.characterSpacing = 3f;
        AnchorTop(briefTitle.rectTransform, 20f, 34f, 20f);

        briefClient = TownUiFactory.CreateLabel(
            briefColumn, "BriefClient", string.Empty, 17f, TownUiFactory.TextMuted, TextAlignmentOptions.Left);
        AnchorTop(briefClient.rectTransform, 56f, 24f, 20f);

        briefDescription = TownUiFactory.CreateLabel(
            briefColumn, "BriefBody", string.Empty, 17f, TownUiFactory.TextMuted, TextAlignmentOptions.TopLeft);
        AnchorTop(briefDescription.rectTransform, 84f, 56f, 20f);

        BuildMapPreview();
        BuildOpposition();
        BuildFooter();
    }

    private void BuildMapPreview()
    {
        RectTransform frame = TownUiFactory.CreatePanel(briefColumn, "MapFrame", TownUiFactory.Backdrop, 10f).rectTransform;
        frame.anchorMin = new Vector2(0f, 1f);
        frame.anchorMax = new Vector2(0f, 1f);
        frame.pivot = new Vector2(0f, 1f);
        frame.sizeDelta = new Vector2(300f, 300f);
        frame.anchoredPosition = new Vector2(20f, -150f);

        GameObject imageObject = new GameObject("MapPreview", typeof(RectTransform), typeof(CanvasRenderer));
        imageObject.transform.SetParent(frame, false);
        mapPreview = imageObject.AddComponent<RawImage>();
        mapPreview.raycastTarget = false;
        RectTransform imageRect = (RectTransform)imageObject.transform;
        TownUiFactory.Stretch(imageRect, 12f, 12f, 12f, 12f);
    }

    private void BuildOpposition()
    {
        TMP_Text heading = TownUiFactory.CreateLabel(
            briefColumn, "OppositionHeading", "OPPOSITION", 19f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left, true);
        heading.characterSpacing = 4f;
        RectTransform headingRect = heading.rectTransform;
        headingRect.anchorMin = new Vector2(0f, 1f);
        headingRect.anchorMax = new Vector2(1f, 1f);
        headingRect.pivot = new Vector2(0.5f, 1f);
        headingRect.offsetMin = new Vector2(340f, -178f);
        headingRect.offsetMax = new Vector2(-20f, -150f);

        enemyList = TownUiFactory.CreateRect(briefColumn, "EnemyList");
        enemyList.anchorMin = new Vector2(0f, 1f);
        enemyList.anchorMax = new Vector2(1f, 1f);
        enemyList.pivot = new Vector2(0.5f, 1f);
        enemyList.offsetMin = new Vector2(340f, -450f);
        enemyList.offsetMax = new Vector2(-20f, -186f);
        TownUiFactory.AsList(enemyList, 8f);
    }

    private void BuildFooter()
    {
        rewardLabel = TownUiFactory.CreateLabel(
            briefColumn, "Reward", string.Empty, 24f, TownUiFactory.Gold, TextAlignmentOptions.Left, true);
        RectTransform rewardRect = rewardLabel.rectTransform;
        rewardRect.anchorMin = new Vector2(0f, 0f);
        rewardRect.anchorMax = new Vector2(0.55f, 0f);
        rewardRect.pivot = new Vector2(0f, 0f);
        rewardRect.offsetMin = new Vector2(20f, 26f);
        rewardRect.offsetMax = new Vector2(-10f, 70f);

        deployButton = TownUiFactory.CreateButton(
            briefColumn,
            "DEPLOY",
            new Vector2(240f, 56f),
            () =>
            {
                if (campaignRegistry.SelectedContract != null)
                {
                    onDeploy?.Invoke(campaignRegistry.SelectedContract);
                }
            },
            22f);
        RectTransform deployRect = deployButton.Rect;
        deployRect.anchorMin = new Vector2(1f, 0f);
        deployRect.anchorMax = new Vector2(1f, 0f);
        deployRect.pivot = new Vector2(1f, 0f);
        deployRect.sizeDelta = new Vector2(240f, 56f);
        deployRect.anchoredPosition = new Vector2(-20f, 20f);
    }

    public override void Refresh()
    {
        Subtitle.text = "One job at a time. The fee scales with the body count.";

        IReadOnlyList<ContractDefinition> contracts = contractLibrary != null
            ? (IReadOnlyList<ContractDefinition>)contractLibrary.Contracts
            : System.Array.Empty<ContractDefinition>();

        if (campaignRegistry.SelectedContract == null && contracts.Count > 0)
        {
            campaignRegistry.SelectedContract = contracts[0];
        }

        BuildContractList(contracts);
        BuildBrief();
    }

    private void BuildContractList(IReadOnlyList<ContractDefinition> contracts)
    {
        ClearChildren(contractList);

        for (int i = 0; i < contracts.Count; i++)
        {
            ContractDefinition contract = contracts[i];
            if (contract == null)
            {
                continue;
            }

            RectTransform row = TownUiFactory.CreateListRow(contractList, 76f, TownUiFactory.Panel);

            TownButton select = TownUiFactory.CreateButton(
                row,
                string.Empty,
                new Vector2(0f, 76f),
                () =>
                {
                    campaignRegistry.SelectedContract = contract;
                    Refresh();
                });
            TownUiFactory.Stretch(select.Rect, 0f, 0f, 0f, 0f);
            select.Label.gameObject.SetActive(false);
            select.SetSelected(contract == campaignRegistry.SelectedContract);

            TMP_Text name = TownUiFactory.CreateLabel(
                row, "Name", contract.ContractName, 20f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left, true);
            TownUiFactory.PlaceLeft(name.rectTransform, 16f, 300f, 26f);
            name.rectTransform.anchoredPosition = new Vector2(16f, 16f);
            name.raycastTarget = false;

            TMP_Text detail = TownUiFactory.CreateLabel(
                row,
                "Detail",
                $"{contract.EnemyCount} hostiles  ·  {contractRewardSystem.CalculateGold(contract)}g",
                16f,
                TownUiFactory.TextMuted,
                TextAlignmentOptions.Left);
            TownUiFactory.PlaceLeft(detail.rectTransform, 16f, 300f, 22f);
            detail.rectTransform.anchoredPosition = new Vector2(16f, -14f);
            detail.raycastTarget = false;
        }
    }

    private void BuildBrief()
    {
        ContractDefinition contract = campaignRegistry.SelectedContract;

        if (contract == null)
        {
            briefTitle.text = "NO CONTRACTS AVAILABLE";
            briefClient.text = string.Empty;
            briefDescription.text = string.Empty;
            rewardLabel.text = string.Empty;
            mapPreview.texture = null;
            mapPreview.color = new Color(1f, 1f, 1f, 0f);
            ClearChildren(enemyList);
            deployButton.SetInteractable(false);
            return;
        }

        briefTitle.text = contract.ContractName.ToUpperInvariant();
        briefClient.text = string.IsNullOrEmpty(contract.Client) ? "Client withheld" : $"Client: {contract.Client}";
        briefDescription.text = contract.Description;
        rewardLabel.text = $"FEE  {contractRewardSystem.CalculateGold(contract)}g";

        SetPreview(contract.Map);
        BuildEnemyRows(contract);

        deployButton.SetInteractable(HasDeployableSquad());
        deployButton.SetText(HasDeployableSquad() ? "DEPLOY" : "NO SQUAD");
    }

    private bool HasDeployableSquad()
    {
        IReadOnlyList<RosterMemberData> roster = campaignRegistry.Roster;

        for (int i = 0; i < roster.Count; i++)
        {
            if (roster[i].IsAlive)
            {
                return true;
            }
        }

        return false;
    }

    private void SetPreview(ChunkDefinition map)
    {
        if (map == null)
        {
            mapPreview.texture = null;
            mapPreview.color = new Color(1f, 1f, 1f, 0f);
            return;
        }

        if (!previewTextures.TryGetValue(map, out Texture2D texture) || texture == null)
        {
            texture = ChunkPreviewTextureFactory.Create(map);
            previewTextures[map] = texture;
        }

        mapPreview.texture = texture;
        mapPreview.color = texture != null ? Color.white : new Color(1f, 1f, 1f, 0f);
    }

    private void BuildEnemyRows(ContractDefinition contract)
    {
        ClearChildren(enemyList);

        List<KeyValuePair<UnitDefinition, int>> breakdown = contract.GetEnemyBreakdown();

        if (breakdown.Count == 0)
        {
            TMP_Text empty = TownUiFactory.CreateLabel(
                enemyList, "Empty", "Intel pending.", 17f, TownUiFactory.TextDisabled);
            empty.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
            return;
        }

        foreach (KeyValuePair<UnitDefinition, int> entry in breakdown)
        {
            RectTransform row = TownUiFactory.CreateListRow(enemyList, 44f, TownUiFactory.Panel);

            TMP_Text name = TownUiFactory.CreateLabel(
                row, "Name", entry.Key.ClassName, 19f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left);
            TownUiFactory.PlaceLeft(name.rectTransform, 16f, 260f, 24f);

            TMP_Text stats = TownUiFactory.CreateLabel(
                row,
                "Stats",
                $"x{entry.Value}  ·  {entry.Key.MaxHealth.Min}-{entry.Key.MaxHealth.Max} HP",
                17f,
                TownUiFactory.TextMuted,
                TextAlignmentOptions.Right);
            TownUiFactory.PlaceRight(stats.rectTransform, 16f, 260f, 24f);
        }
    }

    /// <summary>Preview textures are created outside the asset database, so they need manual cleanup.</summary>
    public void ReleaseTextures()
    {
        foreach (KeyValuePair<ChunkDefinition, Texture2D> entry in previewTextures)
        {
            if (entry.Value != null)
            {
                Object.Destroy(entry.Value);
            }
        }

        previewTextures.Clear();
    }
}
