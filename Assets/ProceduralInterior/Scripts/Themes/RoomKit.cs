using System;
using UnityEngine;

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
    [SerializeField] private Structure _floor;
    [SerializeField] private Structure _wall;
    [SerializeField] private Structure _doorWall;
    [SerializeField] private Structure _ceiling;

    public Structure Floor => _floor;
    public Structure Wall => _wall;
    public Structure DoorWall => _doorWall;
    public Structure Ceiling => _ceiling;

}
