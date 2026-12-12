using System;
using System.Collections.Generic;
using ProceduralInterior;
using ProceduralInterior.FunctionLib;
using ProceduralInterior.Types;
using UnityEngine;

public static class BorderSampler
{
    public static void SampleBorders(Interior interior, out List<Border> borders, out RoomBorders[] rooms)
    {
        borders = new();
        
        if (!interior || interior.Grid == null || interior.Rooms == null || interior.Rooms.Count == 0)
        {
            rooms = Array.Empty<RoomBorders>();
            return;
        }
        
        rooms = new RoomBorders[interior.Rooms.Count];
        for (int i = 0; i < rooms.Length; i++)
            rooms[i] = new();


        Sample[,] grid = interior.Grid;
        // Checks not needed as calling function should have done all the required checks
        int maxX = grid.GetLength(0);
        int maxY = grid.GetLength(1);

        /// The checks done here will ensure no duplicate border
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
                
                ParseForBorder(grid, new Vector3Range(br, tr), roomA, new Vector2Int(x + 1, y), borders, rooms);
                ParseForBorder(grid, new Vector3Range(tl, tr), roomA, new Vector2Int(x, y + 1), borders, rooms);

                if (x == 0 || y == 0)
                {
                    Vector3 bl = interior.GridPointToWorldPoint(x, y, false);
                    
                    if (x == 0) ParseForBorder(grid, new Vector3Range(bl, tl), roomA, new Vector2Int(x - 1, y), borders, rooms);
                    if (y == 0) ParseForBorder(grid, new Vector3Range(bl, br), roomA, new Vector2Int(x, y - 1), borders, rooms);
                }
            }
        }

    }
    
    // Test if there is a border between 2 sample points and create the border
    private static void ParseForBorder(Sample[,] grid, in Vector3Range endPoints, KeyValuePair<int, Vector2Int> roomA,
                                        Vector2Int posB, List<Border> borders, RoomBorders[] rooms)
    {
        int indexA = roomA.Key;
        int indexB = GridParser.IsValidPoint(grid, posB) ? grid[posB.x, posB.y].RoomIndex : -1;

        if (indexA == indexB) return;
        
        KeyValuePair<int, Vector2Int> roomB = new(indexB, posB);
            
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

    /// <summary>
    /// 
    /// </summary>
    /// <param name="bordersList"></param>
    /// <param name="roomBorders"></param>
    public static void SortRoomBorder(List<Border> bordersList, List<int> roomBorders)
    {
        
    }
}
