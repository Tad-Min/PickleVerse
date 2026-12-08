// PickleVerse VFX - particles of the Dragon Ruby reveal, without textures: embers and sparks are round additive streaks
// (_Soft = 0, blend One One), fire puffs are soft alpha-blended balls (_Soft = 1, blend SrcAlpha OneMinusSrcAlpha).
// Particle colour (colour over lifetime) times _Intensity gives the HDR glow.
Shader "PickleVerse/VFX/Reveal Particle"
{
    Properties
    {
        _Intensity("Intensity", Float) = 4.9
        _Soft("Soft ball", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _Src("Source blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst("Destination blend", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Pass
        {
            Name "Particle"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_Src] [_Dst]
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Intensity, _Soft;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };

            V vert(A a)
            {
                V o;
                o.positionCS = TransformObjectToHClip(a.positionOS.xyz);
                o.color = a.color;
                o.uv = a.uv * 2 - 1;
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                half r2 = saturate(dot(i.uv, i.uv));
                half core = (1 - r2) * (1 - r2);
                half ball = pow(1 - r2, 1.6);
                half3 spark = i.color.rgb * _Intensity * core * i.color.a;
                return _Soft > .5 ? half4(i.color.rgb * _Intensity, i.color.a * ball) : half4(spark, 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
