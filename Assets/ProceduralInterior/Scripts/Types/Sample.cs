using UnityEngine;

namespace ProceduralInterior.Types
{
    /**
         * bit flags
         * 0 blocking
         * 1 reserved
         * 2 path
         * 3 wall
         * 4 
         * 5 
         * 6 cull floor
         * 7 cull ceiling
         */
    [System.Flags]
    public enum SampleFlags : byte
    {
        FREE         = 0,
        BLOCKING     = 1 << 0,
        RESERVED     = 1 << 1,
        PATH         = 1 << 2,
        WALL         = 1 << 3,
        CULL_FLOOR   = 1 << 6,
        CULL_CEILING = 1 << 7
        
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

        /// <summary>
        /// Returns true if AT LEAST ONE of the given flags is set.
        /// </summary>
        public bool IsAnyFlagSet(SampleFlags inFlag)
        {
            if (inFlag == SampleFlags.FREE)
                return _flags == SampleFlags.FREE;
            
            return (_flags & inFlag) != SampleFlags.FREE;
        }
        
        /// <summary>
        /// Returns true if the given flag is currently set.
        /// If multiple flags are passed, returns true if ALL of them are set.
        /// </summary>
        public bool IsFlagSet(SampleFlags inFlag)
        {
            if (inFlag == SampleFlags.FREE)
                return _flags == SampleFlags.FREE;

            return (_flags & inFlag) == inFlag;
        }

        public static SampleFlags CreateFlag(SampleFlags flag1, SampleFlags flag2)
            => flag1 | flag2;
        
        public static SampleFlags CreateFlag(SampleFlags flag1, SampleFlags flag2, SampleFlags flag3)
            => flag1 | flag2 | flag3;
        
        public static SampleFlags CreateFlag(params SampleFlags[] inFlags)
        {
            SampleFlags outFlag = SampleFlags.FREE;

            foreach (var flag in inFlags)
                outFlag |= flag;

            return outFlag;
        }

        public static Color GetSampleFlagsColor(SampleFlags inFlag)
        {
            inFlag &= ~(SampleFlags.WALL | SampleFlags.CULL_FLOOR | SampleFlags.CULL_CEILING);

            switch(inFlag)
            {
                case SampleFlags.FREE:
                    return Color.ivory;
                case SampleFlags.RESERVED:
                    return Color.green;
                case SampleFlags.BLOCKING:
                    return Color.red;
                case SampleFlags.PATH:
                    return Color.cyan;
                case (SampleFlags.BLOCKING | SampleFlags.RESERVED):
                    return Color.orange;
                default:
                    return Color.violet;
            }
        }
    }
}