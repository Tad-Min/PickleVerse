// PickleVerse VFX - the falling and swirling cherry petals of the Sakura reveal (one dynamic mesh, six vertices a petal, written by
// the reveal each frame). Texture: a 2x2 sheet of petals; vertex colour: tint (rgb) and glow (a); lit like the land, the low sun
// shining through from behind, both sides.
Shader "PickleVerse/VFX/Sakura Petal"
{
    Properties
    {
        _BaseMap("Petals (2x2)", 2D) = "white" {}
        _Cutoff("Alpha cut", Range(0, 1)) = .45
        _Translucency("Sun through", Range(0, 2)) = .9
        _Glow("Glow", Range(0, 4)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Petal"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "SakuraLand.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half _Cutoff, _Translucency, _Glow;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct V { float4 positionCS : SV_POSITION; float3 p : TEXCOORD0; half3 n : TEXCOORD1; float2 uv : TEXCOORD2; half4 color : COLOR; };

            V vert(A a)
            {
                V o;
                o.positionCS = TransformObjectToHClip(a.positionOS.xyz);
                o.p = a.positionOS.xyz;
                o.n = a.normalOS;
                o.uv = a.uv;
                o.color = a.color;
                return o;
            }

            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                clip(tex.a - _Cutoff);
                half3 n = normalize(i.n) * (front ? 1 : -1);
                half3 v = normalize(_SakuraCamera.xyz - i.p);
                half3 albedo = tex.rgb * i.color.rgb;
                half3 color = SakuraLight(albedo, n, v, i.p, .5, _Translucency) + albedo * i.color.a * _Glow;
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
