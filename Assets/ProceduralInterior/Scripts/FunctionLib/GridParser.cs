using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ProceduralInterior.Types;

namespace ProceduralInterior.FunctionLib
{
    public static class GridParser
    {
        /// <summary>
        /// Parse the given grid with a list of samples to ensure
        /// they match the given roomIndex and match one of the provided states
        /// </summary>
        /// <param name="grid">grid to parse</param>
        /// <param name="whitelist">sample point to parse</param>
        /// <param name="roomIndex">room index to match</param>
        /// <param name="inFlags">states to match</param>
        /// <returns>false if any mismatch is detected, true if all check passed</returns>
        public static bool MatchSampleStates(Sample[,] grid, List<Vector2Int> whitelist,
                                                    int roomIndex, SampleFlags inFlags)
        {
            if (grid == null || whitelist == null) return false;

            foreach (Vector2Int point in whitelist)
            {
                // check if within grid and not null
                if (!IsValidPoint(grid, point)) return false;

                Sample sample = grid[point.x, point.y];

                if (sample.RoomIndex != roomIndex || !sample.IsAnyFlagSet(inFlags)) return false;
            }
            
            return true;
        }

        /// <summary>
        /// Test that all points are reachable from a given point using flood fill
        /// </summary>
        /// <param name="grid">the grid to parse</param>
        /// <param name="inPoints">points to look for</param>
        /// <param name="start">starting point to to spread our search from</param>
        /// <returns>whether all point are confirmed to be reachable</returns>
        public static bool TestPointReachability(Sample[,] grid, List<Vector2Int> inPoints)
        {
            if (grid == null || grid.Length == 0) return false;
            if (inPoints == null || inPoints.Count == 0) return true; // no points to test, so just return true

            HashSet<Vector2Int> remaining = inPoints.ToHashSet();
            HashSet<Vector2Int> visited   = new();
            Queue<Vector2Int> queue       = new();

            // ensure the starting point on the queue is not a blocking point
            for (int i = 0; i < inPoints.Count && queue.Count == 0; i++)
            {
                Vector2Int point = inPoints[i];
                Sample sample = grid[point.x, point.y];

                if (!sample.IsFlagSet(SampleFlags.BLOCKING))
                {
                    remaining.Remove(point);
                    visited.Add(point);
                    queue.Enqueue(point);
                }
            }

            Vector2Int[] directions =
            {
                Vector2Int.up, Vector2Int.down,
                Vector2Int.left, Vector2Int.right
            };

            while (queue.Count > 0 && remaining.Count > 0)
            {
                Vector2Int fromPoint = queue.Dequeue();

                foreach (Vector2Int direction in directions)
                {
                    Vector2Int nextPoint = fromPoint + direction;
                    
                    // if not a valid point or failed to add to visited
                    if (!IsValidPoint(grid, nextPoint) || visited.Contains(nextPoint))
                        continue;
                    
                    Sample prev = grid[fromPoint.x, fromPoint.y];
                    Sample next = grid[nextPoint.x, nextPoint.y];
                    
                    // if both samples are from different room,
                    // only go to next step if both are marked door
                    if(prev.RoomIndex != next.RoomIndex)
                        if(!prev.IsFlagSet(SampleFlags.DOOR) || !next.IsFlagSet(SampleFlags.DOOR))
                            continue;
                    
                    // can mark nextPoint as visited and remove from remaining if valid
                    remaining.Remove(nextPoint);
                    visited.Add(nextPoint);
                    
                    // test whether we can queue nextPoint to check its neighbour
                    if (next.IsFlagSet(SampleFlags.BLOCKING))
                        if(!next.IsFlagSet(SampleFlags.PATH))
                            continue;

                    queue.Enqueue(nextPoint);
                }
            }
            
            return remaining.Count == 0;
        }

        /// <summary>
        /// Parse a chunk of sample to a bool matrix based off a
        /// given GridSpan matching the given roomIndex and SampleStates.
        /// </summary>
        /// <param name="grid">the grid to extract from</param>
        /// <param name="span">the span to extract from the grid</param>
        /// <param name="matchCount">number of true in the return matrix</param>
        /// <param name="roomIndex">room index to match</param>
        /// <param name="inFlags">flags to be matched, only 1 needs to match</param>
        /// <param name="outFlags">flags to filter out</param>
        /// <returns>matrix of bool indicating the samples matching the given conditions</returns>
        public static bool[,] ExtractSpanWithConditions(Sample[,] grid, GridSpan span, out int matchCount,
            int roomIndex, SampleFlags inFlags = SampleFlags.FREE, SampleFlags outFlags = SampleFlags.FREE)
        {
            matchCount = 0;

            if (grid == null || !IsPointWithinGrid(grid, span.Min) || !IsPointWithinGrid(grid, span.Max))
                return null;

            Vector2Int start = span.Min;
            Vector2Int dim = span.GetDimension();
            bool[,] matrix = new bool[dim.x, dim.y];

            for (int x = 0; x < dim.x; x++)
            {
                for (int y = 0; y < dim.y; y++)
                {
                    Sample sample = grid[start.x + x, start.y + y];
                    if (sample == null) continue;
                    
                    bool outFlagFound = outFlags != SampleFlags.FREE && sample.IsAnyFlagSet(outFlags);

                    if (sample.RoomIndex == roomIndex &&
                        sample.IsAnyFlagSet(inFlags) && !outFlagFound)
                    {
                        matrix[x, y] = true;
                        matchCount++;
                    }
                }
            }

            return matrix;
        }
        
