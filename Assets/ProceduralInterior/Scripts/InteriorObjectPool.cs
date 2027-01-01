using System.Collections.Generic;
using System.Linq;
using ProceduralInterior;
using ProceduralInterior.Types;
using UnityEngine;

public class ObjectPool
{
    public Queue<GameObject> Active = new();
    public Queue<GameObject> Inactive = new();
}

/// <summary>
/// Centralized point to manage all objects spawned by
/// the ProceduralInterior system including:
/// 1. Interior GameObject
/// 2. Interior Meshes - Walls, Floors etc
/// 3. Furniture
/// </summary>
public class InteriorObjectPool : MonoBehaviour
{
    private static InteriorObjectPool _instance = null;

    private static Dictionary<Interior, Queue<FurnishingSpawnJob>> _spawnJobs = new();

    private static Dictionary<GameObject, ObjectPool> _objectPools = new();

    private void Awake()
    {
        Initialize();
    }

    private void OnValidate()
    {
        Initialize();
    }

    [ContextMenu("Initialize")]
    private void Initialize()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(this);
            return;
        }

        _instance = this;
    }

    public static void AddSpawnJob(Interior interior, in FurnishingSpawnJob inSpawnJob)
    {
        if(!_spawnJobs.ContainsKey(interior))
            _spawnJobs.Add(interior, new());

        _spawnJobs[interior].Enqueue(inSpawnJob);
    }

    public static void RunSpawnJob()
    {
        foreach (KeyValuePair<Interior, Queue<FurnishingSpawnJob>> spawnJobs in _spawnJobs)
            SpawnFurnishingForInterior(spawnJobs);

        _spawnJobs.Clear();
    }

    private static void SpawnFurnishingForInterior(KeyValuePair<Interior, Queue<FurnishingSpawnJob>> inJobs)
    {
        Interior interior = inJobs.Key;
        Queue<FurnishingSpawnJob> queue = inJobs.Value;

        while (queue.Count > 0)
            SpawnFurnishing(interior, queue.Dequeue());
    }

    private static void SpawnFurnishing(Interior interior, FurnishingSpawnJob job)
    {
        if (!job.Prefab) return;

        GameObject prefab = job.Prefab.gameObject;
        Vector3 pos = interior.GridPointToWorldPoint(job.SpawnPoint);
        Quaternion rot = Quaternion.Euler(0, job.Rotation, 0);

        GameObject instance = SpawnGameObject(prefab, pos, rot);
        Furnishing furnishing = instance.GetComponent<Furnishing>();
    }

    public static void SpawnInteriorStructures(Interior interior)
    {
        if (!interior || interior.Rooms.Count == 0) return;

        ProceduralInteriorSettings settings = InteriorManager.Settings;
        if (!settings) return;
        
        foreach (var room in interior.Rooms)
        {
            SpawnWalls(interior, room, settings);
            SpawnGroundAndCeiling(interior, room, settings);
        }
    }
    
    private static void SpawnWalls(Interior interior, Room inRoom, ProceduralInteriorSettings inSettings)
    {
        if (!interior || inRoom == null || !inSettings) return;

        foreach (Wall wall in inRoom.Walls)
        {
            StructurePrefab prefab = wall.IsDoor ? inSettings.DefaultRoomKit.DoorWall : inSettings.DefaultRoomKit.Wall;
            if(!prefab.Prefab) continue;
        
            // Assuming wall prefab is facing z-forward
            // figure out the wall rotation
            Vector3 wallNormal = new Vector3(wall.Normal.x, 0.0f, wall.Normal.y);
            Quaternion rotation = Quaternion.LookRotation(wallNormal, Vector3.up);
        
            // figure out the required scale on the x-axis
            float lengthScale = wall.GetLength() / prefab.Dimension.x;
            
            GameObject newWall = SpawnGameObject(prefab.Prefab, wall.GetCenter(), rotation);
            newWall.transform.localScale = new Vector3(lengthScale, 1.0f, 1.0f);
        }
    
    }

    private static void SpawnGroundAndCeiling(Interior interior, Room inRoom, ProceduralInteriorSettings inSettings)
    {
        if (!interior || inRoom == null || !inSettings) return;

        StructurePrefab groundPrefab = inSettings.DefaultRoomKit.Floor;
        StructurePrefab ceilingPrefab = inSettings.DefaultRoomKit.Ceiling;

        if (!groundPrefab.Prefab && !ceilingPrefab.Prefab) return;

        float sampleDimX = inSettings.SampleDimension.x;

        foreach (RoomSpace roomSpace in inRoom.Spaces)
        {
            GridSpan space = roomSpace.Span;
            Vector3 start = interior.GridPointToWorldPoint(space.Min, false);
            Vector3 end = interior.GridPointToWorldPoint(space.Max, false) + new Vector3(sampleDimX, 0.0f, sampleDimX);
            Vector3 center = (start + end) / 2;
            Vector2Int spaceDimension = space.GetDimension();
            
            Vector3 scale = new Vector3(sampleDimX * spaceDimension.x / groundPrefab.Dimension.x,
                1.0f,
                sampleDimX * spaceDimension.y / groundPrefab.Dimension.z);

            GameObject instance = SpawnGameObject(groundPrefab.Prefab, center, Quaternion.identity);
            instance.transform.localScale = scale;
        }
    }
    
    
    private static GameObject SpawnGameObject(GameObject prefab, Vector3 pos, Quaternion rot)
    {
        if (!prefab) return null;
        
        if(!_objectPools.ContainsKey(prefab))
            _objectPools.Add(prefab, new ObjectPool());
        
        GameObject instance = null;
        
        while (_objectPools[prefab].Inactive.Count > 0)
        {
            instance = _objectPools[prefab].Inactive.Dequeue();
            
            if(!instance) continue;
            
            instance.transform.position = pos;
            instance.transform.rotation = rot;
            instance.SetActive(true);
            break;
        }
        
        if(!instance)
            instance = Instantiate(prefab, pos, rot, _instance.gameObject.transform);

        if (!instance) return null;
        
        _objectPools[prefab].Active.Enqueue(instance);

        return instance;
    }

    public static void Clear()
    {
        foreach (ObjectPool pair in _objectPools.Values)
        {
            while (pair.Active.Count > 0)
            {
                GameObject instance = pair.Active.Dequeue();
                if(!instance) continue;
                    
                instance.SetActive(false);
                pair.Inactive.Enqueue(instance);
            }
        }
        
        _spawnJobs.Clear();
    }
}
