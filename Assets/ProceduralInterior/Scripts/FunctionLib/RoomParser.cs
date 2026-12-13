using System.Collections.Generic;

public static class RoomParser
{
    public static bool CanBreakDirectPath(RoomBorders[] rooms, int roomA, int roomB)
    {
        if (rooms == null || rooms.Length == 0 || roomA < 0 || roomB < 0 ||
            roomA >= rooms.Length || roomB >= rooms.Length) return false;

        HashSet<int> visited = new HashSet<int>();
        Queue<int> queue = new Queue<int>();

        visited.Add(roomA);
        queue.Enqueue(roomA);

        while (queue.Count > 0)
        {
            int roomIndex = queue.Dequeue();
            RoomBorders room = rooms[roomIndex];

            foreach (KeyValuePair<int, List<BorderGroup>> n in room.Neighbours)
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

    public static bool AllRoomsReachable(RoomBorders[] rooms)
    {
        if (rooms == null || rooms.Length == 0) return false;
        
        HashSet<int> visited = new HashSet<int>();
        Queue<int> queue = new Queue<int>();

        visited.Add(0);
        queue.Enqueue(0);
        
        while (queue.Count > 0)
        {
            int roomIndex = queue.Dequeue();
            RoomBorders room = rooms[roomIndex];

            foreach (KeyValuePair<int, List<BorderGroup>> n in room.Neighbours)
            {
                // otherwise add unvisited room to the queue
                if (visited.Add(n.Key))
                    queue.Enqueue(n.Key);

                if (visited.Count == rooms.Length) return true;
            }
        }

        return visited.Count == rooms.Length;
    }
}
