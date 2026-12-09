using System;
using System.Collections.Generic;
using ProceduralInterior.Types;
using System.Linq;
using UnityEngine;

namespace ProceduralInterior.FunctionLib
{
    public static class RoomSampler
    {
        private struct RoomSamplerCache
        {
            public List<Vector2Int> RoomSamples; // samples to be cached as a room
            public List<Vector2Int> NextSamples; // samples directly next to the samples in RoomSamples that are currently unassigned

            public void Initialize()
            {
                RoomSamples = new();
                NextSamples = new();
            }

            public void Clear()
            {
                RoomSamples.Clear();
                NextSamples.Clear();;
            }

            public void AddRoomSample(Vector2Int inPoint)
            {
                RoomSamples.Add(inPoint);
            }

            public void AddNextSample(Vector2Int inPoint)
            {
                NextSamples.Add(inPoint);
            }
        }

        /// <summary>
        /// To be called after an interior grid sample have been initialized and valid samples have been determined.
        /// Generate all the rooms from the provided interior and validSamples
        /// </summary>
        /// <param name="interior"></param>
        /// <param name="validSamples"></param>
        public static void GenerateRooms(Interior interior, List<Vector2Int> validSamples)
        {
            ProceduralInteriorSettings settings = InteriorManager.Settings;

            if (!interior || validSamples == null ||
                !settings || (interior.Grid?.Length ?? 0) == 0
                || validSamples.Count == 0) return;

            // get the settings to determine number of rooms
            InteriorSettings intSettings = InteriorManager.GetInteriorSettingsFor(interior.AssetID);

            int roomCount = interior.SamplingRandom.Next(intSettings.MinRoomCount, intSettings.MaxRoomCount + 1);
            int roomSizeOffset = Mathf.Abs(settings.RoomSizeOffset);

            // We want to cache the room samples before creating the Room objects
            List<List<Vector2Int>> roomCache = new List<List<Vector2Int>>();

            int targetSize = 0;

            while (validSamples.Count > 0)
            {
                int remainingRoom = roomCount - roomCache.Count;
                
                if (remainingRoom <= 0 || validSamples.Count < settings.MinSamplesPerRoom)
                    targetSize = validSamples.Count;
                else
                    targetSize = Math.Clamp((validSamples.Count / remainingRoom) + interior.SamplingRandom.Next(-roomSizeOffset, roomSizeOffset + 1),
                                                settings.MinSamplesPerRoom,
                                                validSamples.Count);
                
                int roomIndex = roomCache.Count;
                
                RoomSamplerCache cache = new RoomSamplerCache();
                cache.Initialize();

                // get a starting point to generate the room and add to the cardinalSamples list
                cache.AddNextSample(SamplerHelperFunctions.GetRandomElement(validSamples, interior.SamplingRandom, false));

                // Generate the room recursively
                GenerateRoom_Recursive(interior, validSamples, ref cache, targetSize, roomIndex);

                if (remainingRoom <= 0 || cache.RoomSamples.Count < settings.MinSamplesPerRoom)
                {
                    int result = TryMeldSamplesToExistingRoom(interior, cache, roomCache, roomIndex);
                    if (result >= 0)
                        continue;
                }

                roomCache.Add(cache.RoomSamples);
            }

            foreach (var room in roomCache)
            {
                int roomIndex = interior.Rooms.Count;
                Room newRoom = new Room(room);
                interior.Rooms.Add(newRoom);
                
                // Calculate the spaces for floor
                SpaceGenerator.CalculateSpacesInSpan(interior.Grid, newRoom.Span, newRoom.Spaces, roomIndex, SampleFlags.FREE, SampleFlags.CULL_FLOOR);
            }
        }

