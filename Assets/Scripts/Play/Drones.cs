using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Corp hunter drones. One per heat star. They tail you, dip low and charge a zap (a red ring on the street shows where it
    /// will land — keep moving). While they dip they are vulnerable: ram them, hop into them, or nitro through them.
    /// Break line of sight or outrun them long enough and they lose your trail.
    /// </summary>
    public class Drones : MonoBehaviour
    {
        public static Drones I;
        public class Drone
        {
            public Transform t, rotor; public Vector3 p, v, lock_; public float charge, cool, lost, orbit, hp = 1, bob; public bool low, gone, leaving; public int state; public GameObject ring;
        }
        public readonly List<Drone> drones = new(); Mesh body, rotor, ringMesh; Material ringMat; float spawnT;
        public int Hunting { get { int n = 0; foreach (var d in drones) if (!d.leaving) n++; return n; } }

        public static Drones Create() { var go = new GameObject("Drones"); I = go.AddComponent<Drones>(); I.BuildMeshes(); return I; }
        void BuildMeshes()
        {
            var m = new Mk(); Color shell = C.Hex("2a2a38"), plate = C.Hex("e8e4f0"), red = C.Hex("ff2a4a", 5), eye = C.Hex("ff3a5a", 6);
            m.Box(new Vector3(0, 0, 0), new Vector3(1.6f, .5f, 1.6f), shell, plate, 0);
            m.Box(new Vector3(0, -.35f, .3f), new Vector3(.6f, .3f, .7f), shell, shell, 0);
            m.Box(new Vector3(0, -.35f, .66f), new Vector3(.3f, .16f, .04f), eye, 0);
            for (int k = 0; k < 4; k++) { var d = Quaternion.Euler(0, 45 + k * 90, 0) * Vector3.forward; m.Beam(d * .5f, d * 1.3f, .14f, shell); m.Box(d * 1.3f + Vector3.up * .1f, new Vector3(.24f, .2f, .24f), k % 2 == 0 ? red : C.Hex("3a8aff", 5), 0); }
            m.Box(new Vector3(0, .3f, 0), new Vector3(.5f, .12f, .5f), C.Hex("ffd36a", 3), 0);
            body = m.Build("drone");
            var rm = new Mk(); for (int k = 0; k < 4; k++) { var d = Quaternion.Euler(0, 45 + k * 90, 0) * Vector3.forward * 1.3f; rm.Box(d + Vector3.up * .25f, new Vector3(.9f, .03f, .12f), C.Hex("8a8aa0"), 0); }
            rotor = rm.Build("rotors");
            var g = new Mk(); for (int k = 0; k < 16; k++) { float a = k * Mathf.PI / 8, a2 = a + .26f; g.Quad(new Vector3(Mathf.Cos(a) * 4, .06f, Mathf.Sin(a) * 4), new Vector3(Mathf.Cos(a2) * 4, .06f, Mathf.Sin(a2) * 4), new Vector3(Mathf.Cos(a2) * 3.5f, .06f, Mathf.Sin(a2) * 3.5f), new Vector3(Mathf.Cos(a) * 3.5f, .06f, Mathf.Sin(a) * 3.5f), Color.white, false); }
            ringMesh = g.Build("zapring"); ringMat = new Material(Lib.Glow); ringMat.SetColor("_BaseColor", C.Raw(C.Hex("ff2a4a")) * 1.4f);
        }

        public void Clear() { foreach (var d in drones) if (d.t != null) Destroy(d.t.gameObject); drones.Clear(); }

        public Drone Spawn(Vector3 near)
        {
            var d = new Drone();
            var go = Lib.Obj("Drone", transform, body, Lib.Xray, true); go.layer = 9; d.t = go.transform;
            d.rotor = Lib.Obj("Rotor", d.t, rotor, Lib.Toon, false).transform;
            d.ring = Lib.Obj("ZapRing", transform, ringMesh, ringMat, false); d.ring.SetActive(false);
            var dir = Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward;
            d.p = near + dir * 45 + Vector3.up * 14; d.orbit = Random.Range(0, 360); d.cool = Random.Range(1.5f, 3f);
            d.t.position = d.p; drones.Add(d);
            return d;
        }

        public void LoseAll() { foreach (var d in drones) d.leaving = true; }
        public void Shockwave(Vector3 p, float r) { foreach (var d in drones.ToArray()) if (!d.gone && (d.p - p).magnitude < r) Kill(d); }

        void Kill(Drone d)
        {
            if (d.gone) return; d.gone = true;
            Fx.I.Boom(d.p, C.Hex("ff2a4a")); Events.Takedown(d.p);
            Destroy(d.t.gameObject); Destroy(d.ring); drones.Remove(d);
        }

        void Update()
        {
            if (Run.I == null || Player.I == null || !Run.I.driving) { foreach (var d in drones) d.ring?.SetActive(false); return; }
            float dt = Time.deltaTime; var pp = Player.I.transform.position; var pv = Player.I.Vel;
            // keep one drone per heat star
            int want = Run.I.boss ? Spire.I.DroneWant : Run.I.HeatLevel + (Run.I.curfew ? 1 : 0) + (Run.I.Has("owl") && Run.I.HeatLevel > 0 ? 1 : 0);
            if (Hunting < want && (spawnT -= dt) < 0) { spawnT = 2.5f; Spawn(pp); HUD.Pop("DRONE!", pp + Vector3.up * 3, 1); }
            foreach (var d in drones.ToArray())
            {
                if (d.gone) continue;
                d.bob += dt;
                if (d.leaving)
                {
                    d.p += (Vector3.up * 10 + (d.p - pp).normalized * 8) * dt; d.t.position = d.p; d.ring.SetActive(false);
                    if (d.p.y > 40) { Destroy(d.t.gameObject); Destroy(d.ring); drones.Remove(d); }
                    continue;
                }
                // tracking: blocked line of sight or distance makes them lose you
                var to = pp - d.p; float dist = to.magnitude;
                bool sees = dist < 70 && !Physics.Raycast(d.p, to.normalized, dist - 2, ~((1 << 8) | (1 << 9)), QueryTriggerInteraction.Ignore);
                d.lost = sees ? Mathf.Max(0, d.lost - dt * 2) : d.lost + dt * Mods.Stats.lose;
                if (d.lost > 5 && !Run.I.boss) { d.leaving = true; HUD.Pop("LOST 'EM", pp + Vector3.up * 3, 1); Run.I.AddHeat(-.15f); continue; }
                // movement: orbit behind and above the cab, dipping low to charge
                d.orbit += dt * 40;
                var behind = -pv.normalized; if (pv.sqrMagnitude < 4) behind = Quaternion.Euler(0, d.orbit, 0) * Vector3.forward;
                float alt = d.state == 1 ? 2.1f : 5 + Mathf.Sin(d.bob * 2) * .4f;
                var tgt = pp + behind * 7 + Quaternion.Euler(0, d.orbit, 0) * Vector3.right * 3 + Vector3.up * alt;
                if (d.state == 1) tgt = d.lock_ + Vector3.up * alt + (d.p - d.lock_).normalized * 4;
                float maxSp = Mathf.Max(24, Player.I.Speed * 1.08f);
                d.v = Vector3.MoveTowards(d.v, Vector3.ClampMagnitude((tgt - d.p) * 2.2f, maxSp), dt * 40);
                d.p += d.v * dt; d.t.position = d.p;
                d.t.rotation = Quaternion.Euler(Mathf.Clamp(d.v.z * 1.5f, -20, 20), Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, Mathf.Clamp(-d.v.x * 1.5f, -20, 20));
                d.rotor.localRotation = Quaternion.Euler(0, Time.time * 900, 0);
                d.low = d.state == 1 && d.p.y < 3.2f;
                // attack cycle
                if (d.state == 0)
                {
                    d.cool -= dt;
                    if (d.cool <= 0 && dist < 26) { d.state = 1; d.charge = 1.25f / Mods.Stats.droneCharge; d.lock_ = pp + pv * .5f; d.lock_.y = pp.y - .85f; d.ring.SetActive(true); Sfx.Play("charge", .5f); }
                }
                else
                {
                    d.charge -= dt;
                    float k = Mathf.Clamp01(d.charge * Mods.Stats.droneCharge / 1.25f);
                    d.ring.transform.position = d.lock_ + Vector3.up * .05f; d.ring.transform.localScale = Vector3.one * Mathf.Lerp(.35f, 1.1f, k);
                    if (d.charge <= 0)
                    {
                        d.state = 0; d.cool = Random.Range(2.2f, 3.6f); d.ring.SetActive(false);
                        Fx.I.Ring(d.lock_ + Vector3.up * .2f, 4, C.Hex("ff2a4a")); Sfx.Play("zap", .7f); Fx.I.Sparks(d.lock_ + Vector3.up, 10, C.Hex("ff2a4a"));
                        var hit = pp - d.lock_; hit.y = 0; if (hit.magnitude < 3.6f) Player.I.Damage(1, "drone");
                    }
                }
                // contact: takedowns
                var rel = d.p - (pp + Vector3.up * .4f);
                bool ember = Mods.Has("ember") && Player.I.car.drifting && rel.magnitude < 6.5f && d.low;
                if (rel.magnitude < 2.6f || ember)
                {
                    bool canKill = d.low || Player.I.Nitroing || Mods.Has("wrecking") || Player.I.car.grounded == 0 || ember;
                    if (canKill) Kill(d);
                    else { d.v += Vector3.up * 14 + rel.normalized * 6; }
                }
            }
        }
    }
}
