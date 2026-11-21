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

/// <summary>
/// Used to cache SampleFlags mutation to apply to a sample point.
/// </summary>
[System.Serializable]
public struct SampleTask
{
    public Vector2Int Point;
    public SampleFlags Flags;

    public SampleTask(Vector2Int inPoint, SampleFlags inFlag)
    {
        Point = inPoint;
        Flags = inFlag;
    }
}

/// <summary>
/// Used to hold information required when deciding a furnishing's fit in the interior.
/// Holds information on evaluated y rotation, offset from the furnishing's 0,0 point after rotation
/// and available offset for the furnishing to stay within the evaluated space after the rotation 
/// </summary>
public struct FitTransform
{
    public int Rotation; // Rotation to apply on Y-axis of the furnishing
    public Vector2Int CenterOffset; // Offset to (0,0) of the furnishing after YRotation is applied
    public Vector2Int MaxOffset; // Available space after YRotation is applied

    public FitTransform(int inRotation, Vector2Int inCenterOffset, Vector2Int inMaxOffset)
    {
        Rotation = inRotation;
        CenterOffset = inCenterOffset;
        MaxOffset = inMaxOffset;
    }
}

// Used to store all the furnishing information needed to sample a furnishing to a room into a space
public struct SpatialFitInfo
{
    // This is the space to fit the furnishing into
    public readonly GridSpan Space;
            
    // rotation and available offset in Space
    public readonly List<FitTransform> FitTransforms;

    private SpatialFitInfo(GridSpan space, List<FitTransform> inPlausibleRotations)
    {
        Space = space;
        FitTransforms = inPlausibleRotations;
    }

    public static List<SpatialFitInfo> FilterSpacesToFitDimension(List<GridSpan> spaces, GridSpan furnishingSpan)
    {
        List<SpatialFitInfo> usableSpaces = new();

        for (int i = 0; i < spaces.Count; i++)
        {
            Vector2Int spaceDim = spaces[i].GetDimension();

            List<FitTransform> fitTransforms = CalculateRotationAndAvailableOffsets(spaceDim, furnishingSpan);

            if(fitTransforms.Count > 0)
                usableSpaces.Add(new SpatialFitInfo(spaces[i], fitTransforms));
        }

        Debug.Log($"Filtering spaces {spaces.Count} to {usableSpaces.Count}");
            
        return usableSpaces;
    }
    
    private static List<FitTransform> CalculateRotationAndAvailableOffsets(Vector2Int spaceDim, GridSpan furnishingSpan)
    {
        List<FitTransform> fitTransforms = new();
        Vector2Int furnishingDim = furnishingSpan.GetDimension();

        FitTransform CreateFit(int yRotation, Vector2Int inMaxOffset)
            => new FitTransform(yRotation, CalculateCenterOffset(yRotation, furnishingSpan), inMaxOffset);

        if (CanFitInSpace(spaceDim, furnishingDim))
        {
            Vector2Int maxOffset = spaceDim - furnishingDim;
            fitTransforms.Add(CreateFit(0, maxOffset));
            fitTransforms.Add(CreateFit(180, maxOffset));
        }

        Vector2Int rotatedDim = new Vector2Int(furnishingDim.y, furnishingDim.x);
        if (CanFitInSpace(spaceDim, rotatedDim))
        {
            Vector2Int maxOffset = spaceDim - rotatedDim;
            fitTransforms.Add(CreateFit(90, maxOffset));
            fitTransforms.Add(CreateFit(270, maxOffset));
        }

        return fitTransforms;
    }

    private static Vector2Int CalculateCenterOffset(int yRotation, GridSpan furnishingOffset)
    {
        GridSpan rotatedSpan = GridMathLibrary.RotateSpan(yRotation, furnishingOffset);

        return (rotatedSpan.Min * -1);
    }
    
    private static bool CanFitInSpace(Vector2Int inSpaceDim, Vector2Int inMinDim)
    {
        return inMinDim.x <= inSpaceDim.x && inMinDim.y <= inSpaceDim.y;
    }
}
