// Light hanging in the night air under street lamps and floodlights: open cones, brightest at the lamp and where the cone is
// seen face on. They collapse to nothing by day.
Shader "PickleVerse/Environment/Street Beam"
{
    Properties { _Strength("Strength", Range(0, 2)) = 1 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" }
        Pass
        {
            Name "Beam"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "SanPhoCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Strength;
            CBUFFER_END
            // TEXCOORD1: rgb colour x strength, a = 1 at the lamp, 0 at the end.
            struct A { float4 positionOS : POSITION; half3 normalOS : NORMAL; half4 light : TEXCOORD1; };
            struct V { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; half4 light : TEXCOORD2; };
            V vert(A a)
            {
                V o; o.positionWS = TransformObjectToWorld(a.positionOS.xyz); o.positionCS = _PV_NightGlow > 0.02 ? TransformWorldToHClip(o.positionWS) : float4(0, 0, -1, 1);
                o.normalWS = TransformObjectToWorldNormal(a.normalOS); o.light = half4(a.light.rgb * _Strength * _PV_NightGlow, a.light.a); return o;
            }
            half4 frag(V i) : SV_Target
            {
                half facing = saturate(abs(dot(normalize(i.normalWS), normalize(_WorldSpaceCameraPos - i.positionWS))));
                return half4(i.light.rgb * (pow(saturate(i.light.a), 2.4) * pow(facing, 2.2)) * StreetExposure(), 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
