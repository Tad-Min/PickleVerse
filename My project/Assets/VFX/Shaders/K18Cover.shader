// PickleVerse VFX - the curtain that ends the K18 reveal: the three energies sweep over the lens as the slanted blades of the FPT mark
// (blue, orange, green), filaments of light running inside them and hot edges, then part on the white room. Drawn over everything.
// Vertex colour: rgb colour, a = 1 inside the blade, 0 on its edge.
Shader "PickleVerse/VFX/K18 Cover"
{
    Properties
    {
        _BaseMap("Filaments", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Overlay" "Queue" = "Overlay" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Cover"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes a)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(a.positionOS.xyz);
                o.color = a.color;
                o.uv = a.uv;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half f = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).r;
                half hot = 1 - i.color.a;
                half3 lite = lerp(i.color.rgb, half3(1, 1, 1), .55);
                half3 color = lerp(lerp(i.color.rgb, lite, f * .55), lite, hot * .75);
                return half4(color * (.95 + f * .35 + hot * .8), 1);
            }
            ENDHLSL
        }
    }
}
