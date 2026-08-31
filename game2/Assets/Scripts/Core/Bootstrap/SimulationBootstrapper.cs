using System.Collections.Generic;
using UnityEngine;

public class SimulationBootstrapper : MonoBehaviour
{
    [SerializeField] private float tileWidth = 2f;
    [SerializeField] private float tileHeight = 0.5f;
    [SerializeField] private Vector3 tileCenterOffset = Vector3.zero;

    [SerializeField] private ProgressionDefinition progressionDefinition;

    [SerializeField] private MovementManager movementManager;

    [SerializeField] private Visualiser visualiser;
    [SerializeField] private PreviewVisualiser previewVisualiser;
    [SerializeField] private MovementVisualiser movementVisualiser;

    [SerializeField] private PlayerInputManager playerInputManager;
    [SerializeField] private DebugHUD debugHUD;

    [SerializeField] private PauseMenu pauseMenu;
    [SerializeField] private UnitManagementMenu unitManagementMenu;

    [SerializeField] private RosterSelectionMenu rosterSelectionMenu;
    [SerializeField] private StagingUI stagingUI;
    [SerializeField] private ChunkSelectionUI chunkSelectionUI;
    [SerializeField] private RewardUI rewardUI;

    [SerializeField] private ChunkLibrary chunkLibrary;
    [SerializeField] private PerkLibrary perkLibrary;

    private MapGenerator mapGenerator;
    private EncounterGenerator encounterGenerator;
    private ContractFightGenerator contractFightGenerator;
    private UnitDataGenerator unitDataGenerator;

    private AbilityFactory abilityFactory;
    private CommandProcessor commandProcessor;
    private ActionEconomySystem actionEconomySystem;
    private PlayerController playerController;
    private EnemyController enemyController;
    private EnemyBehaviorFactory enemyBehaviorFactory;
    private EnemyDecisionContext enemyDecisionContext;
    private EnemyIntentionSystem enemyIntentionSystem;
    private EnemyIntentionVisualiser enemyIntentionVisualiser;
    private EnemyIntentionPresenter enemyIntentionPresenter;
    private UnitControllerRouter unitControllerRouter;
    private TargetingSystem targetingSystem;
    private TurnSystem turnSystem;
    private MovementSystem movementSystem;
    private DamageSystem damageSystem;
    private AugmentationSystem augmentationSystem;
    private UnitFactory unitFactory;
    private EquipmentSystem equipmentSystem;
    private KnockbackSystem knockbackSystem;
    private ObstacleSystem obstacleSystem;
    private AreaEffectSystem areaEffectSystem;
    private ExplosiveSystem explosiveSystem;
    private UnitManager unitManager;
    private UnitViewFactory unitViewFactory;
    private GridCoordinateSystem gridCoordinateSystem;
    private AstarPathFinder astarPathFinder;
    private GridRegistry gridRegistry;
    private ChunkManager chunkManager;
    private MapBuilder mapBuilder;
    private UnitSelectionController unitSelectionController;
    private LOSSystem losSystem;
    private BresenhamLineTracer bresenhamLineTracer;
    private CoverSystem coverSystem;
    private HunkerSystem hunkerSystem;
    private StunSystem stunSystem;
    private BurnSystem burnSystem;
    private ControlSystem controlSystem;
    private TileEffectRegistry tileEffectRegistry;
    private TileEffectSystem tileEffectSystem;
    private TileEffectVisualiser tileEffectVisualiser;
    private DecoySystem decoySystem;
    private QuirkSystem quirkSystem;
    private AbilityValidator abilityValidator;
    private CombatResolver combatResolver;
    private CombatExecutor combatExecutor;
    private GridGeometry gridGeometry;
    private RunManager runManager;
    private UnitRegistry unitRegistry;
    private UnitViewRegistry unitViewRegistry;
    private EnemySpawner enemySpawner;
    private VisionRegistry visionRegistry;
    private VisionSystem visionSystem;
    private MemoryRegistry memoryRegistry;
    private CombatManager combatManager;
    private ObjectiveSystem objectiveSystem;
    private RewardManager rewardManager;
    private UnitProgressionSystem unitProgressionSystem;
    private LevelUpRewardGenerator levelUpRewardGenerator;
    private PerkSystem perkSystem;
    private RunProgressionRegistry runProgressionRegistry;
    private UnitManagementController unitManagementController;
    private PlayerRoster playerRoster;
    private MovementRangeVisualiser movementRangeVisualiser;
    private AttackTargetVisualiser attackTargetVisualiser;
    private DamagePopupVisualiser damagePopupVisualiser;
    private SelectionVisualiser selectionVisualiser;
    private SelectedUnitPresenter selectedUnitPresenter;
    private CombatHUD combatHUD;
    private EnemyInspectView enemyInspectView;
    private SelectedUnitInspectView selectedUnitInspectView;
    private TurnBannerView turnBannerView;
    private CombatVfxVisualiser combatVfxVisualiser;
    private ObstacleOcclusionVisualiser obstacleOcclusionVisualiser;
    private ContractOutcomeView contractOutcomeView;
    private CombatDebugView combatDebugView;

