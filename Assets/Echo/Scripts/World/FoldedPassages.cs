using UnityEngine;

namespace Echo
{
    public sealed partial class EchoWorld
    {
        // The graph keeps its cardinal sockets. Each horizontal link now spans five
        // physical bays between the centre and the outer bank of rooms.
        private const float HallStart = 4;
        private const float HallEnd = RoomGraph.WingOffset - 4;
        private const float RepeatLength = 8;
        private readonly GameObject[] halls = new GameObject[4];
        private readonly GameObject[] returnLights = new GameObject[4];
        private readonly int[] repeats = new int[4];
        private readonly bool[] contracted = new bool[4];
        private readonly Plane[] planes = new Plane[6];
        private int activeHall = -1;
        private int streamedRegion = -1;
        internal int FoldCount { get; private set; }
        internal bool InHall => activeHall >= 0;
        internal string Location(int room) => InHall ? (activeHall < 2 ? "Transfer arcade" : "Service arcade") : rooms[room].Name;

        private void BuildHall(Passage edge)
        {
            int side = rooms[edge.B].Cell.x;
            int id = (edge.A == 0 ? 2 : 0) + (side > 0 ? 1 : 0);
            var hall = new GameObject("Arcade " + id);
            halls[id] = hall;
            var t = hall.transform;
            t.SetParent(transform, false);
            t.localPosition = rooms[edge.A].Origin;
            t.localRotation = Quaternion.Euler(0, side * 90, 0);
            float length = HallEnd - HallStart;
            float middle = (HallStart + HallEnd) / 2;
            Box(t, "Runner", new Vector3(0,-.1f,middle), new Vector3(5,.2f,length), floor);
            Box(t, "Grid", new Vector3(0,3.1f,middle), new Vector3(5,.2f,length), ceiling);
            foreach (int flank in new[] { -1, 1 })
            {
                Box(t, "Partition", new Vector3(flank*2.5f,1.5f,middle), new Vector3(.16f,3,length), plaster);
                Box(t, "Skirting", new Vector3(flank*2.4f,.07f,middle), new Vector3(.055f,.14f,length), dark, false);
            }
            // Three alternating openings block every straight sightline to either
            // endpoint at both sides of the fold, including when walking backwards.
            for (int z = 8; z <= 40; z += 4)
            {
                int flank = z % 8 == 0 ? 1 : -1;
                Box(t, "Blind return", new Vector3(flank*.94f,1.5f,z), new Vector3(3.08f,3,.24f), plaster);
                Box(t, "Kick rail", new Vector3(flank*.94f,.07f,z), new Vector3(3.1f,.14f,.28f), dark, false);
                Box(t, "Corner bead", new Vector3(-flank*.59f,1.5f,z), new Vector3(.05f,3,.26f), trim, false);
                Box(t, "Fluorescent", new Vector3(-flank*1.52f,2.975f,z), new Vector3(.46f,.045f,1.45f), lamp, false);
                Box(t, "Route band", new Vector3(flank*.94f,1.24f,z), new Vector3(3.08f,.068f,.265f),
                    id < 2 ? paint : metal, false);
                if (z == 8 || z == 40)
                {
                    var sign = SocketRoot(t, z == 8 ? RoomSocket.South : RoomSocket.North, 0);
                    sign.localPosition = new Vector3(flank*.94f,0,z);
                    Wayfinding(sign, rooms[z == 8 ? edge.A : edge.B].Name);
                }
            }
            StaticBatchingUtility.Combine(hall);
            // This dim indicator lives outside the repeating section and is hidden
            // behind three turns when the route changes. Keep it out of the batch.
            returnLights[id] = Box(t, "Return beacon", new Vector3(0,2.33f,4.16f),
                new Vector3(.96f,.048f,.09f), jade, false);
            returnLights[id].SetActive(false);
        }

        private int HallAt(Vector3 position)
        {
            float x = Mathf.Abs(position.x);
            if (x <= HallStart || x >= HallEnd) return -1;
            int row = Mathf.Abs(position.z) < 4 ? 0 : 2;
            return row + (position.x > 0 ? 1 : 0);
        }

        // Return true only on an actual crossing. Reversing or stopping at the seam
        // cannot repeatedly trigger it. Each direction has a finite budget per run.
        internal bool Traverse(EchoPlayer player, Vector3 previous)
        {
            var position = player.transform.position;
            int id = HallAt(position);
            if (id < 0 || HallAt(previous) != id || game.Settings.reduced) return false;
            float start = Mathf.Abs(previous.x);
            float end = Mathf.Abs(position.x);
            if (start < 26 && end >= 26 && repeats[id] < 1 + ((game.State.seed >> id) & 1))
                repeats[id]++;
            else if (start > 26 && end <= 26 && !contracted[id])
                contracted[id] = true;
            else return false;

            player.TranslateAcrossSeam(Vector3.left * (Mathf.Sign(position.x) * RepeatLength));
            returnLights[id].SetActive(true);
            FoldCount++;
            return true;
        }

        // Banks beyond the alternating walls are fully occluded. Keep both sides
        // warm through the middle span and switch only when crossing a region.
        private void StreamBanks(Vector3 position)
        {
            activeHall = HallAt(position);
            float distance = Mathf.Abs(position.x);
            int region = distance < 16 ? 0 : distance < 32 ? 1 : 2;
            int side = position.x < 0 ? -1 : 1;
            int key = region == 0 ? 0 : region * 2 + (side > 0 ? 1 : 0);
            if (key == streamedRegion) return;
            streamedRegion = key;
            for (int i = 0; i < rooms.Length; i++)
            {
                int bank = rooms[i].Cell.x;
                bool active = bank == 0 ? region != 2 : region != 0 && bank == side;
                if (roots[i].activeSelf != active) roots[i].SetActive(active);
            }
            for (int i = 0; i < halls.Length; i++)
            {
                bool active = region == 0 || (i % 2 == 1) == (side > 0);
                if (halls[i].activeSelf != active) halls[i].SetActive(active);
            }
        }
    }
}
