using UnityEngine;

[CreateAssetMenu(fileName = "ProgressionDefinition", menuName = "Units/ProgressionDefinition")]
public class ProgressionDefinition : ScriptableObject
{
    public int[] pointsPerLevel;
    public int pointsPerEncounter;
    public int unallocatedPointsPerEncounter;
}
