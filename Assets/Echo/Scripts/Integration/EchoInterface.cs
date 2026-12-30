using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Echo
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed partial class EchoInterface : IDisposable
    {
        private static readonly string[] SymbolGlyphs = { "○", "△", "◇" };
        private readonly EchoGame game;
        private readonly PanelSettings panel;
        private readonly VisualElement root;
        private readonly VisualElement hud;
        private readonly VisualElement receiver;
        private readonly VisualElement[] meter = new VisualElement[12];
        private readonly Label location, objective, status, focus, toast, captions, diagnostics;
        private readonly VisualElement menu;
        private ScrollView page;
        private Button firstButton;

        public EchoInterface(GameObject owner, EchoGame game)
        {
            this.game = game;
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("EchoTheme");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1280, 760);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = .48f;
            var document = owner.AddComponent<UIDocument>();
            document.panelSettings = panel;
            root = document.rootVisualElement;
            root.AddToClassList("echo-root");
            var stylesheet = Resources.Load<StyleSheet>("EchoUI");
            if (stylesheet != null) root.styleSheets.Add(stylesheet);
            root.RegisterCallback<GeometryChangedEvent>(e => Adapt(e.newRect));

            hud = Element(root, "echo-hud");
            location = Label(hud, "", "echo-location");
            objective = Label(hud, "", "echo-objective");
            status = Label(hud, "", "echo-status");
            Element(hud, "echo-reticle");
            focus = Label(hud, "", "echo-focus");
            receiver = Element(hud, "echo-receiver");
            Label(receiver, "ECHO RECEIVER", "echo-kicker");
            var ticks = Element(receiver, "echo-meter");
            for (int i = 0; i < meter.Length; i++) meter[i] = Element(ticks, "echo-tick");
            Label(receiver, "LOCAL FIELD STRENGTH", "echo-meta");
            toast = Label(hud, "", "echo-toast");
            captions = Label(hud, "", "echo-caption");
            diagnostics = Label(hud, "", "echo-debug");
            menu = Element(root, "echo-menu");
        }

        public void SetScreen(bool playing)
        {
            Visible(hud, playing);
            Visible(menu, !playing);
        }

        private void Adapt(Rect rect)
        {
            if (rect.width <= 0 || rect.height <= 0) return;
            float aspect = rect.width / rect.height;
            root.EnableInClassList("echo-portrait", aspect < 1f);
            root.EnableInClassList("echo-compact", aspect > 2.05f || rect.height < 560f);
        }

        public void UpdateHud(string place, string prompt, bool armed, bool receiverOwned, bool torch, float signal,
            string message, string subtitle, string debug)
        {
            if (lastPlace != place)
            {
                lastPlace = place;
                location.text = place.ToUpperInvariant();
            }
            var keys = game.Settings.keys;
            if (lastPrompt != prompt || lastInteract != keys[4])
            {
                lastPrompt = prompt;
                lastInteract = keys[4];
                focus.text = string.IsNullOrEmpty(prompt) ? "" : $"[{keys[4]}]  {prompt}";
                Visible(focus, focus.text.Length > 0);
            }
            var state = game.State;
            var hudState = (place, armed, receiverOwned, torch, state.calibrated, state.fragments,
                state.inspections, state.references, state.examinedExhibits, keys[4], keys[5], keys[6], keys[7]);
            if (lastHud != hudState)
            {
                lastHud = hudState;
                objective.text = Objective();
                string mode = !receiverOwned ? "NOT FOUND" : armed ? "ARMED" : "READY";
                status.text = $"RECEIVER {mode}  [{keys[6]}]   ·   LIGHT {(torch ? "ON" : "OFF")}  [{keys[5]}]";
                Visible(receiver, armed);
            }
            int strength = Mathf.RoundToInt(signal * meter.Length);
            if (strength != lastStrength)
            {
                lastStrength = strength;
                for (int i = 0; i < meter.Length; i++) meter[i].EnableInClassList("echo-active-tick", i < strength);
            }
            Inline(toast, message);
            Inline(captions, subtitle);
            Inline(diagnostics, debug);
        }

        private static void Inline(Label label, string value)
        {
            if (label.text == value && label.style.display.keyword != StyleKeyword.Null) return;
            label.text = value;
            Visible(label, !string.IsNullOrEmpty(value));
        }

        private void Frame(string section, string title, string footer = "MERIDIAN ANNEX  /  LOCAL FIELD TERMINAL")
        {
            menu.Clear();
            menu.EnableInClassList("echo-title-screen", game.Screen == EchoScreen.Main);
            firstButton = null;
            var shell = Element(menu, "echo-shell");
            var top = Element(shell, "echo-top");
            Label(top, "MERIDIAN ANNEX", "echo-kicker");
            Label(top, section, "echo-meta");
            page = new ScrollView(ScrollViewMode.Vertical);
            page.AddToClassList("echo-scroll");
            page.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            page.verticalScrollerVisibility = ScrollerVisibility.Auto;
            shell.Add(page);
            if (!string.IsNullOrEmpty(title)) Label(page, title, "echo-title");
            Label(shell, footer, "echo-footer");
        }

        public void Main()
        {
            Frame("RECORDS WING  /  DISPATCH TERMINAL", "");
            Label(page, "ECHO", "echo-wordmark");
            Label(page, "The Meridian Annex", "echo-text-strong");
            Label(page, "These rooms were rebuilt from sound. Find what the recordings got wrong.", "echo-body");
            if (game.CanContinue) Button(page, "Continue dispatch", game.Continue, true);
            Button(page, "New dispatch", game.NewDispatch, !game.CanContinue);
            Button(page, "Settings", game.ShowSettings);
            Button(page, "Quit", Application.Quit);
            Label(page, Controls(), "echo-muted")
                .AddToClassList("echo-controls");
            Notice(game.Notice);
            FocusFirst();
        }

        public void ConfirmNew()
        {
            Frame("DISPATCH TERMINAL", "Start a new dispatch?");
            Label(page, "Starting a new dispatch replaces the current continue slot.", "echo-body");
            Button(page, "Cancel", Main, true);
            Button(page, "Start new dispatch", game.BeginNew);
            FocusFirst();
        }

        public void Pause()
        {
            Frame($"FIELD DISPATCH  /  {game.World.Rooms[game.World.RoomAt(game.Player.transform.position)].Name.ToUpperInvariant()}", "Dispatch paused");
            Button(page, "Resume dispatch", game.Resume, true);
            Button(page, "Review field guide", game.Tutorial);
            Button(page, "Settings", game.ShowSettings);
            Button(page, "Return to title", game.Main);
            FocusFirst();
        }

        public void Settings()
        {
            Frame("FIELD TERMINAL  /  PREFERENCES", "Settings");
            var line = Element(page, "echo-row");
            Button(line, "Done", game.EndSettings, true);
            var settings = game.Settings;
            FpsSlider(settings);
            Slider("Look sensitivity", .035f, .28f, settings.sensitivity, value => settings.sensitivity = value);
            Slider("Field of view", 55, 90, settings.fov, value => settings.fov = value);
            Toggle("Camera bob", settings.bob, value => settings.bob = value);
            Toggle("Captions", settings.captions, value => settings.captions = value);
            Toggle("Reduced intensity", settings.reduced, value => settings.reduced = value);
            Toggle("Low quality (no post effects or MSAA)", settings.lowQuality, value => settings.lowQuality = value);
            Slider("Master volume", 0, 1, settings.master, value => settings.master = value);
            Slider("Ambience", 0, 1, settings.ambience, value => settings.ambience = value);
            Slider("Interface effects", 0, 1, settings.effects, value => settings.effects = value);
            Slider("Receiver tones", 0, 1, settings.receiver, value => settings.receiver = value);
            Label(page, "KEY BINDINGS", "echo-kicker");
            Label(page, "Tab navigates the terminal. Escape pauses or closes the current screen.", "echo-muted");
            for (int i = 0; i < EchoInput.Actions.Length; i++)
            {
                int index = i;
                Button(page, $"{EchoInput.Actions[i]}   /   {settings.keys[i]}", () => game.BeginRebind(index));
            }
            Button(page, "Restore default keys", game.ResetBindings);
            FocusFirst();
        }

        private void FpsSlider(EchoSettings settings)
        {
            int min = EchoSettings.MinFpsCap;
            int max = EchoSettings.MaxFpsCap;
            var row = Element(page, "echo-slider-row");
            Label(row, "Frame rate cap", "echo-slider-title");
            var slider = new Slider(min, max)
            {
                name = "fps-cap-slider",
                value = Mathf.Clamp(settings.fpsCap, min, max),
                showInputField = false,
                pageSize = 30f
            };
            slider.AddToClassList("echo-fps-slider");
            row.Add(slider);
            var readout = Label(row, "", "echo-slider-value");
            readout.text = Mathf.Clamp(settings.fpsCap, min, max) + " FPS";
            slider.RegisterValueChangedCallback(e =>
            {
                int cap = Mathf.Clamp(Mathf.RoundToInt(e.newValue), min, max);
                settings.fpsCap = cap;
                readout.text = cap + " FPS";
                game.ApplySettings();
            });
        }

        private void Slider(string title, float min, float max, float current, Action<float> change)
        {
            var slider = new Slider(title, min, max) { value = current, showInputField = true };
            slider.AddToClassList("echo-settings");
            slider.RegisterValueChangedCallback(e => { change(e.newValue); game.ApplySettings(); });
            page.Add(slider);
        }

        private void Toggle(string title, bool current, Action<bool> change)
        {
            var toggle = new Toggle(title) { value = current };
            toggle.AddToClassList("echo-settings");
            toggle.RegisterValueChangedCallback(e => { change(e.newValue); game.ApplySettings(); });
            page.Add(toggle);
        }

        public void RebindPrompt(string action)
        {
            Frame("FIELD TERMINAL  /  PREFERENCES", "Bind " + action.ToLowerInvariant());
            Label(page, "Press a letter, number, arrow key or Space. Escape cancels. Choosing a key already in use swaps the two bindings.", "echo-body");
        }

        public void Note(string title, string text)
        {
            Frame("FIELD NOTES", title);
            Label(page, text, "echo-body");
            ReturnButton();
        }

        public void Evidence(int target)
        {
            var evidence = Campaign.Definition(game.State, target);
            bool altered = Campaign.Altered(game.State, target);
            Frame("CLUE FOUND", game.World.Rooms[target].Name);
            EvidenceSummary(target);
            NextButton();
            var pattern = altered ? evidence.AlteredTones : evidence.ReferenceTones;
            if (pattern != null)
            {
                var wave = Element(page, "echo-wave");
                foreach (int tone in pattern)
                {
                    var bar = Element(wave, "echo-wave-bar");
                    bar.style.height = 17 + tone * 17;
                }
                int delay = target == 5 ? (altered ? 300 : 900) : 0;
                Button(page, "Play the sound", () => game.Audio.PlayPattern(pattern, delay));
            }
            ReturnButton();
        }

        public void Journal()
        {
            Frame("SURVEYOR RECORD  /  RUN " + game.State.seed, "Field journal");
            NextButton();
            Button(page, "Keep exploring", game.Resume);
            if (game.World.FoldCount > 0)
                Label(page, "The arcades repeat between turns. Follow the bends in one direction to reach a door. The return trip can be shorter.", "echo-muted");
            Label(page, "YOUR KEYS", "echo-kicker");
            for (int fragment = 0; fragment < Campaign.Memory.Length; fragment++)
            {
                if ((game.State.fragments & (1 << fragment)) == 0) continue;
                var memory = Card(Campaign.Symbols[Campaign.SymbolFor(game.State, fragment)]);
                Label(memory, Campaign.Memory[fragment], "echo-body").AddToClassList("echo-compact");
            }
            if (game.State.fragments == 0) Label(page, "No keys yet.", "echo-muted");
            Label(page, "ROOM RECORDS", "echo-kicker");
            for (int id = 2; id <= 7; id++)
            {
                var room = game.World.Rooms[id];
                int flag = 1 << id;
                if (((game.State.references | game.State.inspections) & flag) == 0) continue;
                if (Checked(id))
                {
                    EvidenceSummary(id);
                    continue;
                }
                var definition = Campaign.Definition(game.State, id);
                var card = Card(room.Name.ToUpperInvariant() + "  /  " + definition.Label.ToUpperInvariant());
                string reference = (game.State.references & flag) != 0 ? definition.Baseline : "Pending";
                string sample = (game.State.inspections & flag) != 0 ? Campaign.Live(game.State, id) : "Pending";
                Label(card, $"Old    {reference}\nNew   {sample}", "echo-body")
                    .AddToClassList("echo-compact");
            }
            if ((game.State.inspections | (game.State.references & ~1)) == 0)
                Label(page, "Check a clue to add it here.", "echo-muted");
            if (game.State.revision != 0)
                Label(page, "Something changed while you were away.", "echo-muted");
            FocusFirst();
        }

        public void Report(int beat, string notice = "")
        {
            int first = beat == 0 ? 2 : 4;
            Frame("INDEX HALL", beat == 0 ? "Which sign changed?" : "Which sound changed?");
            EvidenceSummary(first);
            EvidenceSummary(first + 1);
            Notice(notice);
            if ((game.State.calibrated & (1 << beat)) != 0)
                Notice("You already got this key!");
            else if (Checked(first) && Checked(first + 1))
            {
                Label(page, "Pick the room marked DIFFERENT.", "echo-body");
                for (int id = first; id <= first + 1; id++)
                {
                    int room = id;
                    Button(page, game.World.Rooms[room].Name, () => game.Report(room), Campaign.Altered(game.State, room));
                }
                ReturnButton();
                return;
            }
            NextButton();
            ReturnButton();
        }

        public void Classify(int room, string notice = "")
        {
            Frame("DISPLAY QUIZ", "Are the clues the same?");
            EvidenceSummary(room);
            Notice(notice);
            if ((game.State.examinedExhibits & (1 << room)) == 0 && Checked(room) && (game.State.calibrated & 3) == 3)
            {
                bool changed = Campaign.Altered(game.State, room);
                Button(page, "Same", () => game.Classify(room, false), !changed);
                Button(page, "Different", () => game.Classify(room, true), changed);
            }
            else NextButton();
            ReturnButton();
        }

        public void Alignment(string notice = "")
        {
            Frame("LAST PUZZLE", "Copy the shapes");
            var state = game.State;
            Notice(notice);
            if (state.fragments != 7 || state.alignment == 3)
            {
                Notice(state.fragments == 7 ? "Shapes done! Finish the pool task. Press Tab while walking." : "Find all three keys first.");
                NextButton();
                ReturnButton();
                return;
            }
            int next = Campaign.SymbolFor(state, state.alignment);
            for (int i = 0; i < 3; i++)
            {
                string tag = i < state.alignment ? "DONE" : i == state.alignment ? "NEXT" : "LATER";
                Label(page, $"{i + 1}.   {Campaign.Symbols[Campaign.SymbolFor(state, i)]}    {tag}",
                    i == state.alignment ? "echo-text-strong" : "echo-muted");
            }
            Label(page, "Click " + Campaign.Symbols[next] + " now.", "echo-body");
            var choices = Element(page, "echo-row");
            for (int i = 0; i < Campaign.Symbols.Length; i++)
            {
                int choice = i;
                var button = Button(choices, SymbolGlyphs[i] + "   " + Campaign.Symbols[i], () => game.Align(choice), i == next);
                if (i != next) button.AddToClassList("echo-symbol-" + i);
            }
            Button(page, "Read memory fragments", () =>
            {
                string text = "";
                for (int i = 0; i < Campaign.Memory.Length; i++)
                    if ((game.State.fragments & (1 << i)) != 0)
                        text += Campaign.Symbols[Campaign.SymbolFor(game.State, i)] + "\n" + Campaign.Memory[i] + "\n\n";
                game.Note("Recovered memories", string.IsNullOrEmpty(text) ? "No fragments recorded." : text.TrimEnd());
            });
            ReturnButton();
        }

        public void Complete()
        {
            Frame("DAWN ACCESS  /  DISPATCH COMPLETE", "The way home");
            Label(page, "The Annex was a flood shelter built underneath the old civic district. When the river rose, its caretakers recorded the way out and taught the building to play it back in the dark.", "echo-body");
            Label(page, "With the three memories restored, it finally remembers the morning the doors opened. The last recording contains no warning, no instructions. Just footsteps going up, and somebody holding the door.", "echo-body");
            Label(page, "All three keys found!", "echo-kicker");
            Button(page, "Return to title", game.Main, true);
            FocusFirst();
        }

        private bool Checked(int id) => (game.State.references & game.State.inspections & (1 << id)) != 0;

        private void EvidenceSummary(int id)
        {
            var card = Card(game.World.Rooms[id].Name.ToUpperInvariant());
            if (!Checked(id))
            {
                Label(card, "Find this clue first.", "echo-body");
                return;
            }
            bool changed = Campaign.Altered(game.State, id);
            string oldClue = Campaign.Definition(game.State, id).Baseline;
            string newClue = Campaign.Live(game.State, id);
            Label(card, $"Old    {oldClue}\nNew   {newClue}", "echo-body").AddToClassList("echo-compact");
            Label(card, changed ? "DIFFERENT" : "SAME", changed ? "echo-notice" : "echo-kicker");
        }

        private VisualElement Card(string title)
        {
            var card = Element(page, "echo-card");
            Label(card, title, "echo-card-title");
            return card;
        }

        private void Notice(string value)
        {
            if (!string.IsNullOrEmpty(value)) Label(page, value, "echo-notice");
        }

        private void ReturnButton()
        {
            var button = Button(page, "Keep exploring", game.Resume);
            if (firstButton == null || !firstButton.enabledSelf) firstButton = button;
            FocusFirst();
        }

        private Button Button(VisualElement parent, string text, Action action, bool primary = false)
        {
            var button = new Button(action) { text = text };
            button.AddToClassList("echo-button");
            if (primary) button.AddToClassList("echo-primary");
            parent.Add(button);
            if (primary || firstButton == null) firstButton = button;
            return button;
        }

        private void FocusFirst()
        {
            var target = firstButton;
            target?.schedule.Execute(() => target.Focus());
        }

        private static Label Label(VisualElement parent, string text, string css)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(css);
            parent.Add(label);
            return label;
        }

        private static VisualElement Element(VisualElement parent, string css)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.AddToClassList(css);
            parent.Add(element);
            return element;
        }

        private static void Visible(VisualElement element, bool visible) =>
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        public void Dispose() => UnityEngine.Object.Destroy(panel);
    }
}
