using System.Collections.Generic;
using System.Linq;
using ProceduralInterior.Types;
using UnityEngine;

// Static class used to handle filling the room 
namespace ProceduralInterior.FunctionLib
{
    public static class RoomFurnisher
    {
        public static void FurnishRoom(Interior interior, int inRoomIndex, RoomTheme inTheme)
        {
            if (!interior || interior.Rooms == null ||
                inRoomIndex < 0 || inRoomIndex >= interior.Rooms.Count
                || !inTheme)
                return;
        
            System.Random random = interior.FurnishingRandom; // The random stream for furnishing
            Room room = interior.Rooms[inRoomIndex]; // room we're populating
            List<GridSpan> spaces = room.Spaces; // spaces in the room

            // go through the main furniture to spawn
            foreach (FurnishingBase mPrefab in inTheme.Main)
            {
                if (!mPrefab) continue;

                FurnishingBase instance = TrySpawn(interior, inRoomIndex, mPrefab, spaces);
            
                if(instance)
                    room.AddFurniture(instance);
            }
        }

        private static FurnishingBase TrySpawn(Interior interior, int inRoomIndex, FurnishingBase inPrefab, List<GridSpan> inAvailableSpaces)
        {
            Vector2Int furnishingDim = inPrefab.BlockSpan.GetDimension();
            
            // filter out spaces that are unable to fit the furniture
            Dictionary<int, List<int>> validSpaces = FilterSpaceToFitDimension(inAvailableSpaces, furnishingDim);
            List<int> keys = validSpaces.Keys.ToList();
        
            if (validSpaces.Count == 0) return null;

            // Try to spawn until successful or run out of space to test
            while (keys.Count > 0)
            {
                int key = SamplerHelperFunctions.GetRandomElement(keys, interior.FurnishingRandom, true);

                FurnishingBase instance = TrySpawnInSpace(interior, inRoomIndex, inPrefab, inAvailableSpaces[key], validSpaces[key], interior.FurnishingRandom);
                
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
                }
            }

            return null;
        }

        private static FurnishingBase TrySpawnInSpace(Interior interior, int roomIndex,
            FurnishingBase inPrefab, GridSpan inSpace,
            List<int> inPlausibleRotations,
            System.Random inRandom)
        {
            // null check not needed here as the caller should have checked beforehand
            Sample[,] grid = interior.Grid;

            int yRotation = SamplerHelperFunctions.GetRandomElement(inPlausibleRotations, inRandom, true);
            
            Vector2Int wiggleSpace = GetPostRotationSpanAndWiggleSpace(inPrefab, inSpace, yRotation,
                                                                        out GridSpan furnitureSpan);

            // decide the offset to spawn the furniture, add (1, 1) during random.Next as maxValue is exclusive
            Vector2Int spawnOffset = inSpace.Min + new Vector2Int(inRandom.Next(wiggleSpace.x + 1), inRandom.Next(wiggleSpace.y + 1));
        
            // calculate where the (0,0) of the furniture will be located
            Vector2Int spawnPoint = spawnOffset + (furnitureSpan.Min * -1);

            List<FurnishingSample> samples = inPrefab.GetSamplesRotateAndOffset(yRotation, spawnPoint);

            bool invalidOverlapFound = false;
            for (int i = 0; i < samples.Count && !invalidOverlapFound; i++)
            {
                FurnishingSample sample = samples[i];
                
                // check to make sure blocking samples to not overlap reserved or other blocking samples
                if (sample.Flags.IsFlagSet(SampleFlags.BLOCKING))
                {
                    Sample target = grid[sample.Point.x, sample.Point.y];
                    
                    if (target == null || target.IsAnyFlagSet(SampleFlags.BLOCKING | SampleFlags.RESERVED | SampleFlags.CULL_FLOOR))
                        invalidOverlapFound = true;
                }
            }
            if (invalidOverlapFound) return null;

            // Final check: Check that the path to be taken will not block any path of the reserved or blocking reserved sample point 
            bool canSpawn = TryToggleStates(interior, roomIndex, samples);

            

            FurnishingBase instance = null;

            if (canSpawn)
            {
                // Calculate the transform
                Vector3 position = interior.GridPointToWorldPoint(spawnPoint);
                Quaternion rotation = Quaternion.Euler(new Vector3(0.0f, yRotation, 0.0f));
                instance = UnityEngine.Object.Instantiate(inPrefab, position, rotation);
            }
            else if (inPlausibleRotations.Count > 0)
                instance = TrySpawnInSpace(interior, roomIndex, inPrefab, inSpace, inPlausibleRotations, inRandom);

            return instance;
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
            
            foreach (FurnishingSample s in samples)
            {
                Sample sample = grid[s.Point.x, s.Point.y];
                if(sample == null || sample.RoomIndex != roomIndex) continue;
                
                points.Add(s.Point);
                prevFlags.Add(s.Flags);
                
                sample.AddFlag(s.Flags);
            }
            
            
            
            // Compile all reserved samples to a reserved samples to a hashset to check reachability
            HashSet<Vector2Int> reachablePoints = SamplerHelperFunctions.MergeCollectionsToHashSet(points, room.Reserved);
            bool allPointsReachable = GridParser.ArePointsReachable(grid, roomIndex, reachablePoints);
            
            if(!allPointsReachable)
                for(int i = 0; i < points.Count; i++)
                    grid[points[i].x, points[i].y].OverrideFlag(prevFlags[i]);
            
            return allPointsReachable;
        }

