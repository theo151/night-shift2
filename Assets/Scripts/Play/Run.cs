using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>Gameplay events: style, heat and mods all listen here.</summary>
    public static class Events
    {
        public static void Nitro() { Jobs.ride.nitro++; }
        public static void Damaged(string why)
        {
            Style.Drop();
            if (Mods.Has("decoy")) Drones.I?.LoseAll();
            Run.I?.Radio(Crew.OnShift.radio, .3f);
        }
        public static void Landed(float air, float spin)
        {
            float s = Mods.Stats.styleAir; int spins = Mathf.FloorToInt((spin + 40) / 360);
            Style.Add(spins > 0 ? (spins > 1 ? spins + "x SPIN" : "SPIN") : air > 1.3f ? "BIG AIR" : "AIR", (air * 110 + spins * 260) * s, Player.I.transform.position);
            if (Mods.Has("meteor") && air > 1) { Drones.I?.Shockwave(Player.I.transform.position, 14); Fx.I.Ring(Player.I.transform.position, 6, C.Hex("3ad6ff")); }
            Player.I.AddNitro(.04f * air); Jobs.ride.air += air;
        }
        public static void NearMiss(Vector3 p) { Jobs.ride.near++; Sfx.Play("whoosh"); Style.Add("NEAR MISS", 90, p); Player.I.AddNitro(.05f); Juice.Haptic(1); }
        public static void Bump(float imp) { }
        public static void Launch() { Style.Add("LAUNCH", 40, Player.I.transform.position); Sfx.Play("whoosh", 1, .7f); }
        public static void Crash() { Run.I?.AddHeat(.1f); }
        public static void Dodge(Vector3 p) { }
        public static void TrafficHit(Vector3 p, float speed)
        {
            Style.Add("SLAM", 60 * Mods.Stats.styleSmash, p); Sfx.Play("smash", 1, .8f); Run.I?.AddHeat(.12f); PixelCam.I.Shake(.5f); Juice.Haptic(2);
            if (!Mods.Has("bullbar") && !(Mods.Has("overcharge") && Player.I.Nitroing) && speed > 26 * Mods.Stats.crashTol) Player.I.Damage(1, "traffic");
            if (Mods.Has("demo")) Player.I.AddNitro(.08f);
        }
        public static void Smash(Prop p)
        {
            Style.Add(p.kind == "tree" ? "TIMBER" : p.kind == "stall" ? "SORRY, AUNTIE" : p.kind == "car" ? "FENDER BENDER" : "SMASH", 22 * Mods.Stats.styleSmash, p.p);
            Run.I?.AddHeat(.035f); Jobs.ride.smash++; Sfx.Play("smash", .55f, 1.2f);
            if (Mods.Has("magnet")) Run.I?.Earn(3, p.p, false);
            if (Mods.Has("demo")) Player.I.AddNitro(.05f);
        }
        public static void Takedown(Vector3 p)
        {
            Style.Add("TAKEDOWN", 260, p); Sfx.Play("boom"); Run.I?.AddHeat(-.3f); Run.I.takedowns++; Save.D.totalTakedowns++;
            Run.I?.Earn(Run.I.Has("blood") ? 40 : 12, p, false);
            if (Mods.Has("recycler")) Player.I.AddNitro(.34f);
            Juice.HitStop(.06f); PixelCam.I.Shake(.6f); Juice.Haptic(3);
        }
    }

    /// <summary>Style chains: tricks stack into a chain with a growing multiplier; the chain banks after a breather.</summary>
    public static class Style
    {
        public static float chain, idle; public static int links; public static string last = ""; public static float total, rideStyle;
        public static float Mult => Mathf.Min(6, 1 + links / 3 * .5f) * (Mods.Set("HEAT") && Run.I != null ? 1 + Run.I.HeatLevel * .2f : 1);
        public static void Reset() { chain = 0; links = 0; idle = 0; total = 0; rideStyle = 0; last = ""; }
        public static void Add(string label, float pts, Vector3 at)
        {
            if (Run.I == null || !Run.I.driving) return;
            chain += pts; links++; idle = 0; last = label;
            HUD.Pop(label, at, pts >= 200 ? 2 : pts >= 60 ? 1 : 0);
        }
        public static void Tick(float dt, bool drifting, float speed)
        {
            if (drifting && speed > 10)
            {
                float k = dt * 70 * Mods.Stats.styleDrift * Mathf.Clamp01((speed - 10) / 12 + .4f);
                chain += k; idle = 0; if (last != "DRIFT") { last = "DRIFT"; links++; }
                Player.I.AddNitro(dt * .05f * (Mods.Has("hot_tyres") ? 2 : 1));
                if (Mods.Set("DRIFT")) Run.I.driftHeal += dt;
                Jobs.ride.drift += dt;
            }
            else idle += dt;
            if (chain > 0 && idle > 2.4f) Bank();
        }
        public static void Bank()
        {
            float v = chain * Mult; total += v; rideStyle += v;
            if (v > 30) { Run.I?.Earn(Mathf.RoundToInt(v / 45f), Player.I.transform.position, true); Player.I.AddNitro(v / 2200f); HUD.Banked(Mathf.RoundToInt(v)); }
            chain = 0; links = 0; last = "";
        }
        public static void Drop() { if (chain > 0) HUD.Dropped(); chain = 0; links = 0; last = ""; }
    }

    /// <summary>
    /// One night's run: five districts and the Spire. Each district is a shift: fill the quota with jobs before curfew,
    /// then reach the gate. Heat climbs and corp drones hunt you. Between districts you pick a mod, visit the pit and choose
    /// where to go next. A wreck ends the night; Scrap and Rep come home with you.
    /// </summary>
    public class Run : MonoBehaviour
    {
        public static Run I;
        public int seed, district = -1, cred, earned, quota, takedowns, jobsDone, rerolls, curfewLate; public float clock, clockMax, heat, styleBest;
        public bool driving, curfew, quotaMet, boss, over; public float driftHeal, trafficSpeed = 1, LitWindows = .45f;
        public Theme theme; public string weather = "dusk"; public Rng r;
        public readonly List<string> route = new();
        public Vector3 gate; public int scrapEarned, repEarned; readonly List<int> visitedSalesman = new();
        public const int Districts = 5;
        static readonly string[] MoodByDepth = { "dusk", "blue", "night", "rain", "storm" };
        public int HeatLevel => Mathf.Clamp(Mathf.FloorToInt(heat), 0, 5);

        public static Run Begin()
        {
            if (I != null) Destroy(I.gameObject);
            var go = new GameObject("Run"); I = go.AddComponent<Run>();
            I.seed = Random.Range(1, 1 << 30); I.r = new Rng(I.seed);
            Mods.Reset(); Style.Reset();
            I.rerolls = 1 + Save.D.Up("reroll"); I.cred = 60 * Save.D.Up("float");
            if (Save.D.CrewOn("nana")) { var offer = Mods.Offer(I.r, 1, 0); if (offer.Count > 0) Mods.Add(offer[0].id); }
            Save.D.runs++; Save.Write();
            return I;
        }

        // ------------------------------------------------------------------------------------- districts
        public void StartDistrict(Theme t, string mood)
        {
            district++; theme = t; weather = t.mood != null && district < 3 ? t.mood : mood; route.Add(t.key);
            boss = district >= Districts;
            earned = 0; curfew = false; quotaMet = false; over = false; heat = 0; driftHeal = 0;
            quota = Mathf.RoundToInt((110 + district * 65) * (Has("dice") ? 1.25f : 1)); clockMax = clock = 160 + (Has("owl") ? 40 : 0);
            LitWindows = mood == "dusk" ? .3f : mood == "blue" ? .45f : .6f;
            trafficSpeed = 1 + district * .06f;
            Style.Reset();
            UIRoot.I.Loading(boss ? "THE SPIRE" : t.name, boss ? "Bring down the Warden before dawn." : t.tag);
            StartCoroutine(Load());
        }

        System.Collections.IEnumerator Load()
        {
            yield return null; yield return null;
            Sky.I.Set(boss ? "spire" : weather, 0);
            Drones.I.Clear(); Jobs.I.Clear(); Traffic.I.Clear(); Peds.I.Clear();
            if (boss) { Spire.Build(r.I(0, 1 << 20)); }
            else
            {
                Spire.I?.Cleanup(); Atmos.I.Clear();
                City.I.Build(theme, r.I(0, 1 << 20));
                Atmos.I.Build(City.I, theme, r.I(0, 99999));
                Traffic.I.Spawn(theme.wild ? 8 : 22 + district * 3, r); Peds.I.Spawn(theme.wild ? 6 : 80, r);
            }
            // start on a road near a corner, facing in
            var start = boss ? Spire.Start : City.Node(1, 1) + new Vector3(City.P * .5f, 0, -City.LANE);
            Player.I.Place(start, boss ? 0 : 90);
            Player.I.car.frozen = true; Player.I.control = true; Player.I.ApplyStats(); pitRepaired = false;
            PixelCam.I.ppu = boss ? 5 : 6;
            Player.I.nitro = Mods.Has("capacitor") || Save.D.CrewOn("soo") ? 1 : Mathf.Max(Player.I.nitro, .34f);
            PixelCam.I.focus = Player.I.transform.position;
            if (!boss)
            {
                // the gate: the far side of town
                gate = City.Node(City.I.N - 1, City.I.N - 1) + new Vector3(r.P(.5f) ? City.P * .5f : 0, 0, 0);
                gate = City.Node(r.I(City.I.N - 2, City.I.N), r.I(City.I.N - 2, City.I.N)) + new Vector3(City.P * .5f, 0, 0);
                gate.x = Mathf.Min(gate.x, City.I.Size - City.P * .5f);
                Gate.I.Place(gate);
                Jobs.I.Fill();
            }
            else Gate.I.Hide();
            yield return null;
            UIRoot.I.Loaded();
            UIRoot.I.Scene(Story.Before[Mathf.Min(district, Story.Before.Length - 1)], () => UIRoot.I.Brief(this));
        }

        public bool pitRepaired;
        public void Go() { Player.I.car.frozen = false; driving = true; Time.timeScale = 1; if (boss) Spire.I.Begin(); else Radio(Crew.OnShift.hello, 1); }

        void Update()
        {
            if (!driving || over) return;
            float dt = Time.deltaTime;
            if (!boss)
            {
                clock -= dt;
                if (clock <= 0 && !curfew) { curfew = true; clock = 0; heat = Mathf.Max(heat, 4.5f); Gate.I.Open(); HUD.Banner("CURFEW", "Heat maxed. Get to the gate!"); Sfx.Play("charge", 1, .6f); Juice.Haptic(3); }
                float gain = .011f * (1 + district * .25f) * theme.heat * Mods.Stats.heatGain;
                heat = Mathf.Min(5.99f, heat + gain * dt);
                if (Drones.I.Hunting == 0 && heat > Mathf.Floor(heat) && !Has("blood")) heat = Mathf.Max(Mathf.Floor(heat) * .999f, heat - .02f * Mods.Stats.lose * dt);
                // the gate
                if ((quotaMet || curfew) && Gate.I.Reached(Player.I.transform.position)) EndDistrict();
            }
            Style.Tick(dt, Player.I.car.drifting && Player.I.car.grounded >= 2, Player.I.Speed);
            if (driftHeal > 12) { driftHeal = 0; if (Player.I.hull < Player.I.hullMax) { Player.I.Repair(1); HUD.Pop("REPAIRED", Player.I.transform.position, 1); } }
            SmashProps();
        }

        void SmashProps()
        {
            if (City.I == null || boss) return;
            var p = Player.I.transform.position; float sp = Player.I.Speed; if (sp < 3.5f) return;
            foreach (var pr in City.I.PropsNear(p))
            {
                if (!pr.alive || !pr.smash) continue;
                var d = pr.p - p; d.y = 0; if (d.magnitude > pr.r + 1.1f) continue;
                pr.alive = false; City.I.RebuildProps(pr.block);
                Fx.I.Debris(pr.p + Vector3.up * .8f, 18, pr.a, pr.b); Fx.I.Dust(pr.p, 6);
                var v = Player.I.car.rb.linearVelocity; Player.I.car.rb.linearVelocity = v * (Mods.Has("overcharge") && Player.I.Nitroing ? 1 : pr.drag);
                PixelCam.I.Shake(.2f); Juice.Haptic(1);
                Events.Smash(pr);
            }
        }

        public void AddHeat(float h) { if (!boss && driving) heat = Mathf.Clamp(heat + h * Mods.Stats.heatGain, 0, 5.99f); }

        public void Earn(int c, Vector3 at, bool fromStyle)
        {
            if (c <= 0) return;
            cred += c; earned += c; Sfx.Play("coin", .5f, fromStyle ? 1.2f : 1);
            HUD.Cash(c, at);
            if (!quotaMet && !boss && earned >= quota) { quotaMet = true; Gate.I.Open(); Sfx.Play("chime"); HUD.Banner("QUOTA MET", "The gate is open. Keep earning or head out."); Juice.Haptic(4); Radio(Crew.OnShift.radio, 1); }
        }
        public float PayMult => Mods.Stats.farePay * (Mods.Has("outlaw") ? 1 + .15f * HeatLevel : 1) * (Has("glass") ? 1.5f : 1);

        public void Radio(string[] lines, float chance)
        {
            if (lines == null || lines.Length == 0 || Random.value > chance) return;
            HUD.Radio(Crew.OnShift, lines[Random.Range(0, lines.Length)]);
        }

        // ------------------------------------------------------------------------------------- transitions
        public void EndDistrict()
        {
            driving = false; Style.Bank(); Player.I.control = false; Player.I.car.frozen = true;
            bool late = !quotaMet; if (late) curfewLate++;
            Fx.I.Confetti(Player.I.transform.position + Vector3.up * 2, 60);
            Save.D.bestDistrict = Mathf.Max(Save.D.bestDistrict, district + 1); Save.Write();
            if (skipPick) { skipPick = false; AfterPick(); return; }
            var offer = Mods.Offer(r, dice ? 4 : late ? 2 : 3, district + (dice ? 3 : 0)); dice = false;
            UIRoot.I.ModPick(this, offer, late);
        }

        // ------------------------------------------------------------------------------------- the Salesman's deals
        public readonly List<string> deals = new(); bool skipPick, dice;
        public bool Has(string deal) => deals.Contains(deal);
        public void TakeDeal(string id)
        {
            deals.Add(id);
            if (id == "skin") { Player.I.ApplyStats(); Player.I.hull = Player.I.hullMax; skipPick = true; }
            if (id == "dice") dice = true;
            Mods.Recalc(); Player.I.ApplyStats();
        }

        public void AfterPick()
        {
            if ((district == 0 || district == 2 || district == 3) && !visitedSalesman.Contains(district)) { visitedSalesman.Add(district); UIRoot.I.Salesman(this, AfterPick); return; }
            if (district + 1 >= Districts) { UIRoot.I.Pit(this, new List<(Theme, string)> { (null, "spire") }); return; }
            var opts = new List<(Theme, string)>();
            var pool = new List<Theme>(Theme.All); pool.RemoveAll(t => route.Contains(t.key) && pool.Count > 2);
            for (int k = 0; k < 2 && pool.Count > 0; k++) { var t = r.Pick(pool); pool.Remove(t); opts.Add((t, MoodByDepth[Mathf.Min(district + 1, 4)])); }
            UIRoot.I.Pit(this, opts);
        }

        public void Choose(Theme t, string mood)
        {
            if (t == null) StartDistrict(Theme.Get("corp"), "spire");
            else StartDistrict(t, mood);
        }

        public void Wrecked(string why)
        {
            if (over) return; over = true; driving = false;
            Player.I.control = false; Fx.I.Boom(Player.I.transform.position, C.Hex("ff4fa0")); PixelCam.I.Shake(1.5f);
            Time.timeScale = .3f;
            Radio(Crew.OnShift.wreck, 1);
            Invoke(nameof(ShowWreck), .9f);
        }
        void ShowWreck() { Time.timeScale = 1; Finish(false); }

        public void Victory()
        {
            over = true; driving = false; Player.I.control = false; Sky.I.Set("dawn", 4);
            Radio(Crew.OnShift.win, 1);
            Invoke(nameof(ShowWin), 3.5f);
        }
        void ShowWin() { UIRoot.I.Scene(Story.Ending, () => Finish(true)); }

        void Finish(bool won)
        {
            Style.Bank();
            scrapEarned = cred / 6 + takedowns * 4 + (district + (won ? 2 : 0)) * 12 + (won ? 80 : 0);
            repEarned = district * 3 + jobsDone * 2 + (won ? 25 : 0);
            Save.D.scrap += scrapEarned; Save.D.rep += repEarned; Save.D.bestCred = Mathf.Max(Save.D.bestCred, cred);
            if (won) Save.D.wins++;
            Save.Write();
            Drones.I.Clear();
            UIRoot.I.Results(this, won);
        }
    }

    /// <summary>The district exit: a neon toll arch that stays shuttered until the quota is met (or curfew hits).</summary>
    public class Gate : MonoBehaviour
    {
        public static Gate I; GameObject shut, open; Vector3 at; bool isOpen;
        public static Gate Create()
        {
            var go = new GameObject("Gate"); I = go.AddComponent<Gate>();
            var m = new Mk(); Color frame = C.Hex("2a2236"), neon = C.Hex("ff4fa0", 5), sign = C.Hex("ffd36a", 4);
            for (int s = -1; s <= 1; s += 2) { m.Block(new Vector3(s * 7.6f, 0, 0), new Vector3(1.2f, 8, 1.6f), frame, frame); m.Box(new Vector3(s * 7f, 4, -.82f), new Vector3(.2f, 7.6f, .05f), neon, 0); }
            m.Box(new Vector3(0, 8.6f, 0), new Vector3(16.4f, 1.4f, 1.6f), frame, 0); m.Box(new Vector3(0, 8.6f, -.82f), new Vector3(14, .3f, .05f), sign, 0);
            m.QuadUV(new Vector3(-3, 8.1f, -.84f), new Vector3(-3, 9.1f, -.84f), new Vector3(3, 9.1f, -.84f), new Vector3(3, 8.1f, -.84f), C.Glow(C.Hex("ffd36a"), 0), Atlas.HSign(6), true);
            Lib.Obj("Arch", go.transform, m.Build("gate"), Lib.Solid, true);
            var sm = new Mk(); for (int y = 0; y < 8; y++) sm.Box(new Vector3(0, y + .5f, 0), new Vector3(14, .9f, .3f), C.Hex("7a7a8a"), C.Hex("9a9aaa"), 0);
            sm.Box(new Vector3(0, 4, -.2f), new Vector3(3, 1, .05f), C.Hex("ff3050", 4), 0);
            I.shut = Lib.Obj("Shutter", go.transform, sm.Build("shutter"), Lib.Solid, true);
            var col = I.shut.AddComponent<BoxCollider>(); col.size = new Vector3(14, 8, .4f); col.center = new Vector3(0, 4, 0);
            var om = new Mk(); for (int k = 0; k < 3; k++) om.Box(new Vector3(0, .05f, -3 + k * 3), new Vector3(10, .04f, .8f), C.Hex("5affb0", 4), 0);
            I.open = Lib.Obj("OpenFloor", go.transform, om.Build("gatefloor"), Lib.Solid, false);
            return I;
        }
        public void Place(Vector3 p) { at = p; transform.position = p; transform.localScale = new Vector3(City.ROAD / 14f, 1, 1); transform.rotation = Quaternion.Euler(0, 90, 0); gameObject.SetActive(true); isOpen = false; shut.SetActive(true); open.SetActive(false); LightPool.I.Add(p + Vector3.up * 6, C.Hex("ff4fa0"), 16, 1.4f); }
        public void Hide() => gameObject.SetActive(false);
        public void Open() { if (isOpen) return; isOpen = true; Sfx.Play("chime", 1, 1.3f); shut.SetActive(false); open.SetActive(true); Fx.I.Sparks(at + Vector3.up * 4, 30, C.Hex("5affb0")); LightPool.I.Add(at + Vector3.up * 2, C.Hex("5affb0"), 14, 1.6f); }
        public bool Reached(Vector3 p) { var d = p - at; d.y = 0; return isOpen && d.magnitude < 6; }
        public Vector3 Pos => at;
        public bool IsOpen => isOpen;
    }
}
