using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProceduralInterior.Types
{
    /// <summary>
    /// Holds information on the sample of one side of a border.
    /// Include sample points and normal
    /// </summary>
    public struct BorderSide
    {
        public Vector2Int Point;
        public Vector2Int Normal;

        public BorderSide(Vector2Int inPoint, Vector2Int inNormal)
        {
            Point = inPoint;
            Normal = inNormal;
        }
    }
    
    /// <summary>
    /// This class hold information of a wall segment of an Interior.
    /// The values in this class all in the context of the owning Interior
    /// </summary>
    [Serializable]
    public struct Border
    {
        public Dictionary<int, BorderSide> Sides;
        private Vector3Range _endPoints;
        private Vector2Int _direction;
        public bool IsDoor; // Flag for if this border is a door


        /*** PUBLIC PROPERTIES ***/
        // We want to know the sample span
        public Vector3 Start => _endPoints.A;
        public Vector3 End => _endPoints.B;

        // Direction of wall stretch, for the sake of simplicity,
        // direction will always be either (1,0) or (0,1)
        public Vector2Int Direction => _direction;

        public Border(KeyValuePair<int, Vector2Int> inRoomA,
                        KeyValuePair<int, Vector2Int> inRoomB,
                        Vector3Range inEndPoints)
        {
            _endPoints = inEndPoints;
            IsDoor = false;
            
            // if _endPoints.A(treated as start in Border) is bigger than _endPoints.B(treated as end in Border),
            // swap their position
            bool shouldSwap = (_endPoints.A.x > _endPoints.B.x &&
                                !Mathf.Approximately(_endPoints.A.x, _endPoints.B.x)) ||
                                (Mathf.Approximately(_endPoints.A.x, _endPoints.B.x) &&
                                _endPoints.A.z > _endPoints.B.z);

            if (shouldSwap)
                (_endPoints.A, _endPoints.B) = (_endPoints.B, _endPoints.A);
            
            // direction will always be either (1,0,0) or (0,0,1)
            Vector3 dir = _endPoints.B - _endPoints.A;
            _direction = Mathf.Abs(dir.x) > Mathf.Abs(dir.z)
                        ? new Vector2Int(1, 0)
                        : new Vector2Int(0, 1);

            Sides = new();

            void TryCreateBorderSide(Dictionary<int, BorderSide> sideDict, in KeyValuePair<int, Vector2Int> inSide, in KeyValuePair<int, Vector2Int> outSide)
            {
                if (inSide.Key > -1)
                {
                    Vector2Int normal = inSide.Value - outSide.Value;
                    normal.x = normal.x == 0 ? 0 : 1;
                    normal.y = normal.y == 0 ? 0 : 1;
                    sideDict.Add(inSide.Key, new BorderSide(inSide.Value, normal));
                }
            }
            
            TryCreateBorderSide(Sides, inRoomA, inRoomB);
            TryCreateBorderSide(Sides, inRoomB, inRoomA);
        }

        public bool CanMergeEndPoints(in Border inBorder)
        {
            return CustomVectorMath.EqualWithTolerance(Start, inBorder.Start) ||
                   CustomVectorMath.EqualWithTolerance(Start, inBorder.End) ||
                   CustomVectorMath.EqualWithTolerance(End, inBorder.Start) ||
                   CustomVectorMath.EqualWithTolerance(End, inBorder.End);
        }
        
        public bool Equals(Border inWall)
        {
            return this == inWall;
        }

        public override bool Equals(object obj)
        {
            return obj is Border && Equals((Border)obj);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Start, End);
        }

        public static bool operator ==(Border wallA, Border wallB)
        {
            return (CustomVectorMath.EqualWithTolerance(wallA.Start, wallB.Start) && CustomVectorMath.EqualWithTolerance(wallA.End, wallB.End)) ||
                    (CustomVectorMath.EqualWithTolerance(wallA.Start, wallB.End) && CustomVectorMath.EqualWithTolerance(wallA.End, wallB.Start));
        }

        public static bool operator !=(Border wallA, Border wallB)
        {
            return !(wallA == wallB);
        }

        /// <summary>
        /// get the direction pointing this wall towards the connected sample base on the given room index
        /// </summary>
        /// <param name="inRoomIndex"></param>
        /// <returns></returns>
        public Vector2Int GetWallNormal(int inRoomIndex)
        {
            if (!Sides.ContainsKey(inRoomIndex)) return Vector2Int.zero;

            return Sides[inRoomIndex].Normal;
        }
        
        /// <summary>
        /// Return this wall sample's information as a Vector3_Range,
        /// where A == Start and B == End
        /// </summary>
        /// <returns></returns>
        public Vector3Range GetAsVectorRange()
        {
            return new Vector3Range(Start, End);
        }

    }

    

}