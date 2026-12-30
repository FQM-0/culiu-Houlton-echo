using System;
using UnityEngine;

namespace Echo
{
    public enum EchoScreen { Main, Playing, Pause, Settings, Briefing, Note, Journal, Report, Alignment, Complete }

    public sealed class EchoGame : MonoBehaviour
    {
        public const float InteractionRange = 2.65f;
        public event Action StateChanged;
        public RunState Snapshot() => State == null ? null : JsonUtility.FromJson<RunState>(JsonUtility.ToJson(State));
        internal RunState State { get; private set; }
        internal EchoPlayer Player { get; private set; }
        internal EchoWorld World { get; private set; }
        internal EchoSettings Settings { get; private set; }
        internal EchoInput Input { get; private set; }
        internal EchoAudio Audio { get; private set; }
        internal EchoScreen Screen { get; private set; }
        internal bool ReceiverActive { get; private set; }
        internal string Notice { get; private set; }
        internal bool CanContinue => saved != null;
        private EchoInterface ui;
        internal SaveStore Store { get; set; }
        private RunState saved;
        private EchoScreen settingsReturn;
        private int room;
        private string message;
        private string caption;
        private float until;
        private bool debugging;
        private int remap = -1;
        private bool ownsRun;
        private bool suppressLook;

        private void Awake()
        {
            if (Application.isBatchMode) Cursor.lockState = CursorLockMode.None;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.34f, .32f, .28f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .046f;
            RenderSettings.fogColor = new Color(.065f, .078f, .074f);

            Store = new SaveStore(Application.persistentDataPath);
            Settings = Store.LoadSettings();
            Store.TryLoad(out saved, out string recovery);
            Notice = recovery;
            Input = new EchoInput();
            Input.Apply(Settings);
            Audio = gameObject.AddComponent<EchoAudio>();
            Audio.Initialize(Settings);
            Player = new GameObject("Surveyor").AddComponent<EchoPlayer>();
            Player.transform.SetParent(transform);
            Player.Initialize();
            ui = new EchoInterface(gameObject, this);
            SetSession(Campaign.New(907), false);
            ApplySettings();
            Main();
        }

        private void Start() => Audio.Apply();

        private void SetSession(RunState state, bool playable)
        {
            if (World != null)
            {
                World.gameObject.SetActive(false);
                Destroy(World.gameObject);
            }
            State = state;
            ownsRun = playable;
            ReceiverActive = state.receiver;
            room = state.checkpoint;
            message = "";
            var instance = new GameObject("Meridian Annex");
            instance.transform.SetParent(transform);
            World = instance.AddComponent<EchoWorld>();
            World.Build(this, state);
            RestorePosition();
        }

        private void RestorePosition()
        {
            room = State.checkpoint;
            Vector3 center = World.Rooms[room].Origin;
            float yaw = World.CheckpointYaw(room);
            if (room == 0)
                center -= Quaternion.Euler(0, yaw, 0) * Vector3.forward * 1.7f;
            Player.Warp(center + Vector3.up * .08f, yaw);
            World.Stream(Player.View, room, false);
        }

