using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Echo;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

public sealed class PresentationTests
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
        saveDirectory = Path.Combine(Path.GetTempPath(), "echo-presentation-" + Guid.NewGuid());
        game.Store = new SaveStore(saveDirectory);
        var settings = game.Settings;
        settings.fpsCap = 60;
        settings.lowQuality = false;
        settings.reduced = false;
        settings.master = 1f;
        settings.sensitivity = .1f;
        settings.fov = 68;
        settings.keys = null;
        game.Input.Apply(settings);
        game.ApplySettings();
    }

    [UnityTearDown]
    public IEnumerator Clean()
    {
        if (game != null) UnityEngine.Object.Destroy(game.gameObject);
        yield return null;
        if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
    }

    [UnityTest]
    public IEnumerator FrameRateCapSliderIsDraggableAndAppliesPersistedCap()
    {
        game.Begin(Campaign.New(25));
        yield return null;
        game.Pause();
        game.ShowSettings();
        for (int i = 0; i < 3; i++) yield return null;
        var root = game.GetComponent<UIDocument>().rootVisualElement;
        var slider = root.Q<Slider>("fps-cap-slider");
        Assert.That(slider, Is.Not.Null);
        Assert.That(slider.lowValue, Is.EqualTo(EchoSettings.MinFpsCap));
        Assert.That(slider.highValue, Is.EqualTo(EchoSettings.MaxFpsCap));
        Assert.That(slider.showInputField, Is.False, "The FPS cap is drag-only and has no numeric text field.");
        Assert.That(slider.ClassListContains("echo-fps-slider"), Is.True);
        var dragger = slider.Q<VisualElement>(className: "unity-base-slider__dragger");
        Assert.That(dragger, Is.Not.Null);
        Assert.That(dragger.worldBound.width, Is.GreaterThan(0));
        Assert.That(slider.panel, Is.Not.Null);

        slider.value = 144;
        yield return null;
        Assert.That(game.Settings.fpsCap, Is.EqualTo(144));
        Assert.That(Application.targetFrameRate, Is.EqualTo(144));
        Assert.That(root.Q<Label>(className: "echo-slider-value").text, Is.EqualTo("144 FPS"));

        slider.value = 999;
        yield return null;
        Assert.That(slider.value, Is.EqualTo(EchoSettings.MaxFpsCap));
        Assert.That(game.Settings.fpsCap, Is.EqualTo(EchoSettings.MaxFpsCap));
        Assert.That(Application.targetFrameRate, Is.EqualTo(EchoSettings.MaxFpsCap));

        game.EndSettings();
        Assert.That(game.Store.LoadSettings().fpsCap, Is.EqualTo(EchoSettings.MaxFpsCap));
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator StaticBatchingKeepsImmutableShellsWhileGameplayObjectsStayLive()
    {
        game.Begin(Campaign.New(25));
        yield return null;
        Assert.That(game.World.BatchedRenderers, Is.GreaterThan(300));
        var batch = game.World.transform.Find("Morning Stair/Static geometry");
        Assert.That(batch, Is.Not.Null);
        var combined = batch.GetComponentInChildren<MeshRenderer>();
        Assert.That(combined, Is.Not.Null);
        Assert.That(combined.isPartOfStaticBatch, Is.True);
        var combinedMesh = combined.GetComponent<MeshFilter>().sharedMesh;
        Assert.That(combinedMesh, Is.Not.Null);
        Assert.That(combinedMesh.subMeshCount, Is.GreaterThan(1));
        int shell = 0;
        foreach (Transform child in batch)
        {
            var renderer = child.GetComponent<MeshRenderer>();
            if (renderer != null && renderer.isPartOfStaticBatch) shell++;
        }
        Assert.That(shell, Is.GreaterThan(100));
        var gate = GameObject.Find("Locked Morning Stair");
        Assert.That(gate, Is.Not.Null);
        Assert.That(gate.activeSelf, Is.True);
        Assert.That(gate.transform.IsChildOf(batch), Is.False);

        var quiet = game.World.Rooms[0].Origin;
        game.Player.Warp(quiet + new Vector3(1.42f, .08f, -1.6f), 0);
        game.Player.View.transform.localRotation = Quaternion.Euler(21, 0, 0);
        Physics.SyncTransforms();
        var focus = game.Player.FindFocus(EchoGame.InteractionRange);
        Assert.That(focus, Is.Not.Null);
        Assert.That(focus.Prompt, Does.Contain("Receiver"));
        focus.Use();
        Assert.That(game.State.receiver, Is.True);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator QualityAndReducedIntensityTogglePresentationFeatures()
    {
        game.Begin(Campaign.New(25));
        yield return null;
        var cameraData = game.Player.View.GetComponent<UniversalAdditionalCameraData>();
        var volume = game.Player.GetComponent<Volume>();
        Assert.That(cameraData, Is.Not.Null);
        Assert.That(volume, Is.Not.Null);
        Assert.That(cameraData.renderPostProcessing, Is.True);
        Assert.That(volume.enabled, Is.True);

        game.Settings.reduced = true;
        game.Settings.lowQuality = true;
        game.ApplySettings();
        Assert.That(Shader.GetGlobalFloat("_EchoReduced"), Is.EqualTo(1f));
        Assert.That(cameraData.renderPostProcessing, Is.False);
        Assert.That(volume.enabled, Is.False);

        game.Settings.reduced = false;
        game.Settings.lowQuality = false;
        game.ApplySettings();
        Assert.That(Shader.GetGlobalFloat("_EchoReduced"), Is.EqualTo(0f));
        Assert.That(cameraData.renderPostProcessing, Is.True);
        Assert.That(volume.enabled, Is.True);
    }

    [UnityTest]
    public IEnumerator CrossAspectUiLayoutStaysInsideViewport()
    {
        var sizes = new[]
        {
            new Vector2Int(1280, 720), new Vector2Int(1920, 1200), new Vector2Int(2560, 1080),
            new Vector2Int(1080, 1920), new Vector2Int(2340, 1080)
        };
        var panel = game.GetComponent<UIDocument>().panelSettings;
        foreach (var size in sizes)
        {
            var target = new RenderTexture(size.x, size.y, 0, RenderTextureFormat.ARGB32);
            panel.targetTexture = target;
            yield return null;
            string label = $" at {size.x}x{size.y}";

            game.Main();
            for (int i = 0; i < 3; i++) yield return null;
            var root = game.GetComponent<UIDocument>().rootVisualElement;
            Rect view = root.worldBound;
            Assert.That(view.width, Is.GreaterThan(0), label);
            var quit = root.Query<Button>().ToList().Find(button => button.text == "Quit");
            AssertInside(quit, view, "Quit" + label);
            AssertInside(root.Q<Label>(className: "echo-controls"), view, "Controls" + label);

            game.ShowSettings();
            for (int i = 0; i < 3; i++) yield return null;
            root = game.GetComponent<UIDocument>().rootVisualElement;
            view = root.worldBound;
            var done = root.Query<Button>().ToList().Find(button => button.text == "Done");
            AssertInside(done, view, "Done" + label);
            var slider = root.Q<Slider>("fps-cap-slider");
            AssertInside(slider, view, "FPS slider" + label);
            Assert.That(slider.worldBound.width, Is.GreaterThan(80), "FPS slider must stay draggable" + label);
            AssertInside(root.Q<Label>(className: "echo-slider-value"), view, "FPS readout" + label);
            var scroll = root.Q<ScrollView>();
            Assert.That(scroll.horizontalScrollerVisibility, Is.EqualTo(ScrollerVisibility.Hidden), label);
            Assert.That(scroll.contentContainer.layout.width, Is.LessThanOrEqualTo(scroll.layout.width + 1f),
                "Settings must not overflow horizontally" + label);

            game.Begin(Campaign.New(25));
            yield return null;
            yield return null;
            root = game.GetComponent<UIDocument>().rootVisualElement;
            view = root.worldBound;
            AssertInside(root.Q<Label>(className: "echo-location"), view, "Location" + label);
            AssertInside(root.Q<Label>(className: "echo-objective"), view, "Objective" + label);
            AssertInside(root.Q<Label>(className: "echo-status"), view, "Status" + label);

            panel.targetTexture = null;
            UnityEngine.Object.Destroy(target);
        }
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator CameraRenderingIsStableAcrossAspectRatios()
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
        {
            Assert.Ignore("Camera rendering needs a graphics device; run this PlayMode suite without -nographics.");
            yield break;
        }
        var state = Campaign.New(22);
        state.layout = 0;
        game.Begin(state);
        yield return null;
        game.Player.Warp(new Vector3(0, .08f, 12.6f), 0);
        game.Player.View.transform.localRotation = Quaternion.Euler(-3, 0, 0);
        yield return null;

        var sizes = new[]
        {
            new Vector2Int(640, 360), new Vector2Int(640, 400), new Vector2Int(1120, 480),
            new Vector2Int(360, 640), new Vector2Int(660, 300)
        };
        var view = game.Player.View;
        foreach (var size in sizes)
        {
            var target = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32);
            view.targetTexture = target;
            view.Render();
            Assert.That(view.aspect, Is.EqualTo((float)size.x / size.y).Within(.02f), $"Aspect {size.x}x{size.y}");
            view.targetTexture = null;
            RenderTexture.active = target;
            var frame = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
            frame.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
            frame.Apply();
            RenderTexture.active = null;

            var pixels = frame.GetPixels32();
            long sum = 0, squares = 0;
            int lit = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                int luminance = (pixels[i].r * 3 + pixels[i].g * 6 + pixels[i].b) / 10;
                sum += luminance;
                squares += (long)luminance * luminance;
                if (luminance > 45) lit++;
            }
            double mean = (double)sum / pixels.Length;
            double variance = (double)squares / pixels.Length - mean * mean;
            Assert.That(variance, Is.GreaterThan(80.0), $"Pool frame at {size.x}x{size.y} appears blank.");
            Assert.That(lit, Is.GreaterThan(pixels.Length * .05), $"Pool frame at {size.x}x{size.y} has no lit detail.");
            Assert.That(mean, Is.InRange(12.0, 210.0), $"Pool frame at {size.x}x{size.y} exposure drifted.");
            UnityEngine.Object.Destroy(frame);
            UnityEngine.Object.Destroy(target);
            yield return null;
        }
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator AllScreensExposeNoWatermarkOrForeignBrandingElements()
    {
        string[] forbidden =
        {
            "watermark", "trial version", "demo version", "unregistered", "evaluation copy",
            "made with unity", "unity splash", "free version", "preview copy", "activation required"
        };
        string[] forbiddenIds = { "watermark", "splash", "trial", "demo", "unregistered" };
        var texts = new List<string>();
        var ids = new List<string>();
        var screens = new List<string>();

        void Collect(string screen)
        {
            screens.Add(screen);
            var root = game.GetComponent<UIDocument>().rootVisualElement;
            foreach (var textElement in root.Query<TextElement>().ToList())
                if (!string.IsNullOrWhiteSpace(textElement.text)) texts.Add(screen + ": " + textElement.text);
            foreach (var element in root.Query<VisualElement>().ToList())
            {
                ids.Add(screen + ": name=" + element.name);
                foreach (string cls in element.GetClasses()) ids.Add(screen + ": class=" + cls);
            }
        }

        game.Main();
        yield return null;
        Collect("Main");

        game.Begin(Campaign.New(25));
        yield return null;
        game.Pause();
        yield return null;
        Collect("Pause");

        game.ShowSettings();
        yield return null;
        Collect("Settings");
        game.BeginRebind(0);
        yield return null;
        Collect("Rebind");
        game.EndSettings();
        game.Resume();

        game.Tutorial();
        yield return null;
        Collect("Note");
        game.Resume();

        game.PickupReceiver();
        game.Reference(2);
        yield return null;
        Collect("Evidence reference");
        game.Resume();
        game.Scan(2);
        yield return null;
        Collect("Evidence live");
        game.Resume();

        var state = game.State;
        state.receiver = true;
        state.references = 253;
        state.inspections = 252;
        state.examinedExhibits = 192;
        state.calibrated = 7;
        state.fragments = 7;
        state.alignment = 3;
        state.checkpoint = 8;
        var open = typeof(EchoGame).GetMethod("Open", BindingFlags.Instance | BindingFlags.NonPublic);
        open.Invoke(game, new object[] { EchoScreen.Journal });
        var ui = typeof(EchoGame).GetField("ui", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(game) as EchoInterface;
        ui.Journal();
        yield return null;
        Collect("Journal");
        game.Resume();

        game.ReportPanel(0);
        yield return null;
        Collect("Report passages");
        game.Resume();
        game.ReportPanel(1);
        yield return null;
        Collect("Report recordings");
        game.Resume();

        game.ClassifyPanel(6);
        yield return null;
        Collect("Classify");
        game.Resume();

        game.AlignmentPanel();
        yield return null;
        Collect("Alignment");
        game.Resume();

        game.Finish();
        yield return null;
        Collect("Complete");

        // Gameplay HUD overlay on both world zones.
        game.Begin(Campaign.New(22));
        yield return null;
        game.PickupReceiver();
        game.State.receiver = true;
        game.Player.ToggleFlashlight();
        yield return null;
        Collect("HUD gameplay");

        Assert.That(screens, Does.Contain("Main").And.Contain("Journal").And.Contain("Complete").And.Contain("HUD gameplay"));
        foreach (string entry in texts)
            foreach (string token in forbidden)
                Assert.That(entry.ToLowerInvariant(), Does.Not.Contain(token), "Watermark/branding token found in UI text: " + entry);
        foreach (string entry in ids)
            foreach (string token in forbiddenIds)
                Assert.That(entry.ToLowerInvariant(), Does.Not.Contain(token), "Watermark/branding identifier found in UI tree: " + entry);

        foreach (var transform in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            string name = transform.name.ToLowerInvariant();
            foreach (string token in forbiddenIds)
                Assert.That(name, Does.Not.Contain(token), "Watermark/branding object found in scene: " + transform.name);
        }
        LogAssert.NoUnexpectedReceived();
    }

    private static void AssertInside(VisualElement element, Rect view, string what)
    {
        Assert.That(element, Is.Not.Null, what);
        Rect bound = element.worldBound;
        Assert.That(bound.width, Is.GreaterThan(0), what + " width");
        Assert.That(bound.height, Is.GreaterThan(0), what + " height");
        Assert.That(bound.xMin, Is.GreaterThanOrEqualTo(view.xMin - 1f), what + " left edge");
        Assert.That(bound.xMax, Is.LessThanOrEqualTo(view.xMax + 1f), what + " right edge");
        Assert.That(bound.yMin, Is.GreaterThanOrEqualTo(view.yMin - 1f), what + " top edge");
        Assert.That(bound.yMax, Is.LessThanOrEqualTo(view.yMax + 1f), what + " bottom edge");
    }
}
