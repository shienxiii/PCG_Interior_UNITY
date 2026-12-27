using System;
using System.Collections.Generic;
using ProceduralInterior;
using ProceduralInterior.FunctionLib;
using ProceduralInterior.Types;
using UnityEngine;

public static class BorderSampler
{
    public static void SampleBorders(Interior interior, out RoomBorders[] outRoomBorders)
    {
        if (!interior || interior.Grid == null || interior.Rooms == null || interior.Rooms.Count == 0)
        {
            outRoomBorders = Array.Empty<RoomBorders>();
            return;
        }
        
        outRoomBorders = new RoomBorders[interior.Rooms.Count];
        for (int i = 0; i < outRoomBorders.Length; i++)
            outRoomBorders[i] = new();


        Sample[,] grid = interior.Grid;
        List<Border> borders = interior.Borders;
        
        // Checks not needed as calling function should have done all the required checks
        int maxX = grid.GetLength(0);
        int maxY = grid.GetLength(1);
        
        for (int x = 0; x < maxX; x++)
        {
            for (int y = 0; y < maxY; y++)
            {
                Vector2Int posA = new Vector2Int(x, y);
                int indexA = GridParser.IsValidPoint(grid, posA) ? grid[x, y].RoomIndex : -1;
                KeyValuePair<int, Vector2Int> roomA = new(indexA, posA);
                
                // ReSharper disable once InvalidXmlDocComment
                /** Grid Guide
                 *  tl---tr    
                 *  |    |
                 *  bl---br
                 */
                    
                Vector3 tl = interior.GridPointToWorldPoint(x, y + 1, false); // top left
                Vector3 br = interior.GridPointToWorldPoint(x + 1, y, false); // bottom right
                Vector3 tr = interior.GridPointToWorldPoint(x + 1, y + 1, false); //top right
                
                ParseForBorder(grid, new Vector3Range(br, tr), roomA, new Vector2Int(x + 1, y), borders, outRoomBorders);
                ParseForBorder(grid, new Vector3Range(tl, tr), roomA, new Vector2Int(x, y + 1), borders, outRoomBorders);

                if (x == 0 || y == 0)
                {
                    Vector3 bl = interior.GridPointToWorldPoint(x, y, false);
                    
                    if (x == 0) ParseForBorder(grid, new Vector3Range(bl, tl), roomA, new Vector2Int(x - 1, y), borders, outRoomBorders);
                    if (y == 0) ParseForBorder(grid, new Vector3Range(bl, br), roomA, new Vector2Int(x, y - 1), borders, outRoomBorders);
                }
            }
        }

        // Clean up rooms
        SanitizeRoomBorders(borders, outRoomBorders);
    }
    
    // Test if there is a border between 2 sample points and create the border
    private static void ParseForBorder(Sample[,] grid, in Vector3Range endPoints, KeyValuePair<int, Vector2Int> roomA,
                                        Vector2Int posB, List<Border> borders, RoomBorders[] rooms)
    {
        int indexA = roomA.Key;
        int indexB = GridParser.IsValidPoint(grid, posB) ? grid[posB.x, posB.y].RoomIndex : -1;

        if (indexA == indexB) return;
        
        KeyValuePair<int, Vector2Int> roomB = new(indexB, posB);
        
        if (roomA.Key > -1 && indexB > -1)
            Debug.Log($"{grid[posB.x, posB.y].RoomIndex == indexB} && {grid[roomA.Value.x, roomA.Value.y].RoomIndex == roomA.Key}");
        else if(indexB == -1)
            Debug.Log($"{grid[roomA.Value.x, roomA.Value.y].RoomIndex == roomA.Key}");
        else
            Debug.Log($"{grid[posB.x, posB.y].RoomIndex == indexB}");

        Border newBorder = new(roomA, roomB, endPoints);

        int borderIndex = borders.Count;
        borders.Add(newBorder);

        void SetBorder(KeyValuePair<int, Vector2Int> from, KeyValuePair<int, Vector2Int> to)
        {
            Vector2Int pos = from.Value;
            grid[pos.x, pos.y].AddFlag(SampleFlags.WALL);
            rooms[from.Key].AddBorder(to.Key, borderIndex, newBorder);
        }
            
        // add reference to the sample in the rooms
        if (indexA >= 0) SetBorder(roomA, roomB);
        if (indexB >= 0) SetBorder(roomB, roomA);
    }

    public static void FilterRoomConnectionForDoorSize(RoomBorders[] inRoomBorders, int doorSize)
    {
        // TODO: For now assume everything will always work out okay
        for (int i = 0; i < inRoomBorders.Length; i++)
        {
            RoomBorders current = inRoomBorders[i];

            current.FilterNeighboursByBorderSize(doorSize, out List<int> removed);

            foreach (int remove in removed)
                inRoomBorders[remove].Neighbours.Remove(i);
        }
    }

    private static void SanitizeRoomBorders(List<Border> bordersList, RoomBorders[] inRoomBorders)
    {
        for(int i = 0; i < inRoomBorders.Length; i++)
        {
            RoomBorders room = inRoomBorders[i];

            foreach (var neighbour in room.Neighbours)
                SortAndSplitBorderGroup(bordersList, neighbour.Value);
        }
    }
    
    /// <summary>
    /// Go through the border groups and sort it. If the borders aren't continuous, split it
    /// </summary>
    /// <param name="bordersList"></param>
    /// <param name="roomBorders"></param>
    private static void SortAndSplitBorderGroup(List<Border> bordersList, List<BorderGroup> inBorderGroups)
    {
        if (bordersList == null || inBorderGroups == null) return;

        for (int i = inBorderGroups.Count - 1; i >= 0; i--)
        {
            BorderGroup borderGroup = inBorderGroups[i];
            if(borderGroup == null || borderGroup.Count == 0) continue;
            
            List<int> borders = borderGroup.Borders;

            // sort the border 
            if(borderGroup.Direction == Vector2Int.right)
                borders.Sort((a, b) => bordersList[a].Start.x.CompareTo(bordersList[b].Start.x));
            else
                borders.Sort((a, b) => bordersList[a].Start.z.CompareTo(bordersList[b].Start.z));

            // ensure border is continuous, otherwise split it
            int end = borders[0];
            List<int> cache = new() { end }; // cache to be consumed when creating new BorderGroup
            
            for(int n = 1; n < borders.Count; n++)
            {
                int newEnd = borders[n];

                if (!CustomVectorMath.EqualWithTolerance(bordersList[end].End, 
                        bordersList[newEnd].Start))
                {
                    // create new border group with
                    inBorderGroups.Add(new BorderGroup(cache, borderGroup.Direction, borderGroup.Linearity));
                    cache = new();
                }

                cache.Add(newEnd);
                end = newEnd;
            }

            if (cache.Count != borders.Count)
            {
                // this means a split has happened, the the final border group and remove the current border group
                inBorderGroups.Add(new BorderGroup(cache, borderGroup.Direction, borderGroup.Linearity));
                inBorderGroups.RemoveAt(i);
            }
        }
    }
}
