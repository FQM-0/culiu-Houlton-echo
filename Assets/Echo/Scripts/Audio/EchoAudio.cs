using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

namespace Echo
{
    public sealed class EchoAudio : MonoBehaviour
    {
        private AudioSource air;
        private AudioSource interfaceSound;
        private AudioSource tones;
        private AudioClip ambience;
        private AudioClip[] pitches;
        private AudioClip chime;
        private EchoSettings settings;
        private AudioMixer mixer;
        private Coroutine sequence;
        private float zone = 1;

        public void Initialize(EchoSettings preferences)
        {
            settings = preferences;
            mixer = Resources.Load<AudioMixer>("EchoMix");
            air = Source("Ambience");
            interfaceSound = Source("Effects");
            tones = Source("Receiver");
            ambience = Generate("Ventilation bed", 4, 49, true);
            chime = Generate("Anchor contact", .43f, 187, false);
            pitches = new[] { Generate("Low", .24f, 246, false), Generate("Mid", .24f, 330, false), Generate("High", .24f, 440, false) };
            air.clip = ambience;
            air.loop = true;
            air.Play();
            Apply();
        }

        private AudioSource Source(string group)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            if (mixer != null)
            {
                var matches = mixer.FindMatchingGroups(group);
                if (matches.Length > 0) source.outputAudioMixerGroup = matches[0];
            }
            return source;
        }

        private static AudioClip Generate(string name, float length, float pitch, bool looping)
        {
            const int rate = 24000;
            var samples = new float[Mathf.RoundToInt(rate * length)];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / rate;
                float phase = time * Mathf.PI * 2;
                if (looping)
                    samples[i] = (Mathf.Sin(phase * pitch) * .31f + Mathf.Sin(phase * 73) * .13f +
                        Mathf.Sin(phase * 98) * .09f) * (.22f + .035f * Mathf.Cos(phase * .5f));
                else
                {
                    float taper = Mathf.Min(time / .022f, 1) * Mathf.Min((length - time) / .11f, 1);
                    samples[i] = (Mathf.Sin(phase * pitch) + .18f * Mathf.Sin(phase * pitch * 2)) * taper * .21f;
                }
            }
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void Apply()
        {
            air.volume = Volume("Ambience", settings.ambience) * (settings.reduced ? .12f : .28f) * zone;
            interfaceSound.volume = Volume("Effects", settings.effects) * (settings.reduced ? .24f : .47f);
            tones.volume = Volume("Receiver", settings.receiver) * (settings.reduced ? .3f : .56f);
            if (mixer != null) mixer.SetFloat("Master", Decibels(settings.master));
        }

        private float Volume(string group, float value) =>
            mixer != null && mixer.SetFloat(group, Decibels(value)) ? 1 : settings.master * value;

        private static float Decibels(float value) => value > 0 ? 20 * Mathf.Log10(value) : -80;

        public void SetZone(RoomTemplate template)
        {
            float target = template == RoomTemplate.Quiet ? .32f : template == RoomTemplate.Listening ? .7f : 1;
            zone = Mathf.MoveTowards(zone, target, Time.unscaledDeltaTime * .65f);
            air.volume = (mixer != null ? 1 : settings.master * settings.ambience) * (settings.reduced ? .12f : .28f) * zone;
        }

        public void SetAmbientPaused(bool paused)
        {
            if (paused) air.Pause();
            else air.UnPause();
        }

        public void Contact() => interfaceSound.PlayOneShot(chime);

        public void PlayPattern(int[] pattern, int delay = 0)
        {
            StopPattern();
            sequence = StartCoroutine(Pattern(pattern, delay));
        }

        private IEnumerator Pattern(int[] pattern, int delay)
        {
            foreach (int pitch in pattern)
            {
                tones.PlayOneShot(pitches[pitch - 1]);
                yield return new WaitForSecondsRealtime(.38f);
            }
            if (delay > 0)
            {
                // The spillway cue is measured from the end of the three-tone phrase.
                yield return new WaitForSecondsRealtime(delay / 1000f);
                tones.PlayOneShot(pitches[pattern[2] - 1], .45f);
            }
            sequence = null;
        }

        public void StopPattern()
        {
            if (sequence != null) StopCoroutine(sequence);
            sequence = null;
            tones.Stop();
        }

        private void OnDestroy()
        {
            Destroy(ambience);
            Destroy(chime);
            if (pitches != null)
                foreach (var clip in pitches) Destroy(clip);
        }
    }
}
