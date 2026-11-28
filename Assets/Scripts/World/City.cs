using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>A district's look and layout rules.</summary>
    public class Theme
    {
        public string key, name, tag, blurb;
        public string[] walls, roofs; public string street = "2a2634", walk = "6a5e72", curb = "8a7e90", plaza = "7a6a7a", grass = "3a6a4a";
        public int minF = 3, maxF = 8, style = 0;     // facade style: 0 flats, 1 old, 2 glass
        public float tower = .7f, plazaP = .1f, marketP = 0, parkP = .08f, lotP = .08f, lanterns, vines, blossom, signs = 1, ramps = .12f, boarded;
        public string lampCol = "ffc890", mood; public bool wild, overpass = false;
        public float heat = 1, fares = 1;

        public static readonly Theme[] All =
        {
            new Theme { key = "market", name = "LANTERN MARKET", tag = "Lanterns, stalls, blossom. Lots of fares.", walls = new[] { "e8b4a0", "d49a8a", "c8a0c0", "e0c8a8", "b890b0", "f0d0b8" }, roofs = new[] { "5a4258", "6a4a50", "4a3a52" },
                minF = 2, maxF = 6, tower = .55f, plazaP = .08f, marketP = .22f, parkP = .06f, lotP = .04f, lanterns = 1, vines = .8f, blossom = .8f, street = "302838", walk = "9a8290", curb = "b0a0a8", plaza = "a08a90", fares = 1.3f },
            new Theme { key = "strip", name = "NEON STRIP", tag = "Towers, billboards, big money, more heat.", walls = new[] { "6a6a8a", "5a5a7a", "8a7aa0", "7a6a8a", "9a8ab0", "5a6a8a" }, roofs = new[] { "3a3448", "2e2a3a" },
                minF = 6, maxF = 16, tower = .82f, plazaP = .1f, parkP = .02f, lotP = .06f, signs = 1.8f, vines = .6f, blossom = .3f, street = "24202e", walk = "5a5266", lampCol = "c8a0ff", heat = 1.25f },
            new Theme { key = "old", name = "OLD TOWN", tag = "Overgrown and crumbling. Rubble ramps everywhere.", walls = new[] { "c8b898", "a89880", "b8a8a0", "98a090", "c0a890" }, roofs = new[] { "5a4a3a", "4a4a3a", "6a5040" },
                minF = 2, maxF = 5, style = 1, tower = .5f, plazaP = .06f, parkP = .2f, lotP = .1f, vines = 1, blossom = .5f, ramps = .3f, boarded = .3f, street = "2e2a2a", walk = "6a6258", grass = "3a6a3a", signs = .6f, heat = .8f },
            new Theme { key = "docks", name = "THE DOCKS", tag = "Containers, cranes, long jumps. Sodium light.", walls = new[] { "7a8a9a", "8a7a6a", "6a7a7a", "9a8a7a", "5a6a7a" }, roofs = new[] { "3a3a40", "4a4440" },
                minF = 2, maxF = 4, tower = .5f, plazaP = .02f, parkP = 0, lotP = .4f, ramps = .35f, street = "2a2a30", walk = "5a5a60", lampCol = "ffa040", signs = .5f, vines = .6f },
            new Theme { key = "dust", name = "THE DUST", tag = "Empty highways, mesas, a lonely gas station. Long fares, big air.", walls = new[] { "c8b098", "b8a088", "d8c0a0" }, roofs = new[] { "6a4a3a" },
                minF = 1, maxF = 2, wild = true, overpass = false, ramps = .25f, street = "4a3a34", walk = "a89880", curb = "988870", plaza = "b8a890", grass = "8a8a4a", lampCol = "ffb070", signs = .6f, vines = 0, blossom = 0, heat = .7f, fares = .9f, mood = "dust" },
            new Theme { key = "corp", name = "CORP HEIGHTS", tag = "Glass towers and fountains. Drones everywhere.", walls = new[] { "a8b8c8", "98a8c0", "b8c0d0", "8898b0" }, roofs = new[] { "3a4050", "4a5060" },
                minF = 8, maxF = 18, style = 2, tower = .78f, plazaP = .2f, parkP = .06f, lotP = .02f, signs = .8f, blossom = .4f, vines = .5f, street = "262a36", walk = "8a8ea0", plaza = "9a9eb0", lampCol = "a0e0ff", heat = 1.5f },
        };
        public static Theme Get(string k) { foreach (var t in All) if (t.key == k) return t; return All[0]; }
    }

    /// <summary>A destructible prop: built into its block's prop mesh; smashing it rebuilds that mesh without it.</summary>
    public class Prop
    {
        public Vector3 p; public float r; public Action<Mk> build; public bool alive = true, smash = true; public Color a, b; public float drag = .9f; public string kind = "prop"; public int block;
    }

    /// <summary>
    /// Builds a district: a grid of streets and blocks filled with buildings, plazas, markets, parks and lots, dressed with
    /// shops, neon, billboards, rooftops, vines, lanterns, trees, lamps and street clutter. Exposes the street graph for
    /// traffic, sidewalks for pedestrians and curb spots for jobs.
    /// </summary>
    public class City : MonoBehaviour
    {
        public static City I;
        public const float ROAD = 22, BLK = 30, P = ROAD + BLK, WALK = 3.2f, SW = .05f, LANE = 5.5f;   // wide boulevards; kerbs are flush so nothing trips the cab
        public int N = 7; public Theme th; public Rng r; public Transform root, cols;
        public readonly List<Vector3> curbs = new(); public readonly List<Vector3> curbOut = new();
        public readonly List<Prop> props = new(); public readonly List<Vector3> pedLoops = new();
        public readonly List<Vector3> rampSpots = new();
        readonly Dictionary<int, GameObject> propObj = new(); readonly Dictionary<int, List<Prop>> byBlock = new();
        public float Size => N * P;
        public Vector3 Mid => new(Size * .5f, 0, Size * .5f);
        public bool[,] blocked;
        public readonly HashSet<long> noTraffic = new(); public int deckI = -1, deckJ = -1;
        public static long Edge(int a, int b, int c, int d) { if (a * 100 + b > c * 100 + d) { (a, c) = (c, a); (b, d) = (d, b); } return ((long)a << 48) | ((long)b << 32) | ((long)c << 16) | (long)d; }   // blocks you cannot enter (buildings) — for job spot sanity

        public static City Create() { var go = new GameObject("City"); I = go.AddComponent<City>(); return I; }

        public void Clear()
        {
            if (root != null) Destroy(root.gameObject);
            noTraffic.Clear(); curbs.Clear(); curbOut.Clear(); props.Clear(); pedLoops.Clear(); rampSpots.Clear(); propObj.Clear(); byBlock.Clear();
            LightPool.I?.Clear();
            root = new GameObject("District").transform; root.SetParent(transform, false);
            cols = new GameObject("Colliders").transform; cols.SetParent(root, false);
        }

        // ------------------------------------------------------------------------------------------- helpers
        Color W(string h, float e = 0) => C.Hex(h, e);
        Color Wall() => C.Hex(r.Pick(th.walls));
        public static Color Neon(Rng r) { string[] n = { "ff4fa0", "3ad6ff", "ffd36a", "c84cff", "5affb0", "ff6a3a", "ff8ad0" }; return C.Hex(r.Pick(n)); }
        public void Box(Vector3 c, Vector3 s, float yaw = 0)
        {
            var go = new GameObject("col"); go.transform.SetParent(cols, false); go.transform.position = c; go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var b = go.AddComponent<BoxCollider>(); b.size = s;
        }
        public void Light(Vector3 p, Color c, float range, float i = 1) => LightPool.I.Add(p, c, range, i);
        public static Vector3 Node(int i, int j) => new(i * P, 0, j * P);

        /// <summary>For hand-made arenas (the Spire): sets up the builders without the street grid.</summary>
        public void Custom(Theme t, int seed) { th = t; r = new Rng(seed); Clear(); blocked = new bool[N, N]; }
        public void Tower(Mk m, float x0, float z0, float x1, float z1, int floors) => Building(m, new Lot { x0 = x0, z0 = z0, x1 = x1, z1 = z1 }, floors);
        public Rng R => r;

        // ------------------------------------------------------------------------------------------- build
        public void Build(Theme theme, int seed)
        {
            th = theme; r = new Rng(seed); Clear();
            blocked = new bool[N, N];
            BuildGround();
            for (int bi = 0; bi < N; bi++) for (int bj = 0; bj < N; bj++) Block(bi, bj);
            Streets();
            if (th.overpass) Overpasses();
            Perimeter();
            for (int k = 0; k < N * N; k++) RebuildProps(k);
        }

        void BuildGround()
        {
            // asphalt everywhere (one mesh per column strip), sidewalks and block floors per block, markings
            var m = new Mk(); Color asphalt = C.Mul(W(th.street), 1.35f), asphalt2 = C.Mul(W(th.street), 1.5f), line = W("e8d8a0"), white = W("d8d4e0");
            float ext = 50, S = Size;
            // asphalt in 4 m textured tiles (variants hashed by position)
            for (float x = -P * .5f - ROAD; x < S + P * .5f; x += 4) for (float z = -P * .5f - ROAD; z < S + P * .5f; z += 4)
            {
                float fx = Mathf.Repeat(x + ROAD * .5f, P), fz = Mathf.Repeat(z + ROAD * .5f, P);
                bool inside = fx >= ROAD && fx + 4 <= P && fz >= ROAD && fz + 4 <= P && x > 0 && z > 0 && x < S && z < S;
                if (inside) continue;   // hidden under a block
                int h = Rng.Hash((int)x, (int)z) & 15; var tile = Atlas.Asphalt(h < 9 ? 0 : h < 12 ? 1 : h < 14 ? 2 : 3);
                m.QuadUV(new Vector3(x, 0, z), new Vector3(x, 0, z + 4), new Vector3(x + 4, 0, z + 4), new Vector3(x + 4, 0, z), h % 5 == 0 ? asphalt2 : asphalt, tile, false);
            }
            // lane markings: dashed centre lines and crossings
            for (int a = 0; a <= N; a++) for (int b = 0; b < N; b++)
            {
                for (int horiz = 0; horiz < 2; horiz++)
                {
                    Vector3 s = horiz == 0 ? Node(a, b) : Node(b, a), e = horiz == 0 ? Node(a, b + 1) : Node(b + 1, a);
                    var d = (e - s).normalized; var side = new Vector3(d.z, 0, -d.x);
                    for (float t = ROAD * .5f + 3; t < P - ROAD * .5f - 3; t += 4)
                    {
                        var p = s + d * t + Vector3.up * .02f;
                        m.Quad(p - side * .09f, p + d * 2 - side * .09f, p + d * 2 + side * .09f, p + side * .09f, line, false);
                    }
                    // zebra crossings at both ends
                    foreach (var endT in new[] { ROAD * .5f + .4f, P - ROAD * .5f - 2.4f })
                        for (float o = -ROAD * .5f + 1; o < ROAD * .5f - .5f; o += 1.1f)
                        {
                            var p = s + d * endT + side * o + Vector3.up * .02f;
                            m.Quad(p - side * .3f, p + d * 2 - side * .3f, p + d * 2 + side * .3f, p + side * .3f, white, false);
                        }
                }
            }
            // outer apron beyond the perimeter
            m.Quad(new Vector3(-ext - ROAD, -.01f, -ext - ROAD), new Vector3(-ext - ROAD, -.01f, S + ext), new Vector3(S + ext, -.01f, S + ext), new Vector3(S + ext, -.01f, -ext - ROAD), C.Mul(asphalt, .7f), false);
            Lib.Obj("Ground", root, m.Build("ground"), Lib.Solid, false);
            var g = new GameObject("GroundCol"); g.transform.SetParent(cols, false); var bc = g.AddComponent<BoxCollider>(); bc.center = new Vector3(S * .5f, -.5f, S * .5f); bc.size = new Vector3(S + 400, 1, S + 400);
        }

        // ------------------------------------------------------------------------------------------- blocks
        struct Lot { public float x0, z0, x1, z1; }
        void Block(int bi, int bj)
        {
            float x0 = bi * P + ROAD * .5f, z0 = bj * P + ROAD * .5f, x1 = x0 + BLK, z1 = z0 + BLK;
            var m = new Mk(); int id = bi * N + bj;
            // sidewalk ring with curb faces
            Color walk = W(th.walk), curb = W(th.curb), walk2 = C.Mul(W(th.walk), .92f);
            m.Box(new Vector3((x0 + x1) * .5f, SW * .5f, (z0 + z1) * .5f), new Vector3(BLK, SW, BLK), curb, walk, Mk.NoBottom);
            // paving: 2 m textured tiles around the rim
            for (float x = x0; x < x1 - .1f; x += 2) for (float z = z0; z < z1 - .1f; z += 2)
            {
                if (x >= x0 + WALK - .1f && x < x1 - WALK - .1f && z >= z0 + WALK - .1f && z < z1 - WALK - .1f) continue;
                int h = Rng.Hash((int)x, (int)z, 3) & 7;
                m.QuadUV(new Vector3(x, SW + .005f, z), new Vector3(x, SW + .005f, z + 2), new Vector3(x + 2, SW + .005f, z + 2), new Vector3(x + 2, SW + .005f, z), h == 0 ? walk2 : walk, Atlas.Paving(h), false);
            }

            // pedestrian loop around the sidewalk
            pedLoops.Add(new Vector3(x0 + 1.4f, SW, z0 + 1.4f)); pedLoops.Add(new Vector3(x1 - 1.4f, SW, z1 - 1.4f));
            // job curbs (one per side)
            AddCurb(new Vector3((x0 + x1) * .5f + r.R(-8, 8), SW, z0 + 1.2f), Vector3.back);
            AddCurb(new Vector3((x0 + x1) * .5f + r.R(-8, 8), SW, z1 - 1.2f), Vector3.forward);
            AddCurb(new Vector3(x0 + 1.2f, SW, (z0 + z1) * .5f + r.R(-8, 8)), Vector3.left);
            AddCurb(new Vector3(x1 - 1.2f, SW, (z0 + z1) * .5f + r.R(-8, 8)), Vector3.right);

            float roll = r.F; float ix0 = x0 + WALK, iz0 = z0 + WALK, ix1 = x1 - WALK, iz1 = z1 - WALK;
            bool edge = bi == 0 || bj == 0 || bi == N - 1 || bj == N - 1;
            if (th.wild) Wild(m, id, bi, bj, ix0, iz0, ix1, iz1);
            else if (roll < th.plazaP) Plaza(m, id, ix0, iz0, ix1, iz1);
            else if ((roll -= th.plazaP) < th.marketP) Market(m, id, ix0, iz0, ix1, iz1);
            else if ((roll -= th.marketP) < th.parkP) Park(m, id, ix0, iz0, ix1, iz1);
            else if ((roll -= th.parkP) < th.lotP) ParkingLot(m, id, ix0, iz0, ix1, iz1);
            else
            {
                blocked[bi, bj] = true;
                // split into lots
                var lots = new List<Lot>();
                int split = r.F < th.tower ? r.I(1, 4) : 4;
                float mx = (ix0 + ix1) * .5f + r.R(-3, 3), mz = (iz0 + iz1) * .5f + r.R(-3, 3);
                if (split == 1) lots.Add(new Lot { x0 = ix0, z0 = iz0, x1 = ix1, z1 = iz1 });
                else if (split == 2) { lots.Add(new Lot { x0 = ix0, z0 = iz0, x1 = mx - .4f, z1 = iz1 }); lots.Add(new Lot { x0 = mx + .4f, z0 = iz0, x1 = ix1, z1 = iz1 }); }
                else if (split == 3) { lots.Add(new Lot { x0 = ix0, z0 = iz0, x1 = mx - .4f, z1 = iz1 }); lots.Add(new Lot { x0 = mx + .4f, z0 = iz0, x1 = ix1, z1 = mz - .4f }); lots.Add(new Lot { x0 = mx + .4f, z0 = mz + .4f, x1 = ix1, z1 = iz1 }); }
                else { lots.Add(new Lot { x0 = ix0, z0 = iz0, x1 = mx - .4f, z1 = mz - .4f }); lots.Add(new Lot { x0 = mx + .4f, z0 = iz0, x1 = ix1, z1 = mz - .4f }); lots.Add(new Lot { x0 = ix0, z0 = mz + .4f, x1 = mx - .4f, z1 = iz1 }); lots.Add(new Lot { x0 = mx + .4f, z0 = mz + .4f, x1 = ix1, z1 = iz1 }); }
                foreach (var l in lots)
                {
                    int f = r.I(th.minF, th.maxF + 1); if (split == 1) f += 2; if (edge) f = Mathf.Max(f, th.minF + 1);
                    Building(m, l, f);
                }
            }
            Lib.Obj("Block" + id, root, m.Build("block"), Lib.Building, true);
        }

        void AddCurb(Vector3 p, Vector3 outward) { curbs.Add(p); curbOut.Add(outward); }

        // ------------------------------------------------------------------------------------------- buildings
        void Building(Mk m, Lot l, int floors)
        {
            const float FH = 10f / 3f;
            float w = l.x1 - l.x0, d = l.z1 - l.z0; var c = new Vector3((l.x0 + l.x1) * .5f, SW, (l.z0 + l.z1) * .5f);
            Color wall = Wall(), roof = W(r.Pick(th.roofs)), trim = C.Mul(wall, .72f);
            int style = th.style; if (style == 2 && r.P(.25f)) style = 0;
            float h = floors * FH;
            Box(c + Vector3.up * (h * .5f), new Vector3(w, h, d));
            // tiers: tall towers step back once
            int tier1 = floors > 9 && r.P(.7f) ? Mathf.RoundToInt(floors * r.R(.55f, .75f)) : floors;
            Facades(m, c, w, d, 0, tier1, wall, style, true);
            float roofY = SW + tier1 * FH;
            Roof(m, c, w, d, roofY, roof, wall, tier1 == floors);
            if (tier1 < floors)
            {
                float w2 = w * r.R(.55f, .75f), d2 = d * r.R(.55f, .75f);
                var c2 = c + new Vector3(r.R(-(w - w2) * .4f, (w - w2) * .4f), 0, r.R(-(d - d2) * .4f, (d - d2) * .4f));
                Facades(m, c2, w2, d2, tier1, floors, C.Mul(wall, 1.05f), style, false);
                Roof(m, c2, w2, d2, SW + floors * FH, roof, wall, true);
            }
            // vines hanging from the parapet
            if (r.P(th.vines)) Vines(m, c, w, d, roofY);
            // fire escape on a side
            if (style != 2 && floors >= 3 && r.P(.4f)) FireEscape(m, c + new Vector3(-w * .5f - .02f, 0, r.R(-d * .25f, d * .25f)), Mathf.Min(floors, 7), 90);
        }

        static readonly int[] lit = { 1, 2, 3, 5, 7 }, dark = { 0, 4, 6, 9 };
        void Facades(Mk m, Vector3 c, float w, float d, int f0, int f1, Color wall, int style, bool ground)
        {
            const float FH = 10f / 3f;
            float litP = Run.I != null ? Run.I.LitWindows : .45f;
            // only the two faces the fixed camera can ever see (−z and −x); the others would be back-faces
            for (int side = 0; side < 2; side++)
            {
                float yaw = side * 90; float len = side % 2 == 0 ? w : d, off = side % 2 == 0 ? d * .5f : w * .5f;
                m.At(c, yaw); // local: face is at z = -off, running along x
                int bays = Mathf.Max(1, Mathf.RoundToInt(len / 4)); float bw = len / bays;
                for (int f = f0; f < f1; f++)
                {
                    float y0 = SW + f * FH, y1 = y0 + FH;
                    for (int b = 0; b < bays; b++)
                    {
                        float xa = -len * .5f + b * bw, xb = xa + bw;
                        RectInt rect;
                        if (f == 0 && ground && style != 2) rect = Atlas.Shop(r.I(0, Atlas.ShopVariants));
                        else
                        {
                            int v = r.P(litP) ? lit[r.I(0, lit.Length)] : dark[r.I(0, dark.Length)];
                            if (r.P(th.boarded) && style == 1) v = 8;
                            rect = Atlas.Facade(style, v);
                        }
                        var tint = (f == 0 && ground) ? Color.white : wall; tint.a = 1;
                        if (f == 0 && ground && style != 2)
                        {
                            float y2 = y0 + 2.7f;
                            m.QuadUV(new Vector3(xa, y0, -off), new Vector3(xa, y2, -off), new Vector3(xb, y2, -off), new Vector3(xb, y0, -off), C.Hex("ffffff"), rect);
                            var band = Atlas.Facade(style, 0); band = new RectInt(band.x, band.y + band.height - 4, band.width, 4);
                            m.QuadUV(new Vector3(xa, y2, -off), new Vector3(xa, y1, -off), new Vector3(xb, y1, -off), new Vector3(xb, y2, -off), wall, band);
                        }
                        else m.QuadUV(new Vector3(xa, y0, -off), new Vector3(xa, y1, -off), new Vector3(xb, y1, -off), new Vector3(xb, y0, -off), tint, rect);
                    }
                }
                // ground-floor dressing on street faces: awnings, hanging signs
                if (ground && style != 2)
                    for (int b = 0; b < bays; b++)
                    {
                        float xm = -len * .5f + (b + .5f) * bw;
                        if (r.P(.45f)) Awning(m, xm, bw * .86f, -off, SW + 2.75f);
                        if (r.P(.32f * th.signs)) HangSign(m, xm + bw * .45f, -off, SW + r.R(4.5f, 7f));
                    }
                // vertical neon signs climbing the facade
                int floorsHere = f1 - f0;
                if (floorsHere >= 3 && r.P(.55f * th.signs))
                {
                    float xs = -len * .5f + r.R(1, len - 1); VSignOn(m, xs, -off, SW + (f0 + 1.2f) * FH, Mathf.Min(floorsHere - 1, r.I(2, 5)) * FH * .9f);
                }
                if (floorsHere >= 8 && r.P(.45f * th.signs)) Billboard(m, r.R(-len * .15f, len * .15f), -off - .3f, SW + (f0 + r.I(3, floorsHere - 4)) * FH, Mathf.Min(len * .9f, 18));   // giant animated ads
                else if (floorsHere >= 4 && r.P(.25f * th.signs)) Billboard(m, r.R(-len * .25f, len * .25f), -off - .3f, SW + (f0 + r.I(2, floorsHere - 1)) * FH, Mathf.Min(len * .8f, 10));
                // AC units and pipes
                for (int k = 0; k < floorsHere / 2; k++) if (r.P(.5f)) { var p = new Vector3(-len * .5f + r.R(1, len - 1), SW + (f0 + r.I(1, Mathf.Max(2, floorsHere))) * FH - 1, -off - .35f); m.Box(p, new Vector3(.9f, .6f, .6f), W("b0b0c0"), W("d0d0e0"), 0); m.Box(p + new Vector3(0, 0, -.31f), new Vector3(.5f, .4f, .02f), W("4a4a58"), 0); }
                if (r.P(.35f)) { float xp = -len * .5f + r.R(.5f, len - .5f); m.Box(new Vector3(xp, SW + (f0 + f1) * FH * .5f, -off - .15f), new Vector3(.22f, (f1 - f0) * FH, .22f), W("6a6a78"), Mk.NoBottom | Mk.NoTop); }
            }
            m.At(Vector3.zero);
        }

        void Awning(Mk m, float xm, float w, float z, float y)
        {
            Color a = Neon(r), b = W("f4ece0"); a.a = 1;
            int stripes = Mathf.Max(3, Mathf.RoundToInt(w / .6f)); float sw = w / stripes;
            for (int i = 0; i < stripes; i++)
            {
                float xa = xm - w * .5f + i * sw;
                var col = i % 2 == 0 ? C.Mul(a, .85f) : b;
                m.Quad(new Vector3(xa, y - .8f, z - 1.4f), new Vector3(xa, y, z), new Vector3(xa + sw, y, z), new Vector3(xa + sw, y - .8f, z - 1.4f), col);
                m.Quad(new Vector3(xa + sw, y - .8f, z - 1.4f), new Vector3(xa + sw, y - 1.05f, z - 1.4f), new Vector3(xa, y - 1.05f, z - 1.4f), new Vector3(xa, y - .8f, z - 1.4f), col);   // valance
            }
            // warm spill under the awning
            Light(m.P(new Vector3(xm, y - 1.3f, z - 1.5f)), C.Hex("ffb070"), 5, .7f);
        }

        void HangSign(Mk m, float x, float z, float y)
        {
            var col = Neon(r); var v = r.I(0, 16);
            m.Box(new Vector3(x, y + .55f, z - .5f), new Vector3(.08f, .08f, 1), W("3a3a48"), 0);
            var rr = Atlas.HSign(v); float w = 2.6f, h = .65f;
            var g = C.Glow(col, 0);
            m.QuadUV(new Vector3(x - .06f, y - h * .5f, z - .4f - w), new Vector3(x - .06f, y + h * .5f, z - .4f - w), new Vector3(x - .06f, y + h * .5f, z - .4f), new Vector3(x - .06f, y - h * .5f, z - .4f), g, rr);
            m.QuadUV(new Vector3(x + .06f, y - h * .5f, z - .4f), new Vector3(x + .06f, y + h * .5f, z - .4f), new Vector3(x + .06f, y + h * .5f, z - .4f - w), new Vector3(x + .06f, y - h * .5f, z - .4f - w), g, rr);
            Light(m.P(new Vector3(x, y, z - 1.6f)), col, 6, .9f);
        }

        void VSignOn(Mk m, float x, float z, float y, float h)
        {
            var col = Neon(r); var rr = Atlas.VSign(r.I(0, Atlas.VSignVariants)); float w = Mathf.Max(.9f, h / 5f);
            m.Box(new Vector3(x, y + h * .5f, z - .5f), new Vector3(.12f, h, 1f), W("2a2236"), 0);
            m.QuadUV(new Vector3(x - .07f, y, z - 1.0f - w * .0f), new Vector3(x - .07f, y + h, z - 1f), new Vector3(x - .07f, y + h, z - 1f + w), new Vector3(x - .07f, y, z - 1f + w), C.Glow(col, 0), rr);
            // sign face toward the street (−z), the bright one
            m.QuadUV(new Vector3(x - w * .5f, y, z - 1.02f), new Vector3(x - w * .5f, y + h, z - 1.02f), new Vector3(x + w * .5f, y + h, z - 1.02f), new Vector3(x + w * .5f, y, z - 1.02f), C.Glow(col, 0), rr);
            m.Box(new Vector3(x, y + h * .5f, z - .99f), new Vector3(w + .1f, h + .1f, .04f), W("1a1424"), 0);
            Light(m.P(new Vector3(x, y + h * .5f, z - 2.5f)), col, 9, 1.1f);
        }

        void Billboard(Mk m, float x, float z, float y, float w)
        {
            float h = w * .5f; var rr = Atlas.Bill(r.I(0, Atlas.BillVariants));
            m.Box(new Vector3(x, y + h * .5f, z + .15f), new Vector3(w + .3f, h + .3f, .2f), W("2a2236"), 0);
            m.QuadUV(new Vector3(x - w * .5f, y, z - .01f), new Vector3(x - w * .5f, y + h, z - .01f), new Vector3(x + w * .5f, y + h, z - .01f), new Vector3(x + w * .5f, y, z - .01f), C.Hex("ffffff"), rr);
            Light(m.P(new Vector3(x, y + h * .5f, z - 4)), C.Hex("c0a0ff"), w * 1.1f, .9f);
        }

        void Roof(Mk m, Vector3 c, float w, float d, float y, Color roof, Color wall, bool top)
        {
            m.At(Vector3.zero);
            m.Quad(new Vector3(c.x - w * .5f, y, c.z - d * .5f), new Vector3(c.x - w * .5f, y, c.z + d * .5f), new Vector3(c.x + w * .5f, y, c.z + d * .5f), new Vector3(c.x + w * .5f, y, c.z - d * .5f), roof, false);
            // parapet
            var pc = C.Mul(wall, .8f); float t = .3f, ph = .7f;
            m.Box(new Vector3(c.x, y + ph * .5f, c.z - d * .5f + t * .5f), new Vector3(w, ph, t), pc, C.Mul(wall, 1.05f), Mk.NoBottom);
            m.Box(new Vector3(c.x, y + ph * .5f, c.z + d * .5f - t * .5f), new Vector3(w, ph, t), pc, C.Mul(wall, 1.05f), Mk.NoBottom);
            m.Box(new Vector3(c.x - w * .5f + t * .5f, y + ph * .5f, c.z), new Vector3(t, ph, d - 2 * t), pc, C.Mul(wall, 1.05f), Mk.NoBottom);
            m.Box(new Vector3(c.x + w * .5f - t * .5f, y + ph * .5f, c.z), new Vector3(t, ph, d - 2 * t), pc, C.Mul(wall, 1.05f), Mk.NoBottom);
            if (!top) return;
            // rooftop life
            int n = Mathf.RoundToInt(w * d / 40f);
            for (int i = 0; i < n; i++)
            {
                var p = new Vector3(c.x + r.R(-w * .5f + 1.5f, w * .5f - 1.5f), y, c.z + r.R(-d * .5f + 1.5f, d * .5f - 1.5f));
                float k = r.F;
                if (k < .25f) { m.Block(p, new Vector3(1.6f, 1, 1.2f), W("a8a8b8"), W("c8c8d8")); m.Cyl(p + new Vector3(0, 1, 0), .4f, .12f, 6, W("5a5a68"), W("3a3a48")); }   // AC unit + fan
                else if (k < .4f) { m.Cyl(p, 1.1f, 2.6f, 8, W("8a6a5a"), W("6a5048")); m.Cyl(p + Vector3.up * 2.6f, 1.15f, .5f, 8, W("5a4a48"), W("4a3a38")); for (int q = 0; q < 4; q++) m.Box(p + new Vector3((q % 2 * 2 - 1) * .7f, -.0f, (q / 2 * 2 - 1) * .7f) + Vector3.up * .3f, new Vector3(.12f, .6f, .12f), W("3a3a40"), 0); }   // water tank
                else if (k < .52f) { m.Box(p + Vector3.up * 3, new Vector3(.08f, 6, .08f), W("8a8a98"), 0); m.Box(p + Vector3.up * 6.1f, new Vector3(.18f, .18f, .18f), C.Hex("ff3050", 5), 0); Light(p + Vector3.up * 6, C.Hex("ff3050"), 3, .5f); }   // antenna
                else if (k < .64f) { for (int q = 0; q < 3; q++) m.Box(p + new Vector3(q * 1.1f - 1.1f, .5f, 0), new Vector3(1, .06f, 1.6f), W("2a3a6a"), W("4a6aaa"), 0); }   // solar
                else if (k < .8f && r.P(th.blossom + .2f)) { RoofGarden(m, p); }
                else { m.Block(p, new Vector3(2.2f, 2.2f, 2.2f), C.Mul(wall, .9f), roof); m.Box(p + new Vector3(0, 1, -1.11f), new Vector3(.9f, 1.8f, .02f), W("3a3040"), 0); m.Box(p + new Vector3(0, 2.0f, -1.2f), new Vector3(.3f, .12f, .12f), C.Hex("ffe0a0", 4), 0); }   // stair hut
            }
            // rooftop sign on the street edge
            if (r.P(.28f * th.signs) && w > 8)
            {
                var col = Neon(r); var rr = Atlas.HSign(r.I(0, 16)); float sw = Mathf.Min(w * .7f, 9), sh = sw / 4;
                float z = c.z - d * .5f + .6f;
                for (int q = -1; q <= 1; q += 2) m.Box(new Vector3(c.x + q * sw * .35f, y + .8f, z + .3f), new Vector3(.12f, 1.6f, .12f), W("3a3448"), 0);
                m.Box(new Vector3(c.x, y + 1.6f + sh * .5f, z + .12f), new Vector3(sw + .2f, sh + .2f, .15f), W("1a1424"), 0);
                m.QuadUV(new Vector3(c.x - sw * .5f, y + 1.6f, z), new Vector3(c.x - sw * .5f, y + 1.6f + sh, z), new Vector3(c.x + sw * .5f, y + 1.6f + sh, z), new Vector3(c.x + sw * .5f, y + 1.6f, z), C.Glow(col, 0), rr, false);
                Light(new Vector3(c.x, y + 1.6f, z - 3), col, sw * 1.2f, 1.2f);
            }
        }

        void RoofGarden(Mk m, Vector3 p)
        {
            m.Block(p, new Vector3(2.4f, .5f, 1.4f), W("6a4a3a"), W("3a5a30"));
            for (int i = 0; i < 4; i++) m.Block(p + new Vector3(r.R(-.9f, .9f), .5f, r.R(-.5f, .5f)), new Vector3(.5f, r.R(.3f, .8f), .5f), W("3a7a4a"), W("5aa05a"));
            if (r.P(.5f)) Tree(m, p + new Vector3(0, .5f, 0), .7f, true);
        }

        void Vines(Mk m, Vector3 c, float w, float d, float roofY)
        {
            Color g1 = W("3a7a3a"), g2 = W("5aa04a"), g3 = W("2a5a30"), bloom = C.Hex("ff9ad0", .8f);
            for (int side = 0; side < 2; side++)
            {
                if (r.P(.15f)) continue;
                float len = side % 2 == 0 ? w : d, off = side % 2 == 0 ? d * .5f : w * .5f;
                m.At(c, side * 90);
                int n = r.I(4, 11);
                for (int i = 0; i < n; i++)
                {
                    float x = r.R(-len * .5f + .3f, len * .5f - .3f), drop = r.R(2, Mathf.Min(14, roofY - SW - .5f)), wv = r.R(.35f, .9f);
                    var col = r.Pick(new[] { g1, g2, g3 });
                    m.Quad(new Vector3(x - wv * .5f, roofY - drop, -off - .06f), new Vector3(x - wv * .5f, roofY + .7f, -off - .06f), new Vector3(x + wv * .5f, roofY + .7f, -off - .06f), new Vector3(x + wv * .5f, roofY - drop, -off - .06f), col);
                    // ragged tip and leaves
                    for (int k = 0; k < 3; k++) m.Box(new Vector3(x + r.R(-wv, wv) * .5f, roofY - drop * r.R(.3f, 1f), -off - .12f), new Vector3(.22f, .22f, .1f), r.P(th.blossom * .5f) ? bloom : g2, 0);
                }
                // a mat of leaves over the parapet
                m.Box(new Vector3(r.R(-len * .3f, len * .3f), roofY + .75f, -off + .2f), new Vector3(r.R(2, len * .6f), .3f, .7f), g2, W("6ab05a"), 0);
            }
            m.At(Vector3.zero);
        }

        void FireEscape(Mk m, Vector3 p, int floors, float yaw)
        {
            const float FH = 10f / 3f; m.At(p, yaw); Color iron = W("3a3644");
            for (int f = 1; f < floors; f++)
            {
                float y = SW + f * FH;
                m.Box(new Vector3(0, y, -.7f), new Vector3(2.6f, .08f, 1.3f), iron, 0);
                m.Box(new Vector3(0, y + .5f, -1.35f), new Vector3(2.6f, .06f, .06f), iron, 0);
                m.Beam(new Vector3(f % 2 == 0 ? -1.1f : 1.1f, y, -.9f), new Vector3(f % 2 == 0 ? 1.1f : -1.1f, y + FH, -.9f), .1f, iron);
            }
            m.At(Vector3.zero);
        }

        // ------------------------------------------------------------------------------------------- open blocks
        void Plaza(Mk m, int id, float x0, float z0, float x1, float z1)
        {
            Color tile = W(th.plaza), tile2 = C.Mul(W(th.plaza), .9f);
            for (float x = x0; x < x1 - .1f; x += 2) for (float z = z0; z < z1 - .1f; z += 2)
                m.QuadUV(new Vector3(x, SW + .01f, z), new Vector3(x, SW + .01f, z + 2), new Vector3(x + 2, SW + .01f, z + 2), new Vector3(x + 2, SW + .01f, z), (((int)(x / 2) + (int)(z / 2)) & 1) == 0 ? tile : tile2, Atlas.Paving(4 + (Rng.Hash((int)x, (int)z) & 3)), false);
            var c = new Vector3((x0 + x1) * .5f, SW, (z0 + z1) * .5f);
            // fountain or statue in the middle (solid)
            if (r.P(.6f))
            {
                m.Cyl(c, 4.2f, .6f, 12, W("8a8a9a"), W("6a8ab0")); m.Cyl(c + Vector3.up * .6f, 3.8f, .02f, 12, W("4a7ab8", .6f), W("5a9ad8", .9f));
                m.Cyl(c + Vector3.up * .6f, .6f, 2.2f, 8, W("9a9aaa"), W("aaaabb")); m.Cyl(c + Vector3.up * 2.8f, 1.4f, .3f, 8, W("8a8a9a"), W("5a9ad8", 1));
                Light(c + Vector3.up * 1.5f, C.Hex("80c0ff"), 9, 1);
                Box(c + Vector3.up * .5f, new Vector3(8, 1, 8));
            }
            else { RampPiece(m, c + new Vector3(-6, 0, 0), 0, 5, 7, 1.6f); RampPiece(m, c + new Vector3(6, 0, 0), 180, 5, 7, 1.6f); }
            for (int i = 0; i < 6; i++) { var p = new Vector3(r.R(x0 + 2, x1 - 2), SW, r.R(z0 + 2, z1 - 2)); if ((p - c).magnitude < 6) continue; AddTree(id, p, r.P(th.blossom)); }
            for (int i = 0; i < 4; i++) AddBench(id, new Vector3(r.R(x0 + 2, x1 - 2), SW, r.R(z0 + 2, z1 - 2)), r.I(0, 4) * 90);
            for (int q = 0; q < 4; q++) AddLamp(id, new Vector3(q % 2 == 0 ? x0 + 1 : x1 - 1, SW, q < 2 ? z0 + 1 : z1 - 1));
        }

        void Market(Mk m, int id, float x0, float z0, float x1, float z1)
        {
            var c = new Vector3((x0 + x1) * .5f, SW, (z0 + z1) * .5f);
            for (float x = x0; x < x1 - .1f; x += 2) for (float z = z0; z < z1 - .1f; z += 2) m.QuadUV(new Vector3(x, SW + .01f, z), new Vector3(x, SW + .01f, z + 2), new Vector3(x + 2, SW + .01f, z + 2), new Vector3(x + 2, SW + .01f, z), C.Mul(W(th.walk), ((int)(x + z) & 2) == 0 ? .85f : .78f), Atlas.Paving(Rng.Hash((int)x, (int)z) & 7), false);
            // two rows of stalls with a drivable lane down the middle
            for (int row = -1; row <= 1; row += 2)
                for (float x = x0 + 2.5f; x < x1 - 2; x += 4.6f)
                    AddStall(id, new Vector3(x, SW, c.z + row * 6.5f), row < 0 ? 0 : 180);
            // lantern lines over the lane
            for (int k = 0; k < 3; k++) LanternLine(m, new Vector3(x0 + 2, SW + 4.2f, c.z - 9 + k * 9), new Vector3(x1 - 2, SW + 4.2f, c.z - 9 + k * 9), .8f);
            for (int q = 0; q < 4; q++) AddLamp(id, new Vector3(q % 2 == 0 ? x0 + 1 : x1 - 1, SW, q < 2 ? z0 + 1 : z1 - 1));
        }

        void Park(Mk m, int id, float x0, float z0, float x1, float z1)
        {
            Color g = W(th.grass), g2 = C.Mul(W(th.grass), 1.1f);
            for (float x = x0; x < x1 - .1f; x += 2) for (float z = z0; z < z1 - .1f; z += 2) m.QuadUV(new Vector3(x, SW + .01f, z), new Vector3(x, SW + .01f, z + 2), new Vector3(x + 2, SW + .01f, z + 2), new Vector3(x + 2, SW + .01f, z), r.P(.3f) ? g2 : g, Atlas.Grass(r.I(0, 2)), false);
            var c = new Vector3((x0 + x1) * .5f, SW, (z0 + z1) * .5f);
            // gravel path cross
            Color path = W("a89a88");
            m.Quad(new Vector3(x0, SW + .02f, c.z - 1.5f), new Vector3(x0, SW + .02f, c.z + 1.5f), new Vector3(x1, SW + .02f, c.z + 1.5f), new Vector3(x1, SW + .02f, c.z - 1.5f), path, false);
            m.Quad(new Vector3(c.x - 1.5f, SW + .02f, z0), new Vector3(c.x - 1.5f, SW + .02f, z1), new Vector3(c.x + 1.5f, SW + .02f, z1), new Vector3(c.x + 1.5f, SW + .02f, z0), path, false);
            // pond
            if (r.P(.5f)) { var pc = c + new Vector3(r.Pick(new[] { -7f, 7f }), 0, r.Pick(new[] { -7f, 7f })); m.Cyl(pc + Vector3.down * .1f, 4, .14f, 10, W("3a5a8a"), W("3a6aa0", .5f)); }
            for (int i = 0; i < 14; i++) { var p = new Vector3(r.R(x0 + 1.5f, x1 - 1.5f), SW, r.R(z0 + 1.5f, z1 - 1.5f)); if (Mathf.Abs(p.x - c.x) < 2.5f || Mathf.Abs(p.z - c.z) < 2.5f) continue; AddTree(id, p, r.P(th.blossom)); }
            for (int i = 0; i < 10; i++) { var p = new Vector3(r.R(x0 + 1, x1 - 1), SW, r.R(z0 + 1, z1 - 1)); m.Block(p, new Vector3(r.R(.4f, 1), r.R(.3f, .6f), r.R(.4f, 1)), W("3a7a3a"), W("5a9a4a")); }
            if (r.P(.6f)) RampPiece(m, c + new Vector3(0, 0, -8), 0, 4, 6, 1.4f);
        }

        void ParkingLot(Mk m, int id, float x0, float z0, float x1, float z1)
        {
            Color lot = C.Mul(W(th.street), 1.15f), line = W("d8d4e0");
            m.Quad(new Vector3(x0, SW + .01f, z0), new Vector3(x0, SW + .01f, z1), new Vector3(x1, SW + .01f, z1), new Vector3(x1, SW + .01f, z0), lot, false);
            for (float x = x0 + 2; x < x1 - 2; x += 2.8f) { m.Quad(new Vector3(x, SW + .02f, z0 + .5f), new Vector3(x, SW + .02f, z0 + 5.5f), new Vector3(x + .15f, SW + .02f, z0 + 5.5f), new Vector3(x + .15f, SW + .02f, z0 + .5f), line, false); m.Quad(new Vector3(x, SW + .02f, z1 - 5.5f), new Vector3(x, SW + .02f, z1 - .5f), new Vector3(x + .15f, SW + .02f, z1 - .5f), new Vector3(x + .15f, SW + .02f, z1 - 5.5f), line, false); }
            for (float x = x0 + 3.4f; x < x1 - 3; x += 2.8f) { if (r.P(.55f)) AddParked(id, new Vector3(x, SW, z0 + 3), 0); if (r.P(.55f)) AddParked(id, new Vector3(x, SW, z1 - 3), 180); }
            var c = new Vector3((x0 + x1) * .5f, SW, (z0 + z1) * .5f);
            // container stacks / kicker ramps for the docks feel
            if (th.key == "docks" || r.P(.5f))
            {
                RampPiece(m, c + new Vector3(-5, 0, 0), 90, 5, 8, 2.2f);
                var cc = c + new Vector3(6, 0, 0); Container(m, cc, 0); if (r.P(.6f)) Container(m, cc + Vector3.up * 2.6f, 0);
            }
            for (int q = 0; q < 2; q++) AddLamp(id, new Vector3(q == 0 ? x0 + 1 : x1 - 1, SW, c.z));
        }

        public void Container(Mk m, Vector3 foot, float yaw)
        {
            string[] cs = { "c84a3a", "3a6ac8", "d8a03a", "3a9a6a", "8a4ac8" }; var col = W(r.Pick(cs));
            m.At(foot, yaw); m.Block(Vector3.zero, new Vector3(2.5f, 2.6f, 6), col, C.Mul(col, 1.1f));
            for (int i = -5; i <= 5; i++) m.Box(new Vector3(-1.26f, 1.3f, i * .5f), new Vector3(.03f, 2.4f, .2f), C.Mul(col, .75f), 0);
            for (int i = -5; i <= 5; i++) m.Box(new Vector3(1.26f, 1.3f, i * .5f), new Vector3(.03f, 2.4f, .2f), C.Mul(col, .75f), 0);
            m.At(Vector3.zero);
            Box(foot + Vector3.up * 1.3f, new Vector3(2.5f, 2.6f, 6), yaw);
        }

        /// <summary>A launch ramp: wedge with steel sides and chevrons, plus its sloped collider.</summary>
        public void RampPiece(Mk m, Vector3 foot, float yaw, float w, float l, float h)
        {
            m.At(foot, yaw);
            m.Wedge(Vector3.zero, w, l, h, W("4a4458"), W("8a7a6a"));
            for (int i = 0; i < 4; i++) { float t = (i + .5f) / 4; var y = h * t + .02f; var z = -l * .5f + l * t; m.Quad(new Vector3(-w * .3f, y - .05f, z - .25f), new Vector3(0, y + .05f, z + .3f), new Vector3(w * .3f, y - .05f, z - .25f), new Vector3(0, y - .1f, z - .1f), C.Hex("ffd36a", 2.5f)); }
            m.Box(new Vector3(-w * .5f, h + .1f, l * .5f - .1f), new Vector3(.2f, .2f, .2f), C.Hex("ff4fa0", 4), 0); m.Box(new Vector3(w * .5f, h + .1f, l * .5f - .1f), new Vector3(.2f, .2f, .2f), C.Hex("ff4fa0", 4), 0);
            m.At(Vector3.zero);
            float ang = Mathf.Atan2(h, l) * Mathf.Rad2Deg, len = Mathf.Sqrt(l * l + h * h), th2 = .6f;
            var rot = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-ang, 0, 0);
            var go = new GameObject("ramp"); go.transform.SetParent(cols, false);
            go.transform.rotation = rot; go.transform.position = foot + Vector3.up * (h * .5f) + rot * (Vector3.down * (th2 * .5f));
            var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(w, th2, len);
            Box(foot + Quaternion.Euler(0, yaw, 0) * new Vector3(0, h * .25f, l * .5f - .3f), new Vector3(w, h * .5f, .6f), yaw);
            rampSpots.Add(foot);
            Light(foot + Vector3.up * (h + 1), C.Hex("ff4fa0"), 6, .6f);
        }

        /// <summary>A two-sided jump hump across a street: launches you whichever way you come.</summary>
        public void Hump(Mk m, Vector3 foot, float yaw, float w, float l, float h)
        {
            var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            RampPiece(m, foot - f * (l * .25f), yaw, w, l * .5f, h);
            RampPiece(m, foot + f * (l * .25f), yaw + 180, w, l * .5f, h);
        }

        void LanternLine(Mk m, Vector3 a, Vector3 b, float sag)
        {
            m.At(Vector3.zero); Color wire = W("2a2430");
            int n = Mathf.Max(4, Mathf.RoundToInt((b - a).magnitude / 1.6f)); Vector3 prev = a;
            for (int i = 1; i <= n; i++)
            {
                float t = i / (float)n; var p = Vector3.Lerp(a, b, t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * sag);
                m.Beam(prev, p, .05f, wire); prev = p;
                if (i < n)
                {
                    var col = (i % 3 == 0) ? C.Hex("ffd36a", 4) : C.Hex("ff4a3a", 4);
                    m.Box(p + Vector3.down * .35f, new Vector3(.34f, .44f, .34f), col, 0);
                    m.Box(p + Vector3.down * .1f, new Vector3(.2f, .06f, .2f), wire, 0);
                    if (i % 3 == 1) Light(p + Vector3.down * .8f, C.Hex("ff7a4a"), 5, .8f);
                }
            }
        }

        // ------------------------------------------------------------------------------------------- streets
        void Streets()
        {
            var m = new Mk();
            for (int a = 0; a <= N; a++) for (int b = 0; b < N; b++)
                for (int horiz = 0; horiz < 2; horiz++)
                {
                    Vector3 s = horiz == 0 ? Node(a, b) : Node(b, a), e = horiz == 0 ? Node(a, b + 1) : Node(b + 1, a);
                    var d = (e - s).normalized; var side = new Vector3(d.z, 0, -d.x);
                    bool outer = a == 0 || a == N;
                    // lamps along both sidewalks
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        if (outer && ((a == 0 && sd < 0) || (a == N && sd > 0))) continue;
                        int blockI = horiz == 0 ? Mathf.Clamp(sd > 0 ? a : a - 1, 0, N - 1) : b; int blockJ = horiz == 0 ? b : Mathf.Clamp(sd > 0 ? a : a - 1, 0, N - 1);
                        int bid = horiz == 0 ? blockI * N + blockJ : blockJ * N + blockI;
                        if (horiz == 1) bid = b * N + Mathf.Clamp(sd > 0 ? a : a - 1, 0, N - 1);
                        var edge = s + side * (sd * (ROAD * .5f + .6f));
                        if (th.wild)
                        {
                            if (sd > 0 && r.P(.6f)) Pylon(m, edge + side * 2 + d * (P * .5f));
                            for (int k = 0; k < 2; k++) { var q = s + d * r.R(ROAD * .5f + 3, P - ROAD * .5f - 3) + side * (sd * (ROAD * .5f + r.R(1, 3))) + Vector3.up * SW; if (r.P(.5f)) AddRock(bid, q); else if (r.P(.4f)) AddParked(bid, q, r.R(0, 360)); }
                            continue;
                        }
                        AddLamp(bid, edge + d * (P * .3f) + Vector3.up * SW, sd > 0 ? -1 : 1, side); AddLamp(bid, edge + d * (P * .7f) + Vector3.up * SW, sd > 0 ? -1 : 1, side);
                        // street clutter
                        for (int k = 0; k < 3; k++)
                        {
                            float t = r.R(ROAD * .5f + 3, P - ROAD * .5f - 3); var p = s + d * t + side * (sd * (ROAD * .5f + r.R(.9f, 2.4f))) + Vector3.up * SW;
                            float roll = r.F;
                            if (roll < .25f) AddTree(bid, p, r.P(th.blossom), true);
                            else if (roll < .38f) AddVending(bid, p, Quaternion.LookRotation(-side * sd).eulerAngles.y);
                            else if (roll < .55f) AddCrates(bid, p);
                            else if (roll < .65f) AddBins(bid, p);
                            else if (roll < .75f) AddBollards(bid, p, d);
                            else if (roll < .82f && th.key != "corp") AddStall(bid, p + side * sd * .6f, Quaternion.LookRotation(-side * sd).eulerAngles.y);
                        }
                    }
                    if (outer) continue;
                    // lanterns / cables across the street
                    if (r.P(th.lanterns * .6f)) LanternLine(m, s + d * r.R(12, P - 12) + side * (ROAD * .5f + 1) + Vector3.up * 6.5f, s + d * r.R(12, P - 12) - side * (ROAD * .5f + 1) + Vector3.up * 6.5f, 1.2f);
                    else if (!th.wild && r.P(.55f))
                    {
                        var t = r.R(12, P - 12); Vector3 ca = s + d * t + side * (ROAD * .5f + 2) + Vector3.up * 8, cb = s + d * (t + r.R(-4, 4)) - side * (ROAD * .5f + 2) + Vector3.up * 7.5f;
                        m.Beam(ca, cb, .05f, W("1a1820"));
                        if (r.P(th.vines)) for (int k = 1; k < 14; k++)
                        {   // moss and vines draped over the cable
                            if (r.P(.35f)) continue;
                            var q = Vector3.Lerp(ca, cb, k / 14f) + Vector3.down * (Mathf.Sin(k / 14f * Mathf.PI) * .6f); float dl = r.R(.6f, 3.2f);
                            var g = r.P(.5f) ? W("3a7a3a") : W("5aa04a"); var dd = (cb - ca).normalized * .25f;
                            m.Quad(q - dd + Vector3.down * dl, q - dd, q + dd, q + dd + Vector3.down * dl, g, false); m.Quad(q + dd + Vector3.down * dl, q + dd, q - dd, q - dd + Vector3.down * dl, g, false);
                            if (r.P(th.blossom * .3f)) m.Box(q + Vector3.down * dl, new Vector3(.25f, .25f, .25f), C.Hex("ff9ad0", .8f), 0);
                        }
                    }
                    // puddles and manholes
                    for (int k = 0; k < 2; k++) { var p = s + d * r.R(ROAD * .5f + 2, P - ROAD * .5f - 2) + side * r.R(-5, 5) + Vector3.up * .025f; float pw = r.R(1, 3), pl = r.R(1, 4); m.Quad(p + new Vector3(-pw, 0, -pl) * .5f, p + new Vector3(-pw, 0, pl) * .5f, p + new Vector3(pw, 0, pl) * .5f, p + new Vector3(pw, 0, -pl) * .5f, C.Hex("1a2238", .25f), false); }
                    if (r.P(.4f)) { var p = s + d * r.R(ROAD, P - ROAD) + side * r.R(-3, 3) + Vector3.up * .03f; m.Cyl(p, .55f, .01f, 8, W("3a3a44"), W("4a4a56")); }
                    // a launch ramp in the middle of a few streets
                    if (r.P(th.ramps)) Hump(m, s + d * (P * .5f) + side * r.Pick(new[] { -LANE, LANE }), Quaternion.LookRotation(d).eulerAngles.y, 8, 20, 2.4f);
                }
            Lib.Obj("Streets", root, m.Build("streets"), Lib.Toon, true);
        }

        void Perimeter()
        {
            // a ring of tall filler towers outside the grid, plus invisible walls
            var m = new Mk(); float S = Size, pad = ROAD * .5f;
            if (th.wild)
            {   // distant mesas instead of towers
                for (int side = 0; side < 4; side++)
                    for (int k = -1; k <= N; k++)
                    {
                        float along = k * P + P * .5f, o = 26 + pad + r.R(0, 14);
                        var c = side switch { 0 => new Vector3(along, 0, -o), 1 => new Vector3(along, 0, S + o), 2 => new Vector3(-o, 0, along), _ => new Vector3(S + o, 0, along) };
                        Mesa(m, c, r.R(30, 44), r.R(10, 30));
                    }
                Lib.Obj("Perimeter", root, m.Build("perimeter"), Lib.Building, true);
                Box(new Vector3(S * .5f, 10, -pad - 1), new Vector3(S + 40, 20, 2)); Box(new Vector3(S * .5f, 10, S + pad + 1), new Vector3(S + 40, 20, 2));
                Box(new Vector3(-pad - 1, 10, S * .5f), new Vector3(2, 20, S + 40)); Box(new Vector3(S + pad + 1, 10, S * .5f), new Vector3(2, 20, S + 40));
                return;
            }
            for (int side = 0; side < 4; side++)
                for (int k = -1; k <= N; k++)
                {
                    float along = k * P + P * .5f; Vector3 c;
                    float o = 14 + pad;
                    c = side switch { 0 => new Vector3(along, SW, -o), 1 => new Vector3(along, SW, S + o), 2 => new Vector3(-o, SW, along), _ => new Vector3(S + o, SW, along) };
                    Building(m, new Lot { x0 = c.x - 15, z0 = c.z - 12, x1 = c.x + 15, z1 = c.z + 12 }, r.I(th.minF + 1, th.maxF + 2));
                }
            Lib.Obj("Perimeter", root, m.Build("perimeter"), Lib.Building, true);
            Box(new Vector3(S * .5f, 10, -pad - 1), new Vector3(S + 40, 20, 2)); Box(new Vector3(S * .5f, 10, S + pad + 1), new Vector3(S + 40, 20, 2));
            Box(new Vector3(-pad - 1, 10, S * .5f), new Vector3(2, 20, S + 40)); Box(new Vector3(S + pad + 1, 10, S * .5f), new Vector3(2, 20, S + 40));
        }

        // ------------------------------------------------------------------------------------------- overpasses
        /// <summary>
        /// Two elevated expressways: a low deck along one north-south street and a high deck along an east-west street,
        /// crossing each other. Ramps at both ends, rails, paired pillars at the kerbs, neon strips underneath, vines
        /// hanging off the edges. Driving under them hides you from drones; driving on them is the fast way across town.
        /// </summary>
        void Overpasses()
        {
            var m = new Mk();
            int ci = r.I(2, N - 1), cj = r.I(2, N - 1); deckI = ci; deckJ = cj;
            Deck(m, true, ci, 8.5f);
            if (r.P(.8f)) Deck(m, false, cj, 16f);
            Lib.Obj("Overpasses", root, m.Build("overpass"), Lib.Building, true);
        }
        void Deck(Mk m, bool alongZ, int line, float h)
        {
            Color conc = W("6a6474"), concTop = W("4a4654"), under = W("2a2632"), rail = W("8a8494"), neonA = C.Hex(r.P(.5f) ? "ff4fa0" : "3ad6ff", 5), lineC = W("e8d8a0");
            Vector3 dir = alongZ ? Vector3.forward : Vector3.right, side = alongZ ? Vector3.right : Vector3.back;
            Vector3 O0 = alongZ ? Node(line, 0) : Node(0, line);
            float L = N * P, wd = 11, th2 = 1;
            for (int seg = 0; seg < N; seg++)
            {
                if (alongZ) noTraffic.Add(Edge(line, seg, line, seg + 1)); else noTraffic.Add(Edge(seg, line, seg + 1, line));
            }
            m.At(Vector3.zero);
            // profile: ramp up over the first segment, flat, ramp down over the last
            float Y(float t) => t < P ? h * (t / P) : t > L - P ? h * ((L - t) / P) : h;
            for (float t = 0; t < L; t += 4)
            {
                float t1 = Mathf.Min(L, t + 4); float y0 = Y(t), y1 = Y(t1);
                Vector3 a = O0 + dir * t + Vector3.up * y0, b = O0 + dir * t1 + Vector3.up * y1;
                m.Quad(a - side * wd * .5f, b - side * wd * .5f, b + side * wd * .5f, a + side * wd * .5f, concTop, false);   // road surface
                m.Quad(a + side * wd * .5f + Vector3.down * th2, b + side * wd * .5f + Vector3.down * th2, b - side * wd * .5f + Vector3.down * th2, a - side * wd * .5f + Vector3.down * th2, under, false);
                foreach (var sg in new[] { -1f, 1f })
                {
                    var e = side * (sg * wd * .5f);
                    if (sg > 0) m.Quad(a + e + Vector3.down * th2, a + e + Vector3.up * .7f, b + e + Vector3.up * .7f, b + e + Vector3.down * th2, conc, false);
                    else m.Quad(b + e + Vector3.down * th2, b + e + Vector3.up * .7f, a + e + Vector3.up * .7f, a + e + Vector3.down * th2, conc, false);
                    m.Beam(a + e * .97f + Vector3.up * .7f, b + e * .97f + Vector3.up * .7f, .18f, rail);
                    m.Beam(a + e * 1.01f + Vector3.down * .9f, b + e * 1.01f + Vector3.down * .9f, .12f, neonA);   // neon strip under the lip
                    // vines off the edge
                    if (y0 > 3 && r.P(.45f)) { float dl = r.R(1, Mathf.Min(5, y0 - 1)); var q = a + e * 1.02f + dir * r.R(0, 4) + Vector3.down * th2; var g = r.P(.5f) ? W("3a7a3a") : W("5aa04a"); m.Quad(q - dir * .3f + Vector3.down * dl, q - dir * .3f, q + dir * .3f, q + dir * .3f + Vector3.down * dl, g, false); m.Quad(q + dir * .3f + Vector3.down * dl, q + dir * .3f, q - dir * .3f, q - dir * .3f + Vector3.down * dl, g, false); }
                }
                if (((int)(t / 4)) % 2 == 0) { var c = (a + b) * .5f + Vector3.up * .02f; m.Quad(c - dir * 1.2f - side * .08f, c + dir * 1.2f - side * .08f, c + dir * 1.2f + side * .08f, c - dir * 1.2f + side * .08f, lineC, false); }
                // collider for this slab (sloped where it ramps)
                var mid = (a + b) * .5f; var fwd = (b - a).normalized; var rot = Quaternion.LookRotation(fwd, Vector3.Cross(fwd, side).normalized);
                var go = new GameObject("deck"); go.transform.SetParent(cols, false); go.transform.SetPositionAndRotation(mid + (rot * Vector3.down) * (th2 * .5f), rot);
                go.AddComponent<BoxCollider>().size = new Vector3(wd, th2, (b - a).magnitude + .05f);
                foreach (var sg in new[] { -1f, 1f }) { var rg = new GameObject("rail"); rg.transform.SetParent(cols, false); rg.transform.SetPositionAndRotation(mid + side * (sg * (wd * .5f - .1f)) + (rot * Vector3.up) * .45f, rot); rg.AddComponent<BoxCollider>().size = new Vector3(.3f, .9f, (b - a).magnitude + .05f); }
            }
            // pillars at the kerbs, lamps on the deck
            for (float t = P + P * .5f; t < L - P; t += P * .5f)
            {
                foreach (var sg in new[] { -1f, 1f })
                {
                    var p = O0 + dir * t + side * (sg * 6.3f);
                    m.Block(p, new Vector3(1, h - th2, 1), conc, conc);
                    m.Box(p + Vector3.up * (h - th2 - .5f), new Vector3(1.6f, 1, 1.6f), conc, conc, 0);
                    if (r.P(.35f)) m.QuadUV(p + new Vector3(-.51f, .4f, -.4f) + side * 0, p + new Vector3(-.51f, 2.2f, -.4f), p + new Vector3(-.51f, 2.2f, .4f), p + new Vector3(-.51f, .4f, .4f), C.Hex("ffffff"), Atlas.Graf(r.I(0, Atlas.GrafVariants)), false);
                    var go = new GameObject("pillar"); go.transform.SetParent(cols, false); go.transform.position = p + Vector3.up * (h * .5f); go.AddComponent<BoxCollider>().size = new Vector3(1, h, 1);
                }
                var lp = O0 + dir * t + side * (wd * .5f - .5f) + Vector3.up * h;
                m.Box(lp + Vector3.up * 2.2f, new Vector3(.16f, 4.4f, .16f), W("3a3646"), 0); m.Box(lp + Vector3.up * 4.4f - side * .6f, new Vector3(.5f, .14f, .5f), C.Hex(th.lampCol, 5), 0);
                Light(lp + Vector3.up * 4 - side * 1.5f, C.Hex(th.lampCol), 10, 1.2f);
                Light(O0 + dir * t + Vector3.up * (h - 2), C.Raw(neonA), 9, .9f);   // the neon glow underneath
                if (r.P(.25f)) { var sp = O0 + dir * t + Vector3.up * (h - th2 - .9f); m.QuadUV(sp - side * 3 - Vector3.up * .5f + dir * -.01f, sp - side * 3 + Vector3.up * .5f, sp + side * 3 + Vector3.up * .5f, sp + side * 3 - Vector3.up * .5f, C.Glow(Neon(r), 0), Atlas.HSign(r.I(0, 16)), false); }
            }
        }

        // ------------------------------------------------------------------------------------------- the wilds
        void Wild(Mk m, int id, int bi, int bj, float x0, float z0, float x1, float z1)
        {
            var c = new Vector3((x0 + x1) * .5f, SW, (z0 + z1) * .5f);
            Color sand = W(th.plaza), sand2 = C.Mul(W(th.plaza), .9f);
            for (float x = x0; x < x1 - .1f; x += 4) for (float z = z0; z < z1 - .1f; z += 4)
                m.QuadUV(new Vector3(x, SW + .01f, z), new Vector3(x, SW + .01f, z + 4), new Vector3(x + 4, SW + .01f, z + 4), new Vector3(x + 4, SW + .01f, z), r.P(.3f) ? sand2 : sand, Atlas.Asphalt(Rng.Hash((int)x, (int)z) & 1), false);
            int kind = (bi * 7 + bj * 3) % 9 == 2 ? 0 : (bi * 5 + bj) % 11 == 4 ? 1 : r.F < .45f ? 2 : 3;
            if (kind == 0) GasStation(m, id, c);
            else if (kind == 1) Motel(m, id, c);
            else if (kind == 2) { blocked[bi, bj] = true; Mesa(m, c, r.R(18, 26), r.R(7, 20)); }
            else
            {
                for (int k = 0; k < 6; k++) AddRock(id, new Vector3(r.R(x0 + 2, x1 - 2), SW, r.R(z0 + 2, z1 - 2)));
                for (int k = 0; k < 4; k++) AddCactus(id, new Vector3(r.R(x0 + 2, x1 - 2), SW, r.R(z0 + 2, z1 - 2)));
                if (r.P(.6f)) RampPiece(m, c, r.I(0, 4) * 90, 6, 10, 2.6f);
                if (r.P(.5f)) { var bp = c + new Vector3(r.R(-8, 8), 0, r.R(-8, 8)); for (int q = -1; q <= 1; q += 2) m.Box(bp + new Vector3(q * 3, 4, 0), new Vector3(.3f, 8, .3f), W("5a4a40"), 0); Billboard(m, bp.x, bp.z, 6, 9); }
            }
        }

        public void Mesa(Mk m, Vector3 c, float size, float h)
        {
            m.At(Vector3.zero); Color[] rock = { W("a8583a"), W("b8683a"), W("984a32"), W("c87a48") };
            int tiers = Mathf.Max(2, Mathf.RoundToInt(h / 5)); float y = 0, s = size;
            for (int t = 0; t < tiers; t++)
            {
                float th3 = h / tiers; var col = rock[t % rock.Length];
                var off = new Vector3(r.R(-1.5f, 1.5f), 0, r.R(-1.5f, 1.5f)) * t;
                m.Block(c + off + Vector3.up * y, new Vector3(s, th3, s * r.R(.8f, 1)), col, C.Mul(col, 1.15f));
                m.Box(c + off + Vector3.up * (y + th3 - .15f), new Vector3(s + .3f, .3f, s * .9f), C.Mul(col, 1.25f), 0);   // ledge
                for (int k = 0; k < 3; k++) m.Block(c + off + new Vector3(r.R(-s, s) * .45f, y + th3, r.R(-s, s) * .4f), new Vector3(r.R(1, 3), r.R(.5f, 1.5f), r.R(1, 3)), C.Mul(col, .85f), C.Mul(col, 1.1f));
                y += th3; s *= r.R(.6f, .8f);
            }
            Box(c + Vector3.up * (h * .5f), new Vector3(size * .9f, h, size * .9f));
        }

        void GasStation(Mk m, int id, Vector3 c)
        {
            m.At(c, 0); Color white = W("e8e4f0"), red = W("c83a3a"), dark = W("2a2632");
            // canopy
            m.Box(new Vector3(-3, 5.4f, 0), new Vector3(14, .8f, 9), white, W("d8d0e0"), 0);
            m.Box(new Vector3(-3, 5.4f, -4.55f), new Vector3(14, .5f, .1f), red, 0);
            m.Box(new Vector3(-3, 4.95f, 0), new Vector3(13, .05f, 8), C.Hex("fff4e0", 5.5f), 0);   // the flickering light panel
            for (int q = 0; q < 4; q++) m.Box(new Vector3(-8 + (q % 2) * 10, 2.5f, -3 + (q / 2) * 6), new Vector3(.4f, 5, .4f), white, 0);
            for (int q = 0; q < 2; q++) { var pp = new Vector3(-6 + q * 6, 0, 0); m.Block(pp, new Vector3(.9f, 1.8f, .7f), red, dark); m.Box(pp + new Vector3(0, 1.3f, -.36f), new Vector3(.6f, .4f, .02f), C.Hex("5affb0", 3), 0); m.Block(pp + new Vector3(0, 0, 0), new Vector3(1.6f, .2f, 1.2f), W("8a8494"), W("8a8494")); }
            // the shop
            var sh = new Vector3(8, 0, 2); m.Block(sh, new Vector3(7, 3.6f, 6), W("c8b8a0"), W("6a5a4a"));
            m.QuadUV(sh + new Vector3(-3.5f, .2f, -3.01f), sh + new Vector3(-3.5f, 2.8f, -3.01f), sh + new Vector3(3.5f, 2.8f, -3.01f), sh + new Vector3(3.5f, .2f, -3.01f), C.Hex("ffffff"), Atlas.Shop(r.I(0, Atlas.ShopVariants)), true);
            m.QuadUV(sh + new Vector3(-3.51f, .2f, 3), sh + new Vector3(-3.51f, 2.8f, 3), sh + new Vector3(-3.51f, 2.8f, -3), sh + new Vector3(-3.51f, .2f, -3), C.Hex("ffffff"), Atlas.Shop(r.I(0, Atlas.ShopVariants)), true);
            m.Block(sh + new Vector3(-4.2f, 0, -1), new Vector3(1, 1.9f, .8f), W("3a8aff"), W("2a2a3a")); m.Box(sh + new Vector3(-4.71f, 1.2f, -1), new Vector3(.02f, 1, .6f), C.Hex("e8f4ff", 2.5f), 0);
            // the tall sign
            var sp = new Vector3(-12, 0, -6); m.Box(sp + Vector3.up * 5, new Vector3(.4f, 10, .4f), W("5a5a68"), 0);
            m.Box(sp + new Vector3(0, 10.5f, 0), new Vector3(4.2f, 1.4f, .3f), dark, 0);
            m.QuadUV(sp + new Vector3(-2, 9.9f, -.16f), sp + new Vector3(-2, 11.1f, -.16f), sp + new Vector3(2, 11.1f, -.16f), sp + new Vector3(2, 9.9f, -.16f), C.Glow(C.Hex("ff6a3a"), 0), Atlas.HSign(9), true);
            m.QuadUV(sp + new Vector3(-1.4f, 8.6f, -.16f), sp + new Vector3(-1.4f, 9.6f, -.16f), sp + new Vector3(1.4f, 9.6f, -.16f), sp + new Vector3(1.4f, 8.6f, -.16f), C.Glow(C.Hex("5affb0"), 0), Atlas.HSign(3), true);
            m.At(Vector3.zero);
            Light(c + new Vector3(-3, 4, 0), C.Hex("fff0d0"), 14, 2.2f); Light(c + new Vector3(8, 2, -4), C.Hex("ffb070"), 7, 1.4f); Light(c + new Vector3(-12, 10, -7), C.Hex("ff6a3a"), 8, 1.2f);
            Box(c + new Vector3(8, 1.8f, 2), new Vector3(7, 3.6f, 6));
            AddParked(id, c + new Vector3(-6, 0, 3.5f), 90); AddVending(id, c + new Vector3(12.5f, SW, -2), 270); AddBins(id, c + new Vector3(4, SW, 5));
        }

        void Motel(Mk m, int id, Vector3 c)
        {
            m.At(c, 0); Color wall = W("d8a080"), roof = W("6a3a3a"), door = W("3a6a8a");
            m.Block(new Vector3(0, 0, 6), new Vector3(24, 3.4f, 6), wall, roof); m.Block(new Vector3(-9, 0, -3), new Vector3(6, 3.4f, 12), wall, roof);
            m.Box(new Vector3(0, 3.1f, 2.5f), new Vector3(24, .2f, 1.6f), roof, 0);
            for (int k = 0; k < 8; k++)
            {
                float x = -8 + k * 3;
                m.Box(new Vector3(x, 1.1f, 2.99f), new Vector3(.9f, 2.1f, .02f), door, 0);
                bool lit = r.P(.5f); m.Box(new Vector3(x + 1.1f, 1.6f, 2.99f), new Vector3(.9f, .8f, .02f), lit ? C.Hex("ffb070", 2.4f) : W("2a2a3a"), 0);
                m.Box(new Vector3(x, 2.4f, 2.97f), new Vector3(.3f, .18f, .02f), C.Hex("ffd36a", 3), 0);
            }
            var sp = new Vector3(10, 0, -4); m.Box(sp + Vector3.up * 4, new Vector3(.35f, 8, .35f), W("5a5a68"), 0);
            m.Box(sp + new Vector3(0, 8.6f, 0), new Vector3(5, 1.4f, .3f), W("1a1424"), 0);
            m.QuadUV(sp + new Vector3(-2.3f, 8, -.16f), sp + new Vector3(-2.3f, 9.2f, -.16f), sp + new Vector3(2.3f, 9.2f, -.16f), sp + new Vector3(2.3f, 8, -.16f), C.Glow(C.Hex("ff4fa0"), 0), Atlas.HSign(15), true);
            m.QuadUV(sp + new Vector3(-1.6f, 6.9f, -.16f), sp + new Vector3(-1.6f, 7.7f, -.16f), sp + new Vector3(1.6f, 7.7f, -.16f), sp + new Vector3(1.6f, 6.9f, -.16f), C.Glow(C.Hex("5affb0"), 0), Atlas.HSign(10), true);
            m.At(Vector3.zero);
            Light(c + new Vector3(10, 8, -5), C.Hex("ff4fa0"), 10, 1.4f); Light(c + new Vector3(0, 2.5f, 1), C.Hex("ffb070"), 12, 1.4f);
            Box(c + new Vector3(0, 1.7f, 6), new Vector3(24, 3.4f, 6)); Box(c + new Vector3(-9, 1.7f, -3), new Vector3(6, 3.4f, 12));
            AddParked(id, c + new Vector3(3, 0, -2), 0); AddParked(id, c + new Vector3(-2, 0, -2), 0);
        }

        void Pylon(Mk m, Vector3 p)
        {
            m.At(Vector3.zero); Color steel = W("5a5a6a");
            for (int q = 0; q < 4; q++) { var o = new Vector3(q % 2 == 0 ? -1.2f : 1.2f, 0, q < 2 ? -1.2f : 1.2f); m.Beam(p + o, p + o * .25f + Vector3.up * 14, .15f, steel); }
            for (int k = 1; k < 4; k++) m.Box(p + Vector3.up * (k * 3.5f), new Vector3(2.6f - k * .5f, .1f, .12f), steel, 0);
            m.Box(p + Vector3.up * 13, new Vector3(5, .15f, .15f), steel, 0); m.Box(p + Vector3.up * 14.2f, new Vector3(.2f, .2f, .2f), C.Hex("ff3050", 5), 0);
        }
        void AddRock(int bid, Vector3 p) { var s = r.R(.6f, 1.8f); AddProp(bid, p, s, m => { m.At(Vector3.zero); m.Block(p, new Vector3(s * 1.4f, s, s * 1.2f), W("98583a"), W("b8784a")); m.Block(p + new Vector3(s * .5f, 0, s * .3f), new Vector3(s * .7f, s * .6f, s * .7f), W("88482a"), W("a8683a")); }, W("98583a"), W("6a3a2a"), "rock", s < 1.2f); }
        void AddCactus(int bid, Vector3 p) { float h = r.R(2, 4); bool arm = r.P(.6f); AddProp(bid, p, .6f, m => { m.At(Vector3.zero); Color g = W("4a8a5a"), g2 = W("6ab07a"); m.Block(p, new Vector3(.5f, h, .5f), g, g2); if (arm) { m.Block(p + new Vector3(.5f, h * .45f, 0), new Vector3(.6f, .35f, .35f), g, g2); m.Block(p + new Vector3(.75f, h * .45f, 0), new Vector3(.35f, h * .35f, .35f), g, g2); } m.Box(p + Vector3.up * (h + .1f), new Vector3(.2f, .2f, .2f), C.Hex("ff9ad0", 1.5f), 0); }, W("4a8a5a"), W("6ab07a"), "cactus"); }

        // ------------------------------------------------------------------------------------------- props
        int BlockOf(Vector3 p) { int i = Mathf.Clamp(Mathf.FloorToInt(p.x / P), 0, N - 1), j = Mathf.Clamp(Mathf.FloorToInt(p.z / P), 0, N - 1); return i * N + j; }
        void AddProp(int bid, Vector3 p, float rad, Action<Mk> build, Color a, Color b, string kind, bool smash = true)
        {
            var pr = new Prop { p = p, r = rad, build = build, a = a, b = b, kind = kind, smash = smash, block = BlockOf(p) };
            props.Add(pr); if (!byBlock.TryGetValue(pr.block, out var l)) byBlock[pr.block] = l = new List<Prop>(); l.Add(pr);
        }
        public void RebuildProps(int bid)
        {
            if (propObj.TryGetValue(bid, out var old)) Destroy(old);
            if (!byBlock.TryGetValue(bid, out var l)) return;
            var m = new Mk(); foreach (var p in l) if (p.alive) p.build(m);
            if (m.Count == 0) return;
            propObj[bid] = Lib.Obj("Props" + bid, root, m.Build("props"), Lib.Toon, true);
        }
        public List<Prop> PropsNear(Vector3 p)
        {
            near.Clear(); int bi = Mathf.FloorToInt(p.x / P), bj = Mathf.FloorToInt(p.z / P);
            for (int i = bi - 1; i <= bi + 1; i++) for (int j = bj - 1; j <= bj + 1; j++)
            {
                if (i < 0 || j < 0 || i >= N || j >= N) continue;
                if (byBlock.TryGetValue(i * N + j, out var l)) near.AddRange(l);
            }
            return near;
        }
        readonly List<Prop> near = new();

        void AddLamp(int bid, Vector3 p, int dirSign = 1, Vector3 side = default)
        {
            var lampCol = C.Hex(th.lampCol, 5); bool banner = r.P(.3f); var bannerCol = C.Glow(Neon(r), 0); var arm = side.sqrMagnitude > 0 ? side * dirSign : Vector3.forward;
            Light(p + Vector3.up * 5.2f + arm * 1.2f, C.Hex(th.lampCol), 13, 2f);
            AddProp(bid, p, .5f, m =>
            {
                m.At(Vector3.zero); Color pole = W("3a3646");
                m.Box(p + Vector3.up * .2f, new Vector3(.4f, .4f, .4f), pole, 0);
                m.Box(p + Vector3.up * 2.8f, new Vector3(.18f, 5.2f, .18f), pole, Mk.NoBottom);
                m.Beam(p + Vector3.up * 5.3f, p + Vector3.up * 5.5f + arm * 1.3f, .14f, pole);
                m.Box(p + Vector3.up * 5.35f + arm * 1.3f, new Vector3(.5f, .14f, .5f), lampCol, 0);
                if (banner) m.Box(p + Vector3.up * 3.2f + arm * .2f, new Vector3(.08f, 1.2f, .5f), bannerCol, 0);   // banner
            }, W("3a3646"), W("ffe0a0"), "lamp");
        }
        void AddTree(int bid, Vector3 p, bool blossom, bool planter = false)
        {
            var seed = r.I(0, 99999);
            AddProp(bid, p, .8f, m => { var rr = new Rng(seed); if (planter) m.Block(p, new Vector3(1.4f, .5f, 1.4f), W("5a5060"), W("3a2a20")); Tree(m, p + Vector3.up * (planter ? .5f : 0), rr.R(.8f, 1.2f), blossom, rr); },
                blossom ? C.Hex("ff9ad0") : C.Hex("4a9a4a"), W("5a3a2a"), "tree");
        }
        public void Tree(Mk m, Vector3 p, float s, bool blossom, Rng rr = null)
        {
            rr ??= r; m.At(Vector3.zero);
            Color trunk = W("5a3a2a"), c1 = blossom ? C.Hex("ff9ad0") : W("3a8a4a"), c2 = blossom ? C.Hex("ffc0e0", .4f) : W("5aaa5a"), c3 = blossom ? C.Hex("e070b0") : W("2a6a3a");
            m.Box(p + Vector3.up * 1.2f * s, new Vector3(.3f, 2.4f, .3f) * s, trunk, Mk.NoBottom);
            m.Beam(p + Vector3.up * 1.8f * s, p + new Vector3(.7f, 2.6f, .2f) * s, .16f * s, trunk);
            for (int i = 0; i < 7; i++)
            {
                var o = new Vector3(rr.R(-1.1f, 1.1f), rr.R(2.4f, 3.8f), rr.R(-1.1f, 1.1f)) * s; float b = rr.R(.9f, 1.5f) * s;
                var col = i < 2 ? c3 : i < 5 ? c1 : c2;
                m.Box(p + o, new Vector3(b, b * .8f, b), col, C.Mul(col, 1.12f), Mk.NoBottom);
            }
        }
        void AddBench(int bid, Vector3 p, float yaw) => AddProp(bid, p, .9f, m => { m.At(p, yaw); m.Box(new Vector3(0, .45f, 0), new Vector3(1.8f, .1f, .5f), W("8a5a3a"), W("a06a44"), 0); m.Box(new Vector3(0, .75f, .22f), new Vector3(1.8f, .4f, .08f), W("8a5a3a"), 0); for (int i = -1; i <= 1; i += 2) m.Box(new Vector3(i * .75f, .22f, 0), new Vector3(.08f, .45f, .4f), W("2a2a30"), 0); m.At(Vector3.zero); }, W("8a5a3a"), W("2a2a30"), "bench");
        void AddVending(int bid, Vector3 p, float yaw)
        {
            var col = Neon(r);
            Light(p + Vector3.up * 1.2f + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 1.2f, col, 4, .8f);
            AddProp(bid, p, .8f, m => { m.At(p, yaw); m.Block(Vector3.zero, new Vector3(1.1f, 2, .8f), C.Mul(col, .6f), W("3a3a48")); m.Box(new Vector3(0, 1.2f, .41f), new Vector3(.8f, 1.1f, .02f), C.Glow(C.Hex("e8f4ff"), 2.2f), 0); for (int i = 0; i < 3; i++) m.Box(new Vector3(-.25f + i * .25f, 1.0f + i % 2 * .3f, .43f), new Vector3(.15f, .2f, .02f), C.Glow(col, 3), 0); m.At(Vector3.zero); }, col, W("e8f4ff"), "vending");
        }
        void AddCrates(int bid, Vector3 p) { int n = r.I(1, 4); AddProp(bid, p, .9f, m => { for (int i = 0; i < n; i++) m.Block(p + new Vector3((i % 2) * .7f - .3f, (i / 2) * .7f, 0), new Vector3(.66f, .66f, .66f), W("a07a4a"), W("b88a52")); }, W("a07a4a"), W("6a4a2a"), "crate"); }
        void AddBins(int bid, Vector3 p) => AddProp(bid, p, .7f, m => { m.Cyl(p, .4f, .9f, 6, W("3a5a4a"), W("2a4a3a")); m.Block(p + new Vector3(.7f, 0, .2f), new Vector3(.6f, .45f, .6f), W("1a1a22"), W("2a2a34")); m.Block(p + new Vector3(.6f, 0, -.5f), new Vector3(.5f, .35f, .5f), W("1a1a22"), W("2a2a34")); }, W("3a5a4a"), W("1a1a22"), "bins");
        void AddBollards(int bid, Vector3 p, Vector3 d) => AddProp(bid, p, .9f, m => { for (int i = -1; i <= 1; i++) { var q = p + d * (i * 1.2f); m.Cyl(q, .15f, .8f, 6, W("e8e0d0"), W("ffd36a", 2)); } }, W("e8e0d0"), W("ffd36a"), "bollard");
        void AddParked(int bid, Vector3 p, float yaw)
        {
            var col = W(r.Pick(new[] { "c84a5a", "4a6ac8", "e8e0d0", "3a3a48", "5aa08a", "d8a03a" }));
            AddProp(bid, p, 1.6f, m => { m.At(p, yaw); m.Block(new Vector3(0, .25f, 0), new Vector3(1.8f, .6f, 4f), col, C.Mul(col, 1.1f)); m.Block(new Vector3(0, .85f, -.3f), new Vector3(1.5f, .5f, 2f), C.Hex("1a2a44", .3f), C.Mul(col, 1.05f)); for (int i = 0; i < 4; i++) m.Box(new Vector3(i % 2 == 0 ? -.85f : .85f, .3f, i < 2 ? 1.3f : -1.3f), new Vector3(.25f, .6f, .6f), W("1a1820"), 0); m.Box(new Vector3(0, .5f, -2.01f), new Vector3(1.4f, .1f, .04f), C.Hex("ff2050", 2), 0); m.At(Vector3.zero); }, col, W("1a1820"), "car");
        }
        void AddStall(int bid, Vector3 p, float yaw)
        {
            var col = Neon(r); var food = r.Pick(new[] { "ffb070", "ff7a5a", "ffe0a0", "c0ff9a" });
            Light(p + Vector3.up * 2.2f + Quaternion.Euler(0, yaw, 0) * Vector3.forward * .8f, C.Hex(food), 5, .9f);
            AddProp(bid, p, 1.4f, m =>
            {
                m.At(p, yaw);
                m.Block(new Vector3(0, 0, 0), new Vector3(2.6f, .95f, 1.2f), W("7a5a4a"), W("a07a5a"));
                m.Box(new Vector3(0, 1.02f, .1f), new Vector3(2.2f, .14f, .8f), C.Hex(food, 1.5f), 0);   // goods glow
                for (int i = -1; i <= 1; i += 2) m.Box(new Vector3(i * 1.2f, 1.4f, -.5f), new Vector3(.08f, 2.8f, .08f), W("3a2a24"), 0);
                for (int i = 0; i < 5; i++) { float x0 = -1.4f + i * .56f; m.Quad(new Vector3(x0, 2.5f, .7f), new Vector3(x0, 2.9f, -.6f), new Vector3(x0 + .56f, 2.9f, -.6f), new Vector3(x0 + .56f, 2.5f, .7f), i % 2 == 0 ? C.Mul(col, .8f) : W("f4ece0")); }
                m.Box(new Vector3(0, 2.2f, .72f), new Vector3(1.6f, .3f, .04f), C.Glow(col, 0), 0);
                m.Box(new Vector3(.9f, 2.25f, .75f), new Vector3(.3f, .4f, .3f), C.Hex("ff4a3a", 4), 0);
                m.At(Vector3.zero);
            }, col, W("a07a5a"), "stall");
        }

        // ------------------------------------------------------------------------------------------- queries
        public Vector3 NearestRoadPoint(Vector3 p)
        {
            float gx = Mathf.Round(p.x / P) * P, gz = Mathf.Round(p.z / P) * P;
            return Mathf.Abs(p.x - gx) < Mathf.Abs(p.z - gz) ? new Vector3(gx, 0, Mathf.Clamp(p.z, 0, Size)) : new Vector3(Mathf.Clamp(p.x, 0, Size), 0, gz);
        }
        public bool OnRoad(Vector3 p) { float fx = Mathf.Repeat(p.x + ROAD * .5f, P), fz = Mathf.Repeat(p.z + ROAD * .5f, P); return fx < ROAD || fz < ROAD; }
    }
}
