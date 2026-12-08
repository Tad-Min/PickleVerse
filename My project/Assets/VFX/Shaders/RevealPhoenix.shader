// PickleVerse VFX - the Blue Phoenix reveal phoenix (Shop / Collection). Reuses the in-game spirit mesh (BluePhoenixSpirit.fbx: x =
// distance behind the beak, y = across the wings, z = the back; UV0 feather atlas, UV1 x wing-beat weight, y place along the feather).
// The wings open, beat and rise for the scream with the same maths as PhoenixSpirit.shader; head and wings ride one rigid frame on the
// baked flight path, the tail follows the path; what has entered the paddle folds into the face. Fire: flowing along the feathers,
// white-cyan core, blue body, darkening to black at the feather edges and tips, which burn ragged (alpha clip). Emission only.
Shader "PickleVerse/VFX/Reveal Phoenix"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Feather atlas", 2D) = "white" {}
        [NoScaleOffset] _Noise("Tileable noise", 2D) = "gray" {}
        [NoScaleOffset] _PathTex("Path", 2D) = "black" {}
        _PathInfo("Path: step (m), samples", Vector) = (.01, 343, 0, 0)
        _Head("Head arc, entry arc, body length, scale", Vector) = (0, 3.14, .82, .42)
        _Wing("Open, beat (deg), dihedral (deg), time", Vector) = (1, 30, 6, 0)
        _Pose("Head up, beak, heat", Vector) = (0, 0, 3, 0)
        _Entry("Entry point (stage m)", Vector) = (0, .58, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest+20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Phoenix"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            TEXTURE2D(_PathTex); SAMPLER(sampler_PathTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _PathInfo, _Head, _Wing, _Pose, _Entry;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 attr : TEXCOORD1; half4 color : COLOR; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float tip : TEXCOORD1; half4 color : COLOR; };

            float Ease(float a, float b, float x) { float t = saturate((x - a) / (b - a)); return t * t * (3 - 2 * t); }
            float3 Row(float arc, float row)
            {
                float u = (arc / _PathInfo.x + .5) / _PathInfo.y;
                return SAMPLE_TEXTURE2D_LOD(_PathTex, sampler_PathTex, float2(u, (row + .5) * .25), 0).xyz;
            }
            void Turn(inout float s, inout float z, float cs, float cz, float a)
            {
                float c = cos(a), sn = sin(a), ds = s - cs, dz = z - cz;
                s = cs + ds * c + dz * sn;
                z = cz - ds * sn + dz * c;
            }

            V vert(A a)
            {
                V o;
                float3 q = a.positionOS.xyz;
                float s = q.x, y = q.y, z = q.z, time = _Wing.w, open = _Wing.x;
                Turn(s, z, .17, .02, Ease(.17, .05, q.x) * _Pose.x);                                    // head thrown back
                if (q.x < .02 && abs(q.y) < .016 && q.z < .016)
                    Turn(s, z, .02, .02, -_Pose.y);                                                    // beak open
                if (a.attr.x > 0)                                                                     // wings open, beat, rise
                {
                    float side = q.y < 0 ? -1 : 1;
                    float from = abs(q.y) - .045;
                    float r = from * lerp(.22, 1, open);
                    float beat = sin(time * 11.5 - from * 2.6 + 1.2);
                    float ang = radians(_Wing.z) + radians(_Wing.y) * beat * (.55 + .45 * a.attr.x) * open + radians(-55) * (1 - open);
                    float c = cos(ang), sn = sin(ang);
                    float ry = r * c - z * sn, rz = r * sn + z * c;
                    y = side * (.045 + ry);
                    z = rz;
                }
                float tail = smoothstep(.34, .84, s);
                z += sin(time * 7.5 - s * 5.5) * .035 * tail;
                y += sin(time * 4.1 - s * 3.2) * .03 * tail;
                float k = _Head.w;
                s *= k; y *= k; z *= k;
                float lh = _Head.x, anchor = .2 * k, bodyEnd = .34 * k;
                float arcA = lh - anchor;
                float3 pA = Row(arcA, 0) + Row(arcA, 1) * (anchor - s + min(arcA, 0)) + Row(arcA, 2) * z + Row(arcA, 3) * y;
                float arc = lh - s;
                float3 pS = Row(arc, 0) + Row(arc, 1) * min(arc, 0) + Row(arc, 2) * z + Row(arc, 3) * y;
                float3 p = lerp(pA, pS, smoothstep(bodyEnd - .06 * k, bodyEnd + .24 * k, s));
                p = _Entry.xyz + (p - _Entry.xyz) * Ease(_Head.y, _Head.y - .07, arc);                // into the face
                o.positionCS = TransformObjectToHClip(p);
                o.uv = a.uv;
                o.tip = a.attr.y;
                o.color = a.color;
                return o;
            }

            half3 Ramp(half x)
            {
                half3 c = lerp(half3(0, 0, 0), half3(.003, .008, .04), saturate(x / .18));
                c = lerp(c, half3(.01, .08, .55), saturate((x - .18) / .20));
                c = lerp(c, half3(.04, .30, 1), saturate((x - .38) / .22));
                c = lerp(c, half3(.25, .65, 1), saturate((x - .60) / .20));
                return lerp(c, half3(.80, .93, 1), saturate((x - .80) / .20));
            }

            half4 frag(V i) : SV_Target
            {
                half4 atlas = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half tip = smoothstep(.5, 1, i.tip);
                half n = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(i.uv.x * 4 - _Wing.w * .35, i.uv.y * 4)).r;
                n = smoothstep(.30, .72, n);
                clip(atlas.a - (.5 + .35 * tip * n));                                                // burning, ragged tips
                // across the feather: atlas v of the wing/body rows is .5..1, of the tail rows 0..5; the body rows get no edge
                half across = abs(frac(i.uv.y * 2) - .5) * 2;
                half feather = (i.uv.x < .5 || i.uv.y < .5) ? 1 : 0;
                half edge = smoothstep(.30, .82, across) * feather;
                half heat = min(atlas.r * (.35 + .75 * n) * (1 - .92 * edge) * (1 - .85 * tip), 1);
                half3 col = Ramp(heat) * lerp(1, i.color.rgb, .2);
                return half4(col * _Pose.z * (.2 + 1.1 * heat), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
