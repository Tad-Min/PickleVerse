// PickleVerse VFX - the Dragon Ruby reveal dragon (Shop / Collection). The mesh is straight (x = distance behind the nose, y = back,
// z = side, sculpt metres) and follows its flight path in the vertex stage: every point sits on the path where the head was, so the
// tail follows the head exactly (coil, roar, plunge). Path rows in _PathTex: position, forward, back, side (stage metres).
// Vertex colour: rgb albedo, a glow. Same look as the approved Blender demo (BlenderWork / ArtSource reveal script).
Shader "PickleVerse/VFX/Reveal Dragon"
{
    Properties
    {
        [NoScaleOffset] _PathTex("Path", 2D) = "black" {}
        _PathInfo("Path: step (m), samples", Vector) = (.01, 802, 0, 0)
        _Head("Head arc, entry arc, body length, scale", Vector) = (0, 7.75, 1.98, .55)
        _Pose("Head up, jaw, wiggle, time", Vector) = (0, 0, .016, 0)
        _Heat("Heat", Range(0, 3)) = 1
        _Light("Light response", Range(0, 2)) = 1
        [HDR] _Rim("Rim fire", Color) = (1, .25, .03, 1)
        _ScaleSize("Scale size along the body (m)", Float) = .019
        _Fill("Fire fill (bounce)", Color) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Dragon"
            Tags { "LightMode" = "UniversalForward" }
            // the path frame (-forward, back, side) mirrors the mesh axes, which flips the winding: the outside faces are the back faces
            Cull Front
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_PathTex); SAMPLER(sampler_PathTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _PathInfo, _Head, _Pose;
                half4 _Rim, _Fill;
                half _Heat, _Light, _ScaleSize;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct V { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; half4 color : COLOR; float4 body : TEXCOORD2; };

            float Ease(float a, float b, float x) { float t = saturate((x - a) / (b - a)); return t * t * (3 - 2 * t); }
            float3 Row(float arc, float row)
            {
                float u = (arc / _PathInfo.x + .5) / _PathInfo.y;
                return SAMPLE_TEXTURE2D_LOD(_PathTex, sampler_PathTex, float2(u, (row + .5) * .25), 0).xyz;
            }
            void Turn(inout float s, inout float u, float cs, float cu, float a, inout float3 n)
            {
                float c = cos(a), sn = sin(a), ds = s - cs, du = u - cu;
                s = cs + ds * c + du * sn;
                u = cu - ds * sn + du * c;
                n.xy = float2(n.x * c + n.y * sn, -n.x * sn + n.y * c);
            }

            V vert(A a)
            {
                V o;
                float k = _Head.w;
                float s0 = a.positionOS.x * k, up0 = a.positionOS.y * k, lat = a.positionOS.z * k;
                float s = s0, up = up0;
                float3 n = a.normalOS;
                Turn(s, up, .24 * k, 0, Ease(.30 * k, .16 * k, s0) * _Pose.x, n);                                    // head thrown back
                Turn(s, up, .17 * k, -.035 * k, -Ease(-.040 * k, -.060 * k, up0) * Ease(.17 * k, .12 * k, s0) * _Pose.y, n);   // jaw
                float arc = _Head.x - s;
                float swallow = Ease(_Head.y, _Head.y - .07, arc);       // the part already in the paddle folds into the face
                arc = min(arc, _Head.y);
                float3 p = Row(arc, 0), t = Row(arc, 1), b = Row(arc, 2), side = Row(arc, 3);
                p += t * min(arc, 0);
                float ph = 6.2831853 * (s0 / .55 - 1.15 * _Pose.w);
                float amp = _Pose.z * Ease(.12, .55, s0 / _Head.z);
                float3 offset = b * (up + amp * .5 * cos(ph)) + side * (lat + amp * sin(ph));
                float3 positionOS = p + offset * swallow;
                o.positionWS = TransformObjectToWorld(positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(normalize(-t * n.x + b * n.y + side * n.z));
                o.color = a.color;
                o.body = float4(s0, up0, lat, 0);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                half3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float s = i.body.x;
                // overlapping scales on the ruby trunk
                half trunk = step(.15 * _Head.w, s) * saturate(1 - i.color.a * 2.2) * step(i.color.g, .2);
                float2 q = float2(s / _ScaleSize, atan2(i.body.z, i.body.y) * 2.4);
                q.x += .5 * fmod(floor(abs(q.y)), 2);
                float2 c = frac(q) - .5;
                half d = abs(c.x) + abs(c.y);
                half3 albedo = i.color.rgb;
                albedo *= lerp(1, lerp(1.25, .45, smoothstep(.28, .62, d)), trunk);

                Light main = GetMainLight();
                half wrap = saturate(dot(n, main.direction) * .5 + .5);
                half spec = pow(saturate(dot(n, normalize(main.direction + v))), 36) * .25;
                half3 light = main.color * wrap * .45 + SampleSH(n) + _Fill.rgb * 1.6;
                half3 specular = main.color * spec;
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS);
                    light += l.color * (l.distanceAttenuation * saturate(dot(n, l.direction)));
                LIGHT_LOOP_END
                #endif
                half facing = 1 - saturate(dot(n, v));
                half flicker = .9 + .1 * sin(_Time.y * 15 - s * 14);
                half3 col = albedo * light * _Light + specular
                          + i.color.rgb * (i.color.a * 1.1 + .05) * _Heat * flicker
                          + _Rim.rgb * pow(facing, 2.1) * _Heat * .55;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
