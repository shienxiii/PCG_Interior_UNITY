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
            List<FurnishingFitInfo> filteredSpaces = FilterSpacesToFitDimension(spaces, furnishing.BlockSpan.GetDimension());

            
            while (filteredSpaces.Count > 0)
            {
                FurnishingFitInfo fitInfo = SamplerHelperFunctions.GetRandomElement(filteredSpaces, interior.FurnishingRandom, true);
                if (SampleSpaceForFurnishing(interior, furnishing, roomIndex, fitInfo, interior.FurnishingRandom))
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
                                                        FurnishingFitInfo fitInfo, System.Random random)
        {
            Sample[,] grid = interior.Grid;
            GridSpan space = fitInfo.Space;
            
            // try every possible rotation until we found a good point to spawn the furnishing
            while (fitInfo.RotateAndWiggle.Count > 0)
            {
                KeyValuePair<int, Vector2Int> rotateAndWiggle = SamplerHelperFunctions.GetRandomElement(fitInfo.RotateAndWiggle, random, true);

                int yRotation = rotateAndWiggle.Key;
                Vector2Int wiggleSpace = rotateAndWiggle.Value + Vector2Int.one;
                
                // decide the offset to spawn the furniture, add (1, 1) during random.Next as maxValue is exclusive 
                Vector2Int spawnOffset = space.Min + new Vector2Int(random.Next(wiggleSpace.x), random.Next(wiggleSpace.y));
                
                // calculate where the (0,0) of the furniture will be located
                GridSpan rotatedSpan = GridMathLibrary.RotateSpan(yRotation, furnishing.BlockSpan);
                Vector2Int spawnPoint = spawnOffset + (rotatedSpan.Min * -1);
                
                List<FurnishingSample> samples = furnishing.GetSamplesRotateAndOffset(yRotation, spawnPoint);
                
                bool invalidOverlapFound = false;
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

                if (invalidOverlapFound)
                {
                    Debug.LogWarning("Invalid Overlap");
                    return false;
                }
                
                Debug.LogWarning("Pass");
                // Final check: Check that the path to be taken will not block any path of the reserved or blocking reserved sample point 
                bool canSpawn = TryToggleStates(interior, roomIndex, samples);

                Debug.LogWarning($"try spawn {canSpawn}");


                break;
            }

            return true;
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

        /// <summary>
        /// Calculate available wiggle space for the given Furniture in the given space
        /// after a rotation is applied as well as determine the center point offset of
        /// the furniture's Min and Max from the 0,0
        /// </summary>
        /// <param name="prefab">the furniture to test</param>
        /// <param name="space">the space to test</param>
        /// <param name="rotation">the rotation to be applied</param>
        /// <param name="rotatedSpan">Min offset</param>
        /// <returns>the available wiggle space after the rotation</returns>
        private static Vector2Int GetPostRotationSpanAndWiggleSpace(FurnishingBase prefab, GridSpan space, int rotation, out GridSpan rotatedSpan)
        {
            // Calculate the rotated span and determine the centerOffset
            rotatedSpan = GridMathLibrary.RotateSpan(rotation, prefab.BlockSpan);

            Vector2Int furnitureDim = rotatedSpan.GetDimension();
            
            // calculate how much space we can move the furniture around this space
            return space.GetDimension() - furnitureDim;
        }

        /// <summary>
        /// Get the index of the spaces that can fit the given dimension
        /// </summary>
        /// <param name="spaces">list of spaces</param>
        /// <param name="dimension">the dimension we're looking to git into the spaces</param>
        /// <returns>Dictionary of Key: index of spaces that can fit the dimension Value: list of plausible rotation to fit the space</returns>
        private static List<FurnishingFitInfo> FilterSpacesToFitDimension(List<GridSpan> spaces, Vector2Int dimension)
        {
            List<FurnishingFitInfo> usableSpaces = new();

            for (int i = 0; i < spaces.Count; i++)
            {
                Vector2Int spaceDim = spaces[i].GetDimension();

                List<KeyValuePair<int, Vector2Int>> rotationAndSpace = GetPlausibleRotationsAndWiggleSpace(spaceDim, dimension);

                if(rotationAndSpace.Count > 0)
                    usableSpaces.Add(new FurnishingFitInfo(spaces[i], rotationAndSpace));
            }

            Debug.Log($"Filtering spaces {spaces.Count} to {usableSpaces.Count}");
            
            return usableSpaces;
        }
    
        private static List<KeyValuePair<int, Vector2Int>> GetPlausibleRotationsAndWiggleSpace(Vector2Int inSpaceDim, Vector2Int inFurnitureDim)
        {
            List<KeyValuePair<int, Vector2Int>> rotationAndSpace = new();
        
            if (CanFitInSpace(inSpaceDim, inFurnitureDim))
            {
                Vector2Int wiggleSpace = inSpaceDim - inFurnitureDim;
                rotationAndSpace.Add(new(0, wiggleSpace));
                rotationAndSpace.Add(new(180, wiggleSpace));
            }

            Vector2Int rotatedDim = new Vector2Int(inFurnitureDim.y, inFurnitureDim.x);
            if (CanFitInSpace(inSpaceDim, rotatedDim))
            {
                Vector2Int wiggleSpace = inSpaceDim - rotatedDim;
                rotationAndSpace.Add(new(90, wiggleSpace));
                rotationAndSpace.Add(new(270, wiggleSpace));
            }

            return rotationAndSpace;
        }

        private static bool CanFitInSpace(Vector2Int inSpaceDim, Vector2Int inMinDim)
        {
            return inMinDim.x <= inSpaceDim.x && inMinDim.y <= inSpaceDim.y;
        }
        
        // used to store the fit of a furniture to a
        public struct FurnishingFitInfo
        {
            // This is the space to fit the furniture into
            public GridSpan Space;
            
            // rotation and available wiggle room in Space
            public List<KeyValuePair<int, Vector2Int>> RotateAndWiggle;

            public FurnishingFitInfo(GridSpan space, List<KeyValuePair<int, Vector2Int>> inPlausibleRotations)
            {
                Space = space;
                RotateAndWiggle = inPlausibleRotations;
            }
        }
    }
}
