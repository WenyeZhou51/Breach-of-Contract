using UnityEngine;

public class DebugHUD : MonoBehaviour
{
    public TurnSystem turnSystem;

    public TMPro.TextMeshProUGUI unitInfo;
    public TMPro.TextMeshProUGUI roundInfo;
    public TMPro.TextMeshProUGUI stateInfo;

    public void Initialise(TurnSystem turnSystem)
    {
        this.turnSystem = turnSystem;
        HideOverlay();

        turnSystem.OnRoundStarted += HandleRoundStarted;
        turnSystem.OnTurnStarted += HandleTurnStarted;
        turnSystem.OnTurnEnded += HandleTurnEnded;
    }

    public void OnStateChanged(GameState state)
    {
        Debug.Log($"[Debug] Game State: {state}");
    }

    private void HideOverlay()
    {
        if (unitInfo != null)
        {
            unitInfo.gameObject.SetActive(false);
        }

        if (roundInfo != null)
        {
            roundInfo.gameObject.SetActive(false);
        }

        if (stateInfo != null)
        {
            stateInfo.gameObject.SetActive(false);
        }
    }

    private void HandleRoundStarted(int round)
    {
        Debug.Log($"[Debug] Round {round} started");
    }

    private void HandleTurnStarted(Unit unit)
    {
        if (unit == null)
        {
            Debug.Log("[Debug] Turn started: none");
            return;
        }

        Debug.Log(
            $"[Debug] Turn started: {unit.Name} ({unit.Team}) " +
            $"HP {unit.healthComponent.CurrentHealth}/{unit.healthComponent.MaxHealth} " +
            $"Moved={unit.HasMoved} Attacked={unit.HasAttacked} " +
            $"Vision={unit.Vision} Init={unit.Initiative} Move={unit.MovementRange}");
    }

    private void HandleTurnEnded(Unit unit)
    {
        if (unit == null)
        {
            Debug.Log("[Debug] Turn ended: none");
            return;
        }

        Debug.Log($"[Debug] Turn ended: {unit.Name} ({unit.Team})");
    }
}
