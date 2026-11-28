using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Pixel particles: camera-facing squares a pixel or three wide, rebuilt into two meshes each frame (solid and glowing).
    /// Sparks, smoke, dust, nitro flame, debris, confetti, cash, rain splashes, drone explosions.
    /// </summary>
    public class Fx : MonoBehaviour
    {
        public static Fx I;
        struct P { public Vector3 p, v; public float life, max, size, grav, drag; public Color c, c2; public bool glow, shrink; }
        readonly List<P> ps = new(); Mesh solid, glow; readonly Mk ms = new(), mg = new();

        public static Fx Create()
        {
            var go = new GameObject("Fx"); I = go.AddComponent<Fx>();
            I.solid = new Mesh(); I.glow = new Mesh(); I.solid.MarkDynamic(); I.glow.MarkDynamic();
            var a = Lib.Obj("FxSolid", go.transform, I.solid, Lib.Unlit, false); var b = Lib.Obj("FxGlow", go.transform, I.glow, Lib.Glow, false);
            return I;
        }
        void Emit(Vector3 p, Vector3 v, float life, float size, Color c, Color c2, bool glow, float grav = 0, float drag = 0, bool shrink = true)
        {
            if (ps.Count > 1400) return;
            ps.Add(new P { p = p, v = v, life = life, max = life, size = size, c = c, c2 = c2, glow = glow, grav = grav, drag = drag, shrink = shrink });
        }
        static Color L(string h) => C.Raw(C.Hex(h));
        public void Sparks(Vector3 p, int n, Color tint)
        {
            for (int i = 0; i < n; i++) Emit(p, Random.insideUnitSphere * 9 + Vector3.up * 4, Random.Range(.25f, .6f), .17f, Color.Lerp(L("fff0a0"), C.Raw(tint), Random.value * .5f), L("ff5a20"), true, 22, 1.5f);
        }
        public void Smoke(Vector3 p, int n)
        {
            for (int i = 0; i < n; i++) Emit(p + Random.insideUnitSphere * .3f, Random.insideUnitSphere * .8f + Vector3.up * 1.2f, Random.Range(.6f, 1.1f), Random.Range(.35f, .55f), L("c8c0d8"), L("5a5070"), false, -.5f, 1.2f);
        }
        public void Dust(Vector3 p, int n)
        {
            for (int i = 0; i < n; i++) { var d = Random.insideUnitCircle.normalized; Emit(p, new Vector3(d.x, .3f, d.y) * Random.Range(3, 7), Random.Range(.3f, .6f), .3f, L("8a7a98"), L("3a3048"), false, 2, 3); }
        }
        public void Flame(Vector3 p, Vector3 v)
        {
            Emit(p + Random.insideUnitSphere * .15f, v + Random.insideUnitSphere, .22f, .32f, L("8af0ff"), L("ff3aa0"), true, 0, 2);
        }
        public void Debris(Vector3 p, int n, Color a, Color b)
        {
            for (int i = 0; i < n; i++) Emit(p + Random.insideUnitSphere * .5f, Random.insideUnitSphere * 7 + Vector3.up * 6, Random.Range(.6f, 1.2f), Random.Range(.17f, .34f), C.Raw(Random.value < .5f ? a : b), C.Raw(b), false, 20, .5f, false);
        }
        public void Boom(Vector3 p, Color c)
        {
            for (int i = 0; i < 40; i++) Emit(p, Random.insideUnitSphere * 12, Random.Range(.3f, .7f), Random.Range(.2f, .5f), L("fff4c0"), C.Raw(c), true, 4, 3);
            Smoke(p, 10); Sparks(p, 16, c);
        }
        public void Confetti(Vector3 p, int n)
        {
            string[] cols = { "ff4fa0", "ffd36a", "3ad6c8", "c84cff", "ffffff" };
            for (int i = 0; i < n; i++) { var c = L(cols[i % cols.Length]); Emit(p, Random.insideUnitSphere * 6 + Vector3.up * 8, Random.Range(.8f, 1.5f), .17f, c, c, true, 9, 2, false); }
        }
        public void Ring(Vector3 p, float r, Color c, int n = 36)
        {
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Emit(p + d * r * .3f, d * r * 2.5f, .4f, .2f, C.Raw(c), C.Raw(c), true, 0, 4); }
        }
        public void Streak(Vector3 p, Vector3 v) { Emit(p, v, .16f, .17f, L("e8f4ff"), L("3ad6ff"), true, 0, 0, false); }
        public void Steam(Vector3 p) { for (int i = 0; i < 2; i++) Emit(p + Random.insideUnitSphere * .4f, new Vector3(Random.Range(-.3f, .3f), Random.Range(1f, 2f), Random.Range(-.3f, .3f)), Random.Range(1.5f, 2.6f), Random.Range(.5f, .85f), L("8a8aa8"), L("3a3a50"), false, -.2f, .6f, false); }
        public void Splash(Vector3 p) { for (int i = 0; i < 3; i++) Emit(p, new Vector3(Random.Range(-1f, 1f), 2.5f, Random.Range(-1f, 1f)), .25f, .17f, L("a0b8e0"), L("506080"), false, 14); }

        void LateUpdate()
        {
            float dt = Time.deltaTime; ms.Clear(); mg.Clear();
            var cam = PixelCam.I != null ? PixelCam.I.cam.transform : transform;
            Vector3 r = cam.right, u = cam.up;
            for (int i = ps.Count - 1; i >= 0; i--)
            {
                var q = ps[i]; q.life -= dt;
                if (q.life <= 0) { ps[i] = ps[ps.Count - 1]; ps.RemoveAt(ps.Count - 1); continue; }
                q.v += Vector3.down * (q.grav * dt); q.v *= 1 / (1 + q.drag * dt); q.p += q.v * dt;
                if (q.p.y < 0.02f && q.grav > 0) { q.p.y = .02f; q.v.y *= -.3f; q.v.x *= .6f; q.v.z *= .6f; }
                ps[i] = q;
                float k = q.life / q.max; float s = q.shrink ? q.size * Mathf.Max(.35f, k) : q.size;
                s = Mathf.Max(.17f, Mathf.Round(s * 6) / 6f);
                var c = Color.Lerp(q.c2, q.c, k); c.a = 1;
                var m = q.glow ? mg : ms; var h = s * .5f;
                m.Quad(q.p - r * h - u * h, q.p - r * h + u * h, q.p + r * h + u * h, q.p + r * h - u * h, c, false);
            }
            Upload(solid, ms); Upload(glow, mg);
        }
        static void Upload(Mesh mesh, Mk m)
        {
            mesh.Clear(); if (m.V.Count == 0) return;
            mesh.SetVertices(m.V); mesh.SetNormals(m.N); mesh.SetColors(m.Cl); mesh.SetUVs(0, m.U); mesh.SetTriangles(m.T, 0);
            mesh.bounds = new Bounds(PixelCam.I != null ? PixelCam.I.focus : Vector3.zero, Vector3.one * 600);
        }
    }

    /// <summary>Game feel: hit-stop, haptics.</summary>
    public static class Juice
    {
#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void NS_Haptic(int kind);
#else
        static void NS_Haptic(int kind) { }
#endif
        public static void Haptic(int kind) { if (Save.D.haptics) NS_Haptic(kind); }
        static Coroutine stop;
        public static void HitStop(float s)
        {
            if (Boot.I == null || Time.timeScale == 0) return;
            if (stop != null) Boot.I.StopCoroutine(stop);
            stop = Boot.I.StartCoroutine(Stop(s));
        }
        static IEnumerator Stop(float s)
        {
            float prev = Time.timeScale > .05f ? Time.timeScale : 1;
            Time.timeScale = .05f; yield return new WaitForSecondsRealtime(s); Time.timeScale = prev; stop = null;
        }
    }
}
