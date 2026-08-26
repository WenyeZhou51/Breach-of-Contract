using UnityEngine;

public class RunProgressionRegistry
{
    public int UnallocatedPoints { get; private set; }

    public void AddUnallocatedPoints(int amount)
    {
        UnallocatedPoints += amount;
    }

    public bool TrySpendUnallocatedPoints(int amount)
    {
        if (UnallocatedPoints < amount)
        {
            return false;
        }
        UnallocatedPoints -= amount;
        return true;
    }
}
