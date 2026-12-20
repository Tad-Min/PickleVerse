// Shared code of the street environment ("Sân phố"). All lighting of the street is baked in Blender, once for the late
// afternoon and once for the night; _PV_NightGlow (published by StadiumEnvironment) blends between the two. Nothing here
// loops over lights or samples shadow maps, so the street costs a few texture reads per pixel. The street shaders have no
// depth passes on purpose: ambient occlusion is already in the baked light, so drawing the street a second time for the
// screen-space effect would only cost time; depth of field treats the missing street as far away, which it is.
#ifndef PV_SANPHO_COMMON
#define PV_SANPHO_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

float _PV_NightGlow;
TEXTURE2D(_PV_StreetPanoDay); TEXTURE2D(_PV_StreetPanoNight); SAMPLER(sampler_PV_StreetPanoDay);
half4 _PV_StreetGrade;      // x = day exposure, y = night exposure

// Air: clear for 36 m, then a slow exponential haze that keeps the far houses readable.
half StreetFog(float3 positionWS)
{
    float d = distance(positionWS, _WorldSpaceCameraPos);
    return (1 - exp(-max(d - 36, 0) / 420)) * 0.92;
}
half3 StreetHaze() { return lerp(half3(0.807, 0.539, 0.434), half3(0.017, 0.025, 0.093), _PV_NightGlow); }
half StreetExposure() { return lerp(_PV_StreetGrade.x, _PV_StreetGrade.y, _PV_NightGlow); }
// A short toe keeps shadows deep and colours clean under the game's soft tone curve.
half3 StreetToe(half3 c) { half x = min(c.r, min(c.g, c.b)); return max(0, c - (x < 0.08 ? max(0, x - 6.25 * x * x) : 0.04) * 0.7); }
half3 StreetOutput(half3 radiance, half fog) { return StreetToe(lerp(radiance, StreetHaze(), fog) * StreetExposure()); }

// Day and night versions live in separate textures: read only the one in use, both while the time of day changes.
#define STREET_BLEND(result, day, night) \
    half3 result; \
    [branch] if (_PV_NightGlow < 0.004) result = day; \
    else { [branch] if (_PV_NightGlow > 0.996) result = night; else result = lerp(day, night, _PV_NightGlow); }

half3 StreetReflection(half3 r, half lod)
{
    float2 uv = float2(atan2(r.x, r.z) * 0.15915494 + 0.5, asin(clamp(r.y, -1, 1)) * 0.31830989 + 0.5);
    STREET_BLEND(c, SAMPLE_TEXTURE2D_LOD(_PV_StreetPanoDay, sampler_PV_StreetPanoDay, uv, lod).rgb, SAMPLE_TEXTURE2D_LOD(_PV_StreetPanoNight, sampler_PV_StreetPanoDay, uv, lod).rgb)
    return c;
}
#endif
