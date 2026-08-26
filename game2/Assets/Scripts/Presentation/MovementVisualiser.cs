using System.Collections;
using UnityEngine;

public class MovementVisualiser : MonoBehaviour
{
    private GridCoordinateSystem grid;
    private UnitViewRegistry unitViewRegistry;

    public void Initialise(GridCoordinateSystem grid, UnitViewRegistry unitViewRegistry)
    {
        this.grid = grid;
        this.unitViewRegistry = unitViewRegistry;
    }

    private const float PlayerMoveSpeed = 5.5f;
    private const float EnemyMoveSpeed = 4.2f;

    public IEnumerator AnimateMove(Unit mover, Vector3Int gridPos)
    {
        Vector3 worldPos = grid.GridToWorld(gridPos);
        UnitView view = unitViewRegistry.GetUnitView(mover);
        float speed = mover != null && mover.Team == Team.Enemy ? EnemyMoveSpeed : PlayerMoveSpeed;
        yield return view.MoveTo(worldPos, speed);
    }

    public void SetMoving(Unit mover, bool moving)
    {
        UnitView view = unitViewRegistry.GetUnitView(mover);
        view?.SetMoving(moving);
    }
}
