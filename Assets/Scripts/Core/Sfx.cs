using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Every sound is synthesised at boot into ordinary clips (so it also plays in the browser build): a two-voice engine
    /// that rises with speed, tyre squeal, rain hiss, a synthwave loop, and a set of crunchy one-shots.
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        public static Sfx I; const int SR = 22050;
        AudioSource engine, skid, rain, music; readonly AudioSource[] one = new AudioSource[10]; int oi;
        readonly Dictionary<string, AudioClip> clips = new(); static System.Random rnd = new(9);
        static float N() => (float)rnd.NextDouble() * 2 - 1;

        public static Sfx Create()
        {
            var go = new GameObject("Sfx"); I = go.AddComponent<Sfx>(); go.AddComponent<AudioListener>();
            I.Build(); return I;
        }
        AudioSource Src(bool loop) { var s = gameObject.AddComponent<AudioSource>(); s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0; return s; }

        public static AudioClip Make(string name, float sec, Func<float, int, float> f)
        {
            int n = Mathf.Max(1, (int)(sec * SR)); var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)SR, i), -1, 1);
            var c = AudioClip.Create(name, n, 1, SR, false); c.SetData(d, 0); return c;
        }
        static float Saw(float t, float f) => 2 * (t * f - Mathf.Floor(t * f + .5f));
        static float Sq(float t, float f, float pw = .5f) => (t * f - Mathf.Floor(t * f)) < pw ? 1 : -1;
        static float Env(float t, float a, float d) => t < a ? t / a : Mathf.Exp(-(t - a) / d);

        void Build()
        {
            float lp = 0, lp2 = 0, hp = 0, prev = 0;
            clips["engine"] = Make("engine", 1, (t, i) => { float s = Saw(t, 55) * .6f + Sq(t, 110, .3f) * .25f + Sq(t, 27.5f) * .3f; lp += (s - lp) * .18f; return lp * .8f; });
            clips["skid"] = Make("skid", 1, (t, i) => { float n = N(); hp = .92f * (hp + n - prev); prev = n; lp2 += (hp - lp2) * .35f; return lp2 * (.6f + .4f * Mathf.Sin(t * 2 * Mathf.PI * 9)) * .7f; });
            clips["rain"] = Make("rain", 2, (t, i) => { lp += (N() - lp) * .5f; return lp * .5f * (1 - .2f * Mathf.Sin(t * Mathf.PI)); });
            clips["hop"] = Make("hop", .18f, (t, i) => Sq(t, 220 + t * 2600) * Env(t, .005f, .06f) * .5f);
            clips["land"] = Make("land", .25f, (t, i) => (Mathf.Sin(2 * Mathf.PI * (70 - t * 120) * t) * .8f + N() * .3f * Env(t, .001f, .02f)) * Env(t, .002f, .08f));
            clips["coin"] = Make("coin", .22f, (t, i) => Sq(t, t < .06f ? 988 : 1319, .25f) * Env(t, .002f, .08f) * .35f);
            clips["smash"] = Make("smash", .4f, (t, i) => { lp += (N() - lp) * .5f; return (lp * .9f + Mathf.Sin(2 * Mathf.PI * 60 * t) * .6f) * Env(t, .002f, .09f); });
            clips["boom"] = Make("boom", 1.1f, (t, i) => { lp += (N() - lp) * .15f; return (lp * 1.6f + Mathf.Sin(2 * Mathf.PI * (50 - 30 * t) * t) * .8f) * Env(t, .004f, .3f); });
            clips["zap"] = Make("zap", .4f, (t, i) => Sq(t, 1600 * Mathf.Exp(-t * 7) + 80 * Mathf.Sin(t * 300), .5f) * Env(t, .002f, .15f) * .4f);
            clips["charge"] = Make("charge", 1.2f, (t, i) => Sq(t, 300 + t * 500, .5f) * (t / 1.2f) * .18f * (Mathf.Repeat(t * 12, 1) < .5f ? 1 : .4f));
            clips["hit"] = Make("hit", .5f, (t, i) => { lp += (N() - lp) * .3f; return (lp + Saw(t, 90 - t * 80) * .5f) * Env(t, .002f, .14f); });
            clips["ui"] = Make("ui", .05f, (t, i) => Sq(t, 1760, .5f) * Env(t, .001f, .015f) * .25f);
            clips["nitro"] = Make("nitro", .9f, (t, i) => { lp += (N() - lp) * (.05f + t * .3f); return lp * 1.4f * Env(t, .05f, .4f); });
            clips["pickup"] = Make("pickup", .45f, (t, i) => { float f = t < .1f ? 523 : t < .2f ? 659 : t < .3f ? 784 : 1047; return Sq(t, f, .25f) * Env(t, .002f, .3f) * .3f; });
            clips["chime"] = Make("chime", .8f, (t, i) => (Mathf.Sin(2 * Mathf.PI * 880 * t) + Mathf.Sin(2 * Mathf.PI * 1320 * t) * .5f) * Env(t, .003f, .25f) * .3f);
            clips["whoosh"] = Make("whoosh", .35f, (t, i) => { lp += (N() - lp) * (.1f + .4f * Mathf.Sin(t / .35f * Mathf.PI)); return lp * Mathf.Sin(t / .35f * Mathf.PI) * .8f; });
            clips["music"] = Music();
            engine = Src(true); engine.clip = clips["engine"]; engine.volume = 0;
            skid = Src(true); skid.clip = clips["skid"]; skid.volume = 0;
            rain = Src(true); rain.clip = clips["rain"]; rain.volume = 0;
            music = Src(true); music.clip = clips["music"]; music.volume = .32f;
            for (int k = 0; k < one.Length; k++) one[k] = Src(false);
        }

        /// <summary>Eight bars of night-drive synthwave at 112 bpm in A minor: pad, bass, arp, drums.</summary>
        public static AudioClip Music()
        {
            const float bpm = 112; float beat = 60 / bpm; int bars = 8; float len = bars * 4 * beat;
            int[][] chords = { new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 48, 52, 55 }, new[] { 55, 59, 62 } };   // Am F C G
            float Hz(int m) => 440 * Mathf.Pow(2, (m - 69) / 12f);
            float lpPad = 0, lpBass = 0, hpN = 0, pn = 0;
            return Make("music", len, (t, i) =>
            {
                float b = t / beat; int bar = (int)(b / 4) % bars; var ch = chords[bar % 4]; float inBeat = b - Mathf.Floor(b), inBar = b - bar * 4;
                // pad: detuned saws, slow filter swell
                float pad = 0; foreach (var m in ch) pad += Saw(t, Hz(m)) + Saw(t, Hz(m) * 1.006f);
                lpPad += (pad / 6 - lpPad) * (.03f + .02f * Mathf.Sin(t * .7f));
                // bass: root on 8ths, octave bounce
                float e8 = b * 2 - Mathf.Floor(b * 2); int step8 = (int)(b * 2) % 2;
                float bass = Sq(t, Hz(ch[0] - 24 + step8 * 12), .4f) * Mathf.Exp(-e8 * 2.5f);
                lpBass += (bass - lpBass) * .12f;
                // arp: 16ths through the chord, an octave up
                int s16 = (int)(b * 4); float e16 = b * 4 - s16; int note = ch[s16 % 3] + 12 + (s16 % 8 >= 6 ? 12 : 0);
                float arp = Sq(t, Hz(note), .25f) * Mathf.Exp(-e16 * 6) * (bar >= 2 ? .5f : .0f);
                // drums
                float kick = (inBeat < .5f && ((int)b % 2 == 0)) ? Mathf.Sin(2 * Mathf.PI * (120 * Mathf.Exp(-inBeat * beat * 30)) * inBeat * beat) * Mathf.Exp(-inBeat * beat * 12) : 0;
                float n = N(); hpN = .9f * (hpN + n - pn); pn = n;
                float snare = ((int)b % 2 == 1) ? (n * .7f + Mathf.Sin(2 * Mathf.PI * 190 * inBeat * beat) * .3f) * Mathf.Exp(-inBeat * beat * 18) : 0;
                float hat = hpN * Mathf.Exp(-e8 * beat * .5f * 60) * .35f;
                float mix = lpPad * .55f + lpBass * .5f + arp * .22f + kick * .8f + snare * .35f * (bar >= 1 ? 1 : 0) + hat * .5f;
                // fade the loop seam
                float edge = Mathf.Min(t, len - t); mix *= Mathf.Clamp01(edge / .01f);
                return mix * .6f;
            });
        }

        public static void Play(string id, float vol = 1, float pitch = 1)
        {
            if (I == null || !I.clips.TryGetValue(id, out var c)) return;
            var s = I.one[I.oi = (I.oi + 1) % I.one.Length]; s.pitch = pitch * UnityEngine.Random.Range(.96f, 1.04f); s.PlayOneShot(c, vol * .8f);
        }

        void Update()
        {
            if (!music.isPlaying && Save.D.music) music.Play();
            if (music.isPlaying && !Save.D.music) music.Stop();
            var pl = Player.I; bool live = pl != null && Run.I != null && Run.I.driving && Time.timeScale > 0;
            if (!engine.isPlaying) { engine.Play(); skid.Play(); rain.Play(); }
            float sp = live ? pl.Speed : 0;
            engine.volume = Mathf.MoveTowards(engine.volume, live ? .16f + Mathf.Min(sp / 34, 1) * .12f : 0, Time.unscaledDeltaTime);
            engine.pitch = .55f + Mathf.Min(sp / 34, 1.2f) * 1.1f + (live && pl.Nitroing ? .35f : 0) + (live && pl.car.grounded == 0 ? .15f : 0);
            skid.volume = Mathf.MoveTowards(skid.volume, live && pl.car.drifting && pl.car.grounded >= 2 ? .22f : 0, Time.unscaledDeltaTime * 3);
            var m = Sky.I?.Current; rain.volume = Mathf.MoveTowards(rain.volume, m != null ? Mathf.Min(m.rain, 1) * .12f : 0, Time.unscaledDeltaTime * .5f);
            music.volume = Run.I != null && Run.I.driving ? .26f : .34f;
        }
    }
}
