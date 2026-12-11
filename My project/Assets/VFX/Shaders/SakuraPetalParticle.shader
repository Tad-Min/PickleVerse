// PickleVerse VFX - cherry petals shed by the ball of the Sakura paddle (Particle System, mesh quads tumbling in 3D, 2x2 petal sheet
// from the texture sheet animation). Petal colour x particle colour, alpha cut, both sides; lit by the court's main light and ambient,
// the light shining through from behind, and a soft pink glow that cools as they fall (particle colour alpha).
Shader "PickleVerse/VFX/Sakura Petal Particle"
{
    Properties
    {
        _BaseMap("Petals (2x2)", 2D) = "white" {}
        _Cutoff("Alpha cut", Range(0, 1)) = .45
        _Glow("Glow", Range(0, 4)) = 1.2
        _Translucency("Light through", Range(0, 2)) = .7
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Pass
        {
            Name "Petal"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half _Cutoff, _Glow, _Translucency;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; half3 n : TEXCOORD0; float2 uv : TEXCOORD1; half4 color : COLOR; half fog : TEXCOORD2; float3 p : TEXCOORD3; };

            V vert(A a)
            {
                V o;
                VertexPositionInputs p = GetVertexPositionInputs(a.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.p = p.positionWS;
                o.n = TransformObjectToWorldNormal(a.normalOS);
                o.uv = TRANSFORM_TEX(a.uv, _BaseMap);
                o.color = a.color;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                clip(tex.a - _Cutoff);
                half3 n = normalize(i.n) * (front ? 1 : -1);
                Light sun = GetMainLight();
                half ndl = dot(n, sun.direction);
                half3 albedo = tex.rgb * i.color.rgb;
                half3 light = SampleSH(n) + sun.color * (saturate(ndl * .6 + .4) + _Translucency * saturate(-ndl) * .6);
                half3 color = albedo * light + albedo * i.color.a * _Glow;
                return half4(MixFog(color, i.fog), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
