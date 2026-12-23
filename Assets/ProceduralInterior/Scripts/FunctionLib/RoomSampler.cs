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

        public static void SamplePathAndDoor(Interior interior, List<Border> bordersList, RoomBorders[] inRoomBorders)
        {
            ProceduralInteriorSettings settings = InteriorManager.Settings;
            if (!interior || !settings || bordersList == null || inRoomBorders == null) return;

            Sample[,] grid = interior.Grid;
            int doorSize = settings.DoorSize;
            BorderSampler.FilterRoomConnectionForDoorSize(bordersList, inRoomBorders, doorSize);
            
            if (!RoomParser.AllRoomsReachable(inRoomBorders))
            {
                Debug.LogWarning("some rooms unreachable");
            }
            
            for(int i = 0; i < inRoomBorders.Length; i++)
            {
                CreateDoorForRoom(grid, bordersList, inRoomBorders, i, doorSize, interior.SamplingRandom);
            }
        }

        public static void CreateDoorForRoom(Sample[,] grid, List<Border> bordersList, RoomBorders[] inRoomBorders, int roomIndex, int doorSize, System.Random random)
        {
            // most null tests should have been done beforehand
            
            RoomBorders current = inRoomBorders[roomIndex];

            int[] neighbours = current.Neighbours.Keys.ToArray();
            
            foreach (int n in neighbours)
            {
                // ignore all previously evaluated neighbour to prevent doubling
                if (n < roomIndex) continue;

                bool canBreakPath = RoomParser.CanBreakDirectPath(inRoomBorders, roomIndex, n);
                bool keepPath = (random.Next(4)) == 0; // keep path 25% of the time if can break
                
                if (canBreakPath && !keepPath)
                {
                    // only remove from current since we already made sure the rooms won't point back to lower indexed rooms
                    current.Neighbours.Remove(n);
                    inRoomBorders[n].Neighbours.Remove(roomIndex);
                    continue;
                }

                BorderGroup group = SamplerHelperFunctions.GetRandomElement(current.Neighbours[n], random);

                int maxStart = group.Count - doorSize + 1;
                int start = random.Next(maxStart);
                List<int> toDoor = group.Borders.GetRange(start, doorSize);
                
                foreach (var borderIndex in toDoor)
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
                }
            }
        }
        
    }
}