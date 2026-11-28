using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    [Serializable]
    public class SaveData
    {
        public int scrap, rep, runs, wins, bestDistrict, bestCred, totalTakedowns;
        public List<string> upKeys = new(); public List<int> upVals = new();
        public List<string> seenTalk = new();
        public string chassis = "kei", crew = "moss";
        public bool haptics = true, music = true, tutorial; public int view = 1, angle = 0;

        public int Up(string k) { int i = upKeys.IndexOf(k); return i < 0 ? 0 : upVals[i]; }
        public void SetUp(string k, int v) { int i = upKeys.IndexOf(k); if (i < 0) { upKeys.Add(k); upVals.Add(v); } else upVals[i] = v; }
        public bool CrewOn(string id) => crew == id;
        public bool CrewUnlocked(string id) { var c = Crew.Get(id); return c != null && rep >= c.rep; }
        public bool ChassisUnlocked(string id) { var c = Chassis.Get(id); return rep >= c.repCost; }
    }

    public static class Save
    {
        static SaveData d; const string Key = "nightshift.save.v1";
        public static SaveData D { get { if (d == null) Load(); return d; } }
        public static void Load()
        {
            try { var s = PlayerPrefs.GetString(Key, ""); d = string.IsNullOrEmpty(s) ? new SaveData() : JsonUtility.FromJson<SaveData>(s); }
            catch { d = new SaveData(); }
            d ??= new SaveData();
        }
        public static void Write() { PlayerPrefs.SetString(Key, JsonUtility.ToJson(d)); PlayerPrefs.Save(); }
    }

    /// <summary>Permanent garage upgrades bought with Scrap.</summary>
    public class Upgrade
    {
        public string id, name, desc; public int[] cost;
        public static readonly Upgrade[] All =
        {
            new() { id = "hull", name = "REINFORCED FRAME", desc = "+1 hull on every cab.", cost = new[] { 60, 150 } },
            new() { id = "nitro", name = "INJECTORS", desc = "Nitro charges 10% faster.", cost = new[] { 40, 90, 160 } },
            new() { id = "heat", name = "SCRAMBLER", desc = "Heat builds 8% slower.", cost = new[] { 50, 110, 180 } },
            new() { id = "pay", name = "DISPATCH CONTACTS", desc = "Every job pays 6% more.", cost = new[] { 40, 90, 150 } },
            new() { id = "luck", name = "BLACK MARKET LINE", desc = "Rarer mods turn up more often.", cost = new[] { 80, 180 } },
            new() { id = "reroll", name = "SECOND OPINION", desc = "+1 mod reroll every night.", cost = new[] { 60, 140 } },
            new() { id = "float", name = "FLOAT", desc = "Start the night with 60c in your pocket.", cost = new[] { 50, 120 } },
        };
    }
}
