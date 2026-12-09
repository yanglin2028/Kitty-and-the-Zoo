// ---------------------------------------------------------------------------
//  AudioBank.cs - loads SFX/BGM from Resources/Audio and plays them through a
//  small pool of AudioSources. Missing clips are synthesised on the fly so the
//  game is never silent and never throws.
// ---------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

namespace KittyZoo
{
    public static class AudioBank
    {
        static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();
        static AudioSource _sfx;
        static AudioSource _music;
        static bool _muted;

        public static bool Muted
        {
            get { return _muted; }
            set
            {
                _muted = value;
                if (_music != null) _music.mute = value;
            }
        }

        public static void Init(GameObject host)
        {
            if (_sfx == null)
            {
                _sfx = host.AddComponent<AudioSource>();
                _sfx.playOnAwake = false;
                _sfx.spatialBlend = 0f;
            }
            if (_music == null)
            {
                _music = host.AddComponent<AudioSource>();
                _music.playOnAwake = false;
                _music.loop = true;
                _music.spatialBlend = 0f;
                _music.volume = 0.35f;
            }
        }

        public static AudioClip Get(string name)
        {
            AudioClip c;
            if (Clips.TryGetValue(name, out c) && c != null) return c;
            c = Resources.Load<AudioClip>("Audio/" + name);
            if (c == null) c = Synthesise(name);
            Clips[name] = c;
            return c;
        }

        public static void Play(string name)
        {
            Play(name, 1f, 1f);
        }

        public static void Play(string name, float volume, float pitch)
        {
            if (_sfx == null || _muted) return;
            AudioClip c = Get(name);
            if (c == null) return;
            _sfx.pitch = pitch;
            _sfx.PlayOneShot(c, Mathf.Clamp01(volume));
        }

        public static void PlayMusic(string name, float volume)
        {
            if (_music == null) return;
            AudioClip c = Get(name);
            if (c == null) return;
            if (_music.clip == c && _music.isPlaying) return;
            _music.clip = c;
            _music.volume = Mathf.Clamp01(volume);
            _music.loop = true;
            _music.Play();
        }

        public static void StopMusic()
        {
            if (_music != null) _music.Stop();
        }

        // -------------------------------------------------------------------
        //  fallback synthesis: a short shaped blip so a missing file is not fatal
        // -------------------------------------------------------------------
        static AudioClip Synthesise(string name)
        {
            const int rate = 44100;
            float dur = 0.22f;
            float f0 = 660f;
            float f1 = 880f;
            if (name == "meow") { dur = 0.45f; f0 = 620f; f1 = 880f; }
            else if (name == "jump") { dur = 0.18f; f0 = 420f; f1 = 900f; }
            else if (name == "land") { dur = 0.12f; f0 = 220f; f1 = 120f; }
            else if (name == "pickup") { dur = 0.20f; f0 = 880f; f1 = 1320f; }
            else if (name == "unlock") { dur = 0.45f; f0 = 520f; f1 = 1180f; }
            else if (name == "error") { dur = 0.25f; f0 = 400f; f1 = 220f; }
            else if (name == "flip") { dur = 0.55f; f0 = 300f; f1 = 1400f; }
            else if (name == "success") { dur = 1.6f; f0 = 523f; f1 = 1046f; }
            else if (name == "ambient") { dur = 6f; f0 = 196f; f1 = 196f; }

            int count = Mathf.Max(64, Mathf.RoundToInt(rate * dur));
            float[] data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float f = Mathf.Lerp(f0, f1, t);
                phase += 2f * Mathf.PI * f / rate;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)) ;
                float v = Mathf.Sin(phase);
                if (name == "ambient")
                {
                    v = Mathf.Sin(phase) * 0.6f + Mathf.Sin(phase * 1.5f) * 0.4f;
                    env = 1f;
                }
                data[i] = v * env * 0.5f;
            }
            AudioClip clip = AudioClip.Create("synth_" + name, count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
