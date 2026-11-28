using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>
    /// Pixel UI kit. The canvas is scaled by the same integer factor as the world, so one UI unit is one art pixel and the
    /// pixel fonts (Silkscreen 8/16, Pixelify for the logo) land on whole pixels. Panels are chamfered 9-slices with a
    /// 1-px frame and a hard drop shadow.
    /// </summary>
    public static class UI
    {
        public static Font Body, Bold, Logo;
        public static readonly Color Ink = H("120c1c"), Plum = H("1e1430"), Plum2 = H("2a1e44"), Line = H("5a4a86"), Hi = H("8a7ac0"), Text = H("f2eaff"), Dim = H("9a8ab8"),
            Pink = H("ff4fa0"), Gold = H("ffd36a"), Cyan = H("3ad6ff"), Mint = H("5affb0"), Red = H("ff3a5a"), Violet = H("c84cff"), Orange = H("ff7a3a");
        public static Color H(string h) { int v = Convert.ToInt32(h, 16); return new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f); }
        public static Color A(Color c, float a) { c.a = a; return c; }

        static Sprite fill, frame, solid; static readonly Dictionary<string, Sprite> icons = new();
        public static Sprite Fill => fill ??= Make9(true);
        public static Sprite Frame => frame ??= Make9(false);
        public static Sprite Solid { get { if (solid == null) { var t = Tex(1, 1); t.SetPixel(0, 0, Color.white); t.Apply(); solid = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1); } return solid; } }
        static Texture2D Tex(int w, int h) => new(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        static Sprite Make9(bool filled)
        {
            var t = Tex(8, 8);
            for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++)
            {
                bool corner = (x == 0 || x == 7) && (y == 0 || y == 7);
                bool edge = x == 0 || x == 7 || y == 0 || y == 7;
                t.SetPixel(x, y, corner ? Color.clear : filled ? Color.white : edge ? Color.white : Color.clear);
            }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, 8, 8), new Vector2(.5f, .5f), 1, 0, SpriteMeshType.FullRect, new Vector4(3, 3, 3, 3));
        }

        static readonly Dictionary<string, string[]> IconBits = new()
        {
            ["coin"] = new[] { "..###..", ".#####.", "##.#.##", "##.#.##", "##.#.##", ".#####.", "..###.." },
            ["heat"] = new[] { ".......", "..###..", ".#...#.", "#..#..#", ".#...#.", "..###..", "......." },
            ["hull"] = new[] { ".##.##.", "#######", "#######", ".#####.", "..###..", "...#...", "......." },
            ["scrap"] = new[] { "...#...", ".#####.", ".##.##.", "###.###", ".##.##.", ".#####.", "...#..." },
            ["clock"] = new[] { "..###..", ".#.#.#.", "#..#..#", "#..##.#", "#.....#", ".#...#.", "..###.." },
            ["bolt"] = new[] { "....##.", "...##..", "..####.", "...##..", "..##...", ".##....", "##....." },
            ["star"] = new[] { "...#...", "..###..", "#######", ".#####.", "..###..", ".##.##.", "#.....#" },
            ["arrow"] = new[] { "...#...", "..###..", ".#####.", "#######", "..###..", "..###..", "..###.." },
            ["fare"] = new[] { "..##...", "..##...", ".####..", "#.##.#.", "..##...", ".#..#..", ".#..#.." },
            ["parcel"] = new[] { "#######", "#..#..#", "#..#..#", "#######", "#.....#", "#.....#", "#######" },
            ["drone"] = new[] { "#.....#", ".#####.", "#.###.#", ".#####.", "..#.#..", "...#...", "......." },
            ["rep"] = new[] { ".#...#.", "###.###", ".#...#.", ".......", "#.....#", ".#...#.", "..###.." },
            ["gate"] = new[] { "#######", "#.....#", "#.###.#", "#.#.#.#", "#.###.#", "#.....#", "#.....#" },
            ["pause"] = new[] { ".......", ".##.##.", ".##.##.", ".##.##.", ".##.##.", ".##.##.", "......." },
            ["DRIFT"] = new[] { "....#..", "...#...", "..#..#.", ".#..#..", "#..#...", "..#....", ".#....." },
            ["AIR"] = new[] { "...#...", "..#.#..", ".#...#.", "...#...", "..#.#..", ".#...#.", "......." },
            ["RAM"] = new[] { "##.....", "###....", "####...", "#####..", "####...", "###....", "##....." },
            ["HEAT"] = new[] { "...#...", "..##...", "..###..", ".####..", ".#####.", "#######", ".#####." },
            ["FARE"] = new[] { "..###..", ".#####.", "##.#.##", "#######", ".#.#.#.", "..###..", "...#..." },
            ["NITRO"] = new[] { "....##.", "...##..", "..####.", "...##..", "..##...", ".##....", "##....." },
        };
        public static Sprite Icon(string id)
        {
            if (icons.TryGetValue(id, out var s)) return s;
            var bits = IconBits.TryGetValue(id, out var b) ? b : IconBits["star"];
            var t = Tex(9, 9);
            for (int y = 0; y < 9; y++) for (int x = 0; x < 9; x++) t.SetPixel(x, y, Color.clear);
            // 1-px dark outline under the glyph for legibility over the world
            for (int y = 0; y < 7; y++) for (int x = 0; x < 7; x++) if (bits[6 - y][x] == '#')
                        for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (t.GetPixel(x + 1 + dx, y + 1 + dy).a < .5f) t.SetPixel(x + 1 + dx, y + 1 + dy, new Color(.07f, .05f, .11f, 1));
            for (int y = 0; y < 7; y++) for (int x = 0; x < 7; x++) if (bits[6 - y][x] == '#') t.SetPixel(x + 1, y + 1, Color.white);
            t.Apply();
            return icons[id] = Sprite.Create(t, new Rect(0, 0, 9, 9), new Vector2(.5f, .5f), 1);
        }

        // ---------------------------------------------------------------- builders
        public static RectTransform R(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var go = new GameObject(name, typeof(RectTransform)); var r = (RectTransform)go.transform; r.SetParent(parent, false);
            r.anchorMin = aMin; r.anchorMax = aMax; r.pivot = pivot ?? new Vector2(.5f, .5f); r.anchoredPosition = pos; r.sizeDelta = size; return r;
        }
        public static RectTransform At(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size) => R(name, parent, anchor, anchor, pos, size, anchor);
        public static RectTransform Stretch(string name, Transform parent, float inset = 0) { var r = R(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); r.offsetMin = new Vector2(inset, inset); r.offsetMax = new Vector2(-inset, -inset); return r; }

        public static Image Img(Transform parent, Sprite s, Color c, bool sliced = false)
        {
            var go = new GameObject("img", typeof(RectTransform)); go.transform.SetParent(parent, false);
            var i = go.AddComponent<Image>(); i.sprite = s; i.color = c; i.raycastTarget = false;
            if (sliced) { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1; }
            var r = i.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return i;
        }
        /// <summary>A chamfered panel with frame and shadow, filling its rect.</summary>
        public static RectTransform Panel(RectTransform r, Color fillC, Color frameC, bool shadow = true)
        {
            if (shadow) { var s = Img(r, Fill, A(Ink, .85f), true); s.rectTransform.offsetMin = new Vector2(0, -2); s.rectTransform.offsetMax = new Vector2(0, -2); }
            Img(r, Fill, fillC, true);
            var hi = Img(r, Solid, A(Color.white, .07f)); hi.rectTransform.anchorMin = new Vector2(0, 1); hi.rectTransform.offsetMin = new Vector2(2, -2); hi.rectTransform.offsetMax = new Vector2(-2, -1);
            Img(r, Frame, frameC, true);
            return r;
        }
        public static Text Label(Transform parent, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, Font f = null)
        {
            var go = new GameObject("txt", typeof(RectTransform)); go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>(); t.font = f ?? (size >= 16 ? Bold : Body); t.fontSize = size; t.color = c; t.alignment = a; t.text = s; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.lineSpacing = 1.1f;
            var r = t.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            var sh = go.AddComponent<Shadow>(); sh.effectColor = A(Ink, .9f); sh.effectDistance = new Vector2(1, -1);
            return t;
        }
        public static Image IconImg(Transform parent, string id, Color c, Vector2 pos, Vector2 anchor, int scale = 1)
        {
            var r = At("icon", parent, anchor, pos, new Vector2(9, 9) * scale);
            var i = Img(r, Icon(id), c); return i;
        }
        public static void Hit(RectTransform r, Action click) { var i = r.gameObject.AddComponent<Image>(); i.color = Color.clear; i.raycastTarget = true; r.gameObject.AddComponent<HitArea>().click = click; }
        public static PixButton Button(RectTransform r, string label, Action click, Color accent, bool primary = false)
        {
            var b = r.gameObject.AddComponent<PixButton>(); b.Build(label, click, accent, primary); return b;
        }
    }

    public class PixButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IPointerExitHandler
    {
        public Action click; Image fill, frame; Text text; Color baseFill, accent; RectTransform content; bool down; public bool interactable = true;
        public void Build(string label, Action c, Color acc, bool primary)
        {
            click = c; accent = acc; var r = (RectTransform)transform;
            var hit = gameObject.AddComponent<Image>(); hit.color = Color.clear; hit.raycastTarget = true;
            var sh = UI.Img(r, UI.Fill, UI.A(UI.Ink, .85f), true); sh.rectTransform.offsetMin = new Vector2(0, -2); sh.rectTransform.offsetMax = new Vector2(0, -2);
            content = UI.Stretch("content", r);
            baseFill = primary ? UI.A(acc * .85f, 1) : UI.Plum2;
            fill = UI.Img(content, UI.Fill, baseFill, true);
            var hl = UI.Img(content, UI.Solid, UI.A(Color.white, primary ? .25f : .08f)); hl.rectTransform.anchorMin = new Vector2(0, 1); hl.rectTransform.offsetMin = new Vector2(2, -2); hl.rectTransform.offsetMax = new Vector2(-2, -1);
            frame = UI.Img(content, UI.Frame, primary ? UI.A(Color.white, .9f) : acc, true);
            text = UI.Label(content, label, primary ? 16 : 8, primary ? UI.Ink : UI.Text);
            if (primary) text.GetComponent<Shadow>().effectColor = UI.A(Color.white, .35f);
        }
        public void SetLabel(string s) => text.text = s;
        public void SetEnabled(bool on) { interactable = on; fill.color = on ? baseFill : UI.A(UI.Plum, 1); text.color = on ? (baseFill == UI.Plum2 ? UI.Text : UI.Ink) : UI.Dim; }
        public void OnPointerDown(PointerEventData e) { if (!interactable) return; down = true; UIRoot.PointerOnButton = true; content.anchoredPosition = new Vector2(0, -1); fill.color = Color.Lerp(baseFill, Color.white, .25f); Juice.Haptic(0); Sfx.Play("ui"); }
        public void OnPointerUp(PointerEventData e) { down = false; content.anchoredPosition = Vector2.zero; fill.color = interactable ? baseFill : UI.Plum; UIRoot.PointerOnButton = false; }
        public void OnPointerExit(PointerEventData e) { if (down) OnPointerUp(e); }
        public void OnPointerClick(PointerEventData e) { if (interactable) click?.Invoke(); }
    }

    public class HitArea : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public Action click;
        public void OnPointerDown(PointerEventData e) { UIRoot.PointerOnButton = true; transform.localScale = Vector3.one * .98f; }
        public void OnPointerUp(PointerEventData e) { UIRoot.PointerOnButton = false; transform.localScale = Vector3.one; }
        public void OnPointerClick(PointerEventData e) => click?.Invoke();
    }

    /// <summary>Owns the canvas, the pixel scale, and every screen.</summary>
    public partial class UIRoot : MonoBehaviour
    {
        public static UIRoot I; public static bool PointerOnButton; public Canvas canvas; CanvasScaler scaler; public RectTransform root, screen, hudLayer, top;
        public static int Scale = 3;
        /// <summary>The UI is finer than the world: two device pixels fewer per UI pixel, so it stays small and crisp.</summary>
        public static void OnPixelScale(int s) { Scale = Mathf.Max(2, s - 2); if (I != null && I.scaler != null) I.scaler.scaleFactor = Scale; }
        public Vector2 Size => root.rect.size;

        public static UIRoot Create()
        {
            UI.Body = Resources.Load<Font>("Fonts/Silkscreen-Regular"); UI.Bold = Resources.Load<Font>("Fonts/Silkscreen-Bold"); UI.Logo = Resources.Load<Font>("Fonts/PixelifySans");
            if (UI.Body == null) UI.Body = Font.CreateDynamicFontFromOSFont("Arial", 8); if (UI.Bold == null) UI.Bold = UI.Body; if (UI.Logo == null) UI.Logo = UI.Bold;
            var go = new GameObject("UI"); I = go.AddComponent<UIRoot>();
            I.canvas = go.AddComponent<Canvas>(); I.canvas.renderMode = RenderMode.ScreenSpaceOverlay; I.canvas.sortingOrder = 10; I.canvas.pixelPerfect = true;
            I.scaler = go.AddComponent<CanvasScaler>(); I.scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; I.scaler.scaleFactor = Scale; I.scaler.referencePixelsPerUnit = 1;   // 1 sprite texel = 1 UI unit = 1 art pixel
            go.AddComponent<GraphicRaycaster>();
            if (FindFirstObjectByType<EventSystem>() == null) { var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>(); }
            I.root = (RectTransform)go.transform;
            I.hudLayer = UI.Stretch("HUD", I.root); I.screen = UI.Stretch("Screen", I.root); I.top = UI.Stretch("Top", I.root);
            I.BuildHUD();
            return I;
        }

        public void ClearScreen() { foreach (Transform c in screen) Destroy(c.gameObject); }
        /// <summary>A safe-area aware content rect for full screens.</summary>
        public RectTransform Page(bool dim = true)
        {
            ClearScreen();
            var p = UI.Stretch("Page", screen);
            if (dim) { var d = UI.Img(p, UI.Solid, UI.A(UI.Ink, .72f)); d.raycastTarget = true; }
            var safe = Screen.safeArea; float s = scaler.scaleFactor;
            var c = UI.Stretch("Safe", p); c.offsetMin = new Vector2(safe.xMin / s + 6, safe.yMin / s + 6); c.offsetMax = new Vector2(-(Screen.width - safe.xMax) / s - 6, -(Screen.height - safe.yMax) / s - 6);
            return c;
        }
        public static bool Portrait => Screen.height > Screen.width;
    }
}
