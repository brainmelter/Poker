using System;
using System.Collections.Generic;
using UnityEngine;

namespace VelvetAce
{
    /// <summary>
    /// Synthesizes all table sounds at runtime (no audio assets required) and
    /// plays them through a small pool of AudioSources. Toggle with Enabled.
    /// </summary>
    public sealed class PokerAudio : MonoBehaviour
    {
        private const int SampleRate = 44100;

        private AudioSource _source;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private readonly System.Random _rng = new System.Random(1337);

        public bool Enabled = true;

        public static PokerAudio Create(Transform parent)
        {
            var go = new GameObject("PokerAudio");
            go.transform.SetParent(parent, false);
            var audio = go.AddComponent<PokerAudio>();
            audio.Init();
            return audio;
        }

        private void Init()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = 0.75f;

            _clips["click"] = BuildClick();
            _clips["deal"] = BuildSwoosh(0.11f, 0.30f, 900f, 2600f, 0.35f);
            _clips["flip"] = BuildFlip();
            _clips["chip"] = BuildChip(0.070f, 2200f, 0.55f);
            _clips["chips"] = BuildChipStack();
            _clips["check"] = BuildKnock(0.09f, 165f, 0.75f);
            _clips["fold"] = BuildFold();
            _clips["win"] = BuildArpeggio(new[] { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f }, 0.085f, 0.9f);
            _clips["lose"] = BuildArpeggio(new[] { 392.00f, 349.23f, 293.66f, 261.63f }, 0.12f, -1f);
            _clips["allin"] = BuildArpeggio(new[] { 440f, 554.37f, 659.25f, 880f, 1108.73f }, 0.06f, 0.8f);
        }

        public void Play(string id, float volumeScale = 1f, float pitch = 1f)
        {
            if (!Enabled || _source == null) return;
            if (!_clips.TryGetValue(id, out AudioClip clip) || clip == null) return;
            _source.pitch = pitch;
            _source.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }

        // ------------------------------------------------------------------ synth helpers
        private static AudioClip MakeClip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Envelope(float t, float duration, float attack, float release)
        {
            float a = attack <= 0f ? 1f : Mathf.Clamp01(t / attack);
            float r = Mathf.Clamp01((duration - t) / release);
            return a * r;
        }

