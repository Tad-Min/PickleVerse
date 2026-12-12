// PickleVerse - K18 paddle. PBR over black carbon: the toad, "K18" and the strokes raised, the circuits engraved and glowing in the FPT
// orange, green and blue, a neon tube round the frame, a clear coat on the gloss parts. Light runs slowly along the circuits.
// Mask: R metallic, G occlusion, B glow, A smoothness. Reveal map (read without filtering): R part id / 8 (0 carbon, 1 circuits, 2 toad,
// 3 K18, 4 rim, 5 wrap, 6 F, 7 P, 8 T), G order inside the part. The shop reveal shows every part when its sweep value passes the order;
// until then the part is plain black and its relief lies flat (second UV set: x = may lie flat, y = height above the face plane, m). Only
// the face has that set: _Flatten is on in its material alone, so a mesh without it (the grip) never reads an unbound channel.
Shader "PickleVerse/Paddle/K18"
{
    Properties
    {
        [MainTexture] _BaseMap("Colour", 2D) = "white" {}
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        _MaskMap("Metallic (R) Occlusion (G) Glow (B) Smoothness (A)", 2D) = "white" {}
        [NoScaleOffset] _RevealMap("Part (R) Order (G)", 2D) = "black" {}
        _BumpScale("Normal strength", Range(0, 2)) = 1
        _Cavity("Cavity depth", Range(0, 1)) = .55
        _Lift("Colour kept in the shade", Range(0, .5)) = .06
        _Coat("Clear coat", Range(0, 1)) = .6
        _Glow("Circuit glow", Range(0, 6)) = 1.2
        _Flow("Light running along the circuits", Range(0, 2)) = .8
        _FaceY("Face plane (m from the core)", Float) = .0064
        [MaterialToggle] _Flatten("Relief may lie flat in the reveal (face only: second UV set)", Float) = 0
        [HideInInspector] _Reveal("Shop reveal (base): sweep radius (m), band, glow, face centre (m)", Vector) = (0, 0, 0, .278)
        [HideInInspector] _Form("Shop reveal (base): formed radius (m), edge glow", Vector) = (10, 0, 0, 0)
        [HideInInspector] _K18RevA("Reveal of carbon, circuits, toad, K18", Vector) = (1.5, 1.5, 1.5, 1.5)
        [HideInInspector] _K18RevB("Reveal of rim, wrap, F, P", Vector) = (1.5, 1.5, 1.5, 1.5)
        [HideInInspector] _K18RevC("Reveal of T; black; hot edge; pulse", Vector) = (1.5, 0, 0, 1)
        [HideInInspector] _K18Flash("Stamp flash of F, P, T", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #define _CLEARCOAT 1
            #define _NORMALMAP 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
            TEXTURE2D(_RevealMap); SamplerState sampler_PointClamp_K18Reveal;
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _Reveal, _Form, _K18RevA, _K18RevB, _K18RevC, _K18Flash;
                half _BumpScale, _Cavity, _Lift, _Coat, _Glow, _Flow;
                float _FaceY, _Flatten;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; float2 flat : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; half4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3; half fog : TEXCOORD4; float3 positionOS : TEXCOORD5; half2 flat : TEXCOORD6;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            // the sweep value of a part, from the three packed vectors
            float RevealOf(float id)
            {
                float v = _K18RevA.x;
                v = id > .5 ? _K18RevA.y : v;
                v = id > 1.5 ? _K18RevA.z : v;
                v = id > 2.5 ? _K18RevA.w : v;
                v = id > 3.5 ? _K18RevB.x : v;
                v = id > 4.5 ? _K18RevB.y : v;
                v = id > 5.5 ? _K18RevB.z : v;
                v = id > 6.5 ? _K18RevB.w : v;
                v = id > 7.5 ? _K18RevC.x : v;
                return v;
            }

            Varyings vert(Attributes a)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_TRANSFER_INSTANCE_ID(a, o);
                float3 pos = a.positionOS.xyz;
                // the relief rises out of the flat face as its part is revealed (the front of the face is +z in the model)
                if (_Flatten > .5 && a.flat.x > .5)
                {
                    float2 part = SAMPLE_TEXTURE2D_LOD(_RevealMap, sampler_PointClamp_K18Reveal, a.uv, 0).rg;
                    float id = round(part.r * 8);
                    float up = id > .5 && id < 3.5 ? smoothstep(0, .16, RevealOf(id) - part.g) : smoothstep(.1, .9, _K18RevA.z);
                    pos.z -= sign(pos.z) * a.flat.y * (1 - up);
                }
                VertexPositionInputs p = GetVertexPositionInputs(pos);
                VertexNormalInputs n = GetVertexNormalInputs(a.normalOS, a.tangentOS);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = n.normalWS;
                o.tangentWS = half4(n.tangentWS, a.tangentOS.w * GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(a.uv, _BaseMap);
                o.fog = ComputeFogFactor(p.positionCS.z);
                o.positionOS = pos;
                o.flat = a.flat;
                return o;
            }
            float Hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 x)
            {
                float2 i = floor(x), f = frac(x);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x), lerp(Hash21(i + float2(0, 1)), Hash21(i + 1), f.x), f.y);
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                // the base reveal may form the paddle inside a ragged radius (fully formed by default)
                float revealR = length(float2(i.positionOS.x, i.positionOS.y - _Reveal.w));
                clip(_Form.x - revealR - (Noise(i.positionOS.xy * 34) - .5) * .09);
                half3 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half4 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv);
                float2 part = SAMPLE_TEXTURE2D(_RevealMap, sampler_PointClamp_K18Reveal, i.uv).rg;
                float id = round(part.r * 8), order = part.g;
                float d = RevealOf(id) - order;
                half shown = smoothstep(0, .05, d) * (id < .5 ? 1 - _K18RevC.y : 1);
                half front = smoothstep(-.01, .02, d) * smoothstep(.22, .03, d);
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
                half3 nGeo = normalize(i.normalWS), t = normalize(i.tangentWS.xyz), b = cross(nGeo, t) * i.tangentWS.w;
                half3x3 tbn = half3x3(t, b, nGeo);
                half3 n = normalize(mul(normalTS, tbn));
                // hidden parts are shaded as the plain black face
                half3 plane = _Flatten > .5 && i.flat.x > .5 ? TransformObjectToWorldNormal(float3(0, 0, sign(i.positionOS.z))) : nGeo;
                n = normalize(lerp(plane, n, shown));
                half3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 albedo = lerp(half3(.004, .0042, .005), color * lerp(1, mask.g, _Cavity), shown);
                // light running along the circuits, out from the handle
                half run = pow(frac(order * 2.2 - _Time.y * .35), 9) * _Flow;
                half glow = mask.b * shown * _Glow * _K18RevC.w * (1 + run * (id > .5 && id < 1.5 ? 2.5 : 0));
                half isToad = abs(id - 2) < .5, isK18 = abs(id - 3) < .5, isWrap = abs(id - 5) < .5;
                half hotMask = mask.b + (isToad + isK18 + isWrap) * .2;
                half edge = front * hotMask * _K18RevC.z * 6;
                half flash = dot(half3(abs(id - 6) < .5, abs(id - 7) < .5, abs(id - 8) < .5), _K18Flash.xyz) * 6;
                half3 hotColor = lerp(half3(1, 1, 1), half3(.35, 1, .12), isToad);
                half3 emission = lerp(color, hotColor, front * (.25 + isToad * .3)) * (glow + edge + flash);
                emission += albedo * _Lift * lerp(1, mask.g, .6);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.alpha = 1;
                surface.metallic = lerp(0, mask.r, shown);
                surface.smoothness = lerp(.45, mask.a, shown);
                surface.normalTS = normalTS;
                surface.occlusion = lerp(1, mask.g, .7 * shown);
                surface.emission = emission;
                surface.clearCoatMask = lerp(.04, _Coat * smoothstep(.60, .85, mask.a), shown);
                surface.clearCoatSmoothness = .86;
                surface.specular = half3(1, 1, 1) * lerp(.10, .45, shown);
                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.normalWS = n;
                input.viewDirectionWS = v;
                input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                input.tangentToWorld = tbn;
                input.bakedGI = SampleSH(n);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1, 1, 1, 1);
                half4 result = UniversalFragmentPBR(input, surface);
                result.rgb = MixFog(result.rgb, i.fog);
                return half4(result.rgb, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
