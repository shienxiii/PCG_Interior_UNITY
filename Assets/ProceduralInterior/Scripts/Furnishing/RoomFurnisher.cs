using System;
using System.Collections.Generic;
using System.Linq;
using ProceduralInterior.Types;
using Unity.VisualScripting;
using UnityEngine;

// Static class used to handle filling the room with Furnishings
namespace ProceduralInterior.FunctionLib
{
    public static class RoomFurnisher
    {
        public static void SampleInterior(Interior interior, RoomTheme theme)
        {
            for (int i = 0; i < interior.Rooms.Count; i++)
            {
                SampleRoom(interior, i, theme);
            }
        }

        public static void SampleRoom(Interior interior, int roomIndex, RoomTheme theme)
        {
            if (!interior || interior.Rooms == null ||
                roomIndex < 0 || roomIndex >= interior.Rooms.Count ||
                !theme)
                return;
            
            
            Room room = interior.Rooms[roomIndex]; // room we're populating
            List<GridSpan> spaces = new List<GridSpan>(room.Spaces); // spaces in the room. make a copy as we'll be modifying the list

            foreach (FurnishingSet set in theme.MainSets)
            {
                
            }

            // go through the main furniture to spawn
            foreach (Furnishing prefab in theme.MainFurnishings)
            {
                if (!prefab) continue;

                SampleRoomForFurnishing(interior, prefab, roomIndex, spaces);
            }
        }

        private static void SampleRoomForSet(Interior interior, FurnishingSet inSet,
                                                int roomIndex, List<GridSpan> spaces)
        {
            
        }

        private static void SampleRoomForFurnishing(Interior interior, Furnishing furnishing, int roomIndex, List<GridSpan> spaces)
        {
            // filter out spaces that are unable to fit the furnishing
            List<SpatialFitInfo> filteredSpaces = SpatialFitInfo.FilterSpacesToFitDimension(spaces, furnishing.BlockSpan);
            
            while (filteredSpaces.Count > 0)
            {
                SpatialFitInfo vars = SamplerHelperFunctions.GetRandomElement(filteredSpaces, interior.FurnishingRandom, true);
                if (TryCreateJobForFurnishing(interior, furnishing, roomIndex, vars))
                    break;
            }
        }

        private static bool TryCreateJobForFurnishing(Interior interior, Furnishing furnishing, int roomIndex,
                                                        SpatialFitInfo spatialFit)
        {
            Sample[,] grid = interior.Grid;
            GridSpan space = spatialFit.Space;

            bool success = false;
            // try every possible FitTransforms until we get a good fitting
            while (spatialFit.FitTransforms.Count > 0 && !success)
            {
                FitTransform fit = SamplerHelperFunctions.GetRandomElement(spatialFit.FitTransforms, interior.FurnishingRandom, true);
                
                List<FurnishingSpawnJob> spawnJobs = TryCreateSpawnJobs(interior, furnishing, spatialFit.Space.Min, in fit);
                
                while (spawnJobs.Count > 0 && !success)
                {
                    FurnishingSpawnJob job = SamplerHelperFunctions.GetRandomElement(spawnJobs, interior.FurnishingRandom, true);
                    success = TryToggleStates(interior, roomIndex, job.Samples);
                    
                    if(success)
                        InteriorObjectPool.AddSpawnJob(interior, in job);
                }
            }

            return success;
        }

        private static List<FurnishingSpawnJob> TryCreateSpawnJobs(Interior interior, Furnishing furnishing, Vector2Int spaceMin,
                                                                in FitTransform fit)
        {
            Sample[,] grid = interior.Grid;
            System.Random random = interior.FurnishingRandom;

            FurnishingSpawnJob job = FurnishingSpawnJob.CreateNewJob(furnishing, spaceMin, fit, random);

            // Test for potential overlaps and adjust if overlaps detected
            List<Vector2Int> overlaps = TestForOverlap(grid, job.Samples);
            
            if (overlaps.Count > 0)
                // Get all potential spawn point around the overlaps
                return AdjustSpawnPoint(grid, job, new GridSpan(overlaps),
                                        job.SpawnPoint - spaceMin - fit.CenterOffset, fit.MaxOffset);

            return new() { job };
        }

