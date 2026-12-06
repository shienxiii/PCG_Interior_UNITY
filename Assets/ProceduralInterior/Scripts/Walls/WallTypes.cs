using System.Collections.Generic;
using ProceduralInterior.Types;
using UnityEngine;

public class RoomBorders
{
    /// <summary>
    /// Borders connected to this room
    /// </summary>
    public List<int> Borders = new();
    
    /// <summary>
    /// Dictionary mapping out this RoomBorder's owning room to
    /// the borders connecting to another room.
    /// Key: index of the other room
    /// Value: list of borders indexes connecting these room
    /// </summary>
    public Dictionary<int, List<int>> Neighbours = new();

    public void AddBorder(int connectingRoom, int borderIndex)
    {
        Borders.Add(borderIndex);
        
        if (connectingRoom < 0) return;
        
        if (!Neighbours.TryGetValue(connectingRoom, out List<int> neighbourBorders))
        {
            neighbourBorders = new List<int>();
            Neighbours.Add(connectingRoom, neighbourBorders);
        }
        
        neighbourBorders.Add(borderIndex);
    }
}

/// <summary>
///  Used to store a group of wall samples with matching direction, normal and linearity
///  in the context of the stored room index
/// </summary>
public class WallGroup
{
    // Need to store the room index to query the wall sample when checking wall's normal
    private int _roomIndex;
    private List<Vector3Range> _walls;
    private Vector2Int _direction;
    private Vector3 _normal;
    private float _linearity;

    public List<Vector3Range> Walls => _walls;
    public Vector2Int Direction => _direction;
    public Vector3 Normal => _normal;

    public WallGroup(Border inBorder, int inRoomIndex)
    {
        _roomIndex = inRoomIndex;
        _normal = inBorder.GetWallNormal(_roomIndex);
        _direction = inBorder.Direction;

        Vector3Range firstWall = inBorder.GetAsVectorRange(); ;

        _walls = new() { firstWall };

        _linearity = _direction == Vector2Int.right
            ? firstWall.A.z
            : firstWall.A.x;
    }

    private bool CanContain(Border sample)
    {
        if (sample.Direction != _direction)
            return false;

        Vector3 normal = sample.GetWallNormal(_roomIndex);

        if (Vector3.Dot(normal, _normal) < 0.9999f) return false;

        float linearity = _direction == Vector2Int.right
            ? sample.Start.z
            : sample.Start.x;

        return Mathf.Approximately(_linearity, linearity);
    }

    public bool TryAdd(Border sample)
    {
        if (!CanContain(sample)) return false;

        _walls.Add(sample.GetAsVectorRange());

        return true;
    }
}