        /// <summary>
        /// Use recursion to generate a Room
        /// NEVER CALL FROM ANYWHERE ELSE OTHER THAN RoomGenerator::GenerateRooms()
        /// AS NULL CHECKS HAVE BEEN OMITTED DUE TO THIS BEING CALLED A MASSIVE AMOUNT OF TIMES ON EVERY ROOM GENERATION
        /// </summary>
        /// <param name="interior">the interior in which to generate the room for</param>
        /// <param name="validSamples">list of index to samples that are available to be used for room generation</param>
        /// <param name="inCache"></param>
        /// <param name="targetSize">the minimum number of samples we want in roomSamples</param>
        /// <param name="roomIndex">index of the room currently being generated</param>
        private static void GenerateRoom_Recursive(Interior interior, List<Vector2Int> validSamples, ref RoomSamplerCache inCache, int targetSize, int roomIndex)
        {
            // Get a random sample from cardinalSamples and remove the sample from both roomSamples and cardinalSamples
            Vector2Int currentSample = SamplerHelperFunctions.GetRandomElement(inCache.NextSamples, interior.SamplingRandom, true);
            validSamples.Remove(currentSample);

            // Assign roomIndex to the position on interior.Samples and assign currentSample to roomSamples
            interior.Grid[currentSample.x, currentSample.y].RoomIndex = roomIndex;
            inCache.AddRoomSample(currentSample);

            ExtendRoomInDirection(interior, validSamples, ref inCache, currentSample, Vector2Int.right, roomIndex);
            ExtendRoomInDirection(interior, validSamples, ref inCache, currentSample, Vector2Int.left, roomIndex);
            ExtendRoomInDirection(interior, validSamples, ref inCache, currentSample, Vector2Int.up, roomIndex);
            ExtendRoomInDirection(interior, validSamples, ref inCache, currentSample, Vector2Int.down, roomIndex);

            // collect the cardinal samples for currentSample
            SamplerHelperFunctions.GetCardinalSample(validSamples, inCache.NextSamples, currentSample);

            // Call this function recursively until roomSamples.Count equal or exceed targetSize or cardinalSamples is empty
            if (inCache.RoomSamples.Count < targetSize && inCache.NextSamples.Count > 0)
                GenerateRoom_Recursive(interior, validSamples, ref inCache, targetSize, roomIndex);

        }

        /// <summary>
        /// During room generation, when we select a sample to put include in a room,
        /// we also want to extend the inclusion in all 4 cardinal directions for all samples that are already in cardinalSamples.
        /// DO NOT CALL ANYWHERE ELSE OTHER THAN RoomGenerator::GenerateRoom_Recursive()
        /// AS NULL CHECKS HAVE BEEN OMITTED DUE TO THIS BEING CALLED A MASSIVE AMOUNT OF TIMES ON EVERY ROOM GENERATION
        /// </summary>
        /// <param name="interior">the interior in which to generate the room for</param>
        /// <param name="validSamples">list of index to samples that are available to be used for room generation</param>
        /// <param name="inCache">current state of the sampled points</param>
        /// <param name="fromSample">the sample to extend out from</param>
        /// <param name="direction">the direction to extend towards</param>
        /// <param name="roomIndex">index of the room currently being generated</param>
        private static void ExtendRoomInDirection(Interior interior, List<Vector2Int> validSamples, ref RoomSamplerCache inCache, Vector2Int fromSample, Vector2Int direction, int roomIndex)
        {
            Vector2Int currentSample = fromSample + direction;

            if (!inCache.NextSamples.Contains(currentSample)) return;

            // we got a valid sample, include it in the room and remove from AvailableSamples and CardinalSamples
            interior.Grid[currentSample.x, currentSample.y].RoomIndex = roomIndex;
            inCache.AddRoomSample(currentSample);
            inCache.NextSamples.Remove(currentSample);
            validSamples.Remove(currentSample);

            // run this function recursively until reaching a sample point that's not in CardinalSamples
            ExtendRoomInDirection(interior, validSamples, ref inCache, currentSample, direction, roomIndex);

            // collect the cardinal samples for currentSample
            SamplerHelperFunctions.GetCardinalSample(validSamples, inCache.NextSamples, currentSample);
        }
        
        /// <summary>
        /// 
        /// </summary>
        /// <param name="interior"></param>
        /// <param name="inCache"></param>
        /// <param name="inRoomCache"></param>
        /// <param name="currentIndex"></param>
        /// <returns></returns>
        private static int TryMeldSamplesToExistingRoom(Interior interior, in RoomSamplerCache inCache, List<List<Vector2Int>> inRoomCache, int currentIndex)
        {
            if (interior == null || interior.Grid == null || inCache.RoomSamples == null || inRoomCache == null) return -1;

            List<int> roomCandidates = new List<int>();

            Sample[,] grid = interior.Grid;
            int maxX = grid.GetLength(0);
            int maxY = grid.GetLength(1);

            void GetCardinalSampleValue(Vector2Int sample)
            {
                // make the sample is within interior.Samples coverage
                if (sample.x < 0 || sample.y < 0 || sample.x >= maxX || sample.y >= maxY || grid[sample.x, sample.y] == null) return;

                int index = interior.Grid[sample.x, sample.y].RoomIndex;

                if (index != currentIndex && index > -1 && !roomCandidates.Contains(index))
                    roomCandidates.Add(index);
            }
            ;

            foreach (Vector2Int sample in inCache.RoomSamples)
            {
                GetCardinalSampleValue(sample + new Vector2Int(1, 0));
                GetCardinalSampleValue(sample + new Vector2Int(-1, 0));
                GetCardinalSampleValue(sample + new Vector2Int(0, 1));
                GetCardinalSampleValue(sample + new Vector2Int(0, -1));
            }

            if (roomCandidates.Count == 0) return -1;

            int newIndex = SamplerHelperFunctions.GetRandomElement(roomCandidates, interior.SamplingRandom);

            foreach (Vector2Int sample in inCache.RoomSamples)
            {
                interior.Grid[sample.x, sample.y].RoomIndex = newIndex;
                inRoomCache[newIndex].Add(sample);
            }

            return newIndex;
        }

