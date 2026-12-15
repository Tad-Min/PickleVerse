// PickleVerse - the green "+" at the centre of the mouse aim. One quad drawn at a fixed size on the screen round the landing target, over
// everything (the net stands between the camera and most targets), with a dark edge so it reads on any court. No textures.
Shader "PickleVerse/Match/Aim Cross"
{
    Properties
    {
        [HDR] _Color("Highlight", Color) = (.04, 1, .08, 1)
        _Size("Half size (share of the screen height)", Range(.005, .06)) = .020
        _Width("Arm half width (0-1 of the half size)", Range(.03, .4)) = .125
        _Length("Arm length (0-1 of the half size)", Range(.3, 1)) = .82
        _Edge("Dark edge (0-1 of the half size)", Range(0, .3)) = .115
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+80" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Aim Cross"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Size, _Width, _Length, _Edge;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 p : TEXCOORD0; };
            Varyings vert(Attributes a)
            {
                Varyings o;
                o.p = a.uv * 2 - 1;
                // the same size on the screen at every distance and whatever the parent disc's scale
                o.positionCS = TransformObjectToHClip(float3(0, 0, 0));
                o.positionCS.xy += o.p * float2(_ScreenParams.y / _ScreenParams.x, _ProjectionParams.x < 0 ? -1 : 1) * (_Size * 2 * o.positionCS.w);
                return o;
            }
            // distance to a "+" of arms _Length long and _Width half wide
            float Cross(float2 p)
            {
                p = abs(p);
                p = p.y > p.x ? p.yx : p;
                float2 q = p - float2(_Length, _Width);
                return length(max(q, 0)) + min(max(q.x, q.y), 0);
            }
            half4 frag(Varyings i) : SV_Target
            {
                float d = Cross(i.p), aa = max(fwidth(d), 1e-4);
                half body = 1 - smoothstep(-aa * .5, aa, d);
                half edge = 1 - smoothstep(_Edge - aa * .5, _Edge + aa, d);
                return half4(_Color.rgb * body, max(body, edge * .88)) * _Color.a;
            }
            ENDHLSL
        }
    }
}
