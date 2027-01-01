using System.Collections.Generic;
using ProceduralInterior.Types;
using UnityEngine;

namespace ProceduralInterior.FunctionLib
{
    public static class WallSampler
    {
        public static void GenerateWallForInterior(Interior interior, RoomBorders[] roomBorders)
        {
            if (!interior || interior.Borders == null || roomBorders == null || interior.Grid == null ||
                interior.Rooms == null || interior.Rooms.Count == 0 &&
                interior.Rooms.Count != roomBorders.Length) return;

            
            for(int i = 0; i < roomBorders.Length; i++)
            {
                RoomBorders current = roomBorders[i];

                if(current == null) continue;
                
                // Create the wall group first
                List<WallGroup> wallGroups = SortToWallGroup(interior.Borders, i, current.Borders);
                
                foreach (WallGroup wallGroup in wallGroups)
                    MergeWalls(interior, i, wallGroup);
                
                SortWallsAndOffsetEndpoints(interior.Rooms[i].Walls);
            }
        }

        /// <summary>
        /// Sorts out the Borders into WallGroups based on their direction and linearity 
        /// </summary>
        /// <param name="bordersList">Border samples holding all the parsed Borders</param>
        /// <param name="inRoomIndex">Index of the room we are sorting for</param>
        /// <param name="borderIndexes">Index of the borders making up the target room we're sorting for</param>
        /// <param name="outDoors">If a Border sample is marked door, we're taking it our of the sorted list and create the Wall early here</param>
        private static List<WallGroup> SortToWallGroup(List<Border> bordersList, int inRoomIndex, List<int> borderIndexes)
        {
            if (bordersList == null || borderIndexes == null) return null;
            
            List<WallGroup> walls = new List<WallGroup>();

            foreach (int borderIndex in borderIndexes)
            {
                Border sample = bordersList[borderIndex];

                // Sort into a WallGroup
                bool wallAdded = false;

                // parse against every existing WallGroups
                for (int i = 0; i < walls.Count && !wallAdded; i++)
                    wallAdded = walls[i].TryAdd(bordersList, borderIndex);

                if (!wallAdded)
                {
                    WallGroup newGroup = WallGroup.TryCreateWallGroup(bordersList, borderIndex, inRoomIndex);
                    if(newGroup != null)
                        walls.Add(newGroup);
                }
            }
            
            return walls;
        }

        /// <summary>
        /// Merge all continuous walls and create the final Wall for a single room.
        /// Do not call from anywhere outside GenerateWallForInterior() as this does not
        /// handle the required sorting and index checks
        /// </summary>
        /// <param name="interior">the owning interior</param>
        /// <param name="roomIndex">index of the room we're generating the wall for</param>
        /// <param name="wallGroup">WallGroup belonging to room indexed by roomIndex</param>
        private static void MergeWalls(Interior interior, int roomIndex, WallGroup wallGroup)
        {
            if (!interior || roomIndex >= interior.Rooms.Count ||
                wallGroup == null || wallGroup.Borders == null ||
                wallGroup.Borders.Count == 0)
                return;
            
            Room room = interior.Rooms[roomIndex];
            List<Border> bordersList = interior.Borders;

            Vector2Int direction = wallGroup.Direction;
            
            // Sort the walls so they're in ascending order based on their direction
            // NOTE THAT THE FOLLOWING SORT COMPARISON IS ONLY POSSIBLE FOLLOWING THE PROCESS IN GenerateWallForInterior
            // as we are sure that the borders contains roomIndex
            if (direction == Vector2Int.right)
                wallGroup.Borders.Sort((a, b) => (bordersList[a].Sides[roomIndex].Point.x.CompareTo(bordersList[b].Sides[roomIndex].Point.x)));
            else
                wallGroup.Borders.Sort((a, b) => (bordersList[a].Sides[roomIndex].Point.y.CompareTo(bordersList[b].Sides[roomIndex].Point.y)));


            // Generate the final wall
            
            List<int> borders = wallGroup.Borders;
            // indexes on wallGroup.Borders
            int startIndex = 0; 
            int endIndex = 0;

            Vector2Int endPoint = bordersList[borders[0]].Sides[roomIndex].Point;
            List<Vector2Int> samplePoints = new() { endPoint };

            void CreateWall(int startIndex, int endIndex)
            {
                Border start = bordersList[startIndex];
                Border end = bordersList[endIndex];
                
                room.Walls.Add(new Wall(start.GetAsVectorRange().A, end.GetAsVectorRange().B,
                                        samplePoints, wallGroup));
            }

            for (int i = 1; i < borders.Count; i++)
            {
                int index = borders[i];
                Vector2Int current = bordersList[index].Sides[roomIndex].Point;
                Vector2Int diff = current - endPoint;
                
                if (diff != direction)
                {
                    CreateWall(borders[startIndex], borders[endIndex]);
                    startIndex = i;
                    samplePoints = new List<Vector2Int>();
                }

                // update end to latest i
                samplePoints.Add(current);
                endIndex = i;
                endPoint = current;
            }
            
            CreateWall(borders[startIndex], borders[endIndex]);
        }

        /// <summary>
        /// Sort the wall to ensure a continuous connections between the walls
        /// endpoints and offset the endpoints to ensure the walls are connected
        /// </summary>
        /// <param name="walls">list of walls to sort</param>
        private static void SortWallsAndOffsetEndpoints(List<Wall> walls)
        {
            ProceduralInteriorSettings settings = InteriorManager.Settings;
            
            if (!settings || walls == null || walls.Count < 2) return;

            for (int currentIndex = 0; currentIndex < walls.Count; currentIndex++)
            {
                int nextIndex = (currentIndex + 1) % walls.Count;
                int swapIndex = FindNextConnectedWall(walls, currentIndex, nextIndex);

                // return as something else had gone wrong if we get -1 at this point
                if (swapIndex == -1) return;
                
                if (swapIndex != nextIndex)
                    (walls[nextIndex], walls[swapIndex]) = (walls[swapIndex], walls[nextIndex]);
            }
            
            // Now that the wall is sorted, we want to apply the offsets at the end point
            if(!settings.OffsetWallEndPoints) return;
            
            for (int u = 0; u < walls.Count; u++)
            {
                int v = (u + 1) % walls.Count;

                Wall current = walls[u];
                Wall next = walls[v];

                // don't offset if facing same direction
                if(current.Normal == next.Normal) continue;

                Vector3 currentNormal = new Vector3(current.Normal.x, 0.0f, current.Normal.y);
                Vector3 nextNormal = new Vector3(next.Normal.x, 0.0f, next.Normal.y);
                
                // only offset convex wall
                if (Vector3.Cross(currentNormal, nextNormal).y > 0) continue;
                
                current.OffsetEnd(nextNormal, settings.WallThickness);
                next.OffsetStart(currentNormal, settings.WallThickness);

                (walls[u], walls[v]) = (current, next);
            }
        }

        /// <summary>
        /// Get the index of the wall with a Start point that matches
        /// the End point of the Wall pointed by the provided index 
        /// </summary>
        /// <param name="walls">the list of walls</param>
        /// <param name="index">index of the wall to be tested against</param>
        /// <param name="nextIndex">(index + 1) % walls.Count</param>
        /// <returns></returns>
        private static int FindNextConnectedWall(List<Wall> walls, int index, int nextIndex)
        {
            Wall current = walls[index];

            for (int i = nextIndex; i < walls.Count; i++)
            {
                if(!CustomVectorMath.EqualWithTolerance(current.End, walls[i].Start)) continue;

                return i;
            }

            return -1;
        }
    }

}