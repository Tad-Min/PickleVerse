// Small things of the street (railings, pots, bicycles, wires, far houses, hills): finished colour baked per vertex,
// TEXCOORD1 by day and TEXCOORD2 by night; day alpha 1 marks the hills, whose haze is already painted. No textures at all. Lanterns and bulbs carry HDR values that feed the bloom.
Shader "PickleVerse/Environment/Street Vertex"
{
    Properties { [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull [_Cull]
        HLSLINCLUDE
        #include "SanPhoCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half _Cull;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; half3 normalOS : NORMAL; half4 day : TEXCOORD1; half4 night : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
        ENDHLSL
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            struct Varyings { float4 positionCS : SV_POSITION; half3 colour : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes a)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = TransformObjectToWorld(a.positionOS.xyz); o.positionCS = TransformWorldToHClip(p);
                o.colour = StreetOutput(lerp(a.day.rgb, a.night.rgb, _PV_NightGlow), StreetFog(p) * (1 - a.day.a)); return o;
            }
            half4 frag(Varyings i) : SV_Target { return half4(i.colour, 1); }
            ENDHLSL
        }
    }
    FallBack Off
}