        private void Update()
        {
            if (remap >= 0)
            {
                ProcessRebind();
                return;
            }
            if (Input.Pause.WasPressedThisFrame())
            {
                Escape();
                return;
            }
            if (Screen == EchoScreen.Journal && Input.Journal.WasPressedThisFrame())
            {
                Resume();
                return;
            }
            if (Screen != EchoScreen.Playing) return;

            if (Input.Guide.WasPressedThisFrame()) GoToClue();
            if (Input.Flashlight.WasPressedThisFrame()) Player.ToggleFlashlight();
            if (Input.Receiver.WasPressedThisFrame())
            {
                if (State.receiver) ReceiverActive = !ReceiverActive;
                else Toast("Collect the Echo Receiver in the Quiet Room.");
            }
            if (Input.Journal.WasPressedThisFrame())
            {
                Open(EchoScreen.Journal);
                ui.Journal();
                return;
            }

            if (Debug.isDebugBuild && Input.Diagnostics.WasPressedThisFrame()) debugging = !debugging;
            var look = suppressLook ? Vector2.zero : Input.Look.ReadValue<Vector2>();
            suppressLook = false;
            Player.AdaptEffects(Time.unscaledDeltaTime, Settings);
            Vector3 previous = Player.transform.position;
            Player.Tick(Input.Move.ReadValue<Vector2>(), look, Settings, Time.deltaTime);
            if (World.Traverse(Player, previous) && World.FoldCount == 1)
                Toast("This stretch looks familiar. Keep following the bends to reach the next door.");
            room = World.RoomAt(Player.transform.position);
            World.Stream(Player.View, room, true);
            Audio.SetZone(World.Rooms[room].Template);
            var focus = Player.FindFocus(InteractionRange);
            if (focus != null && Input.Interact.WasPressedThisFrame()) focus.Use();
            if (Screen == EchoScreen.Playing)
                ui.UpdateHud(World.Location(room), focus?.Prompt, ReceiverActive, State.receiver, Player.FlashlightOn,
                    World.Signal(room, Player.transform.position),
                    Time.unscaledTime < until ? message : "", Time.unscaledTime < until && Settings.captions ? caption : "",
                    debugging ? Diagnostics() : "");
        }

        private string Diagnostics()
        {
            string variant = room >= 2 && room <= 7 ? State.definitions[room - 2] : "stable";
            string links = string.Join(" ", Array.ConvertAll(RoomGraph.Passages, edge => $"{edge.A}↔{edge.B}"));
            return $"SEED {State.seed} / LAYOUT {State.layout} / REV {State.revision} / ROOM {room} / FOLDS {World.FoldCount}\n" +
                   $"{variant} / A:{State.calibrated} F:{State.fragments} / {Time.unscaledDeltaTime * 1000:0.0} ms\n{links}";
        }

        private void Open(EchoScreen screen)
        {
            Screen = screen;
            bool active = screen == EchoScreen.Playing;
            Cursor.lockState = active && !Application.isBatchMode ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !active;
            Audio.SetAmbientPaused(!active);
            if (!active) Audio.StopPattern();
            if (screen == EchoScreen.Pause || screen == EchoScreen.Main || screen == EchoScreen.Settings)
                AudioListener.pause = true;
            else AudioListener.pause = false;
            ui.SetScreen(active);
        }

        private void Escape()
        {
            switch (Screen)
            {
                case EchoScreen.Playing: Pause(); break;
                case EchoScreen.Settings: EndSettings(); break;
                case EchoScreen.Briefing:
                case EchoScreen.Pause:
                case EchoScreen.Journal:
                case EchoScreen.Note:
                case EchoScreen.Report:
                case EchoScreen.Alignment: Resume(); break;
                case EchoScreen.Complete: Main(); break;
            }
        }

        internal void Main()
        {
            if (ownsRun) SetSession(Campaign.New(907), false);
            Open(EchoScreen.Main);
            ui.Main();
        }

        internal void Pause()
        {
            Open(EchoScreen.Pause);
            ui.Pause();
        }

        internal void Resume()
        {
            Audio.StopPattern();
            suppressLook = true;
            Open(EchoScreen.Playing);
        }

        internal void NewDispatch()
        {
            if (CanContinue)
            {
                ui.ConfirmNew();
                return;
            }
            BeginNew();
        }

        internal void BeginNew()
        {
            Begin(Campaign.New(Guid.NewGuid().GetHashCode()));
            Tutorial();
        }

        internal void Begin(RunState state)
        {
            SetSession(state, true);
            Save();
            Resume();
        }

        internal void Continue()
        {
            if (saved == null) return;
            RunState restored = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(saved));
            SetSession(restored, true);
            if (State.finished) Completion();
            else if (!State.receiver) Tutorial();
            else Resume();
            if (!string.IsNullOrEmpty(Notice)) Toast(Notice);
        }

