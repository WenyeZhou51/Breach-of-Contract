using System.Collections.Generic;
using UnityEngine;

public class SimulationBootstrapper : MonoBehaviour
{
    [SerializeField] private float tileWidth = 2f;
    [SerializeField] private float tileHeight = 0.5f;
    [SerializeField] private Vector3 tileCenterOffset = Vector3.zero;

    [SerializeField] private int maxRosterSize = 4;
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
    [SerializeField] private UnitClassLibrary unitClassLibrary;
    [SerializeField] private PerkLibrary perkLibrary;
    [SerializeField] private bool skipRosterSelection = true;
    [SerializeField] private UnitDefinition defaultOperatorDefinition;
    [SerializeField] private int defaultRosterSize = 3;
    [SerializeField] private EquipmentDefinition startingBootEquipment;
    [SerializeField] private ConsumableDefinition startingGrenadeConsumable;

    private MapGenerator mapGenerator;
    private EncounterGenerator encounterGenerator;
    private StartingRosterGenerator startingRosterGenerator;
    private RunGenerator runGenerator;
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
    private RosterSelectionController rosterSelectionController;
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
    private TurnBannerView turnBannerView;
    private CombatVfxVisualiser combatVfxVisualiser;
    private ObstacleOcclusionVisualiser obstacleOcclusionVisualiser;

    private RunData runData;
    private GameStateManager gameStateManager;
    private MenuManager menuManager;

    public void Start()
    {
        gameStateManager = PersistentBootstrapper.Instance.GameStateManager;
        menuManager = new MenuManager();

        Initialise();
    }

    public void Initialise()
    {
        InitialiseServices();
        WireEvents();

        if (skipRosterSelection)
        {
            IReadOnlyList<UnitSpawnData> roster = startingRosterGenerator.GenerateUniformRoster(
                defaultOperatorDefinition,
                defaultRosterSize);
            runManager.StartRun(roster);
            return;
        }

        gameStateManager.ChangeState(GameState.SelectingRoster);
    }

