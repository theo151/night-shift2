using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>
    /// The pixel camera. The world is drawn by an orthographic camera at a fixed 3/4 angle into a small render target
    /// (about 200 texels on the screen's short side), then shown on a full-screen RawImage at an exact integer scale with
    /// point sampling. The camera is snapped to whole texels so nothing shimmers; the leftover sub-texel offset slides the
    /// image instead, so motion stays perfectly smooth. Screen shake moves in whole art pixels.
    /// </summary>
    public class PixelCam : MonoBehaviour
    {
        public static PixelCam I;
        public Camera cam, present; public RenderTexture rt; RawImage img; RectTransform imgRt;
        public int scale = 4, W, H;
        public float ppu = 6;                  // art pixels per metre
        public float yaw = 32, pitch = 42, dist = 120;
        public Vector3 focus; public Vector2 lead; Vector3 shake; float shakeAmt;
        public int targetShort = 240; public bool garage;
        public static readonly float[] Pitches = { 42, 60, 84 }; public static readonly string[] ViewNames = { "3/4", "HIGH", "TOP-DOWN" };
        public static readonly float[] Yaws = { 32, 12, 58 };
        Quaternion rot;

        public static PixelCam Create()
        {
            var go = new GameObject("PixelCam"); I = go.AddComponent<PixelCam>(); I.Setup(); return I;
        }

        void Setup()
        {
            var cgo = new GameObject("WorldCam"); cgo.transform.SetParent(transform, false);
            cam = cgo.AddComponent<Camera>(); cam.orthographic = true; cam.nearClipPlane = 1; cam.farClipPlane = 400;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.02f, .015f, .03f); cam.allowHDR = true; cam.allowMSAA = false;
            cam.cullingMask = ~(1 << 31);
            var cd = cam.GetUniversalAdditionalCameraData(); cd.renderPostProcessing = false; cd.antialiasing = AntialiasingMode.None; cd.renderShadows = true;
            cd.requiresDepthTexture = true; cd.SetRenderer(0);

            var pgo = new GameObject("PresentCam"); pgo.transform.SetParent(transform, false);
            present = pgo.AddComponent<Camera>(); present.cullingMask = 0; present.clearFlags = CameraClearFlags.SolidColor; present.backgroundColor = Color.black;
            present.depth = 10; present.orthographic = true;
            var pd = present.GetUniversalAdditionalCameraData(); pd.renderPostProcessing = false; pd.renderShadows = false; pd.SetRenderer(1);

            var canvasGo = new GameObject("PixelCanvas"); canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = -100;
            var cs = canvasGo.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; cs.scaleFactor = 1;
            var ig = new GameObject("Frame"); ig.transform.SetParent(canvasGo.transform, false);
            img = ig.AddComponent<RawImage>(); img.raycastTarget = false; imgRt = img.rectTransform;
            imgRt.anchorMin = imgRt.anchorMax = new Vector2(.5f, .5f); imgRt.pivot = new Vector2(.5f, .5f);
            Resize();
        }

        int lastW, lastH;
        void Resize()
        {
            int sw = Mathf.Max(64, Screen.width), sh = Mathf.Max(64, Screen.height);
            int shortSide = Mathf.Min(sw, sh);
            scale = Mathf.Max(1, Mathf.RoundToInt(shortSide / (float)targetShort));
            W = Mathf.CeilToInt(sw / (float)scale) + 2; H = Mathf.CeilToInt(sh / (float)scale) + 2;
            if (rt != null) { cam.targetTexture = null; rt.Release(); Destroy(rt); }
            rt = new RenderTexture(W, H, 24, RenderTextureFormat.DefaultHDR) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "PixelRT", antiAliasing = 1 };
            rt.Create();
            cam.targetTexture = rt; img.texture = rt;
            imgRt.sizeDelta = new Vector2((W - 2) * scale, (H - 2) * scale);
            lastW = Screen.width; lastH = Screen.height;
            UIRoot.OnPixelScale(scale);
        }

        public void Shake(float amt) { shakeAmt = Mathf.Max(shakeAmt, amt); }

        /// <summary>World point → UI canvas position (canvas units = art pixels, origin bottom-left of the screen).</summary>
        public Vector2 ToUI(Vector3 world)
        {
            var v = cam.WorldToViewportPoint(world);
            float x = (v.x * W - 1 - ofs.x), y = (v.y * H - 1 - ofs.y);
            // the visible image is centred on the screen
            float sx = Screen.width / (float)scale, sy = Screen.height / (float)scale;
            return new Vector2(x - ((W - 2) - sx) * .5f, y - ((H - 2) - sy) * .5f) * (scale / (float)UIRoot.Scale);
        }
        public bool OnScreen(Vector3 world, float margin = 0)
        {
            var v = cam.WorldToViewportPoint(world); return v.x > -margin && v.x < 1 + margin && v.y > -margin && v.y < 1 + margin;
        }
        /// <summary>Screen-space direction (UI units) → flat world direction.</summary>
        public Vector3 ScreenDirToWorld(Vector2 d)
        {
            var r = cam.transform.right; r.y = 0; r.Normalize();
            var f = Vector3.Cross(r, Vector3.up); f.y = 0; f.Normalize();
            var w = r * d.x + f * d.y; return w.sqrMagnitude > 1e-6f ? w.normalized : Vector3.forward;
        }
        public Vector3 Forward { get { var f = cam.transform.up; f.y = 0; return f.normalized; } }

        Vector2 ofs;
        void LateUpdate()
        {
            if (Screen.width != lastW || Screen.height != lastH) Resize();
            cam.orthographicSize = (H) / (2f * ppu);
            if (!garage) { pitch = Mathf.MoveTowards(pitch, Pitches[Save.D.view % 3], Time.unscaledDeltaTime * 80); yaw = Mathf.MoveTowardsAngle(yaw, Yaws[Save.D.angle % 3], Time.unscaledDeltaTime * 80); }
            else { pitch = 42; yaw = 32; }
            rot = Quaternion.Euler(pitch, yaw, 0);
            var t = cam.transform; t.rotation = rot;
            Vector3 right = rot * Vector3.right, up = rot * Vector3.up, fwd = rot * Vector3.forward;
            // shake: whole texels, decaying
            shakeAmt = Mathf.MoveTowards(shakeAmt, 0, Time.unscaledDeltaTime * 6);
            float texel = 1f / ppu;
            var sh = shakeAmt > .05f ? new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * (shakeAmt * 3) : Vector2.zero;
            var target = focus - fwd * dist;
            float rx = Vector3.Dot(target, right) / texel, uy = Vector3.Dot(target, up) / texel, fz = Vector3.Dot(target, fwd);
            float sx = Mathf.Round(rx), sy = Mathf.Round(uy);
            ofs = new Vector2(rx - sx, uy - sy);
            sx += Mathf.Round(sh.x); sy += Mathf.Round(sh.y);
            t.position = right * (sx * texel) + up * (sy * texel) + fwd * fz;
            img.uvRect = new Rect((1 + ofs.x) / W, (1 + ofs.y) / H, (W - 2f) / W, (H - 2f) / H);
            Shader.SetGlobalFloat("_NS_Time", Time.time);
        }
    }
}
