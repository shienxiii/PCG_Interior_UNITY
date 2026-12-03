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

    private static Dictionary<FurnishingBase, ObjectPool> _furnishingPool = new();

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
        Clear();

        foreach (KeyValuePair<Interior, Queue<FurnishingSpawnJob>> spawnJobs in _spawnJobs)
        {
            
            SpawnForPair(spawnJobs);
        }

        _spawnJobs.Clear();
    }

    private static void SpawnForPair(KeyValuePair<Interior, Queue<FurnishingSpawnJob>> inJobs)
    {
        Interior interior = inJobs.Key;
        Queue<FurnishingSpawnJob> queue = inJobs.Value;

        while (queue.Count > 0)
            SpawnFurnishing(interior, queue.Dequeue());
    }

    private static void SpawnFurnishing(Interior interior, FurnishingSpawnJob job)
    {
        if (!job.Prefab) return;

        FurnishingBase prefab = job.Prefab;
        Vector3 pos = interior.GridPointToWorldPoint(job.SpawnPoint);
        Quaternion rot = Quaternion.Euler(0, job.Rotation, 0);

        if(!_furnishingPool.ContainsKey(prefab))
            _furnishingPool.Add(prefab, new ObjectPool());
        
        if (_furnishingPool[prefab].Inactive.Count > 0)
        {
            GameObject instance = _furnishingPool[prefab].Inactive.Dequeue();
            instance.transform.position = pos;
            instance.transform.rotation = rot;
            instance.SetActive(true);
            _furnishingPool[prefab].Active.Enqueue(instance);
        }
        else
        {
            FurnishingBase instance = Object.Instantiate(job.Prefab, pos, rot, _instance.gameObject.transform);
            _furnishingPool[prefab].Active.Enqueue(instance.gameObject);
        }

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
            StructurePrefab prefab = wall.IsDoor ? inSettings.DefaultDoorWall : inSettings.DefaultWall;
            if(!prefab.Prefab) continue;
        
            // Assuming wall prefab is facing z-forward
            // figure out the wall rotation
            Quaternion rotation = Quaternion.LookRotation(wall.Normal, Vector3.up);
        
            // figure out the required scale on the x-axis
            float lengthScale = wall.GetLength() / prefab.Dimension.x;

            GameObject newWall = Object.Instantiate(prefab.Prefab, wall.GetCenter(), rotation, _instance.gameObject.transform);
            newWall.transform.localScale = new Vector3(lengthScale, 1.0f, 1.0f);
            newWall.transform.parent = interior.transform;
            inRoom.AddStructure(newWall);
        }
    
    }

    private static void SpawnGroundAndCeiling(Interior interior, Room inRoom, ProceduralInteriorSettings inSettings)
    {
        if (!interior || inRoom == null || !inSettings) return;

        StructurePrefab groundPrefab = inSettings.DefaultGround;
        StructurePrefab ceilingPrefab = inSettings.DefaultCeiling;

        if (!groundPrefab.Prefab && !ceilingPrefab.Prefab) return;

        float sampleDimX = inSettings.SampleDimension.x;

        foreach (GridSpan space in inRoom.Spaces)
        {
            Vector3 start = interior.GridPointToWorldPoint(space.Min, false);
            Vector3 end = interior.GridPointToWorldPoint(space.Max, false) + new Vector3(sampleDimX, 0.0f, sampleDimX);
            Vector3 center = (start + end) / 2;

            SpawnStructure(groundPrefab, space.GetDimension(), center);
            SpawnStructure(ceilingPrefab, space.GetDimension(), center);
        }

        void SpawnStructure(StructurePrefab prefab, Vector2Int spaceDimension, Vector3 point)
        {
            if (!prefab.Prefab) return;
        
            Vector3 scale = new Vector3(sampleDimX * spaceDimension.x / prefab.Dimension.x,
                1.0f,
                sampleDimX * spaceDimension.y / prefab.Dimension.z);
        
            GameObject newStructure = Object.Instantiate(prefab.Prefab, point, Quaternion.identity, _instance.gameObject.transform);
            newStructure.transform.localScale = scale;
            newStructure.transform.parent = interior.transform;
            inRoom.AddStructure(newStructure);
        }
    }

    private static void Clear()
    {
        foreach (ObjectPool pair in _furnishingPool.Values)
        {
            while (pair.Active.Count > 0)
            {
                GameObject instance = pair.Active.Dequeue();
                instance.SetActive(false);
                pair.Inactive.Enqueue(instance);
            }
        }
    }
}
