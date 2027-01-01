using System;
using System.Collections.Generic;
using ProceduralInterior.Types;
using UnityEngine;


namespace ProceduralInterior
{
    
    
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