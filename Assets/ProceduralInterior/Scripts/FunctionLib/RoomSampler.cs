using System;
using System.Collections.Generic;
using ProceduralInterior.Types;
using System.Linq;
using UnityEngine;

namespace ProceduralInterior.FunctionLib
{
    public static class RoomSampler
    {
        public struct RoomSamplerState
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
                
                RoomSamplerState state = new RoomSamplerState();
                state.Initialize();

                int roomIndex = roomCache.Count;

                // get a starting point to generate the room and add to the cardinalSamples list
                state.AddNextSample(SamplerHelperFunctions.GetRandomElement(validSamples, interior.SamplingRandom, false));

                // Generate the room recursively
                GenerateRoom_Recursive(interior, validSamples, ref state, targetSize, roomIndex);

                if (remainingRoom <= 0 || state.RoomSamples.Count < settings.MinSamplesPerRoom)
                {
                    int result = TryMeldSamplesToExistingRoom(interior, state, roomCache, roomIndex);
                    Debug.Log($"Meld attempt {result}");
                    if (result >= 0)
                        continue;
                }

                roomCache.Add(state.RoomSamples);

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
        /// <param name="inState"></param>
        /// <param name="targetSize">the minimum number of samples we want in roomSamples</param>
        /// <param name="roomIndex">index of the room currently being generated</param>
        private static void GenerateRoom_Recursive(Interior interior, List<Vector2Int> validSamples, ref RoomSamplerState inState, int targetSize, int roomIndex)
        {
            // Get a random sample from cardinalSamples and remove the sample from both roomSamples and cardinalSamples
            Vector2Int currentSample = SamplerHelperFunctions.GetRandomElement(inState.NextSamples, interior.SamplingRandom, true);
            validSamples.Remove(currentSample);

            // Assign roomIndex to the position on interior.Samples and assign currentSample to roomSamples
            interior.Grid[currentSample.x, currentSample.y].RoomIndex = roomIndex;
            inState.AddRoomSample(currentSample);

            ExtendRoomInDirection(interior, validSamples, ref inState, currentSample, Vector2Int.right, roomIndex);
            ExtendRoomInDirection(interior, validSamples, ref inState, currentSample, Vector2Int.left, roomIndex);
            ExtendRoomInDirection(interior, validSamples, ref inState, currentSample, Vector2Int.up, roomIndex);
            ExtendRoomInDirection(interior, validSamples, ref inState, currentSample, Vector2Int.down, roomIndex);

            // collect the cardinal samples for currentSample
            SamplerHelperFunctions.GetCardinalSample(validSamples, inState.NextSamples, currentSample);

            // Call this function recursively until roomSamples.Count equal or exceed targetSize or cardinalSamples is empty
            if (inState.RoomSamples.Count < targetSize && inState.NextSamples.Count > 0)
                GenerateRoom_Recursive(interior, validSamples, ref inState, targetSize, roomIndex);

        }

        /// <summary>
        /// During room generation, when we select a sample to put include in a room,
        /// we also want to extend the inclusion in all 4 cardinal directions for all samples that are already in cardinalSamples.
        /// DO NOT CALL ANYWHERE ELSE OTHER THAN RoomGenerator::GenerateRoom_Recursive()
        /// AS NULL CHECKS HAVE BEEN OMITTED DUE TO THIS BEING CALLED A MASSIVE AMOUNT OF TIMES ON EVERY ROOM GENERATION
        /// </summary>
        /// <param name="interior">the interior in which to generate the room for</param>
        /// <param name="validSamples">list of index to samples that are available to be used for room generation</param>
        /// <param name="inState">current state of the sampled points</param>
        /// <param name="fromSample">the sample to extend out from</param>
        /// <param name="direction">the direction to extend towards</param>
        /// <param name="roomIndex">index of the room currently being generated</param>
        private static void ExtendRoomInDirection(Interior interior, List<Vector2Int> validSamples, ref RoomSamplerState inState, Vector2Int fromSample, Vector2Int direction, int roomIndex)
        {
            Vector2Int currentSample = fromSample + direction;

            if (!inState.NextSamples.Contains(currentSample)) return;

            // we got a valid sample, include it in the room and remove from AvailableSamples and CardinalSamples
            interior.Grid[currentSample.x, currentSample.y].RoomIndex = roomIndex;
            inState.AddRoomSample(currentSample);
            inState.NextSamples.Remove(currentSample);
            validSamples.Remove(currentSample);

            // run this function recursively until reaching a sample point that's not in CardinalSamples
            ExtendRoomInDirection(interior, validSamples, ref inState, currentSample, direction, roomIndex);

            // collect the cardinal samples for currentSample
            SamplerHelperFunctions.GetCardinalSample(validSamples, inState.NextSamples, currentSample);
        }
        
