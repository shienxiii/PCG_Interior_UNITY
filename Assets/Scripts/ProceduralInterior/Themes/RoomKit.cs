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

[CreateAssetMenu(fileName = "RoomKit", menuName = "Scriptable Objects/RoomKit")]
public class RoomKit : ScriptableObject
{
    [SerializeField] private StructurePrefab _floor;
    [SerializeField] private StructurePrefab _wall;
    [SerializeField] private StructurePrefab _doorWall;
    [SerializeField] private StructurePrefab _ceiling;

    public StructurePrefab Floor;
    public StructurePrefab Wall;
    public StructurePrefab DoorWall;
    public StructurePrefab Ceiling;

}
