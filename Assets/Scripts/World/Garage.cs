using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Moss's garage: the hub, built as a cut-away pixel diorama. Two walls, no ceiling, a turntable with your cab,
    /// the crew hanging around, a cat on the toolbox, and the open roller door looking out onto the rainy street.
    /// </summary>
    public class Garage : MonoBehaviour
    {
        public static Garage I; public static readonly Vector3 O = new(-500, 0, -500);
        Transform turntable; Mesh crewMesh; readonly Mk mk = new(); float t;
        public Vector3 CarSpot => O + new Vector3(0, .32f + .9f, 0);

        public static Garage Create() { var go = new GameObject("Garage"); I = go.AddComponent<Garage>(); I.Build(); return I; }

        static Color W(string h, float e = 0) => C.Hex(h, e);
        readonly List<(Vector3 p, Color c, float r, float i)> glights = new();
        void AddL(Vector3 p, Color c, float r, float i) => glights.Add((p, c, r, i));
        void Build()
        {
            var m = new Mk(); var r = new Rng(77);
            Color floor = W("4a4250"), floor2 = W("544a5a"), wall = W("6a5a6a"), wall2 = W("5a4a5c"), trim = W("3a3040"), wood = W("8a5a3a");
            // floor tiles with oil stains and paint lines
            for (int x = -12; x < 12; x += 2) for (int z = -10; z < 10; z += 2)
                m.Quad(O + new Vector3(x, 0, z), O + new Vector3(x, 0, z + 2), O + new Vector3(x + 2, 0, z + 2), O + new Vector3(x + 2, 0, z), ((x + z) / 2 & 1) == 0 ? floor : floor2, false);
            for (int k = 0; k < 6; k++) { var p = O + new Vector3(r.R(-10, 10), .01f, r.R(-8, 8)); float s = r.R(.6f, 1.6f); m.Quad(p + new Vector3(-s, 0, -s * .6f), p + new Vector3(-s, 0, s * .6f), p + new Vector3(s, 0, s * .6f), p + new Vector3(s, 0, -s * .6f), W("2a2430"), false); }
            for (int z = -9; z <= 9; z += 18) m.Quad(O + new Vector3(-6, .012f, z - .1f), O + new Vector3(-6, .012f, z + .1f), O + new Vector3(6, .012f, z + .1f), O + new Vector3(6, .012f, z - .1f), W("ffd36a"), false);
            // back wall (+z) and right wall (+x), inner faces
            m.Box(O + new Vector3(0, 4.5f, 10.25f), new Vector3(24.5f, 9, .5f), wall, trim, 0);
            m.Box(O + new Vector3(12.25f, 4.5f, 0), new Vector3(.5f, 9, 20.5f), wall2, trim, 0);
            m.Box(O + new Vector3(0, .4f, 9.95f), new Vector3(24, .8f, .1f), trim, 0); m.Box(O + new Vector3(11.95f, .4f, 0), new Vector3(.1f, .8f, 20), trim, 0);
            // roller door, open onto the night street
            var door = O + new Vector3(-5, 0, 9.98f);
            m.Quad(door + new Vector3(-4, 0, 0), door + new Vector3(-4, 6, 0), door + new Vector3(4, 6, 0), door + new Vector3(4, 0, 0), W("1a1438"), false);
            for (int k = 0; k < 9; k++) { float x = -3.6f + k * .9f, h = r.R(1.6f, 5); m.Quad(door + new Vector3(x, 0, -.01f), door + new Vector3(x, h, -.01f), door + new Vector3(x + .8f, h, -.01f), door + new Vector3(x + .8f, 0, -.01f), W("0c0a1c"), false); for (int w = 0; w < 4; w++) if (r.P(.5f)) { float wx = x + .15f + r.R(0, .4f), wy = r.R(.3f, Mathf.Max(.4f, h - .3f)); m.Quad(door + new Vector3(wx, wy, -.02f), door + new Vector3(wx, wy + .17f, -.02f), door + new Vector3(wx + .17f, wy + .17f, -.02f), door + new Vector3(wx + .17f, wy, -.02f), C.Hex("ffd36a", 3), false); } }
            for (int k = 0; k < 6; k++) m.Box(door + new Vector3(-4 + k * 1.6f, 5.4f, -.05f), new Vector3(.3f, .3f, .1f), k % 2 == 0 ? C.Hex("ff4a3a", 4) : C.Hex("ffd36a", 4), 0);   // lanterns outside
            m.Box(door + new Vector3(0, 6.3f, -.2f), new Vector3(8.4f, .6f, .4f), W("7a7a8a"), W("9a9aaa"), 0);   // rolled-up door
            for (int s = -1; s <= 1; s += 2) m.Box(door + new Vector3(s * 4.15f, 3, -.15f), new Vector3(.3f, 6, .3f), trim, 0);
            // neon sign over the door
            m.Box(door + new Vector3(0, 7.6f, -.12f), new Vector3(5.4f, 1.6f, .1f), W("1a1424"), 0);
            m.QuadUV(door + new Vector3(-2.6f, 6.9f, -.18f), door + new Vector3(-2.6f, 8.3f, -.18f), door + new Vector3(2.6f, 8.3f, -.18f), door + new Vector3(2.6f, 6.9f, -.18f), C.Glow(C.Hex("ff4fa0"), 0), Atlas.HSign(12), false);
            AddL(door + new Vector3(0, 7, -2), C.Hex("ff4fa0"), 10, 1.4f);
            // pegboard with tools
            var peg = O + new Vector3(5, 2.2f, 9.98f);
            m.Quad(peg + new Vector3(-3, 0, 0), peg + new Vector3(-3, 3, 0), peg + new Vector3(3, 3, 0), peg + new Vector3(3, 0, 0), W("a08a6a"), false);
            for (int k = 0; k < 14; k++) { var p = peg + new Vector3(r.R(-2.7f, 2.7f), r.R(.3f, 2.7f), -.08f); m.Box(p, new Vector3(r.R(.1f, .22f), r.R(.4f, .9f), .08f), r.Pick(new[] { W("c84a3a"), W("8a8a98"), W("3a6ac8"), W("ffd36a") }), 0); }
            // shelves of tyres and parts on the right wall
            for (int s = 0; s < 3; s++)
            {
                var sh = O + new Vector3(11.6f, 1.2f + s * 1.9f, -4); m.Box(sh, new Vector3(.9f, .1f, 7), wood, 0);
                for (int k = 0; k < 5; k++) { var p = sh + new Vector3(-.1f, .1f, -3 + k * 1.4f); if (s == 0) m.CylX(p + Vector3.up * .45f, .45f, .35f, 8, W("1a1820"), W("6a6a78")); else m.Block(p, new Vector3(.6f, r.R(.3f, .8f), .9f), r.Pick(new[] { W("c84a3a"), W("3a6ac8"), W("e8e0d0"), W("5aa08a") })); }
            }
            // workbench, toolbox (with the cat), vending machine, plants
            var bench = O + new Vector3(10.6f, 0, 4.5f); m.Block(bench, new Vector3(2, 1, 4), wood, W("a07050")); m.Block(bench + new Vector3(0, 1, -1), new Vector3(.8f, .4f, .6f), W("3a3a48"));
            m.Box(bench + new Vector3(-.4f, 1.6f, .8f), new Vector3(.1f, 1.2f, .1f), trim, 0); m.Box(bench + new Vector3(-.4f, 2.2f, .5f), new Vector3(.4f, .2f, .5f), C.Hex("fff0c0", 5), 0);
            AddL(bench + new Vector3(-1, 2, .5f), C.Hex("ffd0a0"), 7, 2.2f); AddL(peg + new Vector3(0, 1.5f, -2.5f), C.Hex("ffc890"), 8, 2.4f); AddL(O + new Vector3(9.5f, 4, -4), C.Hex("90b0ff"), 9, 2f); AddL(door + new Vector3(0, 2, 1.5f), C.Hex("ff8a50"), 9, 2.2f);
            var tb = O + new Vector3(10.8f, 0, -9); m.Block(tb, new Vector3(1.2f, 1.6f, 1.8f), W("c83a3a"), W("e84a4a")); for (int d = 0; d < 4; d++) m.Box(tb + new Vector3(-.61f, .3f + d * .35f, 0), new Vector3(.02f, .06f, 1.2f), W("e8e0d0"), 0);
            var cat = tb + new Vector3(0, 1.6f, .2f); m.Block(cat, new Vector3(.5f, .3f, .8f), W("e8a060"), W("f0b070")); m.Block(cat + new Vector3(0, 0, .45f), new Vector3(.4f, .36f, .36f), W("e8a060")); m.Box(cat + new Vector3(-.12f, .42f, .52f), new Vector3(.1f, .14f, .06f), W("e8a060"), 0); m.Box(cat + new Vector3(.12f, .42f, .52f), new Vector3(.1f, .14f, .06f), W("e8a060"), 0); m.Beam(cat + new Vector3(.2f, .1f, -.4f), cat + new Vector3(.4f, .1f, -.9f), .1f, W("e8a060"));
            var vend = O + new Vector3(-9, 0, 9.3f); m.Block(vend, new Vector3(1.3f, 2.2f, 1), W("3a8aff"), W("2a2a3a")); m.Box(vend + new Vector3(0, 1.3f, -.51f), new Vector3(.9f, 1.2f, .02f), C.Hex("e8f4ff", 2.5f), 0);
            AddL(vend + new Vector3(0, 1.4f, -1.5f), C.Hex("6aa0ff"), 5, 1);
            for (int k = 0; k < 4; k++) { var p = O + new Vector3(-11 + k * .9f, 0, 9.2f); m.Block(p, new Vector3(.7f, .6f, .7f), W("8a5a4a"), W("3a2a20")); City.I.Tree(m, p + Vector3.up * .6f, .35f + k * .05f, k % 2 == 0, new Rng(k)); }
            // vines over the walls
            for (int k = 0; k < 10; k++) { float x = r.R(-11, 11), d = r.R(1.5f, 5); m.Quad(O + new Vector3(x - .3f, 9 - d, 9.97f), O + new Vector3(x - .3f, 9, 9.97f), O + new Vector3(x + .3f, 9, 9.97f), O + new Vector3(x + .3f, 9 - d, 9.97f), r.P(.5f) ? W("3a7a3a") : W("5aa04a"), false); }
            // posters
            m.QuadUV(O + new Vector3(11.97f, 3.2f, 7), O + new Vector3(11.97f, 5.2f, 7), O + new Vector3(11.97f, 5.2f, 3), O + new Vector3(11.97f, 3.2f, 3), C.Hex("ffffff"), Atlas.Bill(3), false);
            m.QuadUV(O + new Vector3(-1, 3, 9.97f), O + new Vector3(-1, 5, 9.97f), O + new Vector3(2, 5, 9.97f), O + new Vector3(2, 3, 9.97f), C.Hex("ffffff"), Atlas.Bill(7), false);
            // hanging lamps
            for (int k = 0; k < 3; k++) { var p = O + new Vector3(-6 + k * 6, 5.2f, -1 + k); m.Beam(p, p + Vector3.up * 5, .05f, trim); m.Cyl(p + Vector3.down * .3f, .6f, .3f, 6, W("2a2a34"), W("2a2a34")); m.Box(p + Vector3.down * .38f, new Vector3(.6f, .06f, .6f), C.Hex("ffe0b0", 5), 0); AddL(p + Vector3.down * 1, C.Hex("ffd0a0"), 13, 3.2f); }
            // car lift in the corner
            var lift = O + new Vector3(-8, 0, -4); for (int s = -1; s <= 1; s += 2) m.Block(lift + new Vector3(s * 1.4f, 0, 0), new Vector3(.4f, 4, .4f), W("ffd36a"), W("ffd36a")); m.Box(lift + new Vector3(0, 1.5f, 0), new Vector3(3, .15f, 3.6f), W("3a3a48"), 0);
            Lib.Obj("GarageShell", transform, m.Build("garage"), Lib.Solid, true);
            var floorCol = new GameObject("Floor"); floorCol.transform.SetParent(transform, false); var bc = floorCol.AddComponent<BoxCollider>(); bc.center = O + Vector3.down * .5f; bc.size = new Vector3(40, 1, 40);
            // turntable
            var tm = new Mk(); tm.Cyl(Vector3.zero, 3.4f, .3f, 16, W("3a3446"), W("5a5068")); for (int k = 0; k < 24; k++) { float a = k * Mathf.PI / 12; tm.Box(new Vector3(Mathf.Cos(a) * 3.45f, .16f, Mathf.Sin(a) * 3.45f), new Vector3(.2f, .12f, .2f), k % 2 == 0 ? C.Hex("ff4fa0", 5) : C.Hex("3ad6ff", 5), 0); }
            turntable = Lib.Obj("Turntable", transform, tm.Build("turntable"), Lib.Solid, true).transform; turntable.position = O;
            var tc = turntable.gameObject.AddComponent<BoxCollider>(); tc.size = new Vector3(6, .3f, 6); tc.center = new Vector3(0, .15f, 0);
            AddL(O + new Vector3(0, 2, -3), C.Hex("ff4fa0"), 9, 2.2f);
            crewMesh = new Mesh(); crewMesh.MarkDynamic(); Lib.Obj("Crew", transform, crewMesh, Lib.Solid, true);
        }

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            if (on) { LightPool.I.Clear(); foreach (var l in glights) LightPool.I.Add(l.p, l.c, l.r, l.i); }
        }

        void Update()
        {
            t += Time.deltaTime;
            turntable.rotation = Quaternion.Euler(0, t * 14, 0);
            var pl = Player.I;
            if (pl != null && pl.car.rb.isKinematic) { pl.transform.SetPositionAndRotation(CarSpot, Quaternion.Euler(0, t * 14 + 200, 0)); }
            // crew idle
            mk.Clear(); int n = 0;
            Vector3[] spots = { new(-4.5f, 0, -3), new(4.6f, 0, -2), new(-3.5f, 0, 4), new(5.5f, 0, 5.5f), new(0, 0, 6.5f) };
            float[] yaws = { 130, 210, 160, 230, 190 };
            foreach (var c in Crew.All)
            {
                if (!Save.D.CrewUnlocked(c.id)) continue;
                bool sel = Save.D.crew == c.id;
                float bob = Mathf.Floor(Mathf.Repeat(t * 1.5f + n * .37f, 1) * 2) * .04f;
                c.look.Draw(mk, O + spots[n] + Vector3.up * bob, yaws[n], 0, sel && Mathf.Repeat(t, 3) < 1 ? 1 : 0, 0);
                n++;
            }
            crewMesh.Clear(); if (mk.V.Count > 0) { crewMesh.SetVertices(mk.V); crewMesh.SetNormals(mk.N); crewMesh.SetColors(mk.Cl); crewMesh.SetUVs(0, mk.U); crewMesh.SetTriangles(mk.T, 0); crewMesh.RecalculateBounds(); }
        }
    }
}
