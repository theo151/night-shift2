using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>Menus and run screens.</summary>
    public partial class UIRoot
    {
        // ------------------------------------------------------------------------------------------- helpers
        RectTransform Card(RectTransform parent, Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax, Color frame)
        {
            var r = UI.R("card", parent, aMin, aMax, Vector2.zero, Vector2.zero); r.offsetMin = offMin; r.offsetMax = offMax;
            UI.Panel(r, UI.A(UI.Plum, .96f), frame); return r;
        }
        PixButton Btn(RectTransform parent, string label, Action a, Color c, Vector2 anchor, Vector2 pos, Vector2 size, bool primary = false)
        {
            var r = UI.At("btn", parent, anchor, pos, size); return UI.Button(r, label, a, c, primary);
        }
        Text Title(RectTransform parent, string s, float y, Color c, int size = 16)
        {
            var t = UI.Label(UI.R("title", parent, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, y), new Vector2(0, size + 4)), s, size, c); return t;
        }
        Text Para(RectTransform parent, string s, Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax, Color c, TextAnchor a = TextAnchor.UpperLeft)
        {
            var r = UI.R("p", parent, aMin, aMax, Vector2.zero, Vector2.zero); r.offsetMin = offMin; r.offsetMax = offMax; return UI.Label(r, s, 8, c, a);
        }
        RawImage Face(RectTransform parent, Texture2D tex, Vector2 anchor, Vector2 pos, int scale = 1)
        {
            var fr = UI.At("face", parent, anchor, pos, new Vector2(42, 42) * scale); UI.Img(fr, UI.Fill, UI.Ink, true);
            var go = new GameObject("raw", typeof(RectTransform)); go.transform.SetParent(fr, false); var ri = go.AddComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false;
            ri.rectTransform.anchorMin = ri.rectTransform.anchorMax = new Vector2(.5f, .5f); ri.rectTransform.sizeDelta = new Vector2(40, 40) * scale;
            UI.Img(fr, UI.Frame, UI.Line, true); return ri;
        }

        /// <summary>List rows: one column in portrait, two in landscape.</summary>
        RectTransform Item(RectTransform p, int i, float top, float h, float gap)
        {
            bool land = !Portrait; int col = land ? i % 2 : 0, row = land ? i / 2 : i;
            var r = UI.R("item", p, new Vector2(land ? col * .5f : 0, 1), new Vector2(land ? (col + 1) * .5f : 1, 1), Vector2.zero, Vector2.zero, new Vector2(.5f, 1));
            r.offsetMin = new Vector2(2, top - row * (h + gap) - h); r.offsetMax = new Vector2(-2, top - row * (h + gap)); return r;
        }

        // ------------------------------------------------------------------------------------------- loading
        RectTransform loading;
        public void Loading(string title, string sub)
        {
            ShowHUD(false); var p = Page(false); loading = p;
            UI.Img(p.parent, UI.Solid, UI.Ink).transform.SetAsFirstSibling();
            Title(p, title, -p.rect.height * .4f, UI.Gold);
            Para(p, sub, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(8, -30), new Vector2(-8, 0), UI.Dim, TextAnchor.UpperCenter);
            Para(p, "LOADING DISTRICT...", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 8), new Vector2(0, 20), UI.Pink, TextAnchor.MiddleCenter);
        }
        public void Loaded() { ClearScreen(); }

        // ------------------------------------------------------------------------------------------- garage hub
        public void Garage()
        {
            ShowHUD(false); var p = Page(false);
            var crew = Crew.OnShift;
            var logo = UI.R("logo", p, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -6), new Vector2(0, 36), new Vector2(.5f, 1));
            var l1 = UI.Label(logo, "NIGHT SHIFT", 32, UI.Pink, TextAnchor.MiddleCenter, UI.Logo); l1.GetComponent<Shadow>().effectDistance = new Vector2(2, -2);
            Para(p, "A CYBERPUNK CAB ROGUELIKE", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -50), new Vector2(0, -40), UI.Gold, TextAnchor.MiddleCenter);
            // currencies
            var bar = UI.R("cur", p, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -56), new Vector2(150, 14), new Vector2(.5f, 1));
            UI.Panel(bar, UI.A(UI.Plum, .9f), UI.Line);
            UI.IconImg(bar, "scrap", UI.Cyan, new Vector2(4, 0), new Vector2(0, .5f)); Para(bar, Save.D.scrap + " SCRAP", Vector2.zero, new Vector2(.5f, 1), new Vector2(15, 0), Vector2.zero, UI.Text, TextAnchor.MiddleLeft);
            UI.IconImg(bar, "rep", UI.Gold, new Vector2(4, 0), new Vector2(.5f, .5f)); Para(bar, Save.D.rep + " REP", new Vector2(.5f, 0), Vector2.one, new Vector2(15, 0), Vector2.zero, UI.Text, TextAnchor.MiddleLeft);
            // crew greeting
            bool land = !Portrait;
            var g = land ? UI.R("greet", p, new Vector2(0, 0), new Vector2(.44f, 0), new Vector2(0, 30), new Vector2(0, 64), new Vector2(.5f, 0))
                         : UI.R("greet", p, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 114), new Vector2(0, 58), new Vector2(.5f, 0));
            UI.Panel(g, UI.A(UI.Plum, .92f), UI.Gold);
            Face(g, crew.Portrait, new Vector2(0, .5f), new Vector2(4, 0));
            Para(g, crew.name + " // " + crew.role, new Vector2(0, 1), new Vector2(1, 1), new Vector2(46, -13), new Vector2(-5, -3), UI.Gold);
            var hello = Save.D.runs == 0 ? "First shift, huh? Point where you want to go. Tap to hop. Double-tap to fly. Fill the quota, hit the gate." : crew.hello[UnityEngine.Random.Range(0, crew.hello.Length)];
            Para(g, hello, Vector2.zero, Vector2.one, new Vector2(46, 3), new Vector2(-5, -15), UI.Text);
            // buttons
            var ba = new Vector2(land ? .79f : .5f, 0);
            Btn(p, "START SHIFT", () => { ClearScreen(); Boot.I.NewRun(); }, UI.Pink, ba, new Vector2(0, 84), new Vector2(150, 24), true);
            float w = 72;
            Btn(p, "CABS", Cabs, UI.Cyan, ba, new Vector2(-w * .5f - 3, 58), new Vector2(w, 18));
            Btn(p, "CREW", CrewScreen, UI.Gold, ba, new Vector2(w * .5f + 3, 58), new Vector2(w, 18));
            Btn(p, "UPGRADES", Upgrades, UI.Mint, ba, new Vector2(-w * .5f - 3, 36), new Vector2(w, 18));
            Btn(p, "SETTINGS", Settings, UI.Line, ba, new Vector2(w * .5f + 3, 36), new Vector2(w, 18));
            Para(p, "NIGHTS " + Save.D.runs + "   DAWNS " + Save.D.wins + "   BEST DISTRICT " + Save.D.bestDistrict, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 14), new Vector2(0, 26), UI.Dim, TextAnchor.MiddleCenter);
        }

        void Back(RectTransform p, Action to) => Btn(p, "BACK", to, UI.Line, new Vector2(.5f, 0), new Vector2(0, 8), new Vector2(80, 18));

        void Cabs()
        {
            var p = Page(true); Title(p, "CABS", -6, UI.Cyan);
            int idx = 0;
            foreach (var c in Chassis.All)
            {
                var card = Item(p, idx++, -30, 58, 4);
                bool open = Save.D.ChassisUnlocked(c.id), sel = Save.D.chassis == c.id;
                UI.Panel(card, UI.A(sel ? UI.Plum2 : UI.Plum, .96f), sel ? UI.Cyan : UI.Line);
                Para(card, c.name, new Vector2(0, 1), new Vector2(1, 1), new Vector2(6, -13), new Vector2(-6, -3), open ? UI.H(c.accent) : UI.Dim);
                Para(card, open ? c.blurb : "LOCKED  -  " + c.repCost + " REP", Vector2.zero, Vector2.one, new Vector2(6, 14), new Vector2(-60, -14), open ? UI.Text : UI.Dim);
                Para(card, "HULL " + c.hull + "   SPEED " + Mathf.RoundToInt(c.top * 3.6f) + "   HOP " + c.hop, Vector2.zero, new Vector2(1, 0), new Vector2(6, 3), new Vector2(-6, 13), UI.Dim);
                var cc = c;
                if (open && !sel) Btn(card, "DRIVE", () => { Save.D.chassis = cc.id; Save.Write(); Boot.I.RespawnCab(); Cabs(); }, UI.Cyan, new Vector2(1, .5f), new Vector2(-6, 2), new Vector2(48, 16));
                else if (sel) Para(card, "IN USE", new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-54, -6), new Vector2(-6, 6), UI.Cyan, TextAnchor.MiddleRight);
            }
            Back(p, Garage);
        }

        void CrewScreen()
        {
            var p = Page(true); Title(p, "CREW", -6, UI.Gold);
            Para(p, "One crew member rides along each night.", new Vector2(0, 1), new Vector2(1, 1), new Vector2(6, -34), new Vector2(-6, -24), UI.Dim, TextAnchor.MiddleCenter);
            int idx = 0;
            foreach (var c in Crew.All)
            {
                var card = Item(p, idx++, -38, 46, 3);
                bool open = Save.D.CrewUnlocked(c.id), sel = Save.D.crew == c.id;
                UI.Panel(card, UI.A(sel ? UI.Plum2 : UI.Plum, .96f), sel ? UI.Gold : UI.Line);
                Face(card, c.Portrait, new Vector2(0, .5f), new Vector2(4, 0));
                Para(card, c.name + "  " + c.role, new Vector2(0, 1), new Vector2(1, 1), new Vector2(46, -12), new Vector2(-46, -3), open ? UI.Gold : UI.Dim);
                Para(card, open ? c.perk : "Earn " + c.rep + " rep to meet them.", Vector2.zero, Vector2.one, new Vector2(46, 2), new Vector2(-46, -13), open ? UI.Text : UI.Dim);
                var cc = c;
                if (open && !sel) Btn(card, "PICK", () => { Save.D.crew = cc.id; Save.Write(); Mods.Recalc(); CrewScreen(); }, UI.Gold, new Vector2(1, .5f), new Vector2(-4, 0), new Vector2(42, 16));
            }
            Back(p, Garage);
        }

        void Upgrades()
        {
            var p = Page(true); Title(p, "UPGRADES", -6, UI.Mint);
            Para(p, Save.D.scrap + " SCRAP", new Vector2(0, 1), new Vector2(1, 1), new Vector2(6, -34), new Vector2(-6, -24), UI.Cyan, TextAnchor.MiddleCenter);
            int idx = 0;
            foreach (var u in Upgrade.All)
            {
                var card = Item(p, idx++, -38, 34, 3);
                int lv = Save.D.Up(u.id); bool max = lv >= u.cost.Length; int cost = max ? 0 : u.cost[lv];
                UI.Panel(card, UI.A(UI.Plum, .96f), UI.Line);
                Para(card, u.name + "  " + new string('#', lv) + new string('.', u.cost.Length - lv), new Vector2(0, 1), new Vector2(1, 1), new Vector2(6, -12), new Vector2(-60, -3), UI.Mint);
                Para(card, u.desc, Vector2.zero, Vector2.one, new Vector2(6, 2), new Vector2(-58, -13), UI.Text);
                var uu = u;
                var b = Btn(card, max ? "MAX" : cost + "", () => { if (Save.D.scrap >= cost) { Save.D.scrap -= cost; Save.D.SetUp(uu.id, lv + 1); Save.Write(); Mods.Recalc(); Juice.Haptic(4); Upgrades(); } }, UI.Mint, new Vector2(1, .5f), new Vector2(-4, 0), new Vector2(50, 16));
                b.SetEnabled(!max && Save.D.scrap >= cost);
            }
            Back(p, Garage);
        }

        void Settings()
        {
            var p = Page(true); Title(p, "SETTINGS", -6, UI.Text);
            PixButton hb = null;
            hb = Btn(p, "HAPTICS: " + (Save.D.haptics ? "ON" : "OFF"), () => { Save.D.haptics = !Save.D.haptics; Save.Write(); hb.SetLabel("HAPTICS: " + (Save.D.haptics ? "ON" : "OFF")); }, UI.Cyan, new Vector2(.5f, 1), new Vector2(0, -40), new Vector2(150, 18));
            PixButton vb = null, ab = null;
            vb = Btn(p, "VIEW: " + PixelCam.ViewNames[Save.D.view % 3], () => { Save.D.view = (Save.D.view + 1) % 3; Save.Write(); vb.SetLabel("VIEW: " + PixelCam.ViewNames[Save.D.view]); }, UI.Mint, new Vector2(.5f, 1), new Vector2(-78, -84), new Vector2(150, 18));
            ab = Btn(p, "ANGLE: " + (Save.D.angle % 3 + 1), () => { Save.D.angle = (Save.D.angle + 1) % 3; Save.Write(); ab.SetLabel("ANGLE: " + (Save.D.angle + 1)); }, UI.Mint, new Vector2(.5f, 1), new Vector2(78, -84), new Vector2(150, 18));
            PixButton mb = null;
            mb = Btn(p, "MUSIC: " + (Save.D.music ? "ON" : "OFF"), () => { Save.D.music = !Save.D.music; Save.Write(); mb.SetLabel("MUSIC: " + (Save.D.music ? "ON" : "OFF")); }, UI.Pink, new Vector2(.5f, 1), new Vector2(0, -62), new Vector2(150, 18));
            Para(p, "HOW TO DRIVE\n\nPut a thumb anywhere and point where you want to go. Point behind you and the cab swings round.\nHold still on the ring to brake.\nTap to hop. Double-tap: rocket jump + nitro.\nKeep your thumb down in the air to glide; steer while flying.\nRamps throw you high.\n\nKeyboard: WASD, SPACE hop, SHIFT rocket.",
                new Vector2(0, 0), new Vector2(1, 1), new Vector2(8, 50), new Vector2(-8, -108), UI.Text);
            Para(p, "Fonts: Silkscreen by Jason Kottke, Pixelify Sans by Stefie Justprince (SIL Open Font License).", new Vector2(0, 0), new Vector2(1, 0), new Vector2(8, 30), new Vector2(-8, 50), UI.Dim);
            Back(p, Garage);
        }

        // ------------------------------------------------------------------------------------------- run screens
        public void Brief(Run run)
        {
            var p = Page(true); bool boss = run.boss;
            Para(p, boss ? "FINAL STOP" : "DISTRICT " + (run.district + 1) + " OF " + Run.Districts, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -20), new Vector2(0, -8), UI.Dim, TextAnchor.MiddleCenter);
            Title(p, boss ? "THE SPIRE" : run.theme.name, -22, boss ? UI.Red : UI.Gold);
            Para(p, Sky.Moods[boss ? "spire" : run.weather].name, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -56), new Vector2(0, -44), UI.Cyan, TextAnchor.MiddleCenter);
            var card = Card(p, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(0, Portrait ? -84 : -58), new Vector2(0, Portrait ? 76 : 44), boss ? UI.Red : UI.Gold);
            string body = boss
                ? "The WARDEN gunship guards the corp Spire.\n\nSmash its 4 shield pylons: hit them fast or with nitro.\nThen ram its exposed core 3 times.\n\nRed lines and rings on the ground mean MOVE."
                : "QUOTA  " + run.quota + "c before curfew (" + Mathf.RoundToInt(run.clockMax / 60) + " min).\n\nStop beside a waving FARE to pick them up. Drive through PARCEL and STUNT beacons.\nStyle banks into cash. Heat brings drones: ram them while they dip low.\n\nMeet the quota and the gate opens.";
            Para(card, body, Vector2.zero, Vector2.one, new Vector2(8, 6), new Vector2(-8, -6), UI.Text);
            if (Mods.owned.Count > 0)
            {
                var s = "MODS: "; foreach (var id in Mods.owned) s += Mods.Get(id).name + "  ";
                Para(p, s, new Vector2(0, 0), new Vector2(1, 0), new Vector2(4, 36), new Vector2(-4, 62), UI.Dim, TextAnchor.LowerCenter);
            }
            Btn(p, boss ? "TAKE IT DOWN" : "START SHIFT", () => { ClearScreen(); ShowHUD(true); run.Go(); }, boss ? UI.Red : UI.Pink, new Vector2(.5f, 0), new Vector2(0, 8), new Vector2(150, 24), true);
        }

        public void ModPick(Run run, List<Mod> offer, bool late)
        {
            ShowHUD(false); var p = Page(true);
            Title(p, late ? "CLOCKED OUT LATE" : "SHIFT COMPLETE", -6, late ? UI.Orange : UI.Mint);
            Para(p, (late ? "Quota missed - fewer offers. " : "") + "Earned " + run.earned + "c.  Pick a mod.", new Vector2(0, 1), new Vector2(1, 1), new Vector2(4, -36), new Vector2(-4, -26), UI.Dim, TextAnchor.MiddleCenter);
            bool wide = !Portrait; int n = offer.Count;
            for (int i = 0; i < n; i++)
            {
                var m = offer[i]; var tc = UI.H(Mods.TagColor[m.tag]); RectTransform card;
                if (wide) { float w = 1f / n; card = Card(p, new Vector2(i * w, .5f), new Vector2((i + 1) * w, .5f), new Vector2(3, -56), new Vector2(-3, 56), tc); }
                else card = Card(p, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -44 - (i + 1) * 62), new Vector2(0, -44 - i * 62 - 4), tc);
                UI.IconImg(card, m.tag, tc, new Vector2(5, -5), new Vector2(0, 1), 2);
                Para(card, m.name, new Vector2(0, 1), new Vector2(1, 1), new Vector2(28, -15), new Vector2(-4, -4), tc);
                Para(card, m.tag + "  " + (m.rarity == 2 ? "BLACK MARKET" : m.rarity == 1 ? "CHROME" : "STREET"), new Vector2(0, 1), new Vector2(1, 1), new Vector2(28, -24), new Vector2(-4, -15), m.rarity == 2 ? UI.Violet : m.rarity == 1 ? UI.Cyan : UI.Dim);
                Para(card, m.desc, Vector2.zero, Vector2.one, new Vector2(6, 16), new Vector2(-6, -28), UI.Text);
                int have = Mods.Count(m.tag);
                Para(card, have >= 2 ? "COMPLETES SET: " + Mods.SetName[m.tag].Split(':')[0] : "SET " + (have + 1) + "/3", Vector2.zero, new Vector2(1, 0), new Vector2(6, 3), new Vector2(-6, 14), have >= 2 ? UI.Gold : UI.Dim);
                var mm = m; UI.Hit(UI.Stretch("hit", card), () => { Mods.Add(mm.id); Juice.Haptic(4); if (Mods.Count(mm.tag) == 3) ShowBanner("SET BONUS", Mods.SetName[mm.tag]); run.AfterPick(); });
            }
            if (run.rerolls > 0) Btn(p, "REROLL (" + run.rerolls + ")", () => { run.rerolls--; ModPick(run, Mods.Offer(run.r, late ? 2 : 3, run.district), late); }, UI.Violet, new Vector2(.5f, 0), new Vector2(0, 8), new Vector2(110, 18));
        }

        public void Pit(Run run, List<(Theme t, string mood)> routes)
        {
            var p = Page(true); var pl = Player.I;
            Title(p, "MOSS'S PIT STOP", -6, UI.Mint);
            var moss = Crew.Get("moss");
            if (!run.pitRepaired) { run.pitRepaired = true; if (pl.hull < pl.hullMax) pl.Repair(1); }   // Moss patches one for free, once
            bool land = !Portrait; float colR = land ? .5f : 1;
            var talkCard = UI.R("moss", p, new Vector2(0, 1), new Vector2(colR, 1), new Vector2(0, -28), new Vector2(land ? -4 : 0, 48), new Vector2(.5f, 1));
            UI.Panel(talkCard, UI.A(UI.Plum, .95f), UI.Mint); Face(talkCard, moss.Portrait, new Vector2(0, .5f), new Vector2(3, 0));
            Para(talkCard, moss.pit[UnityEngine.Random.Range(0, moss.pit.Length)] + "  (+1 hull, free)", Vector2.zero, Vector2.one, new Vector2(48, 3), new Vector2(-4, -4), UI.Text, TextAnchor.MiddleLeft);
            // status + shop
            var shop = Card(p, new Vector2(0, 1), new Vector2(colR, 1), new Vector2(0, -150), new Vector2(land ? -4 : 0, -82), UI.Line);
            Para(shop, "HULL " + pl.hull + "/" + pl.hullMax + "     CRED " + run.cred + "c", new Vector2(0, 1), new Vector2(1, 1), new Vector2(6, -13), new Vector2(-6, -3), UI.Gold);
            int repairCost = 45 + run.district * 15;
            var rb = Btn(shop, "REPAIR +1  " + repairCost + "c", () => { if (run.cred >= repairCost && pl.hull < pl.hullMax) { run.cred -= repairCost; pl.Repair(1); Juice.Haptic(4); Pit(run, routes); } }, UI.Mint, new Vector2(0, 1), new Vector2(6, -16), new Vector2(96, 16));
            rb.SetEnabled(run.cred >= repairCost && pl.hull < pl.hullMax);
            var forSale = Mods.Offer(new Rng(run.seed + run.district * 7), 1, run.district + 1);
            if (forSale.Count > 0)
            {
                var m = forSale[0]; int price = m.rarity == 2 ? 220 : m.rarity == 1 ? 150 : 95;
                var tc = UI.H(Mods.TagColor[m.tag]);
                Para(shop, m.name + " - " + m.desc, Vector2.zero, new Vector2(1, 0), new Vector2(6, 22), new Vector2(-6, 46), tc);
                var bb = Btn(shop, "BUY " + price + "c", () => { if (run.cred >= price && !Mods.Has(m.id)) { run.cred -= price; Mods.Add(m.id); Juice.Haptic(4); Pit(run, routes); } }, tc, new Vector2(1, 0), new Vector2(-6, 4), new Vector2(70, 16));
                bb.SetEnabled(run.cred >= price && !Mods.Has(m.id));
            }
            // where next
            Para(p, "WHERE TO NEXT?", new Vector2(land ? .5f : 0, 1), new Vector2(1, 1), new Vector2(0, land ? -40 : -166), new Vector2(0, land ? -28 : -154), UI.Dim, TextAnchor.MiddleCenter);
            for (int i = 0; i < routes.Count; i++)
            {
                var (t, mood) = routes[i]; float w = 1f / routes.Count; float x0 = land ? .5f + i * w * .5f : i * w, x1 = land ? .5f + (i + 1) * w * .5f : (i + 1) * w;
                var card = Card(p, new Vector2(x0, 0), new Vector2(x1, 1), new Vector2(3, 8), new Vector2(-3, land ? -46 : -172), t == null ? UI.Red : UI.Gold);
                Para(card, t == null ? "THE SPIRE" : t.name, new Vector2(0, 1), new Vector2(1, 1), new Vector2(4, -14), new Vector2(-4, -4), t == null ? UI.Red : UI.Gold, TextAnchor.MiddleCenter);
                Para(card, Sky.Moods[t != null && t.mood != null && run.district + 1 < 3 ? t.mood : mood].name, new Vector2(0, 1), new Vector2(1, 1), new Vector2(4, -24), new Vector2(-4, -14), UI.Cyan, TextAnchor.MiddleCenter);
                Para(card, t == null ? "Boss. The Warden is waiting." : t.tag, Vector2.zero, Vector2.one, new Vector2(5, 26), new Vector2(-5, -28), UI.Text, TextAnchor.UpperCenter);
                var tt = t; var mm2 = mood;
                Btn(card, "GO", () => { ClearScreen(); run.Choose(tt, mm2); }, t == null ? UI.Red : UI.Pink, new Vector2(.5f, 0), new Vector2(0, 5), new Vector2(54, 16), true);
            }
        }

        public void Results(Run run, bool won)
        {
            ShowHUD(false); var p = Page(true);
            Title(p, won ? "DAWN" : "WRECKED", -10, won ? UI.Gold : UI.Red, 32);
            Para(p, won ? "The Warden fell. The Spire's lights go out one by one.\nThe city sleeps. You made it home." : "The cab's in pieces, but you're not. Moss is already on the phone.",
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(8, -80), new Vector2(-8, -48), UI.Text, TextAnchor.UpperCenter);
            var card = Card(p, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(0, -26), new Vector2(0, 22), UI.Line);
            Para(card, "DISTRICTS  " + Mathf.Min(run.district + 1, Run.Districts) + (won ? "+S" : "") + "\nJOBS  " + run.jobsDone + "\nCRED  " + run.cred + "c", Vector2.zero, new Vector2(.5f, 1), new Vector2(8, 4), new Vector2(-2, -4), UI.Text);
            Para(card, "TAKEDOWNS  " + run.takedowns + "\nSTYLE  " + Mathf.RoundToInt(Style.total) + "\nMODS  " + Mods.owned.Count, new Vector2(.5f, 0), Vector2.one, new Vector2(4, 4), new Vector2(-8, -4), UI.Text);
            var earn = UI.R("earn", p, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 54), new Vector2(150, 16), new Vector2(.5f, 1));
            UI.Panel(earn, UI.A(UI.Plum2, .95f), UI.Gold);
            UI.IconImg(earn, "scrap", UI.Cyan, new Vector2(5, 0), new Vector2(0, .5f)); Para(earn, "+" + run.scrapEarned, Vector2.zero, new Vector2(.5f, 1), new Vector2(16, 0), Vector2.zero, UI.Cyan, TextAnchor.MiddleLeft);
            UI.IconImg(earn, "rep", UI.Gold, new Vector2(5, 0), new Vector2(.5f, .5f)); Para(earn, "+" + run.repEarned + " REP", new Vector2(.5f, 0), Vector2.one, new Vector2(16, 0), Vector2.zero, UI.Gold, TextAnchor.MiddleLeft);
            foreach (var c in Crew.All) if (Save.D.rep >= c.rep && Save.D.rep - run.repEarned < c.rep) Para(p, "NEW CREW: " + c.name + " wants in.", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 56), new Vector2(0, 68), UI.Pink, TextAnchor.MiddleCenter);
            Btn(p, "BACK TO THE GARAGE", () => Boot.I.ToGarage(), UI.Pink, new Vector2(.5f, 0), new Vector2(0, 8), new Vector2(160, 24), true);
        }

        public void Pause()
        {
            if (Run.I == null || !Run.I.driving) return;
            Time.timeScale = 0; var p = Page(true); Title(p, "PAUSED", -40, UI.Text);
            if (Mods.owned.Count > 0)
            {
                var s = ""; foreach (var id in Mods.owned) { var m = Mods.Get(id); s += m.name + " - " + m.desc + "\n"; }
                foreach (var t in Mods.Tags) if (Mods.Set(t)) s += "\nSET: " + Mods.SetName[t];
                Para(p, s, new Vector2(0, 0), new Vector2(1, 1), new Vector2(8, 90), new Vector2(-8, -70), UI.Dim);
            }
            Btn(p, "RESUME", () => { Time.timeScale = 1; ClearScreen(); }, UI.Pink, new Vector2(.5f, 0), new Vector2(0, 50), new Vector2(140, 24), true);
            Btn(p, "ABANDON SHIFT", () => { Time.timeScale = 1; Run.I.Wrecked("abandon"); ClearScreen(); }, UI.Red, new Vector2(.5f, 0), new Vector2(0, 20), new Vector2(140, 18));
        }
    }
}
