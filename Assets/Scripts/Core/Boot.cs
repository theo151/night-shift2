using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Starts everything (no scene content needed): pixel camera, lighting, world systems, UI, the garage; then follows the
    /// cab with a look-ahead camera. Night Shift is a separate game from Void Stunts; it reuses the VS-02 car physics.
    /// </summary>
    public class Boot : MonoBehaviour
    {
        public static Boot I;
        public bool inGarage;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot() { if (I == null && FindFirstObjectByType<Boot>() == null) new GameObject("NightShift").AddComponent<Boot>(); }

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            Application.targetFrameRate = 60; Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Physics.gravity = new Vector3(0, -CarController.G, 0); Time.fixedDeltaTime = 1 / 60f;
            Save.Load(); Mods.Recalc();
            PixelCam.Create(); Sky.Create(); LightPool.Create(); Fx.Create(); Marks.Create();
            City.Create(); Traffic.Create(); Peds.Create(); Drones.Create(); Jobs.Create(); Gate.Create();
            UIRoot.Create(); Garage.Create(); Gate.I.Hide(); Sfx.Create(); Atmos.Create();
            RespawnCab(); ToGarage();
        }

        public void RespawnCab()
        {
            Player.Spawn(Chassis.Get(Save.D.chassis));
            if (inGarage) Park();
        }
        void Park()
        {
            var pl = Player.I; pl.car.rb.isKinematic = false; pl.car.PlaceExact(Garage.I.CarSpot, 200); pl.car.rb.isKinematic = true;
            pl.car.frozen = true; pl.control = false;
        }

        public void ToGarage()
        {
            Time.timeScale = 1;
            if (Run.I != null) { Destroy(Run.I.gameObject); Run.I = null; }
            Drones.I.Clear(); Jobs.I.Clear(); Traffic.I.Clear(); Peds.I.Clear(); Spire.I?.Cleanup(); City.I.Clear(); Atmos.I.Clear(); Gate.I.Hide();
            Mods.Reset();
            inGarage = true; Garage.I.Show(true); Sky.I.Set("garage", 0);   // after City.Clear: re-registers the garage lights
            RespawnCab();
            PixelCam.I.ppu = 9; PixelCam.I.focus = Garage.O; PixelCam.I.garage = true;
            UIRoot.I.Garage();
        }

        public void NewRun()
        {
            inGarage = false; Garage.I.Show(false);
            var pl = Player.I; pl.car.rb.isKinematic = false; pl.hull = 0; pl.nitro = .34f; pl.ApplyStats();
            PixelCam.I.ppu = 6; PixelCam.I.garage = false;
            var run = Run.Begin(); pl.ApplyStats(); pl.hull = pl.hullMax;
            string[] first = { "market", "strip", "old", "docks", "dust" };
            run.StartDistrict(Theme.Get(first[run.r.I(0, first.Length)]), "dusk");
        }

        void Update()
        {
            var cam = PixelCam.I; var pl = Player.I; if (cam == null || pl == null) return;
            float dt = Time.unscaledDeltaTime;
            var cp = pl.transform.position; Shader.SetGlobalVector("_NS_CutPos", new Vector4(cp.x, cp.y - .9f, cp.z, 9.5f)); Shader.SetGlobalFloat("_NS_CutOn", inGarage ? 0 : 1);
            if (inGarage)
            {
                // the cab sits a little above centre so the menu has room underneath
                float viewH = cam.H / cam.ppu; var up = cam.cam.transform.up;
                var want = Garage.O + Vector3.up * 1.2f - up * (viewH * (UIRoot.Portrait ? .2f : .08f));
                cam.focus = Vector3.Lerp(cam.focus, want, 1 - Mathf.Exp(-dt * 4));
                return;
            }
            var v = pl.Vel; v.y = 0;
            var lead = Vector3.ClampMagnitude(v * .5f, 13);
            var target = pl.transform.position + lead;
            cam.focus = Vector3.Lerp(cam.focus, target, 1 - Mathf.Exp(-dt * 4.5f));
        }
    }
}
