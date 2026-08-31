using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ShopDefinition", menuName = "Campaign/ShopDefinition")]
public class ShopDefinition : ScriptableObject
{
    public List<ItemDefinition> Stock = new List<ItemDefinition>();
    public List<WeaponDefinition> Weapons = new List<WeaponDefinition>();
}
