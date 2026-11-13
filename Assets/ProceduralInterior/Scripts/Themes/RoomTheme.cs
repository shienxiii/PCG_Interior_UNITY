using System.Collections.Generic;
using ProceduralInterior;
using UnityEngine;


/// <summary>
/// Holds information of how a room should look and how is should be furnished
/// </summary>
[CreateAssetMenu(fileName = "RoomTheme", menuName = "Scriptable Objects/RoomTheme")]
public class RoomTheme : ScriptableObject
{
    // Furnitures that must be spawned in the room being given this theme
    [SerializeField] private List<FurnishingBase> _main;
    
    // Optional furnitures, does not always need to be spawned
    [SerializeField] private List<FurnishingBase> _sub;

    [SerializeField] private RoomKit _roomKitOverride;

    public List<FurnishingBase> Main => _main;
    public List<FurnishingBase> Sub => _sub;
    public RoomKit RoomKitOverride => _roomKitOverride;
}
