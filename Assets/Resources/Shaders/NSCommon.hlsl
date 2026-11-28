// Night Shift shared shader bits: ordered dither, the cutaway that opens buildings between camera and car.
#ifndef NS_COMMON
#define NS_COMMON
float4 _NS_CutPos;      // xyz: the car, w: radius (world units on screen)
float  _NS_CutOn;
float3 _NS_ShadowTint, _NS_SkyAmb, _NS_GroundAmb, _NS_RimCol;
float  _NS_Wet, _NS_Time;

float Bayer2(float2 a) { a = floor(a); return frac(a.x / 2. + a.y * a.y * .75); }
float Bayer4(float2 a) { return Bayer2(.5 * a) * .25 + Bayer2(a) + 1. / 32.; }

// Fragments that sit between the camera and the car (higher than its roof, in front of it, near it on screen) are dithered away.
void NSCut(float3 wp, float2 pix)
{
    if (_NS_CutOn < .5) return;
    float3 vp = TransformWorldToView(wp), vc = TransformWorldToView(_NS_CutPos.xyz);
    if (vp.z - vc.z < 1.2 || wp.y < _NS_CutPos.y + .55) return;
    float d = length(vp.xy - vc.xy);
    float k = saturate((_NS_CutPos.w - d) / 2.2);
    if (k > Bayer4(pix)) discard;
}
#endif
