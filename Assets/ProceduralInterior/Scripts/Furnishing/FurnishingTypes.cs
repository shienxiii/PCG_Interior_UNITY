using System.Collections.Generic;
using ProceduralInterior.FunctionLib;
using ProceduralInterior.Types;
using UnityEngine;

[System.Serializable]
public struct FurnishingSample
{
    public Vector2Int Point;
    public SampleFlags Flags;

    public FurnishingSample(Vector2Int inPoint, SampleFlags inFlag)
    {
        Point = inPoint;
        Flags = inFlag;
    }
}

public struct FitTransform
{
    public int YRotation; // Rotation to apply on Y-axis of the furnishing
    public Vector2Int CenterOffset; // Offset to center of the furnishing after YRotation is applied
    public Vector2Int MaxOffset; // Available space after YRotation is applied

    public FitTransform(int inRotation, Vector2Int inCenterOffset, Vector2Int inMaxOffset)
    {
        YRotation = inRotation;
        CenterOffset = inCenterOffset;
        MaxOffset = inMaxOffset;
    }
}

// Used to store all the furnishing information needed to sample a furnishing to a room
public struct FitVariables
{
    // This is the space to fit the furnishing into
    public GridSpan Space;
            
    // rotation and available offset in Space
    public readonly List<FitTransform> FitTransforms;

    private FitVariables(GridSpan space, List<FitTransform> inPlausibleRotations)
    {
        Space = space;
        FitTransforms = inPlausibleRotations;
    }

    public static List<FitVariables> FilterSpacesToFitDimension(List<GridSpan> spaces, GridSpan furnishingSpan)
    {
        List<FitVariables> usableSpaces = new();

        for (int i = 0; i < spaces.Count; i++)
        {
            Vector2Int spaceDim = spaces[i].GetDimension();

            List<FitTransform> fitTransforms = CalculateRotationAndAvailableOffsets(spaceDim, furnishingSpan);

            if(fitTransforms.Count > 0)
                usableSpaces.Add(new FitVariables(spaces[i], fitTransforms));
        }

        Debug.Log($"Filtering spaces {spaces.Count} to {usableSpaces.Count}");
            
        return usableSpaces;
    }
    
    private static List<FitTransform> CalculateRotationAndAvailableOffsets(Vector2Int spaceDim, GridSpan furnishingSpan)
    {
        List<FitTransform> fitTransforms = new();
        Vector2Int furnishingDim = furnishingSpan.GetDimension();

        FitTransform CreateFit(int yRotation, Vector2Int inMaxOffset)
            => new FitTransform(yRotation, CalculateCenterOffset(0, furnishingSpan), inMaxOffset);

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