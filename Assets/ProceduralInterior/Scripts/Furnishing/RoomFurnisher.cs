using System;
using System.Collections.Generic;
using System.Linq;
using ProceduralInterior.Types;
using UnityEngine;

// Static class used to handle filling the room 
namespace ProceduralInterior.FunctionLib
{
    public static class RoomFurnisher
    {
        public static void FurnishInterior(Interior interior, RoomTheme theme)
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
            
            
            System.Random random = interior.FurnishingRandom; // The random stream for furnishing
            Room room = interior.Rooms[roomIndex]; // room we're populating
            List<GridSpan> spaces = new List<GridSpan>(room.Spaces); // spaces in the room. make a copy as we'll be modifying the list
            
            bool reachable = GridParser.ArePointsReachable(interior.Grid, roomIndex, room.Reserved.ToHashSet());
            Debug.Log($"Start sampling room {roomIndex} : {room.Reserved.Count} exit(s) reachable={reachable}");
            
            // go through the main furniture to spawn
            foreach (FurnishingBase prefab in theme.Main)
            {
                if (!prefab) continue;

                SampleRoomForFurnishing(interior, prefab, roomIndex, spaces);
            }
        }

        private static void SampleRoomForFurnishing(Interior interior, FurnishingBase furnishing, int roomIndex, List<GridSpan> spaces)
        {
            Debug.LogWarning("SampleRoomForFurnishing");
            
            // all previous steps should have ensured everything is valid at this stage
            Sample[,] grid = interior.Grid;
            Room room = interior.Rooms[roomIndex];
            
            // filter out spaces that are unable to fit the furnishing
            List<FitVariables> filteredSpaces = FitVariables.FilterSpacesToFitDimension(spaces, furnishing.BlockSpan);

            
            while (filteredSpaces.Count > 0)
            {
                FitVariables vars = SamplerHelperFunctions.GetRandomElement(filteredSpaces, interior.FurnishingRandom, true);
                if (SampleSpaceForFurnishing(interior, furnishing, roomIndex, vars))
                    break;


                /*FurnishingBase instance = TrySpawnInSpace(interior, inRoomIndex, inPrefab, inAvailableSpaces[key], validSpaces[key], interior.FurnishingRandom);
                
                if (instance != null)
                {
                    List<GridSpan> remainingSpaces = new();

                    SpaceGenerator.CalculateSpacesInSpan(interior.Grid, inAvailableSpaces[key], remainingSpaces, inRoomIndex,
                        SampleFlags.FREE, SampleFlags.BLOCKING | SampleFlags.CULL_FLOOR);

                    // remove the space used from availableSpaces
                    inAvailableSpaces.RemoveAt(key);
                
                    // add remainingSpaces to availableSpaces
                    inAvailableSpaces.AddRange(remainingSpaces);
                
                    return instance;
                }*/
            }
        }

        private static bool SampleSpaceForFurnishing(Interior interior, FurnishingBase furnishing, int roomIndex,
                                                        FitVariables fitVars)
        {
            Sample[,] grid = interior.Grid;
            GridSpan space = fitVars.Space;
            
            // try every possible FitTransforms until we get a good fitting
            while (fitVars.FitTransforms.Count > 0)
            {
                FitTransform fit = SamplerHelperFunctions.GetRandomElement(fitVars.FitTransforms, interior.FurnishingRandom, true);
                
                List<FurnishingSample> samples = TryCalculateSpawnPoint(grid, furnishing, fitVars.Space.Min, in fit, interior.FurnishingRandom);

                Debug.LogWarning("Pass");
                // Final check: Check that the path to be taken will not block any path of the reserved or blocking reserved sample point 
                bool canSpawn = TryToggleStates(interior, roomIndex, samples);

                Debug.LogWarning($"try spawn {canSpawn}");


                break;
            }

            return true;
        }

