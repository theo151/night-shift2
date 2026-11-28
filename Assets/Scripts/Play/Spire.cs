using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// The finale. A ring plaza around the corp Spire, four shield pylons, and the WARDEN gunship overhead.
    /// Phase 1: smash the pylons (hit them fast, or with nitro) while dodging sweep beams, mortar rings and drones.
    /// Phase 2: the Warden drops to the plaza to recharge — ram its core three times before dawn.
    /// </summary>
    public class Spire : MonoBehaviour
    {
        public static Spire I;
        public static readonly Vector3 Center = new(160, 0, 160);
        public static Vector3 Start => Center + new Vector3(0, 0, -72);
        public class Pylon { public Vector3 p; public GameObject go, shield; public bool down; }
        public readonly List<Pylon> pylons = new();
        Transform warden, core; GameObject beam, tele; readonly List<GameObject> mortars = new(); readonly List<Vector3> mortarAt = new();
        public int coreHits; public bool phase2, landed, active; float atkT, landT, orbit, hitCool;
        public int PylonsLeft { get { int n = 0; foreach (var p in pylons) if (!p.down) n++; return n; } }
        public int DroneWant => !active ? 0 : phase2 ? 3 : 1 + (4 - PylonsLeft) / 2;

        public static void Build(int seed)
        {
            if (I == null) { var go = new GameObject("Spire"); I = go.AddComponent<Spire>(); }
            I.Make(seed);
        }

        void Make(int seed)
        {
            var city = City.I; city.Custom(Theme.Get("corp"), seed); var r = city.R; var root = city.root;
            pylons.Clear(); mortars.Clear(); mortarAt.Clear(); coreHits = 0; phase2 = false; landed = false; active = false;
            foreach (Transform c in transform) Destroy(c.gameObject);
            var m = new Mk();
            // ground: asphalt, plaza rings, ring-road dashes
            Color asphalt = C.Hex("24202e"), tile = C.Hex("6a6a80"), tile2 = C.Hex("5a5a70"), line = C.Hex("e8d8a0");
            m.Quad(new Vector3(-80, 0, -80), new Vector3(-80, 0, 400), new Vector3(400, 0, 400), new Vector3(400, 0, -80), asphalt, false);
            for (int ring = 0; ring < 6; ring++)
            {
                float r0 = 22 + ring * 6, r1 = r0 + 6; int seg = 48;
                for (int k = 0; k < seg; k++)
                {
                    float a0 = k * Mathf.PI * 2 / seg, a1 = (k + 1) * Mathf.PI * 2 / seg;
                    Vector3 P(float rr, float a) => Center + new Vector3(Mathf.Cos(a) * rr, .02f, Mathf.Sin(a) * rr);
                    if (ring < 3) m.Quad(P(r0, a1), P(r1, a1), P(r1, a0), P(r0, a0), ((k + ring) & 1) == 0 ? tile : tile2, false);
                }
            }
            for (int k = 0; k < 64; k += 2) { float a0 = k * Mathf.PI * 2 / 64, a1 = a0 + .05f; Vector3 P(float rr, float a) => Center + new Vector3(Mathf.Cos(a) * rr, .03f, Mathf.Sin(a) * rr); m.Quad(P(62, a1), P(62.3f, a1), P(62.3f, a0), P(62, a0), line, false); }
            Lib.Obj("Plaza", root, m.Build("plaza"), Lib.Solid, false);
            var gc = new GameObject("GroundCol"); gc.transform.SetParent(city.cols, false); var bc = gc.AddComponent<BoxCollider>(); bc.center = Center + Vector3.down * .5f; bc.size = new Vector3(600, 1, 600);

            // the Spire
            var s = new Mk(); Color glass = C.Hex("3a4a7a"), band = C.Hex("ff4fa0", 5), band2 = C.Hex("3ad6ff", 4), stone = C.Hex("4a4a5a");
            s.Cyl(Center, 20, 2, 16, stone, C.Hex("5a5a6a"));
            float y = 2, rad = 15;
            for (int tier = 0; tier < 7; tier++)
            {
                float h = 18 - tier;
                for (int k = 0; k < 8; k++)
                {
                    float a0 = k * Mathf.PI / 4 + Mathf.PI / 8, a1 = a0 + Mathf.PI / 4;
                    Vector3 p0 = Center + new Vector3(Mathf.Cos(a0) * rad, 0, Mathf.Sin(a0) * rad), p1 = Center + new Vector3(Mathf.Cos(a1) * rad, 0, Mathf.Sin(a1) * rad);
                    for (int f = 0; f < Mathf.RoundToInt(h / 3.33f); f++)
                    {
                        float y0 = y + f * 3.33f, y1 = y0 + 3.33f; var rr = Atlas.Facade(2, (k + f + tier) % Atlas.FacVariants);
                        s.QuadUV(p1 + Vector3.up * y0, p1 + Vector3.up * y1, p0 + Vector3.up * y1, p0 + Vector3.up * y0, C.Hex("c8d0ff"), rr, false);
                    }
                }
                y += h; s.Cyl(Center + Vector3.up * y, rad + .4f, .5f, 8, tier % 2 == 0 ? band : band2, C.Hex("2a2a3a"));
                rad -= 1.4f;
            }
            s.Cyl(Center + Vector3.up * y, 2, 30, 6, C.Hex("2a2a3a"), C.Hex("ff4fa0", 6));
            Lib.Obj("SpireTower", root, s.Build("spire"), Lib.Building, true);
            city.Box(Center + Vector3.up * 20, new Vector3(30, 40, 30)); city.Box(Center + Vector3.up * 20, new Vector3(30, 40, 30), 45);
            for (int k = 0; k < 8; k++) LightPool.I.Add(Center + Quaternion.Euler(0, k * 45, 0) * Vector3.forward * 24 + Vector3.up * 3, k % 2 == 0 ? C.Hex("ff4fa0") : C.Hex("3ad6ff"), 16, 2.4f);

            // a ring of towers boxing in the plaza
            var t = new Mk();
            for (int k = 0; k < 20; k++)
            {
                float a = k * Mathf.PI * 2 / 20; var p = Center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 104;
                city.Tower(t, p.x - 11, p.z - 11, p.x + 11, p.z + 11, r.I(6, 16));
            }
            Lib.Obj("Ring", root, t.Build("ringtowers"), Lib.Building, true);
            for (int k = 0; k < 16; k++) { float a = k * Mathf.PI * 2 / 16; city.Box(Center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 92 + Vector3.up * 5, new Vector3(40, 10, 2), -a * Mathf.Rad2Deg + 90); }

            // ramps and lamps around the ring road
            var rm = new Mk();
            for (int k = 0; k < 8; k++) { float a = (k * 45 + 22.5f) * Mathf.Deg2Rad; var p = Center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 72; city.RampPiece(rm, p, -k * 45 - 22.5f + 180, 5, 8, 2); }
            for (int k = 0; k < 24; k++) { float a = k * Mathf.PI * 2 / 24; var p = Center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 84; rm.Box(p + Vector3.up * 3, new Vector3(.2f, 6, .2f), C.Hex("3a3646"), 0); rm.Box(p + Vector3.up * 6.1f, new Vector3(.6f, .2f, .6f), C.Hex("a0e0ff", 5), 0); LightPool.I.Add(p + Vector3.up * 5, C.Hex("a0e0ff"), 12, 1.8f); }
            Lib.Obj("Ramps", root, rm.Build("ramps"), Lib.Toon, true);

            // pylons
            for (int k = 0; k < 4; k++)
            {
                float a = (45 + k * 90) * Mathf.Deg2Rad; var p = Center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 48;
                var pm = new Mk(); pm.Block(Vector3.zero, new Vector3(5, .8f, 5), C.Hex("3a3448"), C.Hex("5a5468"));
                pm.Block(Vector3.up * .8f, new Vector3(1.8f, 10, 1.8f), C.Hex("3ad6ff", 4.5f), C.Hex("c8f8ff", 6));
                for (int q = 0; q < 4; q++) pm.Box(new Vector3(q % 2 == 0 ? -1.2f : 1.2f, 2, q < 2 ? -1.2f : 1.2f), new Vector3(.3f, 4, .3f), C.Hex("2a2a3a"), 0);
                var go = Lib.Obj("Pylon" + k, transform, pm.Build("pylon"), Lib.Toon, true); go.transform.position = p;
                var col = go.AddComponent<BoxCollider>(); col.size = new Vector3(2.4f, 11, 2.4f); col.center = new Vector3(0, 5.5f, 0);
                var sh = new Mk(); for (int q = 0; q < 20; q++) { float b0 = q * Mathf.PI / 10, b1 = b0 + .2f; sh.Quad(new Vector3(Mathf.Cos(b0) * 3.4f, 0, Mathf.Sin(b0) * 3.4f), new Vector3(Mathf.Cos(b0) * 3.4f, 2.4f, Mathf.Sin(b0) * 3.4f), new Vector3(Mathf.Cos(b1) * 3.4f, 2.4f, Mathf.Sin(b1) * 3.4f), new Vector3(Mathf.Cos(b1) * 3.4f, 0, Mathf.Sin(b1) * 3.4f), Color.white, false); }
                var smat = new Material(Lib.Additive); smat.SetColor("_BaseColor", C.Raw(C.Hex("3ad6ff")) * .5f);
                var shield = Lib.Obj("Shield", go.transform, sh.Build("shield"), smat, false); shield.transform.localPosition = Vector3.up * 4;
                LightPool.I.Add(p + Vector3.up * 4, C.Hex("3ad6ff"), 14, 1.6f);
                pylons.Add(new Pylon { p = p, go = go, shield = shield });
            }

            // the Warden
            var w = new Mk(); Color hull = C.Hex("2a2638"), hullT = C.Hex("4a4458"), red = C.Hex("ff2a4a", 6);
            for (int k = 0; k < 6; k++)
            {
                float a0 = k * Mathf.PI / 3, a1 = a0 + Mathf.PI / 3;
                Vector3 o0 = new(Mathf.Cos(a0) * 13, 0, Mathf.Sin(a0) * 13), o1 = new(Mathf.Cos(a1) * 13, 0, Mathf.Sin(a1) * 13);
                w.Quad(o1 + Vector3.up * 1.5f, o1 + Vector3.up * 3, o0 + Vector3.up * 3, o0 + Vector3.up * 1.5f, hull, false);
                w.Tri(Vector3.up * 4, o0 + Vector3.up * 3, o1 + Vector3.up * 3, hullT, false);
                w.Tri(Vector3.up * 1.5f, o1 + Vector3.up * 1.5f, o0 + Vector3.up * 1.5f, C.Mul(hull, .7f), false);
                var mid = (o0 + o1) * .5f; w.Box(mid * 1.02f + Vector3.up * 2.25f, new Vector3(2, .4f, 2), k % 2 == 0 ? red : C.Hex("3a8aff", 5), 0);
                w.Box(mid * .6f + Vector3.up * 4.2f, new Vector3(3, 1.2f, 3), hull, hullT, 0);
            }
            w.Box(Vector3.up * 5.2f, new Vector3(4, 2, 4), hull, C.Hex("ffd36a", 4), 0);
            warden = Lib.Obj("Warden", transform, w.Build("warden"), Lib.Toon, true).transform;
            var cm = new Mk(); cm.Box(Vector3.zero, new Vector3(4, 3, 4), C.Hex("ff2a4a", 6), C.Hex("ffd0d8", 7), 0);
            core = Lib.Obj("Core", warden, cm.Build("core"), Lib.Glow, false).transform; core.localPosition = Vector3.up * .6f;
            warden.position = Center + Vector3.up * 16;

            // telegraphs
            var tm = new Mk(); for (int k = 0; k < 40; k++) tm.Quad(new Vector3(-.5f, .06f, k * 2.2f - 44), new Vector3(-.5f, .06f, k * 2.2f - 43), new Vector3(.5f, .06f, k * 2.2f - 43), new Vector3(.5f, .06f, k * 2.2f - 44), Color.white, false);
            var tmat = new Material(Lib.Glow); tmat.SetColor("_BaseColor", C.Raw(C.Hex("ff2a4a")) * 1.2f);
            tele = Lib.Obj("Telegraph", transform, tm.Build("tele"), tmat, false); tele.SetActive(false);
            var bm = new Mk(); bm.Box(new Vector3(0, 1, 0), new Vector3(2.6f, 2, 90), Color.white, 0);
            var bmat = new Material(Lib.Additive); bmat.SetColor("_BaseColor", C.Raw(C.Hex("ff6a8a")) * 2.5f);
            beam = Lib.Obj("Beam", transform, bm.Build("beam"), bmat, false); beam.SetActive(false);
        }

        public void Cleanup() { active = false; foreach (Transform c in transform) Destroy(c.gameObject); pylons.Clear(); }
        public void Begin() { active = true; atkT = 4; HUD.Banner("THE WARDEN", "Smash the 4 shield pylons. Hit them fast or with nitro."); }

        void Update()
        {
            if (!active || Run.I == null || !Run.I.driving || Player.I == null) return;
            float dt = Time.deltaTime; var pp = Player.I.transform.position; float sp = Player.I.Speed;
            hitCool -= dt;
            // pylons
            foreach (var p in pylons)
            {
                if (p.down) continue;
                p.shield.transform.localRotation = Quaternion.Euler(0, Time.time * 50, 0);
                var d = p.p - pp; d.y = 0;
                if (d.magnitude < 6f && (sp > 17 || Player.I.Nitroing))
                {
                    p.down = true; Destroy(p.go); Fx.I.Boom(p.p + Vector3.up * 4, C.Hex("3ad6ff")); Fx.I.Debris(p.p + Vector3.up * 3, 40, C.Hex("3ad6ff"), C.Hex("2a2a3a"));
                    Juice.HitStop(.12f); PixelCam.I.Shake(1.2f); Juice.Haptic(3); Sfx.Play("boom"); Style.Add("PYLON DOWN", 500, p.p);
                    if (PylonsLeft == 0) { phase2 = true; atkT = 2; HUD.Banner("SHIELDS DOWN", "The Warden is coming down. Ram the core!"); }
                    else HUD.Banner(PylonsLeft + " PYLONS LEFT", "");
                }
            }
            // the Warden moves
            orbit += dt * (phase2 ? 14 : 9);
            Vector3 wantPos;
            if (phase2 && landed) wantPos = Center + Quaternion.Euler(0, orbit * 0, 0) * new Vector3(0, 0, -36) + Vector3.up * 1.2f;
            else wantPos = Center + Quaternion.Euler(0, orbit, 0) * new Vector3(0, 0, 30) + Vector3.up * (phase2 ? 12 : 16);
            warden.position = Vector3.Lerp(warden.position, wantPos, 1 - Mathf.Exp(-dt * (landed ? 3 : 1.2f)));
            warden.rotation = Quaternion.Euler(0, Time.time * 12, 0);
            core.localScale = Vector3.one * (1 + Mathf.Floor(Mathf.Repeat(Time.time * 3, 1) * 2) * .1f);
            // landing windows in phase 2
            if (phase2)
            {
                landT -= dt;
                if (!landed && landT <= 0) { landed = true; landT = 9; HUD.Banner("CORE EXPOSED", "Ram it!"); }
                else if (landed && landT <= 0) { landed = false; landT = 10; }
                if (landed && hitCool <= 0)
                {
                    var d = (warden.position - pp); d.y = 0;
                    if (d.magnitude < 9 && (sp > 15 || Player.I.Nitroing))
                    {
                        coreHits++; hitCool = 1.2f; Sfx.Play("boom", 1, .7f); Fx.I.Boom(warden.position + Vector3.up * 2, C.Hex("ff2a4a")); Juice.HitStop(.15f); PixelCam.I.Shake(1.5f); Sky.I.flash = .8f;
                        Style.Add("CORE HIT", 800, warden.position);
                        Player.I.car.rb.linearVelocity = -d.normalized * 14 + Vector3.up * 6;
                        if (coreHits >= 3) { Win(); return; }
                        landed = false; landT = 8; HUD.Banner((3 - coreHits) + " MORE", "It's buckling!");
                    }
                }
            }
            // attacks
            if (!(phase2 && landed))
            {
                atkT -= dt;
                if (atkT <= 0)
                {
                    atkT = phase2 ? 2.6f : 3.6f;
                    if (Random.value < .55f) StartCoroutine(Sweep(pp + Player.I.Vel * .4f)); else StartCoroutine(Mortar(pp, phase2 ? 5 : 3));
                }
            }
        }

        System.Collections.IEnumerator Sweep(Vector3 at)
        {
            var yaw = Random.Range(0f, 180f); var rot = Quaternion.Euler(0, yaw, 0);
            tele.transform.SetPositionAndRotation(new Vector3(at.x, .02f, at.z), rot); tele.SetActive(true);
            for (float t = 0; t < 1.3f; t += Time.deltaTime) { tele.SetActive(Mathf.Repeat(t * 8, 1) < .7f); yield return null; }
            tele.SetActive(false); Sfx.Play("zap", 1, .5f); beam.transform.SetPositionAndRotation(new Vector3(at.x, 0, at.z), rot); beam.SetActive(true); PixelCam.I.Shake(.6f);
            for (float t = 0; t < .45f; t += Time.deltaTime)
            {
                var rel = Quaternion.Inverse(rot) * (Player.I.transform.position - at);
                if (Mathf.Abs(rel.x) < 1.8f && Mathf.Abs(rel.z) < 45) Player.I.Damage(1, "beam");
                if (Random.value < .5f) Fx.I.Sparks(at + rot * new Vector3(0, .5f, Random.Range(-40f, 40f)), 2, C.Hex("ff6a8a"));
                yield return null;
            }
            beam.SetActive(false);
        }

        System.Collections.IEnumerator Mortar(Vector3 around, int n)
        {
            var spots = new List<GameObject>(); var at = new List<Vector3>();
            for (int k = 0; k < n; k++)
            {
                var p = around + (k == 0 ? Player.I.Vel * .8f : Quaternion.Euler(0, k * 360f / n, 0) * Vector3.forward * 8); p.y = .05f;
                var g = new Mk(); for (int q = 0; q < 16; q++) { float a = q * Mathf.PI / 8, a2 = a + .26f; g.Quad(new Vector3(Mathf.Cos(a) * 4, .06f, Mathf.Sin(a) * 4), new Vector3(Mathf.Cos(a2) * 4, .06f, Mathf.Sin(a2) * 4), new Vector3(Mathf.Cos(a2) * 3.4f, .06f, Mathf.Sin(a2) * 3.4f), new Vector3(Mathf.Cos(a) * 3.4f, .06f, Mathf.Sin(a) * 3.4f), Color.white, false); }
                var mat = new Material(Lib.Glow); mat.SetColor("_BaseColor", C.Raw(C.Hex("ffb03a")) * 1.4f);
                var go = Lib.Obj("Mortar", transform, g.Build("mortar"), mat, false); go.transform.position = p; spots.Add(go); at.Add(p);
            }
            for (float t = 0; t < 1.3f; t += Time.deltaTime) { foreach (var s in spots) s.transform.localScale = Vector3.one * Mathf.Lerp(1.2f, .9f, t / 1.3f); yield return null; }
            foreach (var p in at)
            {
                Fx.I.Boom(p + Vector3.up, C.Hex("ffb03a")); Sfx.Play("boom", .6f);
                var d = Player.I.transform.position - p; d.y = 0; if (d.magnitude < 4) Player.I.Damage(1, "mortar");
            }
            PixelCam.I.Shake(.8f);
            foreach (var s in spots) Destroy(s);
        }

        void Win()
        {
            active = false; tele.SetActive(false); beam.SetActive(false);
            StartCoroutine(Finale());
        }
        System.Collections.IEnumerator Finale()
        {
            for (int k = 0; k < 8; k++) { Fx.I.Boom(warden.position + Random.insideUnitSphere * 8, k % 2 == 0 ? C.Hex("ff2a4a") : C.Hex("ffd36a")); PixelCam.I.Shake(1); yield return new WaitForSeconds(.25f); }
            warden.gameObject.SetActive(false); Fx.I.Confetti(Player.I.transform.position + Vector3.up * 3, 120);
            Drones.I.LoseAll();
            Run.I.Victory();
        }

        public Vector3? Target
        {
            get
            {
                if (phase2) return warden.position;
                float best = 1e9f; Vector3? b = null; var pp = Player.I.transform.position;
                foreach (var p in pylons) if (!p.down) { float d = (p.p - pp).sqrMagnitude; if (d < best) { best = d; b = p.p; } }
                return b;
            }
        }
    }
}
