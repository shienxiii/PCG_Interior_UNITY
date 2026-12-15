using System.Collections.Generic;
using ProceduralInterior.Types;
using UnityEngine;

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
    private bool _doorWall;

    public List<Vector3Range> Walls => _walls;
    public Vector2Int Direction => _direction;
    public Vector3 Normal => _normal;
    public bool DoorWall => _doorWall;

    public WallGroup(Border inBorder, int inRoomIndex)
    {
        _roomIndex = inRoomIndex;
        _normal = inBorder.GetWallNormal(_roomIndex);
        _direction = inBorder.Direction;
        _doorWall = inBorder.IsDoor;

        Vector3Range firstWall = inBorder.GetAsVectorRange(); ;

        _walls = new() { firstWall };

        _linearity = _direction == Vector2Int.right
            ? firstWall.A.z
            : firstWall.A.x;
    }

    private bool CanContain(Border sample)
    {
        if (sample.Direction != _direction || _doorWall != sample.IsDoor)
            return false;

        Vector3 normal = sample.GetWallNormal(_roomIndex);

        if (Vector3.Dot(normal, _normal) < 0.9999f) return false;

        float linearity = _direction == Vector2Int.right
            ? sample.Start.z
            : sample.Start.x;

        return MathLib.FloatEqual(_linearity, linearity);
    }

    public bool TryAdd(Border sample)
    {
        if (!CanContain(sample)) return false;

        _walls.Add(sample.GetAsVectorRange());

        return true;
    }
}