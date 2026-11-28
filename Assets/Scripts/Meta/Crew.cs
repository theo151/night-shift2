using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>How a face is drawn: hair, eyes, mask, props. Painted at 40×40 with ink outlines and a rim light.</summary>
    public class FaceSpec
    {
        public string skin = "f2d0b0", hair = "1a1418", top = "3a3a48", accent = "ff4fa0", bg = "2a1e44", iris = "3ad6ff";
        public string hairStyle = "spiky", mask = "", props = ""; public int brow;   // brow: 0 calm, 1 angry, -1 sad
        public string mouth = "smirk";
    }

    /// <summary>The garage crew and the people around them.</summary>
    public class Crew
    {
        public string id, name, role, perk; public int rep; public Look look; public FaceSpec face;
        public string[] hello, radio, pit, wreck, win;
        public string bg => face.bg;

        public static readonly Crew[] All =
        {
            new() { id = "moss", name = "MOSS", role = "MECHANIC", rep = 0, perk = "Patches +1 hull at every pit stop.",
                look = Look.Of("7a4a30", "5a6a3a", "2a2a22", "c8c8d0", true, false, "000000", 1.05f),
                face = new FaceSpec { skin = "7a4a30", hair = "c8c8d0", top = "5a6a3a", accent = "ffd36a", bg = "2a3a2a", iris = "ffb03a", hairStyle = "dreads", props = "welder gold", mouth = "grin" },
                hello = new[] { "You know the difference between a car and a coffin? Upholstery. Mostly upholstery.", "I rebuilt this cab out of three dead ones. It's got their attitudes. Be nice to it.", "Brakes are new. Well. New to the car.", "Dawn Protocol, they call it. Sounds like a cereal. Tastes like a funeral." },
                radio = new[] { "That noise? That's the car telling you it loves you. Loudly.", "Drift harder. Tyres are cheap. You aren't.", "Drones on your tail. Lose 'em under the overpass." },
                pit = new[] { "Hold still. I'm hitting it with love. And a hammer.", "Who parked you? A wall?", "Good as new. New-ish. Newly fixed." },
                wreck = new[] { "Tow truck's coming. I'm driving it. Badly.", "We rebuild. That's the whole religion." },
                win = new[] { "Sun's up and nobody's dead. Weird morning. Good weird." } },
            new() { id = "kiki", name = "KIKI", role = "HACKER", rep = 20, perk = "Drones lose your trail 25% faster.",
                look = Look.Of("f2d0b0", "c84cff", "2a2a3a", "ff6ab0", true, false, "000000", .95f),
                face = new FaceSpec { hair = "ff6ab0", top = "8a3ac8", accent = "5affb0", bg = "3a1a4a", hairStyle = "long", mask = "rabbit" },
                hello = new[] { "the drones have a group chat. i'm in it. they talk about you. it's kind of sweet", "i named my virus 'gerald'. gerald is doing great", "corp firewalls are just walls with feelings. i hurt their feelings" },
                radio = new[] { "spoofing your plates. you're a hearse now. congrats", "drone net is SO mad right now lol", "heat spike! spicy!" },
                pit = new[] { "i overclocked your radio. it gets ghost stations now. don't answer them", "stickers count as armour. this is science" },
                wreck = new[] { "rebooting... rebooting... ok it's a toaster now" },
                win = new[] { "warden's offline. i'm framing its last error message. it says 'why'" } },
            new() { id = "vell", name = "VELL", role = "DISPATCH", rep = 45, perk = "Every job pays 10% more.",
                look = Look.Of("b07850", "6a4aa8", "2a2a3a", "1a1418", false, false, "000000", 1.05f),
                face = new FaceSpec { skin = "b07850", hair = "1a1418", top = "5a3a98", accent = "ffd36a", bg = "2a2050", hairStyle = "slick", props = "shades cig", mouth = "flat" },
                hello = new[] { "Let me explain tipping. Tipping is a contract with no lawyer. Style is the lawyer.", "Board's full. Pick the ones that smell like money. Not the ones that smell like money and blood.", "I've dispatched for nineteen years. Seen everything twice. Seen you zero times. Impress me." },
                radio = new[] { "Fare up on the board. Smells like a tip.", "Client says, quote, 'faster'. End quote. Also 'please'.", "Tip's climbing. Keep it pretty." },
                pit = new[] { "Quota's tight. Tight is good. Tight is a hug.", "I rerouted you around the worst of it. The second worst is all yours." },
                wreck = new[] { "I'll log it as an early finish. With flowers." },
                win = new[] { "Best night on the books. I'm framing the receipt." } },
            new() { id = "nana", name = "NANA", role = "NOODLE CART", rep = 70, perk = "Starts every night with a free street mod.",
                look = Look.Of("e8c0a0", "c8302a", "2a1a2a", "e8e8f0", false, false, "000000", .9f),
                face = new FaceSpec { skin = "e8c0a0", hair = "e8e8f0", top = "b8282a", accent = "ffd36a", bg = "4a1a1a", iris = "2a2a2a", hairStyle = "bun", props = "eyepatch cig", brow = 1, mouth = "flat" },
                hello = new[] { "I buried three husbands and a vending machine. The vending machine I miss.", "Eat. You drive like you skipped breakfast for a decade.", "The broth's been going since the old war. Which war? Exactly." },
                radio = new[] { "I'm saving you a bowl. Don't die, it gets cold.", "Slow down near my cart, you animal!" },
                pit = new[] { "Extra egg. For courage. And cholesterol.", "Corp boys came by my cart once. Once." },
                wreck = new[] { "Come home. There's soup. There's always soup." },
                win = new[] { "Breakfast's on me. All of it. Forever." } },
            new() { id = "soo", name = "SOO", role = "STREET RACER", rep = 100, perk = "Unlocks the MOTH. Districts start with full nitro.",
                look = Look.Of("f2d0b0", "3ad6c8", "1a1a22", "1a1418", false, false, "000000", 1),
                face = new FaceSpec { hair = "1a1418", top = "2ab6c8", accent = "ffb03a", bg = "1a3a4a", hairStyle = "spiky", mask = "tiger" },
                hello = new[] { "You call that a drift? That's a car having a panic attack.", "Race you to the Spire. Loser buys noodles. Nana's. The expensive ones.", "I wear the mask so the corp can't find me. Also it looks incredible." },
                radio = new[] { "Not bad. For a taxi.", "Hit the ramp, coward!" },
                pit = new[] { "Tune it like you mean it, or don't tune it at all." },
                wreck = new[] { "Ha! Get up. Tigers get up." },
                win = new[] { "...Okay. That was actually sick. Don't tell anyone I said that." } },
        };
        public static readonly Dictionary<string, (string name, FaceSpec face)> Others = new()
        {
            ["salesman"] = ("THE SALESMAN", new FaceSpec { skin = "e8d8c8", hair = "e8e8f0", top = "e8e4dc", accent = "ffd36a", bg = "1a1a1a", mask = "owl", props = "" }),
            ["halcyon"] = ("HALCYON", new FaceSpec { top = "e8e8f0", accent = "ffd36a", bg = "0a0a14", mask = "monitor" }),
            ["juno"] = ("JUNO", new FaceSpec { skin = "f2d0b0", hair = "e83a3a", top = "1a1a22", accent = "3ad6ff", bg = "3a0a1a", iris = "e83a3a", hairStyle = "bob", props = "scar earring", mouth = "smirk" }),
        };
        public static Crew Get(string id) { foreach (var c in All) if (c.id == id) return c; return null; }
        public static Crew OnShift => Get(Save.D.crew) ?? All[0];

        static readonly Dictionary<string, Texture2D> cache = new();
        public Texture2D Portrait => cache.TryGetValue(id, out var t) ? t : cache[id] = Painter.Paint(face, Rng.Hash(id.Length, id[0]));
        public static Texture2D PortraitOf(string id)
        {
            var c = Get(id); if (c != null) return c.Portrait;
            if (cache.TryGetValue(id, out var t)) return t;
            return cache[id] = Painter.Paint(Others.TryGetValue(id, out var o) ? o.face : new FaceSpec(), 7);
        }
        public static string NameOf(string id) { var c = Get(id); if (c != null) return c.name; return Others.TryGetValue(id, out var o) ? o.name : id.ToUpperInvariant(); }

        /// <summary>Kept for fares: a portrait from a body look.</summary>
        public static Texture2D Face(Look l, string bg, string extra, int seed) => Painter.Paint(Painter.Random(seed, l), seed);
    }

    /// <summary>
    /// 40×40 portraits in a manga-meets-Hotline-Miami style: a diagonal two-tone backdrop with halftone, a hard-shaded face
    /// with big inked eyes and a highlight, sculpted hair, animal masks, props, a 1-px ink outline and a coloured rim light.
    /// </summary>
    public static class Painter
    {
        const int S = 40;
        static Color32[] px; static Color32 BG0, BG1;
        static Color32 C32(string h, float k = 1) { var c = C.ToS(C.Mul(C.Hex(h), k)); return new Color32((byte)(Mathf.Clamp01(c.r) * 255), (byte)(Mathf.Clamp01(c.g) * 255), (byte)(Mathf.Clamp01(c.b) * 255), 255); }
        static void P(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < S && y < S) px[y * S + x] = c; }
        static void F(int x, int y, int w, int h, Color32 c) { for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) P(x + i, y + j, c); }
        static void Ell(int cx, int cy, int rx, int ry, Color32 c) { for (int y = -ry; y <= ry; y++) for (int x = -rx; x <= rx; x++) if (x * x / (float)(rx * rx + .01f) + y * y / (float)(ry * ry + .01f) <= 1) P(cx + x, cy + y, c); }
        static bool IsBg(Color32 c) => c.Equals(BG0) || c.Equals(BG1);

        static readonly string[] Masks = { "", "", "", "rabbit", "tiger", "owl", "horse", "pig", "", "" };
        static readonly string[] Hairs = { "spiky", "bob", "long", "slick", "mohawk", "bun", "dreads", "buzz" };
        static readonly string[] Props = { "", "shades", "cig", "scar", "earring", "visor", "", "headset" };
        public static FaceSpec Random(int seed, Look l)
        {
            var r = new Rng(seed);
            string hx(Color c) { var s = C.ToS(c); return ((int)(Mathf.Clamp01(s.r) * 255)).ToString("x2") + ((int)(Mathf.Clamp01(s.g) * 255)).ToString("x2") + ((int)(Mathf.Clamp01(s.b) * 255)).ToString("x2"); }
            string[] bgs = { "2a1e44", "3a1a2a", "1a2a3a", "2a2a1a", "3a1a3a", "1a3a3a" };
            return new FaceSpec { skin = hx(l.skin), hair = hx(l.hair), top = hx(l.top), accent = r.Pick(new[] { "ff4fa0", "3ad6ff", "ffd36a", "5affb0", "c84cff" }), bg = r.Pick(bgs),
                iris = r.Pick(new[] { "3ad6ff", "ff4fa0", "5affb0", "ffd36a", "2a2a2a" }), hairStyle = r.Pick(Hairs), mask = r.Pick(Masks), props = r.Pick(Props), brow = r.I(-1, 2), mouth = r.Pick(new[] { "smirk", "flat", "grin", "open" }) };
        }

        public static Texture2D Paint(FaceSpec f, int seed)
        {
            px = new Color32[S * S]; var r = new Rng(seed);
            BG0 = C32(f.bg); BG1 = C32(f.bg, .62f);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                bool split = x + y * .6f > 30; bool dot = split && ((x % 3 == 0 && y % 3 == 0) && y > 20);
                px[y * S + x] = split ? (dot ? BG0 : BG1) : BG0;
            }
            Color32 ink = new(14, 10, 22, 255), white = new(250, 246, 255, 255);
            var skin = C32(f.skin); var skinD = C32(f.skin, .7f); var skinL = C32(f.skin, 1.15f);
            var hair = C32(f.hair); var hairD = C32(f.hair, .6f); var hairL = C32(f.hair, 1.5f);
            var top = C32(f.top); var topD = C32(f.top, .6f); var acc = C32(f.accent);
            // shoulders and jacket with a collar
            for (int y = 0; y < 10; y++) { int w = 15 + y / 3; F(20 - w, y, w * 2, 1, top); }
            F(5, 0, 4, 9, topD); F(31, 0, 4, 9, topD);
            for (int y = 0; y < 9; y++) { P(16 + y / 3, y, acc); P(23 - y / 3, y, acc); }
            F(18, 0, 4, 6, C32(f.top, .35f));
            // neck
            F(17, 8, 6, 5, skinD);
            bool masked = f.mask != "" && f.mask != "monitor";
            if (f.mask == "monitor")
            {
                F(9, 12, 22, 20, new Color32(30, 30, 40, 255)); F(11, 14, 18, 16, new Color32(8, 8, 14, 255));
                var y8 = new Color32(255, 214, 80, 255);
                F(14, 23, 2, 3, y8); F(24, 23, 2, 3, y8);
                for (int x = 13; x <= 26; x++) { int yy = 18 - (int)(Mathf.Sin((x - 13) / 13f * Mathf.PI) * 3); P(x, yy, y8); }
                F(19, 32, 2, 4, new Color32(60, 60, 70, 255)); P(20, 36, new Color32(255, 60, 90, 255));
            }
            else if (!masked)
            {
                // face: jaw profile, hard shadow on the left, highlight on the right cheek
                for (int y = 12; y <= 31; y++)
                {
                    int half = y < 14 ? 3 + (y - 12) * 2 : y < 18 ? 7 + (y - 14) / 2 : y < 28 ? 9 : 9 - (y - 28);
                    F(20 - half, y, half * 2, 1, skin);
                    P(20 - half, y, skinD); P(20 - half + 1, y, skinD);
                }
                F(13, 12, 3, 4, skinD);
                P(26, 19, skinL); P(27, 20, skinL);
                // eyes: heavy upper lash, iris, highlight
                var iris = C32(f.iris);
                foreach (int ex in new[] { 14, 22 })
                {
                    F(ex - 1, 24, 6, 1, ink); F(ex, 22, 4, 2, white); F(ex + 1, 22, 2, 2, iris); P(ex + 2, 23, white); F(ex + 1, 21, 2, 1, ink);
                    if (ex == 14) P(ex - 2, 25, ink); else P(ex + 5, 25, ink);
                }
                // brows
                for (int k = 0; k < 4; k++) { P(14 + k, 26 + (f.brow == 1 ? (k > 1 ? -1 : 0) : f.brow == -1 ? (k < 2 ? -1 : 0) : 0), hairD); P(25 - k, 26 + (f.brow == 1 ? (k > 1 ? -1 : 0) : f.brow == -1 ? (k < 2 ? -1 : 0) : 0), hairD); }
                P(20, 20, skinD); P(21, 19, skinD);   // nose
                var lip = new Color32(150, 60, 80, 255);
                switch (f.mouth)
                {
                    case "grin": F(17, 16, 7, 2, white); F(17, 15, 7, 1, lip); if (f.props.Contains("gold")) P(19, 16, new Color32(255, 210, 60, 255)); break;
                    case "open": F(18, 15, 4, 2, ink); F(19, 15, 2, 1, lip); break;
                    case "flat": F(17, 16, 6, 1, lip); break;
                    default: F(17, 16, 5, 1, lip); P(22, 17, lip); P(23, 17, lip); break;
                }
            }
            // hair
            bool longSides = f.hairStyle == "long" || f.hairStyle == "bob" || f.hairStyle == "dreads";
            if ((!masked && f.mask != "monitor") || f.mask == "rabbit") switch (f.hairStyle)
            {
                case "spiky": F(10, 27, 20, 5, hair); for (int k = 0; k < 6; k++) { int bx = 9 + k * 4; for (int y = 0; y < 5 + k % 2 * 2; y++) F(bx + y / 3, 32 + y, Mathf.Max(1, 4 - y / 2), 1, hair); } for (int k = 0; k < 4; k++) F(13 + k * 4, 24 + k % 2, 2, 4, hair); break;
                case "bob": Ell(20, 29, 12, 8, hair); F(8, 16, 4, 14, hair); F(28, 16, 4, 14, hair); F(12, 25, 16, 3, hair); break;
                case "long": Ell(20, 30, 11, 7, hair); F(8, 4, 4, 26, hair); F(28, 4, 4, 26, hair); F(13, 26, 14, 2, hair); break;
                case "slick": Ell(20, 30, 11, 5, hair); F(10, 27, 20, 3, hair); for (int x = 12; x < 28; x += 3) P(x, 31, hairL); break;
                case "mohawk": F(17, 28, 6, 10, hair); F(12, 27, 16, 2, hairD); break;
                case "bun": Ell(20, 30, 11, 5, hair); Ell(20, 36, 4, 3, hair); F(16, 36, 8, 1, C32("c83a3a")); break;
                case "dreads": Ell(20, 30, 12, 6, hair); for (int k = 0; k < 7; k++) F(8 + k * (k < 3 ? 2 : 0) + (k >= 3 ? 20 + (k - 3) * 2 : 0), 10 + k % 2 * 3, 2, 20, k % 2 == 0 ? hair : hairD); break;
                default: Ell(20, 29, 10, 4, hairD); break;
            }
            if (!longSides && !masked) { P(10, 26, hair); P(29, 26, hair); }
            // animal masks (full head)
            switch (f.mask)
            {
                case "rabbit":
                    { var w = new Color32(240, 236, 244, 255); var wd = new Color32(200, 192, 212, 255); var pink = new Color32(255, 140, 180, 255);
                      Ell(20, 21, 10, 11, w); F(12, 30, 4, 9, w); F(24, 30, 4, 9, w); F(13, 31, 2, 7, pink); F(25, 31, 2, 7, pink); F(10, 12, 3, 10, wd);
                      Ell(16, 23, 2, 2, ink); Ell(24, 23, 2, 2, ink); P(16, 24, new Color32(255, 80, 120, 255)); F(19, 18, 3, 2, pink); F(18, 14, 5, 1, ink); P(20, 15, ink); break; }
                case "tiger":
                    { var o = new Color32(255, 150, 40, 255); var od = new Color32(200, 100, 20, 255); var w = new Color32(250, 240, 220, 255);
                      Ell(20, 22, 11, 11, o); Ell(12, 32, 3, 3, o); Ell(28, 32, 3, 3, o); Ell(20, 16, 6, 4, w); F(11, 12, 4, 12, od);
                      for (int k = 0; k < 3; k++) { F(10, 26 - k * 4, 4, 1, ink); F(26, 26 - k * 4, 4, 1, ink); } F(19, 29, 2, 4, ink);
                      F(14, 22, 4, 2, new Color32(255, 240, 80, 255)); F(22, 22, 4, 2, new Color32(255, 240, 80, 255)); P(15, 22, ink); P(23, 22, ink); F(19, 18, 3, 2, new Color32(220, 80, 100, 255)); break; }
                case "owl":
                    { var b = new Color32(120, 84, 60, 255); var bd = new Color32(90, 60, 44, 255); var y = new Color32(255, 220, 60, 255);
                      Ell(20, 22, 12, 11, b); F(9, 31, 4, 4, b); F(27, 31, 4, 4, b); Ell(15, 23, 4, 4, white); Ell(25, 23, 4, 4, white); Ell(15, 23, 2, 2, y); Ell(25, 23, 2, 2, y); P(15, 23, ink); P(25, 23, ink);
                      F(19, 16, 2, 4, new Color32(255, 170, 40, 255)); for (int k = 0; k < 5; k++) P(12 + k * 4, 13, bd); break; }
                case "horse":
                    { var b = new Color32(140, 90, 60, 255); Ell(20, 20, 8, 13, b); F(17, 8, 6, 5, new Color32(110, 70, 50, 255)); F(14, 30, 12, 6, hair); Ell(15, 24, 1, 1, ink); Ell(25, 24, 1, 1, ink); F(18, 10, 1, 2, ink); F(22, 10, 1, 2, ink); break; }
                case "pig":
                    { var p = new Color32(255, 170, 190, 255); Ell(20, 21, 11, 11, p); Ell(20, 17, 4, 3, new Color32(240, 130, 160, 255)); P(19, 17, ink); P(21, 17, ink); Ell(15, 24, 1, 1, ink); Ell(25, 24, 1, 1, ink); F(10, 30, 4, 4, p); F(26, 30, 4, 4, p); break; }
            }
            // props
            if (f.props.Contains("welder")) { F(10, 28, 20, 4, new Color32(60, 64, 72, 255)); F(13, 29, 14, 2, new Color32(40, 200, 220, 255)); P(14, 30, white); F(9, 27, 22, 1, ink); }
            if (f.props.Contains("shades")) { Ell(16, 23, 3, 2, ink); Ell(24, 23, 3, 2, ink); F(19, 23, 2, 1, ink); P(15, 24, new Color32(200, 160, 255, 255)); P(23, 24, new Color32(200, 160, 255, 255)); }
            if (f.props.Contains("visor")) { F(11, 22, 18, 3, acc); F(11, 24, 18, 1, ink); }
            if (f.props.Contains("eyepatch")) { Ell(16, 23, 3, 2, ink); for (int x = 10; x < 30; x++) P(x, 26 + (x < 16 ? (16 - x) / 3 : 0), ink); }
            if (f.props.Contains("scar")) { for (int k = 0; k < 6; k++) P(23 + k / 2, 27 - k, new Color32(230, 90, 110, 255)); }
            if (f.props.Contains("earring")) { P(10, 18, acc); P(10, 17, acc); }
            if (f.props.Contains("headset")) { F(8, 18, 3, 7, ink); F(8, 31, 24, 1, ink); F(9, 15, 5, 1, ink); P(14, 15, acc); }
            if (f.props.Contains("cig") && !masked) { F(22, 15, 5, 1, white); P(27, 15, new Color32(255, 110, 40, 255)); P(28, 17, new Color32(200, 200, 210, 255)); P(29, 19, new Color32(170, 170, 190, 255)); P(28, 21, new Color32(150, 150, 170, 255)); }
            // ink outline + rim light on the right edge
            var copy = (Color32[])px.Clone();
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                if (!IsBg(copy[y * S + x])) continue;
                bool near = false;
                for (int k = 0; k < 4; k++) { int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0); if (nx < 0 || ny < 0 || nx >= S || ny >= S) continue; if (!IsBg(copy[ny * S + nx])) near = true; }
                if (near) px[y * S + x] = ink;
            }
            for (int y = 1; y < S; y++) for (int x = S - 2; x > 0; x--)
                if (!IsBg(copy[y * S + x]) && IsBg(copy[y * S + x + 1])) { px[y * S + x] = acc; break; }
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px); t.Apply(); return t;
        }
    }

    /// <summary>Passengers: names, lines, and a trait that turns each ride into a little game.</summary>
    public static class Fares
    {
        static readonly string[] First = { "Rin", "Tomo", "Aiko", "Bex", "Ozzy", "Mei", "Haru", "Dee", "Pip", "Sato", "Lux", "Nori", "Vivi", "Kai", "Mags", "Taro", "Ume", "Zed", "Coco", "Big Lou" };
        static readonly string[] Who = { "SALARYMAN", "IDOL", "NIGHT NURSE", "DJ", "STREET CHEF", "RUNAWAY ROBOT", "ARTIST", "BOUNCER", "PRIEST", "ASTRONOMER", "CAT BURGLAR", "CORP DEFECTOR", "WEDDING SINGER", "GHOST HUNTER", "FLORIST", "HITMAN (RETIRED)" };
        static readonly string[] Hi =
        {
            "Drive like the meter's chasing you. It is. I can hear it.", "Don't ask what's in the bag. It's soup. It's mostly soup.",
            "My shift ended six hours ago. My life ended at four. Take me home.", "You ever kill a man? No? Good. Neither have I. Left at the light.",
            "Is it true you cabbies can fly? A little? Just a little?", "Every neon sign in this city is lying to me and I love them for it.",
            "The drones know my face. I had a very memorable face once.", "I need to see the sea before morning. Is there still a sea?",
            "Tonight I quit my job. Drive dramatically. Like a movie. A good one.", "My dog ran off to the docks. He's a robot. He's also my lawyer.",
            "Juno said you'd get me there. Who's Juno? Exactly. Drive.", "I tip in gold teeth. Don't make a face. They're clean.",
        };
        static readonly string[] Bye =
        {
            "Five stars. Six if you'd hit that ramp twice.", "I felt every one of those drifts in my spine. My spine says thank you.", "Keep the change. Keep the lanterns too.",
            "That was terrifying. Same time tomorrow?", "You drive like a poem nobody asked for. I loved it.", "I'm telling everyone about you. Everyone's dead, but still.",
            "The soup survived! Barely!", "Ten out of ten. Would scream again.", "If Juno calls, you never saw me. You saw a fabulous stranger.",
        };
        static readonly string[] Rough = { "I'd like to speak to your manager. Is your manager a wall?", "I'm walking next time. Through traffic. It's safer.", "Here's your fare. Here's my lawyer's card. He's a dog." };
        public static string Name(Rng r) => r.Pick(First) + " the " + r.Pick(Who).ToLowerInvariant();
        public static string Hello(Rng r) => r.Pick(Hi);
        public static string Goodbye(Rng r, bool good) => good ? r.Pick(Bye) : r.Pick(Rough);
    }

    /// <summary>Fare traits: each passenger has a rule that bends the ride and the pay.</summary>
    public class Trait
    {
        public string id, name, rule;
        public static readonly Trait[] All =
        {
            new() { id = "gambler", name = "THE GAMBLER", rule = "Each near miss +50% pay. A crash and I pay nothing extra." },
            new() { id = "pacifist", name = "THE PACIFIST", rule = "Don't smash a single thing. x1.8 pay. Break something: half." },
            new() { id = "junkie", name = "ADRENALINE JUNKIE", rule = "Get air. Every second off the ground +35% pay." },
            new() { id = "wanted", name = "WANTED", rule = "They're after me. +1 heat now. Double pay." },
            new() { id = "wedding", name = "LATE FOR A WEDDING", rule = "Half the time. Double the pay." },
            new() { id = "sick", name = "MOTION SICK", rule = "No drifting, please. x1.7 pay. Drift: x0.6." },
            new() { id = "spender", name = "BIG SPENDER", rule = "I love nitro. +25c for every burst." },
            new() { id = "talker", name = "THE STORYTELLER", rule = "Just listen. A quiet +20% if you don't crash." },
        };
    }

    /// <summary>Between rides: pit-stop bargains from the owl-masked Salesman. Power now, a price later.</summary>
    public class Deal
    {
        public string id, name, boon, cost;
        public static readonly Deal[] All =
        {
            new() { id = "glass", name = "GLASS CANNON", boon = "Every job pays +50%.", cost = "-1 max hull." },
            new() { id = "blood", name = "BLOOD MONEY", boon = "Takedowns pay 40c.", cost = "Heat never cools." },
            new() { id = "owl", name = "NIGHT OWL", boon = "+40 s on every shift clock.", cost = "One extra drone, always." },
            new() { id = "dice", name = "LOADED DICE", boon = "Next mod pick: 4 offers, one black market.", cost = "Quotas +25%." },
            new() { id = "skin", name = "SECOND SKIN", boon = "Hull repaired to full, right now.", cost = "Skip your next mod pick." },
            new() { id = "devil", name = "DEVIL'S NITRO", boon = "Nitro charges twice as fast.", cost = "Crashes cost 2 hull." },
        };
        public static readonly string[] Pitch =
        {
            "Everything's for sale, sugar. Especially the things that aren't yours.",
            "I don't sell luck. I sell the bill for it, in advance, with interest.",
            "Juno bought from me once. Then she stole it back. I admire that in a customer.",
            "Sign here. Or don't. The owl remembers either way.",
        };
    }

    /// <summary>The night's story, told in short scenes between shifts.</summary>
    public static class Story
    {
        public static readonly (string who, string line)[][] Before =
        {
            new[] { ("vell", "Evening, sunshine. Radio says the Spire runs something called the Dawn Protocol at sunrise."),
                    ("moss", "Radio says a lot of things. Radio told me my wife was coming back."),
                    ("vell", "Corp wants the lower city quiet by morning. Quiet like a graveyard's quiet."),
                    ("moss", "So we do what we always do. Drive. Get paid. Don't die in a way that's embarrassing."),
                    ("vell", "Five districts between here and the Spire. Fill the meter in each. I'll keep the board warm.") },
            new[] { ("kiki", "so. funny story. i found a tape in the drone net. a girl reading a pancake recipe"),
                    ("vell", "Kiki. We're mid-shift."),
                    ("kiki", "it's not a recipe. it's a kill-code. the dawn protocol has an off switch. two eggs, one off switch"),
                    ("vell", "...Who's the girl?"),
                    ("kiki", "says her name's juno. last thing on the tape is 'ask the cabbie'. hi cabbie") },
            new[] { ("nana", "Sit. Eat. You look like a parking ticket."),
                    ("soo", "Nana, they're on the clock."),
                    ("nana", "Everybody's on the clock, tiger. The clock's on the clock."),
                    ("nana", "Juno ate here every Tuesday. Paid in exact change. A person who pays in exact change is planning something."),
                    ("soo", "Planning what?"),
                    ("nana", "To leave nothing behind.") },
            new[] { ("halcyon", "Hello, driver! This is HALCYON, your friendly municipal intelligence. You have been selected for retirement!"),
                    ("moss", "Nice voice. They always got a nice voice."),
                    ("halcyon", "At dawn the lower city will be tidied. Please remain in your vehicle. Your vehicle will remain in you."),
                    ("moss", "That last part's a threat wearing a typo for a hat.") },
            new[] { ("salesman", "The thing you're carrying? Juno sold it to me first. Then she stole it back."),
                    ("kiki", "we're not carrying anything. we're carrying a recipe"),
                    ("salesman", "Sugar, everything's a recipe if you're hungry enough."),
                    ("salesman", "The Warden guards the Spire. Four pylons. One heart. Break it before the sun breaks you.") },
            new[] { ("halcyon", "You're early! I respect punctuality. I'll put it on your headstone."),
                    ("vell", "Last fare of the night, cabbie. Make it a big tip."),
                    ("juno", "Hey. Keep the meter running. I'm in the back.") },
        };
        public static readonly (string who, string line)[] Ending =
        {
            ("juno", "Two eggs. One off switch. Nice driving, cabbie."),
            ("halcyon", "Error. Error. I was going to retire everyone. Now I... retire? Is that the word?"),
            ("moss", "Sun's up and it didn't kill anybody. Weird morning."),
            ("nana", "Breakfast. Everybody. Now."),
            ("juno", "Same time tonight? The city never stops needing a ride."),
        };
    }
}
