using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Echo
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class EchoInput : IDisposable
    {
        public static readonly string[] Actions = { "Forward", "Left", "Back", "Right", "Interact", "Flashlight", "Receiver", "Journal" };
        public static readonly Key[] DefaultKeys = { Key.W, Key.A, Key.S, Key.D, Key.E, Key.F, Key.R, Key.J };
        private readonly InputActionMap controls = new InputActionMap("Annex");
        public readonly InputAction Move;
        public readonly InputAction Look;
        public readonly InputAction Interact;
        public readonly InputAction Flashlight;
        public readonly InputAction Receiver;
        public readonly InputAction Journal;
        public readonly InputAction Guide;
        public readonly InputAction Pause;
        public readonly InputAction Diagnostics;

        public EchoInput()
        {
            Move = controls.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            Move.AddCompositeBinding("2DVector").With("Up", Path(Key.W)).With("Left", Path(Key.A))
                .With("Down", Path(Key.S)).With("Right", Path(Key.D));
            Look = controls.AddAction("Look", InputActionType.Value, "<Mouse>/delta");
            Interact = Button("Interact", Key.E);
            Flashlight = Button("Flashlight", Key.F);
            Receiver = Button("Receiver", Key.R);
            Journal = Button("Journal", Key.J);
            Guide = Button("Go to clue", Key.Tab);
            Pause = Button("Pause", Key.Escape);
            Diagnostics = Button("Diagnostics", Key.F3);
            controls.Enable();
        }

        private InputAction Button(string name, Key key) => controls.AddAction(name, InputActionType.Button, Path(key));
        private static string Path(Key key)
        {
            string name = key.ToString();
            return "<Keyboard>/" + (name.StartsWith("Digit", StringComparison.Ordinal) ? name.Substring(5) : name.ToLowerInvariant());
        }

        public void Apply(EchoSettings settings)
        {
            var parsed = new Key[DefaultKeys.Length];
            var seen = new HashSet<Key>();
            bool valid = settings.keys?.Length == parsed.Length;
            if (valid)
                for (int i = 0; i < parsed.Length; i++)
                    valid &= Enum.TryParse(settings.keys[i], out parsed[i]) && CanBind(parsed[i]) && seen.Add(parsed[i]);
            if (!valid)
                settings.keys = Array.ConvertAll(DefaultKeys, key => key.ToString());

            for (int i = 0; i < 4; i++) Move.ApplyBindingOverride(i + 1, Path(Enum.Parse<Key>(settings.keys[i])));
            var buttons = new[] { Interact, Flashlight, Receiver, Journal };
            for (int i = 0; i < buttons.Length; i++)
                buttons[i].ApplyBindingOverride(0, Path(Enum.Parse<Key>(settings.keys[i + 4])));
        }

        public static bool CanBind(Key key) => (key >= Key.A && key <= Key.Z) ||
            (key >= Key.Digit1 && key <= Key.Digit0) || key == Key.Space ||
            key == Key.UpArrow || key == Key.DownArrow || key == Key.LeftArrow || key == Key.RightArrow;

        public static KeyControl PressedKey()
        {
            if (Keyboard.current == null) return null;
            foreach (var key in Keyboard.current.allKeys)
                if (key.wasPressedThisFrame) return key;
            return null;
        }

        public void Dispose() => controls.Dispose();
    }
}