        /// <summary>
        /// 
        /// </summary>
        /// <param name="interior"></param>
        /// <param name="inState"></param>
        /// <param name="inRoomCache"></param>
        /// <param name="currentIndex"></param>
        /// <returns></returns>
        private static int TryMeldSamplesToExistingRoom(Interior interior, in RoomSamplerState inState, List<List<Vector2Int>> inRoomCache, int currentIndex)
        {
            if (interior == null || interior.Grid == null || inState.RoomSamples == null || inRoomCache == null) return -1;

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

            foreach (Vector2Int sample in inState.RoomSamples)
            {
                GetCardinalSampleValue(sample + new Vector2Int(1, 0));
                GetCardinalSampleValue(sample + new Vector2Int(-1, 0));
                GetCardinalSampleValue(sample + new Vector2Int(0, 1));
                GetCardinalSampleValue(sample + new Vector2Int(0, -1));
            }

            if (roomCandidates.Count == 0) return -1;

            int newIndex = SamplerHelperFunctions.GetRandomElement(roomCandidates, interior.SamplingRandom);

            foreach (Vector2Int sample in inState.RoomSamples)
            {
                interior.Grid[sample.x, sample.y].RoomIndex = newIndex;
                inRoomCache[newIndex].Add(sample);
            }

            return newIndex;
        }

        /// <summary>
        /// Sample an Interior's grid an determine indentify the borders
        /// between rooms and what room is directly next to each other
        /// </summary>
        /// <param name="interior">the Interior to sample</param>
        public static void SampleBorder(Interior interior)
        {
            ProceduralInteriorSettings settings = InteriorManager.Settings;

            if (!interior || interior.Grid == null || !settings)
                return;

            Vector2Int gridSize = new Vector2Int(interior.Grid.GetLength(0), interior.Grid.GetLength(1));

            HashSet<Border> borders = new HashSet<Border>();

            for (int x = 0; x < gridSize.x; x++)
            {
                for (int z = 0; z < gridSize.y; z++)
                {
                    int roomA = x > -1 && z > -1 && interior.Grid[x, z] != null ? interior.Grid[x, z].RoomIndex : -1;

                    KeyValuePair<int, Vector2Int> currentSample = new KeyValuePair<int, Vector2Int>(roomA, new Vector2Int(x, z));
                    
                    // ReSharper disable once InvalidXmlDocComment
                    /** Grid Guide
                     *  tl---tr    
                     *  |    |
                     *  bl---br
                     */
                    
                    Vector3 tl = interior.GridPointToWorldPoint(x, z + 1, false); // top left
                    Vector3 br = interior.GridPointToWorldPoint(x + 1, z, false); // bottom right
                    Vector3 tr = interior.GridPointToWorldPoint(x + 1, z + 1, false); //top right

                    ParseForBorder(interior, new Vector3Range(br, tr), currentSample, new Vector2Int(x + 1, z), borders);
                    ParseForBorder(interior, new Vector3Range(tl, tr), currentSample, new Vector2Int(x, z + 1), borders);

                    if (x == 0 || z == 0)
                    {
                        Vector3 bl = interior.GridPointToWorldPoint(x, z, false);
                        
                        if (x == 0) ParseForBorder(interior, new Vector3Range(bl, tl), currentSample, new Vector2Int(x - 1, z), borders);
                        if (z == 0) ParseForBorder(interior, new Vector3Range(bl, br), currentSample, new Vector2Int(x, z - 1), borders);
                    }
                }
            }
        }
        
