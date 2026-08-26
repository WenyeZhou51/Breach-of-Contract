using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class EnemyIntention
{
    public Unit Actor;
    public IReadOnlyList<Vector3Int> MovePath = Array.Empty<Vector3Int>();
    public Unit AttackTarget;
    public Vector3Int AttackOrigin;

    public bool HasMove => MovePath != null && MovePath.Count > 1;
    public bool HasAttack => AttackTarget != null && AttackTarget.healthComponent.CurrentHealth > 0;

    public static EnemyIntention None(Unit actor)
    {
        return new EnemyIntention
        {
            Actor = actor
        };
    }
}
