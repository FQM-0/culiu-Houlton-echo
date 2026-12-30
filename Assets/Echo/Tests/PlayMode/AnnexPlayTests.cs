using System;
using System.Collections;
using System.IO;
using Echo;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

public sealed class AnnexPlayTests
{
    private EchoGame game;
    private string saveDirectory;

    [UnitySetUp]
    public IEnumerator Boot()
    {
        yield return SceneManager.LoadSceneAsync("Bootstrap");
        yield return null;
        game = UnityEngine.Object.FindAnyObjectByType<EchoGame>();
        Assert.That(game, Is.Not.Null);
        saveDirectory = Path.Combine(Path.GetTempPath(), "echo-play-" + Guid.NewGuid());
        game.Store = new SaveStore(saveDirectory);
    }

    [UnityTearDown]
    public IEnumerator Clean()
    {
        if (game != null) UnityEngine.Object.Destroy(game.gameObject);
        yield return null;
        if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
    }

    [UnityTest]
    public IEnumerator GuidedRouteReachesEveryClueAndExit()
    {
        for (int layout = 0; layout < 4; layout++)
        {
            var state = Campaign.New(10 + layout);
            state.layout = layout;
            game.Begin(state);
            yield return null;
            for (int step = 0; step <= 14; step++)
            {
                game.GoToClue();
                yield return null;
                var target = game.World.NextStep().target;
                var focus = game.Player.FindFocus(EchoGame.InteractionRange);
                Physics.Raycast(game.Player.View.transform.position, game.Player.View.transform.forward, out var hit, EchoGame.InteractionRange, ~(1 << 2), QueryTriggerInteraction.Ignore);
                Assert.That(focus, Is.Not.Null, $"Layout {layout} step {step} {target.name} at {target.position} player {game.Player.transform.position} camera {game.Player.View.transform.position} forward {game.Player.View.transform.forward} hit {hit.collider?.name}");
                Assert.That(focus, Is.SameAs(target.GetComponent<Interactable>()), $"Layout {layout} step {step}");
                if (step == 12)
                {
                    game.Finish();
                    Assert.That(state.finished, Is.False, "Exit must wait for the pool task.");
                    game.PoolAction(1);
                    Assert.That(state.poolStage, Is.Zero, "Drain before enabling exit power.");
                }
                focus.Use();
                if (step == 12 || step == 13)
                {
                    Assert.That(state.poolStage, Is.EqualTo(step - 11));
                    Assert.That(game.Store.TryLoad(out var saved, out _), Is.True);
                    Assert.That(saved.poolStage, Is.EqualTo(state.poolStage), "Pool progress must save.");
                    foreach (var item in game.World.GetComponentsInChildren<Transform>(true))
                    {
                        if (item.name == "Pooled rain") Assert.That(item.gameObject.activeSelf, Is.False);
                        if (item.name == "Exit ready light") Assert.That(item.gameObject.activeSelf, Is.EqualTo(step == 13));
                    }
                }
                if (step == 3 || step == 6)
                {
                    int first = step == 3 ? 2 : 4;
                    var position = game.Player.transform.position;
                    bool changed = Campaign.Altered(state, first);
                    game.Report(changed ? first + 1 : first);
                    Assert.That(game.Player.transform.position, Is.EqualTo(position));
                    Assert.That(game.Screen, Is.EqualTo(EchoScreen.Report));
                    game.Report(changed ? first : first + 1);
                }
                if (step == 9 || step == 10)
                    game.Classify(step - 3, Campaign.Altered(state, step - 3));
                if (step == 11)
                    for (int i = 0; i < 3; i++) game.Align(Campaign.SymbolFor(state, i));
            }
            Assert.That(state.finished, Is.True);
        }
    }

