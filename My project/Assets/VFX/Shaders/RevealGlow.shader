// PickleVerse VFX - procedural glows on a quad (vertices -1..1): the roar shock rings and the impact flash / streak of the Dragon
// Ruby reveal. No texture; _Glow.x is the strength, _Glow.y = 1 draws a ring instead of a soft disc.
Shader "PickleVerse/VFX/Reveal Glow"
{
    Properties
    {
        [HDR] _Color("Colour", Color) = (1, .45, .10, 1)
        _Glow("Strength, ring", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Glow"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Glow;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float2 p : TEXCOORD0; };

            V vert(A a)
            {
                V o;
                o.positionCS = TransformObjectToHClip(a.positionOS.xyz);
                o.p = a.positionOS.xy;
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float r = length(i.p);
                float ring = exp(-pow((r - .86) / .07, 2));
                float disc = exp(-pow(r / .30, 2)) + 2 * exp(-pow(r / .07, 2));
                float f = lerp(disc, ring, _Glow.y) * _Glow.x;
                return half4(_Color.rgb * f * 6, min(f, 1));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
