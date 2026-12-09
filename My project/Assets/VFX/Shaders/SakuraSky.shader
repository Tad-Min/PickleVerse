// PickleVerse VFX - the sky of the Sakura reveal on a dome round the stage: the demo's colour ramp on the height of the view
// direction, the low sun (a hot disc that blooms) with its warm glow, all behind the veils of pink mist. Drawn after the land.
Shader "PickleVerse/VFX/Sakura Sky"
{
    Properties
    {
        _SunDirection("Direction to the sun (stage), angular radius", Vector) = (.26, .11, .96, .037)
        [HDR] _SunColor("Sun", Color) = (18, 16.5, 14, 1)
        _GlowColor("Sun glow", Color) = (1, .78, .62, 1)
        _GlowStrength("Glow strength", Float) = 2.5
        _GlowRadius("Glow radius (tan)", Float) = .263
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+400" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Sky"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "SakuraLand.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _SunDirection;
                half4 _SunColor, _GlowColor;
                half _GlowStrength, _GlowRadius;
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

            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.p - _SakuraCamera.xyz);
                half3 color = SakuraSky(d.y);
                float3 s = normalize(_SunDirection.xyz);
                float c = dot(d, s);
                float tanA = sqrt(saturate(1 - c * c)) / max(c, 1e-3);
                half fall = c > 0 ? pow(saturate(1 - tanA / _GlowRadius), 2) : 0;
                half a = fall * .85;
                color = lerp(color, _GlowColor.rgb * a * _GlowStrength, saturate(a));
                half disc = c > 0 ? smoothstep(_SunDirection.w * 1.04, _SunDirection.w * .96, tanA) : 0;
                color = lerp(color, _SunColor.rgb, disc);
                color = SakuraMist(color, d, true);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
