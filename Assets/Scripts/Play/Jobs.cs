using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// The dispatch board. A few jobs wait around town as light beacons; take one by stopping for the fare (or driving through
    /// a parcel or contract beacon), then deliver before the meter runs out. Fares talk; tips come from style.
    /// </summary>
    public class Jobs : MonoBehaviour
    {
        public static Jobs I;
        public enum Kind { Fare, Parcel, Stunt, Hot }
        public class Job
        {
            public Kind kind; public Vector3 from, to; public int curb; public Peds.Ped ped; public Beacon beacon; public string name; public Look look;
            public float time, timeMax, pay, styleGoal; public bool taken; public int hitsAtStart; public Trait trait;
        }
        public readonly List<Job> board = new(); public Job active;
        public class Ride { public int near, smash, nitro; public float air, drift; }
        public static Ride ride = new();
        readonly List<Beacon> pool = new(); Rng r = new(5); Beacon dest; float refill;
        public static Jobs Create() { var go = new GameObject("Jobs"); I = go.AddComponent<Jobs>(); return I; }

        public static readonly Dictionary<Kind, string> KindCol = new() { [Kind.Fare] = "ffd36a", [Kind.Parcel] = "3ad6ff", [Kind.Stunt] = "ff4fa0", [Kind.Hot] = "ff4a3a" };
        public static readonly Dictionary<Kind, string> KindName = new() { [Kind.Fare] = "FARE", [Kind.Parcel] = "PARCEL", [Kind.Stunt] = "STUNT CONTRACT", [Kind.Hot] = "HOT CARGO" };

        public void Clear()
        {
            foreach (var j in board) { if (j.ped != null) Peds.I.Remove(j.ped); j.beacon?.Off(); }
            board.Clear(); if (active != null) { if (active.ped != null) Peds.I.Remove(active.ped); active = null; }
            dest?.Off(); foreach (var b in pool) b.Off();
        }
        Beacon Get() { foreach (var b in pool) if (!b.on) return b; var nb = Beacon.Make(transform); pool.Add(nb); return nb; }

        public void Fill()
        {
            r = new Rng(Run.I.seed + Run.I.district * 31);
            while (board.Count < Mods.Stats.jobs) AddJob();
        }

        void AddJob()
        {
            var city = City.I; if (city.curbs.Count < 4) return;
            var pp = Player.I.transform.position;
            int ci = -1; for (int t = 0; t < 30; t++) { int k = r.I(0, city.curbs.Count); var d = (city.curbs[k] - pp).magnitude; if (d > 35 && d < 200 && !Taken(k)) { ci = k; break; } }
            if (ci < 0) ci = r.I(0, city.curbs.Count);
            float roll = r.F * (1 + Run.I.theme.fares * .2f);
            var kind = roll < .55f * Run.I.theme.fares ? Kind.Fare : roll < .8f ? Kind.Parcel : roll < .95f ? Kind.Stunt : Kind.Hot;
            if (Run.I.district == 0 && board.Count == 0) kind = Kind.Fare;
            var j = new Job { kind = kind, curb = ci, from = city.curbs[ci] };
            // destination: a curb far away
            int di = ci; for (int t = 0; t < 40; t++) { int k = r.I(0, city.curbs.Count); float d = (city.curbs[k] - j.from).magnitude; if (d > 110 && d < 280) { di = k; break; } }
            j.to = city.curbs[di];
            float dist = (j.to - j.from).magnitude;
            j.timeMax = (dist / 12f + 12) * Mods.Stats.fareTime;
            j.pay = kind switch { Kind.Fare => 34 + dist * .2f, Kind.Parcel => 26 + dist * .17f, Kind.Stunt => 40 + Run.I.district * 12, _ => 70 + dist * .3f } * (1 + Run.I.district * .12f);
            if (kind == Kind.Stunt) { j.styleGoal = 900 + Run.I.district * 250; j.timeMax = 30 * Mods.Stats.fareTime; j.to = j.from; }
            j.beacon = Get(); j.beacon.Show(j.from, C.Hex(KindCol[kind]), kind == Kind.Fare ? 0 : 1);
            if (kind == Kind.Fare)
            {
                j.look = Look.Random(r); j.name = Fares.Name(r);
                var yaw = Quaternion.LookRotation(city.curbOut[ci]).eulerAngles.y;
                j.ped = Peds.I.Stand(j.from, j.look, yaw); j.ped.wave = 1;
                j.trait = Run.I.district == 0 && board.Count == 0 ? null : r.Pick(Trait.All);
            }
            board.Add(j);
        }
        bool Taken(int k) { foreach (var j in board) if (j.curb == k) return true; return false; }

        void Update()
        {
            if (Run.I == null || !Run.I.driving || Run.I.boss || Player.I == null) return;
            var p = Player.I.transform.position; float sp = Player.I.Speed; float dt = Time.deltaTime;
            if (active == null)
            {
                foreach (var j in board)
                {
                    var d = j.from - p; d.y = 0;
                    bool take = j.kind == Kind.Fare ? d.magnitude < 7.5f && sp < 7 : d.magnitude < 5.5f;
                    if (take) { Take(j); break; }
                }
            }
            else Tick(active, p, sp, dt);
            if (board.Count < Mods.Stats.jobs && (refill -= dt) < 0) { refill = 4; AddJob(); }
        }

        void Take(Job j)
        {
            board.Remove(j); active = j; j.taken = true; j.time = j.timeMax; j.beacon.Off(); j.hitsAtStart = Player.I.hull;
            Style.rideStyle = 0; ride = new Ride();
            if (j.trait?.id == "wedding") { j.timeMax *= .5f; j.time = j.timeMax; }
            if (j.trait?.id == "wanted") Run.I.AddHeat(1);
            if (j.ped != null) { Peds.I.Remove(j.ped); j.ped = null; }
            Fx.I.Confetti(j.from + Vector3.up, 12); Juice.Haptic(4); Sfx.Play("pickup");
            if (j.kind == Kind.Fare) { HUD.Talk(j.name.ToUpperInvariant(), Fares.Hello(r), Crew.Face(j.look, "3a2a4a", "", j.name.GetHashCode())); if (j.trait != null) HUD.Banner(j.trait.name, j.trait.rule); }
            else if (j.kind == Kind.Hot) { Run.I.AddHeat(1.5f); HUD.Banner("HOT CARGO", "Corp property. They want it back."); }
            else if (j.kind == Kind.Stunt) HUD.Banner("STUNT CONTRACT", "Earn " + Mathf.RoundToInt(j.styleGoal) + " style before the clock runs out.");
            else HUD.Banner("PARCEL", "Fragile-ish. Drop it at the beacon.");
            if (j.kind != Kind.Stunt) { dest ??= Beacon.Make(transform); dest.Show(j.to, C.Hex("5affb0"), 2); }
        }

        void Tick(Job j, Vector3 p, float sp, float dt)
        {
            j.time -= dt;
            if (j.kind == Kind.Stunt)
            {
                float got = Style.rideStyle + Style.chain * Style.Mult;
                if (got >= j.styleGoal) Complete(j, 1.15f);
                else if (j.time <= 0) Fail(j, "Contract lapsed.");
                return;
            }
            var d = j.to - p; d.y = 0;
            bool arrive = j.kind == Kind.Fare ? d.magnitude < 7.5f && sp < 8 : d.magnitude < 6f;
            if (arrive) { float timeBonus = 1 + Mathf.Clamp01(j.time / j.timeMax) * .5f; Complete(j, timeBonus); }
            else if (j.time <= 0) Fail(j, j.kind == Kind.Fare ? "Your fare bailed out at a red light." : "Too late. Delivery refused.");
        }

        void Complete(Job j, float bonus)
        {
            Style.Bank();
            bool clean = Player.I.hull >= j.hitsAtStart;
            float tip = j.kind == Kind.Fare ? Style.rideStyle / 60f * Mods.Stats.tip * (Mods.Has("smooth") && clean ? 2 : 1) : 0;
            float tm = 1; var t = j.trait?.id;
            if (t == "gambler") tm = clean ? 1 + .5f * ride.near : 1;
            else if (t == "pacifist") tm = ride.smash == 0 && clean ? 1.8f : .5f;
            else if (t == "junkie") tm = 1 + .35f * ride.air;
            else if (t == "wanted" || t == "wedding") tm = 2;
            else if (t == "sick") tm = ride.drift < 1 ? 1.7f : .6f;
            else if (t == "talker") tm = clean ? 1.2f : 1;
            int pay = Mathf.RoundToInt(j.pay * bonus * tm * Run.I.PayMult + tip + (t == "spender" ? 25 * ride.nitro : 0));
            Run.I.Earn(pay, p0(), false); Run.I.jobsDone++;
            Fx.I.Confetti(Player.I.transform.position + Vector3.up * 2, 40); Juice.Haptic(4); PixelCam.I.Shake(.3f); Sfx.Play("pickup", 1, 1.25f);
            if (j.kind == Kind.Fare)
            {
                var look = j.look; var drop = j.to;
                var ped = Peds.I.Stand(drop, look, 0); Boot.I.StartCoroutine(Walk(ped));
                HUD.Talk(j.name.ToUpperInvariant(), Fares.Goodbye(r, bonus > 1.05f || tip > 10) + "  +" + pay + "c", Crew.Face(look, "3a2a4a", "", j.name.GetHashCode()));
            }
            else HUD.Banner(KindName[j.kind] + " DONE", "+" + pay + "c");
            dest?.Off(); active = null; refill = 1.5f;
        }
        Vector3 p0() => Player.I.transform.position;
        System.Collections.IEnumerator Walk(Peds.Ped ped)
        {
            float t = 0; var dir = Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward; ped.yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; ped.wave = 1;
            while (t < 3) { t += Time.deltaTime; ped.p += dir * Time.deltaTime * 1.4f; yield return null; }
            Peds.I.Remove(ped);
        }
        void Fail(Job j, string why)
        {
            HUD.Banner("JOB LOST", why); Juice.Haptic(5); Sfx.Play("hit", .6f, .6f); Run.I.AddHeat(.2f);
            dest?.Off(); active = null; refill = 1;
        }
        public Vector3? Target => active != null ? (active.kind == Kind.Stunt ? (Vector3?)null : active.to) : null;
    }

    /// <summary>A job beacon: a pixel light column with a turning ring of dashes on the ground.</summary>
    public class Beacon : MonoBehaviour
    {
        public bool on; Transform ring; MeshRenderer col; Material mat; Color c;
        public static Beacon Make(Transform parent)
        {
            var go = new GameObject("Beacon"); go.transform.SetParent(parent, false); var b = go.AddComponent<Beacon>();
            var m = new Mk();
            for (int k = 0; k < 4; k++) { float a = k * 90; var d = Quaternion.Euler(0, a, 0); m.At(Vector3.zero, a); m.Quad(new Vector3(-.35f, 0, 0), new Vector3(-.35f, 14, 0), new Vector3(.35f, 14, 0), new Vector3(.35f, 0, 0), Color.white); }
            m.At(Vector3.zero);
            b.mat = new Material(Lib.Additive); b.mat.SetFloat("_Emit", .7f);
            b.col = Lib.Obj("Column", go.transform, m.Build("beam"), b.mat, false).GetComponent<MeshRenderer>();
            var rm = new Mk(); for (int k = 0; k < 12; k++) { float a = k * 30 * Mathf.Deg2Rad, a2 = a + .3f; float R = 3.2f; rm.Quad(new Vector3(Mathf.Cos(a) * R, .05f, Mathf.Sin(a) * R), new Vector3(Mathf.Cos(a2) * R, .05f, Mathf.Sin(a2) * R), new Vector3(Mathf.Cos(a2) * (R - .5f), .05f, Mathf.Sin(a2) * (R - .5f)), new Vector3(Mathf.Cos(a) * (R - .5f), .05f, Mathf.Sin(a) * (R - .5f)), Color.white, false); }
            var rmat = new Material(Lib.Glow);
            b.ring = Lib.Obj("Ring", go.transform, rm.Build("ring"), rmat, false).transform;
            go.SetActive(false); return b;
        }
        public void Show(Vector3 p, Color color, int style)
        {
            on = true; gameObject.SetActive(true); transform.position = p + Vector3.up * .02f; c = color;
            var raw = C.Raw(color); mat.SetColor("_BaseColor", raw * .55f);
            ring.GetComponent<MeshRenderer>().material.SetColor("_BaseColor", raw * (style == 2 ? 1.4f : 1));
            transform.localScale = style == 2 ? new Vector3(1.4f, 1, 1.4f) : Vector3.one;
        }
        public void Off() { on = false; if (this != null) gameObject.SetActive(false); }
        void Update() { ring.localRotation = Quaternion.Euler(0, Time.time * 60, 0); float s = 1 + Mathf.Floor(Mathf.Repeat(Time.time * 2, 1) * 3) * .06f; ring.localScale = new Vector3(s, 1, s); }
    }
}
