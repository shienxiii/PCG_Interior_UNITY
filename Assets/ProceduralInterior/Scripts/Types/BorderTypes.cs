using System;
using System.Collections.Generic;
using System.Linq;
using ProceduralInterior.Types;
using UnityEngine;

public class BorderGroup
{
    private List<int> _borders;
    private Vector2Int _direction;
    private float _linearity;

    public List<int> Borders => _borders;
    public Vector2Int Direction => _direction;
    public float Linearity => _linearity;
    public int Count => _borders.Count;

    public BorderGroup(Border borderSample, int borderIndex)
    {
        _borders = new() { borderIndex };
        _direction = borderSample.Direction;
        
        _linearity = _direction == Vector2Int.right
            ? borderSample.Start.z
            : borderSample.Start.x;
    }

    public BorderGroup(List<int> borders, Vector2Int direction, float linearity)
    {
        _borders = borders;
        _direction = direction;
        _linearity = linearity;
    }
    
    private bool CanContain(in Border borderSample)
    {
        if (borderSample.Direction != _direction)
            return false;

        float linearity = _direction == Vector2Int.right
            ? borderSample.Start.z
            : borderSample.Start.x;

        return MathLib.FloatEqual(_linearity, linearity);
    }

    public bool TryAdd(in Border borderSample, int borderIndex)
    {
        if (!CanContain(borderSample)) return false;

        _borders.Add(borderIndex);

        return true;
    }
}

public class RoomBorders
{
    private List<int> _borders = new();
    

    /// <summary>
    /// Borders connected to this room
    /// </summary>
    public List<int> Borders => _borders;
    
    /// <summary>
    /// Dictionary mapping out this RoomBorder's owning room to
    /// the borders connecting to another room.
    /// Key: index of the other room
    /// Value: list of borders indexes connecting these room
    /// </summary>
    public Dictionary<int, List<BorderGroup>> Neighbours = new();

    /// <summary>
    /// Add the border to be part of the room
    /// </summary>
    /// <param name="otherRoom">Index of the room to be connected</param>
    /// <param name="borderIndex">index of the border</param>
    /// <param name="borderSample">The actual border to be added</param>
    /// <param name="addToNeighbourList">For optimization purpose, should be false if the owning room index is larger than other room index</param>
    public void AddBorder(int otherRoom, int borderIndex, in Border borderSample, bool addToNeighbourList)
    {
        Borders.Add(borderIndex);
        
        if (!addToNeighbourList || otherRoom < 0) return;

        if (!Neighbours.ContainsKey(otherRoom))
        {
            // create a new border group and return
            Neighbours.Add(otherRoom, new() { new BorderGroup(borderSample, borderIndex)});
            return;
        }

        List<BorderGroup> groups = Neighbours[otherRoom];
        if (groups == null) return;

        bool addSuccess = false;
        for (int i = 0; i < groups.Count && !addSuccess; i++)
            addSuccess = groups[i].TryAdd(borderSample, borderIndex);
        
        if(!addSuccess)
            groups.Add( new BorderGroup(borderSample, borderIndex) );
    }

    public void FilterNeighboursByBorderSize(int targetSize, out List<int> outRemovedNeighbours)
    {
        outRemovedNeighbours = new();

        List<int> neighbourIndexes = Neighbours.Keys.ToList();

        foreach (int index in neighbourIndexes)
        {
            FilterNeighbourBorders(index, targetSize);

            if (Neighbours[index].Count == 0)
            {
                Neighbours.Remove(index);
                outRemovedNeighbours.Add(index);
            }
        }
    }

    public void FilterNeighbourBorders(int neighbourIndex, int targetSize)
    {
        List<BorderGroup> groups = Neighbours[neighbourIndex];
        
        for (int i = groups.Count - 1; i >= 0; i--)
        {
            if (groups[i].Count < targetSize)
                groups.RemoveAt(i);
        }
    }

    public override string ToString()
    {
        string outString = String.Empty;

        foreach (var neighbour in Neighbours)
        {
            outString += (string.Format($" [{neighbour.Key}] "));
        }

        return outString;
    }
}