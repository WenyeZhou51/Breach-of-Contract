using UnityEngine;

public class EnemyBehaviorFactory
{
    public IEnemyBehavior Create(EnemyBehaviorDefinition definition)
    {
        if (definition == null || definition is ApproachAndMeleeBehaviorDefinition)
        {
            return new ApproachAndMeleeBehavior();
        }

        Debug.LogError($"No enemy behavior factory for definition type {definition.GetType()}");
        return new ApproachAndMeleeBehavior();
    }
}
