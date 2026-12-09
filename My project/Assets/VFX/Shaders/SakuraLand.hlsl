// PickleVerse VFX - the Sakura reveal's landscape, shared by its shaders. Everything is drawn in stage space (the object space of the
// land under the reveal root: metres, x right, y up, z away from the camera), lit by uniforms the reveal sets each frame instead of
// the scene's lights: the low sun behind the tree, a pink sky fill from the front left, the sky and meadow as ambient.
#ifndef PICKLEVERSE_SAKURA_LAND
#define PICKLEVERSE_SAKURA_LAND

float4 _SakuraSun;          // xyz direction to the sun (stage), w intensity
half4 _SakuraSunColor;
float4 _SakuraFill;         // xyz direction to the sky fill (stage), w intensity
half4 _SakuraFillColor;
half4 _SakuraSkyUp, _SakuraSkyDown;
float4 _SakuraCamera;       // camera position (stage)
float4 _SakuraWind;         // x wind, y time (s), z breeze
half4 _SakuraMistColor;
float4 _SakuraCore;         // the pink light in the eye of the storm: xyz position (stage), w strength (W / 4 pi^2)
half4 _SakuraCoreColor;

/// Diffuse light on a surface: sun wrapped round and shining through thin things from behind, the sky fill and the ambient.
half3 SakuraLight(half3 albedo, half3 n, half3 v, float3 p, half wrap, half translucency)
{
    float3 toCore = _SakuraCore.xyz - p;
    float d2 = max(dot(toCore, toCore), .04);
    half core = _SakuraCore.w / d2 * saturate((dot(n, toCore * rsqrt(d2)) + .5) / 1.5);
    half3 L = _SakuraSun.xyz, F = _SakuraFill.xyz;
    half ndl = dot(n, L);
    half sun = saturate((ndl + wrap) / (1 + wrap));
    half through = translucency * saturate(-ndl) * (.35 + .65 * pow(saturate(dot(-v, L)), 3));
    half3 throughColor = half3(1, .62, .72);           // light through a petal turns pink, as the demo's subsurface
    half fill = saturate((dot(n, F) + wrap * .5) / (1 + wrap * .5));
    half3 ambient = lerp(_SakuraSkyDown.rgb, _SakuraSkyUp.rgb, n.y * .5 + .5);
    return albedo * (ambient + _SakuraSunColor.rgb * _SakuraSun.w * (sun + through * throughColor) + _SakuraFillColor.rgb * _SakuraFill.w * fill +
        _SakuraCoreColor.rgb * core);
}

/// The three veils of pink mist the demo hangs in front of the mountains (vertical planes at 80, 140 and 190 m), crossed by the ray
/// from the camera to a point (or along a direction when `far`).
half3 SakuraMist(half3 color, float3 p, bool far)
{
    float3 c = _SakuraCamera.xyz;
    float3 d = far ? p : p - c;
    const float3 planes = float3(190, 140, 80);
    const float3 alpha = float3(.55, .50, .45);
    [unroll] for (int i = 0; i < 3; i++)
    {
        float t = (planes[i] - c.z) / max(d.z, 1e-4);
        bool crossed = d.z > 1e-4 && t > 0 && (far || t < 1);
        float h = c.y + t * d.y;
        float a = alpha[i] * pow(saturate(1 - (h + 2) / 12), 2.5);
        color = crossed ? lerp(color, _SakuraMistColor.rgb, a) : color;
    }
    return color;
}

/// Sky of the demo's world: a ramp on the height of the view direction (warm at the horizon, blue above), times its strength.
half3 SakuraSky(float h)
{
    h = max(h, 0);
    half3 a = half3(1.0, .66, .55), b = half3(1.0, .70, .72), c = half3(.86, .62, .84), d = half3(.50, .55, .90), e = half3(.26, .36, .80);
    half3 col = h < .06 ? lerp(a, b, h / .06) : h < .18 ? lerp(b, c, (h - .06) / .12) : h < .45 ? lerp(c, d, (h - .18) / .27) : lerp(d, e, saturate((h - .45) / .55));
    return col * .9;
}
#endif
