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
            rooms = new RoomBorders[0];
            return;
        }
        
        rooms = new RoomBorders[interior.Rooms.Count];
        
        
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
                KeyValuePair<int, Vector2Int> roomA = new KeyValuePair<int, Vector2Int>(indexA, posA);
                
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
                ParseForBorder(grid, new Vector3Range(tl, tr), roomA, new Vector2Int(x + 1, y), borders, rooms);

                if (x == 0 || y == 0)
                {
                    Vector3 bl = interior.GridPointToWorldPoint(x, y, false);
                        
                    //if (x == 0) ParseForBorder(interior, new Vector3Range(bl, tl), roomA, currentSample, new Vector2Int(x - 1, z), borders);
                    ParseForBorder(grid, new Vector3Range(bl, tl), roomA, new Vector2Int(x + 1, y), borders, rooms);
                    //if (z == 0) ParseForBorder(interior, new Vector3Range(bl, br), roomA, currentSample, new Vector2Int(x, z - 1), borders);
                    ParseForBorder(grid, new Vector3Range(bl, br), roomA, new Vector2Int(x + 1, y), borders, rooms);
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
        
        KeyValuePair<int, Vector2Int> roomB = new KeyValuePair<int, Vector2Int>(indexB, posB);
            
        Border newBorder = new Border(roomA, roomB, endPoints);

        int borderIndex = borders.Count;
        borders.Add(newBorder);

        void SetBorder(KeyValuePair<int, Vector2Int> from, KeyValuePair<int, Vector2Int> to)
        {
            Vector2Int pos = from.Value;
            grid[pos.x, pos.y].AddFlag(SampleFlags.WALL);
            rooms[from.Key].AddBorder(to.Key, borderIndex);
        }
            
        // add reference to the sample in the rooms
        if (indexA >= 0) SetBorder(roomA, roomB);
        if (indexB >= 0) SetBorder(roomB, roomA);
    }
}
