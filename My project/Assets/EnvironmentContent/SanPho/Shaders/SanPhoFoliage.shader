// Tree crowns, flowers and potted plants of the street. Leaf clusters are pictures of the modelled leaves; their light and
// translucency were baked leaf by leaf and averaged per vertex (TEXCOORD1 by day, TEXCOORD2 by night, day alpha = how far
// the wind moves the vertex). Loose leaves use an opaque texel of the same picture, so every plant shares one draw call.
Shader "PickleVerse/Environment/Street Foliage"
{
    Properties
    {
        [NoScaleOffset] _BaseMap("Leaf clusters (colour relative to the cluster, alpha)", 2D) = "white" {}
        _Cutoff("Alpha cutoff", Range(0, 1)) = 0.42
        _Wind("Wind (m)", Range(0, 0.4)) = 0.09
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #include "SanPhoCommon.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); float4 _PV_WindParams;
        CBUFFER_START(UnityPerMaterial)
            half _Cutoff, _Wind;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 day : TEXCOORD1; half4 night : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
        float3 Sway(float3 p, half amount)
        {
            float t = _Time.y; float2 dir = dot(_PV_WindParams.xy, _PV_WindParams.xy) > 0.01 ? _PV_WindParams.xy : float2(0.91, 0.41);
            float gust = sin(dot(p.xz, dir) * 0.35 - t * 0.9) * 0.6 + sin(dot(p.xz, dir.yx) * 0.23 - t * 0.53) * 0.4;
            float flutter = sin(dot(p, float3(2.1, 1.7, 2.6)) + t * 3.1);
            p.xz += dir * ((gust + 0.35) * _Wind * amount); p.y += (flutter * 0.22 - abs(gust) * 0.15) * _Wind * amount; p.x += flutter * 0.18 * _Wind * amount; return p;
        }
        half Coverage(float2 uv)
        {
            half a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a; a = saturate((a - _Cutoff) / max(fwidth(a), 1e-4) + 0.5); clip(a - 0.02); return a;
        }
        ENDHLSL
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 colour : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes a)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = Sway(TransformObjectToWorld(a.positionOS.xyz), a.day.a); o.positionCS = TransformWorldToHClip(p); o.uv = a.uv;
                o.colour = half4(lerp(a.day.rgb, a.night.rgb, _PV_NightGlow), StreetFog(p)); return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); half a = saturate((t.a - _Cutoff) / max(fwidth(t.a), 1e-4) + 0.5); clip(a - 0.02);
                return half4(StreetOutput(t.rgb * 4 * i.colour.rgb, i.colour.a), a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
