// The lotus pond: two drifting ripple layers over a reflection of the street.
Shader "PickleVerse/Environment/Street Water"
{
    Properties
    {
        [NoScaleOffset] [Normal] _BumpMap("Ripples", 2D) = "bump" {}
        _Deep("Water colour", Color) = (0.045, 0.085, 0.055, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "SanPhoCommon.hlsl"
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _Deep;
            CBUFFER_END
            struct V { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };
            V vert(float4 positionOS : POSITION) { V o; o.positionWS = TransformObjectToWorld(positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); return o; }
            half4 frag(V i) : SV_Target
            {
                float2 p = i.positionWS.xz; float t = _Time.y;
                half3 a = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, p * 0.42 + float2(t * 0.021, t * 0.013))), b = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, p * 0.27 - float2(t * 0.017, -t * 0.024)));
                half3 n = normalize(half3((a.x + b.x) * 0.045, 1, (a.y + b.y) * 0.045)), v = normalize(_WorldSpaceCameraPos - i.positionWS);
                half fresnel = 0.03 + 0.97 * pow(1 - saturate(dot(n, v)), 5); half3 r = reflect(-v, n); r.y = abs(r.y);
                return half4(StreetOutput(_Deep.rgb * lerp(1, 0.10, _PV_NightGlow) + StreetReflection(r, 3) * fresnel, StreetFog(i.positionWS)), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
