using System;
using System.IO;
using System.Security;
using UnityEngine;

namespace Echo
{
    [Serializable]
    public sealed class EchoSettings
    {
        public const int MinFpsCap = 30;
        public const int MaxFpsCap = 240;
        public float sensitivity = 0.10f;
        public float fov = 68;
        public int fpsCap = 60;
        public bool bob;
        public bool captions = true;
        public bool reduced;
        public bool lowQuality;
        public float master = .8f;
        public float ambience = .65f;
        public float effects = .7f;
        public float receiver = .85f;
        public string[] keys;
    }

    public sealed class SaveStore
    {
        private readonly string directory;
        public SaveStore(string directory) => this.directory = directory;

        public bool TryLoad(out RunState state, out string notice)
        {
            string path = Path.Combine(directory, "annex.json");
            state = Read<RunState>(path);
            if (Campaign.Valid(state))
            {
                notice = "";
                return true;
            }
            state = Read<RunState>(path + ".bak");
            if (Campaign.Valid(state))
            {
                notice = "The latest checkpoint was unreadable. The previous checkpoint was recovered.";
                return true;
            }
            state = null;
            notice = File.Exists(path) || File.Exists(path + ".bak")
                ? "The local checkpoint could not be recovered. You can begin a new dispatch." : "";
            return false;
        }

        public bool TrySave(RunState state)
        {
            state.timestamp = DateTime.UtcNow.ToString("O");
            return Write("annex.json", state, Campaign.Valid(Read<RunState>(Path.Combine(directory, "annex.json"))));
        }

        public EchoSettings LoadSettings()
        {
            var settings = Read<EchoSettings>(Path.Combine(directory, "settings.json")) ?? new EchoSettings();
            settings.sensitivity = Mathf.Clamp(settings.sensitivity, .035f, .28f);
            settings.fov = Mathf.Clamp(settings.fov, 55, 90);
            settings.fpsCap = Mathf.Clamp(settings.fpsCap, EchoSettings.MinFpsCap, EchoSettings.MaxFpsCap);
            settings.master = Mathf.Clamp01(settings.master);
            settings.ambience = Mathf.Clamp01(settings.ambience);
            settings.effects = Mathf.Clamp01(settings.effects);
            settings.receiver = Mathf.Clamp01(settings.receiver);
            return settings;
        }

        public bool SaveSettings(EchoSettings settings) => Write("settings.json", settings, true);

        private static T Read<T>(string path) where T : class
        {
            try
            {
                if (!File.Exists(path) || new FileInfo(path).Length > 128 * 1024) return null;
                return JsonUtility.FromJson<T>(File.ReadAllText(path));
            }
            catch (Exception error) when (StorageError(error) || error is ArgumentException)
            {
                return null;
            }
        }

        private bool Write(string name, object value, bool preservePrimary)
        {
            string path = Path.Combine(directory, name);
            string pending = path + ".tmp";
            try
            {
                Directory.CreateDirectory(directory);
                using (var stream = new FileStream(pending, FileMode.Create, FileAccess.Write))
                {
                    using (var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(false), 1024, true))
                        writer.Write(JsonUtility.ToJson(value, true));
                    stream.Flush(true);
                }
                if (File.Exists(path))
                    File.Replace(pending, path, preservePrimary ? path + ".bak" : null);
                else
                    File.Move(pending, path);
                return true;
            }
            catch (Exception error) when (StorageError(error))
            {
                return false;
            }
        }

        private static bool StorageError(Exception error) =>
            error is IOException || error is UnauthorizedAccessException || error is SecurityException;
    }
}
