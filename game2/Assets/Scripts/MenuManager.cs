using System;
using UnityEngine;

public class MenuManager
{
    public MenuType CurrentMenu { get; private set; }

    public event Action<MenuType> MenuChanged;

    public void SetMenu(MenuType menuType)
    {
        CurrentMenu = menuType;
        MenuChanged?.Invoke(menuType);
    }
}