       private static bool CanBreakDirectPath(RoomBorders[] rooms, int roomA, int roomB)
        {
            if (rooms == null || rooms.Length == 0 || roomA < 0 || roomB < 0 ||
                roomA >= rooms.Length || roomB >= rooms.Length) return false;

            HashSet<int> visited = new HashSet<int>();
            Queue<int> queue = new Queue<int>();

            visited.Add(roomA);
            queue.Enqueue(roomA);

            while (queue.Count > 0)
            {
                int roomIndex = queue.Dequeue();
                RoomBorders room = rooms[roomIndex];

                foreach (KeyValuePair<int, List<int>> n in room.Neighbours)
                {
                    // ignore direct connection between roomA and roomB
                    if (roomIndex == roomA && n.Key == roomB) continue;

                    // otherwise add unvisited room to the queue
                    if (visited.Add(n.Key))
                    {
                        // if we reached roomB, then prematurely end this and return true
                        if (n.Key == roomB) return true;

                        queue.Enqueue(n.Key);
                    }
                }
            }

            return false;
        }

        public static void SamplePathAndDoor(Interior interior, List<Border> bordersList, RoomBorders[] roomBorders)
        {
            ProceduralInteriorSettings settings = ProceduralInteriorSettings.TryGetSettings();
            if (!interior || !settings || bordersList == null || roomBorders == null) return;

            Sample[,] grid = interior.Grid;
            int doorSize = settings.DoorSize;
            
            
            for(int i = 0; i < roomBorders.Length; i++)
            {
                // filter out room connections
                // remove connection that are doomed to not be possible with the target door size
                if(doorSize > 1)
                    FilterRoomConnection(grid, bordersList, doorSize, i, roomBorders);
                
                RoomBorders current = roomBorders[i];

                int[] neighbours = current.Neighbours.Keys.ToArray();

                foreach (int n in neighbours)
                {
                    // ignore all previously evaluated neighbour to prevent doubling
                    if (n < i) continue;

                    RoomBorders next = roomBorders[n];
                    
                    bool canBreakPath = CanBreakDirectPath(roomBorders, i, n);
                    bool keepPath = (interior.SamplingRandom.Next(4)) == 0; // keep path 25% of the time if can break
                    
                    if (canBreakPath && !keepPath)
                    {
                        current.Neighbours.Remove(n);
                        next.Neighbours.Remove(i);
                        continue;
                    }
                    
                    GetContinuousBorderOfSize(grid, bordersList, current.Neighbours[n], out List<int> outBorders, i, n, doorSize, interior.SamplingRandom);
                    //int borderIndex = SamplerHelperFunctions.GetRandomElement(current.Neighbours[n], interior.SamplingRandom);
                    // TODO: Extend from here to achieve desired amount of samples based on doorSize

                    foreach (var borderIndex in outBorders)
                    {
                        // flag the selected border for a door
                        Border newDoor = bordersList[borderIndex];
                        newDoor.IsDoor = true;
                        bordersList[borderIndex] = newDoor;

                        KeyValuePair<int, Vector2Int> roomA = newDoor.RoomA;
                        KeyValuePair<int, Vector2Int> roomB = newDoor.RoomB;

                        // flag the samples on both sides
                        grid[roomA.Value.x, roomA.Value.y].AddFlag(SampleFlags.RESERVED | SampleFlags.DOOR);
                        grid[roomB.Value.x, roomB.Value.y].AddFlag(SampleFlags.RESERVED | SampleFlags.DOOR);

                        // Add index to the reserved sample to the Room holding it
                        /*interior.Rooms[roomA.Key].AddNeighbour(roomB.Key, roomA.Value);
                        interior.Rooms[roomB.Key].AddNeighbour(roomA.Key, roomB.Value);*/
                    }
                }
            }
        }

