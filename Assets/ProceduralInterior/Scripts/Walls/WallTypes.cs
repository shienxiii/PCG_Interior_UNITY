using System.Collections.Generic;
using ProceduralInterior.Types;
using Unity.VisualScripting;
using UnityEngine;

// CHANGE NOTE: Removed wall end points. That will be calculated at final wall creation 

/// <summary>
///  Used to store a group of wall samples with matching direction, normal and linearity
///  in the context of the stored room index
/// </summary>
public class WallGroup
{
    // Need to store the room index to query the wall sample when checking wall's normal
    private int _roomIndex;
    private List<int> _borders;
    private Vector2Int _direction;
    private Vector3 _normal;
    private float _linearity;
    private bool _doorWall;

    public List<int> Borders => _borders;
    public Vector2Int Direction => _direction;
    public Vector3 Normal => _normal;
    public bool DoorWall => _doorWall;

    public static WallGroup TryCreateWallGroup(List<Border> bordersList, int borderIndex, int inRoomIndex)
    {
        // ensure borderList is valid, index is within range and has matching roomIndex
        if (bordersList == null ||
            bordersList.Count >= borderIndex ||
            !bordersList[borderIndex].Sides.ContainsKey(inRoomIndex))
            return null;

        return new WallGroup(borderIndex, bordersList[borderIndex], inRoomIndex);
    }
    private WallGroup(int borderIndex, Border inBorder, int inRoomIndex)
    {
        _borders = new List<int>() { borderIndex };
        _roomIndex = inRoomIndex;
        
        _normal = inBorder.GetWallNormal(_roomIndex);
        _direction = inBorder.Direction;
        _doorWall = inBorder.IsDoor;

        Vector3Range firstWall = inBorder.GetAsVectorRange(); ;

        _linearity = _direction == Vector2Int.right
            ? firstWall.A.z
            : firstWall.A.x;
    }

    private bool CanContain(List<Border> bordersList, int borderIndex, int inRoomIndex)
    {
        if (bordersList == null ||
            bordersList.Count >= borderIndex ||
            !bordersList[borderIndex].Sides.ContainsKey(inRoomIndex))
            return false;

        Border border = bordersList[borderIndex];
        
        if (border.Direction != _direction || _doorWall != border.IsDoor)
            return false;

        Vector3 normal = border.GetWallNormal(_roomIndex);

        if (Vector3.Dot(normal, _normal) < 0.9999f) return false;

        float linearity = _direction == Vector2Int.right
            ? border.Start.z
            : border.Start.x;

        return MathLib.FloatEqual(_linearity, linearity);
    }

    public bool TryAdd(List<Border> bordersList, int borderIndex, int inRoomIndex)
    {
        if (!CanContain(bordersList, borderIndex, inRoomIndex)) return false;

        _borders.Add(borderIndex);

        return true;
    }
}