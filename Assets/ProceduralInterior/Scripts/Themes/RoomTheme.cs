using System.Collections.Generic;
using ProceduralInterior;
using UnityEngine;


/// <summary>
/// Holds information of how a room should look and how is should be furnished
/// </summary>
[CreateAssetMenu(fileName = "RoomTheme", menuName = "Scriptable Objects/RoomTheme")]
public class RoomTheme : ScriptableObject
{
    // FurnishingSet that is prioritized when spawning
    [SerializeField] private List<FurnishingSet> _mainSets;
    
    // Individual furnishings that is prioritized when spawning
    [SerializeField] private List<Furnishing> _mainFurnishings;
    
    // FurnishingSet that is prioritized when spawning
    [SerializeField] private List<FurnishingSet> _subSets;
    
    // Optional furnitures, does not always need to be spawned
    [SerializeField] private List<Furnishing> _subFurnishings;

    [SerializeField] private RoomKit _roomKitOverride;

    public List<FurnishingSet> MainSets => _mainSets;
    public List<Furnishing> MainFurnishings => _mainFurnishings;
    public List<FurnishingSet> SubSets => _subSets;
    public List<Furnishing> SubFurnishings => _subFurnishings;
    public RoomKit RoomKitOverride => _roomKitOverride;
}
