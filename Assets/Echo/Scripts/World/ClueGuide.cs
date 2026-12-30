using UnityEngine;

namespace Echo
{
    public sealed partial class EchoWorld
    {
        private readonly Transform[] clues = new Transform[RoomGraph.Count];
        private Transform passageReport, soundReport, galleryReport, storeReport, shapes, exit;

        internal (Transform target, string task) NextStep()
        {
            var state = game.State;
            if (!state.receiver) return (pickup.transform, "the radio");
            if (state.calibrated == 7)
            {
                if (state.poolStage == 0) return (poolDrain, "the pool drain button");
                if (state.poolStage == 1) return (poolPower, "the pool exit power button");
                return (exit, "the open exit by the pool");
            }
            if (state.fragments == 7) return (shapes, "the shape puzzle");

            int first = state.calibrated == 0 ? 2 : state.calibrated == 1 ? 4 : 6;
            int complete = state.references & state.inspections;
            for (int id = first; id <= first + 1; id++)
                if ((complete & (1 << id)) == 0)
                    return (clues[id], rooms[id].Name);

            if (first == 2) return (passageReport, "the sign quiz in Index Hall");
            if (first == 4) return (soundReport, "the sound quiz in Index Hall");
            return (state.examinedExhibits & (1 << 6)) == 0
                ? (galleryReport, "the Gallery quiz")
                : (storeReport, "the Store quiz");
        }

        internal void GuideToNext()
        {
            var target = NextStep().target;
            var player = game.Player;
            Vector3 spot = target.position - target.forward * (target == pickup.transform ? 1.55f : .85f);
            // Approach from the aisle to avoid desks and cabinets against the wall.
            if (target != pickup.transform)
                spot -= target.right * (target.localPosition.x * .37f);
            spot.y = .045f;
            StreamBanks(spot);
            player.FaceTarget(spot, target.position);
            Stream(player.View, RoomAt(spot), false);
            Physics.SyncTransforms();
        }
    }
}
