using System;
using System.Collections.Generic;
using ProceduralInterior.Types;
using UnityEngine;


namespace ProceduralInterior
{
    public struct RoomSamplerCache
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

    public struct RoomSpace
    {
        public GridSpan Span;
        public List<List<Vector2Int>> WallSamples;

        public RoomSpace(in GridSpan inSpan)
        {
            Span = inSpan;
            WallSamples = new();
        }
        
        public bool IsCorridor()
        {
            Vector2Int dim = Span.GetDimension();
            int max = dim.x > dim.y ? dim.x : dim.y;
            int min = dim.x < dim.y ? dim.x : dim.y;

            if (min == 1) return true;

            int remainingIgnore = 2;

            // calculate and check that total exceed max
            // ignore first 2 List of size 1
            for(int i = 0; i < WallSamples.Count && max > -1; i++)
            {
                List<Vector2Int> samples = WallSamples[i];
                if (samples.Count == 1 && remainingIgnore > 0)
                {
                    remainingIgnore--;
                    continue;
                }

                max -= samples.Count;
            }
            
            return max < 0;
        }
    }
    
    /// <summary>
    /// This class hold a single room in an Interior.
    /// The values in this class all refers to an index in the owning Interior
    /// </summary>
    [Serializable]
    public class Room
    {
        // Starting and ending grid point of the rectangle making up this room
        private GridSpan _span;
        
        private List<RoomSpace> _spaces     = new(); // collection of rectangles made up of all the samples of this room
        private List<Wall> _walls          = new(); // walls making up and facing this room
        private List<Vector2Int> _reserved = new(); // indexes to samples within this room marked as reserved

        public GridSpan Span             => _span;
        public List<RoomSpace> Spaces     => _spaces;
        public List<Wall> Walls          => _walls;
        public List<Vector2Int> Reserved => _reserved;

#if UNITY_EDITOR
        public Color debugColor;
#endif

        public Room(List<Vector2Int> samples)
        {
            #if UNITY_EDITOR
                System.Random rand = new System.Random();
                debugColor = new Color(((float)rand.Next(255)) / 255, ((float)rand.Next(255)) / 255, ((float)rand.Next(255)) / 255);
            #endif

            _span = new GridSpan(samples);
        }

        public void AddReservedSample(Vector2Int inSampleIndex)
        {
            _reserved.Add(inSampleIndex);
        }

        public void AddReservedSamples(ICollection<Vector2Int> inSamples)
        {
            _reserved.AddRange(inSamples);
        }

        public List<GridSpan> GetAllSpacesAsGridSpan()
        {
            List<GridSpan> outSpace = new();
            
            foreach (RoomSpace space in _spaces)
                outSpace.Add(space.Span);

            return outSpace;
        }

        /// <summary>
        /// Convert a Vector2Int from Room's relative point to the owning Interior's relative point
        /// i.e: (u, v) will be converted to (Start.x + u, Start.Y +v)
        /// </summary>
        /// <param name="inPoint"></param>
        /// <returns>Owning Interior's relative point</returns>
        public Vector2Int RoomPointToInteriorPoint(Vector2Int inPoint)
        {
            return inPoint + _span.Min;
        }
    }
}