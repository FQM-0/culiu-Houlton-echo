using System;
using UnityEngine;

namespace Echo
{
    public sealed class Interactable : MonoBehaviour
    {
        public string Prompt { get; private set; }
        private Action use;
        public void Configure(string prompt, Action callback)
        {
            Prompt = prompt;
            use = callback;
        }
        public void Use() => use?.Invoke();
    }
}
