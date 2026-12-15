// PickleVerse VFX - the light of the K18 reveal: flames, glows, sparks, embers and the energy ribbons, all added on top of the scene.
// Texture colour x vertex colour x vertex alpha (strength). One shader, three atlases: the sprites (glow, star, ring, puff), the flame
// flipbook and the energy filaments. With _K18_CIRCUIT: the circuit traces, lit as the light runs along them (uv.x = when it arrives).
Shader "PickleVerse/VFX/K18 Light"
{
    Properties
    {
        _BaseMap("Atlas", 2D) = "white" {}
        _Intensity("Intensity", Float) = 1
        [Toggle(_K18_CIRCUIT)] _Circuit("Circuit traces", Float) = 0
        _Prog("How far the light has come", Float) = 0
        _Boost("Strength", Float) = 1
        _Clock("Time (s)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Light"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _K18_CIRCUIT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "K18Reveal.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half _Intensity, _Prog, _Boost, _Clock;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float3 p : TEXCOORD1; };
            Varyings vert(Attributes a)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(a.positionOS.xyz);
                o.color = a.color;
                o.uv = a.uv;
                o.p = a.positionOS.xyz;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                #if _K18_CIRCUIT
                half d = _Prog - i.uv.x;
                half on = smoothstep(0, .012, d);
                half head = exp(-max(d, 0) * 26);
                half pulse = pow(frac(i.uv.x * 2.2 - _Clock * .75), 9);
                half strength = on * (1.5 + head * 14 + pulse * 5) * _Boost;
                half3 light = lerp(i.color.rgb, half3(1, 1, 1), head * .6) * strength;
                #else
                half3 light = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * i.color.rgb * i.color.a * _Intensity;
                #endif
                // the haze of the hall swallows far light too
                float dist = distance(i.p, _K18Camera.xyz);
                light *= exp(-dist * _K18Fog.x * .6);
                return half4(light, 1);
            }
            ENDHLSL
        }
    }
}