    private GameStateManager gameStateManager;
    private MenuManager menuManager;

    private CampaignRegistry campaignRegistry;
    private RosterMemberFactory rosterMemberFactory;
    private ContractResolutionManager contractResolutionManager;

    public void Start()
    {
        PersistentBootstrapper persistent = PersistentBootstrapper.Instance;

        if (persistent == null)
        {
            Debug.LogError("Run scene loaded without a persistent bootstrapper. Start from Bootstrap.");
            return;
        }

        gameStateManager = persistent.GameStateManager;
        campaignRegistry = persistent.CampaignRegistry;
        rosterMemberFactory = persistent.RosterMemberFactory;
        menuManager = new MenuManager();

        Initialise(persistent);
    }

    private void Initialise(PersistentBootstrapper persistent)
    {
        InitialiseServices(persistent);
        WireEvents();
        DeployContract();
    }

    /// <summary>
    /// Only the prep-selected squad deploys. Members left in town are not
    /// casualties if they never walked onto the map.
    /// </summary>
    private void DeployContract()
    {
        ContractDefinition contract = campaignRegistry.SelectedContract;

        if (contract == null)
        {
            Debug.LogError("Run scene loaded without a selected contract.");
            return;
        }

        List<UnitSpawnData> roster = new List<UnitSpawnData>();
        IReadOnlyList<string> deployedIds = campaignRegistry.Campaign != null
            ? campaignRegistry.Campaign.DeployedRosterIds
            : System.Array.Empty<string>();
        bool filterDeployed = deployedIds.Count > 0;

        foreach (RosterMemberData member in campaignRegistry.Roster)
        {
            if (!member.IsAlive)
            {
                continue;
            }

            if (filterDeployed && !IsDeployed(deployedIds, member.Id))
            {
                continue;
            }

            roster.Add(rosterMemberFactory.CreateSpawnData(member));
        }

        runManager.StartContract(contract, roster);
    }

    private static bool IsDeployed(IReadOnlyList<string> deployedIds, string rosterId)
    {
        for (int i = 0; i < deployedIds.Count; i++)
        {
            if (deployedIds[i] == rosterId)
            {
                return true;
            }
        }

        return false;
    }

