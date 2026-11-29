using System.Collections.Generic;
using System.Linq;
using ProceduralInterior;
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
            SpawnForPair(spawnJobs);
        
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
