using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MovementManager: MonoBehaviour
{
    private MovementSystem movementSystem;
    private MovementVisualiser movementVisualiser;

    public event Action<Unit> OnMovementStarted;
    public event Action<Unit> OnMovementFinished;

    private Coroutine scheduled;

    public void Initialise(MovementSystem movementSystem, MovementVisualiser movementVisualiser)
    {
        this.movementSystem = movementSystem;
        this.movementVisualiser = movementVisualiser;
    }

    public void RequestMove(Unit unit, Vector3Int destination)
    {
        MoveResult result = movementSystem.EvaluateMove(unit, destination);

        if (!result.Success)
        {
            Debug.LogError("Move failed at execution stage");
            return;
        }

        OnMovementStarted?.Invoke(unit);
        StartCoroutine(ExecuteMove(result));
    }

    private IEnumerator ExecuteMove(MoveResult result)
    {
        if (!result.Success)
        {
            yield break;
        }

        movementVisualiser.SetMoving(result.Mover, true);
        try
        {
            foreach (Vector3Int step in result.Path)
            {
                if (step == result.Mover.GridPos)
                {
                    continue;
                }

                yield return movementVisualiser.AnimateMove(result.Mover, step);

                movementSystem.CommitStep(result.Mover, step);
            }
        }
        finally
        {
            movementVisualiser.SetMoving(result.Mover, false);
        }

        OnMovementFinished?.Invoke(result.Mover);
    }

    public void Schedule(float delay, Action action)
    {
        CancelScheduled();
        scheduled = StartCoroutine(RunScheduled(delay, action));
    }

    public void CancelScheduled()
    {
        if (scheduled != null)
        {
            StopCoroutine(scheduled);
            scheduled = null;
        }
    }

    private IEnumerator RunScheduled(float delay, Action action)
    {
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        scheduled = null;
        action?.Invoke();
    }
}
