// Streets and paved squares: a small repeating tile picture for the sharp detail, times light baked from above (2.5 cm per
// texel within 25 m of the court, 20 cm beyond). At night the freshly washed street reflects lamps in its puddles.
Shader "PickleVerse/Environment/Street Ground"
{
    Properties
    {
        [NoScaleOffset] _BaseMap("Tile colour", 2D) = "white" {}
        [NoScaleOffset] [Normal] _BumpMap("Tile normal", 2D) = "bump" {}
        _TileSize("Tile size (m)", Float) = 4
        [NoScaleOffset] _NearDay("Light near, day", 2D) = "white" {}
        [NoScaleOffset] _NearNight("Light near, night", 2D) = "black" {}
        [NoScaleOffset] _FarDay("Light far, day", 2D) = "white" {}
        [NoScaleOffset] _FarNight("Light far, night", 2D) = "black" {}
        [NoScaleOffset] _Wet("Puddles (R)", 2D) = "black" {}
        _Sheen("Wet sheen outside puddles", Range(0, 1)) = 0.15
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "SanPhoCommon.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_NearDay); SAMPLER(sampler_NearDay); TEXTURE2D(_NearNight); TEXTURE2D(_FarDay); SAMPLER(sampler_FarDay); TEXTURE2D(_FarNight); TEXTURE2D(_Wet);
        CBUFFER_START(UnityPerMaterial)
            float _TileSize; half _Sheen;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; half3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
        ENDHLSL
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 street : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            // Street lamps near the court (position, strength). The baked light holds what they light up; this adds the long
            // streaks they leave on wet ground, which move with the viewer and cannot be baked.
            #define LAMPS 12
            static const float4 Lamps[LAMPS] = {
                float4(-9.54, 3.77, 17.95, 0.35), float4(16.52, 3.77, 18.27, 0.35), float4(-16.82, 3.77, -18.47, 0.35), float4(16.72, 3.77, -18.47, 0.35), float4(20.72, 3.77, 4.6, 0.35), float4(20.72, 3.77, -6.4, 0.35),
                float4(-33.5, 6.99, 24.8, 1), float4(-12.11, 6.99, 24.7, 1), float4(9.49, 6.99, 24.8, 1), float4(31.9, 6.99, 25, 1), float4(-22.3, 6.99, 13, 1), float4(-22.3, 6.99, -8, 1) };
            half3 LampStreaks(float3 p, half3 v, half3 n, half wet)
            {
                half sum = 0; half3 r = reflect(-v, n); half sharp = lerp(40, 420, wet);
                UNITY_LOOP for (int k = 0; k < LAMPS; k++)
                {
                    float3 to = Lamps[k].xyz - p; float d2 = dot(to, to); half3 l = to * rsqrt(d2);
                    // Stretch the highlight towards the viewer, as ripples in standing water do.
                    half3 q = r - l; q.y *= 0.34; sum += exp2(-dot(q, q) * sharp) * Lamps[k].w * (90 / (d2 + 60));
                }
                return half3(1, 0.62, 0.32) * sum;
            }
            Varyings vert(Attributes a)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.street = a.positionOS.xyz; o.positionWS = TransformObjectToWorld(a.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.street.xz;
                half3 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, p / _TileSize).rgb;
                float2 near = (p - float2(1, 0)) / 51.2; half edge = saturate((0.5 - max(abs(near.x), abs(near.y))) * 12);
                float2 far = (p - float2(1, 0)) / 204.8 + 0.5; near += 0.5;
                // Gradients are taken outside the branches.
                float2 ndx = ddx(near), ndy = ddy(near), fdx = ddx(far), fdy = ddy(far);
                half3 light = 0;
                [branch] if (edge > 0) { STREET_BLEND(a, SAMPLE_TEXTURE2D_GRAD(_NearDay, sampler_NearDay, near, ndx, ndy).rgb, SAMPLE_TEXTURE2D_GRAD(_NearNight, sampler_NearDay, near, ndx, ndy).rgb) light = a * edge; }
                [branch] if (edge < 1) { STREET_BLEND(b, SAMPLE_TEXTURE2D_GRAD(_FarDay, sampler_FarDay, far, fdx, fdy).rgb, SAMPLE_TEXTURE2D_GRAD(_FarNight, sampler_FarDay, far, fdx, fdy).rgb) light += b * (1 - edge); }
                half3 c = base * light;
                float2 tdx = ddx(p) / _TileSize, tdy = ddy(p) / _TileSize;
                [branch] if (_PV_NightGlow > 0.004)
                {
                    half puddle = SAMPLE_TEXTURE2D_GRAD(_Wet, sampler_NearDay, near, ndx, ndy).r * edge;
                    half3 tn = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_BumpMap, sampler_BaseMap, p / _TileSize, tdx, tdy));
                    half3 n = normalize(half3(tn.x * (1 - puddle) * 0.25, 1, tn.y * (1 - puddle) * 0.25)), v = normalize(_WorldSpaceCameraPos - i.positionWS);
                    half fresnel = 0.03 + 0.97 * pow(1 - saturate(dot(n, v)), 5);
                    half3 r = reflect(-v, n); r.y = abs(r.y);
                    half wet = lerp(_Sheen, 1, puddle) * _PV_NightGlow;
                    c += StreetReflection(r, lerp(4.5, 1.2, puddle)) * (fresnel * wet * 1.7) + LampStreaks(i.street, v, n, puddle) * ((fresnel + 0.05) * wet * lerp(3.5, 8, puddle) * edge);
                }
                return half4(StreetOutput(c, StreetFog(i.positionWS)), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
