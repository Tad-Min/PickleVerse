// PickleVerse VFX - the stone of the K18 reveal: weathered rock and masonry on the three planes of the stage, moss where the stone faces
// up, in its hollows and in patches, lit by the torches of the hall, in its haze. With _K18_STATUE the toad statue: the same stone on its
// rest pose, its eyes glowing green, cracks shining in the three FPT colours, and its 64 shards flying apart on the GPU (no CPU work).
Shader "PickleVerse/VFX/K18 Tomb"
{
    Properties
    {
        _BaseMap("Stone colour (A height)", 2D) = "white" {}
        [Normal] _BumpMap("Stone normal", 2D) = "bump" {}
        _MossMap("Moss colour (A height)", 2D) = "white" {}
        [Normal] _MossNormal("Moss normal", 2D) = "bump" {}
        _Scale("Stone tiles per stage metre", Float) = 2.7
        _MossScale("Moss tiles per stage metre", Float) = 7
        _Moss("Moss amount", Range(0, 2)) = .5
        _Wet("Wet", Range(0, 1)) = 0
        _Tint("Tint", Color) = (1, 1, 1, 1)
        _BumpStrength("Relief", Range(0, 3)) = 1
        [Toggle(_K18_STATUE)] _Statue("Statue (shards, eyes, cracks)", Float) = 0
        [Toggle(_K18_FLAT)] _Flat("Plain colour (iron, leaves)", Float) = 0
        _EyeGlow("Eye glow", Float) = 0
        _Crack("Cracks", Float) = 0
        _Motion("x flight time of the shards, y tremble, z time, w gravity", Vector) = (0, 0, 0, 0)
        _FloorA("Floor (z, y) pairs 0-1", Vector) = (0, 0, 1, 0)
        _FloorB("Floor (z, y) pairs 2-3", Vector) = (2, 0, 3, 0)
        [HDR] _Orange("Orange", Color) = (1, .178, .0086, 1)
        [HDR] _Green("Green", Color) = (.056, .672, .027, 1)
        [HDR] _Blue("Blue", Color) = (.008, .258, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Tomb"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _K18_STATUE
            #pragma shader_feature_local _K18_FLAT
            // phones: no relief maps, the strongest plane of the triplanar mapping only (K18Reveal enables it on its lighter path)
            #pragma multi_compile _ K18_LITE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "K18Reveal.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MossMap); SAMPLER(sampler_MossMap);
            TEXTURE2D(_MossNormal); SAMPLER(sampler_MossNormal);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _Tint, _Orange, _Green, _Blue;
                float4 _Motion, _FloorA, _FloorB;
                float _Scale, _MossScale, _Moss, _Wet, _BumpStrength, _EyeGlow, _Crack;
            CBUFFER_END
            #if _K18_STATUE
            float4 _K18ShardC[64];       // xyz centre, w seed
            float4 _K18ShardV[64];       // xyz velocity (stage m per s of flight), w spin (rad/s)
            float4 _K18ShardA[64];       // xyz spin axis, w delay (s); below zero: an eyeball, it turns to light
            #endif
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float3 rest : TEXCOORD0; half3 restN : TEXCOORD1; float3 p : TEXCOORD2; half3 n : TEXCOORD3;
                float2 uv : TEXCOORD4; half4 color : TEXCOORD5;
            };

            float3 Rotate(float3 v, float3 axis, float angle)
            {
                float s = sin(angle), c = cos(angle);
                return v * c + cross(axis, v) * s + axis * dot(axis, v) * (1 - c);
            }

            float FloorAt(float z)
            {
                float y = _FloorA.y;
                y = lerp(y, _FloorA.w, saturate((z - _FloorA.x) / max(_FloorA.z - _FloorA.x, 1e-4)));
                y = z > _FloorA.z ? lerp(_FloorA.w, _FloorB.y, saturate((z - _FloorA.z) / max(_FloorB.x - _FloorA.z, 1e-4))) : y;
                y = z > _FloorB.x ? lerp(_FloorB.y, _FloorB.w, saturate((z - _FloorB.x) / max(_FloorB.z - _FloorB.x, 1e-4))) : y;
                return z > _FloorB.z ? _FloorB.w : y;
            }

            Varyings vert(Attributes a)
            {
                Varyings o;
                float3 p = a.positionOS.xyz;
                float3 n = a.normalOS;
                #if _K18_STATUE
                int s = (int)round(a.color.g * 255);
                float4 c = _K18ShardC[s], v = _K18ShardV[s], ax = _K18ShardA[s];
                float tau = max(_Motion.x - max(ax.w, 0), 0);
                if (_Motion.x <= 0)
                {
                    // before the break: the shards tremble and the cracks open a little
                    float k = _Motion.y, t = _Motion.z;
                    float3 chest = _K18Seat.xyz + float3(0, .75, .1) * _K18Seat.w;
                    float3 shake = float3(sin(t * 71 + c.w), sin(t * 83 + 2 * c.w), sin(t * 67 + 3 * c.w)) * .006 * _K18Seat.w;
                    p += (shake + normalize(c.xyz - chest) * .012 * _K18Seat.w) * k;
                }
                else
                {
                    float3 at = c.xyz + v.xyz * tau + float3(0, -.5 * _Motion.w, 0) * tau * tau;
                    float floorY = FloorAt(at.z);
                    bool hit = at.y < floorY;
                    at.y = max(at.y, floorY);
                    float angle = v.w * (hit ? min(tau, .9) : tau);
                    p = Rotate(p - c.xyz, ax.xyz, angle) + at;
                    n = Rotate(n, ax.xyz, angle);
                    if (ax.w < 0)
                        p = c.xyz + (p - c.xyz) * 1e-4 - float3(0, 100, 0);
                }
                #endif
                o.positionCS = TransformObjectToHClip(p);
                o.rest = a.positionOS.xyz;
                o.restN = a.normalOS;
                o.p = p;
                o.n = n;
                o.uv = a.uv;
                o.color = a.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.n);
                half3 v = normalize(_K18Camera.xyz - i.p);
                #if _K18_FLAT
                half3 albedo = _Tint.rgb;
                half3 lit = K18Light(albedo, n, v, i.p, .55, 0);
                return half4(K18Fog(lit, i.p), 1);
                #else
                half3 rn = normalize(i.restN);
                half3 w = K18Weights(rn);
                #if K18_LITE
                w = w.x > w.y && w.x > w.z ? half3(1, 0, 0) : w.y > w.z ? half3(0, 1, 0) : half3(0, 0, 1);
                #endif
                half4 stone = K18Triplanar(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), i.rest, w, _Scale);
                half big = K18Triplanar(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), i.rest, w, _Scale * .23).a;
                half3 albedo = stone.rgb * lerp(half3(.62, .64, .70), half3(1.15, 1.10, 1.0), smoothstep(.25, .80, big)) * _Tint.rgb;
                half want = rn.y * .34 + big * .85 + (.6 - stone.a) * .45;
                #if _K18_STATUE
                half ao = i.color.r;
                albedo *= lerp(half3(.22, .24, .24), half3(1, 1, 1), smoothstep(.1, .9, ao));
                want += (1 - ao) * .30;
                #endif
                half mask = smoothstep(.56, .80, want + _Moss - .5);
                // moss is read only where it grows, the relief maps only up close: a few metres away they are finer than a pixel
                [branch] if (mask > 0)
                {
                    half4 moss = K18Triplanar(TEXTURE2D_ARGS(_MossMap, sampler_MossMap), i.rest, w, _MossScale);
                    albedo = lerp(albedo, moss.rgb * half3(1.25, 1.25, 1), mask);
                }
                half3 nRest = rn;
                #if !K18_LITE
                half relief = saturate((4.5 - distance(i.p, _K18Camera.xyz)) * .667);
                [branch] if (relief > 0)
                {
                    half3 nStone = K18TriplanarNormal(TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap), i.rest, rn, w, _Scale, _BumpStrength * relief);
                    half3 nMoss = nStone;
                    [branch] if (mask > 0)
                        nMoss = K18TriplanarNormal(TEXTURE2D_ARGS(_MossNormal, sampler_MossNormal), i.rest, rn, w, _MossScale, relief);
                    nRest = normalize(lerp(nStone, nMoss, mask));
                }
                #endif
                // the relief turns with the shard: the difference between the rest normal and the moved one
                half3 nBump = normalize(n + (nRest - rn));
                half roughness = .80 - .42 * _Wet + mask * .15;
                half3 emission = 0;
                #if _K18_STATUE
                albedo = lerp(albedo, half3(.10, .095, .085), i.uv.y);
                float3 q = K18ToadSpace(i.rest);
                float2 eye = float2(abs(q.x) - .315, q.z - 1.605);
                float er = length(eye);
                float3 ball = float3(abs(q.x) - .345, q.y + .47, q.z - 1.625);
                half onBall = smoothstep(.276, .268, length(ball)) * smoothstep(-.45, -.52, q.y);
                half ring = smoothstep(.170, .140, er) * (.16 + .84 * smoothstep(.050, .085, er));
                half eyeLight = onBall * ring * _EyeGlow + onBall * smoothstep(.30, .10, er) * _EyeGlow * .12;
                albedo = lerp(albedo, half3(.035, .035, .033), onBall * smoothstep(.150, .130, er));
                half wide = _Crack * (.012 + big * .050);
                half crack = smoothstep(wide, 0, i.uv.x) * smoothstep(.02, .2, _Crack);
                half3 tri = lerp(_Orange.rgb, lerp(_Blue.rgb, _Green.rgb, smoothstep(.05, .45, q.x)), smoothstep(-.45, -.05, q.x));
                emission = lerp(tri, half3(.2, 1, .12), saturate(eyeLight * 20)) * (eyeLight * 4.2 + crack * 4.5);
                #endif
                half3 lit = K18Light(albedo, nBump, v, i.p, roughness, 0) + emission;
                return half4(K18Fog(lit, i.p), 1);
                #endif
            }
            ENDHLSL
        }
    }
}
