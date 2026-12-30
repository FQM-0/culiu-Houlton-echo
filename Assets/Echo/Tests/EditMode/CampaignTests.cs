using System;
using System.Collections.Generic;
using System.IO;
using Echo;
using NUnit.Framework;
using UnityEngine;

public sealed class CampaignTests
{
    [Test]
    public void TwoHundredFiftySixSeedsProduceUniqueCompatibleRoomsAndReachableExit()
    {
        var layouts = new HashSet<int>();
        var exhibits = new HashSet<string>();
        for (int seed = -128; seed < 128; seed++)
        {
            var first = Campaign.New(seed);
            var second = Campaign.New(seed);
            Assert.That(JsonUtility.ToJson(first), Is.EqualTo(JsonUtility.ToJson(second)), $"Seed {seed}");
            Assert.That(Campaign.Valid(first), Is.True, $"Seed {seed}");
            var rooms = RoomGraph.Create(first.layout);
            Assert.That(rooms.Length, Is.EqualTo(10));
            Assert.That(RoomGraph.IsSolvable(rooms), Is.True);
            foreach (var passage in RoomGraph.Passages)
            {
                var offset = rooms[passage.B].Cell - rooms[passage.A].Cell;
                var forward = (RoomSocket)Array.IndexOf(RoomGraph.Directions, offset);
                var reverse = (RoomSocket)Array.IndexOf(RoomGraph.Directions, -offset);
                Assert.That(RoomGraph.HasSocket(rooms, passage.A, forward), Is.True);
                Assert.That(RoomGraph.HasSocket(rooms, passage.B, reverse), Is.True);
            }
            layouts.Add(first.layout);
            exhibits.Add(first.definitions[4]);
            exhibits.Add(first.definitions[5]);
        }
        Assert.That(layouts.Count, Is.EqualTo(4));
        Assert.That(exhibits.Count, Is.EqualTo(Campaign.Exhibits.Length));
    }

    [Test]
    public void ValidationRejectsOverlappingFootprints()
    {
        var rooms = RoomGraph.Create(0);
        rooms[9] = new RoomInstance(9, 0, 0, "Collision", RoomTemplate.Exit);
        Assert.That(RoomGraph.IsSolvable(rooms), Is.False);
    }

    [Test]
    public void AFailedReportPreservesEvidenceAndPaysNothing()
    {
        var state = Campaign.New(22);
        Assert.That(Campaign.Report(state, 2), Is.EqualTo(PuzzleResult.MissingEvidence));
        ReadAndScan(state, 2, 3);
        int stable = Campaign.Altered(state, 2) ? 3 : 2;
        Assert.That(Campaign.Report(state, stable), Is.EqualTo(PuzzleResult.Incorrect));
        Assert.That(state.calibrated | state.fragments, Is.Zero);
        Assert.That(state.references & state.inspections, Is.EqualTo(12));
        int discrepancy = stable == 2 ? 3 : 2;
        Assert.That(Campaign.Report(state, discrepancy), Is.EqualTo(PuzzleResult.Accepted));
        Assert.That(Campaign.Report(state, discrepancy), Is.EqualTo(PuzzleResult.AlreadyComplete));
        Assert.That(state.fragments, Is.EqualTo(1));
    }

    [Test]
    public void OffscreenVariantSwapCannotChangeReadOrSampledEvidence()
    {
        var state = Campaign.New(42);
        Campaign.Read(state, 6);
        Assert.That(Campaign.Shift(state, 6), Is.False);
        string previous = state.definitions[5];
        Assert.That(Campaign.Shift(state, 7), Is.True);
        Assert.That(state.definitions[5], Is.Not.EqualTo(previous));
        Assert.That(Campaign.Shift(state, 7), Is.False);
        Assert.That(state.revision, Is.EqualTo(1));
        Assert.That(Campaign.Valid(state), Is.True);
    }

