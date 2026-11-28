using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>The three cabs you can drive. Stats are multipliers on the Void Stunts physics.</summary>
    public class Chassis
    {
        public string id, name, blurb; public int hull; public float grip = 1, drive = 1, top = 34, hop = 7, mass = 1, ram = 1; public string paint, accent; public int repCost;
        public static readonly Chassis[] All =
        {
            new Chassis { id = "kei", name = "KEI CAB", blurb = "Nimble city taxi. The all-rounder.", hull = 5, paint = "f2c14e", accent = "ff4fa0" },
            new Chassis { id = "brick", name = "BRICK", blurb = "Armoured van. +2 hull, rams harder, slower.", hull = 7, grip = .95f, drive = .9f, top = 30, hop = 6, mass = 1.35f, ram = 1.8f, paint = "5a6a8a", accent = "ffb03a", repCost = 30 },
            new Chassis { id = "moth", name = "MOTH", blurb = "Featherweight racer. Fast, floaty, fragile.", hull = 4, grip = 1.08f, drive = 1.12f, top = 38, hop = 9, mass = .85f, ram = .8f, paint = "3ad6c8", accent = "c84cff", repCost = 60 },
        };
        public static Chassis Get(string id) { foreach (var c in All) if (c.id == id) return c; return All[0]; }
    }

    /// <summary>One-thumb controls: put a thumb anywhere and point where you want to go.</summary>
    public class Ctrl
    {
        public Vector2 stick, origin, pos; public bool held, tap, doubleTap; public bool nitroKey;
        float downT, lastTap = -9; Vector2 downPos; int finger = -1;
        public const float R = 30;   // stick radius in art pixels

        public void Read(int pixelScale)
        {
            tap = false; doubleTap = false; nitroKey = false;
            bool down = false, up = false; Vector2 p = pos;
            if (Input.touchCount > 0)
            {
                Touch t = Input.GetTouch(0); bool found = false;
                for (int i = 0; i < Input.touchCount; i++) { var tt = Input.GetTouch(i); if (tt.fingerId == finger || finger < 0) { t = tt; found = true; break; } }
                if (found)
                {
                    p = t.position / pixelScale;
                    if (t.phase == TouchPhase.Began) { down = true; finger = t.fingerId; }
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { up = true; finger = -1; }
                }
            }
            else if (Input.GetMouseButton(0) || Input.GetMouseButtonUp(0))
            {
                p = (Vector2)Input.mousePosition / pixelScale;
                if (Input.GetMouseButtonDown(0)) down = true;
                if (Input.GetMouseButtonUp(0)) up = true;
            }
            else finger = -1;
            if (UIRoot.PointerOnButton) { if (!held) return; }

            if (down) { held = true; origin = p; downPos = p; downT = Time.unscaledTime; }
            if (held)
            {
                pos = p; var d = p - origin;
                if (d.magnitude > R) origin = p - d.normalized * R;   // the ring follows a long drag
                stick = (p - origin) / R;
            }
            if (up && held)
            {
                held = false; stick = Vector2.zero;
                if (Time.unscaledTime - downT < .2f && (p - downPos).magnitude < 6)
                {
                    if (Time.unscaledTime - lastTap < .32f) { doubleTap = true; lastTap = -9; } else { tap = true; lastTap = Time.unscaledTime; }
                }
            }
            // keyboard (desktop browser / editor)
            var k = new Vector2((Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0),
                                (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0));
            if (k.sqrMagnitude > 0 && !held) stick = k.normalized;
            else if (!held) stick = Vector2.zero;
            if (Input.GetKeyDown(KeyCode.Space)) tap = true;
            if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift) || Input.GetKeyDown(KeyCode.E)) nitroKey = true;
        }
    }

    /// <summary>The player's cab: physics, model, one-thumb driving, nitro, hull, and the car's own effects.</summary>
    public class Player : MonoBehaviour
    {
        public static Player I;
        public CarController car; public Chassis ch; public readonly Ctrl ctrl = new();
        Transform[] wheels = new Transform[4]; Transform body; readonly float[] hubY = new float[4], hubSpin = new float[4];
        public float nitro = .34f, nitroT, invuln; public int hull, hullMax;
        public bool control = true, reversing;
        public float airT, spinAcc, lastLandAir; float lastYaw; bool wasAir;
        public Vector3 desired; public float desiredAmt;
        Color accent;

        public static Player Spawn(Chassis c)
        {
            if (I != null) Destroy(I.gameObject);
            var go = new GameObject("Player"); go.layer = CarController.CarLayer;
            go.AddComponent<Rigidbody>(); var cc = go.AddComponent<CarController>();
            I = go.AddComponent<Player>(); I.car = cc; I.ch = c; cc.Setup(); I.Build();
            I.ApplyStats();
            return I;
        }

        public void ApplyStats()
        {
            var s = Mods.Stats;
            car.gripScale = ch.grip * s.grip; car.driveScale = ch.drive * s.drive; car.topSpeed = ch.top * s.top; car.boostForce = 24 * s.nitroPower;
            car.rb.mass = CarController.M * ch.mass; car.gravityScale = s.gravity;
            hullMax = Mathf.Max(1, ch.hull + s.hull + Save.D.Up("hull") - (Run.I != null && Run.I.Has("glass") ? 1 : 0)); if (hull <= 0 || hull > hullMax) hull = hullMax;
        }

        void Build()
        {
            accent = C.Hex(ch.accent);
            var m = new Mk(); CarMesh.Body(m, ch);
            body = Lib.Obj("Body", transform, m.Build("cab"), Lib.Tinted(C.Raw(C.Hex(ch.accent))), true).transform;
            body.gameObject.layer = CarController.CarLayer;
            for (int i = 0; i < 4; i++)
            {
                var w = new Mk(); w.CylX(Vector3.zero, .37f, .32f, 8, C.Hex("1a1820"), C.Hex("8a8aa0"));
                w.Box(new Vector3(i % 2 == 0 ? -.17f : .17f, 0, 0), new Vector3(.02f, .3f, .3f), C.Hex("c8c8d8"), 0);
                var wt = Lib.Obj("Wheel" + i, transform, w.Build("wheel"), Lib.Xray, true).transform; wheels[i] = wt;
                wt.gameObject.layer = CarController.CarLayer;
            }
            LightPool.I.follow = transform;
        }

        void Update()
        {
            ctrl.Read(UIRoot.Scale);
            if (Time.timeScale > 0 && control && !car.frozen) Drive();
            else { car.inp.gas = 0; car.inp.steer = 0; car.inp.brake = car.frozen ? 0 : .3f; car.inp.boost = false; car.inp.drift = false; }
            // wheels follow the suspension
            car.HubHeights(hubY, hubSpin);
            for (int i = 0; i < 4; i++)
            {
                var w = car.wheels[i]; var t = wheels[i];
                t.localPosition = new Vector3(w.local.x * 1.02f, hubY[i], w.local.z);
                float steer = w.front ? car.steerAngle * Mathf.Rad2Deg : 0;
                t.localRotation = Quaternion.Euler(0, steer, 0) * Quaternion.Euler(hubSpin[i] * Mathf.Rad2Deg, 0, 0);
            }
            invuln = Mathf.Max(0, invuln - Time.deltaTime);
            // blink while invulnerable
            body.gameObject.SetActive(invuln <= 0 || Mathf.Repeat(Time.time * 12, 1) > .3f);
            Effects();
        }

        float stuckT, unstickT, airHeld; bool onRamp, wasGround; public bool gliding;
        void Drive()
        {
            var inp = car.inp; inp.oneThumb = true; float dt = Time.deltaTime;
            var t = transform; var fwd = t.forward; fwd.y = 0; fwd.Normalize();
            var rb = car.rb; var v = rb.linearVelocity; float vf = Vector3.Dot(v, t.forward);
            var st = ctrl.stick; float mag = Mathf.Clamp01(st.magnitude);
            bool air = car.grounded == 0;
            inp.hop = 0; inp.settle = air; inp.spin = 0; inp.pitch = 0; inp.roll = 0; inp.@catch = false; inp.kick = 0;
            reversing = false;
            if (mag < .22f)
            {
                inp.steer = 0; inp.gas = 0; inp.drift = false;
                inp.brake = ctrl.held && !air ? (vf > 1 ? .8f : 0) : 0;   // thumb resting on its ring = brake; lifted = coast
                desiredAmt = 0; stuckT = 0;
            }
            else
            {
                desired = PixelCam.I.ScreenDirToWorld(st); desiredAmt = mag;
                // lane assist: near a street's axis, the thumb's direction locks onto the street
                if (!air && City.I != null && City.I.OnRoad(t.position) && Run.I != null && !Run.I.boss)
                {
                    float best = 999; Vector3 ax = desired;
                    foreach (var a in new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left }) { float d = Vector3.Angle(desired, a); if (d < best) { best = d; ax = a; } }
                    if (best < 22) desired = ax;
                }
                float ang = Vector3.SignedAngle(fwd, desired, Vector3.up), aa = Mathf.Abs(ang);
                // wedged against something: back out by itself for a moment
                if (!air && inp.gas > .4f && Mathf.Abs(vf) < 1.2f) stuckT += dt; else stuckT = Mathf.Max(0, stuckT - dt * 2);
                if (stuckT > .55f) { unstickT = .7f; stuckT = 0; }
                if (unstickT > 0)
                {
                    unstickT -= dt; reversing = true;
                    inp.gas = 0; inp.brake = 1; inp.drift = false; inp.steer = Mathf.Clamp(-ang / 40f, -1, 1);
                }
                else
                {
                    inp.steer = Mathf.Clamp(ang / 40f, -1, 1);
                    inp.gas = Mathf.Lerp(.6f, 1, Mathf.InverseLerp(.22f, .9f, mag)) * Mathf.Lerp(1, .45f, Mathf.InverseLerp(40, 110, aa));
                    bool want = aa > 60 && vf > 15;
                    inp.drift = want || (inp.drift && aa > 15 && vf > 9);
                    inp.brake = 0;
                    // pivot: pointing behind you at low speed swings the cab round on the spot (no fiddly reversing)
                    if (!air && aa > 95 && vf < 10)
                    {
                        float yr = Vector3.Dot(rb.angularVelocity, Vector3.up), want2 = Mathf.Sign(ang) * 4.2f;
                        rb.angularVelocity += Vector3.up * ((want2 - yr) * Mathf.Min(1, dt * 10));
                        inp.gas = .5f;
                    }
                }
                if (air)
                {
                    // air steering: the thumb bends your flight path and the cab turns to face it
                    var hv = new Vector3(v.x, 0, v.z);
                    if (hv.magnitude > 3)
                    {
                        var nv = Vector3.RotateTowards(hv, desired * hv.magnitude, 1.4f * dt, 0);
                        rb.linearVelocity = new Vector3(nv.x, rb.linearVelocity.y, nv.z);
                    }
                    if (aa > 140) inp.spin = Mathf.Sign(ang);   // flick backwards for a spin trick
                    else
                    {
                        var face = Quaternion.LookRotation(new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z).normalized + Vector3.up * 1e-4f);
                        float yawErr = Mathf.DeltaAngle(t.eulerAngles.y, face.eulerAngles.y);
                        rb.angularVelocity = new Vector3(rb.angularVelocity.x, yawErr * Mathf.Deg2Rad * 4, rb.angularVelocity.z);
                    }
                }
            }
            // gliding: keep the thumb down in the air and the cab floats
            gliding = air && ctrl.held;
            car.gravityScale = Mods.Stats.gravity * (gliding ? (Nitroing ? .1f : .38f) : 1);
            if (gliding) { airHeld += dt; if (v.y < -7) rb.linearVelocity = new Vector3(v.x, Mathf.MoveTowards(v.y, -7, dt * 30), v.z); }
            // ramps throw you: leaving one adds lift and speed
            bool ramp = false; foreach (var w in car.wheels) if (w.hit && w.col != null && w.col.name == "ramp") ramp = true;
            if (ramp) onRamp = true;
            if (wasGround && air && onRamp)
            {
                var hv = new Vector3(v.x, 0, v.z);
                rb.linearVelocity = v + Vector3.up * (7 + hv.magnitude * .25f) * Mods.Stats.hop + hv.normalized * 5;
                Events.Launch(); onRamp = false;
            }
            if (!air && !ramp) onRamp = false;
            wasGround = !air;
            // tap: hop. double-tap: rocket jump into nitro (in the air: a nitro burst that keeps you flying)
            if (ctrl.tap && car.grounded >= 2) { inp.hop = ch.hop * 1.45f * Mods.Stats.hop; Sfx.Play("hop"); Fx.I.Dust(t.position - t.up * .8f, 8); Juice.Haptic(1); }
            if ((ctrl.doubleTap || ctrl.nitroKey) && nitro >= .25f)
            {
                nitro -= .25f; nitroT = 1.8f * Mods.Stats.nitroTime; Juice.Haptic(2); Sfx.Play("nitro"); PixelCam.I.Shake(.35f); Events.Nitro();
                if (car.grounded >= 1) { rb.linearVelocity = rb.linearVelocity + Vector3.up * 15 * Mods.Stats.hop + fwd * 6; Fx.I.Dust(t.position - t.up * .8f, 18); Events.Launch(); }
                else rb.linearVelocity = new Vector3(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, 6), rb.linearVelocity.z);
            }
            nitroT = Mathf.Max(0, nitroT - dt);
            inp.boost = nitroT > 0;
            if (inp.boost) { inp.gas = 1; if (air) rb.AddForce(fwd * (CarController.M * 14) + Vector3.up * (CarController.M * 4)); }
        }

        public bool Nitroing => nitroT > 0;
        public void AddNitro(float a) { nitro = Mathf.Clamp(nitro + a * Mods.Stats.nitroGain, 0, 1); }

        /// <summary>Lose hull. Returns true when it actually landed (not during i-frames).</summary>
        public bool Damage(int n, string why)
        {
            if (invuln > 0 || n <= 0 || !control) return false;
            hull -= n; invuln = 1.6f; Sfx.Play("hit"); Sky.I.flash = 1; PixelCam.I.Shake(1); Juice.Haptic(3); Juice.HitStop(.08f);
            Fx.I.Sparks(transform.position + Vector3.up * .5f, 22, accent);
            Events.Damaged(why);
            if (hull <= 0) { hull = 0; Run.I?.Wrecked(why); }
            return true;
        }
        public void Repair(int n) { hull = Mathf.Min(hullMax, hull + n); }

        float smokeT, trailT, lastImpact;
        void Effects()
        {
            var rb = car.rb; var p = transform.position; float sp = rb.linearVelocity.magnitude;
            bool air = car.grounded == 0;
            // drift smoke + tyre marks
            if (car.drifting && car.grounded >= 2)
            {
                if ((smokeT -= Time.deltaTime) < 0) { smokeT = .04f; Fx.I.Smoke(p - transform.forward * 1.8f - transform.up * .7f + transform.right * Random.Range(-.8f, .8f), 1); }
                foreach (var w in car.wheels) if (!w.front && w.hit) Marks.I.Add(w.contact + Vector3.up * .03f, transform.right, .28f);
            }
            if ((sp > 25 || Nitroing) && Random.value < .7f) Fx.I.Streak(p + transform.right * Random.Range(-2.5f, 2.5f) + Vector3.up * Random.Range(0, 1.5f) + rb.linearVelocity * .15f, -rb.linearVelocity * .35f);
            if (Nitroing && (trailT -= Time.deltaTime) < 0) { trailT = .02f; Fx.I.Flame(p - transform.forward * 2.3f + transform.up * .1f, -transform.forward * 6 + rb.linearVelocity * .5f); }
            // air time & spins
            if (air)
            {
                if (!wasAir) { airT = 0; spinAcc = 0; lastYaw = transform.eulerAngles.y; }
                airT += Time.deltaTime; float y = transform.eulerAngles.y; spinAcc += Mathf.DeltaAngle(lastYaw, y); lastYaw = y;
            }
            else if (wasAir && car.grounded >= 2)
            {
                if (airT > .45f) { Events.Landed(airT, Mathf.Abs(spinAcc)); Fx.I.Dust(p - transform.up * .8f, 14); PixelCam.I.Shake(.25f); Sfx.Play("land", Mathf.Min(1, airT)); Juice.Haptic(2); }
            }
            if (!air || car.grounded >= 2) wasAir = air; else wasAir = true;
            // crashes: hard impacts cost hull (traffic and props handle their own)
            if (car.impact > 0)
            {
                float imp = car.impact; float head = car.headOn; car.ClearEvents();
                if (imp > 4 && Time.time - lastImpact > .25f) { lastImpact = Time.time; Fx.I.Sparks(p + transform.forward * 1.5f, (int)Mathf.Min(20, imp), Color.white); Events.Bump(imp); }
                if (imp > 17 * Mods.Stats.crashTol && head > .85f) { if (Damage(Run.I != null && Run.I.Has("devil") ? 2 : 1, "crash")) Events.Crash(); }
                else if (imp > 9) { PixelCam.I.Shake(.4f); Sfx.Play("land", .7f, .8f); }
            }
        }

        public void Place(Vector3 p, float yaw) { car.Place(p, yaw); Marks.I?.Clear(); }
        public float Speed => car.rb.linearVelocity.magnitude;
        public Vector3 Vel => car.rb.linearVelocity;
    }

    /// <summary>Builds the low-poly pixel cabs. Local +z forward, origin at the body's centre of mass (~0.9 m above ground).</summary>
    public static class CarMesh
    {
        public static void Body(Mk m, Chassis ch)
        {
            Color paint = C.Hex(ch.paint), dark = C.Hex("1c1a24"), trim = C.Hex("2e2c3a"), glass = C.Hex("1a2a44", .4f), acc = C.Hex(ch.accent, 3.2f);
            Color head = C.Hex("fff6d8", 6), tail = C.Hex("ff2050", 5), chrome = C.Hex("b8b8cc");
            Color paintTop = C.Mul(paint, 1.08f);
            switch (ch.id)
            {
                case "brick":
                    m.Box(new Vector3(0, -.12f, 0), new Vector3(1.9f, .62f, 4.4f), paint, paintTop, 0);
                    m.Box(new Vector3(0, .62f, -.35f), new Vector3(1.82f, .86f, 3.2f), paint, paintTop, Mk.NoBottom);
                    m.Box(new Vector3(0, .66f, 1.27f), new Vector3(1.6f, .5f, .05f), glass, glass, 0);
                    m.Box(new Vector3(0, .08f, 2.28f), new Vector3(2f, .5f, .18f), chrome, chrome, 0);             // bull bar
                    for (int i = -1; i <= 1; i += 2) m.Box(new Vector3(i * .55f, .08f, 2.36f), new Vector3(.12f, .62f, .12f), chrome, chrome, 0);
                    m.Box(new Vector3(0, 1.12f, -.4f), new Vector3(1.6f, .06f, 2.6f), dark, dark, 0);              // roof rack
                    m.Box(new Vector3(-.35f, 1.32f, -.8f), new Vector3(.7f, .36f, .8f), C.Hex("a07a4a"), C.Hex("b88a52"), 0);
                    m.Box(new Vector3(.4f, 1.27f, .1f), new Vector3(.5f, .26f, .6f), C.Hex("4a7a5a"), C.Hex("5a8a6a"), 0);
                    m.Box(new Vector3(0, .25f, 0), new Vector3(1.94f, .12f, 4.2f), acc, acc, Mk.NoTop | Mk.NoBottom);   // stripe
                    m.Box(new Vector3(-.7f, .05f, 2.2f), new Vector3(.3f, .16f, .06f), head, head, 0); m.Box(new Vector3(.7f, .05f, 2.2f), new Vector3(.3f, .16f, .06f), head, head, 0);
                    m.Box(new Vector3(0, .1f, -2.22f), new Vector3(1.7f, .12f, .06f), tail, tail, 0);
                    break;
                case "moth":
                    m.Box(new Vector3(0, -.22f, 0), new Vector3(1.86f, .42f, 4.3f), paint, paintTop, 0);
                    m.Wedge(new Vector3(0, -.01f, 1.25f), 1.7f, 1.7f, .01f, paint, paintTop);
                    m.Box(new Vector3(0, .22f, -.4f), new Vector3(1.3f, .46f, 1.8f), glass, glass, Mk.NoBottom);
                    m.Box(new Vector3(0, .47f, -.5f), new Vector3(1.1f, .04f, 1.2f), paintTop, paintTop, Mk.NoBottom);
                    m.Box(new Vector3(0, .55f, -1.95f), new Vector3(2.1f, .06f, .5f), dark, acc, 0);                 // wing
                    for (int i = -1; i <= 1; i += 2) m.Box(new Vector3(i * .7f, .25f, -1.95f), new Vector3(.06f, .5f, .3f), dark, dark, 0);
                    m.Box(new Vector3(0, -.06f, 0), new Vector3(1.9f, .06f, 3.6f), acc, acc, Mk.NoTop | Mk.NoBottom);
                    m.Box(new Vector3(-.62f, -.12f, 2.16f), new Vector3(.42f, .1f, .06f), head, head, 0); m.Box(new Vector3(.62f, -.12f, 2.16f), new Vector3(.42f, .1f, .06f), head, head, 0);
                    m.Box(new Vector3(0, -.06f, -2.16f), new Vector3(1.7f, .08f, .06f), tail, tail, 0);
                    break;
                default:
                    m.Box(new Vector3(0, -.14f, 0), new Vector3(1.84f, .58f, 4.3f), paint, paintTop, 0);
                    m.Box(new Vector3(0, .43f, -.3f), new Vector3(1.52f, .56f, 2.1f), glass, glass, Mk.NoBottom);
                    m.Box(new Vector3(0, .72f, -.35f), new Vector3(1.5f, .05f, 1.7f), paintTop, paintTop, Mk.NoBottom);
                    for (int i = -1; i <= 1; i += 2) m.Box(new Vector3(i * .74f, .43f, -.3f), new Vector3(.06f, .56f, .12f), paint, paint, Mk.NoBottom);   // B-pillars
                    m.Box(new Vector3(0, .9f, -.35f), new Vector3(.8f, .3f, .32f), C.Hex("ffd36a", 3.5f), C.Hex("ffd36a", 3.5f), Mk.NoBottom);   // roof light
                    m.Box(new Vector3(0, -.02f, 0), new Vector3(1.88f, .1f, 3.9f), C.Hex("1c1a24"), C.Hex("1c1a24"), Mk.NoTop | Mk.NoBottom);
                    for (int k = -3; k <= 3; k++) m.Box(new Vector3(0, -.02f, k * .52f), new Vector3(1.9f, .1f, .26f), C.Hex("f6f0e0"), C.Hex("f6f0e0"), Mk.NoTop | Mk.NoBottom);   // checker band
                    m.Box(new Vector3(-.64f, .02f, 2.16f), new Vector3(.36f, .14f, .06f), head, head, 0); m.Box(new Vector3(.64f, .02f, 2.16f), new Vector3(.36f, .14f, .06f), head, head, 0);
                    m.Box(new Vector3(-.6f, .05f, -2.16f), new Vector3(.42f, .12f, .06f), tail, tail, 0); m.Box(new Vector3(.6f, .05f, -2.16f), new Vector3(.42f, .12f, .06f), tail, tail, 0);
                    m.Box(new Vector3(0, -.38f, 2.18f), new Vector3(1.9f, .14f, .1f), trim, trim, 0); m.Box(new Vector3(0, -.38f, -2.18f), new Vector3(1.9f, .14f, .1f), trim, trim, 0);
                    for (int i = -1; i <= 1; i += 2) m.Box(new Vector3(i * 1f, .3f, .7f), new Vector3(.16f, .1f, .12f), trim, trim, 0);   // mirrors
                    break;
            }
            m.Box(new Vector3(0, -.47f, 0), new Vector3(1.5f, .04f, 3.6f), acc, acc, Mk.NoTop);   // underglow strip
        }
    }

    /// <summary>Skid marks: a ring of flat dark quads.</summary>
    public class Marks : MonoBehaviour
    {
        public static Marks I; Mk mk = new(); Mesh mesh; const int Max = 900; int n; readonly Vector3[] last = new Vector3[4]; float lastT;
        public static Marks Create() { var go = new GameObject("Marks"); I = go.AddComponent<Marks>(); I.mesh = new Mesh(); go.AddComponent<MeshFilter>().sharedMesh = I.mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Lib.Solid; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return I; }
        readonly List<Vector3> pts = new(); readonly List<Vector3> sides = new();
        public void Add(Vector3 p, Vector3 side, float w)
        {
            pts.Add(p); sides.Add(side * w);
        }
        public void Clear() { mk.Clear(); mesh.Clear(); pts.Clear(); sides.Clear(); prev.Clear(); }
        readonly List<Vector3> prev = new();
        void LateUpdate()
        {
            if (pts.Count == 0) { prev.Clear(); return; }
            if (prev.Count == pts.Count)
            {
                var col = C.Hex("141018");
                for (int i = 0; i < pts.Count; i++)
                {
                    var a = prev[i]; var b = pts[i]; if ((a - b).sqrMagnitude > 9 || (a - b).sqrMagnitude < .01f) continue;
                    var s = sides[i];
                    mk.Quad(a - s, b - s, b + s, a + s, col, false);
                }
                if (mk.V.Count > Max * 4) { int cut = mk.V.Count - Max * 4; mk.V.RemoveRange(0, cut); mk.N.RemoveRange(0, cut); mk.Cl.RemoveRange(0, cut); mk.U.RemoveRange(0, cut); mk.T.Clear(); for (int i = 0; i < mk.V.Count; i += 4) { mk.T.Add(i); mk.T.Add(i + 1); mk.T.Add(i + 2); mk.T.Add(i); mk.T.Add(i + 2); mk.T.Add(i + 3); } }
                mesh.Clear(); mesh.SetVertices(mk.V); mesh.SetNormals(mk.N); mesh.SetColors(mk.Cl); mesh.SetUVs(0, mk.U); mesh.SetTriangles(mk.T, 0); mesh.RecalculateBounds();
            }
            prev.Clear(); prev.AddRange(pts); pts.Clear(); sides.Clear();
        }
    }
}
