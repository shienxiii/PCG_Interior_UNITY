using System.Collections.Generic;
using UnityEngine;


namespace ProceduralInterior.Types
{
    /// <summary>
    /// Holds information of a stretch of wall surrounding a Room.
    /// To be owned by a Room.
    /// </summary>
    public struct Wall
    {
        // World end points
        public Vector3 Start;
        public Vector3 End;

        public Vector3 Normal;
        private readonly Vector2Int Direction;
        public readonly bool IsDoor;
        public readonly List<Vector2Int> Samples; // Samples running along this wall on the owning room

        public Wall(Vector3 inStart, Vector3 inEnd, List<Vector2Int> inSamples, in WallGroup inWallGroup)
        {
            // we want Start to hold the lower X or if they're approximately the same, the lower z
            Start = inStart;
            End = inEnd;

            Normal = inWallGroup.Normal;
            IsDoor = inWallGroup.DoorWall;
            Direction = inWallGroup.Direction;
            Samples = inSamples;

            // to ensure we can sort the wall based on start and end point,
            // inverse _start and _end if normal points to left or forward
            if (CustomVectorMath.EqualWithTolerance(Normal, Vector3.forward) ||
                CustomVectorMath.EqualWithTolerance(Normal, Vector3.left))
            {
                (Start, End) = (End, Start);
                Direction *= -1;
                Samples.Reverse();
            }
        }

        public void OffsetStart(Vector3 direction, float distance)
        {
            Start += (direction * distance);
        }
        
        public void OffsetEnd(Vector3 direction, float distance)
        {
            End += (direction * distance);
        }
        
        // Size length of wall from start to end
        public float GetLength()
        {
            return (End - Start).magnitude;
        }

        // Center point of the wall, with Y-axis at floor level
        public Vector3 GetCenter()
        {
            return (Start + End) / 2;
        }

        public List<Vector2Int> FilterWithinSpan(in GridSpan inSpan)
        {
            List<Vector2Int> outSamples = new();

            foreach (Vector2Int sample in Samples)
            {
                bool inSpanBound = inSpan.Contains(sample);
                
                // check if the wall sample already went past the grid span
                if (!inSpanBound && outSamples.Count > 0)
                    break;
                
                if(inSpanBound)
                    outSamples.Add(sample);
            }

            return outSamples;
        }
    }
}