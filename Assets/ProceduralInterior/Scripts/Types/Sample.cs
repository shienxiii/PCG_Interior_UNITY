namespace ProceduralInterior.Types
{

    /// <summary>
    /// This enum serve as a flag on a sample.
    /// FREE           : Available to spawn static objects on top on
    /// WALKABLE       : Similar as FREE except cannot be occupied. Can be changed to RESERVED
    /// RESERVED       : Must be reachable, can be treated as a path
    /// RESERVED_BLOCK : Same as RESERVED, must be reachable but is treated as non-path 
    /// OCCUPIED       : Sample is blocked off and is treated as non-path
    /// </summary>
    public enum SampleState
    {
        FREE,
        WALKABLE,
        RESERVED,
        RESERVED_BLOCK,
        OCCUPIED
    }

    /**
         * bit flags
         * 0 blocking
         * 1 reserved
         * 2 walkable
         * 3 wall
         * 4 
         * 5 
         * 6 cull floor
         * 7 cull ceiling
         */
    [System.Flags]
    public enum SampleFlags : byte
    {
        NULL = 0,
        BLOCKING     = 1 << 0,
        RESERVED     = 1 << 1,
        WALKABLE     = 1 << 2,
        WALL         = 1 << 3,
        CULL_FLOOR   = 1 << 6,
        CULL_CEILING = 1 << 7
        
    }

    // Represents a sample on the grid
    public class Sample
    {
        // This is the index of the room this sample is assigned to
        public int RoomIndex;

        // When spawning static object to fill the level, the sample occupied by that object will be marked as OCCUPIED
        public SampleState State = SampleState.FREE;

        private SampleFlags _flags = SampleFlags.NULL;
        
        
        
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
        
        /// <summary>
        /// Returns true if AT LEAST ONE of the given flags is set.
        /// </summary>
        public bool IsAnyFlagSet(SampleFlags inFlag)
        {
            return (_flags & inFlag) != SampleFlags.NULL;
        }
        
        /// <summary>
        /// Returns true if the given flag is currently set.
        /// If multiple flags are passed, returns true if ALL of them are set.
        /// </summary>
        public bool IsFlagSet(SampleFlags inFlag)
        {
            if (inFlag == SampleFlags.NULL)
                return _flags == SampleFlags.NULL;

            return (_flags & inFlag) == inFlag;
        }

        public static SampleFlags CreateFlag(SampleFlags flag1, SampleFlags flag2)
            => flag1 | flag2;
        
        public static SampleFlags CreateFlag(SampleFlags flag1, SampleFlags flag2, SampleFlags flag3)
            => flag1 | flag2 | flag3;
        
        public static SampleFlags CreateFlag(params SampleFlags[] inFlags)
        {
            SampleFlags outFlag = SampleFlags.NULL;

            foreach (var flag in inFlags)
                outFlag |= flag;

            return outFlag;
        }
    }
}