using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo
{
    public enum RoomTemplate { Quiet, Registry, Passage, Listening, Exhibit, Alignment, Exit }
    public enum RoomSocket { North, East, South, West }

    public readonly struct RoomInstance
    {
        public readonly int Id;
        public readonly Vector2Int Cell;
        public readonly string Name;
        public readonly RoomTemplate Template;
        public Vector3 Origin => new Vector3(Cell.x * RoomGraph.WingOffset, 0, Cell.y * 8);

        public RoomInstance(int id, int x, int z, string name, RoomTemplate template)
        {
            Id = id;
            Cell = new Vector2Int(x, z);
            Name = name;
            Template = template;
        }
    }

    public readonly struct Passage
    {
        public readonly int A;
        public readonly int B;
        public readonly int Prerequisite;

        public Passage(int a, int b, int prerequisite = 0)
        {
            A = a;
            B = b;
            Prerequisite = prerequisite;
        }
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class RoomGraph
    {
        public const int Count = 10;
        public const int WingOffset = 48;
        public static readonly Vector2Int[] Directions =
        {
            Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left
        };
        public static readonly Passage[] Passages =
        {
            new Passage(0, 1), new Passage(1, 2), new Passage(1, 3),
            new Passage(2, 4, 1), new Passage(3, 5, 1),
            new Passage(2, 6), new Passage(3, 7), new Passage(0, 6), new Passage(0, 7),
            new Passage(1, 8, 3), new Passage(8, 9, 7)
        };

        public static RoomInstance[] Create(int layout)
        {
            int mirror = (layout & 1) == 0 ? 1 : -1;
            int depth = (layout & 2) == 0 ? 1 : -1;
            return new[]
            {
                new RoomInstance(0, 0, -depth, "Quiet Room", RoomTemplate.Quiet),
                new RoomInstance(1, 0, 0, "Index Hall", RoomTemplate.Registry),
                new RoomInstance(2, -mirror, 0, "Juniper Passage", RoomTemplate.Passage),
                new RoomInstance(3, mirror, 0, "Alder Passage", RoomTemplate.Passage),
                new RoomInstance(4, -mirror, depth, "Inlet Booth", RoomTemplate.Listening),
                new RoomInstance(5, mirror, depth, "Spillway Booth", RoomTemplate.Listening),
                new RoomInstance(6, -mirror, -depth, "Public Gallery", RoomTemplate.Exhibit),
                new RoomInstance(7, mirror, -depth, "Municipal Store", RoomTemplate.Exhibit),
                new RoomInstance(8, 0, depth, "Resonance Chamber", RoomTemplate.Alignment),
                new RoomInstance(9, 0, depth * 2, "Morning Stair", RoomTemplate.Exit)
            };
        }

        public static bool HasSocket(RoomInstance[] rooms, int room, RoomSocket socket)
        {
            var target = rooms[room].Cell + Directions[(int)socket];
            foreach (var edge in Passages)
            {
                if (edge.A == room && rooms[edge.B].Cell == target) return true;
                if (edge.B == room && rooms[edge.A].Cell == target) return true;
            }
            return false;
        }

        public static bool IsSolvable(RoomInstance[] rooms)
        {
            var reserved = new HashSet<Vector2Int>();
            foreach (var room in rooms)
                if (!reserved.Add(room.Cell)) return false;
            foreach (var edge in Passages)
            {
                Vector2Int delta = rooms[edge.A].Cell - rooms[edge.B].Cell;
                if (Mathf.Abs(delta.x) + Mathf.Abs(delta.y) != 1) return false;
            }

            var visited = new HashSet<(int room, int evidence, int gates)>();
            var queue = new Queue<(int room, int evidence, int gates)>();
            queue.Enqueue((0, 0, 0));
            while (queue.Count > 0)
            {
                var (room, evidence, gates) = queue.Dequeue();
                if (room >= 2 && room <= 7) evidence |= 1 << room;
                if (room == 1 && (evidence & 12) == 12) gates |= 1;
                if (room == 1 && (evidence & 48) == 48) gates |= 2;
                if (room == 8 && (evidence & 192) == 192) gates |= 4;
                if (!visited.Add((room, evidence, gates))) continue;
                if (room == 9 && gates == 7) return true;
                foreach (var edge in Passages)
                {
                    if ((gates & edge.Prerequisite) != edge.Prerequisite) continue;
                    if (edge.A == room) queue.Enqueue((edge.B, evidence, gates));
                    if (edge.B == room) queue.Enqueue((edge.A, evidence, gates));
                }
            }
            return false;
        }
    }
}
