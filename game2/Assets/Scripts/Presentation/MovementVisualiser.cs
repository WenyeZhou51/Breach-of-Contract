using System.Collections;
using UnityEngine;

public class MovementVisualiser : MonoBehaviour
{
    private GridCoordinateSystem grid;
    private UnitViewRegistry unitViewRegistry;
    private UnitAnimationSettings playerAnimation;
    private UnitAnimationSettings enemyAnimation;

    public void Initialise(
        GridCoordinateSystem grid,
        UnitViewRegistry unitViewRegistry,
        UnitAnimationSettings playerAnimation,
        UnitAnimationSettings enemyAnimation)
    {
        this.grid = grid;
        this.unitViewRegistry = unitViewRegistry;
        this.playerAnimation = playerAnimation;
        this.enemyAnimation = enemyAnimation;
    }

    public IEnumerator AnimateMove(Unit mover, Vector3Int gridPos)
    {
        Vector3 worldPos = grid.GridToWorld(gridPos);
        UnitView view = unitViewRegistry.GetUnitView(mover);
        float speed = MoveSpeed(mover);
        yield return view.MoveTo(worldPos, speed);
    }

    private float MoveSpeed(Unit mover)
    {
        bool enemy = mover != null && mover.Team == Team.Enemy;
        UnitAnimationSettings settings = enemy ? enemyAnimation : playerAnimation;
        if (settings != null)
        {
            return settings.moveSpeed;
        }

        return enemy ? 5.46f : 7.15f;
    }

    public void SetMoving(Unit mover, bool moving)
    {
        UnitView view = unitViewRegistry.GetUnitView(mover);
        view?.SetMoving(moving);
    }
}
