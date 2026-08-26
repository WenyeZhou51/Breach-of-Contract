using System.Collections.Generic;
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

    public IEnumerator AnimateMove(Unit mover, Vector3Int gridPos)
    {
        Vector3 worldPos = grid.GridToWorld(gridPos);
        UnitView view = unitViewRegistry.GetUnitView(mover);
        float speed = mover != null && mover.Team == Team.Enemy ? 0.85f : 5.5f;
        yield return view.MoveTo(worldPos, speed);

        if (mover != null && mover.Team == Team.Enemy)
        {
            yield return new WaitForSeconds(0.18f);
        }
    }
}