    private void InitialiseServices()
    {
        gridGeometry = new GridGeometry(24);
        abilityValidator = new AbilityValidator();
        bresenhamLineTracer = new BresenhamLineTracer();

        turnSystem = new TurnSystem();
        damageSystem = new DamageSystem();
        perkSystem = new PerkSystem(perkLibrary);

        gridCoordinateSystem = new GridCoordinateSystem(tileWidth, tileHeight, tileCenterOffset);
        playerInputManager.ConfigureWorld(gridCoordinateSystem);

        gridRegistry = new GridRegistry();
        unitRegistry = new UnitRegistry();
        visionRegistry = new VisionRegistry();
        memoryRegistry = new MemoryRegistry();
        unitViewRegistry = new UnitViewRegistry();
        runProgressionRegistry = new RunProgressionRegistry();
        playerRoster = new PlayerRoster();

        levelUpRewardGenerator = new LevelUpRewardGenerator(perkSystem);
        unitDataGenerator = new UnitDataGenerator(levelUpRewardGenerator);
        unitProgressionSystem = new UnitProgressionSystem(progressionDefinition, runProgressionRegistry, levelUpRewardGenerator);
        objectiveSystem = new ObjectiveSystem(unitRegistry);
        unitViewFactory = new UnitViewFactory(
            gridCoordinateSystem,
            visualiser.PlayerAnimation,
            visualiser.EnemyAnimation);
        losSystem = new LOSSystem(gridRegistry, bresenhamLineTracer);
        visionSystem = new VisionSystem(gridRegistry, losSystem, gridGeometry, visionRegistry, unitRegistry, memoryRegistry);
        actionEconomySystem = new ActionEconomySystem(turnSystem);
        commandProcessor = new CommandProcessor(turnSystem, actionEconomySystem);
        mapBuilder = new MapBuilder(gridRegistry);
        coverSystem = new CoverSystem(gridRegistry);
        hunkerSystem = new HunkerSystem(coverSystem, unitRegistry);
        astarPathFinder = new AstarPathFinder(gridRegistry, gridGeometry);
        combatResolver = new CombatResolver(hunkerSystem, gridGeometry);
        movementSystem = new MovementSystem(astarPathFinder, gridRegistry);
        combatExecutor = new CombatExecutor(damageSystem, combatResolver);

        obstacleSystem = new ObstacleSystem(gridRegistry);
        areaEffectSystem = new AreaEffectSystem(gridRegistry, gridGeometry, damageSystem, obstacleSystem);
        knockbackSystem = new KnockbackSystem(gridRegistry, movementSystem, damageSystem);
        equipmentSystem = new EquipmentSystem();
        explosiveSystem = new ExplosiveSystem(gridGeometry, areaEffectSystem, obstacleSystem);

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
            hunkerSystem);
        unitFactory = new UnitFactory(abilityFactory, equipmentSystem);
        unitManager = new UnitManager(unitFactory, unitViewFactory, playerRoster, unitRegistry, unitViewRegistry, movementSystem, turnSystem);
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
            hunkerSystem);
        enemyIntentionSystem = new EnemyIntentionSystem(enemyBehaviorFactory, enemyDecisionContext);
        enemyController = new EnemyController(
            commandProcessor,
            enemyBehaviorFactory,
            enemyDecisionContext,
            movementManager);
        unitControllerRouter = new UnitControllerRouter();
        unitControllerRouter.Register(Team.Player, playerController);
        unitControllerRouter.Register(Team.Enemy, enemyController);
        unitSelectionController = new UnitSelectionController(playerController, turnSystem);

        mapGenerator = new MapGenerator(chunkLibrary);
        startingRosterGenerator = new StartingRosterGenerator(
            unitClassLibrary,
            unitDataGenerator,
            startingBootEquipment,
            startingGrenadeConsumable);
        encounterGenerator = new EncounterGenerator();
        runGenerator = new RunGenerator(mapGenerator, encounterGenerator, startingRosterGenerator);

        runData = runGenerator.GenerateRun();

        unitManagementController = new UnitManagementController(unitManagementMenu, playerRoster, unitProgressionSystem);
        rosterSelectionController = new RosterSelectionController(rosterSelectionMenu, runData.StartingRoster, maxRosterSize);
        chunkManager = new ChunkManager();
        combatManager = new CombatManager(turnSystem, enemySpawner, unitRegistry, abilityValidator);
        rewardManager = new RewardManager(unitProgressionSystem, playerRoster, levelUpRewardGenerator, perkSystem);
        runManager = new RunManager(
            gameStateManager,
            runGenerator,
            mapGenerator,
            gridRegistry,
            chunkManager,
            unitManager,
            playerRoster,
            combatManager,
            rewardManager);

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

        combatVfxVisualiser = gameObject.GetComponent<CombatVfxVisualiser>();
        if (combatVfxVisualiser == null)
        {
            combatVfxVisualiser = gameObject.AddComponent<CombatVfxVisualiser>();
        }

        combatVfxVisualiser.Initialise(unitViewRegistry, gridCoordinateSystem);

        turnBannerView = gameObject.GetComponent<TurnBannerView>();
        if (turnBannerView == null)
        {
            turnBannerView = gameObject.AddComponent<TurnBannerView>();
        }

        turnBannerView.Initialise();

        playerInputManager.Initialise(
            playerController,
            unitSelectionController,
            menuManager,
            gameStateManager,
            enemyIntentionPresenter);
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
        rosterSelectionMenu.Initialise(rosterSelectionController);
        unitManagementMenu.Initialise(unitManagementController);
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

        gameStateManager.StateChanged += rosterSelectionController.OnStateChanged;
        rosterSelectionController.OnStateChanged(gameStateManager.CurrentState);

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

        gameStateManager.StateChanged += turnBannerView.OnStateChanged;
        turnBannerView.OnStateChanged(gameStateManager.CurrentState);

        gameStateManager.StateChanged += HandleCombatSelectionState;
        HandleCombatSelectionState(gameStateManager.CurrentState);

        rosterSelectionController.OnRosterConfirmed += runManager.StartRun;
        unitManager.OnStartingRosterSpawned += unitManagementMenu.BuildRosterBar;

        turnSystem.OnTurnStarted += unitControllerRouter.HandleTurnStarted;
        turnSystem.OnTurnEnded += unitControllerRouter.HandleTurnEnded;
        turnSystem.OnPhaseChanged += turnBannerView.HandlePhaseChanged;
        turnSystem.OnRoundStarted += _ => hunkerSystem.ClearAll();

        hunkerSystem.OnHunkerChanged += HandleHunkerChanged;

        commandProcessor.OnCommandFinished += () =>
        {
            targetingSystem.Cancel();
            if (!playerController.IsBusy)
            {
                selectedUnitPresenter.HandleActiveUnitChanged(playerController.CurrentUnit);
                combatHUD.HandleActiveUnitChanged(playerController.CurrentUnit);
            }
        };

        playerController.ActiveUnitChanged += selectedUnitPresenter.HandleActiveUnitChanged;
        playerController.ActiveUnitChanged += combatHUD.HandleActiveUnitChanged;
        damageSystem.DamageApplied += damagePopupVisualiser.HandleDamageApplied;
        combatExecutor.AttackResolved += combatVfxVisualiser.HandleAttackResolved;
        areaEffectSystem.BlastResolved += combatVfxVisualiser.HandleBlastResolved;
        explosiveSystem.BarrelDetonated += combatVfxVisualiser.HandleBarrelDetonated;
        knockbackSystem.KnockbackExecuted += combatVfxVisualiser.HandleKnockbackExecuted;

        movementManager.OnMovementStarted += _ => playerController.SetBusy(true);
        movementManager.OnMovementFinished += playerController.HandleMovementFinished;
        movementManager.OnMovementFinished += enemyController.HandleMovementFinished;

        movementSystem.OnUnitEnteredTile += visionSystem.OnUnitMoved;
        unitManager.OnUnitSpawned += visionSystem.OnUnitSpawned;
        knockbackSystem.OnUnitDisplaced += unitManager.HandleDisplacement;
        knockbackSystem.OnUnitFellIntoVoid += unitManager.HandleFallDeath;
        obstacleSystem.OnObstacleChanged += _ => visionSystem.RefreshTeamVision(Team.Player);

        chunkManager.OnChunkLoad += mapBuilder.BuildChunk;
        chunkManager.OnChunkUnload += mapBuilder.DestroyChunk;
        chunkManager.OnChunkUnloaded += visionSystem.OnMapUnloaded;
        chunkManager.OnChunkLoaded += visionSystem.OnChunkLoaded;
        chunkManager.OnChunkLoaded += visualiser.HandleChunkLoad;
        chunkManager.OnChunkUnloaded += visualiser.HandleChunkUnload;

        visionSystem.OnPlayerVisionUpdate += visualiser.HandlePlayerVisionUpdate;

        unitManager.OnUnitDied += objectiveSystem.OnUnitDied;
        objectiveSystem.OnObjectiveCompleted += combatManager.OnObjectiveComplete;
        combatManager.OnCombatCompleted += runManager.OnCombatComplete;

        rewardManager.OnRewardComplete += runManager.OnRewardComplete;
        rewardUI.OnRewardContinuePressed += rewardManager.CompleteReward;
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
            enemyIntentionPresenter.Clear();
        }
    }
}
