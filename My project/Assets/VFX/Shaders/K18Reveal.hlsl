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

// diffuse and a little specular from every light of the hall. A light too far to matter at this point (the torches down the hall)
// costs a distance and is skipped: below K18_LIGHT_FLOOR it would change the colour by less than a step of an 8-bit screen.
#define K18_LIGHT_FLOOR .0015
half3 K18Light(half3 albedo, half3 n, half3 v, float3 p, half roughness, half wrap)
{
    half3 diffuse = _K18Ambient.rgb, specular = 0;
    half shininess = exp2(10 * (1 - roughness) + 1);
    int count = (int)_K18LightCount;
    [loop] for (int i = 0; i < count; i++)
    {
        float3 d = _K18LightPos[i].xyz - p;
        float r2 = dot(d, d);
        float4 col = _K18LightCol[i];
        half e = 1 / max(r2, 4e-4);
        [branch] if ((col.r + col.g + col.b) * e < K18_LIGHT_FLOOR)
            continue;
        half3 l = d * rsqrt(max(r2, 1e-8));
        float4 spot = _K18LightSpot[i];
        if (spot.w > -1.5)
            e *= smoothstep(spot.w, spot.w + .08, dot(-l, spot.xyz));
        half ndl = saturate((dot(n, l) + wrap) / (1 + wrap));
        half3 c = col.rgb * e;
        diffuse += c * ndl;
        half3 h = normalize(l + v);
        specular += c * exp2(shininess * (saturate(dot(n, h)) - 1) * 1.4427) * ndl;     // pow(ndh, s) ~ e^(s (ndh - 1)): one exp2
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

// world-aligned (stage-aligned) texture on the three planes, blended by the normal. Only the planes that carry weight are read (a wall or
// the floor needs one, an edge two): the derivatives are taken before the branches so the mip levels stay right.
half4 K18Triplanar(TEXTURE2D_PARAM(tex, samp), float3 p, half3 w, float scale)
{
    float2 ux = p.zy * scale, uy = p.xz * scale, uz = p.xy * scale;
    float2 dxx = ddx(ux), dyx = ddy(ux), dxy = ddx(uy), dyy = ddy(uy), dxz = ddx(uz), dyz = ddy(uz);
    half4 c = 0;
    [branch] if (w.x > 0) c += SAMPLE_TEXTURE2D_GRAD(tex, samp, ux, dxx, dyx) * w.x;
    [branch] if (w.y > 0) c += SAMPLE_TEXTURE2D_GRAD(tex, samp, uy, dxy, dyy) * w.y;
    [branch] if (w.z > 0) c += SAMPLE_TEXTURE2D_GRAD(tex, samp, uz, dxz, dyz) * w.z;
    return c;
}

// tangent normals on the planes that carry weight, whiteout blend
half3 K18TriplanarNormal(TEXTURE2D_PARAM(tex, samp), float3 p, half3 n, half3 w, float scale, half strength)
{
    float2 ux = p.zy * scale, uy = p.xz * scale, uz = p.xy * scale;
    float2 dxx = ddx(ux), dyx = ddy(ux), dxy = ddx(uy), dyy = ddy(uy), dxz = ddx(uz), dyz = ddy(uz);
    half3 sum = 0;
    [branch] if (w.x > 0)
    {
        half3 t = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(tex, samp, ux, dxx, dyx), strength);
        sum += half3(t.xy + n.zy, abs(t.z) * n.x).zyx * w.x;
    }
    [branch] if (w.y > 0)
    {
        half3 t = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(tex, samp, uy, dxy, dyy), strength);
        sum += half3(t.xy + n.xz, abs(t.z) * n.y).xzy * w.y;
    }
    [branch] if (w.z > 0)
    {
        half3 t = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(tex, samp, uz, dxz, dyz), strength);
        sum += half3(t.xy + n.xy, abs(t.z) * n.z) * w.z;
    }
    return normalize(sum);
}

// blend weights of the three planes: sharp, and a plane with under 4 % of the weight is dropped (its share goes to the others)
half3 K18Weights(half3 n)
{
    half3 w = pow(abs(n), 4);
    w /= w.x + w.y + w.z;
    w *= step(.04, w);
    return w / max(w.x + w.y + w.z, 1e-4);
}

float K18Hash(float n) { return frac(sin(n * 12.9898) * 43758.5453); }
#endif
