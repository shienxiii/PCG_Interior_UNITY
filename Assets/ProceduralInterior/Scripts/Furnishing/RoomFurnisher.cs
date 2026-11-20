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
                
                List<FurnishingSample> samples = TryCalculateSpawnPoint(grid, furnishing, fitVars.Space.Min, in fit, interior.FurnishingRandom, interior, roomIndex);

                Debug.LogWarning("Pass");
                // Final check: Check that the path to be taken will not block any path of the reserved or blocking reserved sample point 
                bool canSpawn = TryToggleStates(interior, roomIndex, samples);

                Debug.LogWarning($"try spawn {canSpawn}");


                break;
            }

            return true;
        }

        private static List<FurnishingSample> TryCalculateSpawnPoint(Sample[,] grid, FurnishingBase furnishing, Vector2Int spaceMin,
                                                    in FitTransform fit, System.Random random, Interior interior, int roomIndex)
        {
            GridSpan rotatedSpan = GridMathLibrary.RotateSpan(fit.YRotation, furnishing.BlockSpan);
            
            // calculate the offset to spawn relative to the space
            Vector2Int maxOffset = fit.MaxOffset;
            Vector2Int baseOffset = new Vector2Int(random.Next(maxOffset.x + 1), random.Next(maxOffset.y + 1));
            
            // calculate the offset to spawn relative to the grid
            Vector2Int gridOffset = spaceMin + baseOffset;
            
            // calculate where the (0,0) of the furniture will be located
            Vector2Int spawnPoint = gridOffset + (rotatedSpan.Min * -1);
            
            List<FurnishingSample> samples = furnishing.GetSamplesRotateAndOffset(fit.YRotation, spawnPoint);

            // Test for potential overlaps and adjust if overlaps detected
            List<Vector2Int> overlaps = TestForOverlap(grid, samples);
            if (overlaps.Count > 0)
            {
                // offset rotatedSpan to spawnPoint
                rotatedSpan.ApplyOffset(spawnPoint);
                // get the span of the overlap
                GridSpan overlapSpan = new GridSpan(overlaps);

                // Get all potential spawn point around the overlaps
                List<KeyValuePair<Vector2Int, List<FurnishingSample>>> adjustedSpawnPoints =
                    AdjustFurnishingAroundOverlap(grid, spawnPoint, spaceMin,
                                                    furnishing, fit.YRotation,
                                                    rotatedSpan, overlapSpan,
                                                    baseOffset, maxOffset);
                
                Debug.Log($"overlap found, adjusted to {adjustedSpawnPoints.Count} possible points");

                // Temporary
                foreach (var adjusted in adjustedSpawnPoints)
                    TryToggleStates(interior, roomIndex, adjusted.Value);
            }

            return samples;
        }

        private static List< KeyValuePair<Vector2Int, List <FurnishingSample>> > AdjustFurnishingAroundOverlap(Sample[,] grid, Vector2Int spawnPoint, Vector2Int spaceMin,
                                                            FurnishingBase furnishing, int yRotation,
                                                            GridSpan rotatedFurnishingSpan, GridSpan overlapSpan, 
                                                            Vector2Int baseOffset, Vector2Int maxOffset)
        {
            List< KeyValuePair<Vector2Int, List <FurnishingSample>> > adjustedSpawnPoints = new();
                
            // adjust min and max for rotated span to be compared to overlapSpan
            rotatedFurnishingSpan.ApplyOffset(spawnPoint);

            // compare rotatedSpan with overlapSpan and determine adjustments
            // calculate adjustment required from rotatedSpan to clear overlapSpan
            Vector2Int adjustA = overlapSpan.Min - rotatedFurnishingSpan.Max - Vector2Int.one;
            Vector2Int adjustB = overlapSpan.Max - rotatedFurnishingSpan.Min + Vector2Int.one;

            int[] xAdjust = { baseOffset.x, baseOffset.x + adjustA.x, baseOffset.x + adjustB.x };
            int[] yAdjust = { baseOffset.y, baseOffset.y + adjustA.y, baseOffset.y + adjustB.y };

            foreach (int x in xAdjust)
            {
                // make sure adjusted x is still within maxOffset
                if (x < 0 || x > maxOffset.x) continue;
                foreach (int y in yAdjust)
                {
                    // make sure adjusted y is still within max offset
                    if (y < 0 || y > maxOffset.y) continue;

                    // no need to check when both are not adjusted 
                    if (x == baseOffset.x && y == baseOffset.y) continue;

                    // new gridOffset
                    Vector2Int gridOffset = spaceMin + new Vector2Int(x, y);
                    // update spawnPoint
                    spawnPoint = gridOffset + (rotatedFurnishingSpan.Min * -1);

                    List<FurnishingSample> samples = furnishing.GetSamplesRotateAndOffset(yRotation, spawnPoint);
                    
                    // TODO: Check samples are all within grid

                    if (TestForOverlap(grid, samples).Count > 0)
                        adjustedSpawnPoints.Add(new(spawnPoint, samples.ToList()));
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
        private static List<Vector2Int> TestForOverlap(Sample[,] grid, List<FurnishingSample> samples)
        {
            List<Vector2Int> outOverlaps = new();
            foreach (FurnishingSample sample in samples)
                if (sample.Flags.IsFlagSet(SampleFlags.BLOCKING))
                {
                    if (!GridParser.IsValidPoint(grid, sample.Point)) continue;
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
