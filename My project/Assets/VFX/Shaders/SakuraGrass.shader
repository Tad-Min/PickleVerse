// PickleVerse VFX - the meadow of the Sakura reveal: thin curved blades that bend in the wind with gusts rolling across, as in the
// Blender demo's Grass.verts(). The mesh holds each blade at rest; the vertex shader bends it from the reveal's wind and time.
//   position: blade root (stage), uv0: (s along the blade 0..1, side -1/+1), uv1: (height, width, direction, lean), uv2: (phase, 0),
//   colour: tip colour (the base is a dark green for every blade).
Shader "PickleVerse/VFX/Sakura Grass"
{
    Properties
    {
        _Translucency("Sun through", Range(0, 2)) = .8
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Grass"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "SakuraLand.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Translucency;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 blade : TEXCOORD1; float2 phase : TEXCOORD2; half4 color : COLOR; };
            struct V { float4 positionCS : SV_POSITION; float3 p : TEXCOORD0; half3 n : TEXCOORD1; half4 color : COLOR; };

            V vert(A a)
            {
                float t = _SakuraWind.y, wind = _SakuraWind.x;
                float3 root = float3(a.positionOS.x, 0, a.positionOS.z);
                float s = a.uv.x, h = a.blade.x, w = a.blade.y, dir = a.blade.z, lean = a.blade.w;
                float x = root.x, y = root.z;
                float gust = .55 + .45 * sin(1.3 * t - .45 * x + .2 * y) * sin(.7 * t + .3 * y);
                float flutter = .25 * sin(6.0 * t + a.phase.x + 2.0 * x);
                float push0 = wind * (.55 * gust + .25 * flutter);
                float bend = lean + push0;
                float2 d0 = float2(cos(dir), sin(dir));
                float3 side = float3(-d0.y, 0, d0.x);
                float ang = bend * pow(s, 1.6);
                float2 leanXY = d0 * lean * pow(s, 1.4) * h * .6;
                float push = push0 * h * pow(s, 1.8);
                float3 c = root + float3(leanXY.x + push, h * s * cos(clamp(ang, 0, 1.2)), leanXY.y);
                float wd = w * pow(1 - s, .8) + 1e-4;
                float3 p = c + side * wd * a.uv.y;
                V o;
                o.positionCS = TransformObjectToHClip(p);
                o.p = p;
                // the blade faces across its lean, tipped toward the sky
                o.n = normalize(float3(d0.x, 1.4, d0.y));
                o.color = half4(lerp(half3(.07, .16, .04), a.color.rgb, s), s);
                return o;
            }

            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 n = normalize(i.n);
                half3 v = normalize(_SakuraCamera.xyz - i.p);
                half3 color = SakuraLight(i.color.rgb, n, v, i.p, .4, _Translucency * i.color.a) * (.55 + .45 * i.color.a);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
