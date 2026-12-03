using System.Collections.Generic;
using ProceduralInterior.FunctionLib;
using ProceduralInterior.Types;
using UnityEngine;

/// <summary>
/// Used to hold the information to spawn a FurnishingBase,
/// these include the prefab, spawn point, 
/// </summary>
public struct FurnishingSpawnJob
{
    private FurnishingBase _prefab;
    private Vector2Int _spawnPoint;
    private int _rotation;
    private GridSpan _span; // span at _spawnPoint with _rotation applied
    private List<SampleTask> _samples;

    public FurnishingBase Prefab => _prefab;
    public Vector2Int SpawnPoint => _spawnPoint;
    public int Rotation => _rotation;
    public GridSpan Span => _span;
    public List<SampleTask> Samples => _samples;

    private FurnishingSpawnJob(FurnishingBase prefab, Vector2Int spawnPoint, int rotation, GridSpan span, List<SampleTask> samples)
    {
        _prefab = prefab;
        _spawnPoint = spawnPoint;
        _rotation = rotation;
        _span = span;
        _samples = samples;
    }
    
    public static FurnishingSpawnJob CreateNewJob(FurnishingBase prefab, Vector2Int spaceMin,  FitTransform fit, System.Random random)
    {
        Vector2Int baseOffset = new Vector2Int(random.Next(fit.MaxOffset.x + 1), random.Next(fit.MaxOffset.y + 1));
        Vector2Int spawnPoint = spaceMin + baseOffset + fit.CenterOffset;
        GridSpan span = GridMathLibrary.RotateSpan(fit.Rotation, prefab.BlockSpan);
        span.ApplyOffset(spawnPoint);
        List<SampleTask> samples = prefab.GetSamplesRotateAndOffset(fit.Rotation, spawnPoint);

        return new FurnishingSpawnJob(prefab, spawnPoint, fit.Rotation, span, samples);
    }

    public static FurnishingSpawnJob CreateNewJob(in FurnishingSpawnJob baseJob, Vector2Int adjustMove)
    {
        // Create a new job based on existing job
        Vector2Int spawnPoint = baseJob.SpawnPoint + adjustMove;
        GridSpan span = baseJob.Span;
        span.ApplyOffset(adjustMove);
        List<SampleTask> samples = baseJob.Prefab.GetSamplesRotateAndOffset(baseJob.Rotation, spawnPoint);

        return new FurnishingSpawnJob(baseJob.Prefab, spawnPoint, baseJob.Rotation, span, samples);
    }
}