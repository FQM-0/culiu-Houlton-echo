using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo
{
    public sealed partial class EchoWorld : MonoBehaviour
    {
        private EchoGame game;
        private RoomInstance[] rooms;
        private GameObject[] roots;
        private readonly Dictionary<Passage, GameObject> gates = new Dictionary<Passage, GameObject>();
        private readonly Dictionary<int, Transform> exhibits = new Dictionary<int, Transform>();
        private readonly List<UnityEngine.Object> generated = new List<UnityEngine.Object>();
        private Vector3[] scanners;
        private Material plaster, paint, floor, ceiling, trim, wood, metal, dark, paper, jade, lamp;
        private Font font;
        private int previousRoom = -1;
        private int shiftCandidate = -1;
        private bool quietPickupHidden;
        private GameObject pickup;
        public RoomInstance[] Rooms => rooms;
        internal int BatchedRenderers { get; private set; }

        public void Build(EchoGame host, RunState state)
        {
            game = host;
            rooms = RoomGraph.Create(state.layout);
            roots = new GameObject[rooms.Length];
            scanners = new Vector3[rooms.Length];

            CreateMaterials();
            for (int i = 0; i < rooms.Length; i++) BuildRoom(rooms[i]);
            foreach (var passage in RoomGraph.Passages) BuildConnection(passage);
            for (int i = 0; i < roots.Length; i++) BatchImmutable(i);
            // The pool is behind a solid shutter until the final signal. Cull the
            // entire batch with one mask change, retaining its collision and state.
            foreach (var renderer in roots[9].GetComponentsInChildren<Renderer>())
                renderer.gameObject.layer = LayerMask.NameToLayer("Water");
            Refresh(state);
        }

        // Merge the immutable shell of a room into static batches. Gates, exhibit walls, pickups,
        // interactables, lettering and contact shadows stay separate so state changes remain live.
        private void BatchImmutable(int roomId)
        {
            Transform root = roots[roomId].transform;
            var keep = new HashSet<Transform>();
            foreach (var gate in gates.Values) if (gate != null) keep.Add(gate.transform);
            foreach (var wall in exhibits.Values) if (wall != null) keep.Add(wall);
            if (pickup != null) keep.Add(pickup.transform);
            if (poolWater != null) keep.Add(poolWater.transform);
            if (poolExitLight != null) keep.Add(poolExitLight.transform);

            var batch = new GameObject("Static geometry").transform;
            batch.SetParent(root, false);
            var movable = new List<GameObject>();
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer.sharedMaterial == null || renderer.sharedMaterial.shader.name == "Echo/Annex")
                    if (!IsDynamic(renderer.transform, root, keep)) movable.Add(renderer.gameObject);
            foreach (var item in movable) item.transform.SetParent(batch, true);
            if (movable.Count == 0) return;
            StaticBatchingUtility.Combine(batch.gameObject);
            BatchedRenderers += movable.Count;
        }

        private static bool IsDynamic(Transform target, Transform root, HashSet<Transform> keep)
        {
            for (Transform current = target; current != null && current != root; current = current.parent)
                if (keep.Contains(current) || current.GetComponent<Interactable>() != null) return true;
            return target.GetComponent<TextMesh>() != null || target.GetComponent<MeshRenderer>().sharedMaterial == null;
        }

        public void Refresh(RunState state)
        {
            RefreshPool(state);
            foreach (var gate in gates)
                gate.Value.SetActive((state.calibrated & gate.Key.Prerequisite) != gate.Key.Prerequisite);
            if (pickup != null && quietPickupHidden != state.receiver)
            {
                quietPickupHidden = state.receiver;
                pickup.SetActive(!quietPickupHidden);
            }
        }

        public int RoomAt(Vector3 position)
        {
            int hall = HallAt(position);
            if (hall >= 0) return hall < 2 ? 1 : 0;
            for (int i = 0; i < rooms.Length; i++)
            {
                Vector3 offset = position - rooms[i].Origin;
                if (Mathf.Abs(offset.x) <= 4.001f && Mathf.Abs(offset.z) <= 4.001f) return i;
            }
            return position.z * Mathf.Sign(rooms[9].Origin.z) >= 12 ? 9 : 0;
        }

        public float Signal(int room, Vector3 position)
        {
            if (room < 2 || room > 7) return 0;
            return Mathf.Clamp01(1.1f - Vector3.Distance(position, scanners[room]) / 7);
        }

        public void Stream(Camera view, int occupied, bool shifting)
        {
            StreamBanks(view.transform.position);
            const int poolLayer = 1 << 4;
            bool poolVisible = occupied == 9 || game.State.calibrated == 7;
            int mask = poolVisible ? view.cullingMask | poolLayer : view.cullingMask & ~poolLayer;
            if (view.cullingMask != mask) view.cullingMask = mask;
            if (!shifting || game.State.revision != 0) return;
            if (previousRoom != occupied && previousRoom >= 6 && previousRoom <= 7)
                shiftCandidate = previousRoom;
            previousRoom = occupied;
            if (shiftCandidate < 0 || shiftCandidate == occupied) return;
            GeometryUtility.CalculateFrustumPlanes(view, planes);
            var affected = new Bounds(rooms[shiftCandidate].Origin + Vector3.up * 1.5f, new Vector3(8.5f, 3.6f, 8.5f));
            if (GeometryUtility.TestPlanesAABB(planes, affected)) return;
            if (Campaign.Shift(game.State, shiftCandidate))
            {
                var old = exhibits[shiftCandidate];
                old.gameObject.SetActive(false);
                Destroy(old.gameObject);
                BuildEvidence(rooms[shiftCandidate], roots[shiftCandidate].transform);
                game.Shifted();
            }
            shiftCandidate = -1;
        }

        public float CheckpointYaw(int room)
        {
            int next = room == 0 ? 1 : room == 8 ? 9 : 8;
            Vector3 direction = rooms[next].Origin - rooms[room].Origin;
            return Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        }

        private void BuildRoom(RoomInstance room)
        {
            var root = new GameObject(room.Name);
            root.transform.SetParent(transform, false);
            root.transform.localPosition = room.Origin;
            roots[room.Id] = root;
            Transform t = root.transform;
            if (room.Template == RoomTemplate.Exit)
            {
                Pool(t, room);
                return;
            }
            Box(t, "Carpet", new Vector3(0,-.13f,0), new Vector3(8,.26f,8), floor);
            Box(t, "Ceiling", new Vector3(0,3.11f,0), new Vector3(8,.22f,8), ceiling);
            Office(t, room.Id);
            for (int side = 0; side < 4; side++)
            {
                Transform wall = SocketRoot(t, (RoomSocket)side, 4);
                if (RoomGraph.HasSocket(rooms, room.Id, (RoomSocket)side))
                {
                    WallPiece(wall, -2.4f, 3.2f);
                    WallPiece(wall, 2.4f, 3.2f);
                    Box(wall, "Concrete lintel", new Vector3(0, 2.625f, 0), new Vector3(1.6f, .75f, .16f), plaster);
                }
                else WallPiece(wall, 0, 8);
            }

            switch (room.Template)
            {
                case RoomTemplate.Quiet: BuildQuiet(room, t); break;
                case RoomTemplate.Registry: BuildRegistry(room, t); break;
                case RoomTemplate.Passage:
                    Bench(t, new Vector3(2.45f, 0, 1.9f));
                    Bench(t, new Vector3(-2.45f, 0, -1.9f));
                    BuildEvidence(room, t);
                    break;
                case RoomTemplate.Listening:
                    Cabinet(t, new Vector3(2.6f, 0, 2.65f));
                    Cabinet(t, new Vector3(-2.6f, 0, -2.65f));
                    BuildEvidence(room, t);
                    break;
                case RoomTemplate.Exhibit:
                    Cabinet(t, new Vector3(-2.65f, 0, 2.65f));
                    Cabinet(t, new Vector3(2.65f, 0, -2.65f));
                    BuildEvidence(room, t);
                    break;
                case RoomTemplate.Alignment: BuildAlignment(room, t); break;

            }
        }

        private static Transform SocketRoot(Transform parent, RoomSocket side, float distance)
        {
            var root = new GameObject(side.ToString()).transform;
            root.SetParent(parent, false);
            root.localRotation = Quaternion.Euler(0, (int)side * 90, 0);
            root.localPosition = root.localRotation * Vector3.forward * distance;
            return root;
        }

        private RoomSocket ClosedSide(RoomInstance room)
        {
            for (int i = 0; i < 4; i++)
                if (!RoomGraph.HasSocket(rooms, room.Id, (RoomSocket)i)) return (RoomSocket)i;
            return RoomSocket.North;
        }

        private void WallPiece(Transform wall, float x, float width)
        {
            Box(wall, "Wall", new Vector3(x, 1.5f, 0), new Vector3(width, 3, .16f), plaster);
            Box(wall, "Kick plate", new Vector3(x, .068f, -.121f), new Vector3(width - .01f, .12f, .053f), dark, false);
        }

        private void BuildConnection(Passage connection)
        {
            Transform root = roots[connection.A].transform;
            var delta = rooms[connection.B].Cell - rooms[connection.A].Cell;
            var side = (RoomSocket)Array.IndexOf(RoomGraph.Directions, delta);
            if (delta.x != 0) BuildHall(connection);
            var near = SocketRoot(root, side, 4);
            var far = SocketRoot(roots[connection.B].transform, (RoomSocket)(((int)side + 2) % 4), 4);
            for (int i = -1; i <= 1; i += 2)
                Box(near, "Door jamb", new Vector3(i * .825f, 1.115f, 0), new Vector3(.075f, 2.23f, .35f), trim, false);
            Box(near, "Door head", new Vector3(0, 2.25f, 0), new Vector3(1.75f, .11f, .35f), trim, false);
            if (delta.x != 0)
            {
                foreach (int flank in new[] { -1, 1 })
                    Box(far, "Door jamb", new Vector3(flank*.825f,1.115f,0), new Vector3(.075f,2.23f,.35f), trim,false);
                Box(far,"Door head",new Vector3(0,2.25f,0),new Vector3(1.75f,.11f,.35f),trim,false);
            }
            Wayfinding(near, rooms[connection.B].Name);
            Wayfinding(far, rooms[connection.A].Name);
            if (connection.Prerequisite == 0) return;

            Transform gate = new GameObject("Locked " + rooms[connection.B].Name).transform;
            gate.SetParent(near, false);
            GameObject shutter = Box(gate, "Counterweighted shutter", new Vector3(0, 1.12f, 0), new Vector3(1.60f, 2.23f, .19f), metal);
            for (int i = 1; i < 7; i++)
                Box(gate, "Shutter seam", new Vector3(0, i * .32f, -.103f), new Vector3(1.57f, .018f, .017f), dark, false);
            Box(gate, "Lock plate", new Vector3(0, 1.42f, -.125f), new Vector3(.83f, .25f, .045f), dark, false);
            Text(gate, "SIGNAL LOCK", new Vector3(0, 1.42f, -.153f), .095f, new Color(1f, .78f, .45f));
            Link(shutter, "Check signal lock", () => game.Locked(connection.Prerequisite));
            gates.Add(connection, gate.gameObject);
        }

        private void Wayfinding(Transform root, string name)
        {
            Box(root, "Enamel wayfinding", new Vector3(0, 2.55f, -.11f), new Vector3(1.96f, .30f, .058f), dark, false);
            Text(root, name.ToUpperInvariant(), new Vector3(0, 2.55f, -.147f), .105f, new Color(.92f, .83f, .64f));
        }

        private void BuildQuiet(RoomInstance room, Transform t)
        {
            Transform wall = SocketRoot(t, ClosedSide(room), 3.84f);
            Panel(wall, -1.65f, "DISPATCH 01", "FIELD INSTRUCTIONS", "Read dispatch", game.Tutorial);
            Panel(wall, 1.65f, "RECOVERY DESK", "LOCAL CHECKPOINT", "Read recovery note",
                () => game.Note("Recovery Desk", "Your clues and keys are saved. Press Tab while walking to go to your next clue."));
            Bench(t, new Vector3(2.4f, 0, 2.4f));
            Bench(t, new Vector3(-2.4f, 0, -2.4f));
            Shadow(t,new Vector3(1.42f,0,0),1.67f,1.56f);
            Box(t,"Plinth",new Vector3(1.42f,.05f,0),new Vector3(.62f,.1f,.62f),dark);
            Box(t,"Instrument shelf",new Vector3(1.42f,.974f,0),new Vector3(.65f,.055f,.65f),trim);
            Box(t, "Receiver pedestal", new Vector3(1.42f, .50f, 0), new Vector3(.58f, 1.0f, .58f), wood);
            pickup = Box(t, "Echo Receiver", new Vector3(1.42f, 1.09f, 0), new Vector3(.34f, .18f, .28f), dark);
            GameObject receiverModel = Resources.Load<GameObject>("Models/EchoReceiver");
            if (receiverModel != null)
            {
                pickup.GetComponent<MeshRenderer>().enabled = false;
                var model = Instantiate(receiverModel, t, false);
                model.transform.localPosition = pickup.transform.localPosition;
                foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
                {
                    string part = renderer.name;
                    renderer.sharedMaterial = part.StartsWith("Glass") ? jade
                        : part.StartsWith("Shell") ? paint
                        : part.StartsWith("Bezel") || part.Contains("cap") || part.StartsWith("Fastener") ? trim
                        : part.StartsWith("Ivory") ? paper : dark;
                }
                model.transform.SetParent(pickup.transform, true);
            }
            Box(pickup.transform.parent, "Instrument cradle", new Vector3(1.42f, 1.014f, 0), new Vector3(.46f, .042f, .4f), jade, false);
            Text(t, "RECEIVER", new Vector3(1.42f, .81f, -.301f), .077f, new Color(.94f, .78f, .50f));
            Link(pickup, "Take the radio (Echo Receiver)", game.PickupReceiver);
        }

        private void BuildRegistry(RoomInstance room, Transform t)
        {
            Vector3 direction = rooms[8].Origin - room.Origin;
            RoomSocket side = direction.z > 0 ? RoomSocket.North : RoomSocket.South;
            Transform wall = SocketRoot(t, side, 3.83f);
            passageReport = Panel(wall, -2.2f, "01 / SIGN QUIZ", "WHICH SIGN CHANGED?", "Start the sign quiz", () => game.ReportPanel(0));
            soundReport = Panel(wall, 2.2f, "02 / SOUND QUIZ", "WHICH SOUND CHANGED?", "Start the sound quiz", () => game.ReportPanel(1));
            var opposite = SocketRoot(t, (RoomSocket)(((int)side + 2) % 4), 3.83f);
            Panel(opposite, -2.2f, "MERIDIAN ANNEX", "INDEX HALL", "Read floor index", game.Index);
            Panel(opposite, 2.2f, "FIELD ROUTE", "FIND THREE KEYS", "Read dispatch", game.Tutorial);
            Bench(t, new Vector3(2.25f, 0, 2.22f));
            Bench(t, new Vector3(-2.25f, 0, -2.22f));
        }

        private void BuildEvidence(RoomInstance room, Transform parent)
        {
            Transform wall = SocketRoot(parent, ClosedSide(room), 3.82f);
            exhibits[room.Id] = wall;
            var evidence = Campaign.Definition(game.State, room.Id);
            Panel(wall, -1.72f, "OLD CLUE", evidence.Label.ToUpperInvariant(), "Check the clue", () => game.Reference(room.Id));
            string liveHeading = room.Id < 4 ? Campaign.Live(game.State, room.Id) : evidence.Label.ToUpperInvariant();
            clues[room.Id] = Panel(wall, 1.72f, "CHECK HERE", liveHeading, "Check the clue", () => game.Scan(room.Id));
            scanners[room.Id] = wall.TransformPoint(1.72f, 1.6f, -.17f);
            if (room.Id >= 6) ExhibitObject(wall, evidence, Campaign.Altered(game.State, room.Id));
        }

        private void BuildAlignment(RoomInstance room, Transform t)
        {
            Transform wall = SocketRoot(t, ClosedSide(room), 3.81f);
            shapes = Panel(wall, 0, "LAST PUZZLE", "COPY THE SHAPES", "Match the shapes", game.AlignmentPanel);
            galleryReport = Panel(wall, -2.55f, "PUBLIC GALLERY", "SAME OR DIFFERENT?", "Start the Gallery quiz", () => game.ClassifyPanel(6));
            storeReport = Panel(wall, 2.55f, "MUNICIPAL STORE", "SAME OR DIFFERENT?", "Start the Store quiz", () => game.ClassifyPanel(7));
            for (int i = -1; i <= 1; i++)
            {
                Box(t, "Resonance column", new Vector3(i * 1.15f, .58f, 1.3f), new Vector3(.34f, 1.15f, .34f), dark);
                Box(t, "Ceramic cap", new Vector3(i * 1.15f, 1.19f, 1.3f), new Vector3(.38f, .10f, .38f), jade, false);
            }
        }

        private void ExhibitObject(Transform wall, AnomalyDefinition definition, bool altered)
        {
            string id = definition.Id;
            float x = 1.72f;
            if (id == "LAMP_COUNT")
            {
                int count = altered ? 4 : 3;
                for (int i = 0; i < count; i++)
                    Box(wall, "Exhibit lamp", new Vector3(x + (i - (count - 1) * .5f) * .34f, .98f, -.26f),
                        new Vector3(.22f, .14f, .22f), lamp, false);
            }
            else if (id == "PHOTO_FRAME")
            {
                Box(wall, "Landscape print", new Vector3(x, .92f, -.21f), new Vector3(1.57f, .43f, .031f), jade, false);
                Box(wall, "Riverbank", new Vector3(x, .79f, -.239f), new Vector3(1.55f, .14f, .03f), dark, false);
                Box(wall, "Water tower", new Vector3(x + (altered ? .51f : -.51f), .95f, -.257f), new Vector3(.16f, .27f, .024f), paper, false);
            }
            else if (id == "DOOR_DEPTH" || id == "FLOOR_GRID")
            {
                for (int i = 0; i < 3; i++)
                {
                    if (id == "DOOR_DEPTH" && altered && i > 0) break;
                    Material material = i == 1 || (i == 2 && altered) ? paper : dark;
                    Box(wall, "Evidence swatch", new Vector3(x + (i - 1) * .37f, .94f, -.22f - .028f * i),
                        new Vector3(.33f, .30f, .048f), material, false);
                }
            }
            else
                Text(wall, altered ? definition.Altered : definition.Baseline,
                    new Vector3(x, .98f, -.29f), .092f, new Color(1, .85f, .56f));
        }

        private void Bench(Transform root, Vector3 position)
        {
            Shadow(root,position,2.24f,1.16f);
            Box(root, "Waiting bench seat", position + Vector3.up * .48f, new Vector3(1.37f, .11f, .48f), wood);
            for (int i = -1; i <= 1; i += 2)
                Box(root, "Bench leg", position + new Vector3(.51f * i, .24f, 0), new Vector3(.12f, .48f, .37f), dark);
        }

        private void Cabinet(Transform root, Vector3 position)
        {
            Shadow(root,position,2.25f,1.32f);
            Box(root, "Records cabinet", position + Vector3.up * .9f, new Vector3(1.22f, 1.8f, .55f), metal);
            for (int i = 0; i < 4; i++)
            {
                float y = .27f + .38f * i;
                Box(root, "Drawer", position + new Vector3(0, y, -.29f), new Vector3(1.13f, .34f, .044f), paint, false);
                Box(root, "Brass drawer pull", position + new Vector3(0, y - .045f, -.329f), new Vector3(.23f, .027f, .035f), trim, false);
                Box(root, "Paper drawer label", position + new Vector3(0, y + .06f, -.321f), new Vector3(.25f, .071f, .021f), paper, false);
            }
        }

        private Transform Panel(Transform root, float x, string title, string subtitle, string prompt, Action use)
        {
            var board = Box(root, title, new Vector3(x, 1.59f, -.09f), new Vector3(2.29f, .67f, .19f), dark);
            Box(root, "Brass rule", new Vector3(x, 1.58f, -.193f), new Vector3(1.99f, .014f, .014f), trim, false);
            Box(root, "Pilot indicator", new Vector3(x - .92f, 1.78f, -.197f), new Vector3(.081f, .049f, .037f), jade, false);
            Text(root, title, new Vector3(x + .03f, 1.74f, -.204f), .104f, new Color(.63f, .82f, .72f));
            Text(root, subtitle, new Vector3(x, 1.47f, -.204f), .092f, new Color(1, .88f, .64f));
            Link(board, prompt, use);
            return board.transform;
        }

        private void Text(Transform parent, string value, Vector3 position, float size, Color color)
        {
            var target = new GameObject("Lettering", typeof(TextMesh));
            target.transform.SetParent(parent, false);
            target.transform.localPosition = position;
            var text = target.GetComponent<TextMesh>();
            text.font = font;
            target.GetComponent<MeshRenderer>().sharedMaterial = ink;
            target.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            text.text = value;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.fontSize = 84;
            text.characterSize = size / 5.85f;
            float limit = size > .3f ? 10f : value == "RECEIVER" ? .49f : value == "SIGNAL LOCK" ? .75f : 1.82f;
            float width = target.GetComponent<MeshRenderer>().localBounds.size.x;
            if (width > limit) text.characterSize *= limit / width;
            UpdateAtlas(font);
            text.color = color;
        }

        private static void Link(GameObject target, string prompt, Action use) =>
            target.AddComponent<Interactable>().Configure(prompt, use);

        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool collider = true)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            var renderer = box.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (!collider) box.GetComponent<Collider>().enabled = false;
            return box;
        }

        private static GameObject Cylinder(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var shape = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = size;
            var renderer = shape.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            shape.GetComponent<Collider>().enabled = false;
            return shape;
        }

        private void OnDestroy()
        {
            Font.textureRebuilt -= UpdateAtlas;
            foreach (var item in generated) Destroy(item);
        }
    }
}
