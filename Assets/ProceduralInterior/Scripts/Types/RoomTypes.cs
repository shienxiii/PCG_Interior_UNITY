using System.Collections.Generic;
using ProceduralInterior.Types;
using UnityEngine;

public struct RoomSamplerCache
{
    public List<Vector2Int> RoomSamples; // samples to be cached as a room
    public List<Vector2Int> NextSamples; // samples directly next to the samples in RoomSamples that are currently unassigned

    public void Initialize()
    {
        RoomSamples = new();
        NextSamples = new();
    }

    public void Clear()
    {
        RoomSamples.Clear();
        NextSamples.Clear();;
    }

    public void AddRoomSample(Vector2Int inPoint)
    {
        RoomSamples.Add(inPoint);
    }

    public void AddNextSample(Vector2Int inPoint)
    {
        NextSamples.Add(inPoint);
    }
}

public struct SpaceWallInfo
{
    public readonly List<Vector2Int> Samples;
    public readonly int Index; // Index to the wall on the owning room
    public int Count
    {
        get { return Samples.Count; }
    }

    public SpaceWallInfo(List<Vector2Int> inSamples, int inWallIndex)
    {
        Samples = inSamples;
        Index = inWallIndex;
    }
}

public struct RoomSpace
{
    public GridSpan Span;
    public List<SpaceWallInfo> WallSamples;

    public RoomSpace(in GridSpan inSpan, List<SpaceWallInfo> inWallSamples)
    {
        Span = inSpan;
        WallSamples = inWallSamples;
    }
        
    public bool IsCorridor()
    {
        Vector2Int dim = Span.GetDimension();
        int max = dim.x > dim.y ? dim.x : dim.y;
        int min = dim.x < dim.y ? dim.x : dim.y;

        if (min == 1) return true;

        int remainingIgnore = 2;

        // calculate and check that total exceed max
        // ignore first 2 List of size 1
        for(int i = 0; i < WallSamples.Count && max > -1; i++)
        {
            int sampleCount = WallSamples[i].Count;
            if (sampleCount == 1 && remainingIgnore > 0)
            {
                remainingIgnore--;
                continue;
            }

            max -= sampleCount;
        }
            
        return max < 0;
    }
}