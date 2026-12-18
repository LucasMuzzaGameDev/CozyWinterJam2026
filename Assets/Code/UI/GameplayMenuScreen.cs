using System;
using UnityEngine;

public class GameplayMenuScreen : UIScreen
{
    public event Action<PlaceableObjectSO> OnObjectSelected;
}