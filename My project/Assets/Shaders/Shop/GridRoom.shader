// PickleVerse - the white grid room around the inspected paddle (Shop, Collection). Procedural: no textures.
// Object space is room metres (floor centre at the origin, y up). Lines are anti-aliased per pixel, so they stay crisp at any distance.
// The light is baked into the shader (soft top light, corner occlusion, contact shadow under the paddle); a skin reveal can dim it,
// add up to four fire lights and run a glowing wave over the lines (see PaddlePreviewRoom).
Shader "PickleVerse/Shop/Grid Room"
{
    Properties
    {
        _Paper("Wall colour", Color) = (.80, .80, .80, 1)
        _Ink("Line colour", Color) = (.055, .055, .06, 1)
        _Cell("Cell (m)", Float) = .15
        _LineWidth("Line width (m)", Float) = .0065
        _Floor("Floor light", Float) = 1.0
        _Wall("Wall light: bottom, top", Vector) = (.66, .92, 0, 0)
        _RoomLight("Room light", Range(0, 1)) = 1
        _Wave("Wave: front, strength, ring radius, ring glow", Vector) = (-1, 0, 0, 0)
        [HDR] _Heat("Glow colour", Color) = (1, .30, .05, 1)
        _Fill("Fire fill (bounce)", Color) = (0, 0, 0, 0)
        _RingCentre("Centre of the fire on the floor (m)", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry-10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Room"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Paper, _Ink, _Heat, _Fill;
                float4 _Wall, _Wave, _RingCentre;
                float _Cell, _LineWidth, _Floor, _RoomLight;
            CBUFFER_END
            float4 _FirePosition[4];   // xyz room metres
            float4 _FireColor[4];      // rgb colour x watts
            static const float HALF = 2.1;

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct V { float4 positionCS : SV_POSITION; float3 p : TEXCOORD0; half3 n : TEXCOORD1; };

            V vert(A a)
            {
                V o;
                o.positionCS = TransformObjectToHClip(a.positionOS.xyz);
                o.p = a.positionOS.xyz;
                o.n = a.normalOS;
                return o;
            }

            // coverage of the grid lines across one axis, filtered by the pixel footprint
            float Lines(float x)
            {
                float d = abs(frac(x / _Cell + .5) - .5) * _Cell;
                float aa = max(fwidth(x) * .75, 1e-5);
                float w = _LineWidth * .5;
                return (1 - smoothstep(w - aa, w + aa, d)) * saturate(_LineWidth / (2 * aa));
            }

            half4 frag(V i) : SV_Target
            {
                float3 p = i.p;
                half3 n = normalize(i.n);
                half3 an = abs(n);
                half grid = max(max(Lines(p.x) * (1 - an.x), Lines(p.y) * (1 - an.y)), Lines(p.z) * (1 - an.z));
                half3 albedo = lerp(_Paper.rgb, _Ink.rgb, grid);

                // soft light from above, darker corners, contact shadow under the floating paddle
                float floorLike = an.y;
                float edge = min(HALF - abs(p.x) + an.x * 9, HALF - abs(p.z) + an.z * 9);   // distance to the nearest other wall
                float sky = lerp(lerp(_Wall.x, _Wall.y, saturate(p.y / 2.8)), _Floor, floorLike);
                float ao = (1 - .28 * exp(-edge / .22)) * lerp(1 - .30 * exp(-p.y / .22), 1, floorLike);
                float r = length(p.xz);
                ao *= 1 - .30 * floorLike * exp(-r * r / .05);
                half3 light = sky * ao * _RoomLight + .006 + _Fill.rgb * ao;

                // fire
                [unroll] for (int k = 0; k < 4; k++)
                {
                    float3 l = _FirePosition[k].xyz - p;
                    float d2 = dot(l, l) + .02;
                    light += _FireColor[k].rgb * (.03 * saturate(dot(n, l) * rsqrt(d2)) / d2);   // matched to the demo's fire-lit walls
                }

                // glowing wave: along the floor, then up the walls; warm lines next to the fire ring
                float s = r + p.y;
                float d = s - _Wave.x;
                float wave = exp(-pow(max(d, 0) / .14, 2)) * exp(min(d, 0) / .55) * _Wave.y;
                float dr = (length(p.xz - _RingCentre.xy) - _Wave.z) / .30;
                float warm = exp(-dr * dr) * _Wave.w * floorLike;
                half3 emission = _Heat.rgb * (wave + warm) * (grid * 9 + .06);
                return half4(albedo * light + emission, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
