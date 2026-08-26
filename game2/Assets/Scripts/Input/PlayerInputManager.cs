using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class PlayerInputManager : MonoBehaviour
{
    [SerializeField] private CameraManager cameraManager;

    private GameInputActions Input;

    private Vector2 mousePos;
    private Vector2 cameraMoveInput;
    private float cameraZoom;
    private bool draggingCamera;
    private Vector2 lastDragPos;

    private PlayerController controller;
    private UnitSelectionController unitSelectionController;
    private MenuManager menuManager;
    private GameStateManager gameStateManager;
    private EnemyIntentionPresenter enemyIntentionPresenter;

    private Camera mainCamera;

    private void Awake()
    {
        mainCamera = Camera.main;
        Input = new GameInputActions();

        Input.GamePlay.MousePos.performed += ctx => mousePos = ctx.ReadValue<Vector2>();

        Input.GamePlay.MoveCamera.performed += ctx => cameraMoveInput = ctx.ReadValue<Vector2>();
        Input.GamePlay.MoveCamera.canceled += _ => cameraMoveInput = Vector2.zero;

        Input.GamePlay.Scroll.performed += ctx => cameraZoom = ctx.ReadValue<Vector2>().y;
        Input.GamePlay.Scroll.canceled += _ => cameraZoom = 0f;

        Input.GamePlay.LeftClick.performed += _ => HandleClick();
        Input.GamePlay.RightClick.performed += _ => HandleCancel();

        Input.GamePlay.EndTurn.performed += _ => controller.OnEndTurnPressed();

        Input.GamePlay.Ability1.performed += _ => controller.OnAbilityHotkey(0);
        Input.GamePlay.Ability2.performed += _ => controller.OnAbilityHotkey(1);

        Input.GamePlay.Pause.performed += _ => menuManager.SetMenu(MenuType.PauseMenu);
        Input.GamePlay.ManageUnits.performed += _ => menuManager.SetMenu(MenuType.ManagingUnitsMenu);

        Input.PauseMenu.Resume.performed += _ => menuManager.SetMenu(MenuType.None);
        Input.UnitManagementMenu.Resume.performed += _ => menuManager.SetMenu(MenuType.None);
    }

    public void Initialise(
        PlayerController controller,
        UnitSelectionController unitSelectionController,
        MenuManager menuManager,
        GameStateManager gameStateManager,
        EnemyIntentionPresenter enemyIntentionPresenter)
    {
        this.controller = controller;
        this.unitSelectionController = unitSelectionController;
        this.menuManager = menuManager;
        this.gameStateManager = gameStateManager;
        this.enemyIntentionPresenter = enemyIntentionPresenter;
    }

    private void Update()
    {
        if (!Input.GamePlay.enabled)
        {
            return;
        }

        UpdateCameraDrag();

        if (draggingCamera)
        {
            Vector2 delta = mousePos - lastDragPos;
            cameraManager.PanByScreenDelta(delta);
            lastDragPos = mousePos;
        }

        Vector2 worldPos = GetMouseWorldPosition();
        HandleHover(worldPos);

        cameraManager.Move(cameraMoveInput);
        cameraManager.Zoom(cameraZoom);
    }

    public void OnStateChanged(GameState state)
    {
        RefreshInput();
    }

    public void OnMenuChanged(MenuType menu)
    {
        RefreshInput();
    }

    public void RefreshInput()
    {
        draggingCamera = false;
        Input.Disable();

        if (menuManager.CurrentMenu != MenuType.None)
        {
            EnableMenuInput(menuManager.CurrentMenu);
            return;
        }

        EnableGameStateInput(gameStateManager.CurrentState);
    }

    private void EnableMenuInput(MenuType menuType)
    {
        switch (menuType)
        {
            case MenuType.PauseMenu:
                Input.PauseMenu.Enable();
                break;
            case MenuType.ManagingUnitsMenu:
                Input.UnitManagementMenu.Enable();
                break;
        }
    }

    private void EnableGameStateInput(GameState gameState)
    {
        switch (gameState)
        {
            case GameState.Combat:
                Input.GamePlay.Enable();
                break;
        }
    }

    private void HandleClick()
    {
        if (IsPointerOverUi() || controller == null || controller.IsBusy)
        {
            return;
        }

        Vector2 worldPos = GetMouseWorldPosition();
        Collider2D hit = Physics2D.OverlapPoint(worldPos);
        UnitView unitView = hit != null ? hit.GetComponent<UnitView>() : null;
        Unit unit = unitView != null ? unitView.GetUnit() : null;

        if (unit != null)
        {
            if (controller.IsAttackTargeting)
            {
                controller.ConfirmAt(unit.GridPos);
                if (unit.Team == Team.Enemy)
                {
                    enemyIntentionPresenter?.Inspect(unit);
                }

                return;
            }

            if (unit.Team == Team.Enemy)
            {
                enemyIntentionPresenter?.Inspect(unit);
                return;
            }

            enemyIntentionPresenter?.ClearInspect();
            unitSelectionController.Select(unitView);
            return;
        }

        if (enemyIntentionPresenter != null && enemyIntentionPresenter.TryInspectAt(worldPos))
        {
            return;
        }

        enemyIntentionPresenter?.ClearInspect();
        controller.OnClicked();
    }

    private void HandleCancel()
    {
        if (IsPointerOverUi() || controller == null || controller.IsBusy)
        {
            return;
        }

        controller.OnCancel();
        unitSelectionController.Deselect();
        enemyIntentionPresenter?.ClearInspect();
    }

    private void UpdateCameraDrag()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            return;
        }

        if (mouse.middleButton.wasPressedThisFrame && !IsPointerOverUi())
        {
            draggingCamera = true;
            lastDragPos = mousePos;
        }

        if (mouse.middleButton.wasReleasedThisFrame)
        {
            draggingCamera = false;
        }
    }

    private void HandleHover(Vector3 worldPos)
    {
        if (controller == null || draggingCamera)
        {
            return;
        }

        controller.OnMouseMoved(worldPos);
        enemyIntentionPresenter?.HandleWorldHover(worldPos);
    }

    private Vector2 GetMouseWorldPosition()
    {
        Vector3 screen = mousePos;
        if (mainCamera != null)
        {
            screen.z = Mathf.Abs(mainCamera.transform.position.z);
            return mainCamera.ScreenToWorldPoint(screen);
        }

        return mousePos;
    }

    private static bool IsPointerOverUi()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}
