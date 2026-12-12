// PickleVerse VFX - the K18 reveal's tomb, shared by its shaders. Everything is drawn in stage space (the object space of the reveal's
// meshes: metres of the real paddle, x right, y up, z away from the camera). The lights of the hall (18 torches, the moonlight from the
// vault, the toad's eyes, the energy core...) come as global arrays set by K18Reveal every frame; nothing here casts shadows.
#ifndef PICKLEVERSE_K18_REVEAL
#define PICKLEVERSE_K18_REVEAL

#define K18_LIGHTS 28
float4 _K18LightPos[K18_LIGHTS];     // xyz stage position
float4 _K18LightCol[K18_LIGHTS];     // rgb colour x strength at 1 stage metre
float4 _K18LightSpot[K18_LIGHTS];    // xyz direction of a spot, w cosine of its half angle (-2 = point light)
float _K18LightCount;
float4 _K18Camera;                   // xyz camera position (stage)
float4 _K18Fog;                      // x density per stage metre, y strength, z low fog height, w high fog height (stage)
half4 _K18FogLow, _K18FogHigh;       // the haze near the floor (warm) and under the vault (cool)
half4 _K18Ambient;                   // rgb ambient light
float4 _K18Seat;                     // xyz the toad's seat (stage), w the toad's scale (stage m per toad unit)
float4 _K18EyeL, _K18EyeR;           // xyz eye centres (stage)
float4x4 _K18WorldToStage;           // world to stage (the reveal's root): skinned meshes are not drawn in stage space

// toad space (the sculpt's units: x right, y depth, z up) from stage space
float3 K18ToadSpace(float3 p)
{
    float3 d = (p - _K18Seat.xyz) / _K18Seat.w;
    return float3(d.x, d.z, d.y);
}

// diffuse and a little specular from every light of the hall
half3 K18Light(half3 albedo, half3 n, half3 v, float3 p, half roughness, half wrap)
{
    half3 diffuse = _K18Ambient.rgb, specular = 0;
    half shininess = exp2(10 * (1 - roughness) + 1);
    int count = (int)_K18LightCount;
    [loop] for (int i = 0; i < count; i++)
    {
        float3 d = _K18LightPos[i].xyz - p;
        float r2 = dot(d, d);
        half3 l = d * rsqrt(max(r2, 1e-8));
        half e = 1 / max(r2, 4e-4);
        float4 spot = _K18LightSpot[i];
        if (spot.w > -1.5)
            e *= smoothstep(spot.w, spot.w + .08, dot(-l, spot.xyz));
        half ndl = saturate((dot(n, l) + wrap) / (1 + wrap));
        half3 c = _K18LightCol[i].rgb * e;
        diffuse += c * ndl;
        half3 h = normalize(l + v);
        specular += c * pow(saturate(dot(n, h)), shininess) * ndl;
    }
    return albedo * diffuse + specular * (1 - roughness) * .25;
}

// the haze of the hall: thicker with distance, warm low down, cool under the vault
half3 K18Fog(half3 color, float3 p)
{
    float dist = distance(p, _K18Camera.xyz);
    half f = 1 - exp(-dist * _K18Fog.x);
    half3 haze = lerp(_K18FogLow.rgb, _K18FogHigh.rgb, smoothstep(_K18Fog.z, _K18Fog.w, p.y)) * _K18Fog.y;
    return lerp(color, haze, f);
}

// world-aligned (stage-aligned) texture on the three planes, blended by the normal
half4 K18Triplanar(TEXTURE2D_PARAM(tex, samp), float3 p, half3 w, float scale)
{
    half4 x = SAMPLE_TEXTURE2D(tex, samp, p.zy * scale);
    half4 y = SAMPLE_TEXTURE2D(tex, samp, p.xz * scale);
    half4 z = SAMPLE_TEXTURE2D(tex, samp, p.xy * scale);
    return x * w.x + y * w.y + z * w.z;
}

// tangent normals on the three planes, whiteout blend
half3 K18TriplanarNormal(TEXTURE2D_PARAM(tex, samp), float3 p, half3 n, half3 w, float scale, half strength)
{
    half3 tx = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, samp, p.zy * scale), strength);
    half3 ty = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, samp, p.xz * scale), strength);
    half3 tz = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, samp, p.xy * scale), strength);
    tx = half3(tx.xy + n.zy, abs(tx.z) * n.x);
    ty = half3(ty.xy + n.xz, abs(ty.z) * n.y);
    tz = half3(tz.xy + n.xy, abs(tz.z) * n.z);
    return normalize(tx.zyx * w.x + ty.xzy * w.y + tz.xyz * w.z);
}

half3 K18Weights(half3 n)
{
    half3 w = pow(abs(n), 4);
    return w / (w.x + w.y + w.z);
}

float K18Hash(float n) { return frac(sin(n * 12.9898) * 43758.5453); }
#endif
