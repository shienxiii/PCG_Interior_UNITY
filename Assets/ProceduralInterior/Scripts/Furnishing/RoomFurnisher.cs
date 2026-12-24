using System.Collections.Generic;
using System.Linq;
using ProceduralInterior.Types;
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

            // go through the main furniture to spawn
            foreach (Furnishing prefab in theme.MainFurnishings)
            {
                if (!prefab) continue;

                SampleRoomForFurnishing(interior, prefab, roomIndex, spaces);
            }
        }
        
        private static void SampleRoomForFurnishing(Interior interior, Furnishing furnishing, int roomIndex, List<GridSpan> spaces)
        {
            // filter out spaces that are unable to fit the furnishing
            List<SpatialFitInfo> filteredSpaces = SpatialFitInfo.FilterSpacesToFitSpan(spaces, furnishing.BlockSpan);
            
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
            GridSpan space = spatialFit.Space;

            bool success = false;
            // try every possible FitTransforms until we get a good fitting
            while (spatialFit.FitTransforms.Count > 0 && !success)
            {
                FitTransform fit = SamplerHelperFunctions.GetRandomElement(spatialFit.FitTransforms, interior.FurnishingRandom, true);
                
                List<FurnishingSpawnJob> spawnJobs = TryCreateSpawnJobs(interior, furnishing, space.Min, in fit);
                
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
        /// <param name="inTasks"></param>
        /// <returns></returns>
        private static bool TryToggleStates(Interior interior, int roomIndex, List<SampleTask> inTasks)
        {
            if (interior == null) return false;

            Sample[,] grid = interior.Grid;
            Room room = interior.Rooms[roomIndex];
            
            // cache for points 
            List<Vector2Int> points = new(inTasks.Count);
            List<SampleFlags> prevFlags = new(inTasks.Count);
            List<Vector2Int> reserved = new();

            foreach (SampleTask task in inTasks)
            {
                if (!GridParser.IsValidPoint(grid, task.Point)) continue;   
                
                Sample sample = grid[task.Point.x, task.Point.y];
                if(sample == null || sample.RoomIndex != roomIndex) continue;
                
                if(task.Flags.IsFlagSet(SampleFlags.RESERVED))
                    reserved.Add(task.Point);
                
                points.Add(task.Point);
                prevFlags.Add(sample.Flags);
                
                sample.AddFlag(task.Flags);
            }

            // Compile all reserved samples to a reserved samples to a hashset to check reachability
            List<Vector2Int> allReserved = SamplerHelperFunctions.MergeCollectionsToList(room.Reserved, reserved);
            bool allPointsReachable = GridParser.TestPointReachability(grid, allReserved);
            
            if(!allPointsReachable) // revert if some reserved points are unreachable
                for(int i = 0; i < points.Count; i++)
                    grid[points[i].x, points[i].y].OverrideFlag(prevFlags[i]);
            else
                room.AddReservedSamples(reserved);
            
            return allPointsReachable;
        }
        
    }
}
