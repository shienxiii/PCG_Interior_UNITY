using System;
using UnityEngine;

[System.Flags]
public enum ScaleFlags : byte
{
    X,
    Y,
    Z
}

[Serializable]
public struct StructurePrefab
{
    [SerializeField] private GameObject _prefab;
    [SerializeField] private Vector3 _dimension;

    public GameObject Prefab => _prefab;
    public Vector3 Dimension => _dimension;
}

[Serializable]
public struct RoomKit
{
    [SerializeField] private StructurePrefab _floor;
    [SerializeField] private StructurePrefab _wall;
    [SerializeField] private StructurePrefab _doorWall;
    [SerializeField] private StructurePrefab _ceiling;

    public StructurePrefab Floor => _floor;
    public StructurePrefab Wall => _wall;
    public StructurePrefab DoorWall => _doorWall;
    public StructurePrefab Ceiling => _ceiling;

}
