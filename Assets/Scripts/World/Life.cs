using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>Traffic on the street grid: kinematic cars that keep to the right lane, brake for you, and spin out when hit.</summary>
    public class Traffic : MonoBehaviour
    {
        public static Traffic I;
        public class Car
        {
            public Transform t; public Rigidbody rb; public int fi, fj, ti, tj; public float s, speed, want, wreckT, nearT; public bool wrecked; public int kind;
        }
        public readonly List<Car> cars = new(); Mesh[] meshes; Material mat;
        int N => City.I.N;

        public static Traffic Create() { var go = new GameObject("Traffic"); I = go.AddComponent<Traffic>(); I.BuildMeshes(); return I; }

        void BuildMeshes()
        {
            meshes = new Mesh[Cols.Length]; mat = Lib.Toon;
            for (int i = 0; i < Cols.Length; i++)
            {
                var m = new Mk(); Shape(m, i);
                meshes[i] = m.Build("traffic" + i);
            }
        }

        public static readonly string[] Cols = { "c84a5a", "4a6ac8", "e8e0d0", "3a3a48", "5aa08a", "d8a03a", "8a5ac8", "e86a3a" };
        public static void Shape(Mk m, int i)
        {
                string[] cols = Cols; var col = C.Hex(cols[i]); var top = C.Mul(col, 1.1f);
                Color glass = C.Hex("1a2a44", .3f), dark = C.Hex("1a1820"), head = C.Hex("fff2d0", 5), tail = C.Hex("ff2050", 4);
                if (i % 3 == 2)
                {   // van
                    m.Box(new Vector3(0, .35f, 0), new Vector3(2f, 1.5f, 4.8f), col, top, 0);
                    m.Box(new Vector3(0, .75f, 2.41f), new Vector3(1.7f, .5f, .03f), glass, 0);
                    m.Box(new Vector3(0, -.35f, 0), new Vector3(2.04f, .1f, 4.6f), C.Mul(col, .6f), 0);
                }
                else
                {
                    m.Box(new Vector3(0, -.1f, 0), new Vector3(1.8f, .6f, 4.2f), col, top, 0);
                    m.Box(new Vector3(0, .45f, -.3f), new Vector3(1.5f, .5f, 2.1f), glass, top, Mk.NoBottom);
                    m.Box(new Vector3(0, .71f, -.3f), new Vector3(1.4f, .04f, 1.7f), top, top, Mk.NoBottom);
                }
                for (int w = 0; w < 4; w++) m.Box(new Vector3(w % 2 == 0 ? -.88f : .88f, -.45f, w < 2 ? 1.35f : -1.35f), new Vector3(.24f, .66f, .66f), dark, 0);
                m.Box(new Vector3(-.6f, 0, 2.12f), new Vector3(.36f, .12f, .05f), head, 0); m.Box(new Vector3(.6f, 0, 2.12f), new Vector3(.36f, .12f, .05f), head, 0);
                m.Box(new Vector3(-.6f, .05f, -2.12f), new Vector3(.36f, .12f, .05f), tail, 0); m.Box(new Vector3(.6f, .05f, -2.12f), new Vector3(.36f, .12f, .05f), tail, 0);
        }

        public void Clear() { foreach (var c in cars) if (c.t != null) Destroy(c.t.gameObject); cars.Clear(); }

        public void Spawn(int n, Rng r)
        {
            Clear();
            for (int k = 0; k < n; k++)
            {
                var c = new Car { kind = r.I(0, meshes.Length) };
                var go = Lib.Obj("Traffic", transform, meshes[c.kind], mat, true); go.layer = 9;
                var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(1.9f, 1.3f, 4.4f); bc.center = new Vector3(0, .1f, 0);
                c.rb = go.AddComponent<Rigidbody>(); c.rb.isKinematic = true; c.rb.mass = 900; c.rb.interpolation = RigidbodyInterpolation.Interpolate;
                go.AddComponent<TrafficHit>().car = c;
                c.t = go.transform; Respawn(c, r);
                cars.Add(c);
            }
        }

        void Respawn(Car c, Rng r = null)
        {
            r ??= new Rng(Random.Range(0, 1 << 20));
            for (int tries = 0; tries < 20; tries++)
            {
                c.fi = r.I(0, N + 1); c.fj = r.I(0, N + 1); PickNext(c, -1, -1, r);
                if (c.ti == -1 || (c.ti == c.fi && c.tj == c.fj)) continue;
                var p = Pos(c, .5f * EdgeLen); if (Player.I != null && (p - Player.I.transform.position).magnitude < 50) continue;
                break;
            }
            c.s = Random.Range(0, EdgeLen); c.want = Random.Range(9f, 14f) * (Run.I != null ? Run.I.trafficSpeed : 1); c.speed = c.want; c.wrecked = false;
            c.rb.isKinematic = true; c.t.gameObject.SetActive(true);
            c.t.position = Pos(c, c.s); c.t.rotation = Quaternion.LookRotation(Dir(c));
        }
        static float EdgeLen => City.P;
        void PickNext(Car c, int pi, int pj, Rng r = null)
        {
            var opts = new List<(int, int)>();
            int[,] d = { { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 } };
            for (int k = 0; k < 4; k++)
            {
                int ni = c.fi + d[k, 0], nj = c.fj + d[k, 1];
                if (ni < 0 || nj < 0 || ni > N || nj > N) continue;
                if (ni == pi && nj == pj) continue;
                if (City.I.noTraffic.Contains(City.Edge(c.fi, c.fj, ni, nj))) continue;
                opts.Add((ni, nj));
            }
            if (opts.Count == 0) { c.ti = pi; c.tj = pj; return; }
            var o = opts[r != null ? r.I(0, opts.Count) : Random.Range(0, opts.Count)]; c.ti = o.Item1; c.tj = o.Item2;
        }
        static Vector3 Dir(Car c) => (City.Node(c.ti, c.tj) - City.Node(c.fi, c.fj)).normalized;
        static Vector3 Pos(Car c, float s)
        {
            var a = City.Node(c.fi, c.fj); var d = Dir(c); var side = new Vector3(d.z, 0, -d.x);
            return a + d * s + side * City.LANE + Vector3.up * .92f;
        }

        void FixedUpdate()
        {
            if (City.I == null || Player.I == null) return;
            var pp = Player.I.transform.position; float dt = Time.fixedDeltaTime;
            foreach (var c in cars)
            {
                if (c.wrecked)
                {
                    c.wreckT -= dt; if (c.wreckT <= 0 && !PixelCam.I.OnScreen(c.t.position, .2f)) Respawn(c);
                    continue;
                }
                var d = Dir(c); var here = Pos(c, c.s);
                // brake for the player (and other cars) ahead
                float want = c.want; var toP = pp - here; float ahead = Vector3.Dot(toP, d), lat = Mathf.Abs(Vector3.Dot(toP, new Vector3(d.z, 0, -d.x)));
                if (ahead > 0 && ahead < 11 && lat < 2.6f) want = Mathf.Min(want, Mathf.Max(0, (ahead - 4) * 1.6f));
                c.speed = Mathf.MoveTowards(c.speed, want, dt * (want < c.speed ? 18 : 5));
                c.s += c.speed * dt;
                if (c.s >= EdgeLen) { int pi = c.fi, pj = c.fj; c.fi = c.ti; c.fj = c.tj; PickNext(c, pi, pj); c.s -= EdgeLen; d = Dir(c); }
                var p = Pos(c, c.s);
                var q = Quaternion.LookRotation(d);
                c.rb.MovePosition(p); c.rb.MoveRotation(Quaternion.Slerp(c.t.rotation, q, 1 - Mathf.Exp(-dt * 10)));
                // near misses: you blast past within a hand's breadth
                c.nearT -= dt;
                if (c.nearT <= 0 && Player.I.Speed > 17)
                {
                    var rel = pp - p; if (rel.magnitude < 3.2f && Mathf.Abs(rel.y) < 2) { c.nearT = 2.5f; Events.NearMiss(p); }
                }
            }
        }

        public void Hit(Car c, float speed)
        {
            if (c.wrecked) return;
            c.wrecked = true; c.wreckT = 6; c.rb.isKinematic = false; c.rb.linearVelocity = Dir(c) * c.speed;
            Fx.I.Sparks(c.t.position + Vector3.up * .5f, 14, Color.white); Fx.I.Smoke(c.t.position + Vector3.up, 4);
            Events.TrafficHit(c.t.position, speed);
        }
    }

    public class TrafficHit : MonoBehaviour
    {
        public Traffic.Car car;
        void OnCollisionEnter(Collision col)
        {
            if (col.rigidbody != null && col.rigidbody.GetComponent<Player>() != null) Traffic.I.Hit(car, col.relativeVelocity.magnitude);
        }
    }

    /// <summary>A boxy pixel person (≈11 px tall). Shared by pedestrians, fares and the crew in the garage.</summary>
    public class Look
    {
        public Color skin, top, bottom, hair, hat, shoe, accent; public bool hasHat, umbrella, longHair, bag; public float h = 1;
        static readonly string[] Skins = { "f2d0b0", "d8a880", "b07850", "7a4a30", "e8c0a0", "c89068" };
        static readonly string[] Tops = { "ff4fa0", "3ad6c8", "ffd36a", "c84cff", "e8e0d0", "3a3a48", "5aa0ff", "ff7a3a", "5affb0", "8a5a3a" };
        static readonly string[] Bottoms = { "2a2a3a", "3a4a6a", "5a4a3a", "1a1a22", "6a6a7a", "4a2a4a" };
        static readonly string[] Hairs = { "1a1418", "4a2a1a", "e8d8a0", "ff6ab0", "6ae0ff", "c8c8d0", "8a3a2a" };
        public static Look Random(Rng r)
        {
            return new Look { skin = C.Hex(r.Pick(Skins)), top = C.Hex(r.Pick(Tops)), bottom = C.Hex(r.Pick(Bottoms)), hair = C.Hex(r.Pick(Hairs)), shoe = C.Hex("1a1820"), hat = C.Hex(r.Pick(Tops)),
                hasHat = r.P(.25f), longHair = r.P(.35f), umbrella = r.P(.12f), bag = r.P(.3f), h = r.R(.92f, 1.08f), accent = C.Hex(r.Pick(Tops), 3) };
        }
        public static Look Of(string skin, string top, string bottom, string hair, bool longHair = false, bool hat = false, string hatCol = "1a1820", float h = 1)
            => new Look { skin = C.Hex(skin), top = C.Hex(top), bottom = C.Hex(bottom), hair = C.Hex(hair), shoe = C.Hex("1a1820"), longHair = longHair, hasHat = hat, hat = C.Hex(hatCol), h = h, accent = C.Hex(top, 3) };

        /// <summary>Appends the person at p facing yaw. phase drives the walk; wave lifts an arm; jump lifts the body.</summary>
        public void Draw(Mk m, Vector3 p, float yaw, float phase, float wave = 0, float jump = 0)
        {
            m.At(p + Vector3.up * jump, yaw); float s = h;
            float sw = Mathf.Sin(phase) * .22f;
            m.Box(new Vector3(-.13f, .38f * s, sw), new Vector3(.2f, .76f * s, .24f), bottom, Mk.NoBottom);   // legs
            m.Box(new Vector3(.13f, .38f * s, -sw), new Vector3(.2f, .76f * s, .24f), bottom, Mk.NoBottom);
            m.Box(new Vector3(-.13f, .05f, sw + .05f), new Vector3(.2f, .1f, .32f), shoe, 0); m.Box(new Vector3(.13f, .05f, -sw + .05f), new Vector3(.2f, .1f, .32f), shoe, 0);
            m.Box(new Vector3(0, 1.08f * s, 0), new Vector3(.52f, .66f * s, .32f), top, C.Mul(top, 1.1f), 0);   // torso
            m.Box(new Vector3(-.34f, 1.05f * s, -sw), new Vector3(.15f, .6f * s, .18f), top, 0);                // arms
            if (wave > 0) m.Box(new Vector3(.36f, 1.5f * s, 0), new Vector3(.15f, .62f * s, .18f), top, 0);
            else m.Box(new Vector3(.34f, 1.05f * s, sw), new Vector3(.15f, .6f * s, .18f), top, 0);
            if (wave > 0) m.Box(new Vector3(.36f, 1.86f * s, 0), new Vector3(.17f, .17f, .17f), skin, 0);
            m.Box(new Vector3(0, 1.58f * s, 0), new Vector3(.38f, .38f, .36f), skin, 0);                        // head
            m.Box(new Vector3(0, 1.8f * s, -.02f), new Vector3(.42f, .12f, .4f), hair, 0);                      // hair top
            m.Box(new Vector3(0, 1.62f * s, -.17f), new Vector3(.42f, .3f, .08f), hair, 0);                     // back of head
            if (longHair) m.Box(new Vector3(0, 1.32f * s, -.2f), new Vector3(.4f, .4f, .08f), hair, 0);
            if (hasHat) { m.Box(new Vector3(0, 1.9f * s, 0), new Vector3(.44f, .14f, .44f), hat, 0); m.Box(new Vector3(0, 1.85f * s, .26f), new Vector3(.36f, .04f, .2f), hat, 0); }
            if (bag) m.Box(new Vector3(.3f, .95f * s, .1f), new Vector3(.12f, .4f, .34f), C.Mul(bottom, 1.4f), 0);
            if (umbrella) { m.Box(new Vector3(-.36f, 1.9f * s, 0), new Vector3(.04f, .9f, .04f), shoe, 0); m.Box(new Vector3(-.36f, 2.4f * s, 0), new Vector3(1.3f, .12f, 1.3f), accent, C.Mul(accent, 1.1f), 0); }
            m.At(Vector3.zero);
        }
    }

    /// <summary>Pedestrians on the sidewalks (one dynamic mesh). They leap out of your way — nobody gets hurt on this shift.</summary>
    public class Peds : MonoBehaviour
    {
        public static Peds I;
        public class Ped { public Vector3 p, a, b; public int leg; public float t, speed, phase, flee, jumpV, jumpY, wave, yaw; public Look look; public bool fixedSpot, hidden; public Vector3 fleeDir; }
        public readonly List<Ped> peds = new(); Mesh mesh; readonly Mk mk = new();

        public static Peds Create()
        {
            var go = new GameObject("Peds"); I = go.AddComponent<Peds>(); I.mesh = new Mesh(); I.mesh.MarkDynamic();
            Lib.Obj("PedMesh", go.transform, I.mesh, Lib.Toon, true); return I;
        }
        public void Clear() { peds.Clear(); }
        public void Spawn(int n, Rng r)
        {
            peds.Clear(); var loops = City.I.pedLoops; if (loops.Count < 2) return;
            for (int k = 0; k < n; k++)
            {
                int L = r.I(0, loops.Count / 2) * 2; var a = loops[L]; var b = loops[L + 1];
                var ped = new Ped { a = a, b = b, leg = r.I(0, 4), t = r.F, speed = r.R(1.1f, 1.7f), look = Look.Random(r), phase = r.R(0, 6) };
                ped.p = Corner(ped, ped.leg); peds.Add(ped);
            }
        }
        public Ped Stand(Vector3 p, Look look, float yaw)
        {
            var ped = new Ped { p = p, a = p, b = p, look = look, fixedSpot = true, yaw = yaw }; peds.Add(ped); return ped;
        }
        public void Remove(Ped p) => peds.Remove(p);

        static Vector3 Corner(Ped p, int leg)
        {
            leg &= 3;
            return leg switch { 0 => new Vector3(p.a.x, p.a.y, p.a.z), 1 => new Vector3(p.b.x, p.a.y, p.a.z), 2 => new Vector3(p.b.x, p.a.y, p.b.z), _ => new Vector3(p.a.x, p.a.y, p.b.z) };
        }

        void Update()
        {
            if (Player.I == null) return;
            float dt = Time.deltaTime; var pp = Player.I.transform.position; var pv = Player.I.Vel; float ps = pv.magnitude;
            var f = PixelCam.I.focus; mk.Clear();
            foreach (var p in peds)
            {
                if (!p.fixedSpot)
                {
                    var to = p.p - pp; to.y = 0;
                    // danger: a fast car coming toward you
                    if (p.flee <= 0 && ps > 6 && to.magnitude < 7 && Vector3.Dot(pv.normalized, -to.normalized) < -.2f)
                    {
                        p.flee = .9f; p.jumpV = 4.5f; var side = Vector3.Cross(Vector3.up, pv.normalized); p.fleeDir = (Vector3.Dot(side, to) > 0 ? side : -side) * 6;
                        if (Random.value < .5f) Events.Dodge(p.p);
                    }
                    if (p.flee > 0)
                    {
                        p.flee -= dt; p.p += p.fleeDir * dt; p.jumpV -= 14 * dt; p.jumpY = Mathf.Max(0, p.jumpY + p.jumpV * dt);
                        p.yaw = Mathf.Atan2(p.fleeDir.x, p.fleeDir.z) * Mathf.Rad2Deg;
                        if (p.flee <= 0) { p.jumpY = 0; p.leg = Nearest(p); }
                    }
                    else
                    {
                        var tgt = Corner(p, p.leg + 1); var d = tgt - p.p; d.y = 0;
                        if (d.magnitude < .2f) p.leg = (p.leg + 1) & 3;
                        else { p.p += d.normalized * (p.speed * dt); p.yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; p.phase += dt * p.speed * 6; }
                        p.p.y = City.SW;
                    }
                }
                else p.phase += dt * 2;
                if (p.hidden) continue;
                var off = p.p - f; if (Mathf.Abs(off.x) > 60 || Mathf.Abs(off.z) > 60) continue;
                float wave = p.fixedSpot ? (Mathf.Sin(Time.time * 6) > 0 ? 1 : 0) * p.wave : 0;
                p.look.Draw(mk, p.p, p.yaw, p.fixedSpot ? 0 : p.phase, wave, p.jumpY);
            }
            mesh.Clear(); if (mk.V.Count == 0) return;
            if (mk.V.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(mk.V); mesh.SetNormals(mk.N); mesh.SetColors(mk.Cl); mesh.SetUVs(0, mk.U); mesh.SetTriangles(mk.T, 0);
            mesh.bounds = new Bounds(f, Vector3.one * 300);
        }
        static int Nearest(Ped p)
        {
            int best = 0; float bd = 1e9f; for (int k = 0; k < 4; k++) { float d = (Corner(p, k) - p.p).sqrMagnitude; if (d < bd) { bd = d; best = k; } }
            return best;
        }
    }
}
