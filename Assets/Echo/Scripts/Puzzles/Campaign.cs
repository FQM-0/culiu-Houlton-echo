using System;
using System.Collections.Generic;

namespace Echo
{
    public enum PuzzleResult { MissingEvidence, Incorrect, Accepted, AlreadyComplete }

    public sealed class AnomalyDefinition
    {
        public readonly string Id;
        public readonly string Label;
        public readonly string Baseline;
        public readonly string Altered;
        public readonly int[] ReferenceTones;
        public readonly int[] AlteredTones;

        public AnomalyDefinition(string id, string label, string baseline, string altered,
            int[] referenceTones = null, int[] alteredTones = null)
        {
            Id = id;
            Label = label;
            Baseline = baseline;
            Altered = altered;
            ReferenceTones = referenceTones;
            AlteredTones = alteredTones;
        }
    }

    [Serializable]
    public sealed class RunState
    {
        public int schema = 1;
        public int seed;
        public int layout;
        public int revision;
        public int checkpoint;
        public bool receiver;
        public bool finished;
        public int references;
        public int inspections;
        public int examinedExhibits;
        public int calibrated;
        public int fragments;
        public int alignment;
        public int poolStage;
        public string[] definitions;
        public bool[] altered;
        public string timestamp;
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Campaign
    {
        public static readonly string[] Symbols = { "CIRCLE", "TRIANGLE", "DIAMOND" };
        public static readonly string[] Memory =
        {
            "I. ARRIVAL  ·  We recorded the route into the shelter by hand. Every turn had a name.",
            "II. RIVER  ·  During the flood the lights went out. The shelter still knew our voices.",
            "III. RETURN  ·  Put the memories back in the order they happened. The building will remember the door."
        };
        public static readonly AnomalyDefinition Juniper = new AnomalyDefinition("DUP_JUNIPER", "Door sign", "JUNIPER  /  J-17", "ALDER  /  A-26");
        public static readonly AnomalyDefinition Alder = new AnomalyDefinition("DUP_ALDER", "Door sign", "ALDER  /  A-26", "JUNIPER  /  J-17");
        public static readonly AnomalyDefinition Inlet = new AnomalyDefinition("RECEIVER_TONES", "Inlet recording",
            "LOW / HIGH / MID", "LOW / MID / HIGH", new[] { 1, 3, 2 }, new[] { 1, 2, 3 });
        public static readonly AnomalyDefinition Spillway = new AnomalyDefinition("ECHO_DELAY", "Spillway recording",
            "LOW / MID / HIGH · return at 900 ms", "LOW / MID / HIGH · return at 300 ms",
            new[] { 1, 2, 3 }, new[] { 1, 2, 3 });
        public static readonly AnomalyDefinition[] Exhibits =
        {
            new AnomalyDefinition("ARCH_CLOCK", "Flood clock", "04:17", "07:41"),
            new AnomalyDefinition("SHELF_PATTERN", "Transfer labels", "CIRCLE / TRIANGLE / DIAMOND", "CIRCLE / TRIANGLE / TRIANGLE"),
            new AnomalyDefinition("DOOR_DEPTH", "Survey recess", "3 marked depth bands", "1 marked depth band"),
            new AnomalyDefinition("PANEL_ARROW", "Evacuation pointer", "LEFT to the river", "RIGHT to the river"),
            new AnomalyDefinition("LAMP_COUNT", "Inspection fixtures", "Three fixtures", "Four fixtures"),
            new AnomalyDefinition("PHOTO_FRAME", "River photograph", "Tower on the left bank", "Tower on the right bank"),
            new AnomalyDefinition("FLOOR_GRID", "Sample linoleum", "Dark / Light / Dark", "Dark / Light / Light"),
            new AnomalyDefinition("ARCHIVE_LABEL", "Cabinet registry", "M41 / M42 / M43", "M41 / M42 / M42")
        };
        private static readonly AnomalyDefinition[] Primary = { Juniper, Alder, Inlet, Spillway };

        public static RunState New(int seed)
        {
            var random = new System.Random(seed);
            var state = new RunState { seed = seed, definitions = new string[6], altered = new bool[6] };
            for (int attempt = 0; attempt < 4; attempt++)
            {
                state.layout = random.Next(4);
                if (RoomGraph.IsSolvable(RoomGraph.Create(state.layout))) break;
                state.layout = 0;
            }
            for (int i = 0; i < Primary.Length; i++) state.definitions[i] = Primary[i].Id;
            state.definitions[4] = Exhibits[random.Next(Exhibits.Length)].Id;
            int other = random.Next(Exhibits.Length - 1);
            if (Exhibits[other].Id == state.definitions[4]) other = Exhibits.Length - 1;
            state.definitions[5] = Exhibits[other].Id;
            state.altered[random.Next(2)] = true;
            state.altered[random.Next(2, 4)] = true;
            state.altered[random.Next(4, 6)] = true;
            return state;
        }

        public static AnomalyDefinition Definition(RunState state, int room)
        {
            int slot = room - 2;
            if (slot < 4) return Primary[slot];
            return Array.Find(Exhibits, item => item.Id == state.definitions[slot]);
        }

        public static bool Altered(RunState state, int room) => state.altered[room - 2];
        public static string Live(RunState state, int room)
        {
            var definition = Definition(state, room);
            return Altered(state, room) ? definition.Altered : definition.Baseline;
        }
        public static void Read(RunState state, int room) => state.references |= 1 << room;
        public static bool Scan(RunState state, int room)
        {
            if (!state.receiver || room < 2 || room > 7) return false;
            state.inspections |= 1 << room;
            return true;
        }

        private static bool HasEvidence(RunState state, int mask) =>
            (state.references & state.inspections & mask) == mask;

        public static PuzzleResult Report(RunState state, int room)
        {
            if (room < 2 || room > 5) return PuzzleResult.MissingEvidence;
            int beat = (room - 2) / 2;
            int flag = 1 << beat;
            if ((state.calibrated & flag) != 0) return PuzzleResult.AlreadyComplete;
            if (!HasEvidence(state, 12 << (beat * 2))) return PuzzleResult.MissingEvidence;
            if (!Altered(state, room)) return PuzzleResult.Incorrect;
            state.fragments |= flag;
            state.calibrated |= flag;
            state.checkpoint = 1;
            return PuzzleResult.Accepted;
        }

        public static PuzzleResult Classify(RunState state, int room, bool altered)
        {
            if (room < 6 || room > 7 || (state.calibrated & 3) != 3 || !HasEvidence(state, 1 << room))
                return PuzzleResult.MissingEvidence;
            int flag = 1 << room;
            if ((state.examinedExhibits & flag) != 0) return PuzzleResult.AlreadyComplete;
            if (Altered(state, room) != altered) return PuzzleResult.Incorrect;
            state.examinedExhibits |= flag;
            if (state.examinedExhibits == 192) state.fragments |= 4;
            return PuzzleResult.Accepted;
        }

        public static int SymbolFor(RunState state, int fragment) => ((state.seed & int.MaxValue) % 3 + fragment) % 3;

        public static PuzzleResult Align(RunState state, int symbol)
        {
            if (state.calibrated == 7) return PuzzleResult.AlreadyComplete;
            if (state.fragments != 7) return PuzzleResult.MissingEvidence;
            if (symbol != SymbolFor(state, state.alignment))
            {
                return PuzzleResult.Incorrect;
            }
            state.alignment++;
            if (state.alignment == 3)
            {
                state.calibrated |= 4;
                state.checkpoint = 8;
            }
            return PuzzleResult.Accepted;
        }

        public static bool Shift(RunState state, int room)
        {
            if (room < 6 || room > 7 || state.revision != 0 ||
                ((state.references | state.inspections | state.examinedExhibits) & (1 << room)) != 0)
                return false;
            int start = (int)((uint)state.seed % Exhibits.Length);
            var candidate = Exhibits[start];
            while (Array.IndexOf(state.definitions, candidate.Id) >= 0)
            {
                start = (start + 1) % Exhibits.Length;
                candidate = Exhibits[start];
            }
            // Exhibits share the same immutable chassis, footprint and sockets.
            state.definitions[room - 2] = candidate.Id;
            state.revision++;
            return true;
        }

        public static bool Valid(RunState state)
        {
            if (state == null || state.schema != 1 || state.layout < 0 || state.layout > 3 ||
                state.revision < 0 || state.revision > 1 || state.definitions?.Length != 6 ||
                state.altered?.Length != 6 || (state.references & ~253) != 0 ||
                (state.inspections & ~252) != 0 || (state.examinedExhibits & ~192) != 0 ||
                (state.calibrated & ~7) != 0 || (state.fragments & ~7) != 0 ||
                (state.fragments & 3) != (state.calibrated & 3) ||
                state.alignment < 0 || state.alignment > 3)
                return false;
            if ((state.inspections != 0 || state.calibrated != 0) && !state.receiver) return false;
            if ((state.calibrated & 2) != 0 && (state.calibrated & 1) == 0) return false;
            if (state.examinedExhibits != 0 && ((state.calibrated & 3) != 3 ||
                !HasEvidence(state, state.examinedExhibits))) return false;
            if (((state.fragments & 4) != 0) != (state.examinedExhibits == 192)) return false;
            if (state.alignment > 0 && state.fragments != 7) return false;
            if (((state.calibrated & 4) != 0) != (state.alignment == 3)) return false;
            if (state.poolStage < 0 || state.poolStage > 2 || (state.poolStage > 0 && state.calibrated != 7)) return false;
            if (state.finished && state.calibrated != 7) return false;
            if (state.checkpoint != (state.calibrated == 7 ? 8 : state.calibrated != 0 ? 1 : 0)) return false;
            var ids = new HashSet<string>();
            for (int i = 0; i < 6; i++)
            {
                if (!ids.Add(state.definitions[i])) return false;
                if (i < 4 && Primary[i].Id != state.definitions[i]) return false;
                if (i >= 4 && Definition(state, i + 2) == null) return false;
                if (i % 2 == 0 && state.altered[i] == state.altered[i + 1]) return false;
            }
            return ((state.calibrated & 1) == 0 || HasEvidence(state, 12)) &&
                   ((state.calibrated & 2) == 0 || HasEvidence(state, 48)) &&
                   RoomGraph.IsSolvable(RoomGraph.Create(state.layout));
        }
    }
}
