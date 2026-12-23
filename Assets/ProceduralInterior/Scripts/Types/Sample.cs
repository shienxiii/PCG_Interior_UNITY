using System.Collections.Generic;
using UnityEngine;

namespace ProceduralInterior.Types
{
    [System.Flags]
    public enum SampleFlags : byte
    {
        FREE         = 0,      // no flag, free to use as path
        BLOCKING     = 1 << 0, // prevents sample from being used as path
        RESERVED     = 1 << 1, // sample point that must be reachable
        PATH         = 1 << 2, // open BLOCKING sample to being usable as path(use with caution)
        WALL         = 1 << 3, // used to indicate there's a wall between this sample and one of its direct neighbour
        DOOR         = 1 << 4, // indicate a WALL sample as a door, allow pathfinding to traverse to room with another room index
        CULL_FLOOR   = 1 << 6, // indicate that floor should not be spawned
        CULL_CEILING = 1 << 7  // indicate that ceiling should not be spawned
    }
    
    /// <summary>
    /// Used to cache SampleFlags mutation to apply to a sample point.
    /// </summary>
    [System.Serializable]
    public struct SampleTask
    {
        public Vector2Int Point;
        public SampleFlags Flags;

        public SampleTask(Vector2Int inPoint, SampleFlags inFlag)
        {
            Point = inPoint;
            Flags = inFlag;
        }
    }

    // Collection of operations to add to SampleFlags
    // Think of it as similar to adding functions to classes or structs except to a type
    public static class SampleFlagsOperations
    {
        /// <summary>
        /// Returns true if AT LEAST ONE of the given flags is set.
        /// </summary>
        public static bool IsAnyFlagSet(this SampleFlags value, SampleFlags inFlag)
        {
            if (inFlag == SampleFlags.FREE)
                return value == SampleFlags.FREE;
            
            return (value & inFlag) != SampleFlags.FREE;
        }
        
        /// <summary>
        /// Returns true if the given flag is currently set.
        /// If multiple flags are passed, returns true if ALL of them are set.
        /// </summary>
        public static bool IsFlagSet(this SampleFlags value, SampleFlags inFlag)
        {
            if (inFlag == SampleFlags.FREE)
                return value == SampleFlags.FREE;

            return (value & inFlag) == inFlag;
        }
    }

    // Represents a sample on the grid
    public class Sample
    {
        // This is the index of the room this sample is assigned to
        public int RoomIndex;

        private SampleFlags _flags = SampleFlags.FREE;

        public SampleFlags Flags => _flags;
        
        public Sample()
        {
            RoomIndex = -1;
        }

        public Sample(int roomIndex)
        {
            RoomIndex = roomIndex;
        }

        public void AddFlag(SampleFlags inFlag)
        {
            _flags |= inFlag;
        }

        public void RemoveFlag(SampleFlags inFlag)
        {
            _flags &= ~inFlag;
        }

        public void OverrideFlag(SampleFlags inFlag)
        {
            _flags = inFlag;
        }

        /// <summary>
        /// Returns true if AT LEAST ONE of the given flags is set.
        /// </summary>
        public bool IsAnyFlagSet(SampleFlags inFlag)
        {
            return _flags.IsAnyFlagSet(inFlag);
        }
        
        /// <summary>
        /// Returns true if the given flag is currently set.
        /// If multiple flags are passed, returns true if ALL of them are set.
        /// </summary>
        public bool IsFlagSet(SampleFlags inFlag)
        {
            return _flags.IsFlagSet(inFlag);
        }

        private static Dictionary<SampleFlags, Color> _sampleColor = new()
        {
            [SampleFlags.FREE] = Color.ivory,
            [SampleFlags.RESERVED] = Color.green,
            [SampleFlags.BLOCKING] = Color.red,
            [SampleFlags.BLOCKING | SampleFlags.PATH] = Color.cyan,
            [SampleFlags.BLOCKING | SampleFlags.RESERVED] = Color.orange,
            [SampleFlags.BLOCKING | SampleFlags.WALL] = Color.red,
            [SampleFlags.WALL] = Color.turquoise,
            [SampleFlags.RESERVED | SampleFlags.WALL] = Color.green,
            [SampleFlags.RESERVED | SampleFlags.WALL | SampleFlags.DOOR] = Color.blueViolet
        };
        
        public static Color GetSampleFlagsColor(SampleFlags inFlag)
        {
            // remove the flags we don't need
            inFlag &= ~(SampleFlags.CULL_FLOOR | SampleFlags.CULL_CEILING);

            if (_sampleColor.ContainsKey(inFlag))
                return _sampleColor[inFlag];
            
            return Color.hotPink;
        }
    }
}