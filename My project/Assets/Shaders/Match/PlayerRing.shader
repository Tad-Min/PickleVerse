// PickleVerse - the highlight ring on the court under the player's own character. Drawn without textures on one flat quad: a bright ring with
// a dark edge (readable on the blue and the green court, by day and at night), a soft glow inside it and two arcs turning slowly round it.
Shader "PickleVerse/Match/Player Ring"
{
    Properties
    {
        [HDR] _Color("Highlight", Color) = (.06, 1, .14, 1)
        _Radius("Ring radius (0-1 of the quad)", Range(.2, .9)) = .68
        _Width("Ring half width", Range(.005, .1)) = .030
        _Glow("Glow inside", Range(0, 1)) = .30
        _Arc("Turning arcs", Range(0, 1)) = .8
        _Speed("Turns a second", Float) = .12
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Player Ring"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Radius, _Width, _Glow, _Arc, _Speed;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 p : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes a)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(a.positionOS.xyz);
                o.p = a.uv * 2 - 1;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float r = length(i.p), aa = max(fwidth(r), 1e-4);
                float pulse = .88 + .12 * sin(_Time.y * 3.2);
                // the ring and the dark edge on both sides of it
                float d = abs(r - _Radius);
                half ring = 1 - smoothstep(_Width - aa, _Width + aa, d);
                half edge = 1 - smoothstep(_Width * 1.7 - aa, _Width * 1.7 + aa, d);
                // two arcs just outside the ring, a sixth of a turn each
                float turn = frac(atan2(i.p.y, i.p.x) / 6.2831853 + _Time.y * _Speed) * 2;
                float along = abs(frac(turn) - .5);
                half arc = (1 - smoothstep(_Width * .55 - aa, _Width * .55 + aa, abs(r - _Radius - _Width * 4.2))) * (1 - smoothstep(.155, .170, along)) * _Arc;
                // light on the court inside the ring, fading towards the feet, and a little spill outside
                half inside = pow(saturate(r / _Radius), 3) * step(r, _Radius);
                half outside = exp(-max(r - _Radius, 0) * 16) * step(_Radius, r) * saturate((1 - r) * 8);
                half glow = (inside + outside) * _Glow;
                half light = max(max(ring, arc), glow) * pulse;
                half cover = saturate(max(max(ring, arc), max(edge * .55, glow * .6)));
                return half4(_Color.rgb * light, cover) * _Color.a;
            }
            ENDHLSL
        }
    }
}
