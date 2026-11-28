using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// The Blade Runner layer: searchlights sweeping up from the rooftops, spinners (flying cars) drifting over the
    /// streets with their running lights, steam breathing out of the road, rain hitting the asphalt.
    /// </summary>
    public class Atmos : MonoBehaviour
    {
        public static Atmos I;
        class Spinner { public Transform t; public Vector3 v; }
        readonly List<Transform> beams = new(); readonly List<float> beamSpeed = new(); readonly List<Spinner> spinners = new();
        Mesh beamMesh, spinMesh; Material beamMat; float steamT, splashT; Transform root;

        public static Atmos Create()
        {
            var go = new GameObject("Atmos"); I = go.AddComponent<Atmos>();
            var m = new Mk();
            for (int k = 0; k < 2; k++)
            {
                m.At(Vector3.zero, k * 90);
                m.Quad(new Vector3(-.8f, 0, 0), new Vector3(-6, 80, 0), new Vector3(6, 80, 0), new Vector3(.8f, 0, 0), Color.white);
            }
            I.beamMesh = m.Build("searchlight");
            I.beamMat = new Material(Lib.Additive); I.beamMat.SetColor("_BaseColor", new Color(.16f, .15f, .13f));
            var s = new Mk(); Traffic.Shape(s, 3);
            s.Box(new Vector3(0, -.62f, 0), new Vector3(1.6f, .06f, 3.6f), C.Hex("3ad6ff", 5), 0);
            s.Box(new Vector3(-1.05f, 0, -1.6f), new Vector3(.12f, .12f, .6f), C.Hex("ff2050", 5), 0); s.Box(new Vector3(1.05f, 0, -1.6f), new Vector3(.12f, .12f, .6f), C.Hex("ff2050", 5), 0);
            s.Box(new Vector3(0, .9f, -.3f), new Vector3(.2f, .2f, .2f), C.Hex("ffffff", 6), 0);
            I.spinMesh = s.Build("spinner");
            return I;
        }

        public void Clear() { if (root != null) Destroy(root.gameObject); beams.Clear(); beamSpeed.Clear(); spinners.Clear(); }

        public void Build(City city, Theme th, int seed)
        {
            Clear(); root = new GameObject("AtmosRoot").transform; root.SetParent(transform, false);
            var r = new Rng(seed);
            if (!th.wild)
                for (int k = 0; k < 7; k++)
                {
                    var p = new Vector3(r.R(20, city.Size - 20), r.R(30, 55), r.R(20, city.Size - 20));
                    var b = Lib.Obj("Searchlight", root, beamMesh, beamMat, false).transform; b.position = p;
                    b.rotation = Quaternion.Euler(r.R(-30, 30), r.R(0, 360), r.R(-30, 30));
                    beams.Add(b); beamSpeed.Add(r.R(8, 22) * (r.P(.5f) ? 1 : -1));
                    LightPool.I.Add(p, C.Hex("fff0d0"), 6, .6f);
                }
            int n = th.wild ? 3 : 9;
            for (int k = 0; k < n; k++)
            {
                var sp = new Spinner(); sp.t = Lib.Obj("Spinner", root, spinMesh, Lib.Toon, true).transform;
                Respawn(sp, r, city, true); spinners.Add(sp);
            }
        }
        void Respawn(Spinner sp, Rng r, City city, bool anywhere)
        {
            float S = city.Size; bool alongX = r.P(.5f); float lane = Mathf.Round(r.R(0, city.N)) * City.P + r.R(-4, 4), y = r.R(20, 36), dir = r.P(.5f) ? 1 : -1;
            float start = anywhere ? r.R(0, S) : (dir > 0 ? -40 : S + 40);
            sp.t.position = alongX ? new Vector3(start, y, lane) : new Vector3(lane, y, start);
            sp.v = (alongX ? Vector3.right : Vector3.forward) * dir * r.R(18, 34);
            sp.t.rotation = Quaternion.LookRotation(sp.v);
        }

        void Update()
        {
            if (root == null || City.I == null) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < beams.Count; i++) beams[i].Rotate(Vector3.up, beamSpeed[i] * dt, Space.World);
            var rr = new Rng(Time.frameCount);
            foreach (var s in spinners)
            {
                s.t.position += s.v * dt + Vector3.up * (Mathf.Sin(Time.time * 1.3f + s.v.x) * .3f * dt);
                var p = s.t.position; float S = City.I.Size;
                if (p.x < -60 || p.z < -60 || p.x > S + 60 || p.z > S + 60) Respawn(s, rr, City.I, false);
            }
            // steam vents and rain splashes near the camera
            var f = PixelCam.I.focus;
            if ((steamT -= dt) < 0)
            {
                steamT = .18f; var q = f + new Vector3(Random.Range(-30f, 30f), 0, Random.Range(-30f, 30f));
                if (City.I.OnRoad(q)) Fx.I.Steam(q + Vector3.up * .1f);
            }
            var m = Sky.I.Current;
            if (m != null && m.rain > 0 && (splashT -= dt) < 0) { splashT = .02f / m.rain; Fx.I.Splash(f + new Vector3(Random.Range(-28f, 28f), .05f, Random.Range(-28f, 28f))); }
        }
    }
}
