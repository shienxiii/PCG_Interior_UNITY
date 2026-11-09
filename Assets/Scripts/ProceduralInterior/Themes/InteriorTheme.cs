using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using ProceduralInterior;
using UnityEngine;

[Serializable]
public struct RoomThemePresets : ISerializationCallbackReceiver
{
    public RoomTheme Theme;
    
    [Tooltip("How many duplicate of this room theme can we apply in a single Interior")]
    public int Count;

    public void OnAfterDeserialize()
    {
        if(Count == 0) Count = 1;
    }

    public void OnBeforeSerialize() {}
}

[CreateAssetMenu(fileName = "InteriorTheme", menuName = "Scriptable Objects/InteriorTheme")]
public class InteriorTheme : ScriptableObject
{
    [SerializeField] private string _name;
    [SerializeField] private List<RoomThemePresets> _rooms;
    [SerializeField] private RoomKit _defaultRoomKit;

    public string Name => _name;
    public List<RoomThemePresets> Rooms => _rooms;
    public RoomKit DefaultRoomKit => _defaultRoomKit;
}