        /// <summary>
        /// Calculated possible points to adjust towards 
        /// </summary>
        /// <param name="grid"></param>
        /// <param name="job"></param>
        /// <param name="overlapSpan"></param>
        /// <param name="inBaseOffset"></param>
        /// <param name="maxOffset"></param>
        /// <returns></returns>
        private static List<FurnishingSpawnJob> AdjustSpawnPoint(Sample[,] grid, FurnishingSpawnJob job, GridSpan overlapSpan,
                                                                    Vector2Int inBaseOffset, Vector2Int maxOffset)
        {
            List<FurnishingSpawnJob> adjustedSpawnPoints = new();

            // compare rotatedSpan with overlapSpan and determine adjustments
            // calculate adjustment required from rotatedSpan to clear overlapSpan
            Vector2Int adjustUp = overlapSpan.Max - job.Span.Min + Vector2Int.one;
            Vector2Int adjustDown = overlapSpan.Min - job.Span.Max - Vector2Int.one;

            int[] xAdjust = { 0, adjustDown.x, adjustUp.x };
            int[] yAdjust = { 0, adjustDown.y, adjustUp.y };

            foreach (int x in xAdjust)
            {
                foreach (int y in yAdjust)
                {
                    Vector2Int adjustMove = new Vector2Int(x, y);
                    
                    //calculate new base offset
                    Vector2Int adjustedOffset = inBaseOffset + adjustMove;
                    
                    // ensure adjusted offset does not go over the maxOffset
                    if(adjustedOffset.x < 0 || adjustedOffset.x > maxOffset.x ||
                       adjustedOffset.y < 0 || adjustedOffset.y > maxOffset.y ||
                       (x == 0 && y == 0))
                        continue;

                    FurnishingSpawnJob newJob = FurnishingSpawnJob.CreateNewJob(in job, adjustMove);
                    
                    if(TestForOverlap(grid, newJob.Samples).Count > 0) continue;

                    adjustedSpawnPoints.Add(newJob);
                }
            }

            return adjustedSpawnPoints;
        }

        /// <summary>
        /// Test a list of samples against a grid to see if any blocking samples are overlapping
        /// with other blocking, reserved and cull_floor samples on the grid
        /// </summary>
        /// <param name="grid">grid to test against</param>
        /// <param name="samples">samples to test</param>
        /// <returns>list of overlapping points</returns>
        private static List<Vector2Int> TestForOverlap(Sample[,] grid, List<SampleTask> samples)
        {
            List<Vector2Int> outOverlaps = new();
            foreach (SampleTask sample in samples)
                if (sample.Flags.IsFlagSet(SampleFlags.BLOCKING))
                {
                    if (!GridParser.IsValidPoint(grid, sample.Point))
                    {
                        outOverlaps.Add(sample.Point);
                        continue;
                    }
                    
                    Sample target = grid[sample.Point.x, sample.Point.y];

                    if (target == null || target.IsAnyFlagSet(SampleFlags.BLOCKING | SampleFlags.RESERVED | SampleFlags.CULL_FLOOR))
                        outOverlaps.Add(sample.Point);
                }

            return outOverlaps;
        }
        
        /// <summary>
        /// Attempt to toggle the states in the provided points and check that points being toggled
        /// will not prevent all the previously and newly reserved points from being reachable
        /// </summary>
        /// <param name="grid"></param>
        /// <param name="roomIndex"></param>
        /// <param name="samples"></param>
        /// <returns></returns>
        private static bool TryToggleStates(Interior interior, int roomIndex, List<SampleTask> samples)
        {
            if (interior == null) return false;

            Sample[,] grid = interior.Grid;
            Room room = interior.Rooms[roomIndex];
            
            // cache for points 
            List<Vector2Int> points = new(samples.Count);
            List<SampleFlags> prevFlags = new(samples.Count);
            List<Vector2Int> reserved = room.Reserved.ToList();

            foreach (SampleTask s in samples)
            {
                if (!GridParser.IsValidPoint(grid, s.Point)) continue;   
                
                Sample sample = grid[s.Point.x, s.Point.y];
                if(sample == null || sample.RoomIndex != roomIndex) continue;
                
                if(s.Flags.IsFlagSet(SampleFlags.RESERVED))
                    reserved.Add(s.Point);
                
                points.Add(s.Point);
                prevFlags.Add(sample.Flags);
                
                sample.AddFlag(s.Flags);
            }

            // Compile all reserved samples to a reserved samples to a hashset to check reachability
            bool allPointsReachable = GridParser.TestPointReachability(grid, reserved);
            
            if(!allPointsReachable)
                for(int i = 0; i < points.Count; i++)
                    grid[points[i].x, points[i].y].OverrideFlag(prevFlags[i]);
            
            if(allPointsReachable)
                room.AddReservedSamples(reserved);
            
            return allPointsReachable;
        }
        
    }
}