        private static List<FurnishingSample> TryCalculateSpawnPoint(Sample[,] grid, FurnishingBase furnishing, Vector2Int spaceMin,
                                                    in FitTransform fit, System.Random random)
        {
            // calculate the offset to spawn relative to the space
            Vector2Int maxWiggleSpace = fit.WiggleSpace + Vector2Int.one;
            Vector2Int offset = new Vector2Int(random.Next(maxWiggleSpace.x), random.Next(maxWiggleSpace.y));
            
            // calculate the offset to spawn relative to the grid
            Vector2Int spawnOffset = spaceMin + offset;
            
            // calculate where the (0,0) of the furniture will be located
            GridSpan rotatedSpan = GridMathLibrary.RotateSpan(fit.YRotation, furnishing.BlockSpan);
            Vector2Int spawnPoint = spawnOffset + (rotatedSpan.Min * -1);
            
            List<FurnishingSample> samples = furnishing.GetSamplesRotateAndOffset(fit.YRotation, spawnPoint);

            // Test for potential overlaps and adjust
            List<Vector2Int> overlaps = new();
            foreach (FurnishingSample sample in samples)
                if (sample.Flags.IsFlagSet(SampleFlags.BLOCKING))
                {
                    Sample target = grid[sample.Point.x, sample.Point.y];

                    if (target == null || target.IsAnyFlagSet(SampleFlags.BLOCKING | SampleFlags.RESERVED | SampleFlags.CULL_FLOOR))
                        overlaps.Add(sample.Point);
                }

            if (overlaps.Count > 0)
            {
                // adjust min and max for rotated span to be compared to overlapSpan
                rotatedSpan.Min += spawnPoint;
                rotatedSpan.Max += spawnPoint;
                
                GridSpan overlapSpan = new GridSpan(overlaps);

                // compare rotatedSpan with overlapSpan and determine adjustments
                // calculate adjustment required from rotatedSpan to clear overlapSpan
                Vector2Int adjustA = overlapSpan.Min - rotatedSpan.Max - Vector2Int.one;
                Vector2Int adjustB = overlapSpan.Max - rotatedSpan.Min + Vector2Int.one;

                int[] xAdjust = { offset.x, offset.x + adjustA.x, offset.x + adjustB.x };
                int[] yAdjust = { offset.y, offset.y + adjustA.y, offset.y + adjustB.y };

                foreach (int x in xAdjust)
                {
                    if (x < 0 || x >= maxWiggleSpace.x) continue;
                    foreach (int y in yAdjust)
                    {
                        if (y < 0 || y >= maxWiggleSpace.y) continue;
                        // no need to compare when both 
                        if (x == 0 && y == 0) continue;
                    }
                }
            }
                // calculate if we can adjust 

            // check if samples to be blocked are overlapping any other samples marked blocking, reserved or cull floor
            // try to adjust if possible
            
            /*for (int i = 0; i < samples.Count && !invalidOverlapFound; i++)
                {
                    FurnishingSample sample = samples[i];
                    
                    // check to make sure blocking samples to not overlap reserved or other blocking samples
                    if (sample.Flags.IsFlagSet(SampleFlags.BLOCKING))
                    {
                        Sample target = grid[sample.Point.x, sample.Point.y];
                    
                        if (target == null || target.IsAnyFlagSet(SampleFlags.BLOCKING | SampleFlags.RESERVED | SampleFlags.CULL_FLOOR))
                            invalidOverlapFound = true;
                    }
                }*/

            return samples;
        }
        
        /// <summary>
        /// Attempt to toggle the states in the provided points and check that points being toggled
        /// will not prevent all the previously and newly reserved points from being reachable
        /// </summary>
        /// <param name="grid"></param>
        /// <param name="roomIndex"></param>
        /// <param name="samples"></param>
        /// <returns></returns>
        private static bool TryToggleStates(Interior interior, int roomIndex, List<FurnishingSample> samples)
        {
            if (interior == null) return false;

            Sample[,] grid = interior.Grid;
            Room room = interior.Rooms[roomIndex];
            
            // cache for points 
            List<Vector2Int> points = new(samples.Count);
            List<SampleFlags> prevFlags = new(samples.Count);
            
            bool b4allPointsReachable = GridParser.ArePointsReachable(grid, roomIndex, room.Reserved.ToHashSet());
            
            foreach (FurnishingSample s in samples)
            {
                Sample sample = grid[s.Point.x, s.Point.y];
                if(sample == null || sample.RoomIndex != roomIndex) continue;
                
                points.Add(s.Point);
                prevFlags.Add(sample.Flags);
                
                sample.AddFlag(s.Flags);
            }

            // Compile all reserved samples to a reserved samples to a hashset to check reachability
            HashSet<Vector2Int> reachablePoints = SamplerHelperFunctions.MergeCollectionsToHashSet(points, room.Reserved);
            bool allPointsReachable = GridParser.ArePointsReachable(grid, roomIndex, reachablePoints);
            
            Debug.Log($"room {roomIndex} {room.Reserved.Count} reserved {b4allPointsReachable} to {allPointsReachable}");
            
            /*if(!allPointsReachable)
                for(int i = 0; i < points.Count; i++)
                    grid[points[i].x, points[i].y].OverrideFlag(prevFlags[i]);*/
            
            return allPointsReachable;
        }
        
    }
}
