// Sky of the street, one shader for the whole day: a late-afternoon sky that darkens into a moonlit night with
// _PV_NightGlow. The colours without clouds come from small tables (height x angle to the sun); two layers of heaped clouds,
// cirrus and a mackerel field come from baked density maps that drift without ever showing a seam or an end.
Shader "PickleVerse/Environment/Street Sky"
{
    Properties
    {
        [NoScaleOffset] _SkyDay("Sky colour, day", 2D) = "white" {}
        [NoScaleOffset] _SkyNight("Sky colour, night", 2D) = "black" {}
        [NoScaleOffset] _Heaps("Heaped clouds (RG large density and light, BA small)", 2D) = "black" {}
        [NoScaleOffset] _High("High clouds (R cirrus, G mackerel, B mackerel shade)", 2D) = "black" {}
        [NoScaleOffset] _Moon("Moon", 2D) = "white" {}
        _Drift("Cloud speed", Range(0, 3)) = 1
        _Exposure("Exposure", Range(0, 3)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "SanPhoCommon.hlsl"
            TEXTURE2D(_SkyDay); SAMPLER(sampler_SkyDay); TEXTURE2D(_SkyNight); TEXTURE2D(_Heaps); SAMPLER(sampler_Heaps); TEXTURE2D(_High); SAMPLER(sampler_High); TEXTURE2D(_Moon);
            CBUFFER_START(UnityPerMaterial)
                half _Drift, _Exposure;
            CBUFFER_END
            static const float3 Sun = float3(-0.8245, 0.3582, -0.4383), Dusk = float3(-0.8825, 0, -0.4703), MoonDir = float3(0.0402, 0.4770, 0.8780);
            struct A { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A a) { V o; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.positionCS = TransformObjectToHClip(a.positionOS.xyz); o.dir = a.positionOS.xyz; return o; }

            half3 Table(TEXTURE2D_PARAM(t, s), float y, float angle)
            {
                float v = y > 0 ? 0.08 + 0.92 * sqrt(y) : 0.08 - 0.08 * sqrt(saturate(-y / 0.06));
                return SAMPLE_TEXTURE2D_LOD(t, s, float2(angle * 0.5 + 0.5, v), 0).rgb;
            }
            float Remap(float v, float a, float b) { return saturate((v - a) / (b - a)); }
            half3 Ramp4(half t, half3 a, half3 b, half3 c, half3 d, half2 stops)
            {
                return t < stops.x ? lerp(a, b, t / stops.x) : t < stops.y ? lerp(b, c, (t - stops.x) / (stops.y - stops.x)) : lerp(c, d, (t - stops.y) / (1 - stops.y));
            }
            // Two copies of a cloud map drift and cross-fade, so the motion never stops, jumps or runs off the map.
            float2 Phases(float period) { float p = _Time.y * _Drift / period; return frac(float2(p, p + 0.5)) - 0.5; }
            half4 Heaps(float3 d)
            {
                float az = atan2(d.x, d.z) * 0.15915494, v = asin(clamp(d.y, -1, 1)) * 1.14591559;      // map covers 0 to 50 degrees
                float2 ph = Phases(200); half w = abs(ph.x) * 2;
                float2 a = float2(az + ph.x * 0.085 + 0.5, v), b = float2(az + ph.y * 0.085 + 0.5, v);
                // atan2 jumps once around the horizon: explicit level avoids a seam there.
                return lerp(SAMPLE_TEXTURE2D_LOD(_Heaps, sampler_Heaps, a, 0), SAMPLE_TEXTURE2D_LOD(_Heaps, sampler_Heaps, b, 0), w) * step(v, 1);
            }
            half3 High(float3 d)
            {
                float2 p = d.xz / (max(d.y, 0) + 0.16), dir = float2(0.97, 0.26); float2 ph = Phases(180); half w = abs(ph.x) * 2;
                return lerp(SAMPLE_TEXTURE2D_LOD(_High, sampler_High, (p + dir * ph.x * 1.3) * 0.1 + 0.5, 0).rgb, SAMPLE_TEXTURE2D_LOD(_High, sampler_High, (p + dir * ph.y * 1.3) * 0.1 + 0.5, 0).rgb, w);
            }
            half3 Day(float3 d, half4 heaps, half3 high)
            {
                float sd = dot(d, Sun); half sw = pow(Remap(sd, -0.6, 1), 1.6);
                half3 c = Table(TEXTURE2D_ARGS(_SkyDay, sampler_SkyDay), d.y, sd);
                c = lerp(c, lerp(half3(0.930, 0.716, 0.644), half3(1, 0.791, 0.479), sw), high.r * Remap(d.y, 0.10, 0.34) * 0.72);
                c = lerp(c, lerp(lerp(half3(1, 0.815, 0.672), half3(1, 0.831, 0.527), sw), half3(0.584, 0.456, 0.624), high.b), high.g * Remap(d.y, 0.20, 0.40) * 0.85);
                half3 warm = Ramp4(heaps.g, half3(0.434, 0.254, 0.287), half3(0.745, 0.397, 0.270), half3(1, 0.680, 0.352), half3(1, 0.880, 0.624), half2(0.4, 0.7));
                half3 large = lerp(Ramp4(heaps.g, half3(0.262, 0.275, 0.479), half3(0.474, 0.381, 0.565), half3(0.871, 0.584, 0.468), half3(1, 0.863, 0.686), half2(0.34, 0.62)), warm, sw);
                half haze = Remap(d.y, 0.16, 0) * 0.55, rim = pow(sw, 3) * 0.7;
                large = lerp(large, half3(1.6, 1.25, 0.8), (1 - smoothstep(0, 1, heaps.r)) * rim); c = lerp(c, lerp(large, c, haze), heaps.r * 0.98);
                warm = Ramp4(heaps.a, half3(0.434, 0.254, 0.287), half3(0.745, 0.397, 0.270), half3(1, 0.680, 0.352), half3(1, 0.880, 0.624), half2(0.4, 0.7));
                half3 small = lerp(Ramp4(heaps.a, half3(0.386, 0.366, 0.539), half3(0.552, 0.423, 0.565), half3(0.855, 0.552, 0.456), half3(1, 0.791, 0.604), half2(0.34, 0.62)), warm, sw);
                c = lerp(c, lerp(small, c, haze), heaps.b * 0.88);
                c = lerp(c, lerp(half3(0.799, 0.539, 0.456), half3(1, 0.658, 0.323), sw), smoothstep(0, 1, Remap(d.y, 0.09, -0.01)) * 0.75);
                return lerp(c, half3(14, 10, 6), pow(Remap(sd, 0.9, 1), 22) * (1 - heaps.r * 0.9));
            }
            half3 Night(float3 d, half4 heaps, half3 high)
            {
                half3 c = Table(TEXTURE2D_ARGS(_SkyNight, sampler_SkyDay), d.y, dot(d, Dusk));
                float md = dot(d, MoonDir);
                // Stars: one per cell of a direction grid, most of them too faint to see.
                [branch] if (d.y > 0.08)
                {
                    float2 g = float2(atan2(d.x, d.z) * 30, d.y * 40), cell = floor(g); float3 h = frac(sin(float3(dot(cell, float2(127.1, 311.7)), dot(cell, float2(269.5, 183.3)), dot(cell, float2(419.2, 371.9)))) * 43758.5453);
                    float2 o = (frac(g) - (0.2 + 0.6 * h.xy)) * float2(sqrt(1 - d.y * d.y), 1 / sqrt(1 - d.y * d.y)) / float2(30, 40);      // radians on the sky
                    float pixel = max(length(fwidth(d)) * 0.5, 1e-5), size = max(0.00065, pixel), star = saturate(1.6 - length(o) / size) * smoothstep(0.62, 1, h.z) * saturate(0.00085 / size); c += star * 1.5 * Remap(d.y, 0.10, 0.45) * (0.85 + 0.15 * sin(_Time.y * (1.5 + h.x * 2) + h.y * 40));
                }
                half halo = pow(Remap(md, 0.80, 1), 5), near = pow(Remap(md, 0.975, 1), 3);
                c += halo * 0.30 * half3(0.159, 0.275, 0.631) + near * 0.42 * half3(0.584, 0.687, 0.913);
                c = lerp(c, lerp(half3(0.024, 0.044, 0.175), half3(0.456, 0.552, 0.823), saturate(0.12 + halo * 0.9)), high.r * Remap(d.y, 0.10, 0.34) * 0.5);
                float3 right = normalize(cross(float3(0, 1, 0), MoonDir)), up = cross(MoonDir, right); float2 m = float2(dot(d, right), dot(d, up)) / 0.0246;
                half disc = md > 0 ? smoothstep(1.03, 0.97, length(m)) : 0; c = lerp(c, half3(2.6, 2.55, 2.3) * (0.62 + 0.38 * SAMPLE_TEXTURE2D_LOD(_Moon, sampler_SkyDay, m * 0.48 + 0.5, 0).r), disc);
                half lit = saturate(0.45 + halo * 1.6), haze = Remap(d.y, 0.14, 0) * 0.55, edge = pow(Remap(md, 0.72, 1), 2.5) * 0.8;
                half3 large = Ramp4(heaps.g * lit, half3(0.006, 0.011, 0.051), half3(0.014, 0.027, 0.122), half3(0.060, 0.107, 0.332), half3(0.397, 0.503, 0.791), half2(0.30, 0.62));
                large = lerp(large, half3(0.195, 0.091, 0.117), Remap(d.y, 0.26, 0.10) * 0.38); large = lerp(large, half3(0.75, 0.86, 1.15), (1 - smoothstep(0, 1, heaps.r)) * edge); c = lerp(c, lerp(large, c, haze), heaps.r * 0.96);
                half3 small = Ramp4(heaps.a * lit, half3(0.006, 0.011, 0.051), half3(0.014, 0.027, 0.122), half3(0.060, 0.107, 0.332), half3(0.397, 0.503, 0.791), half2(0.30, 0.62));
                small = lerp(small, half3(0.195, 0.091, 0.117), Remap(d.y, 0.195, 0.035) * 0.38); return lerp(c, lerp(small, c, haze), heaps.b * 0.85);
            }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.dir); half4 heaps = Heaps(d); half3 high = High(d);
                STREET_BLEND(c, Day(d, heaps, high), Night(d, heaps, high))
                return half4(StreetToe(c * (_Exposure * StreetExposure())), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
