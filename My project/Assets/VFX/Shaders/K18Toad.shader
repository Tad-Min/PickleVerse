// PickleVerse VFX - the living FPT toad of the K18 reveal (skinned): painted vertex colours with their occlusion and gloss, the big eyes
// drawn from the rest pose (white, navy iris, black pupil, two glints), the FPT lettering of the headband and the shirt as cut-out
// decals, an aura of green light on the rim while it gathers its power, and at the end it dissolves into light. Lit by the hall.
// Mesh: colour (linear), uv0 = (occlusion, gloss), uv1 = decal uv, uv2 = rest position (stage).
Shader "PickleVerse/VFX/K18 Toad"
{
    Properties
    {
        _BaseMap("Decal", 2D) = "white" {}
        _NoiseMap("Dissolve noise", 2D) = "gray" {}
        [KeywordEnum(Body, Eyes, Decal)] _K18Part("Part", Float) = 0
        _Aura("Aura", Float) = 0
        _Dissolve("Dissolve", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Pass
        {
            Name "Toad"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _K18PART_BODY _K18PART_EYES _K18PART_DECAL
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "K18Reveal.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NoiseMap); SAMPLER(sampler_NoiseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _Aura, _Dissolve;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv0 : TEXCOORD0; float2 uv1 : TEXCOORD1; float3 rest : TEXCOORD2; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float3 p : TEXCOORD0; half3 n : TEXCOORD1; half4 color : TEXCOORD2; float2 uv0 : TEXCOORD3; float2 uv1 : TEXCOORD4;
                float3 rest : TEXCOORD5;
            };
            Varyings vert(Attributes a)
            {
                Varyings o;
                // a skinned mesh is drawn in its root bone's space, not the stage's: light and haze work in stage space through the world
                float3 world = TransformObjectToWorld(a.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.p = mul(_K18WorldToStage, float4(world, 1)).xyz;
                o.n = mul((float3x3)_K18WorldToStage, TransformObjectToWorldNormal(a.normalOS));
                o.color = a.color;
                o.uv0 = a.uv0;
                o.uv1 = a.uv1;
                o.rest = a.rest;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                // turning into light: a ragged edge eats the body
                half3 rw = K18Weights(normalize(i.n));
                half grain = K18Triplanar(TEXTURE2D_ARGS(_NoiseMap, sampler_NoiseMap), i.rest, rw, 7.5).a;
                clip(grain - _Dissolve * 1.3 + .04);
                half3 n = normalize(i.n);
                half3 v = normalize(_K18Camera.xyz - i.p);
                half3 albedo = i.color.rgb;
                half roughness = 1 - i.uv0.y;
                #if _K18PART_EYES
                float3 q = K18ToadSpace(i.rest);
                float dx = abs(q.x) - .305, dz = q.z - 1.60;
                float r = length(float2(dx, dz));
                half3 c = r < .125 ? lerp(half3(.004, .005, .010), half3(.02, .10, .20), smoothstep(-.02, -.13, dz)) : half3(.86, .85, .82);
                c = r < .082 ? half3(.002, .002, .003) : c;
                float side = sign(q.x);
                float2 g1 = float2(q.x - .04 - side * .305, dz - .055), g2 = float2(q.x + .045 - side * .305, dz - .03);
                c = length(g1) < .030 || length(g2) < .015 ? half3(1, 1, 1) : c;
                albedo = c;
                roughness = .12;
                #elif _K18PART_DECAL
                half4 decal = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv1);
                clip(decal.a - .5);
                albedo = decal.rgb;
                roughness = .5;
                #else
                albedo *= lerp(half3(.35, .33, .36), half3(1, 1, 1), i.uv0.x);
                #endif
                half3 lit = K18Light(albedo, n, v, i.p, roughness, .15);
                half rim = 1 - saturate(dot(n, v));
                lit += lerp(half3(.21, 1, .05), half3(1, 1, .6), .10) * _Aura * (pow(rim, 1.5) * 1.6 + .12);
                // the edge of the dissolve burns green
                lit += half3(.3, 1, .15) * smoothstep(.10, 0, grain - _Dissolve * 1.3 + .04) * step(.01, _Dissolve) * 4;
                return half4(K18Fog(lit, i.p), 1);
            }
            ENDHLSL
        }
    }
}