        internal void ShowSettings()
        {
            settingsReturn = Screen;
            Open(EchoScreen.Settings);
            ui.Settings();
        }

        internal void EndSettings()
        {
            remap = -1;
            if (!Store.SaveSettings(Settings)) Toast("Settings could not be saved on this device.");
            if (settingsReturn == EchoScreen.Pause) Pause();
            else Main();
        }

        internal void ApplySettings()
        {
            Player.View.fieldOfView = Settings.fov;
            Settings.fpsCap = Mathf.Clamp(Settings.fpsCap, EchoSettings.MinFpsCap, EchoSettings.MaxFpsCap);

            int quality = Settings.lowQuality ? 0 : 1;
            if (QualitySettings.GetQualityLevel() != quality) QualitySettings.SetQualityLevel(quality, true);
            // Quality switches can reset sync. Use hardware pacing on exact divisors.
            int refresh = Mathf.RoundToInt((float)UnityEngine.Screen.currentResolution.refreshRateRatio.value);
            int divisor = refresh / Settings.fpsCap;
            int sync = divisor >= 1 && divisor <= 4 && refresh % Settings.fpsCap == 0 ? divisor : 0;
            if (QualitySettings.vSyncCount != sync) QualitySettings.vSyncCount = sync;
            Application.targetFrameRate = Settings.fpsCap;
            Player.View.allowMSAA = !Settings.lowQuality;
            Player.SetPostProcessing(!Settings.lowQuality);
            Shader.SetGlobalFloat("_EchoReduced", Settings.reduced ? 1f : 0f);
            Audio.Apply();
        }

        internal void BeginRebind(int index)
        {
            remap = index;
            ui.RebindPrompt(EchoInput.Actions[index]);
        }

        private void ProcessRebind()
        {
            var key = EchoInput.PressedKey();
            if (key == null) return;
            if (EchoInput.CanBind(key.keyCode))
            {
                string chosen = key.keyCode.ToString();
                int assigned = Array.IndexOf(Settings.keys, chosen);
                if (assigned >= 0) Settings.keys[assigned] = Settings.keys[remap];
                Settings.keys[remap] = chosen;
                Input.Apply(Settings);
            }
            remap = -1;
            ui.Settings();
        }

        internal void ResetBindings()
        {
            Settings.keys = null;
            Input.Apply(Settings);
            ui.Settings();
        }

        public void Tutorial()
        {
            Open(EchoScreen.Briefing);
            ui.Briefing();
        }

        public void Index() => Note("How to find the keys",
            "1. Check both signs. Pick the room marked DIFFERENT.\n\n2. Check both sounds. Pick the room marked DIFFERENT.\n\n3. Check the Gallery and the Store. Answer SAME or DIFFERENT for each one.\n\nCopy the shapes to open the exit. Close this page and press Tab to go to the next step.");

        public void PickupReceiver()
        {
            State.receiver = true;
            ReceiverActive = true;
            Commit();
            Toast("You have the radio! Press Tab to find your first clue.", "[A soft contact tone]");
        }

        internal void GoToClue()
        {
            Resume();
            until = 0;
            World.GuideToNext();
        }

        public void Reference(int target) => Scan(target);

        public void Scan(int target)
        {
            if (!Campaign.Scan(State, target))
            {
                Toast("Press Tab to find your radio first.");
                return;
            }
            ReceiverActive = true;
            Campaign.Read(State, target);
            Open(EchoScreen.Note);
            ui.Evidence(target);
            Commit(false);
        }

        public void Note(string title, string body)
        {
            Open(EchoScreen.Note);
            ui.Note(title, body);
        }

        public void ReportPanel(int beat)
        {
            Open(EchoScreen.Report);
            ui.Report(beat);
        }

