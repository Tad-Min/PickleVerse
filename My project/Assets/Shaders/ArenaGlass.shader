Shader "PickleVerse/UI/Arena Glass"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Top ("Upper tint", Color) = (.08,.13,.23,.96)
        _Bottom ("Lower tint", Color) = (.025,.04,.085,.96)
        _Border ("Edge", Color) = (.60,.74,.87,.25)
        _Cut ("Enable rounded edges", Range(0,.18)) = .045
        _Radius ("Corner radius in pixels", Float) = 15
        [Toggle(PV_PAPER)] _Paper ("Court background", Float) = 0
        [Enum(Box,0,Trapezoid,1,Tab,2,Upper,3,Lower,4)] _Shape ("Outline", Float) = 0
        _Insets ("Left bottom/top and right bottom/top", Vector) = (0,0,0,0)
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
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma shader_feature_local _ PV_PAPER
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata { float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct output { float4 vertex:SV_POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;float4 world:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO };
            fixed4 _Top,_Bottom,_Border;
            float _Cut,_Radius,_Shape;
            float4 _ClipRect,_Insets;
            float segmentDistance2(float2 p, float2 a, float2 b)
            {
                float2 v=b-a;
                float2 d=p-a-v*saturate(dot(p-a,v)/max(dot(v,v),.001));
                return dot(d,d);
            }
            // Slanted sides are inset along their normals so each corner has the same radius.
            float trapezoid(float2 p, float2 size, float r)
            {
                float4 cut=_Insets*size.x;
                float2 slope=(cut.yw-cut.xz)/size.y;
                float2 inset=cut.xz+r*sqrt(1+slope*slope);
                float2 lo=inset+r*slope, hi=inset+(size.y-r)*slope;
                float2 a=float2(lo.x,r), b=float2(size.x-lo.y,r);
                float2 c=float2(size.x-hi.y,size.y-r), d=float2(hi.x,size.y-r);
                float2 sides=inset+p.y*slope;
                bool inside=p.y>=r && p.y<=size.y-r && p.x>=sides.x && p.x<=size.x-sides.y;
                float dist2=min(min(segmentDistance2(p,a,b),segmentDistance2(p,c,d)),
                                min(segmentDistance2(p,b,c),segmentDistance2(p,d,a)));
                return (inside ? -1 : 1)*sqrt(dist2)-r;
            }
            output vert(appdata v){output o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.world=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color;o.uv=v.uv;return o;}
            fixed4 frag(output i):SV_Target
            {
                fixed4 c=lerp(_Bottom,_Top,i.uv.y);
                #if defined(PV_PAPER)
                float x=i.uv.x+.412*(1-i.uv.y);
                float aa=max(fwidth(x),.0001);
                c.rgb*=1-.092*smoothstep(.74-aa,.74,x);
                c.rgb=lerp(c.rgb,1,1-smoothstep(.007,.007+aa,abs(x-.87)));
                c.rgb*=1-.12*(1-smoothstep(.001,.001+aa,abs(x-.899)));
                #else
                float2 size=rcp(max(fwidth(i.uv),.00001));
                float2 p=(i.uv-.5)*size;
                float r=min(_Radius,.5*min(size.x,size.y))*step(.0001,_Cut);
                float2 q=abs(p)-size*.5+r;
                float dist=length(max(q,0))+min(max(q.x,q.y),0)-r;
                if (_Shape==1)
                    dist=trapezoid(i.uv*size,size,r);
                else if (_Shape==2)
                {
                    float2 n=normalize(float2(1,.68));
                    float2 tip=float2(size.x*.5-r,0);
                    float2 v=p-tip;
                    dist=max(dist,(v.x*n.y>abs(v.y)*n.x ? length(v) : dot(float2(v.x,abs(v.y)),n))-r);
                }
                else if (_Shape>=3)
                {
                    float2 local=float2(1-i.uv.x, _Shape==3 ? i.uv.y : 1-i.uv.y);
                    dist=length(local*size)-min(size.x,size.y);
                }
                c.rgb=lerp(c.rgb,_Border.rgb,saturate(1.6+dist)*_Border.a);
                c.a*=saturate(.5-dist);
                #endif
                c*=i.color;
                #ifdef UNITY_UI_CLIP_RECT
                c.a*=UnityGet2DClipping(i.world.xy,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a-.001);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