    private void InitialiseServices(PersistentBootstrapper persistent)
    {
        gridGeometry = new GridGeometry(24);
        bresenhamLineTracer = new BresenhamLineTracer();

        perkSystem = new PerkSystem(perkLibrary);

        gridCoordinateSystem = new GridCoordinateSystem(tileWidth, tileHeight, tileCenterOffset);
        playerInputManager.ConfigureWorld(gridCoordinateSystem);

        gridRegistry = new GridRegistry();
        unitRegistry = new UnitRegistry();
        augmentationSystem = new AugmentationSystem(unitRegistry);
        damageSystem = new DamageSystem(augmentationSystem);
        visionRegistry = new VisionRegistry();
        memoryRegistry = new MemoryRegistry();
        unitViewRegistry = new UnitViewRegistry();
        runProgressionRegistry = new RunProgressionRegistry();
        playerRoster = new PlayerRoster();

        // Stun gates the turn, quirks gate the action, so both are built before
        // the turn system and the validator that ask them.
        stunSystem = new StunSystem(unitRegistry);
        burnSystem = new BurnSystem(unitRegistry, damageSystem);
        controlSystem = new ControlSystem(unitRegistry);
        tileEffectRegistry = new TileEffectRegistry();
        tileEffectSystem = new TileEffectSystem(tileEffectRegistry, gridRegistry, gridGeometry, burnSystem);
        turnSystem = new TurnSystem(stunSystem);
        quirkSystem = new QuirkSystem(turnSystem);
        abilityValidator = new AbilityValidator(quirkSystem);

        levelUpRewardGenerator = new LevelUpRewardGenerator(perkSystem);
        unitDataGenerator = new UnitDataGenerator(levelUpRewardGenerator, new UnitNameGenerator());
        unitProgressionSystem = new UnitProgressionSystem(progressionDefinition, runProgressionRegistry, levelUpRewardGenerator);
        objectiveSystem = new ObjectiveSystem(unitRegistry);
        unitViewFactory = new UnitViewFactory(
            gridCoordinateSystem,
            visualiser.PlayerAnimation,
            visualiser.EnemyAnimation,
            persistent.PresentationAudio);
        losSystem = new LOSSystem(gridRegistry, bresenhamLineTracer);
        visionSystem = new VisionSystem(gridRegistry, losSystem, gridGeometry, visionRegistry, unitRegistry, memoryRegistry);
        actionEconomySystem = new ActionEconomySystem(turnSystem);
        commandProcessor = new CommandProcessor(turnSystem, actionEconomySystem);
        mapBuilder = new MapBuilder(gridRegistry);
        coverSystem = new CoverSystem(gridRegistry);
        hunkerSystem = new HunkerSystem(coverSystem, unitRegistry);
        astarPathFinder = new AstarPathFinder(gridRegistry, gridGeometry);
        combatResolver = new CombatResolver(hunkerSystem, gridGeometry, coverSystem, augmentationSystem);
        movementSystem = new MovementSystem(astarPathFinder, gridRegistry, augmentationSystem);
        combatExecutor = new CombatExecutor(damageSystem, combatResolver);

        obstacleSystem = new ObstacleSystem(gridRegistry);
        areaEffectSystem = new AreaEffectSystem(gridRegistry, gridGeometry, damageSystem, obstacleSystem);
        knockbackSystem = new KnockbackSystem(gridRegistry, movementSystem, damageSystem, augmentationSystem);
        equipmentSystem = new EquipmentSystem();
        explosiveSystem = new ExplosiveSystem(gridGeometry, areaEffectSystem, obstacleSystem);
        decoySystem = new DecoySystem(gridRegistry);

        abilityFactory = new AbilityFactory(
            movementSystem,
            movementManager,
            abilityValidator,
            combatResolver,
            combatExecutor,
            losSystem,
            gridGeometry,
            gridRegistry,
            knockbackSystem,
            areaEffectSystem,
            equipmentSystem,
            explosiveSystem,
            hunkerSystem,
            stunSystem,
            turnSystem,
            decoySystem,
            tileEffectSystem,
            controlSystem,
            damageSystem);
        unitFactory = new UnitFactory(abilityFactory, equipmentSystem);
        unitManager = new UnitManager(unitFactory, unitViewFactory, playerRoster, unitRegistry, unitViewRegistry, movementSystem, turnSystem, decoySystem);
        enemySpawner = new EnemySpawner(unitManager, unitDataGenerator);
        targetingSystem = new TargetingSystem(previewVisualiser, commandProcessor, gridCoordinateSystem, gridRegistry);
        playerController = new PlayerController(targetingSystem, commandProcessor);
        enemyBehaviorFactory = new EnemyBehaviorFactory();
        enemyDecisionContext = new EnemyDecisionContext(
            unitRegistry,
            movementSystem,
            abilityValidator,
            gridGeometry,
            losSystem,
            hunkerSystem,
            combatResolver,
            tileEffectSystem);
        enemyIntentionSystem = new EnemyIntentionSystem(enemyBehaviorFactory, enemyDecisionContext);
        enemyController = new EnemyController(
            commandProcessor,
            enemyBehaviorFactory,
            enemyDecisionContext,
            movementManager);
        unitControllerRouter = new UnitControllerRouter();
        unitControllerRouter.Register(Team.Player, playerController);
        unitControllerRouter.Register(Team.Enemy, enemyController);
        unitSelectionController = new UnitSelectionController(
            playerController,
            turnSystem,
            unitRegistry,
            unitViewRegistry);

        mapGenerator = new MapGenerator(chunkLibrary);
        encounterGenerator = new EncounterGenerator();
        contractFightGenerator = new ContractFightGenerator(encounterGenerator);

        unitManagementController = new UnitManagementController(unitManagementMenu, playerRoster, unitProgressionSystem);
        chunkManager = new ChunkManager();
        combatManager = new CombatManager(turnSystem, enemySpawner, unitRegistry, abilityValidator, objectiveSystem);
        rewardManager = new RewardManager(unitProgressionSystem, playerRoster, levelUpRewardGenerator, perkSystem);

        contractResolutionManager = new ContractResolutionManager(
            gameStateManager,
            campaignRegistry,
            persistent.RosterSnapshotSystem,
            persistent.QuirkRollSystem,
            persistent.ContractRewardSystem,
            rewardManager,
            playerRoster,
            persistent.ApplicationFlowController,
            persistent.ExperienceSystem);

        runManager = new RunManager(
            gameStateManager,
            contractFightGenerator,
            mapGenerator,
            gridRegistry,
            chunkManager,
            unitManager,
            combatManager,
            contractResolutionManager);

        movementRangeVisualiser = previewVisualiser.GetComponent<MovementRangeVisualiser>();
        if (movementRangeVisualiser == null)
        {
            movementRangeVisualiser = previewVisualiser.gameObject.AddComponent<MovementRangeVisualiser>();
        }

        attackTargetVisualiser = previewVisualiser.GetComponent<AttackTargetVisualiser>();
        if (attackTargetVisualiser == null)
        {
            attackTargetVisualiser = previewVisualiser.gameObject.AddComponent<AttackTargetVisualiser>();
        }

        damagePopupVisualiser = gameObject.GetComponent<DamagePopupVisualiser>();
        if (damagePopupVisualiser == null)
        {
            damagePopupVisualiser = gameObject.AddComponent<DamagePopupVisualiser>();
        }

        selectionVisualiser = visualiser.GetComponentInChildren<SelectionVisualiser>(true);
        if (selectionVisualiser == null)
        {
            selectionVisualiser = visualiser.gameObject.AddComponent<SelectionVisualiser>();
        }

        combatHUD = gameObject.GetComponent<CombatHUD>();
        if (combatHUD == null)
        {
            combatHUD = gameObject.AddComponent<CombatHUD>();
        }

        enemyInspectView = gameObject.GetComponent<EnemyInspectView>();
        if (enemyInspectView == null)
        {
            enemyInspectView = gameObject.AddComponent<EnemyInspectView>();
        }

        enemyIntentionVisualiser = previewVisualiser.GetComponent<EnemyIntentionVisualiser>();
        if (enemyIntentionVisualiser == null)
        {
            enemyIntentionVisualiser = previewVisualiser.gameObject.AddComponent<EnemyIntentionVisualiser>();
        }

        enemyIntentionPresenter = new EnemyIntentionPresenter(
            enemyIntentionSystem,
            enemyIntentionVisualiser,
            enemyInspectView,
            gridCoordinateSystem,
            gridRegistry,
            unitRegistry);

        selectedUnitPresenter = new SelectedUnitPresenter(
            selectionVisualiser,
            movementRangeVisualiser,
            attackTargetVisualiser,
            movementSystem,
            abilityValidator,
            targetingSystem,
            gridRegistry,
            gridGeometry);

        movementManager.Initialise(movementSystem, movementVisualiser);
        movementRangeVisualiser.Initialise(gridCoordinateSystem);
        attackTargetVisualiser.Initialise(gridCoordinateSystem);
        previewVisualiser.Initialise(gridCoordinateSystem);
        enemyIntentionVisualiser.Initialise(gridCoordinateSystem, unitViewRegistry);
        damagePopupVisualiser.Initialise(unitViewRegistry, gridCoordinateSystem);
        selectionVisualiser.Initialise(unitViewRegistry);
        combatHUD.Initialise(playerController, targetingSystem, abilityValidator);
        enemyInspectView.Initialise();

        selectedUnitInspectView = gameObject.GetComponent<SelectedUnitInspectView>();
        if (selectedUnitInspectView == null)
        {
            GameObject selectedHud = new GameObject("SelectedUnitInspect");
            selectedHud.transform.SetParent(transform, false);
            selectedUnitInspectView = selectedHud.AddComponent<SelectedUnitInspectView>();
        }

        selectedUnitInspectView.Initialise();

        combatVfxVisualiser = gameObject.GetComponent<CombatVfxVisualiser>();
        if (combatVfxVisualiser == null)
        {
            combatVfxVisualiser = gameObject.AddComponent<CombatVfxVisualiser>();
        }

        combatVfxVisualiser.Initialise(
            unitViewRegistry,
            gridCoordinateSystem,
            gridRegistry,
            visualiser.PlayerAnimation,
            visualiser.EnemyAnimation,
            visualiser.Explosion,
            persistent.PresentationAudio);

        tileEffectVisualiser = gameObject.GetComponent<TileEffectVisualiser>();
        if (tileEffectVisualiser == null)
        {
            tileEffectVisualiser = gameObject.AddComponent<TileEffectVisualiser>();
        }

        tileEffectVisualiser.Initialise(tileEffectSystem, gridCoordinateSystem);

        turnBannerView = gameObject.GetComponent<TurnBannerView>();
        if (turnBannerView == null)
        {
            turnBannerView = gameObject.AddComponent<TurnBannerView>();
        }

        turnBannerView.Initialise();

        contractOutcomeView = gameObject.GetComponent<ContractOutcomeView>();
        if (contractOutcomeView == null)
        {
            contractOutcomeView = gameObject.AddComponent<ContractOutcomeView>();
        }

        contractOutcomeView.Initialise(
            campaignRegistry,
            contractResolutionManager,
            persistent.PresentationAudio);

        combatDebugView = gameObject.GetComponent<CombatDebugView>();
        if (combatDebugView == null)
        {
            combatDebugView = gameObject.AddComponent<CombatDebugView>();
        }

        combatDebugView.Initialise(unitRegistry, equipmentSystem, persistent.CampaignContent);

        playerInputManager.Initialise(
            playerController,
            unitSelectionController,
            menuManager,
            gameStateManager,
            enemyIntentionPresenter,
            combatDebugView);
        movementVisualiser.Initialise(
            gridCoordinateSystem,
            unitViewRegistry,
            visualiser.PlayerAnimation,
            visualiser.EnemyAnimation);
        visualiser.Initialise(
            gridRegistry,
            visionRegistry,
            memoryRegistry,
            unitRegistry,
            unitViewRegistry,
            chunkManager,
            gridCoordinateSystem,
            playerInputManager.CameraRig);

        obstacleOcclusionVisualiser = visualiser.GetComponent<ObstacleOcclusionVisualiser>();
        if (obstacleOcclusionVisualiser == null)
        {
            obstacleOcclusionVisualiser = visualiser.gameObject.AddComponent<ObstacleOcclusionVisualiser>();
        }

        obstacleOcclusionVisualiser.Initialise(visualiser.ObstacleVisualiser, unitRegistry, unitViewRegistry);

        debugHUD.Initialise(turnSystem);
        unitManagementMenu.Initialise(unitManagementController);

        // The squad is now fixed by the campaign, so the pre-run roster picker
        // never opens. Keep it hidden rather than leaving it half-wired.
        rosterSelectionMenu.Hide();
    }

