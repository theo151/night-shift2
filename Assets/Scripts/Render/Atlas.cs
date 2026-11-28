using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// The world atlas, painted pixel by pixel at boot (256², point-sampled, 6 texels per metre so a texel ≈ a screen pixel).
    /// RGB is the colour (tinted by vertex colour), alpha packs emission like the vertex colours (1 lit … 0 glow ×7).
    /// Regions: facades, office glass, shopfronts, vertical and horizontal neon signs, billboards, graffiti.
    /// </summary>
    public static class Atlas
    {
        public const int Size = 512;
        public static Texture2D Tex => tex ??= Paint();
        static Texture2D tex; static Color32[] px;

        public const int FacW = 24, FacH = 20, ShopW = 24, ShopH = 16, VSignW = 6, VSignH = 30, HSignW = 32, HSignH = 8, BillW = 48, BillH = 24, GrafW = 24, GrafH = 16;
        public static RectInt Facade(int style, int v) => new(v * FacW, 8 + style * FacH, FacW, FacH);   // style 0 flats, 1 old town, 2 office glass
        public const int FacVariants = 10;
        public static RectInt Shop(int v) => new(v * ShopW, 68, ShopW, ShopH);
        public const int ShopVariants = 10;
        public static RectInt VSign(int v) => new(v * VSignW, 84, VSignW, VSignH);
        public const int VSignVariants = 24;
        public static RectInt HSign(int v) => new((v % 8) * HSignW, 114 + (v / 8) * HSignH, HSignW, HSignH);
        public static readonly string[] HWords = { "RAMEN", "BAR", "HOTEL", "24H", "NOODLE", "CLUB", "TAXI", "SAKE", "ARCADE", "FOOD", "OPEN", "KARAOKE", "PARTS", "TATTOO", "DUMPLING", "MOTEL" };
        public static RectInt Bill(int v) => new((v % 2) * BillW * 4, 256 + (v / 2) * BillH, BillW, BillH);   // frame 0; frames 1-3 follow to the right (animated in NSToon)
        public const int BillVariants = 10;
        public static RectInt Graf(int v) => new(v * GrafW, 178, GrafW, GrafH);
        public const int GrafVariants = 10;
        public static RectInt Grate => new(8, 0, 8, 8);
        public static RectInt Asphalt(int v) => new(v * 24, 196, 24, 24);      // 4 m tiles
        public static RectInt Paving(int v) => new(96 + (v % 4) * 12, 196 + (v / 4) * 12, 12, 12);   // 2 m tiles
        public static RectInt Grass(int v) => new(144 + v * 12, 196, 12, 12);

        static void Put(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < Size && y < Size) px[y * Size + x] = c; }
        static Color32 Rgb(int r, int g, int b, float e = 0) => new((byte)Mathf.Clamp(r, 0, 255), (byte)Mathf.Clamp(g, 0, 255), (byte)Mathf.Clamp(b, 0, 255), (byte)Mathf.RoundToInt(255 * (1 - Mathf.Clamp(e, 0, 7) / 7f)));
        static Color32 Sc(Color32 c, float k) => new((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);
        static void Fill(int x, int y, int w, int h, Color32 c) { for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) Put(x + i, y + j, c); }

        // 3×5 pixel font, rows top → bottom
        const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        static readonly string[] Font3 = { ".#.#.#####.##.#", "##.#.###.#.###.", ".###..#..#...##", "##.#.##.##.###.", "####..##.#..###", "####..##.#..#..", ".###..#.##.#.##", "#.##.#####.##.#", "###.#..#..#.###", "..#..#..##.#.#.", "#.##.###.#.##.#", "#..#..#..#..###", "#.########.##.#", "##.#.##.##.##.#", ".#.#.##.##.#.#.", "##.#.###.#..#..", ".#.#.##.###..##", "##.#.###.#.##.#", ".###...#...###.", "###.#..#..#..#.", "#.##.##.##.####", "#.##.##.##.#.#.", "#.##.########.#", "#.##.#.#.#.##.#", "#.##.#.#..#..#.", "###..#.#.#..###", "####.##.##.####", ".#.##..#..#.###", "##...#.#.#..###", "##...#.#...###.", "#.##.####..#..#", "####..##...###.", ".###..####.####", "###..#.#..#..#.", "####.#####.####", "####.####..###." };
        static string Glyph3(char ch)
        {
            int i = Letters.IndexOf(char.ToUpperInvariant(ch)); if (i < 0) return null;
            return Font3[i];
        }
        /// <summary>Draws a word in the 3×5 font, top-left at (x, yTop). Returns the width.</summary>
        public static int Word(Color32[] buf, int stride, int x, int yTop, string w, Color32 c)
        {
            int cx = x;
            foreach (var ch in w)
            {
                if (ch == ' ') { cx += 3; continue; }
                var g = Glyph3(ch); if (g == null) continue;
                for (int r = 0; r < 5; r++) for (int k = 0; k < 3; k++) if (g[r * 3 + k] == '#') { int X = cx + k, Y = yTop - r; if (X >= 0 && Y >= 0 && X < stride && Y * stride + X < buf.Length) buf[Y * stride + X] = c; }
                cx += 4;
            }
            return cx - x - 1;
        }
        public static int WordWidth(string w) { int n = 0; foreach (var ch in w) n += ch == ' ' ? 3 : 4; return Mathf.Max(0, n - 1); }

        static Texture2D Paint()
        {
            px = new Color32[Size * Size];
            for (int i = 0; i < px.Length; i++) px[i] = Rgb(255, 255, 255);
            var r = new Rng(1207);
            Fill(8, 0, 8, 8, Rgb(60, 62, 70)); for (int i = 0; i < 8; i += 2) Fill(8 + i, 0, 1, 8, Rgb(25, 25, 30));   // drain grate

            // ---------------------------------------------------------------- facades (3 styles × 10)
            Color32[] warm = { Rgb(255, 196, 120, 2.4f), Rgb(255, 170, 110, 2.2f), Rgb(255, 214, 150, 2.6f) };
            for (int style = 0; style < 3; style++)
                for (int v = 0; v < FacVariants; v++)
                {
                    int ox = v * FacW, oy = 8 + style * FacH;
                    for (int y = 0; y < FacH; y++) for (int x = 0; x < FacW; x++)
                    {
                        int n = 236 + r.I(-10, 8); if (style == 1 && r.P(.08f)) n -= 30;
                        Put(ox + x, oy + y, Rgb(n, n, n));
                    }
                    Fill(ox, oy, FacW, 1, Rgb(178, 178, 182)); Fill(ox, oy + FacH - 1, FacW, 1, Rgb(205, 205, 210));   // floor ledge
                    if (style == 2)
                    {
                        // curtain wall: full-height glass with mullions; some floors lit
                        bool lit = v % 3 != 0; var g = lit ? (v % 2 == 0 ? Rgb(150, 220, 255, 1.6f) : Rgb(255, 210, 160, 1.8f)) : Rgb(52, 62, 92);
                        Fill(ox + 1, oy + 2, FacW - 2, FacH - 4, g);
                        for (int x = 0; x < FacW; x += 6) Fill(ox + x, oy + 1, 1, FacH - 2, Rgb(120, 125, 140));
                        if (!lit) for (int k = 0; k < 5; k++) Put(ox + 3 + k, oy + 4 + k, Rgb(110, 130, 170));
                        if (lit && v % 4 == 1) Fill(ox + 8, oy + 3, 3, 5, Rgb(40, 30, 50, .5f));   // a figure at the glass
                        continue;
                    }
                    int wx = 4, wy = 5, ww = 16, wh = 11;
                    Fill(ox + wx - 1, oy + wy - 1, ww + 2, wh + 2, Rgb(150, 150, 158));   // frame
                    Fill(ox + wx - 2, oy + wy - 2, ww + 4, 1, Rgb(196, 196, 200));      // sill
                    Color32 glass = Rgb(38, 46, 72);
                    switch (v)
                    {
                        case 1: case 5: glass = warm[(v + style) % 3]; break;
                        case 2: glass = Rgb(120, 214, 255, 1.9f); break;
                        case 3: glass = Rgb(255, 120, 190, 2.0f); break;
                        case 7: glass = Rgb(110, 90, 255, 1.8f); break;
                    }
                    Fill(ox + wx, oy + wy, ww, wh, glass);
                    if (v == 0 || v == 4 || v == 6 || v == 9) for (int k = 0; k < 6; k++) Put(ox + wx + 3 + k, oy + wy + 2 + k, Rgb(70, 84, 120));   // reflection
                    if (v == 1) Fill(ox + wx, oy + wy + 6, 7, 5, Sc(glass, .55f));                                                     // curtain
                    if (v == 2) for (int y = 1; y < wh; y += 2) Fill(ox + wx, oy + wy + y, ww, 1, Sc(glass, .6f));                      // blinds
                    if (v == 3) { Fill(ox + wx + 10, oy + wy, 3, 4, Rgb(40, 120, 60)); Fill(ox + wx + 9, oy + wy + 3, 5, 3, Rgb(60, 160, 80)); }   // plant
                    if (v == 5) { Fill(ox + wx + 5, oy + wy, 4, 6, Rgb(60, 40, 40, 1)); Fill(ox + wx + 6, oy + wy + 6, 2, 2, Rgb(60, 40, 40, 1)); } // someone home
                    if (v == 6) Fill(ox + wx + 7, oy + wy, 2, wh, Rgb(150, 150, 158));
                    if (v == 4) { Fill(ox + wx + 9, oy + 1, 6, 4, Rgb(170, 175, 180)); for (int k = 0; k < 5; k += 2) Fill(ox + wx + 10 + k, oy + 2, 1, 2, Rgb(90, 95, 100)); }   // AC unit
                    if (v == 8) { Fill(ox + wx, oy + wy, ww, wh, Rgb(120, 82, 52)); for (int y = 0; y < wh; y += 3) Fill(ox + wx, oy + wy + y, ww, 1, Rgb(84, 56, 36)); }        // boarded
                    if (v == 9) { Fill(ox + wx - 2, oy + wy - 1, ww + 4, 1, Rgb(60, 60, 70)); for (int x = 0; x < ww + 4; x += 2) Fill(ox + wx - 2 + x, oy + wy - 1, 1, 4, Rgb(60, 60, 70)); Fill(ox + wx - 2, oy + wy + 3, ww + 4, 1, Rgb(60, 60, 70)); }   // balcony rail
                    if (style == 1 && v % 2 == 0) { for (int k = 0; k < 7; k++) Put(ox + r.I(0, FacW), oy + r.I(0, 4), Rgb(70, 130, 70)); }   // moss
                }

            // ---------------------------------------------------------------- shopfronts
            for (int v = 0; v < ShopVariants; v++)
            {
                int ox = v * ShopW, oy = 68;
                Fill(ox, oy, ShopW, ShopH, Rgb(70, 66, 78));
                Fill(ox, oy + 12, ShopW, 4, Rgb(40, 36, 48));   // sign band (signs mount here)
                Color32 glow = v switch { 0 => Rgb(255, 180, 110, 2.2f), 1 => Rgb(255, 120, 90, 2f), 2 => Rgb(110, 220, 255, 2.2f), 3 => Rgb(255, 160, 210, 1.8f), 4 => Rgb(180, 110, 255, 2f), 6 => Rgb(130, 255, 170, 2f), 7 => Rgb(255, 230, 140, 2.4f), 8 => Rgb(255, 110, 200, 2.2f), _ => Rgb(255, 200, 140, 2f) };
                if (v == 5)
                {   // shutter down
                    Fill(ox + 1, oy, ShopW - 2, 11, Rgb(150, 150, 160)); for (int y = 0; y < 11; y += 2) Fill(ox + 1, oy + y, ShopW - 2, 1, Rgb(110, 110, 120));
                    Word(px, Size, ox + 5, oy + 8, "24H", Rgb(255, 80, 140, 1.5f)); continue;
                }
                Fill(ox + 1, oy, ShopW - 2, 11, glow);
                Fill(ox + 1, oy + 3, ShopW - 2, 1, Sc(glow, .5f)); Fill(ox + 1, oy + 7, ShopW - 2, 1, Sc(glow, .5f));   // shelves
                for (int k = 0; k < 9; k++) { var c = Rgb(r.I(60, 255), r.I(60, 255), r.I(60, 255), 1.4f); Put(ox + 2 + r.I(0, 20), oy + 4 + (k % 2) * 4, c); Put(ox + 2 + r.I(0, 20), oy + 1 + (k % 2) * 4, c); }
                Fill(ox + 2, oy, ShopW - 4, 2, Rgb(50, 40, 50, .3f));   // counter
                if (v == 1) for (int k = 0; k < 4; k++) Fill(ox + 3 + k * 5, oy + 9, 2, 2, Rgb(255, 60, 50, 3));   // lanterns
                if (v == 6) { Fill(ox + 10, oy + 4, 4, 1, Rgb(255, 255, 255, 3)); Fill(ox + 11, oy + 3, 2, 3, Rgb(255, 255, 255, 3)); }   // pharmacy cross
                if (v == 9) for (int k = 0; k < 6; k++) Fill(ox + 2 + k * 3, oy + 5, 2, 3, Rgb(r.I(80, 255), r.I(80, 255), 255, 3));      // arcade cabinets
                Fill(ox + 11, oy, 2, 11, Rgb(70, 66, 78));   // door frame split
            }

            // ---------------------------------------------------------------- vertical neon signs
            for (int v = 0; v < VSignVariants; v++)
            {
                int ox = v * VSignW, oy = 84;
                Fill(ox, oy, VSignW, VSignH, Rgb(26, 20, 36));
                Fill(ox, oy, 1, VSignH, Rgb(255, 255, 255, 2.4f)); Fill(ox + VSignW - 1, oy, 1, VSignH, Rgb(255, 255, 255, 2.4f));
                Fill(ox, oy, VSignW, 1, Rgb(255, 255, 255, 2.4f)); Fill(ox, oy + VSignH - 1, VSignW, 1, Rgb(255, 255, 255, 2.4f));
                for (int gIdx = 0; gIdx < 4; gIdx++)
                {
                    int gy = oy + 2 + gIdx * 7;
                    // kanji-ish: a few strokes in a 4×5 cell
                    int strokes = r.I(3, 5);
                    for (int s = 0; s < strokes; s++)
                    {
                        if (r.P(.5f)) { int yy = gy + r.I(0, 5); Fill(ox + 1, yy, 4, 1, Rgb(255, 255, 255, 5)); }
                        else { int xx = ox + 1 + r.I(0, 4); int y0 = r.I(0, 3); Fill(xx, gy + y0, 1, r.I(2, 5 - y0 + 1), Rgb(255, 255, 255, 5)); }
                    }
                }
            }
            // ---------------------------------------------------------------- horizontal neon words
            for (int v = 0; v < 16; v++)
            {
                var rr = HSign(v);
                Fill(rr.x, rr.y, rr.width, rr.height, Rgb(26, 20, 36));
                for (int x = 0; x < rr.width; x++) { Put(rr.x + x, rr.y, Rgb(255, 255, 255, 2)); Put(rr.x + x, rr.y + rr.height - 1, Rgb(255, 255, 255, 2)); }
                var w = HWords[v]; int ww = WordWidth(w);
                Word(px, Size, rr.x + (rr.width - ww) / 2, rr.y + 6, w, Rgb(255, 255, 255, 5.5f));
            }

            // ---------------------------------------------------------------- billboards
            string[] brands = { "KAIJU", "NOVA", "ZEN", "SPIRE", "DREAM", "VOLT", "MOCHI", "HALO", "ONSEN", "ORBIT" };
            Color32[][] pairs = {
                new[] { Rgb(255, 70, 140), Rgb(70, 30, 120) }, new[] { Rgb(40, 200, 255), Rgb(20, 30, 90) }, new[] { Rgb(255, 180, 60), Rgb(160, 40, 60) },
                new[] { Rgb(170, 90, 255), Rgb(30, 20, 70) }, new[] { Rgb(255, 120, 200), Rgb(60, 140, 255) }, new[] { Rgb(120, 255, 170), Rgb(20, 70, 80) },
                new[] { Rgb(255, 220, 230), Rgb(240, 90, 140) }, new[] { Rgb(255, 255, 160), Rgb(255, 90, 60) }, new[] { Rgb(255, 150, 90), Rgb(40, 50, 120) }, new[] { Rgb(90, 160, 255), Rgb(200, 40, 140) } };
            string[] slogans = { "BUY", "NOW", "OBEY", "LOVE", "SLEEP", "DREAM", "NEW", "WAKE", "EAT", "PRAY" };
            for (int v = 0; v < BillVariants; v++)
                for (int fr = 0; fr < 4; fr++)
                {
                    var r0 = Bill(v); var rr = new RectInt(r0.x + fr * BillW, r0.y, BillW, BillH); var a = pairs[v][0]; var b = pairs[v][1];
                    float hue = fr * .08f;
                    for (int y = 0; y < BillH; y++)
                    {
                        float t = y / (float)(BillH - 1);
                        var c = new Color32((byte)Mathf.Lerp(b.r, a.r, t), (byte)Mathf.Lerp(b.g, a.g, t + hue), (byte)Mathf.Lerp(b.b, a.b, t), 0);
                        bool scan = y == (BillH - 1 - fr * 6 % BillH);
                        for (int x = 0; x < BillW; x++)
                        {
                            bool hi = ((x + y) & 1) == 0 && (t * 4 % 1) > .5f;
                            int k = hi ? 18 : 0; if (scan) k += 40;
                            Put(rr.x + x, rr.y + y, Rgb(c.r + k, c.g + k, c.b + k, 1.5f));
                        }
                    }
                    int cx = rr.x + 34, cy = rr.y + 12 + (v % 5 == 2 ? (fr == 1 ? 1 : fr == 3 ? -1 : 0) : 0);
                    switch (v % 5)
                    {
                        case 0: for (int y = -9; y <= 9; y++) for (int x = -9; x <= 9; x++) if (x * x + y * y <= 81 && ((y + fr * 2 + 99) % 3 != 0 || y > 2)) Put(cx + x, cy + y, Rgb(255, 240, 200, 2.6f)); break;
                        case 1: for (int y = -8; y <= 8; y++) for (int x = -6; x <= 6; x++) if (x * x * 1.4f + y * y <= 60) Put(cx + x, cy + y, Rgb(40, 30, 60, 1)); if (fr != 3) { Fill(cx - 3, cy + 1, 2, 1, Rgb(120, 255, 255, 4)); Fill(cx + 2, cy + 1, 2, 1, Rgb(120, 255, 255, 4)); } Fill(cx - 1, cy - 4, 3, fr % 2 == 0 ? 1 : 2, Rgb(255, 80, 160, 3)); break;
                        case 2: Fill(cx - 4, cy - 9, 8, 16, Rgb(250, 250, 255, 2.2f)); Fill(cx - 4, cy - 2, 8, 4, b); Fill(cx - 2, cy + 7, 4, 2, Rgb(200, 200, 210, 1.5f)); Put(cx + 6 - fr * 3, cy + 6 - fr, Rgb(255, 255, 255, 5)); break;
                        case 3: { int R = 8 - (fr % 2) * 2; for (int y = -8; y <= 8; y++) for (int x = -8; x <= 8; x++) if (Mathf.Abs(x) + Mathf.Abs(y) <= R && (Mathf.Abs(x) + Mathf.Abs(y) + fr) % 3 != 1) Put(cx + x, cy + y, Rgb(255, 255, 255, 3)); break; }
                        default: Fill(cx - 7, cy - 6, 14, 10, Rgb(255, 255, 255, 2.4f)); Fill(cx - 7, cy + 4, 4, 4, Rgb(255, 255, 255, 2.4f)); Fill(cx + 3, cy + 4, 4, 4, Rgb(255, 255, 255, 2.4f)); if (fr != 2) { Fill(cx - 4, cy - 2, 2, 2, b); Fill(cx + 2, cy - 2, 2, 2, b); } Fill(cx + 7, cy - 4 + (fr % 2) * 3, 3, 3, Rgb(255, 255, 255, 2.4f)); break;
                    }
                    Word(px, Size, rr.x + 3, rr.y + 19, fr == 3 ? slogans[v] : brands[v], Rgb(255, 255, 255, 4));
                    Fill(rr.x + 3, rr.y + 3, fr == 3 ? 6 : 18, 1, Rgb(255, 255, 255, 2)); Fill(rr.x + 3, rr.y + 6, 4 + fr * 3, 1, Rgb(255, 255, 255, 1.6f));
                    for (int x = 0; x < BillW; x++) { Put(rr.x + x, rr.y, Rgb(20, 16, 26)); Put(rr.x + x, rr.y + BillH - 1, Rgb(20, 16, 26)); }
                }

            // ---------------------------------------------------------------- graffiti
            for (int v = 0; v < GrafVariants; v++)
            {
                int ox = v * GrafW, oy = 178;
                Fill(ox, oy, GrafW, GrafH, Rgb(255, 255, 255));
                var c1 = Rgb(r.I(120, 255), r.I(40, 200), r.I(120, 255)); var c2 = Rgb(r.I(40, 255), r.I(180, 255), r.I(60, 255), .8f);
                float e = v % 3 == 0 ? .9f : 0;
                for (int k = 0; k < 3; k++)
                {
                    int bx = ox + 3 + k * 6, by = oy + 3 + r.I(0, 3), bw = r.I(5, 8), bh = r.I(6, 10);
                    for (int y = -1; y <= bh; y++) for (int x = -1; x <= bw; x++)
                    {
                        bool inside = x >= 0 && x < bw && y >= 0 && y < bh && !(x == 0 && y == 0) && !(x == bw - 1 && y == bh - 1);
                        if (inside) Put(bx + x, by + y, (x + y) % 4 == 0 ? Rgb(c2.r, c2.g, c2.b, e) : Rgb(c1.r, c1.g, c1.b, e));
                        else if (x >= -1 && y >= -1 && x <= bw && y <= bh && r.P(.85f)) Put(bx + x, by + y, Rgb(20, 18, 30));
                    }
                }
            }

            // ---------------------------------------------------------------- ground tiles (tinted by vertex colour)
            for (int v = 0; v < 4; v++)
            {
                var rr = Asphalt(v);
                for (int y = 0; y < 24; y++) for (int x = 0; x < 24; x++) { int n = 226 + r.I(-14, 10); if (r.P(.04f)) n += 22; Put(rr.x + x, rr.y + y, Rgb(n, n, n + 4)); }
                if (v == 1) { int x = r.I(3, 20), y = r.I(3, 20); for (int k = 0; k < 14; k++) { Put(rr.x + x, rr.y + y, Rgb(150, 150, 156)); x = Mathf.Clamp(x + r.I(-1, 2), 0, 23); y = Mathf.Clamp(y + 1, 0, 23); } }   // crack
                if (v == 2) { int cx = r.I(6, 18), cy = r.I(6, 18); for (int y = -3; y <= 3; y++) for (int x = -4; x <= 4; x++) if (x * x / 16f + y * y / 9f < 1) Put(rr.x + cx + x, rr.y + cy + y, Rgb(176, 172, 190)); }   // oil stain
                if (v == 3) { Fill(rr.x + 4, rr.y + 5, 12, 9, Rgb(244, 242, 246)); for (int x = 4; x < 16; x++) { Put(rr.x + x, rr.y + 5, Rgb(205, 205, 210)); Put(rr.x + x, rr.y + 13, Rgb(205, 205, 210)); } }   // patch
            }
            for (int v = 0; v < 8; v++)
            {
                var rr = Paving(v); int n0 = 238 + r.I(-6, 6);
                for (int y = 0; y < 12; y++) for (int x = 0; x < 12; x++) Put(rr.x + x, rr.y + y, Rgb(n0 + r.I(-5, 4), n0 + r.I(-5, 4), n0 + r.I(-3, 4)));
                int step = v < 4 ? 6 : 4;
                for (int k = 0; k < 12; k += step) { Fill(rr.x + k, rr.y, 1, 12, Rgb(196, 192, 200)); Fill(rr.x, rr.y + k, 12, 1, Rgb(196, 192, 200)); }
                if (v % 3 == 0) { Put(rr.x + r.I(1, 11), rr.y + r.I(1, 11), Rgb(120, 170, 110)); Put(rr.x + r.I(1, 11), rr.y + r.I(1, 11), Rgb(120, 170, 110)); }   // weeds
            }
            for (int v = 0; v < 2; v++)
            {
                var rr = Grass(v);
                for (int y = 0; y < 12; y++) for (int x = 0; x < 12; x++) { int n = 228 + r.I(-16, 16); Put(rr.x + x, rr.y + y, Rgb(n - 10, n + 8, n - 14)); }
                for (int k = 0; k < 4; k++) Put(rr.x + r.I(0, 12), rr.y + r.I(0, 12), v == 0 ? Rgb(255, 200, 230, .6f) : Rgb(255, 240, 160, .6f));   // tiny flowers
            }

            var tx = new Texture2D(Size, Size, TextureFormat.RGBA32, false, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "NSAtlas" };
            tx.SetPixels32(px); tx.Apply(false, false);
            return tx;
        }
        public static Color32[] Pixels { get { if (tex == null) Paint(); return px; } }
    }
}