    [UnityTest]
    public IEnumerator CharacterControllerCrossesPortalAndStopsAtWall()
    {
        game.Begin(Campaign.New(14));
        yield return null;
        var player = game.Player;
        for (int frame = 0; frame < 245; frame++)
            player.Tick(Vector2.up, Vector2.zero, game.Settings, .02f);
        int at = game.World.RoomAt(player.transform.position);
        Assert.That(at, Is.EqualTo(1), "Expected the first portal to cross and the chamber gate to block.");
        Assert.That(player.transform.position.y, Is.InRange(-.08f, .15f));
        game.Pause();
        var paused = player.transform.position;
        yield return null;
        Assert.That(player.transform.position, Is.EqualTo(paused));
        Assert.That(AudioListener.pause, Is.True);
        game.Resume();
        Assert.That(AudioListener.pause, Is.False);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator OffscreenShiftWaitsForExitAndRebuildsEvidence()
    {
        game.Begin(Campaign.New(25));
        yield return null;
        var rooms = game.World.Rooms;
        game.Player.Warp(rooms[6].Origin + Vector3.up * .08f, 0);
        game.World.Stream(game.Player.View, 6, true);
        Assert.That(game.State.revision, Is.Zero);
        var away = (rooms[0].Origin - rooms[6].Origin).normalized;
        float yaw = Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg;
        // Just beyond the threshold, the display is still within the camera's far plane.
        var threshold = rooms[6].Origin + away * 5 + Vector3.up * .08f;
        game.Player.Warp(threshold, yaw + 180);
        game.World.Stream(game.Player.View, 0, true);
        Assert.That(game.State.revision, Is.Zero, "The occupied display remains in the camera frustum.");
        game.Player.Warp(threshold, yaw);
        game.World.Stream(game.Player.View, 0, true);
        Assert.That(game.State.revision, Is.EqualTo(1));
        Assert.That(Campaign.Valid(game.State), Is.True);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator TwoSeedDispatchesCanFinishMutedAndRestoreCheckpoint()
    {
        foreach (int seed in new[] { 8, 47 })
        {
            game.Begin(Campaign.New(seed));
            game.Settings.master = 0;
            game.ApplySettings();
            yield return null;
            var quiet = game.World.Rooms[0].Origin;
            game.Player.Warp(quiet + new Vector3(1.42f, .08f, -1.6f), 0);
            game.Player.View.transform.localRotation = Quaternion.Euler(21, 0, 0);
            yield return null;
            game.Player.View.transform.localRotation = Quaternion.Euler(21, 0, 0);
            var pickup = game.Player.FindFocus(EchoGame.InteractionRange);
            Assert.That(pickup, Is.Not.Null);
            Assert.That(pickup.Prompt, Does.Contain("Receiver"));
            pickup.Use();
            Assert.That(game.State.receiver, Is.True);
            game.Tutorial();
            game.Resume();
            for (int room = 2; room <= 3; room++) Record(room);
            game.Report(Campaign.Altered(game.State, 2) ? 3 : 2);
            Assert.That(game.State.fragments, Is.Zero);
            game.Report(Campaign.Altered(game.State, 2) ? 2 : 3);
            for (int room = 4; room <= 5; room++) Record(room);
            game.Report(Campaign.Altered(game.State, 4) ? 4 : 5);
            for (int room = 6; room <= 7; room++)
            {
                Record(room);
                game.ClassifyPanel(room);
                game.Classify(room, Campaign.Altered(game.State, room));
                game.Resume();
            }
            game.AlignmentPanel();
            game.Align(Campaign.SymbolFor(game.State, 0));
            game.Continue();
            Assert.That(game.State.alignment, Is.EqualTo(1));
            Assert.That(game.World.RoomAt(game.Player.transform.position), Is.EqualTo(1));
            game.AlignmentPanel();
            game.Align(Campaign.SymbolFor(game.State, 1));
            game.Align(Campaign.SymbolFor(game.State, 2));
            game.PoolAction(0);
            game.PoolAction(1);
            game.Finish();
            Assert.That(game.State.finished, Is.True);
            Assert.That(game.Screen, Is.EqualTo(EchoScreen.Complete));
            yield return null;
        }
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator PoolDeckLeadsToReleaseInBothOrientations()
    {
        foreach (int layout in new[] { 0, 2 })
        {
            var state = Campaign.New(22);
            state.layout = layout;
            game.Begin(state);
            yield return null;
            var player = game.Player;
            float sign = layout == 0 ? 1 : -1;
            player.Warp(new Vector3(0, .06f, 14 * sign), sign > 0 ? 0 : 180);
            Physics.SyncTransforms();
            void Walk(Vector2 direction, int frames)
            {
                for (int i = 0; i < frames; i++)
                    player.Tick(direction, Vector2.zero, game.Settings, .02f);
            }
            Walk(Vector2.up, 60);
            Assert.That(player.transform.position.z * sign, Is.LessThan(16));
            Walk(Vector2.right, 122);
            Walk(Vector2.up, 345);
            Walk(Vector2.left, 122);
            Assert.That(game.World.RoomAt(player.transform.position), Is.EqualTo(9));
            Assert.That(player.FindFocus(EchoGame.InteractionRange)?.Prompt, Is.EqualTo("Leave the Annex"));
        }
    }

    [UnityTest]
    public IEnumerator BriefingUsesCurrentBindingsAndLeavesDispatchPlayable()
    {
        game.Settings.keys[4] = "Q";
        game.BeginNew();
        yield return null;
        Assert.That(game.Screen, Is.EqualTo(EchoScreen.Briefing));
        var root = game.GetComponent<UIDocument>().rootVisualElement;
        Assert.That(root.Query<Label>().ToList().Exists(label => label.text.Contains("[Q]")), Is.True);
        game.Resume();
        Assert.That(game.Screen, Is.EqualTo(EchoScreen.Playing));
        game.PickupReceiver();
        game.Continue();
        Assert.That(game.Screen, Is.EqualTo(EchoScreen.Playing));
        Assert.That(game.State.receiver, Is.True);
    }

    [UnityTest]
    public IEnumerator FoldedRoutesAreWalkableInBothDirections()
    {
        game.Settings.reduced = false;
        game.Settings.bob = false;
        var player = game.Player;
        for (int layout = 0; layout < 4; layout++)
        {
            var run = Campaign.New(19);
            run.layout = layout;
            game.Begin(run);
            yield return null;
            foreach (int room in new[] { 2, 3, 6, 7 })
            {
                Vector3 destination = game.World.Rooms[room].Origin;
                int side = (int)Mathf.Sign(destination.x);
                Vector3 origin = new Vector3(side * 3, .06f, destination.z);
                player.Warp(origin, side * 90);
                int before = game.World.FoldCount;
                for (int direction = 1; direction >= -1; direction -= 2)
                {
                    float goal = direction == 1 ? RoomGraph.WingOffset : 3;
                    int steps = 0;
                    while (Mathf.Abs(Mathf.Abs(player.transform.position.x) - goal) > .12f && steps++ < 2500)
                    {
                        float x = Mathf.Abs(player.transform.position.x);
                        int next = direction == 1 ? Mathf.CeilToInt((x-.7f)/4) : Mathf.FloorToInt((x+.7f)/4);
                        float lane = next >= 2 && next <= 10 ? (next % 2 == 0 ? -1.52f : 1.52f) : 0;
                        float offset = (origin.z - player.transform.position.z) * side;
                        float lateral = lane - offset;
                        Vector2 move = Mathf.Abs(lateral) > .08f ? Vector2.right * Mathf.Sign(lateral) : Vector2.up * direction;
                        Vector3 previous = player.transform.position;
                        player.Tick(move, Vector2.zero, game.Settings, .03f);
                        game.World.Traverse(player, previous);
                        game.World.Stream(player.View, game.World.RoomAt(player.transform.position), false);
                    }
                    Assert.That(steps, Is.LessThan(2500), $"Layout {layout} room {room} direction {direction} stopped at {player.transform.position}");
                    Assert.That(game.World.RoomAt(player.transform.position), Is.EqualTo(direction == 1 ? room : room < 6 ? 1 : 0));
                }
                Assert.That(game.World.FoldCount - before, Is.InRange(2, 3));
            }
        }
    }

    [UnityTest]
    public IEnumerator SustainedSlowFramesReduceEffectsAndRecoverAfterStableFrames()
    {
        game.Begin(Campaign.New(91));
        yield return null;
        game.Settings.lowQuality = false;
        game.Settings.fpsCap = 60;
        game.ApplySettings();
        var profile = game.Player.GetComponent<UnityEngine.Rendering.Volume>().sharedProfile;
        Assert.That(profile.TryGet<UnityEngine.Rendering.Universal.Bloom>(out var bloom), Is.True);
        game.Player.AdaptEffects(.12f, game.Settings);
        Assert.That(bloom.active, Is.True, "One stall must not toggle effects.");
        for (int i = 0; i < 50; i++) game.Player.AdaptEffects(.05f, game.Settings);
        Assert.That(bloom.active, Is.False);
        for (int i = 0; i < 1800; i++) game.Player.AdaptEffects(.01f, game.Settings);
        Assert.That(bloom.active, Is.True);
        Assert.That(game.Player.View.cullingMask & (1 << 4), Is.Zero);
        game.State.calibrated = 7;
        game.World.Stream(game.Player.View, 0, false);
        Assert.That(game.Player.View.cullingMask & (1 << 4), Is.Not.Zero);
    }

    private void Record(int room)
    {
        game.Reference(room);
        game.Resume();
        game.Scan(room);
        game.Resume();
    }
}