        // Test if there is a border between 2 sample points and create the border
        private static void ParseForBorder(Interior interior, in Vector3Range endPoints,
                                            in KeyValuePair<int, Vector2Int> roomA, in Vector2Int sampleB,
                                            HashSet<Border> borders)
        {
            // no need to null check here since everything should have been checked by calling function prior
            
            Vector2Int gridSize = new Vector2Int(interior.Grid.GetLength(0), interior.Grid.GetLength(1));
            
            // test to see if next sample is within spline
            bool isInside = sampleB.x >= 0 && sampleB.y >= 0 && sampleB.x < gridSize.x && sampleB.y < gridSize.y && interior.Grid[sampleB.x, sampleB.y] != null;
            int indexB = isInside ? interior.Grid[sampleB.x, sampleB.y].RoomIndex : -1;

            int indexA = roomA.Key;

            if (indexA == indexB) return;

            KeyValuePair<int, Vector2Int> roomB = new KeyValuePair<int, Vector2Int>(indexB, sampleB);
            Border newBorder = new Border(roomA, roomB, endPoints);

            if (!borders.Add(newBorder)) return;

            interior.Borders.Add(newBorder);

            int borderIndex = interior.Borders.Count - 1;

            // add reference to the sample in the rooms
            if (indexA > -1) interior.Rooms[indexA].AddBorder(borderIndex);
            if (indexB > -1) interior.Rooms[indexB].AddBorder(borderIndex);

            // if roomA and roomB are index to actual room, add room connection here
            if (indexA > -1 && indexB > -1)
            {
                interior.Rooms[indexA].AddNeighbourForRoom(indexB, borderIndex);
                interior.Rooms[indexB].AddNeighbourForRoom(indexA, borderIndex);
            }

        }

        /// <summary>
        /// Test if we can break connection between 2 rooms
        /// </summary>
        /// <param name="inRooms">list holding the rooms</param>
        /// <param name="roomA">index of room 1</param>
        /// <param name="roomB">index of room 2</param>
        /// <returns></returns>
        private static bool CanBreakDirectPath(List<Room> inRooms, int roomA, int roomB)
        {
            if (inRooms == null || inRooms.Count == 0 || roomA < 0 || roomB < 0 ||
                roomA >= inRooms.Count || roomB >= inRooms.Count) return false;

            HashSet<int> visited = new HashSet<int>();
            Queue<int> queue = new Queue<int>();

            visited.Add(roomA);
            queue.Enqueue(roomA);

            while (queue.Count > 0)
            {
                int roomIndex = queue.Dequeue();
                Room room = inRooms[roomIndex];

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

        /// <summary>
        /// Go through all Room's relations in an Interior and determine if it certain rooms can still
        /// be reached if it's connection is severed with another room.
        /// If yes, flip coins and determine whether to sever it or keep it
        /// </summary>
        /// <param name="interior"></param>
        public static void SampleDoor(Interior interior)
        {
            if (interior == null) return;

            for (int roomIndex = 0; roomIndex < interior.Rooms.Count; roomIndex++)
            {
                Room room = interior.Rooms[roomIndex];
                Dictionary<int, List<int>> neighbour = room.Neighbours;
                List<int> nextRooms = room.Neighbours.Keys.ToList();

                foreach (int nextIndex in nextRooms)
                {
                    // Check if we want to establish path with this room or break the path
                    bool canBreakPath = CanBreakDirectPath(interior.Rooms, roomIndex, nextIndex);
                    bool keepPath = (interior.SamplingRandom.Next(100) % 4) > 2;

                    if (canBreakPath && !keepPath)
                    {
                        interior.Rooms[roomIndex].RemoveNeighbourForRoom(nextIndex);
                        interior.Rooms[nextIndex].RemoveNeighbourForRoom(roomIndex);
                        continue;
                    }

                    int borderIndex = SamplerHelperFunctions.GetRandomElement(neighbour[nextIndex], interior.SamplingRandom);

                    // flag the selected border for a door
                    Border newDoor = interior.Borders[borderIndex];
                    newDoor.IsDoor = true;
                    interior.Borders[borderIndex] = newDoor;

                    // flag the samples on both sides of the door as reserved
                    interior.Grid[newDoor.RoomA.Value.x, newDoor.RoomA.Value.y].AddFlag(SampleFlags.RESERVED);
                    interior.Grid[newDoor.RoomB.Value.x, newDoor.RoomB.Value.y].AddFlag(SampleFlags.RESERVED);

                    // Add index to the served sample to the Room holding it
                    interior.Rooms[newDoor.RoomA.Key].AddReservedSample(newDoor.RoomA.Value);
                    interior.Rooms[newDoor.RoomB.Key].AddReservedSample(newDoor.RoomB.Value);

                    // Remove both rooms from each others _neighbours to prevent doubling
                    interior.Rooms[roomIndex].RemoveNeighbourForRoom(nextIndex);
                    interior.Rooms[nextIndex].RemoveNeighbourForRoom(roomIndex);

                    // Add reference to door
                    interior.Rooms[roomIndex].AddDoor(nextIndex, borderIndex);
                    interior.Rooms[nextIndex].AddDoor(roomIndex, borderIndex);
                }
            }
        }

    }
}