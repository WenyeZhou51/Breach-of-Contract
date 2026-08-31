using UnityEngine;
using UnityEngine.SceneManagement;

public class PersistentBootstrapper : MonoBehaviour
{
    public static PersistentBootstrapper Instance { get; private set; }

    [SerializeField] private CampaignContentLibrary campaignContent;
    [SerializeField] private PresentationAudioLibrary presentationAudio;
    [SerializeField] private PerkLibrary perkLibrary;
    [SerializeField] private ProgressionDefinition progressionDefinition;

    public GameStateManager GameStateManager { get; private set; }
    public ApplicationFlowController ApplicationFlowController { get; private set; }

    public CampaignContentLibrary CampaignContent => campaignContent;
    public PresentationAudioLibrary PresentationAudio => presentationAudio;
    public ProgressionDefinition ProgressionDefinition => progressionDefinition;

    public CampaignRegistry CampaignRegistry { get; private set; }
    public CampaignGenerator CampaignGenerator { get; private set; }
    public RosterMemberFactory RosterMemberFactory { get; private set; }
    public RosterLoadoutSystem RosterLoadoutSystem { get; private set; }
    public RosterSnapshotSystem RosterSnapshotSystem { get; private set; }
    public TreatmentSystem TreatmentSystem { get; private set; }
    public BankSystem BankSystem { get; private set; }
    public ShopSystem ShopSystem { get; private set; }
    public QuirkRollSystem QuirkRollSystem { get; private set; }
    public ContractRewardSystem ContractRewardSystem { get; private set; }
    public ExperienceSystem ExperienceSystem { get; private set; }
    public JobMarketSystem JobMarketSystem { get; private set; }
    public ContractPrepSystem ContractPrepSystem { get; private set; }

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        InitialiseServices();
        SceneManager.LoadScene(SceneNames.MainMenu);
        GameStateManager.ChangeState(GameState.MainMenu);
    }

    private void InitialiseServices()
    {
        GameStateManager = new GameStateManager();

        CampaignSettingsDefinition settings = campaignContent != null ? campaignContent.Settings : null;

        PerkSystem perkSystem = new PerkSystem(perkLibrary);
        LevelUpRewardGenerator levelUpRewardGenerator = new LevelUpRewardGenerator(perkSystem);
        UnitNameGenerator unitNameGenerator = new UnitNameGenerator();
        UnitDataGenerator unitDataGenerator = new UnitDataGenerator(levelUpRewardGenerator, unitNameGenerator);

        CampaignRegistry = new CampaignRegistry();
        RosterMemberFactory = new RosterMemberFactory(unitDataGenerator);
        CampaignGenerator = new CampaignGenerator(campaignContent, RosterMemberFactory);
        RosterLoadoutSystem = new RosterLoadoutSystem(CampaignRegistry);
        RosterSnapshotSystem = new RosterSnapshotSystem(CampaignRegistry);
        TreatmentSystem = new TreatmentSystem(CampaignRegistry, settings);
        BankSystem = new BankSystem(CampaignRegistry, settings);
        ShopSystem = new ShopSystem(
            CampaignRegistry,
            RosterLoadoutSystem,
            campaignContent != null ? campaignContent.Shop : null,
            settings);
        QuirkRollSystem = new QuirkRollSystem(
            campaignContent != null ? campaignContent.Quirks : null,
            settings);
        ContractRewardSystem = new ContractRewardSystem();
        ExperienceSystem = new ExperienceSystem(settings);
        JobMarketSystem = new JobMarketSystem(
            CampaignRegistry,
            settings,
            campaignContent,
            RosterMemberFactory);
        ContractPrepSystem = new ContractPrepSystem(CampaignRegistry, settings);

        ApplicationFlowController = new ApplicationFlowController(
            GameStateManager,
            CampaignRegistry,
            CampaignGenerator,
            BankSystem,
            ContractPrepSystem);
    }
}
