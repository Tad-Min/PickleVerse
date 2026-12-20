Shader "PickleVerse/UI/Arena Glass"
{
    // Vật liệu giao diện "đồ trên sân": bảng carbon viền phấn, thanh carbon, khối sơn vàng, băng vải xé, giấy kẹp,
    // rãnh nhập liệu và nền mặt sân. Every panel of the game draws with this one shader; the sizes below are pixels of the
    // 1920 x 1080 design and follow the screen height, so a board keeps the same edge on a small window and on a 4K screen.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [KeywordEnum(Auto, Board, Strip, Slab, Tape, Paper, Groove, Court)] _Kind ("Piece", Float) = 0
        _Top ("Face", Color) = (.102,.149,.161,1)
        _Bottom ("Small face", Color) = (.20,.275,.29,1)
        _Border ("Edge", Color) = (.957,.941,.894,1)
        _Radius ("Corner radius, below 1 a share of the size", Float) = 26
        _Edge ("Edge width, below 1 a share of the size", Float) = 7
        [Toggle] _FaceTint ("Image colour paints the face, not the edge", Float) = 0
        [Toggle] _Cloth ("Painted cloth instead of carbon", Float) = 0
        _Depth ("Block depth", Float) = 8
        [Toggle] _Lines ("Painted court lines", Float) = 1
        _Shadow ("Shadow strength", Range(0,1)) = .42
        _Pad ("Room for the shadow in canvas units", Float) = 16
        [NoScaleOffset] _Weave ("Carbon, cloth, paint, paper", 2D) = "gray" {}
        [NoScaleOffset] _Art ("Painted court", 2D) = "gray" {}
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma shader_feature_local _KIND_AUTO _KIND_BOARD _KIND_STRIP _KIND_SLAB _KIND_TAPE _KIND_PAPER _KIND_GROOVE _KIND_COURT
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata { float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct output { float4 vertex:SV_POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;float4 world:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO };
            sampler2D _Weave,_Art;
            fixed4 _Top,_Bottom,_Border;
            float _Radius,_Edge,_FaceTint,_Cloth,_Depth,_Lines,_Shadow,_Pad;
            float4 _ClipRect;

            // The quad grows by the shadow margin; the fragment shader takes the margin off again.
            output vert(appdata v)
            {
                output o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                #if !defined(_KIND_COURT) && !defined(_KIND_GROOVE)
                v.vertex.xy += _Pad * (step(.999, v.uv) - step(v.uv, .001));
                #endif
                o.world = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }
            // The design mixes tones the way a painter sees them; in linear space the same factors must be squared up.
            #if defined(UNITY_COLORSPACE_GAMMA)
            #define TONE(x) (x)
            #else
            #define TONE(x) pow(max(x, 0), 2.2)
            #endif
            #define DARK(a) (1 - TONE(1 - (a)))
            float4 over(float4 under, float3 rgb, float a) { return float4(rgb * a + under.rgb * (1 - a), a + under.a * (1 - a)); }
            float box(float2 p, float2 halfSize, float r)
            {
                float2 q = abs(p) - halfSize + r;
                return length(max(q, 0)) + min(max(q.x, q.y), 0) - r;
            }
            // A knife line: two slow waves, never quite straight.
            float cut(float t, float seed) { return 1.1 * sin(t * .0213 + seed) + .6 * sin(t * .0571 + seed * 2.3); }
            float sheet(float2 P, float2 S, float seed)
            {
                float2 lo = float2(cut(P.y, seed), cut(P.x, seed + 1.7));
                float2 hi = float2(S.x - cut(P.y, seed + 3.1), S.y - cut(P.x, seed + 4.9));
                return max(max(lo.x - P.x, P.x - hi.x), max(lo.y - P.y, P.y - hi.y));
            }
            // Painted block: the right side leans like the sideline seen from the baseline.
            float block(float2 P, float2 S, float lean, float seed)
            {
                float right = S.x - lean * saturate(P.y / S.y);
                return max(max(cut(P.y, seed) * .5 - P.x, (P.x - right) * .99), max(cut(P.x, seed + 2) * .5 - P.y, P.y - S.y + .5));
            }
            float tear(float y, float seed)
            {
                float i = floor(y / 6), f = smoothstep(0, 1, frac(y / 6));
                float a = frac(sin(i * 12.99 + seed) * 43758.5), b = frac(sin((i + 1) * 12.99 + seed) * 43758.5);
                return lerp(a, b, f) * 8 + 4 * sin(y * .11 + seed);
            }
            float fade(float from, float to, float x) { return 1 - smoothstep(from, to, x); }

            float4 frag(output i):SV_Target
            {
                float2 perPixel = float2(length(float2(ddx(i.uv.x), ddy(i.uv.x))), length(float2(ddx(i.uv.y), ddy(i.uv.y))));
                float2 units = float2(length(float2(ddx(i.world.x), ddy(i.world.x))), length(float2(ddx(i.world.y), ddy(i.world.y))));
                float k = max(.35, min(_ScreenParams.x, _ScreenParams.y) / 1080);
                float2 S = rcp(max(perPixel, .00001)) / k;
                float2 P = i.uv * S;
                #if defined(_KIND_COURT)
                float2 uv = i.uv - .5;
                float wide = S.x / max(S.y, 1) / (16.0 / 9.0);
                uv *= wide > 1 ? float2(1, 1 / wide) : float2(wide, 1);
                float4 c = float4(tex2D(_Art, uv + .5).rgb * _Top.rgb, 1);
                #else
                #if !defined(_KIND_GROOVE)
                float2 pad = _Pad / max(units, .00001) / k;
                P -= pad;
                S -= 2 * pad;
                #endif
                float seed = frac(S.x * .137 + S.y * .071) * 6.28;
                float4 grain = tex2D(_Weave, P / 256);
                float4 c = 0;
                #define AA(d) saturate(.5 - (d) * k)

                // One material serves every size: a large surface is a board, a wide low one a row, a small one a block.
                bool large = S.y >= 122 && (S.y > 235 || S.x < 1100);
                #if defined(_KIND_STRIP)
                large = S.y > 235 && S.x > 300 && _Lines > .5;
                #endif
                #if defined(_KIND_AUTO) || defined(_KIND_STRIP)
                if (large)
                #endif
                #if defined(_KIND_AUTO) || defined(_KIND_STRIP) || defined(_KIND_BOARD)
                {
                    float2 h = S * .5, p = P - h;
                    float small = min(S.x, S.y), edge = _Edge < 1 ? max(2, _Edge * small) : _Edge;
                    float r = min(_Radius < 1 ? _Radius * small : _Radius, .5 * small);
                    float d = box(p, h, r);
                    c = over(c, float3(.003, .007, .010), DARK(_Shadow * fade(-10, 15, box(p - float2(-7, -9), h, r))));
                    float2 q = abs(p) - h + r;
                    float2 n = sign(p) * (all(q > 0) ? normalize(max(q, .001)) : q.x > q.y ? float2(1, 0) : float2(0, 1));
                    float bulge = sin(saturate(-d / edge) * 3.1416);
                    c = over(c, _Border.rgb * TONE(.86 + .10 * dot(n, float2(.45, .89)) + .10 * bulge), AA(d) * _Border.a);
                    float f = d + edge;
                    float3 face = _Top.rgb * lerp(1, i.color.rgb, _FaceTint) * TONE((1 + (grain.r - .5) * .26) * (1 - .42 * exp(min(f, 0) * .32)));
                    face = lerp(face, face * 1.9 + .02, .55 * (1 - _FaceTint) * AA(abs(f + 9) - .7));
                    c = over(c, face, AA(f) * _Top.a);
                }
                #endif
                #if defined(_KIND_AUTO)
                else if (S.x > 640)
                #elif defined(_KIND_STRIP)
                else
                #endif
                #if defined(_KIND_AUTO) || defined(_KIND_STRIP)
                {
                    float d = sheet(P, S, seed);
                    c = over(c, float3(.003, .007, .010), DARK(_Shadow * fade(-3, 8, sheet(P - float2(-3, -5), S, seed))));
                    float3 face = _Bottom.rgb * TONE(1 + (lerp(grain.r, grain.b, _Cloth) - .5) * lerp(.22, .10, _Cloth));
                    face += .012 * AA(abs(P.y - S.y + 2.2) - 1);
                    face *= TONE(1 - .32 * AA(P.y - 3));
                    c = over(c, face, AA(d) * _Bottom.a);
                }
                #endif
                #if defined(_KIND_AUTO)
                else
                #endif
                #if defined(_KIND_AUTO) || defined(_KIND_SLAB)
                {
                    float depth = min(_Depth, S.y * .12);
                    float2 F = S - depth;
                    float2 q = P - float2(0, depth);
                    float lean = clamp(F.y * .16, 5, 13);
                    float d = block(q, F, lean, seed);
                    float side = min(min(block(q - float2(depth, -depth), F, lean, seed), block(q - float2(depth, -depth) * .66, F, lean, seed)),
                                     block(q - float2(depth, -depth) * .33, F, lean, seed));
                    #if defined(_KIND_SLAB)
                    float3 tone = _Top.rgb * TONE(1 + (grain.b - .5) * .10);
                    #else
                    float3 tone = _Bottom.rgb * TONE(1 + (grain.r - .5) * .22);
                    #endif
                    c = over(c, float3(.003, .007, .010), DARK(_Shadow * fade(-4, 11, block(q - float2(depth * .2 - 4, -depth - 5), F, lean, seed))));
                    c = over(c, tone * TONE(.62), AA(side));
                    c = over(c, tone, AA(d));
                    #if defined(_KIND_SLAB)
                    if (_Lines > .5 && F.y > 62)
                    {
                        float rightLine = q.x - (F.x - 15 - lean * saturate(q.y / F.y));
                        float painted = max(AA(abs(q.y - F.y + 12) - 2.8) * step(rightLine, 2.5), AA(abs(rightLine) - 2.8) * AA(q.y - F.y + 4));
                        c = over(c, _Border.rgb, painted * AA(d) * .96);
                    }
                    #endif
                }
                #endif
                #if defined(_KIND_TAPE)
                {
                    float2 T = float2(S.x - tear(P.y, seed), S.y);
                    float d = max(sheet(P, S, seed), (P.x - T.x) * .5); // the torn side runs steeply, half the distance keeps it smooth
                    c = over(c, float3(.003, .007, .010), DARK(_Shadow * fade(-3, 8, max(sheet(P - float2(-4, -6), S, seed), P.x + 4 - T.x))));
                    c = over(c, _Top.rgb * TONE(1 + (grain.g - .5) * .16), AA(d) * _Top.a);
                }
                #endif
                #if defined(_KIND_PAPER)
                {
                    float2 h = S * .5, p = P - h;
                    float2 back1 = P + float2(-5, 6) + .016 * float2(-p.y, p.x), back2 = P + float2(2, 3) - .009 * float2(-p.y, p.x);
                    c = over(c, float3(.003, .007, .010), DARK(_Shadow * fade(-6, 14, sheet(P - float2(-7, -9), S, seed))));
                    c = over(c, _Top.rgb * TONE(.86), AA(sheet(back1, S, seed + 1)));
                    c = over(c, _Top.rgb * TONE(.93), AA(sheet(back2, S, seed + 2)));
                    c = over(c, _Top.rgb * TONE(1 + (grain.a - .5) * .10), AA(sheet(P, S, seed)));
                }
                #endif
                #if defined(_KIND_GROOVE)
                {
                    float2 h = S * .5;
                    float d = max(abs(P.x - h.x) - h.x, abs(P.y - h.y) - h.y);
                    float3 well = _Top.rgb * TONE((1 + (grain.r - .5) * .18) * (1 - .30 * fade(0, 14, S.y - P.y)));
                    c = over(c, _Border.rgb, AA(d) * _Border.a);
                    c = over(c, well, AA(d + 1.8) * _Top.a);
                }
                #endif
                #endif
                c.rgb *= lerp(i.color.rgb, 1, _FaceTint);
                c *= i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                c *= UnityGet2DClipping(i.world.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a - .001);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