        /// <summary>
        /// Calculate available wiggle space for the given Furniture in the given space
        /// after a rotation is applied as well as determine the center point offset of
        /// the furniture's Min and Max from the 0,0
        /// </summary>
        /// <param name="inPrefab">the furniture to test</param>
        /// <param name="inSpace">the space to test</param>
        /// <param name="inRotation">the rotation to be applied</param>
        /// <param name="rotatedSpan">Min offset</param>
        /// <returns>the available wiggle space after the rotation</returns>
        private static Vector2Int GetPostRotationSpanAndWiggleSpace(FurnishingBase inPrefab, GridSpan inSpace, int inRotation, out GridSpan rotatedSpan)
        {
            // Calculate the rotated span and determine the centerOffset
            rotatedSpan = GridMathLibrary.RotateSpan(inRotation, inPrefab.BlockSpan);

            Vector2Int furnitureDim = rotatedSpan.GetDimension();
            
            // calculate how much space we can move the furniture around this space
            return inSpace.GetDimension() - furnitureDim;
        }

        /// <summary>
        /// Get the index of the spaces that can fit the given dimension
        /// </summary>
        /// <param name="inSpaces">list of spaces</param>
        /// <param name="inDimension">the dimension we're looking to git into the spaces</param>
        /// <returns>Dictionary of Key: index of spaces that can fit the dimension Value: list of plausible rotation to fit the space</returns>
        private static Dictionary<int, List<int>> FilterSpaceToFitDimension(List<GridSpan> inSpaces, Vector2Int inDimension)
        {
            Dictionary<int, List<int>> usableSpaces = new();

            for (int i = 0; i < inSpaces.Count; i++)
            {
                Vector2Int spaceDim = inSpaces[i].GetDimension();

                List<int> rotations = GetPlausibleRotations(spaceDim, inDimension);

                if(rotations is { Count: > 0 })
                    usableSpaces.Add(i, rotations);
            }

            return usableSpaces;
        }
    
        private static List<int> GetPlausibleRotations(Vector2Int inSpaceDim, Vector2Int inFurnitureDim)
        {
            List<int> plausibleRotation = new();
        
            if (CanFitInSpace(inSpaceDim, inFurnitureDim))
            {
                plausibleRotation.Add(0);
                plausibleRotation.Add(180);
            }

            if (CanFitInSpace(inSpaceDim, new Vector2Int(inFurnitureDim.y, inFurnitureDim.x)))
            {
                plausibleRotation.Add(90);
                plausibleRotation.Add(270);
            }

            return plausibleRotation;
        }

        private static bool CanFitInSpace(Vector2Int inSpaceDim, Vector2Int inMinDim)
        {
            return inMinDim.x <= inSpaceDim.x && inMinDim.y <= inSpaceDim.y;
        }

    }
}
