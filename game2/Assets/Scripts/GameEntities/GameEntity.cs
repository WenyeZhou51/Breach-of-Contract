using UnityEngine;

public abstract class GameEntity
{
    public string Name { get; protected set; }
    public Vector3Int GridPos { get; private set; }
    public void SetGridPos(Vector3Int pos)
    {
        GridPos = pos;
    }
    public virtual IDamageable Damageable => null;
}