        /// <summary>
        /// Parse a chunk of sample to a bool matrix based off a
        /// given GridSpan matching the given roomIndex and filter out
        /// any samples with the given out flags
        /// </summary>
        /// <param name="grid">the grid to extract from</param>
        /// <param name="span">the span to extract from the grid</param>
        /// <param name="matchCount">number of true in the return matrix</param>
        /// <param name="roomIndex">room index to match</param>
        /// <param name="outFlags">flags to filter out</param>
        /// <returns>matrix of bool indicating the samples matching the given conditions</returns>
        public static bool[,] ExtractSpanWithFilter(Sample[,] grid, GridSpan span, out int matchCount,
            int roomIndex, SampleFlags outFlags = SampleFlags.FREE)
        {
            matchCount = 0;

            if (grid == null || !IsPointWithinGrid(grid, span.Min) || !IsPointWithinGrid(grid, span.Max))
                return null;

            Vector2Int start = span.Min;
            Vector2Int dim = span.GetDimension();
            bool[,] matrix = new bool[dim.x, dim.y];

            for (int x = 0; x < dim.x; x++)
            {
                for (int y = 0; y < dim.y; y++)
                {
                    Sample sample = grid[start.x + x, start.y + y];
                    if (sample == null) continue;
                    
                    bool outFlagFound = outFlags != SampleFlags.FREE && sample.IsAnyFlagSet(outFlags);

                    if (sample.RoomIndex == roomIndex && !outFlagFound)
                    {
                        matrix[x, y] = true;
                        matchCount++;
                    }
                }
            }

            return matrix;
        }

        /// <summary>
        /// Calculate and return the area of the largest rectangle found in the bool matrix
        /// and pass the GridSpan which holds the indexes of making up the rectangle
        /// </summary>
        /// <param name="matrix"></param>
        /// <param name="outRect"></param>
        /// <returns>area of rectangle</returns>
        public static int GetLargestRectangleInMatrix(bool[,] matrix, out GridSpan outRect)
        {
            outRect = default;

            if (matrix == null || matrix.Length == 0) return 0;
            
            int maxArea = 0;
            int maxX = matrix.GetLength(0);
            int maxY = matrix.GetLength(1);

            // Evaluating grid using a combination of histogram and Monotonic Stack Algorithm
            int[] hist = new int[maxX];

            // Parsing from Y to X axis to make it easier to mentally visualize
            for (int y = 0; y < maxY; y++)
            {
                // update the histogram on every height(Y)
                for (int x = 0; x < maxX; x++)
                    hist[x] = matrix[x, y] ? hist[x] + 1 : 0;

                // evaluate the histogram using Monotonic Stack Algorithm
                Vector2Int rectDim = LargestRectangleOfHistogram(hist, out int startX);

                if (rectDim.x <= 0 || rectDim.y <= 0)
                    continue;

                // find the starting and end point on the rectangle
                Vector2Int rectStart = new Vector2Int(startX, y - rectDim.y + 1);
                Vector2Int rectEnd = new Vector2Int(startX + rectDim.x - 1, y);

                GridSpan rect = new GridSpan(rectStart, rectEnd);
                int area = rect.GetArea();

                if (area > maxArea)
                {
                    maxArea = area;
                    outRect = rect;
                }
            }

            return maxArea;
        }
        
        /// <summary>
        /// Takes in and finds the largest rectangle in a histogram as well as the starting index.
        /// Note this function uses the Monotonic Stack Algorithm.
        /// </summary>
        /// <param name="histogram">the histogram to be evaluated</param>
        /// <param name="startIndex">starting index of the largest rectangle</param>
        /// <returns>The dimension of the largest rectangle</returns>
        private static Vector2Int LargestRectangleOfHistogram(int[] histogram, out int startIndex)
        {
            startIndex = 0;
            if (histogram == null || histogram.Length == 0)
                return Vector2Int.zero;

            Stack<int> stack = new Stack<int>();

            int maxArea = 0;
            int maxWidth = 0;
            int maxHeight = 0;

            int count = histogram.Length;

            // Iterate through all bars plus an extra virtual boundary (height 0) 
            // to flush out remaining elements in the stack at the end.
            for (int i = 0; i <= count; i++)
            {
                // The height of the current bar (0 if we reached the virtual end)
                int currentHeight = (i == count) ? 0 : histogram[i];

                while (stack.Count > 0 && currentHeight <= histogram[stack.Peek()])
                {
                    int height = histogram[stack.Pop()];
                    int width = stack.Count == 0 ? i : i - stack.Peek() - 1;
                    int area = height * width;

                    if (area > maxArea)
                    {
                        maxArea = area;
                        maxWidth = width;
                        maxHeight = height;
                        startIndex = stack.Count == 0 ? 0 : stack.Peek() + 1;
                    }
                }

                if (i < count)
                    stack.Push(i);

            }

            Vector2Int dimension = new Vector2Int(maxWidth, maxHeight);

            return dimension;
        }

        // Check if point is within the given grid
        public static bool IsPointWithinGrid(Sample[,] grid, Vector2Int point)
        {
            return point.x >= 0 &&
                   point.x < grid.GetLength(0) &&
                   point.y >= 0 &&
                   point.y < grid.GetLength(1);
        }

        // Check if point is within the given grid and the value is not null
        public static bool IsValidPoint(Sample[,] grid, Vector2Int point)
        {
            return IsPointWithinGrid(grid, point) &&
                   grid[point.x, point.y] != null;
        }
    }
}