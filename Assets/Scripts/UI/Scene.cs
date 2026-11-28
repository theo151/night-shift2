using System;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>Story scenes and the Salesman: big masked portraits trading lines, tap to advance.</summary>
    public partial class UIRoot
    {
        public void Scene((string who, string line)[] lines, Action done)
        {
            if (lines == null || lines.Length == 0) { done(); return; }
            ShowHUD(false); var p = Page(true);
            int i = 0; float chars = 0; string last = null;
            var stage = UI.Stretch("stage", p);
            var box = UI.R("box", p, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 34), new Vector2(0, 62), new Vector2(.5f, 0));
            UI.Panel(box, UI.A(UI.Plum, .97f), UI.Gold);
            var name = Para(box, "", new Vector2(0, 1), new Vector2(1, 1), new Vector2(8, -14), new Vector2(-8, -3), UI.Gold);
            var text = Para(box, "", Vector2.zero, Vector2.one, new Vector2(8, 4), new Vector2(-8, -16), UI.Text);
            RawImage faceA = null; RectTransform frameA = null;
            void Show()
            {
                var (who, line) = lines[i]; chars = 0; text.text = "";
                name.text = Crew.NameOf(who); name.color = who == "halcyon" ? UI.Gold : who == "salesman" ? UI.Text : who == "juno" ? UI.Red : UI.Gold;
                if (who != last)
                {
                    if (frameA != null) Destroy(frameA.gameObject);
                    bool left = i % 2 == 0 || who == lines[0].who;
                    frameA = UI.At("face", stage, new Vector2(left ? 0 : 1, 0), new Vector2(left ? 6 : -6, 100), new Vector2(86, 86));
                    UI.Panel(frameA, UI.Ink, who == "halcyon" ? UI.Gold : UI.Pink);
                    var go = new GameObject("raw", typeof(RectTransform)); go.transform.SetParent(frameA, false); faceA = go.AddComponent<RawImage>(); faceA.raycastTarget = false;
                    faceA.texture = Crew.PortraitOf(who); faceA.rectTransform.anchorMin = faceA.rectTransform.anchorMax = new Vector2(.5f, .5f); faceA.rectTransform.sizeDelta = new Vector2(80, 80);
                    last = who; Sfx.Play("ui", 1, .7f);
                }
            }
            Show();
            var hit = UI.Stretch("tap", p); UI.Hit(hit, () =>
            {
                var full = lines[i].line;
                if (chars < full.Length) { chars = full.Length; return; }
                i++; if (i >= lines.Length) { ClearScreen(); done(); return; }
                Show();
            });
            Btn(p, "SKIP", () => { ClearScreen(); done(); }, UI.Line, new Vector2(1, 1), new Vector2(-6, -6), new Vector2(40, 14));
            var tw = p.gameObject.AddComponent<Typewriter>(); tw.tick = dt => { if (i >= lines.Length) return; chars += dt * 45; var full = lines[i].line; text.text = full.Substring(0, Mathf.Min(full.Length, (int)chars)); };
        }

        public void Salesman(Run run, Action done)
        {
            var p = Page(true);
            Title(p, "THE SALESMAN", -6, UI.Text);
            float top = Portrait ? -118 : -26;
            var fr = UI.At("owl", p, Portrait ? new Vector2(.5f, 1) : new Vector2(0, 1), Portrait ? new Vector2(0, -28) : new Vector2(6, -6), new Vector2(86, 86)); fr.pivot = Portrait ? new Vector2(.5f, 1) : new Vector2(0, 1);
            UI.Panel(fr, UI.Ink, UI.Gold);
            var go = new GameObject("raw", typeof(RectTransform)); go.transform.SetParent(fr, false); var ri = go.AddComponent<RawImage>(); ri.texture = Crew.PortraitOf("salesman");
            ri.rectTransform.anchorMin = ri.rectTransform.anchorMax = new Vector2(.5f, .5f); ri.rectTransform.sizeDelta = new Vector2(80, 80);
            Para(p, "\"" + Deal.Pitch[run.r.I(0, Deal.Pitch.Length)] + "\"", new Vector2(0, 1), new Vector2(1, 1), new Vector2(Portrait ? 8 : 100, top - 32), new Vector2(-8, top), UI.Gold, TextAnchor.UpperCenter);
            var pool = new System.Collections.Generic.List<Deal>(Deal.All); pool.RemoveAll(d => run.deals.Contains(d.id));
            for (int k = 0; k < 2 && pool.Count > 0; k++)
            {
                var d = run.r.Pick(pool); pool.Remove(d);
                var card = Portrait ? Card(p, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -214 - k * 64), new Vector2(0, -156 - k * 64), UI.Gold) : Card(p, new Vector2(k * .5f, 0), new Vector2((k + 1) * .5f, 0), new Vector2(3, 32), new Vector2(-3, 92), UI.Gold);
                Para(card, d.name, new Vector2(0, 1), new Vector2(1, 1), new Vector2(6, -14), new Vector2(-6, -3), UI.Gold);
                Para(card, "+ " + d.boon + "\n- " + d.cost, Vector2.zero, Vector2.one, new Vector2(6, 3), new Vector2(-64, -15), UI.Text);
                var dd = d; Btn(card, "SIGN", () => { run.TakeDeal(dd.id); Sfx.Play("boom", .5f, .6f); ClearScreen(); done(); }, UI.Gold, new Vector2(1, .5f), new Vector2(-5, -3), new Vector2(52, 16));
            }
            Btn(p, "WALK AWAY", () => { ClearScreen(); done(); }, UI.Line, new Vector2(.5f, 0), new Vector2(0, 8), new Vector2(110, 18));
        }
    }

    public class Typewriter : MonoBehaviour { public Action<float> tick; void Update() => tick?.Invoke(Time.unscaledDeltaTime); }
}