    [Test]
    public void ClassificationAndPartialAlignmentRestoreWithoutRepeatPayouts()
    {
        RunState state = ThroughExhibits(-772);
        Assert.That(Campaign.Align(state, Campaign.SymbolFor(state, 0)), Is.EqualTo(PuzzleResult.Accepted));
        state = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(state));
        Assert.That(Campaign.Valid(state), Is.True);
        Assert.That(state.alignment, Is.EqualTo(1));
        Assert.That(Campaign.Align(state, Campaign.SymbolFor(state, 2)), Is.EqualTo(PuzzleResult.Incorrect));
        Assert.That(state.alignment, Is.EqualTo(1));
        Assert.That(state.fragments, Is.EqualTo(7));
        for (int i = 1; i < 3; i++) Assert.That(Campaign.Align(state, Campaign.SymbolFor(state, i)), Is.EqualTo(PuzzleResult.Accepted));
        Assert.That(state.calibrated, Is.EqualTo(7));
        Assert.That(Campaign.Align(state, 0), Is.EqualTo(PuzzleResult.AlreadyComplete));
        Assert.That(Campaign.Valid(state), Is.True);
    }

    [Test]
    public void SaveRoundTripFallsBackToBackupAndKeepsBackupAfterRecovery()
    {
        string directory = Path.Combine(Path.GetTempPath(), "echo-test-" + Guid.NewGuid());
        try
        {
            var store = new SaveStore(directory);
            var initial = Campaign.New(15);
            Assert.That(store.TrySave(initial), Is.True);
            var progressed = ThroughExhibits(15);
            Assert.That(store.TrySave(progressed), Is.True);
            Assert.That(store.TryLoad(out RunState loaded, out string notice), Is.True);
            Assert.That(JsonUtility.ToJson(loaded), Is.EqualTo(JsonUtility.ToJson(progressed)));
            Assert.That(notice, Is.Empty);
            string path = Path.Combine(directory, "annex.json");
            File.WriteAllText(path, "{broken checkpoint");
            Assert.That(store.TryLoad(out loaded, out notice), Is.True);
            Assert.That(loaded.fragments, Is.Zero);
            Assert.That(notice, Does.Contain("recovered"));
            Assert.That(store.TrySave(loaded), Is.True);
            Assert.That(File.Exists(path + ".bak"), Is.True);
            File.WriteAllText(path, "{}");
            File.WriteAllText(path + ".bak", "{}");
            Assert.That(store.TryLoad(out loaded, out notice), Is.False);
            Assert.That(loaded, Is.Null);
            Assert.That(notice, Does.Contain("could not be recovered"));
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    [Test]
    public void SaveRejectsForgedPrerequisitesAndMissingVariantIds()
    {
        var state = Campaign.New(0);
        state.calibrated = 7;
        state.fragments = 7;
        state.alignment = 3;
        state.finished = true;
        Assert.That(Campaign.Valid(state), Is.False);
        state = Campaign.New(1);
        state.definitions[5] = state.definitions[4];
        Assert.That(Campaign.Valid(state), Is.False);
    }

    private static void ReadAndScan(RunState state, int first, int last)
    {
        state.receiver = true;
        for (int room = first; room <= last; room++)
        {
            Campaign.Read(state, room);
            Assert.That(Campaign.Scan(state, room), Is.True);
        }
    }

    private static RunState ThroughExhibits(int seed)
    {
        var state = Campaign.New(seed);
        ReadAndScan(state, 2, 7);
        Assert.That(Campaign.Report(state, Campaign.Altered(state, 2) ? 2 : 3), Is.EqualTo(PuzzleResult.Accepted));
        Assert.That(Campaign.Report(state, Campaign.Altered(state, 4) ? 4 : 5), Is.EqualTo(PuzzleResult.Accepted));
        for (int room = 6; room < 8; room++)
        {
            bool altered = Campaign.Altered(state, room);
            Assert.That(Campaign.Classify(state, room, !altered), Is.EqualTo(PuzzleResult.Incorrect));
            Assert.That(Campaign.Classify(state, room, altered), Is.EqualTo(PuzzleResult.Accepted));
            Assert.That(Campaign.Classify(state, room, altered), Is.EqualTo(PuzzleResult.AlreadyComplete));
        }
        return state;
    }
}
