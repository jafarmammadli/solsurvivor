using System;
using UnityEngine;

namespace AstroScout
{
    // Tiny synthesizer: all sounds are generated in code (no audio files needed).
    public static class Sfx
    {
        const int SR = 22050;
        static AudioSource one, jetSrc, ambSrc, musSrc, rainSrc;
        static AudioClip click, scan, found, jump, land, warn, beep, refill, radio, launch, whoosh, jetLoop, windLoop, humLoop, step, rainLoop, ping, perfect, tick;
        public static bool On = true;

        public static void Init(GameObject host)
        {
            one = host.AddComponent<AudioSource>(); one.playOnAwake = false; one.spatialBlend = 0f;
            jetSrc = host.AddComponent<AudioSource>(); jetSrc.playOnAwake = false; jetSrc.loop = true; jetSrc.volume = 0f;
            ambSrc = host.AddComponent<AudioSource>(); ambSrc.playOnAwake = false; ambSrc.loop = true; ambSrc.volume = 0f;
            var rnd = new System.Random(7);
            Func<float> n = () => (float)rnd.NextDouble() * 2f - 1f;

            click = Make("click", 0.05f, t => Mathf.Sin(t * 2f * Mathf.PI * 1250f) * Env(t, 0.002f, 0.05f) * 0.5f);
            beep = Make("beep", 0.22f, t =>
            {
                float f = t < 0.09f ? 900f + t * 6000f : 1300f + (t - 0.11f) * 5000f;
                float g = t < 0.09f ? Env(t, 0.004f, 0.09f) : Env(t - 0.11f, 0.004f, 0.11f);
                return Mathf.Sin(t * 2f * Mathf.PI * f) * g * 0.35f;
            });
            scan = Make("scan", 1.3f, t =>
            {
                float f = 380f + 1100f * (t / 1.3f);
                return (Mathf.Sin(t * 2f * Mathf.PI * f) * 0.6f + Mathf.Sin(t * 2f * Mathf.PI * f * 1.5f) * 0.2f) * (0.55f + 0.45f * Mathf.Sin(t * 60f)) * Env(t, 0.05f, 1.3f) * 0.32f;
            });
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            found = Make("found", 1.1f, t =>
            {
                float s = 0f;
                for (int i = 0; i < 4; i++)
                {
                    float st = t - i * 0.11f; if (st < 0) continue;
                    float f = notes[i];
                    s += (Mathf.Sin(st * 2f * Mathf.PI * f) + 0.3f * Mathf.Sin(st * 4f * Mathf.PI * f)) * Mathf.Exp(-st * 3.2f);
                }
                return s * 0.18f;
            });
            ping = Make("ping", 0.12f, t => Mathf.Sin(t * 2f * Mathf.PI * 1760f) * Env(t, 0.003f, 0.12f) * 0.22f);
            tick = Make("tick", 0.08f, t => Mathf.Sin(t * 2f * Mathf.PI * (1400f + t * 4000f)) * Env(t, 0.002f, 0.08f) * 0.3f);
            perfect = Make("perfect", 0.6f, t =>
            {
                float a = Mathf.Sin(t * 2f * Mathf.PI * 1046.5f) * Mathf.Exp(-t * 6f);
                float st = t - 0.09f; float b = st > 0f ? Mathf.Sin(st * 2f * Mathf.PI * 1568f) * Mathf.Exp(-st * 5f) : 0f;
                return (a + b) * 0.22f;
            });
            float lp = 0f;
            jump = Make("jump", 0.35f, t => { lp += (n() - lp) * 0.08f; return (lp * 2.2f + Mathf.Sin(t * 2f * Mathf.PI * (180f + t * 500f)) * 0.3f) * Env(t, 0.02f, 0.35f) * 0.5f; });
            land = Make("land", 0.3f, t => { lp += (n() - lp) * 0.05f; return (Mathf.Sin(t * 2f * Mathf.PI * 70f) * 0.8f + lp * 2f) * Mathf.Exp(-t * 16f) * 0.6f; });
            step = Make("step", 0.12f, t => { lp += (n() - lp) * 0.06f; return lp * 2.5f * Mathf.Exp(-t * 40f) * 0.5f; });
            warn = Make("warn", 0.8f, t =>
            {
                float seg = t % 0.2f; float f = (int)(t / 0.2f) % 2 == 0 ? 880f : 660f;
                return Mathf.Sign(Mathf.Sin(t * 2f * Mathf.PI * f)) * Env(seg, 0.005f, 0.18f) * 0.16f;
            });
            refill = Make("refill", 0.6f, t => Mathf.Sin(t * 2f * Mathf.PI * (300f + t * 400f)) * Env(t, 0.05f, 0.6f) * 0.25f);
            radio = Make("radio", 1.0f, t => { lp += (n() - lp) * 0.5f; float tone = t > 0.45f ? Mathf.Sin(t * 2f * Mathf.PI * 1000f) * 0.4f * Env(t - 0.45f, 0.01f, 0.5f) : 0f; return (lp * 0.35f * (t < 0.5f ? 1f : 0.2f) + tone) * 0.5f; });
            // liftoff: deep rumble that swells, plus engine crackle, fading out as the rocket climbs away
            float lp2 = 0f;
            launch = Make("launch", 4.2f, t =>
            {
                lp += (n() - lp) * 0.02f; lp2 += (n() - lp2) * 0.25f;
                float crackle = Mathf.PerlinNoise(t * 40f, 0.5f) > 0.72f ? lp2 * 1.4f : lp2 * 0.25f;
                float env = Mathf.Min(1f, t / 0.5f) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.4f, 4.2f, t)));
                return Mathf.Clamp((lp * 3.4f + crackle * 0.5f + Mathf.Sin(t * 2f * Mathf.PI * 38f) * 0.12f) * env * 0.8f, -1f, 1f);
            });
            whoosh = Make("whoosh", 0.9f, t => { lp += (n() - lp) * (0.02f + t * 0.1f); return lp * 2.5f * Env(t, 0.25f, 0.9f) * 0.6f; });
            jetLoop = MakeLoop("jet", 1.0f, t => { lp += (n() - lp) * 0.25f; return lp * 0.6f; });
            windLoop = MakeLoop("wind", 4.0f, t => { lp += (n() - lp) * 0.012f; return lp * 3.2f * (0.6f + 0.4f * Mathf.Sin(t * Mathf.PI * 2f / 4f)); });
            humLoop = MakeLoop("hum", 2.0f, t => (Mathf.Sin(t * 2f * Mathf.PI * 55f) * 0.5f + Mathf.Sin(t * 2f * Mathf.PI * 82.5f) * 0.3f + Mathf.Sin(t * 2f * Mathf.PI * 110f) * 0.15f) * 0.5f);
            // rain: soft hiss plus big slow drops landing (fat, low "plips"), random but seamless when looped
            float[] plipAt = new float[90]; float[] plipF = new float[90];
            for (int i = 0; i < plipAt.Length; i++) { plipAt[i] = (float)rnd.NextDouble() * 3f; plipF[i] = 500f + (float)rnd.NextDouble() * 900f; }
            float lp3 = 0f;
            rainLoop = MakeLoop("rain", 3.0f, t =>
            {
                lp3 += (n() - lp3) * 0.35f;
                float v = lp3 * 0.18f;
                for (int i = 0; i < plipAt.Length; i++)
                {
                    float dt = t - plipAt[i]; if (dt < 0f) dt += 3f;   // wraps: tails continue across the loop point
                    if (dt < 0.06f) v += Mathf.Sin(dt * 2f * Mathf.PI * plipF[i] * (1f - dt * 4f)) * Mathf.Exp(-dt * 70f) * 0.35f;
                }
                return v;
            });
            rainSrc = host.AddComponent<AudioSource>(); rainSrc.playOnAwake = false; rainSrc.loop = true; rainSrc.volume = 0f; rainSrc.clip = rainLoop;
            jetSrc.clip = jetLoop;

            musSrc = host.AddComponent<AudioSource>(); musSrc.playOnAwake = false; musSrc.loop = true; musSrc.volume = 0f;
            musSrc.clip = MakeMusic();
            host.AddComponent<MusicTick>();
        }

        // ---------------------------------------------------------- music
        const float MusicVol = 0.2f, MusicDuckVol = 0.06f;   // ducked while a discovery card (and its explainer) is open

        // One calm 16 s loop: Am - F - C - G, a soft pad under a slow plucked arpeggio.
        // It loops with no click: the pad fades to zero at every bar line and note tails wrap around the end.
        static AudioClip MakeMusic()
        {
            const float bar = 4f, step = 0.5f, len = 16f;
            float[][] chords =
            {
                new[] { 220f, 261.63f, 329.63f },      // Am
                new[] { 174.61f, 220f, 261.63f },      // F
                new[] { 196f, 261.63f, 329.63f },      // C
                new[] { 196f, 246.94f, 293.66f },      // G
            };
            int[] arp = { 0, 1, 2, 1, 0, 2, 1, 2 };
            int steps = (int)(len / step), count = (int)(len * SR);
            var d = new float[count];
            const float tau = 2f * Mathf.PI;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SR;
                var ch = chords[(int)(t / bar) % 4];
                float e = Mathf.Sin(Mathf.PI * (t % bar) / bar); e *= e;
                float v = (Mathf.Sin(tau * ch[0] * 0.5f * t) + 0.6f * Mathf.Sin(tau * ch[1] * t) + 0.5f * Mathf.Sin(tau * ch[2] * t)) * e * 0.1f;
                int k = (int)(t / step);
                for (int j = 0; j < 5; j++)   // the last five notes are still ringing
                {
                    int n = ((k - j) % steps + steps) % steps;
                    float dt = t - (k - j) * step;
                    float f = chords[n / 8 % 4][arp[n % 8]] * 2f;
                    v += (Mathf.Sin(tau * f * dt) + 0.25f * Mathf.Sin(tau * 2f * f * dt)) * Mathf.Exp(-dt * 3f) * Mathf.Min(1f, dt * 200f) * 0.16f;
                }
                d[i] = Mathf.Clamp(v, -1f, 1f);
            }
            var c = AudioClip.Create("music", count, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        // Follows the sound toggle (Save.Sound -> On) and ducks under cards. Called every frame by MusicTick.
        public static void TickMusic()
        {
            if (musSrc == null) return;
            var g = Game.I;
            bool duck = g != null && g.card != null && g.card.IsOpen;
            float target = !On ? 0f : duck ? MusicDuckVol : MusicVol;
            musSrc.volume = Mathf.MoveTowards(musSrc.volume, target, Time.unscaledDeltaTime * 0.4f);
            if (On && !musSrc.isPlaying) musSrc.Play();
            else if (!On && musSrc.volume <= 0f && musSrc.isPlaying) musSrc.Pause();
        }

        static float Env(float t, float a, float len)
        {
            if (t < 0 || t > len) return 0f;
            if (t < a) return t / a;
            float k = 1f - (t - a) / Mathf.Max(0.0001f, len - a);
            return k * k;
        }

        static AudioClip Make(string name, float dur, Func<float, float> f)
        {
            int count = Mathf.Max(1, (int)(dur * SR));
            var d = new float[count];
            for (int i = 0; i < count; i++) d[i] = Mathf.Clamp(f(i / (float)SR), -1f, 1f);
            var c = AudioClip.Create(name, count, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        static AudioClip MakeLoop(string name, float dur, Func<float, float> f)
        {
            int count = (int)(dur * SR);
            var d = new float[count];
            for (int i = 0; i < count; i++) d[i] = f(i / (float)SR);
            int fade = SR / 10;
            for (int i = 0; i < fade; i++) { float k = i / (float)fade; d[count - fade + i] = Mathf.Lerp(d[count - fade + i], d[i], k); }
            for (int i = 0; i < count; i++) d[i] = Mathf.Clamp(d[i], -1f, 1f);
            var c = AudioClip.Create(name, count, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        static void Play(AudioClip c, float vol = 1f, float pitch = 1f)
        {
            if (!On || one == null || c == null) return;
            one.pitch = pitch;
            one.PlayOneShot(c, vol);
        }

        public static void Click() { Play(click, 0.6f); }
        public static void Beep() { Play(beep, 0.7f, UnityEngine.Random.Range(0.92f, 1.1f)); }
        public static void Scan() { Play(scan, 0.8f); }
        public static void Found() { Play(found, 0.9f); }
        public static void Found(float pitch) { Play(found, 0.9f, pitch); }
        public static void Ping(float vol = 0.5f) { Play(ping, vol); }
        public static void Perfect() { Play(perfect, 0.8f); }
        public static void Tick() { Play(tick, 0.5f, UnityEngine.Random.Range(0.95f, 1.08f)); }
        public static void Jump() { Play(jump, 0.5f); }
        public static void Land(float k) { Play(land, Mathf.Clamp01(k) * 0.8f); }
        public static void Step() { Play(step, 0.25f, UnityEngine.Random.Range(0.85f, 1.15f)); }
        public static void Warn() { Play(warn, 0.7f); }
        public static void Refill() { Play(refill, 0.5f); }
        public static void Radio() { Play(radio, 0.8f); }
        public static void Launch() { Play(launch, 0.9f); }
        public static void Whoosh() { Play(whoosh, 0.7f); }

        public static void Jet(float k)
        {
            if (jetSrc == null) return;
            float target = On ? Mathf.Clamp01(k) * 0.35f : 0f;
            jetSrc.volume = Mathf.MoveTowards(jetSrc.volume, target, Time.deltaTime * 2f);
            if (jetSrc.volume > 0.001f && !jetSrc.isPlaying) jetSrc.Play();
            if (jetSrc.volume <= 0.001f && jetSrc.isPlaying) jetSrc.Stop();
        }

        // Jet loop is only updated while the astronaut moves; call this whenever play stops (pause, card, menus).
        public static void StopJet()
        {
            if (jetSrc != null && jetSrc.isPlaying) { jetSrc.volume = 0f; jetSrc.Stop(); }
        }

        // Rain loop volume follows the shower strength k (0..1).
        public static void Rain(float k)
        {
            if (rainSrc == null) return;
            float target = On ? Mathf.Clamp01(k) * 0.45f : 0f;
            rainSrc.volume = Mathf.MoveTowards(rainSrc.volume, target, Time.deltaTime);
            if (rainSrc.volume > 0.001f && !rainSrc.isPlaying) rainSrc.Play();
            if (rainSrc.volume <= 0.001f && rainSrc.isPlaying) rainSrc.Stop();
        }

        // ambient loop: "wind", "hum" or null (a new ambience also silences any rain left from the last world)
        public static void Ambient(string kind, float vol)
        {
            if (rainSrc != null && rainSrc.isPlaying) { rainSrc.volume = 0f; rainSrc.Stop(); }
            if (ambSrc == null) return;
            AudioClip c = kind == "wind" ? windLoop : kind == "hum" ? humLoop : null;
            if (c == null || !On) { ambSrc.Stop(); ambSrc.volume = 0; return; }
            if (ambSrc.clip != c) { ambSrc.clip = c; ambSrc.Play(); }
            if (!ambSrc.isPlaying) ambSrc.Play();
            ambSrc.volume = vol;
        }

        public static void SetOn(bool on)
        {
            On = on;
            if (!on) { if (jetSrc != null) jetSrc.Stop(); if (ambSrc != null) ambSrc.Stop(); if (rainSrc != null) rainSrc.Stop(); }
        }
    }

    class MusicTick : MonoBehaviour { void Update() { Sfx.TickMusic(); } }
}
