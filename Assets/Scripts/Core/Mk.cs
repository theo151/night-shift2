using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
    /// <summary>Colours (sRGB hex → linear vertex colours), emission packing, and a seeded RNG.</summary>
    public static class C
    {
        public static Color Hex(string h, float e = 0)
        {
            int v = System.Convert.ToInt32(h.TrimStart('#'), 16);
            return Lin(new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f), e);
        }
        static float L(float c) => c <= .04045f ? c / 12.92f : Mathf.Pow((c + .055f) / 1.055f, 2.4f);
        static float S(float c) => c <= .0031308f ? c * 12.92f : 1.055f * Mathf.Pow(c, 1 / 2.4f) - .055f;
        /// <summary>sRGB → linear, with the emission packed into alpha (1 = lit surface, 0 = glow ×7).</summary>
        public static Color Lin(Color s, float e = 0) => new(L(s.r), L(s.g), L(s.b), 1 - Mathf.Clamp(e, 0, 7) / 7f);
        public static Color ToS(Color l) => new(S(l.r), S(l.g), S(l.b), l.a);
        public static Color Glow(Color c, float e) { c.a = 1 - Mathf.Clamp(e, 0, 7) / 7f; return c; }
        public static Color Mul(Color c, float k) => new(c.r * k, c.g * k, c.b * k, c.a);
        public static Color Mix(Color a, Color b, float t) => new(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t);
        public static Color Raw(Color c) => new(c.r, c.g, c.b, 1);   // linear, for lights
    }

    public class Rng
    {
        System.Random r; public Rng(int seed) { r = new System.Random(seed); }
        public float F => (float)r.NextDouble();
        public float R(float a, float b) => a + (b - a) * F;
        public int I(int a, int b) => r.Next(a, b);   // [a, b)
        public bool P(float p) => F < p;
        public T Pick<T>(IList<T> l) => l[r.Next(l.Count)];
        public static int Hash(int a, int b = 0, int c = 0) { unchecked { int h = a * 73856093 ^ b * 19349663 ^ c * 83492791; h ^= h >> 13; h *= 0x5bd1e995; return h ^ (h >> 15); } }
    }

    /// <summary>
    /// Flat-shaded mesh builder. Every face owns its vertices (normals drive the outline pass). Colours are linear with the
    /// emission in alpha. A local frame (origin + yaw) lets props be authored in their own space.
    /// </summary>
    public class Mk
    {
        public readonly List<Vector3> V = new(), N = new(); public readonly List<Color> Cl = new(); public readonly List<Vector2> U = new(); public readonly List<int> T = new();
        public Vector3 o; public Quaternion q = Quaternion.identity;
        public static Vector2 White = new(2f / 256, 2f / 256);

        public Mk At(Vector3 p, float yaw = 0) { o = p; q = Quaternion.Euler(0, yaw, 0); return this; }
        public Vector3 P(Vector3 l) => o + q * l;
        public int Count => V.Count;

        /// <summary>a b c d clockwise seen from the front (bottom-left, top-left, top-right, bottom-right).</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, bool local = true)
        {
            if (local) { a = P(a); b = P(b); c = P(c); d = P(d); }
            var n = Vector3.Cross(b - a, c - a).normalized; if (n.sqrMagnitude < .5f) n = Vector3.Cross(c - a, d - a).normalized;
            int i = V.Count; V.Add(a); V.Add(b); V.Add(c); V.Add(d);
            for (int k = 0; k < 4; k++) { N.Add(n); Cl.Add(col); }
            U.Add(ua); U.Add(ub); U.Add(uc); U.Add(ud);
            T.Add(i); T.Add(i + 1); T.Add(i + 2); T.Add(i); T.Add(i + 2); T.Add(i + 3);
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, bool local = true) => Quad(a, b, c, d, col, White, White, White, White, local);
        /// <summary>Quad with a rectangle of the atlas (texel units, origin bottom-left).</summary>
        public void QuadUV(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, RectInt r, bool local = true)
        {
            float s = 1f / Atlas.Size; Vector2 p0 = new(r.x * s, r.y * s), p1 = new((r.x + r.width) * s, (r.y + r.height) * s);
            Quad(a, b, c, d, col, p0, new Vector2(p0.x, p1.y), p1, new Vector2(p1.x, p0.y), local);
        }
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col, bool local = true)
        {
            if (local) { a = P(a); b = P(b); c = P(c); }
            var n = Vector3.Cross(b - a, c - a).normalized; int i = V.Count;
            V.Add(a); V.Add(b); V.Add(c); for (int k = 0; k < 3; k++) { N.Add(n); Cl.Add(col); U.Add(White); }
            T.Add(i); T.Add(i + 1); T.Add(i + 2);
        }

        public const int NoBottom = 1, NoTop = 2, NoFront = 4, NoBack = 8, NoLeft = 16, NoRight = 32;
        /// <summary>Axis box in the local frame: centre c, size s. top/side colours separate.</summary>
        public void Box(Vector3 c, Vector3 s, Color side, Color top, int skip = NoBottom)
        {
            Vector3 h = s * .5f;
            Vector3 p(float x, float y, float z) => c + new Vector3(x * h.x, y * h.y, z * h.z);
            if ((skip & NoTop) == 0) Quad(p(-1, 1, -1), p(-1, 1, 1), p(1, 1, 1), p(1, 1, -1), top);
            if ((skip & NoBottom) == 0) Quad(p(-1, -1, 1), p(-1, -1, -1), p(1, -1, -1), p(1, -1, 1), C.Mul(side, .6f));
            if ((skip & NoFront) == 0) Quad(p(-1, -1, -1), p(-1, 1, -1), p(1, 1, -1), p(1, -1, -1), side);   // −z
            if ((skip & NoBack) == 0) Quad(p(1, -1, 1), p(1, 1, 1), p(-1, 1, 1), p(-1, -1, 1), side);      // +z
            if ((skip & NoLeft) == 0) Quad(p(-1, -1, 1), p(-1, 1, 1), p(-1, 1, -1), p(-1, -1, -1), side);  // −x
            if ((skip & NoRight) == 0) Quad(p(1, -1, -1), p(1, 1, -1), p(1, 1, 1), p(1, -1, 1), side);     // +x
        }
        public void Box(Vector3 c, Vector3 s, Color col, int skip = NoBottom) => Box(c, s, col, col, skip);
        /// <summary>Box standing on y = c.y (c is the centre of its footprint).</summary>
        public void Block(Vector3 foot, Vector3 s, Color side, Color top, int skip = NoBottom) => Box(foot + Vector3.up * (s.y * .5f), s, side, top, skip);
        public void Block(Vector3 foot, Vector3 s, Color col) => Block(foot, s, col, col);

        /// <summary>Upright n-gon prism (wheels use the rotated variant).</summary>
        public void Cyl(Vector3 foot, float r, float h, int seg, Color side, Color top, bool caps = true)
        {
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg;
                Vector3 p0 = foot + new Vector3(Mathf.Sin(a0) * r, 0, Mathf.Cos(a0) * r), p1 = foot + new Vector3(Mathf.Sin(a1) * r, 0, Mathf.Cos(a1) * r), up = Vector3.up * h;
                Quad(p1, p1 + up, p0 + up, p0, side);
                if (caps) Tri(foot + up, p0 + up, p1 + up, top);
            }
        }
        /// <summary>Prism along local x (wheels, pipes): centre c, radius r, width w.</summary>
        public void CylX(Vector3 c, float r, float w, int seg, Color side, Color cap)
        {
            Vector3 hx = Vector3.right * (w * .5f);
            for (int i = 0; i < seg; i++)
            {
                float a0 = (i + .5f) * Mathf.PI * 2 / seg, a1 = (i + 1.5f) * Mathf.PI * 2 / seg;
                Vector3 d0 = new(0, Mathf.Sin(a0) * r, Mathf.Cos(a0) * r), d1 = new(0, Mathf.Sin(a1) * r, Mathf.Cos(a1) * r);
                Quad(c + d0 - hx, c + d0 + hx, c + d1 + hx, c + d1 - hx, side);
                Tri(c + hx, c + d1 + hx, c + d0 + hx, cap); Tri(c - hx, c + d0 - hx, c + d1 - hx, cap);
            }
        }
        /// <summary>Ramp wedge rising toward +z: footprint w × l, height h.</summary>
        public void Wedge(Vector3 foot, float w, float l, float h, Color side, Color top)
        {
            float x = w * .5f, z = l * .5f;
            Vector3 a = foot + new Vector3(-x, 0, -z), b = foot + new Vector3(x, 0, -z), c = foot + new Vector3(x, h, z), d = foot + new Vector3(-x, h, z), e = foot + new Vector3(-x, 0, z), f = foot + new Vector3(x, 0, z);
            Quad(a, d, c, b, top);
            Quad(f, c, d, e, side);
            Tri(b, c, f, side); Tri(a, e, d, side);
        }
        /// <summary>A beam between two local points with a square section (cables, rails, poles).</summary>
        public void Beam(Vector3 a, Vector3 b, float t, Color col)
        {
            var d = b - a; float len = d.magnitude; if (len < 1e-4f) return;
            var f = d / len; var side = Vector3.Cross(f, Mathf.Abs(f.y) > .9f ? Vector3.right : Vector3.up).normalized * (t * .5f); var up = Vector3.Cross(side, f).normalized * (t * .5f);
            Vector3 A(Vector3 p, int k) => p + (k == 0 ? side + up : k == 1 ? -side + up : k == 2 ? -side - up : side - up);
            for (int k = 0; k < 4; k++) Quad(A(a, k), A(b, k), A(b, (k + 1) % 4), A(a, (k + 1) % 4), col);
        }

        public void Append(Mk m)
        {
            int b = V.Count; V.AddRange(m.V); N.AddRange(m.N); Cl.AddRange(m.Cl); U.AddRange(m.U);
            foreach (var t in m.T) T.Add(t + b);
        }

        public static System.Action<Mk, string> onBuild;   // preview harness hook
        public Mesh Build(string name = "mk")
        {
            onBuild?.Invoke(this, name);
            var m = new Mesh { name = name };
            if (V.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(V); m.SetNormals(N); m.SetColors(Cl); m.SetUVs(0, U); m.SetTriangles(T, 0);
            m.RecalculateBounds();
            return m;
        }
        public void Clear() { V.Clear(); N.Clear(); Cl.Clear(); U.Clear(); T.Clear(); }
    }

    /// <summary>Materials made at runtime.</summary>
    public static class Lib
    {
        static Material toon, toonSolid, toonCull0, xray, glow, add, unlit, water, cut;
        public static Material Toon => toon ??= Cut(Mat("NightShift/Toon", true), 0);
        /// <summary>Buildings only: dissolves where it hides the cab.</summary>
        public static Material Building => cut ??= Cut(Mat("NightShift/Toon", true), 1);
        /// <summary>Never cut away (ground, things below the car).</summary>
        public static Material Solid => toonSolid ??= Cut(Mat("NightShift/Toon", true), 0);
        public static Material TwoSided { get { if (toonCull0 == null) { toonCull0 = Mat("NightShift/Toon", true); toonCull0.SetFloat("_Cull", 0); } return toonCull0; } }
        public static Material Xray => xray ??= Cut(Mat("NightShift/Xray", true), 0);
        public static Material Unlit => unlit ??= Mat("NightShift/Unlit", true);
        public static Material Glow { get { if (glow == null) { glow = Mat("NightShift/Unlit", true); glow.SetFloat("_Emit", 4); } return glow; } }
        public static Material Additive
        {
            get
            {
                if (add != null) return add;
                add = Mat("NightShift/Unlit", false); add.SetFloat("_Src", (float)BlendMode.One); add.SetFloat("_Dst", (float)BlendMode.One); add.SetFloat("_ZW", 0);
                add.SetFloat("_Cull", 0); add.renderQueue = 3000; return add;
            }
        }
        static Material Mat(string sh, bool atlas)
        {
            var s = Shader.Find(sh); if (s == null) Debug.LogError("missing shader " + sh);
            var m = new Material(s) { enableInstancing = true };
            if (atlas) m.SetTexture("_MainTex", Atlas.Tex);
            return m;
        }
        static Material Cut(Material m, float v) { m.SetFloat("_Cut", v); return m; }
        public static Material Tinted(Color xr) { var m = Mat("NightShift/Xray", true); m.SetFloat("_Cut", 0); m.SetColor("_XCol", xr); return m; }

        public static GameObject Obj(string name, Transform parent, Mesh mesh, Material mat, bool shadows = true)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }
    }
}