        internal void Report(int target)
        {
            PuzzleResult result = Campaign.Report(State, target);
            if (result == PuzzleResult.Accepted)
            {
                Resume();
                Commit();
                Toast(target <= 3 ? "You found the first key! Press Tab to find a sound."
                    : "Two keys! Press Tab to find the next clue.", "[The signal lock releases]");
                return;
            }
            if (result == PuzzleResult.Incorrect)
            {
                ui.Report((target - 2) / 2, "Those two clues match. Try the other room!");
                return;
            }
            ui.Report((target - 2) / 2, result == PuzzleResult.MissingEvidence
                ? "Check both rooms first. Press Tab after you close this page."
                : "You already have this key.");
        }

        public void ClassifyPanel(int target)
        {
            Open(EchoScreen.Report);
            ui.Classify(target);
        }

        internal void Classify(int target, bool altered)
        {
            var result = Campaign.Classify(State, target, altered);
            if (result == PuzzleResult.Accepted)
            {
                Commit();
                ui.Classify(target, State.fragments == 7 ? "You found all three keys!"
                    : "Good job! One more question.");
            }
            else
                ui.Classify(target, result == PuzzleResult.Incorrect ? "Try again. Look at the words SAME or DIFFERENT above."
                    : result == PuzzleResult.MissingEvidence ? "Find the clue first."
                    : "You solved this one!");
        }

        public void AlignmentPanel()
        {
            Open(EchoScreen.Alignment);
            ui.Alignment();
        }

        internal void Align(int symbol)
        {
            var result = Campaign.Align(State, symbol);
            if (result == PuzzleResult.Accepted || result == PuzzleResult.Incorrect) Commit(result == PuzzleResult.Accepted);
            if (State.calibrated == 7)
            {
                Resume();
                Toast("Last stop: the pool! Press Tab to find the drain button.", "[A distant counterweight settles]");
                return;
            }
            ui.Alignment(result == PuzzleResult.Incorrect ? "Try the shape marked NEXT. You kept your other shapes!"
                : result == PuzzleResult.MissingEvidence ? "Check both displays first." : "");
        }

        public void Locked(int required) => Toast("Door locked. Press Tab to go to " + World.NextStep().task + ".");

        public void PoolAction(int stage)
        {
            if (State.calibrated != 7)
            {
                Toast("Find the three keys first. Press Tab for your next clue.");
                return;
            }
            if (State.poolStage != stage)
            {
                Toast(State.poolStage == 0 ? "Drain the pool first. Press Tab to find the button."
                    : State.poolStage == 2 ? "The exit is open! Press Tab to go home."
                    : "The pool is drained. Press Tab to find the exit power.");
                return;
            }
            State.poolStage++;
            Commit();
            Toast(State.poolStage == 1
                ? "Pool drained! Now press Tab to reach the exit power button."
                : "Exit power on! The green light marks your way home. Press Tab.");
        }

        public void Finish()
        {
            if (State.calibrated != 7 || State.fragments != 7)
            {
                Locked(7);
                return;
            }
            if (State.poolStage != 2)
            {
                Toast("The exit needs power. Press Tab to complete the pool task.");
                return;
            }
            State.finished = true;
            Commit();
            Completion();
        }

        private void Completion()
        {
            Open(EchoScreen.Complete);
            ui.Complete();
        }

        internal void Shifted()
        {
            Commit(false);
            Toast("A display case shifted in an empty room. The walkways stayed in place.",
                "[A case slides on its track]");
        }

        private void Commit(bool sound = true)
        {
            World.Refresh(State);
            StateChanged?.Invoke();
            if (sound) Audio.Contact();
            Save();
        }

        private void Save()
        {
            if (!ownsRun) return;
            if (Store.TrySave(State)) saved = Snapshot();
            else Toast("Your checkpoint could not be written. Progress is still held for this session.");
        }

        private void Toast(string text, string subtitles = "")
        {
            message = text;
            caption = subtitles;
            until = Time.unscaledTime + 6;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && Screen == EchoScreen.Playing) Pause();
        }

        private void OnDestroy()
        {
            Input?.Dispose();
            ui?.Dispose();
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