        private AudioClip BuildClick()
        {
            const float dur = 0.045f;
            int n = (int)(dur * SampleRate);
            float[] d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 90f);
                float tone = Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.25f;
                float noise = ((float)_rng.NextDouble() * 2f - 1f) * 0.25f;
                d[i] = (tone + noise) * env * 0.55f;
            }

            return MakeClip("click", d);
        }

        private AudioClip BuildSwoosh(float dur, float amp, float f0, float f1, float noiseAmt)
        {
            int n = (int)(dur * SampleRate);
            float[] d = new float[n];
            float phase = 0f;
            float last = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = t / dur;
                float env = Mathf.Sin(u * Mathf.PI);
                float f = Mathf.Lerp(f0, f1, u);
                phase += 2f * Mathf.PI * f / SampleRate;
                float noise = (float)_rng.NextDouble() * 2f - 1f;
                noise = (noise + last) * 0.5f;
                last = noise;
                d[i] = (Mathf.Sin(phase) * 0.12f + noise * noiseAmt) * env * env * amp;
            }

            return MakeClip("deal", d);
        }

        private AudioClip BuildFlip()
        {
            const float dur = 0.13f;
            int n = (int)(dur * SampleRate);
            float[] d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = t / dur;
                float env = Mathf.Pow(1f - u, 1.6f);
                float noise = (float)_rng.NextDouble() * 2f - 1f;
                float snap = Mathf.Exp(-t * 55f) * Mathf.Sin(2f * Mathf.PI * 1500f * t);
                float tail = Mathf.Sin(2f * Mathf.PI * (520f + 300f * u) * t) * 0.25f * u;
                d[i] = (noise * 0.30f * Mathf.Sin(u * Mathf.PI) + snap * 0.5f + tail) * env * 0.6f;
            }

            return MakeClip("flip", d);
        }

        private AudioClip BuildChip(float dur, float freq, float amp)
        {
            int n = (int)(dur * SampleRate);
            float[] d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 42f);
                float s = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.45f
                        + Mathf.Sin(2f * Mathf.PI * freq * 1.62f * t) * 0.28f
                        + Mathf.Sin(2f * Mathf.PI * freq * 0.55f * t) * 0.30f;
                float click = ((float)_rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 220f) * 0.5f;
                d[i] = (s + click) * env * amp;
            }

            return MakeClip("chip", d);
        }

        private AudioClip BuildChipStack()
        {
            const float dur = 0.32f;
            int n = (int)(dur * SampleRate);
            float[] d = new float[n];
            float[] starts = { 0f, 0.045f, 0.085f, 0.14f, 0.185f };
            float[] freqs = { 2300f, 1950f, 2600f, 2100f, 1750f };
            for (int k = 0; k < starts.Length; k++)
            {
                int start = (int)(starts[k] * SampleRate);
                for (int i = start; i < n; i++)
                {
                    float t = (float)(i - start) / SampleRate;
                    float env = Mathf.Exp(-t * 46f);
                    float s = Mathf.Sin(2f * Mathf.PI * freqs[k] * t) * 0.42f
                            + Mathf.Sin(2f * Mathf.PI * freqs[k] * 1.58f * t) * 0.24f
                            + Mathf.Sin(2f * Mathf.PI * freqs[k] * 0.5f * t) * 0.2f;
                    float click = ((float)_rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 240f) * 0.32f;
                    d[i] += (s + click) * env * 0.42f;
                }
            }

            return MakeClip("chips", d);
        }

        private AudioClip BuildKnock(float dur, float freq, float amp)
        {
            int n = (int)(dur * SampleRate);
            float[] d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 58f);
                float body = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.7f + Mathf.Sin(2f * Mathf.PI * freq * 2.3f * t) * 0.25f;
                float tap = Mathf.Sin(2f * Mathf.PI * 740f * t) * Mathf.Exp(-t * 190f) * 0.4f;
                d[i] = (body + tap) * env * amp;
            }

            return MakeClip("check", d);
        }

        private AudioClip BuildFold()
        {
            const float dur = 0.2f;
            int n = (int)(dur * SampleRate);
            float[] d = new float[n];
            float last = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = t / dur;
                float noise = (float)_rng.NextDouble() * 2f - 1f;
                last = last * 0.72f + noise * 0.28f;
                float env = Mathf.Sin(u * Mathf.PI);
                d[i] = last * env * 0.5f * (1f - u * 0.5f);
            }

            return MakeClip("fold", d);
        }

        private AudioClip BuildArpeggio(float[] notes, float step, float dir)
        {
            float dur = step * notes.Length + 0.5f;
            int n = (int)(dur * SampleRate);
            float[] d = new float[n];
            for (int k = 0; k < notes.Length; k++)
            {
                int start = (int)(k * step * SampleRate);
                float f = notes[k];
                bool minor = dir < 0f;
                for (int i = start; i < n; i++)
                {
                    float t = (float)(i - start) / SampleRate;
                    float env = Mathf.Exp(-t * (minor ? 7.5f : 5.5f)) * Mathf.Clamp01(t / 0.006f);
                    float s = Mathf.Sin(2f * Mathf.PI * f * t) * 0.5f;
                    s += Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.16f * Mathf.Exp(-t * 12f);
                    s += Mathf.Sin(2f * Mathf.PI * f * 3f * t) * 0.07f * Mathf.Exp(-t * 16f);
                    if (minor) s *= 0.7f;
                    d[i] += s * env * 0.34f;
                }
            }

            return MakeClip("arp", d);
        }
    }
}