    private void WireEvents()
    {
        menuManager.MenuChanged += playerInputManager.OnMenuChanged;
        playerInputManager.OnMenuChanged(menuManager.CurrentMenu);

        menuManager.MenuChanged += unitManagementController.OnMenuChanged;
        unitManagementController.OnMenuChanged(menuManager.CurrentMenu);

        menuManager.MenuChanged += pauseMenu.OnMenuChanged;
        pauseMenu.OnMenuChanged(menuManager.CurrentMenu);

        gameStateManager.StateChanged += playerInputManager.OnStateChanged;
        playerInputManager.OnStateChanged(gameStateManager.CurrentState);

        gameStateManager.StateChanged += debugHUD.OnStateChanged;
        debugHUD.OnStateChanged(gameStateManager.CurrentState);

        gameStateManager.StateChanged += stagingUI.OnStateChanged;
        stagingUI.OnStateChanged(gameStateManager.CurrentState);

        gameStateManager.StateChanged += chunkSelectionUI.OnStateChanged;
        chunkSelectionUI.OnStateChanged(gameStateManager.CurrentState);

        gameStateManager.StateChanged += rewardUI.OnStateChanged;
        rewardUI.OnStateChanged(gameStateManager.CurrentState);

        gameStateManager.StateChanged += combatHUD.OnStateChanged;
        combatHUD.OnStateChanged(gameStateManager.CurrentState);

        gameStateManager.StateChanged += selectedUnitInspectView.OnStateChanged;
        selectedUnitInspectView.OnStateChanged(gameStateManager.CurrentState);

        gameStateManager.StateChanged += turnBannerView.OnStateChanged;
        turnBannerView.OnStateChanged(gameStateManager.CurrentState);

        gameStateManager.StateChanged += contractOutcomeView.OnStateChanged;
        contractOutcomeView.OnStateChanged(gameStateManager.CurrentState);

        gameStateManager.StateChanged += combatDebugView.OnStateChanged;
        combatDebugView.OnStateChanged(gameStateManager.CurrentState);

        gameStateManager.StateChanged += HandleCombatSelectionState;
        HandleCombatSelectionState(gameStateManager.CurrentState);

        unitManager.OnStartingRosterSpawned += unitManagementMenu.BuildRosterBar;

        turnSystem.OnTurnStarted += unitControllerRouter.HandleTurnStarted;
        turnSystem.OnTurnEnded += unitControllerRouter.HandleTurnEnded;
        turnSystem.OnPhaseChanged += turnBannerView.HandlePhaseChanged;
        turnSystem.OnRoundStarted += _ => hunkerSystem.ClearAll();
        turnSystem.OnRoundStarted += _ => decoySystem.ExpireAll();
        turnSystem.OnRoundStarted += _ => tileEffectSystem.TickRound();
        turnSystem.OnTurnEnded += burnSystem.ApplyTurnEnd;
        turnSystem.OnTurnEnded += controlSystem.HandleTurnEnded;
        turnSystem.ExtraTurnGranted += combatVfxVisualiser.HandleExtraTurnGranted;
        decoySystem.DecoyRequested += unitManager.HandleDecoyRequested;
        decoySystem.DecoyExpired += unitManager.KillUnit;

        hunkerSystem.OnHunkerChanged += HandleHunkerChanged;
        hunkerSystem.OnHunkerChanged += enemyIntentionPresenter.HandleHunkerChanged;

        commandProcessor.OnCommandFinished += () =>
        {
            targetingSystem.Cancel();
            if (!playerController.IsBusy)
            {
                selectedUnitPresenter.HandleActiveUnitChanged(playerController.CurrentUnit);
                combatHUD.HandleActiveUnitChanged(playerController.CurrentUnit);
                selectedUnitInspectView.Show(playerController.CurrentUnit);
            }
        };

        playerController.ActiveUnitChanged += selectedUnitPresenter.HandleActiveUnitChanged;
        playerController.ActiveUnitChanged += combatHUD.HandleActiveUnitChanged;
        playerController.ActiveUnitChanged += selectedUnitInspectView.Show;
        equipmentSystem.LoadoutChanged += HandleSelectedLoadoutChanged;
        combatDebugView.Granted += HandleDebugGranted;
        damageSystem.DamageApplied += damagePopupVisualiser.HandleDamageApplied;
        damageSystem.UnitKilled += augmentationSystem.HandleKill;
        augmentationSystem.AllyHealed += damagePopupVisualiser.HandleHeal;
        stunSystem.StunApplied += combatVfxVisualiser.HandleStunApplied;
        stunSystem.OnStunChanged += HandleStunChanged;
        stunSystem.OnStunChanged += damagePopupVisualiser.HandleStunChanged;
        stunSystem.OnStunChanged += enemyIntentionPresenter.HandleStunChanged;
        burnSystem.OnBurningChanged += HandleBurningChanged;
        burnSystem.OnBurningChanged += damagePopupVisualiser.HandleBurningChanged;
        controlSystem.ControlApplied += combatVfxVisualiser.HandleControlApplied;
        controlSystem.OnControlChanged += damagePopupVisualiser.HandleControlChanged;
        damageSystem.TemporaryArmorApplied += combatVfxVisualiser.HandleTemporaryArmorApplied;
        damageSystem.TemporaryArmorApplied += damagePopupVisualiser.HandleTemporaryArmorApplied;
        tileEffectSystem.EffectApplied += combatVfxVisualiser.HandleTileEffectApplied;
        tileEffectSystem.EffectsChanged += tileEffectVisualiser.HandleEffectsChanged;
        knockbackSystem.ShockwaveResolved += combatVfxVisualiser.HandleShockwaveResolved;
        combatExecutor.AttackResolved += combatVfxVisualiser.HandleAttackResolved;
        areaEffectSystem.BlastResolved += combatVfxVisualiser.HandleBlastResolved;
        explosiveSystem.BarrelDetonated += combatVfxVisualiser.HandleBarrelDetonated;
        knockbackSystem.KnockbackExecuted += combatVfxVisualiser.HandleKnockbackExecuted;
        knockbackSystem.PullExecuted += combatVfxVisualiser.HandlePullExecuted;
        movementSystem.UnitsSwapped += combatVfxVisualiser.HandleUnitsSwapped;

        movementManager.OnMovementStarted += playerController.HandleMovementStarted;
        movementManager.OnMovementFinished += playerController.HandleMovementFinished;
        movementManager.OnMovementFinished += enemyController.HandleMovementFinished;

        movementSystem.OnUnitEnteredTile += visionSystem.OnUnitMoved;
        movementSystem.OnUnitEnteredTile += enemyIntentionPresenter.HandleUnitMoved;
        movementSystem.OnUnitEnteredTile += tileEffectSystem.HandleUnitEntered;
        unitManager.OnUnitSpawned += visionSystem.OnUnitSpawned;
        movementSystem.OnUnitDisplaced += unitManager.HandleDisplacement;
        knockbackSystem.OnUnitDisplaced += unitManager.HandleDisplacement;
        knockbackSystem.OnUnitFellIntoVoid += unitManager.HandleFallDeath;
        movementSystem.UnitsSwapped += unitManager.HandleUnitsSwapped;
        obstacleSystem.OnObstacleChanged += _ => visionSystem.RefreshTeamVision(Team.Player);

        chunkManager.OnChunkLoad += mapBuilder.BuildChunk;
        chunkManager.OnChunkUnload += mapBuilder.DestroyChunk;
        chunkManager.OnChunkUnloaded += visionSystem.OnMapUnloaded;
        chunkManager.OnChunkLoaded += visionSystem.OnChunkLoaded;
        chunkManager.OnChunkLoaded += visualiser.HandleChunkLoad;
        chunkManager.OnChunkUnloaded += visualiser.HandleChunkUnload;
        chunkManager.OnChunkUnloaded += () =>
        {
            tileEffectSystem.Clear();
            burnSystem.ClearAll();
            controlSystem.ClearAll();
            tileEffectVisualiser.Clear();
        };

        visionSystem.OnPlayerVisionUpdate += visualiser.HandlePlayerVisionUpdate;

        unitManager.OnUnitDied += controlSystem.Release;
        unitManager.OnUnitDied += objectiveSystem.OnUnitDied;
        objectiveSystem.OnObjectiveResolved += combatManager.OnObjectiveResolved;
        combatManager.OnCombatCompleted += runManager.OnCombatComplete;

        unitProgressionSystem.OnUnitLevelUp += rewardManager.HandleLevelUp;
    }

