// Houses, stands, barrier and other large surfaces of the street: painted colour x baked light (day and night), or, for
// glass and lit windows, the finished colour of each time of day plus a reflection of the street.
Shader "PickleVerse/Environment/Street Surface"
{
    Properties
    {
        [NoScaleOffset] _BaseMap("Colour", 2D) = "white" {}
        [NoScaleOffset] _LightDay("Baked light, day", 2D) = "white" {}
        [NoScaleOffset] _LightNight("Baked light, night", 2D) = "black" {}
        [Toggle(_STREET_GLASS)] _Glass("Glass: light maps hold finished colour, colour map holds reflectivity", Float) = 0
        _Grain("Surface grain", Range(0, 0.4)) = 0.14
        [NoScaleOffset] _GrainMap("Grain (R)", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "SanPhoCommon.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_LightDay); SAMPLER(sampler_LightDay); TEXTURE2D(_LightNight); TEXTURE2D(_GrainMap); SAMPLER(sampler_GrainMap);
        CBUFFER_START(UnityPerMaterial)
            half _Grain, _Glass;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; half3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        ENDHLSL
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _STREET_GLASS
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half3 normalWS : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes a)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(a.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.uv = a.uv; o.normalWS = TransformObjectToWorldNormal(a.normalOS); return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half3 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                STREET_BLEND(light, SAMPLE_TEXTURE2D(_LightDay, sampler_LightDay, i.uv).rgb, SAMPLE_TEXTURE2D(_LightNight, sampler_LightDay, i.uv).rgb)
                half fog = StreetFog(i.positionWS);
                #if defined(_STREET_GLASS)
                    half3 n = normalize(i.normalWS), v = normalize(_WorldSpaceCameraPos - i.positionWS);
                    half fresnel = 0.05 + 0.95 * pow(1 - saturate(dot(n, v)), 5);
                    half3 c = light + StreetReflection(reflect(-v, n), 1.5) * (fresnel * base.r);
                #else
                    // Plaster and wood grain finer than the baked maps, fading with distance before it can shimmer.
                    half3 w = abs(i.normalWS);
                    float2 g = w.y > max(w.x, w.z) ? i.positionWS.xz : w.x > w.z ? i.positionWS.zy : i.positionWS.xy;
                    half grain = SAMPLE_TEXTURE2D(_GrainMap, sampler_GrainMap, g * 0.55).r * 2 - 1;
                    half3 c = base * light * (1 + grain * _Grain);
                #endif
                return half4(StreetOutput(c, fog), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