        /// <summary>
        /// Filter out connection from a RoomBorder if there is no continuous borders that match the required doorSize
        /// </summary>
        /// <param name="grid"></param>
        /// <param name="bordersList"></param>
        /// <param name="targetSize"></param>
        /// /// <param name="currentRoom"></param>
        /// <param name="roomBorder"></param>
        /// <param name="removedNeighbours"></param>
        private static void FilterRoomConnection(Sample[,] grid, List<Border> bordersList, int targetSize, int currentRoom, RoomBorders[] roomBorders)
        {
            // Go through each neighbour to determine which one doesnt have any continuous border of doorSize 
            RoomBorders roomBorder = roomBorders[currentRoom];

            List<int> neighbours = roomBorder.Neighbours.Keys.ToList();
            foreach (int neighbour in neighbours)
            {
                // borders separating currentRoom and neighbour
                List<int> borders = roomBorder.Neighbours[neighbour];
                
                // the number of borders against doorSize
                if (borders.Count < targetSize || !HasMinContinuousBorderOfSize(grid, bordersList, currentRoom, borders, targetSize))
                {
                    roomBorder.Neighbours.Remove(neighbour);
                    roomBorders[neighbour].Neighbours.Remove(currentRoom);
                }
            }
        }

        private static bool GetContinuousBorderOfSize(Sample[,] grid, List<Border> bordersList, List<int> inRoomBorders, out List<int> outBorders, int roomA, int roomB, int targetSize, System.Random random)
        {
            outBorders = new();
            List<int> roomBorders = inRoomBorders.ToList(); // we want to reduce the possible borders as we go
            HashSet<int> parsed = new();
            
            while (outBorders.Count < targetSize && roomBorders.Count > 0)
            {
                int start = SamplerHelperFunctions.GetRandomElement(roomBorders, random, true);

                List<int> borderCandidates = new();
                outBorders.Clear();
                parsed.Clear();
                borderCandidates.Add(start);
                parsed.Add(start);

                do
                {
                    // pick a border
                    int i = SamplerHelperFunctions.GetRandomElement(borderCandidates, random, true);
                    outBorders.Add(i);
                    Border current = bordersList[i];

                    // there should never be more than 2 border candidates at a time
                    for (int rbIndex = roomBorders.Count - 1; rbIndex >= 0; rbIndex--)
                    {
                        int border = roomBorders[rbIndex];
                        if (!parsed.Add(border) || !bordersList[border].CanMergeForDoor(current)) continue;
                            
                        borderCandidates.Add(border);
                        roomBorders.RemoveAt(rbIndex);
                    }

                } while (borderCandidates.Count > 0 && outBorders.Count < targetSize);
            }

            return outBorders.Count == targetSize;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="grid">grid of interior being parsed</param>
        /// <param name="bordersList">complete list of borders for the Interior being parsed</param>
        /// <param name="roomIndex">index of the room being parsed</param>
        /// <param name="borders">index of borders separating roomIndex from the other room</param>
        /// <param name="targetSize">minimum required continuous border count</param>
        private static bool HasMinContinuousBorderOfSize(Sample[,] grid, List<Border> bordersList, int roomIndex,
                                                        List<int> borders, int targetSize)
        {
            // null checks should already been done by calling functions
            // We know borders are already a part of room of roomIndex at this stage
            
            int remaining = targetSize;

            foreach (int b in borders)
            {
                Debug.Log($"{b} | {bordersList.Count}");
                Border border = bordersList[b];
                Vector2Int startPoint = border.RoomA.Key == roomIndex ? border.RoomA.Value : border.RoomB.Value;
                int d = 0; // index for directions

                Vector2Int[] dirs = { border.Direction, border.Direction * -1 };

                // this is the point we're parsing
                Vector2Int next = startPoint;
                Vector2Int dir = border.Direction;
                while (remaining > 0 && GridParser.IsValidPoint(grid, next))
                {
                    Sample sample = grid[next.x, next.y];
                    if (sample.RoomIndex != roomIndex || !sample.IsFlagSet(SampleFlags.WALL))
                        break;

                    next += dir;
                    remaining--;
                }

                if (remaining == 0)
                    return true;
                
                // extend to opposite direction
                dir = border.Direction * -1;
                next = startPoint + dir;
                
                while (remaining > 0 && GridParser.IsValidPoint(grid, next))
                {
                    Sample sample = grid[next.x, next.y];
                    if (sample.RoomIndex != roomIndex || !sample.IsFlagSet(SampleFlags.WALL))
                        break;

                    next += dir;
                    remaining--;
                }
            }

            return remaining == 0;
        }

    }
}