    private void HandleHunkerChanged(Unit unit, bool hunkered)
    {
        UnitView view = unitViewRegistry.GetUnitView(unit);
        if (view != null)
        {
            view.SetHunkered(hunkered);
        }
    }

    private void HandleStunChanged(Unit unit, bool stunned)
    {
        UnitView view = unitViewRegistry.GetUnitView(unit);
        if (view != null)
        {
            view.SetStunned(stunned);
        }
    }

    private void HandleBurningChanged(Unit unit, bool burning)
    {
        UnitView view = unitViewRegistry.GetUnitView(unit);
        if (view != null)
        {
            view.SetBurning(burning);
        }
    }

    private void HandleCombatSelectionState(GameState state)
    {
        if (state == GameState.Combat)
        {
            unitSelectionController.Enable();
        }
        else
        {
            unitSelectionController.Disable();
            selectedUnitPresenter.HandleActiveUnitChanged(null);
            selectedUnitInspectView.Hide();
            enemyIntentionPresenter.Clear();
        }
    }

    private void HandleSelectedLoadoutChanged(Unit unit)
    {
        if (playerController != null && playerController.CurrentUnit == unit)
        {
            combatHUD.HandleActiveUnitChanged(unit);
            selectedUnitInspectView.Show(unit);
        }
    }

    private void HandleDebugGranted(Unit unit)
    {
        HandleSelectedLoadoutChanged(unit);
        if (playerController != null && playerController.CurrentUnit == unit)
        {
            selectedUnitPresenter.HandleActiveUnitChanged(unit);
        }
    }
}
