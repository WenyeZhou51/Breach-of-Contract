public class ObstacleInstance
{
    public ObstacleDefinition definition;
    public int currentHP;
    public int explosionDamage;
    public int explosionRadius;

    public bool IsExplosive => definition != null && definition.explosive;
}
