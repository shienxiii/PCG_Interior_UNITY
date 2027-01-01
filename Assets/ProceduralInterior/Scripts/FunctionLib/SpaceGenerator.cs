using System.Collections.Generic;
using ProceduralInterior.Types;
using UnityEngine;

namespace ProceduralInterior.FunctionLib
{
    public static class SpaceGenerator
    {
        public static void CalculateSpacesInSpan(Interior interior, int roomIndex)
        {
            if (interior.Grid == null || roomIndex < 0 || roomIndex >= interior.Rooms.Count) return;
            
            Sample[,] grid = interior.Grid;
            Room room = interior.Rooms[roomIndex];
            GridSpan span = room.Span;

            bool[,] subGrid = GridParser.ExtractSpanWithFilter(grid, span, out int remaining, roomIndex, SampleFlags.CULL_FLOOR);
            
            while (remaining > 0)
            {
                int area = GridParser.GetLargestRectangleInMatrix(subGrid, out GridSpan rect);
                
                // something went horribly wrong if area return 0
                if (area == 0) break;
                
                // set blocks covered by rect to false 
                ArrayOperatorFunctions.MutateBlockOn2DArray(subGrid, false, rect.Min.x, rect.Max.x, rect.Min.y, rect.Max.y);
                
                // restore the offset to interior relative
                rect.Min += span.Min;
                rect.Max += span.Min;
                
                room.Spaces.Add(CreateRoomSpace(rect, room.Walls));
                remaining -= area;

            }
        }
        
        
        public static RoomSpace CreateRoomSpace(in GridSpan inSpan, List<Wall> inWalls)
        {
            List<SpaceWallInfo> walls = new();
            
            // Get all wall samples included in this span
            for(int i = 0; i < inWalls.Count; i++)
            {
                List<Vector2Int> samples = inWalls[i].FilterWithinSpan(inSpan);
                if(samples.Count > 0)
                    walls.Add(new SpaceWallInfo(samples, i));
            }

            return new RoomSpace(inSpan, walls);
        }
    }
}