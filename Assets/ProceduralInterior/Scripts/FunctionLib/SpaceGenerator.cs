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
            
            bool[,] subGrid = GridParser.ExtractSpanWithConditions(grid, span, out int remaining, roomIndex,
                                SampleFlags.FREE, SampleFlags.RESERVED | SampleFlags.BLOCKING | SampleFlags.CULL_FLOOR);
            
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
                
                room.Spaces.Add(new RoomSpace(rect));
                remaining -= area;

            }
        }
        
        /// <summary>
        /// Parse the given grid within the context of a given span and generate space information
        /// while ensuring all the samples in a space matches the given conditions.
        /// </summary>
        /// <param name="grid">grid to be parsed from</param>
        /// <param name="span">span within the grid to parse</param>
        /// <param name="outSpaces">the list to add all the calculated spaces to</param>
        /// <param name="roomIndex">room index to match</param>
        /// <param name="inFlags">flags to be matched, only 1 needs to match</param>
        /// <param name="outFlags">flags to filter out</param>
        public static void CalculateSpacesInSpan(Sample[,] grid, GridSpan span, List<GridSpan> outSpaces, int roomIndex,
                                                    SampleFlags inFlags = SampleFlags.FREE, SampleFlags outFlags = SampleFlags.CULL_FLOOR)
        {
            if (grid == null || outSpaces == null || roomIndex < 0) return;

            bool[,] subGrid = GridParser.ExtractSpanWithConditions(grid, span, out int remaining,
                                                                    roomIndex, inFlags, outFlags);
            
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
                outSpaces.Add(rect);
                remaining -= area;

            }
        }
    }
}