// PickleVerse VFX - the K18 ribbons: a band of light whose edges glow and thin out, light filaments running inside it (u along, v across).
// Premultiplied: the band covers what is behind it a little, so the FPT orange stays orange over the blue court instead of turning pink.
// Vertex colour: rgb colour, a strength (0..2).
Shader "PickleVerse/VFX/K18 Ribbon"
{
    Properties
    {
        _BaseMap("Filaments (alpha)", 2D) = "white" {}
        _Intensity("Intensity", Range(0, 4)) = 1
        _Cover("Cover", Range(0, 1)) = .9
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+12" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Ribbon"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half _Intensity, _Cover;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; half fog : TEXCOORD1; };
            Varyings vert(Attributes a)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(a.positionOS.xyz);
                o.color = a.color;
                o.uv = a.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half d = abs(i.uv.y * 2 - 1);
                half body = smoothstep(1, .72, d);
                half edge = smoothstep(.62, .84, d) * body;
                half filament = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw).a * body;
                half k = body * .42 + edge * .65 + filament;
                half3 color = lerp(i.color.rgb, half3(1, 1, 1), filament * .18);
                half strength = i.color.a;
                half3 light = color * k * strength * _Intensity;
                light = MixFogColor(light, half3(0, 0, 0), i.fog);
                half cover = min(body * .9 * saturate(strength), .9) * _Cover;
                return half4(light, cover);
            }
            ENDHLSL
        }
    }
}
