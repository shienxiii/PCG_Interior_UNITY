using System.Collections.Generic;
using System.Linq;
using ProceduralInterior;
using UnityEngine;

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

    private static List<FurnishingBase> _furnishingInstance = new();

    private void Awake()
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
        {
            FurnishingSpawnJob job = queue.Dequeue();

            Vector3 pos = interior.GridPointToWorldPoint(job.SpawnPoint);
            Quaternion rot = Quaternion.Euler(0, job.Rotation, 0);

            FurnishingBase instance = Object.Instantiate(job.Prefab, pos, rot, _instance.gameObject.transform);

            _furnishingInstance.Add(instance);
                
        }
    }

    private static void Clear()
    {
        foreach (FurnishingBase instance in _furnishingInstance)
        {
            if(instance == null) continue;
            
        #if UNITY_EDITOR
                GameObject.DestroyImmediate(instance.gameObject);
        #else
                GameObject.Destroy(instance.gameObject);
        #endif
        }

        _furnishingInstance.Clear();
    }
}
