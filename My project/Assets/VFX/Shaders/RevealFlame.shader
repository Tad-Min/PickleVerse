// PickleVerse VFX - a wall of flame on a unit cylinder (radius 1, height 1, object y up): the fire ring around the paddle and the
// column the dragon bursts through in the Dragon Ruby reveal. Tongues come from a small tileable noise (made at runtime, see SkinReveal).
Shader "PickleVerse/VFX/Reveal Flame"
{
    Properties
    {
        [NoScaleOffset] _Noise("Tileable noise", 2D) = "gray" {}
        _Flame("Time, intensity, tiles around, tiles per height", Vector) = (0, 1, 4, .86)
        [Toggle] _Blue("Blue fire", Float) = 0
        [Toggle] _Black("Black smoky tongues", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Flame"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                float4 _Flame;
                half _Blue, _Black;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float3 p : TEXCOORD0; };

            V vert(A a)
            {
                V o;
                o.positionCS = TransformObjectToHClip(a.positionOS.xyz);
                o.p = a.positionOS.xyz;
                return o;
            }

            half3 BlueRamp(half x)
            {
                half3 c = lerp(half3(0, 0, 0), half3(0, .01, .05), saturate(x / .18));
                c = lerp(c, half3(.02, .10, .75), saturate((x - .18) / .20));
                c = lerp(c, half3(.10, .45, 1), saturate((x - .38) / .24));
                c = lerp(c, half3(.45, .80, 1), saturate((x - .62) / .22));
                return lerp(c, half3(.85, .96, 1), saturate((x - .84) / .16));
            }
            half3 Ramp(half x)
            {
                half3 c = lerp(half3(.05, 0, 0), half3(.30, .02, 0), saturate(x / .18));
                c = lerp(c, half3(.9, .16, .01), saturate((x - .18) / .20));
                c = lerp(c, half3(1, .45, .05), saturate((x - .38) / .24));
                c = lerp(c, half3(1, .72, .22), saturate((x - .62) / .22));
                return lerp(c, half3(1, .90, .60), saturate((x - .84) / .16));
            }

            half4 frag(V i) : SV_Target
            {
                float h = i.p.y;
                float around = atan2(i.p.z, i.p.x) * .15915494 + .5;
                float2 uv = float2(around * _Flame.z + _Flame.x * .05, h * _Flame.w - _Flame.x * 1.09);
                half n = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, uv, 0).r * .62 + SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, uv * 2 + .37, 0).r * .38;
                half heat = saturate((n - .22 - .62 * h) * 2.6);
                if (_Black > .5)
                    return half4(.004, .006, .02, smoothstep(.02, .30, heat) * _Flame.y * smoothstep(.05, .25, h) * .65);
                half alpha = smoothstep(.02, .22, heat) * _Flame.y * smoothstep(0, .06, h);
                half3 col = _Blue > .5 ? BlueRamp(heat) * (heat * 2.8 + .5) : Ramp(heat) * (heat * 2.6 + .5);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
