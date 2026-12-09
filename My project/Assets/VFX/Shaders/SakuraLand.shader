// PickleVerse VFX - surfaces of the Sakura reveal's landscape, one shader with a variant per surface (stage space, lit by the reveal's
// uniforms, see SakuraLand.hlsl):
//   _SK_ROCK      baked stone colour and normal maps, a fine grain up close
//   _SK_BARK      tileable cherry bark along the branches (UV u round, v along), moss at the foot from the vertex colour red
//   _SK_CARD      painted blossom cards of the crown: alpha cut, tinted by the vertex colour, the sun shining through
//   _SK_VCOL      the modelled blossoms (hero cluster, soft masses): vertex colour, alpha = glow
//   _SK_MEADOW    the meadow under the grass: noise-painted grass and soil, bare earth round the rock, fallen petals
//   _SK_MOUNTAIN  far ranges: vertex colour that glows by its alpha, veiled by the pink mist
Shader "PickleVerse/VFX/Sakura Land"
{
    Properties
    {
        _BaseMap("Colour", 2D) = "white" {}
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Normal strength", Range(0, 3)) = 1
        _Noise("Noise (RGBA octaves, tileable)", 2D) = "gray" {}
        _Tint("Tint", Color) = (1, 1, 1, 1)
        _Wrap("Light wrap", Range(0, 1)) = .2
        _Translucency("Sun through", Range(0, 2)) = 0
        _Glow("Self glow", Range(0, 2)) = 0
        _Cutoff("Alpha cut", Range(0, 1)) = .5
        _Rock("Rock centre (stage xz)", Vector) = (0, 0, 0, 0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
        [KeywordEnum(Rock, Bark, Card, VCol, Meadow, Mountain)] _SK("Surface", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Land"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _SK_ROCK _SK_BARK _SK_CARD _SK_VCOL _SK_MEADOW _SK_MOUNTAIN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "SakuraLand.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _Tint;
                float4 _Rock;
                half _BumpScale, _Wrap, _Translucency, _Glow, _Cutoff, _Cull, _SK;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct V
            {
                float4 positionCS : SV_POSITION; float3 p : TEXCOORD0; half3 n : TEXCOORD1; half4 t : TEXCOORD2; float2 uv : TEXCOORD3; half4 color : COLOR;
            };

            V vert(A a)
            {
                V o;
                o.positionCS = TransformObjectToHClip(a.positionOS.xyz);
                o.p = a.positionOS.xyz;
                o.n = a.normalOS;
                o.t = a.tangentOS;
                o.uv = TRANSFORM_TEX(a.uv, _BaseMap);
                o.color = a.color;
                return o;
            }

            half3 Bumped(V i, half3 n, float2 uv)
            {
                half3 ts = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);
                half3 t = normalize(i.t.xyz - n * dot(i.t.xyz, n));
                half3 b = cross(n, t) * (i.t.w < 0 ? -1 : 1);
                return normalize(ts.x * t + ts.y * b + ts.z * n);
            }

            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 n = normalize(i.n) * (front ? 1 : -1);
                half3 v = normalize(_SakuraCamera.xyz - i.p);
                half3 color;
            #if defined(_SK_MOUNTAIN)
                color = i.color.rgb * (i.color.a + .55 * lerp(_SakuraSkyDown.rgb, _SakuraSkyUp.rgb, .6) * 1.3) * _Tint.rgb;
                color = SakuraMist(color, i.p, false);
                return half4(color, 1);
            #elif defined(_SK_CARD)
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                clip(tex.a - _Cutoff);
                half3 albedo = tex.rgb * i.color.rgb * _Tint.rgb;
                color = SakuraLight(albedo, n, v, i.p, _Wrap, _Translucency) + albedo * _Glow;
            #elif defined(_SK_VCOL)
                half3 albedo = i.color.rgb * _Tint.rgb;
                color = SakuraLight(albedo, n, v, i.p, _Wrap, _Translucency) + albedo * i.color.a * _Glow;
            #elif defined(_SK_MEADOW)
                float2 xz = i.p.xz;
                half big = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, xz * .045).r;
                half mid = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, xz * .40 + .37).g;
                half fine = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, xz * 5.1).b;
                half dots = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, xz * 2.6 + .71).a;
                half3 grass = lerp(half3(.10, .20, .06), half3(.24, .34, .10), smoothstep(.3, .7, big));
                grass = lerp(grass, half3(.36, .42, .16), fine * .5);
                half r = length(xz - _Rock.xy);
                half soil = smoothstep(2.4, 1.6, r) * smoothstep(.35, .6, mid);
                half3 albedo = lerp(grass, half3(.20, .14, .10), soil);
                half petals = smoothstep(.80, .86, dots) * smoothstep(.45, .62, big);
                albedo = lerp(albedo, half3(.98, .70, .82), petals * .85);
                color = SakuraLight(albedo, n, v, i.p, .1, 0);
                return half4(color, 1);
            #else
                // rock and bark: textured, normal mapped, a little sheen on the bark
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _Tint.rgb;
                half3 nb = Bumped(i, n, i.uv);
            #if defined(_SK_ROCK)
                half grain = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.uv * 9).b;
                albedo *= .86 + .28 * grain;
            #else
                half moss = i.color.r * smoothstep(.45, .62, SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.uv * .7).g);
                albedo = lerp(albedo, half3(.17, .27, .08), moss * .8);
            #endif
                color = SakuraLight(albedo, nb, v, i.p, _Wrap, 0);
                half3 h = normalize(_SakuraSun.xyz + v);
                color += _SakuraSunColor.rgb * _SakuraSun.w * pow(saturate(dot(nb, h)), 24) * .06;
            #endif
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
