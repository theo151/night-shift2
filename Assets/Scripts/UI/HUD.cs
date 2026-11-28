using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>The driving HUD: hull, heat, money vs quota, clock, job card, nitro, style chain, edge arrows, pops, talk.</summary>
    public static class HUD
    {
        public static void Pop(string s, Vector3 at, int big) => UIRoot.I?.AddPop(s, at, big == 2 ? UI.Gold : big == 1 ? UI.Pink : UI.Text, big);
        public static void Cash(int c, Vector3 at) => UIRoot.I?.AddPop("+" + c + "c", at + Vector3.up * 2, UI.Mint, 1);
        public static void Banked(int v) => UIRoot.I?.Flash("BANKED " + v, UI.Gold);
        public static void Dropped() => UIRoot.I?.Flash("CHAIN DROPPED", UI.Red);
        public static void Banner(string a, string b) => UIRoot.I?.ShowBanner(a, b);
        public static void Talk(string who, string line, Texture2D face) => UIRoot.I?.ShowTalk(who, line, face, UI.Gold);
        public static void Radio(Crew c, string line) => UIRoot.I?.ShowTalk(c.name + " // RADIO", line, c.Portrait, UI.Cyan);
    }

    public partial class UIRoot
    {
        RectTransform hud; Image[] hullPips = new Image[8]; Image[] heatPips = new Image[5]; Text credT, clockT, jobT, chainT, chainMult, flashT, bannerA, bannerB, talkName, talkLine, bossT;
        Image quotaBar, jobBar, jobIcon, nitroIcon; Image[] nitroCells = new Image[3]; RectTransform jobCard, chainBox, banner, talk, thumbRing, thumbKnob, bossBox; RawImage talkFace;
        readonly List<(RectTransform r, Image i, Text t)> arrows = new();
        class PopT { public RectTransform r; public Text t; public Vector3 at; public float life, rise; }
        readonly List<PopT> pops = new(); float flashLife, bannerLife, talkLife; string talkFull = ""; float talkChars;

        void BuildHUD()
        {
            hud = UI.Stretch("hud", hudLayer); hud.gameObject.SetActive(false);
            // hull + heat (top-left)
            var tl = UI.At("tl", hud, new Vector2(0, 1), new Vector2(6, -6), new Vector2(90, 24));
            for (int i = 0; i < hullPips.Length; i++) hullPips[i] = UI.IconImg(tl, "hull", UI.Pink, new Vector2(i * 9, 0), new Vector2(0, 1));
            for (int i = 0; i < 5; i++) heatPips[i] = UI.IconImg(tl, "heat", UI.Violet, new Vector2(i * 9, -11), new Vector2(0, 1));
            // money + clock (top-right)
            var tr = UI.At("tr", hud, new Vector2(1, 1), new Vector2(-18, -6), new Vector2(84, 26));
            UI.Panel(tr, UI.A(UI.Ink, .55f), UI.A(UI.Line, .6f));
            UI.IconImg(tr, "coin", UI.Gold, new Vector2(3, -3), new Vector2(0, 1));
            credT = UI.Label(UI.Stretch("c", tr), "0", 8, UI.Text, TextAnchor.UpperRight); credT.rectTransform.offsetMin = new Vector2(12, 0); credT.rectTransform.offsetMax = new Vector2(-4, -3);
            var qb = UI.R("qbar", tr, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 10), new Vector2(-8, 3)); UI.Img(qb, UI.Solid, UI.Ink); quotaBar = UI.Img(qb, UI.Solid, UI.Mint); quotaBar.type = Image.Type.Filled; quotaBar.fillMethod = Image.FillMethod.Horizontal;
            UI.IconImg(tr, "clock", UI.Cyan, new Vector2(3, 1), new Vector2(0, 0));
            clockT = UI.Label(UI.Stretch("k", tr), "2:40", 8, UI.Text, TextAnchor.LowerRight); clockT.rectTransform.offsetMin = new Vector2(12, 1); clockT.rectTransform.offsetMax = new Vector2(-4, 0);
            var pause = UI.At("pause", hud, new Vector2(1, 1), new Vector2(-4, -6), new Vector2(13, 13));
            UI.Button(pause, "", () => Pause(), UI.Line); UI.IconImg(pause, "pause", UI.Text, Vector2.zero, new Vector2(.5f, .5f));
            var view = UI.At("view", hud, new Vector2(1, 1), new Vector2(-4, -22), new Vector2(13, 13));
            UI.Button(view, "", () => { Save.D.view = (Save.D.view + 1) % 3; Save.Write(); Flash("VIEW: " + PixelCam.ViewNames[Save.D.view], UI.Cyan); }, UI.Line); UI.IconImg(view, "heat", UI.Cyan, Vector2.zero, new Vector2(.5f, .5f));
            // job card (top centre, under the clusters in portrait)
            jobCard = UI.R("job", hud, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -36), new Vector2(128, 20), new Vector2(.5f, 1));
            UI.Panel(jobCard, UI.A(UI.Ink, .55f), UI.A(UI.Gold, .7f));
            jobIcon = UI.IconImg(jobCard, "fare", UI.Gold, new Vector2(4, 0), new Vector2(0, .5f));
            jobT = UI.Label(UI.Stretch("t", jobCard), "", 8, UI.Text, TextAnchor.MiddleLeft); jobT.rectTransform.offsetMin = new Vector2(16, 3); jobT.rectTransform.offsetMax = new Vector2(-4, 0);
            var jb = UI.R("jbar", jobCard, Vector2.zero, new Vector2(1, 0), new Vector2(0, 3), new Vector2(-6, 2)); UI.Img(jb, UI.Solid, UI.Ink); jobBar = UI.Img(jb, UI.Solid, UI.Gold); jobBar.type = Image.Type.Filled; jobBar.fillMethod = Image.FillMethod.Horizontal;
            // boss
            bossBox = UI.R("boss", hud, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -36), new Vector2(128, 14), new Vector2(.5f, 1));
            UI.Panel(bossBox, UI.A(UI.Plum, .9f), UI.Red); bossT = UI.Label(bossBox, "", 8, UI.Red); bossBox.gameObject.SetActive(false);
            // nitro (bottom centre)
            var nb = UI.R("nitro", hud, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 8), new Vector2(64, 11), new Vector2(.5f, 0));
            nitroIcon = UI.IconImg(nb, "bolt", UI.Mint, new Vector2(0, 1), new Vector2(0, 0));
            for (int i = 0; i < 3; i++)
            {
                var cell = UI.R("cell" + i, nb, new Vector2(0, 0), new Vector2(0, 0), new Vector2(12 + i * 17, 1), new Vector2(15, 7), Vector2.zero);
                UI.Img(cell, UI.Fill, UI.Ink, true); nitroCells[i] = UI.Img(cell, UI.Fill, UI.Mint, true); nitroCells[i].type = Image.Type.Filled; nitroCells[i].fillMethod = Image.FillMethod.Horizontal; UI.Img(cell, UI.Frame, UI.Line, true);
            }
            // style chain
            chainBox = UI.R("chain", hud, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 24), new Vector2(220, 20), new Vector2(.5f, 0));
            chainT = UI.Label(chainBox, "", 16, UI.Pink); chainMult = UI.Label(UI.R("m", chainBox, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, 6), new Vector2(160, 10)), "", 8, UI.Gold);
            flashT = UI.Label(UI.R("flash", hud, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 50), new Vector2(180, 12)), "", 8, UI.Gold);
            // banner
            banner = UI.R("banner", top, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(0, 40), new Vector2(0, 34));
            UI.Img(banner, UI.Solid, UI.A(UI.Ink, .8f)); var bl = UI.Img(banner, UI.Solid, UI.Pink); bl.rectTransform.anchorMin = new Vector2(0, 1); bl.rectTransform.offsetMin = new Vector2(0, -1);
            var bl2 = UI.Img(banner, UI.Solid, UI.Pink); bl2.rectTransform.anchorMax = new Vector2(1, 0); bl2.rectTransform.offsetMax = new Vector2(0, 1);
            bannerA = UI.Label(UI.R("a", banner, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(0, 5), new Vector2(0, 18)), "", 16, UI.Text);
            bannerB = UI.Label(UI.R("b", banner, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(0, -9), new Vector2(-8, 10)), "", 8, UI.Gold);
            banner.gameObject.SetActive(false);
            // talk box
            talk = UI.R("talk", top, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 50), new Vector2(-12, 54), new Vector2(.5f, 0));
            UI.Panel(talk, UI.A(UI.Plum, .95f), UI.Gold);
            var fr = UI.At("face", talk, new Vector2(0, .5f), new Vector2(4, 0), new Vector2(42, 42)); UI.Img(fr, UI.Fill, UI.Ink, true);
            var fi = new GameObject("raw", typeof(RectTransform)); fi.transform.SetParent(fr, false); talkFace = fi.AddComponent<RawImage>(); talkFace.rectTransform.anchorMin = talkFace.rectTransform.anchorMax = new Vector2(.5f, .5f); talkFace.rectTransform.sizeDelta = new Vector2(40, 40); talkFace.raycastTarget = false;
            UI.Img(fr, UI.Frame, UI.Line, true);
            talkName = UI.Label(UI.R("n", talk, new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -8), new Vector2(-56, 10)), "", 8, UI.Gold, TextAnchor.MiddleLeft);
            talkLine = UI.Label(UI.R("l", talk, new Vector2(0, 0), new Vector2(1, 1), new Vector2(24, -7), new Vector2(-56, -16)), "", 8, UI.Text, TextAnchor.UpperLeft);
            talk.gameObject.SetActive(false);
            // thumb ring
            thumbRing = UI.At("ring", hud, Vector2.zero, Vector2.zero, new Vector2(Ctrl.R * 2 + 4, Ctrl.R * 2 + 4)); thumbRing.pivot = new Vector2(.5f, .5f);
            var ringImg = UI.Img(thumbRing, Ring(), UI.A(UI.Text, .55f));
            thumbKnob = UI.At("knob", hud, Vector2.zero, Vector2.zero, new Vector2(11, 11)); thumbKnob.pivot = new Vector2(.5f, .5f);
            UI.Img(thumbKnob, UI.Fill, UI.A(UI.Pink, .9f), true); UI.Img(thumbKnob, UI.Frame, UI.Text, true);
            for (int i = 0; i < 4; i++)
            {
                var a = UI.At("arrow" + i, hud, Vector2.zero, Vector2.zero, new Vector2(30, 22)); a.pivot = new Vector2(.5f, .5f);
                var img = UI.Img(UI.At("i", a, new Vector2(.5f, 1), new Vector2(0, 0), new Vector2(9, 9)), UI.Icon("arrow"), UI.Gold);
                var t = UI.Label(UI.R("d", a, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 5), new Vector2(0, 10)), "", 8, UI.Text);
                arrows.Add((a, img, t));
            }
        }
        static Sprite ringSprite;
        static Sprite Ring()
        {
            if (ringSprite != null) return ringSprite;
            int S = (int)Ctrl.R * 2 + 4; var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            float c = (S - 1) * .5f, R = Ctrl.R;
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)); bool on = Mathf.Abs(d - R) < .7f && ((Mathf.Atan2(y - c, x - c) * 8 / Mathf.PI + 16) % 2 < 1.3f); t.SetPixel(x, y, on ? Color.white : Color.clear); }
            t.Apply(); return ringSprite = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(.5f, .5f), 1);
        }

        public void ShowHUD(bool on) { hud.gameObject.SetActive(on); if (!on) { talk.gameObject.SetActive(false); banner.gameObject.SetActive(false); foreach (var p in pops) Destroy(p.r.gameObject); pops.Clear(); } }

        public void AddPop(string s, Vector3 at, Color c, int big)
        {
            if (!hud.gameObject.activeSelf || pops.Count > 14) return;
            var r = UI.At("pop", hud, Vector2.zero, Vector2.zero, new Vector2(120, 18)); r.pivot = new Vector2(.5f, .5f);
            var t = UI.Label(r, s, big == 2 ? 16 : 8, c); pops.Add(new PopT { r = r, t = t, at = at, life = big == 2 ? 1.2f : .9f });
        }
        public void Flash(string s, Color c) { flashT.text = s; flashT.color = c; flashLife = 1.4f; }
        public void ShowBanner(string a, string b) { bannerA.text = a; bannerB.text = b; bannerLife = 1.8f; banner.gameObject.SetActive(true); }
        public void ShowTalk(string who, string line, Texture2D face, Color c) { talkName.text = who; talkName.color = c; talkFull = line; talkChars = 0; talkLine.text = ""; talkFace.texture = face; talkLife = 2.2f + line.Length * .045f; talk.gameObject.SetActive(true); }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            UpdateTalk(dt);
            if (!hud.gameObject.activeSelf || Run.I == null || Player.I == null) return;
            var run = Run.I; var pl = Player.I;
            for (int i = 0; i < hullPips.Length; i++) { hullPips[i].enabled = i < pl.hullMax; hullPips[i].color = i < pl.hull ? UI.Pink : UI.A(UI.Line, .8f); }
            for (int i = 0; i < 5; i++) { bool on = i < run.HeatLevel; heatPips[i].color = on ? (Mathf.Repeat(Time.time * 3, 1) < .5f || run.HeatLevel < 4 ? UI.Violet : UI.Red) : UI.A(UI.Line, .6f); heatPips[i].enabled = !run.boss; }
            credT.text = run.boss ? run.cred + "c" : run.earned + "/" + run.quota;
            quotaBar.fillAmount = run.boss ? 1 : Mathf.Clamp01(run.earned / (float)run.quota); quotaBar.color = run.quotaMet ? UI.Mint : UI.Gold;
            int sec = Mathf.CeilToInt(run.clock); clockT.text = run.boss ? "--" : run.curfew ? "CURFEW" : (sec / 60) + ":" + (sec % 60).ToString("00");
            clockT.color = run.curfew || (sec < 20 && !run.boss) ? (Mathf.Repeat(Time.time * 2, 1) < .5f ? UI.Red : UI.Text) : UI.Text;
            // job card
            var j = Jobs.I.active;
            bossBox.gameObject.SetActive(run.boss);
            if (run.boss) { jobCard.gameObject.SetActive(false); var sp = Spire.I; bossT.text = sp.phase2 ? "WARDEN CORE  " + new string('#', 3 - sp.coreHits) + new string('.', sp.coreHits) : "PYLONS  " + sp.PylonsLeft + " / 4"; }
            else if (j != null)
            {
                jobCard.gameObject.SetActive(true); var col = UI.H(Jobs.KindCol[j.kind]);
                jobIcon.sprite = UI.Icon(j.kind == Jobs.Kind.Fare ? "fare" : j.kind == Jobs.Kind.Stunt ? "star" : "parcel"); jobIcon.color = col;
                jobT.text = j.kind == Jobs.Kind.Stunt ? "STYLE " + Mathf.RoundToInt(Style.rideStyle + Style.chain * Style.Mult) + "/" + Mathf.RoundToInt(j.styleGoal) : Jobs.KindName[j.kind] + "  " + Mathf.CeilToInt(j.time) + "s";
                jobBar.fillAmount = j.time / j.timeMax; jobBar.color = j.time < 8 ? UI.Red : col;
            }
            else if (!run.quotaMet && !run.curfew) { jobCard.gameObject.SetActive(true); jobIcon.sprite = UI.Icon("star"); jobIcon.color = UI.Gold; jobT.text = "PICK UP A JOB"; jobBar.fillAmount = 0; }
            else { jobCard.gameObject.SetActive(true); jobIcon.sprite = UI.Icon("gate"); jobIcon.color = UI.Mint; jobT.text = "GATE OPEN"; jobBar.fillAmount = 0; }
            // nitro
            for (int i = 0; i < 3; i++) { nitroCells[i].fillAmount = Mathf.Clamp01((pl.nitro - i / 3f) * 3); nitroCells[i].color = pl.Nitroing ? UI.Cyan : pl.nitro >= (i + 1) / 3f ? UI.Mint : UI.A(UI.Mint, .5f); }
            // chain
            if (Style.chain > 0) { chainT.text = Style.last + "  " + Mathf.RoundToInt(Style.chain); chainMult.text = "x" + Style.Mult.ToString("0.#"); chainBox.gameObject.SetActive(true); chainT.color = Mathf.Repeat(Time.time * 4, 1) < .5f ? UI.Pink : UI.Gold; }
            else chainBox.gameObject.SetActive(false);
            flashLife -= dt; flashT.enabled = flashLife > 0;
            bannerLife -= dt; if (bannerLife <= 0) banner.gameObject.SetActive(false);
            // thumb ring
            var c = pl.ctrl; thumbRing.gameObject.SetActive(c.held); thumbKnob.gameObject.SetActive(c.held);
            if (c.held) { thumbRing.anchoredPosition = Snap(c.origin); thumbKnob.anchoredPosition = Snap(c.origin + Vector2.ClampMagnitude(c.pos - c.origin, Ctrl.R)); }
            // pops
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var p = pops[i]; p.life -= dt; p.rise += dt * 22;
                if (p.life <= 0) { Destroy(p.r.gameObject); pops.RemoveAt(i); continue; }
                p.r.anchoredPosition = Snap(PixelCam.I.ToUI(p.at) + new Vector2(0, 10 + p.rise));
                p.t.enabled = p.life > .25f || Mathf.Repeat(p.life * 16, 1) < .5f;
            }
            Arrows(run);
        }
        static Vector2 Snap(Vector2 v) => new(Mathf.Round(v.x), Mathf.Round(v.y));

        void Arrows(Run run)
        {
            var tg = new List<(Vector3 p, string icon, Color c)>();
            if (run.boss) { var t = Spire.I.Target; if (t.HasValue) tg.Add((t.Value, "star", UI.Red)); }
            else
            {
                var j = Jobs.I.Target; if (j.HasValue) tg.Add((j.Value, "arrow", UI.Mint));
                else if (Jobs.I.active == null) foreach (var b in Jobs.I.board) tg.Add((b.from, b.kind == Jobs.Kind.Fare ? "fare" : b.kind == Jobs.Kind.Stunt ? "star" : "parcel", UI.H(Jobs.KindCol[b.kind])));
                if (Gate.I.IsOpen) tg.Add((Gate.I.Pos, "gate", UI.Mint));
            }
            var size = Size; var ctr = size * .5f; var pp = Player.I.transform.position;
            for (int i = 0; i < arrows.Count; i++)
            {
                var a = arrows[i];
                if (i >= tg.Count) { a.r.gameObject.SetActive(false); continue; }
                a.r.gameObject.SetActive(true);
                var ui = PixelCam.I.ToUI(tg[i].p + Vector3.up * 3); var d = ui - ctr;
                float mx = size.x * .5f - 18, my = size.y * .5f - 30; float myTop = size.y * .5f - 72, myBot = size.y * .5f - 56;
                my = d.y > 0 ? myTop : myBot;
                bool inside = Mathf.Abs(d.x) < mx && Mathf.Abs(d.y) < my;
                if (!inside) { float k = Mathf.Min(mx / Mathf.Max(1e-3f, Mathf.Abs(d.x)), my / Mathf.Max(1e-3f, Mathf.Abs(d.y))); d *= k; }
                a.r.anchoredPosition = Snap(ctr + d);
                a.i.sprite = UI.Icon(inside ? tg[i].icon : "arrow"); a.i.color = tg[i].c;
                a.i.rectTransform.parent.localRotation = inside ? Quaternion.identity : Quaternion.Euler(0, 0, Mathf.Round(Mathf.Atan2(-d.x, d.y) * Mathf.Rad2Deg / 45) * 45);
                float dist = (tg[i].p - pp).magnitude; a.t.text = inside ? "" : Mathf.RoundToInt(dist) + "m";
                a.i.enabled = !inside || Mathf.Repeat(Time.time * 2, 1) < .75f;
            }
        }

        void UpdateTalk(float dt)
        {
            if (!talk.gameObject.activeSelf) return;
            talkChars += dt * 40; int n = Mathf.Min(talkFull.Length, (int)talkChars);
            talkLine.text = talkFull.Substring(0, n);
            talkLife -= dt; if (talkLife <= 0) talk.gameObject.SetActive(false);
        }
    }
}
