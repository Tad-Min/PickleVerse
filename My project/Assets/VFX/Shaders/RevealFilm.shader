// PickleVerse VFX - the film of a reveal over the whole screen, cropped to its shape (_Fit). RevealFilmPass draws it on the finished frame,
// at the screen's own resolution and under the HUD. The film is graded in Blender: it is shown as it is, without the room's light or
// grading; _Alpha below 1 lets the real room through.
Shader "PickleVerse/VFX/Reveal Film"
{
    Properties
    {
        [NoScaleOffset] _FilmTex("Film", 2D) = "black" {}
        _Fit("Part of the picture (scale xy)", Vector) = (1, 1, 0, 0)
        _Alpha("Alpha", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Overlay" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Film"
            Tags { "LightMode" = "RevealFilm" }
            ZWrite Off
            ZTest Always
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha, Zero One

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_FilmTex);
            float4 _FilmTarget;                                       // x: the target's first row is its top; y: it wants sRGB values
            CBUFFER_START(UnityPerMaterial)
                float4 _Fit;
                float _Alpha;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(uint id : SV_VertexID)
            {
                Varyings o;
                o.positionCS = GetFullScreenTriangleVertexPosition(id);
                o.uv = GetFullScreenTriangleTexCoord(id);
                if (_FilmTarget.x > .5)
                    o.uv.y = 1 - o.uv.y;
                o.uv = (o.uv - .5) * _Fit.xy + .5;
                return o;
            }

            // The VideoPlayer turns the film's sRGB values into linear ones with a cubic (c^3 * .3053 + c^2 * .6822 + c * .0125) that darkens
            // the shadows: 12 of 255 arrives as 7. Solve it for the film's own value (Newton) and convert that exactly.
            float3 Exact(float3 x)
            {
                float3 c = LinearToSRGB(x) + .01;
                for (int n = 0; n < 3; n++)
                    c -= (c * (c * (c * .305306011 + .682171111) + .012522878) - x) / (c * (c * .915918033 + 1.364342222) + .012522878);
                return SRGBToLinear(saturate(c));
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 color = Exact(SAMPLE_TEXTURE2D(_FilmTex, sampler_LinearClamp, i.uv).rgb);
                if (_FilmTarget.y > .5)
                    color = LinearToSRGB(color);
                return half4(color, _Alpha);
            }
            ENDHLSL
        }
    }
}
