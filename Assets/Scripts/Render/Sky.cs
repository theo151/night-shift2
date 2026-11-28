using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>One lighting mood: the sun, ambient, the tinted shadow, fog, grade and weather. All colours sRGB hex.</summary>
    public class Mood
    {
        public string name; public string sun = "ffb38a", sky = "5a4a8a", ground = "2a1a30", shadow = "4a2a7a", fog = "2b1838", lift = "1a0a2a";
        public float sunI = 1.1f, sunYaw = 210, sunPitch = 28, fogStart = 210, fogRange = 80, mist = .6f, mistH = 3, sat = 1.25f, rain, neon = 1.2f, levels = 48, glow = 1.1f;
        public string grade = "ffffff";
    }

    /// <summary>Applies moods (the night runs dusk → blue hour → night → rain → storm → the Spire before dawn) and owns the sun.</summary>
    public class Sky : MonoBehaviour
    {
        public static Sky I; public Light sun; Mood cur, from, to; float t = 1, dur = 1;
        public static readonly Dictionary<string, Mood> Moods = new()
        {
            ["dusk"] = new Mood { name = "DUSK", sun = "ffa070", sunI = 1.8f, sky = "b090c8", ground = "503050", shadow = "6a3a90", fog = "7a4a7a", lift = "2a0f30", sunPitch = 30, sunYaw = 70, mist = .35f, grade = "fff0e8", neon = .7f },
            ["blue"] = new Mood { name = "BLUE HOUR", sun = "c890c0", sunI = 1.2f, sky = "6a7ab8", ground = "2a2448", shadow = "3a2a7a", fog = "2a2a5a", lift = "0f1030", sunPitch = 12, sunYaw = 80, mist = .5f, grade = "e8ecff", neon = 1 },
            ["night"] = new Mood { name = "NIGHT RAIN", rain = .5f, sun = "7a8ae0", sunI = .7f, sky = "3a3a72", ground = "1c1430", shadow = "2a1a5a", fog = "140c24", lift = "0a0418", sunPitch = 50, sunYaw = 60, mist = .6f, grade = "f0e8ff", neon = 1.25f, glow = 1.4f },
            ["rain"] = new Mood { name = "RAIN", sun = "6a8ac0", sunI = .45f, sky = "3a4a6a", ground = "182030", shadow = "1a2a4a", fog = "1a2236", lift = "060c18", sunPitch = 55, sunYaw = 75, mist = .9f, mistH = 4, grade = "e0ecff", rain = 1, neon = 1.35f, glow = 1.6f },
            ["storm"] = new Mood { name = "STORM", sun = "7a6ab0", sunI = .3f, sky = "2a1e4a", ground = "100a1e", shadow = "2a124a", fog = "1e1030", lift = "0a0418", sunPitch = 60, sunYaw = 65, mist = 1, mistH = 5, grade = "f4e4ff", rain = 1.5f, neon = 1.4f, glow = 1.7f },
            ["spire"] = new Mood { name = "BEFORE DAWN", sun = "ff8ab0", sunI = .95f, sky = "7a6ab0", ground = "2a1a40", shadow = "5a2a7a", fog = "3a1a4a", lift = "1a0820", sunPitch = 26, sunYaw = 50, mist = .7f, grade = "ffe8f4", neon = 1.3f, glow = 1.5f },
            ["dawn"] = new Mood { name = "DAWN", sun = "ffc0a0", sunI = 1.5f, sky = "a0a0d0", ground = "4a3a50", shadow = "6a4a9a", fog = "c09ab0", lift = "301a30", sunPitch = 14, sunYaw = 60, mist = .3f, grade = "fff4ec", neon = .4f },
            ["dust"] = new Mood { name = "DUST HAZE", sun = "ffb880", sunI = 1.7f, sky = "6a5a8a", ground = "2a1a28", shadow = "3a1a50", fog = "6a3a48", lift = "301818", sunPitch = 22, sunYaw = 70, mist = 0, grade = "fff0e0", neon = .75f, glow = 1 },
            ["garage"] = new Mood { name = "GARAGE", sun = "ffc890", sunI = 1.1f, sky = "9a8ab8", ground = "4a3048", shadow = "3a1a5a", fog = "0a0610", lift = "100818", sunPitch = 50, sunYaw = 50, mist = 0, grade = "fff0e8", neon = 1.2f, fogStart = 300 },
        };
        public static float Neon = 1;

        public static Sky Create()
        {
            var go = new GameObject("Sky"); I = go.AddComponent<Sky>();
            var lg = new GameObject("Sun"); lg.transform.SetParent(go.transform, false);
            I.sun = lg.AddComponent<Light>(); I.sun.type = LightType.Directional; I.sun.shadows = LightShadows.Hard; I.sun.shadowStrength = 1; I.sun.shadowBias = .3f; I.sun.shadowNormalBias = .4f;
            I.Set("dusk", 0);
            return I;
        }

        public void Set(string key, float seconds)
        {
            var m = Moods[key];
            from = cur ?? m; to = m; t = 0; dur = Mathf.Max(.001f, seconds);
            if (seconds <= 0) { cur = m; Apply(m, m, 1); t = 1; }
        }
        public Mood Current => to ?? cur;

        void Update()
        {
            if (t >= 1) return;
            t = Mathf.Min(1, t + Time.unscaledDeltaTime / dur); Apply(from, to, t);
            if (t >= 1) cur = to;
        }

        static Color H(string h) => C.Raw(C.Hex(h));
        static Color L(string a, string b, float t) => Color.Lerp(H(a), H(b), t);
        public float flash;
        void Apply(Mood a, Mood b, float k)
        {
            float f(float x, float y) => Mathf.Lerp(x, y, k);
            sun.color = L(a.sun, b.sun, k); sun.intensity = f(a.sunI, b.sunI);
            sun.transform.rotation = Quaternion.Euler(f(a.sunPitch, b.sunPitch), Mathf.LerpAngle(a.sunYaw, b.sunYaw, k), 0);
            Shader.SetGlobalColor("_NS_SkyAmb", L(a.sky, b.sky, k) * .42f);
            Shader.SetGlobalColor("_NS_GroundAmb", L(a.ground, b.ground, k) * .5f);
            Shader.SetGlobalColor("_NS_ShadowTint", L(a.shadow, b.shadow, k));
            var fog = L(a.fog, b.fog, k);
            Shader.SetGlobalColor("_NS_FogCol", new Color(fog.r, fog.g, fog.b, 1));
            if (PixelCam.I != null) PixelCam.I.cam.backgroundColor = fog;
            float d = PixelCam.I != null ? PixelCam.I.dist : 120;
            Shader.SetGlobalVector("_NS_Fog", new Vector4(d + f(a.fogStart, b.fogStart) - 140 + 40, f(a.fogRange, b.fogRange), f(a.mistH, b.mistH) - 3.8f, 4f));   // mist only pools below street level
            var g = L(a.grade, b.grade, k);
            Shader.SetGlobalVector("_NS_Grade", new Vector4(g.r, g.g, g.b, f(a.sat, b.sat)));
            Shader.SetGlobalColor("_NS_Lift", Color.black);
            Shader.SetGlobalFloat("_NS_Rain", f(a.rain, b.rain));
            Shader.SetGlobalFloat("_NS_Wet", Mathf.Clamp01(f(a.rain, b.rain)));
            Shader.SetGlobalFloat("_NS_Levels", f(a.levels, b.levels));
            Shader.SetGlobalFloat("_NS_Glow", f(a.glow, b.glow));
            Shader.SetGlobalVector("_NS_Ol", new Vector4(.85f, .35f, .55f, 0));
            Neon = f(a.neon, b.neon);
        }

        void LateUpdate()
        {
            flash = Mathf.MoveTowards(flash, 0, Time.unscaledDeltaTime * 3);
            Shader.SetGlobalVector("_NS_Flash", new Vector4(1, .35f, .5f, flash * .35f));
            // storm lightning
            var m = Current; if (m != null && m.rain > 1.2f && Random.value < Time.deltaTime * .08f) { flash = 0; StartCoroutine(Bolt()); }
        }
        System.Collections.IEnumerator Bolt()
        {
            for (int i = 0; i < 2; i++)
            {
                Shader.SetGlobalVector("_NS_Flash", new Vector4(.8f, .85f, 1, .25f)); yield return new WaitForSeconds(.06f);
                Shader.SetGlobalVector("_NS_Flash", Vector4.zero); yield return new WaitForSeconds(.09f);
            }
        }
    }

    /// <summary>
    /// Neon is everywhere but real lights are few: the city registers thousands of virtual lights and the pool hands the
    /// nearest ones to a fixed set of real point lights around the camera each few frames.
    /// </summary>
    public class LightPool : MonoBehaviour
    {
        public struct VL { public Vector3 p; public Color c; public float range, i; }
        public static LightPool I; public readonly List<VL> lights = new(); Light[] pool; float tick;
        public const int Count = 36;
        public Transform follow;

        public static LightPool Create()
        {
            var go = new GameObject("LightPool"); I = go.AddComponent<LightPool>(); I.pool = new Light[Count];
            for (int i = 0; i < Count; i++)
            {
                var l = new GameObject("PL" + i).AddComponent<Light>(); l.transform.SetParent(go.transform, false);
                l.type = LightType.Point; l.shadows = LightShadows.None; l.enabled = false; I.pool[i] = l;
            }
            return I;
        }
        public void Add(Vector3 p, Color c, float range, float i = 1) => lights.Add(new VL { p = p, c = C.Raw(c), range = range, i = i });
        public void Clear() { lights.Clear(); foreach (var l in pool) l.enabled = false; }

        readonly List<int> idx = new(); readonly List<float> dist = new();
        void LateUpdate()
        {
            if ((tick -= Time.deltaTime) > 0) return; tick = .12f;
            var c = PixelCam.I != null ? PixelCam.I.focus : Vector3.zero;
            idx.Clear(); dist.Clear();
            for (int i = 0; i < lights.Count; i++)
            {
                var d = lights[i].p - c; d.y = 0; float s = d.sqrMagnitude;
                if (s > 70 * 70) continue; idx.Add(i); dist.Add(s);
            }
            // partial selection of the nearest
            int n = Mathf.Min(Count, idx.Count);
            for (int a = 0; a < n; a++)
            {
                int best = a; for (int b = a + 1; b < idx.Count; b++) if (dist[b] < dist[best]) best = b;
                (idx[a], idx[best]) = (idx[best], idx[a]); (dist[a], dist[best]) = (dist[best], dist[a]);
            }
            for (int k = 0; k < Count; k++)
            {
                var l = pool[k];
                if (k >= n) { l.enabled = false; continue; }
                var v = lights[idx[k]]; l.enabled = true; l.transform.position = v.p; l.color = v.c; l.range = v.range * 1.3f; l.intensity = v.i * Sky.Neon * 3.5f;   // inverse-square: pools need real punch
            }
        }
    }
}
