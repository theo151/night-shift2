using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    public class Mod
    {
        public string id, name, desc, tag; public int rarity;   // 0 street, 1 chrome, 2 black-market
        public Mod(string id, string name, string tag, int rarity, string desc) { this.id = id; this.name = name; this.tag = tag; this.rarity = rarity; this.desc = desc; }
    }

    public class Stats
    {
        public float grip = 1, drive = 1, top = 1, nitroPower = 1, gravity = 1, hop = 1, nitroTime = 1, nitroGain = 1, crashTol = 1;
        public float heatGain = 1, lose = 1, droneCharge = 1, farePay = 1, fareTime = 1, styleDrift = 1, styleAir = 1, styleSmash = 1, tip = 1;
        public int hull, jobs = 3;
    }

    /// <summary>
    /// The 30 mods and their six tags. Three of a tag unlocks its set bonus. Stats are folded once whenever the loadout
    /// changes; behaviours are checked with Has().
    /// </summary>
    public static class Mods
    {
        public static readonly string[] Tags = { "DRIFT", "AIR", "RAM", "HEAT", "FARE", "NITRO" };
        public static readonly Dictionary<string, string> TagColor = new() { ["DRIFT"] = "ff4fa0", ["AIR"] = "3ad6ff", ["RAM"] = "ff7a3a", ["HEAT"] = "c84cff", ["FARE"] = "ffd36a", ["NITRO"] = "5affb0" };
        public static readonly Dictionary<string, string> SetName = new() { ["DRIFT"] = "DRIFT KING: drifting slowly repairs your hull", ["AIR"] = "SKY PILOT: you can hop once more in mid-air", ["RAM"] = "JUGGERNAUT: +1 hull, and nitro crashes cost nothing", ["HEAT"] = "MOST WANTED: heat stars multiply your style", ["FARE"] = "FIVE STARS: +1 job on the board, jobs pay +20%", ["NITRO"] = "LIGHTSPEED: nitro charges 50% faster" };
        public static readonly List<Mod> All = new()
        {
            new("hot_tyres", "HOT TYRES", "DRIFT", 0, "Drifting charges nitro twice as fast."),
            new("sidewinder", "SIDEWINDER", "DRIFT", 1, "Long drifts end in a slingshot of speed."),
            new("ember", "EMBER TRAIL", "DRIFT", 2, "Drift close to a drone to fry it."),
            new("wax", "GRIP WAX", "DRIFT", 0, "+12% grip. Corners like rails."),
            new("showboat", "SHOWBOAT", "DRIFT", 0, "Drift style x1.5."),
            new("coils", "SPRING COILS", "AIR", 0, "Hops go 35% higher."),
            new("feather", "FEATHERWEIGHT", "AIR", 1, "Gravity -20%. Hang in the air."),
            new("meteor", "METEOR", "AIR", 2, "Big landings send a shockwave that downs drones."),
            new("wings", "STUNT WINGS", "AIR", 0, "Air and spin style x2."),
            new("airbag", "AIRBAG", "AIR", 1, "Shrug off harder crashes (+30% crash tolerance)."),
            new("bullbar", "BULL BAR", "RAM", 0, "Traffic hits never hurt. Smash style +50%."),
            new("wrecking", "WRECKING BALL", "RAM", 1, "Ramming a drone always downs it."),
            new("plating", "ARMOUR PLATING", "RAM", 0, "+1 hull."),
            new("magnet", "SCRAP MAGNET", "RAM", 0, "Every smashed prop drops 3c."),
            new("demo", "DEMOLITION DERBY", "RAM", 1, "Each smash tops up nitro."),
            new("cool", "COOL RUNNING", "HEAT", 0, "Heat rises 30% slower."),
            new("ghost", "GHOST PLATES", "HEAT", 1, "Drones lose your trail twice as fast."),
            new("jammer", "SIGNAL JAMMER", "HEAT", 0, "Drone zaps charge 40% slower."),
            new("outlaw", "OUTLAW", "HEAT", 2, "Jobs pay +15% for every heat star."),
            new("decoy", "DECOY BEACON", "HEAT", 1, "When you take a hit, every drone loses you."),
            new("meter", "METER HACK", "FARE", 0, "Fares pay +30%."),
            new("smooth", "SMOOTH OPERATOR", "FARE", 1, "Double tip if you deliver without a crash."),
            new("talker", "FAST TALKER", "FARE", 0, "+25% time on every job."),
            new("regular", "REGULARS", "FARE", 1, "+1 job on the board."),
            new("charm", "CHARMER", "FARE", 0, "Style during a ride adds +50% to the tip."),
            new("afterburner", "AFTERBURNER", "NITRO", 0, "Nitro burns 50% longer."),
            new("overcharge", "OVERCHARGE", "NITRO", 2, "While nitro burns you are a battering ram."),
            new("recycler", "RECYCLER", "NITRO", 1, "Takedowns refill a third of a nitro charge."),
            new("turbo", "TURBO KIT", "NITRO", 0, "+8% top speed, +10% acceleration."),
            new("capacitor", "BIG CAPACITOR", "NITRO", 0, "Start every district with a full nitro bar."),
        };
        public static Mod Get(string id) { foreach (var m in All) if (m.id == id) return m; return null; }

        public static readonly List<string> owned = new();
        public static Stats Stats { get; private set; } = new();
        public static bool Has(string id) => owned.Contains(id);
        public static int Count(string tag) { int n = 0; foreach (var id in owned) if (Get(id)?.tag == tag) n++; return n; }
        public static bool Set(string tag) => Count(tag) >= 3;

        public static void Reset() { owned.Clear(); Recalc(); }
        public static void Add(string id) { if (!owned.Contains(id)) owned.Add(id); Recalc(); Player.I?.ApplyStats(); }

        public static void Recalc()
        {
            var s = new Stats();
            if (Has("wax")) s.grip *= 1.12f;
            if (Has("turbo")) { s.top *= 1.08f; s.drive *= 1.1f; }
            if (Has("coils")) s.hop *= 1.35f;
            if (Has("feather")) s.gravity *= .8f;
            if (Has("airbag")) s.crashTol *= 1.3f;
            if (Has("plating")) s.hull += 1;
            if (Has("cool")) s.heatGain *= .7f;
            if (Has("ghost")) s.lose *= 2;
            if (Has("jammer")) s.droneCharge *= .6f;
            if (Has("meter")) s.farePay *= 1.3f;
            if (Has("talker")) s.fareTime *= 1.25f;
            if (Has("regular")) s.jobs += 1;
            if (Has("charm")) s.tip *= 1.5f;
            if (Has("afterburner")) s.nitroTime *= 1.5f;
            if (Has("hot_tyres")) s.nitroGain *= 1.4f;
            if (Has("showboat")) s.styleDrift *= 1.5f;
            if (Has("wings")) s.styleAir *= 2;
            if (Has("bullbar")) s.styleSmash *= 1.5f;
            if (Set("RAM")) s.hull += 1;
            if (Set("FARE")) { s.jobs += 1; s.farePay *= 1.2f; }
            if (Set("NITRO")) s.nitroGain *= 1.5f;
            // meta upgrades and crew perks
            s.heatGain *= 1 - .08f * Save.D.Up("heat");
            s.farePay *= 1 + .06f * Save.D.Up("pay");
            s.nitroGain *= 1 + .1f * Save.D.Up("nitro");
            if (Save.D.CrewOn("kiki")) s.lose *= 1.25f;
            if (Save.D.CrewOn("vell")) s.farePay *= 1.1f;
            if (Run.I != null && Run.I.Has("devil")) s.nitroGain *= 2;
            Stats = s;
        }

        /// <summary>Three offers, no duplicates, none owned; rarer tiers deeper into the night and with the Lucky upgrade.</summary>
        public static List<Mod> Offer(Rng r, int n, int depth)
        {
            var pool = new List<Mod>(); foreach (var m in All) if (!owned.Contains(m.id)) pool.Add(m);
            var res = new List<Mod>();
            float rare = .22f + depth * .06f + Save.D.Up("luck") * .06f, epic = .05f + depth * .04f + Save.D.Up("luck") * .03f;
            for (int k = 0; k < n && pool.Count > 0; k++)
            {
                float roll = r.F; int tier = roll < epic ? 2 : roll < epic + rare ? 1 : 0;
                // gently favour tags you already lean into, so builds come together
                var cands = pool.FindAll(m => m.rarity == tier); if (cands.Count == 0) cands = pool;
                Mod pick = null;
                if (owned.Count > 0 && r.P(.45f)) { var lean = cands.FindAll(m => Count(m.tag) > 0); if (lean.Count > 0) pick = r.Pick(lean); }
                pick ??= r.Pick(cands);
                res.Add(pick); pool.Remove(pick);
            }
            return res;
        }
    }
}
