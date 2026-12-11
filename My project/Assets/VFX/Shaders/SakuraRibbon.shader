// PickleVerse VFX - the faint ribbons of wind that spiral round the Sakura whirlwind: additive, vertex colour times its alpha.
Shader "PickleVerse/VFX/Sakura Ribbon"
{
    Properties
    {
        _Intensity("Intensity", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Ribbon"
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
                half _Intensity;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };

            V vert(A a)
            {
                V o;
                o.positionCS = TransformObjectToHClip(a.positionOS.xyz);
                o.uv = a.uv;
                o.color = a.color;
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                half across = 1 - abs(i.uv.y);
                half a = i.color.a * smoothstep(0, .7, across);
                return half4(i.color.rgb * _Intensity * a, saturate(a));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
