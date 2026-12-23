using System.Collections.Generic;
using ProceduralInterior;
using UnityEngine;


/// <summary>
/// Holds information of how a room should look and how is should be furnished
/// </summary>
[CreateAssetMenu(fileName = "RoomTheme", menuName = "Scriptable Objects/RoomTheme")]
public class RoomTheme : ScriptableObject
{
    // Individual furnishings that is prioritized when spawning
    [SerializeField] private List<Furnishing> _mainFurnishings;

    // Optional furnitures, does not always need to be spawned
    [SerializeField] private List<Furnishing> _subFurnishings;

    [SerializeField] private RoomKit _roomKitOverride;
    
    public List<Furnishing> MainFurnishings => _mainFurnishings;
    public List<Furnishing> SubFurnishings => _subFurnishings;
    public RoomKit RoomKitOverride => _roomKitOverride;
}
