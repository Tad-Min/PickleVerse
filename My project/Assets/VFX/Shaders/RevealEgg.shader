// PickleVerse VFX - the Blue Phoenix reveal egg (Shop / Collection): lacquered blue-black shell with faint veins that beat, cracks that
// glow along the borders of its shards (Voronoi of _Seeds, computed per pixel so they stay crisp), a glowing inside, and after the
// burst every shard flies, spins, falls and burns away (per-shard data in _ShardC/_ShardV/_ShardW, shard index in UV2.x).
// Object space: egg metres, y up, bottom at 0. The mesh is made at runtime (BluePhoenixReveal), so it costs no asset.
Shader "PickleVerse/VFX/Reveal Egg"
{
    Properties
    {
        [NoScaleOffset] _Noise("Tileable noise", 2D) = "gray" {}
        _Crack("Crack width, reach, glow, vein glow", Vector) = (0, 0, 0, .03)
        _State("Inside glow, unused, time since the burst", Vector) = (0, 0, -1, 0)
        _Origin("First crack (egg m)", Vector) = (0, .2, -.1, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+5" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Egg"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #define SHARDS 40
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                float4 _Crack, _State, _Origin;
            CBUFFER_END
            float4 _Seeds[SHARDS];        // xyz seed on the shell
            float4 _ShardC[SHARDS];       // xyz centroid, w 1 = stays on the floor and burns away
            float4 _ShardV[SHARDS];       // xyz velocity (m/s)
            float4 _ShardW[SHARDS];       // xyz spin axis * rad/s
            float _SeedCount;
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 shard : TEXCOORD2; };
            struct V { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; float3 rest : TEXCOORD2; };

            float Ease(float a, float b, float x) { float t = saturate((x - a) / (b - a)); return t * t * (3 - 2 * t); }
            float3 Spin(float3 v, float3 axis, float angle)
            {
                float c = cos(angle), s = sin(angle);
                return v * c + cross(axis, v) * s + axis * dot(axis, v) * (1 - c);
            }

            V vert(A a)
            {
                V o;
                float3 rest = a.positionOS.xyz, p = rest, n = a.normalOS;
                float tau = _State.z;
                if (tau > 0)
                {
                    int id = (int)(a.shard.x + .5);
                    float4 c = _ShardC[id];
                    if (c.w > .5)
                        p = c.xyz + (rest - c.xyz) * (1 - Ease(.7, 1.7, tau));
                    else
                    {
                        float3 w = _ShardW[id].xyz * tau;
                        float angle = length(w);
                        float3 axis = angle > 1e-5 ? w / angle : float3(1, 0, 0);
                        float3 centre = c.xyz + _ShardV[id].xyz * tau + float3(0, -4.9, 0) * tau * tau;
                        centre.y = max(centre.y, .01);
                        p = centre + Spin(rest - c.xyz, axis, angle) * (1 - Ease(.35, 1.05, tau));
                        n = Spin(n, axis, angle);
                    }
                }
                o.positionWS = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(n);
                o.rest = rest;
                return o;
            }

            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                if (!front)
                    return half4(half3(.12, .40, 1) * _State.x, 1);                                  // the inside, lit by the fire
                // cracks along the shard borders, spreading from the first crack
                float d1 = 1e5, d2 = 1e5;
                for (int k = 0; k < SHARDS; k++)
                {
                    if (k >= (int)_SeedCount)
                        break;
                    float d = distance(i.rest, _Seeds[k].xyz);
                    if (d < d1) { d2 = d1; d1 = d; }
                    else if (d < d2) d2 = d;
                }
                // around the shell: whole tiles per turn, the seam at the back (+z), away from the camera
                float around = atan2(-i.rest.x, -i.rest.z) * .1591549;
                // the shell gives unevenly: some borders open wide, some barely, some hold
                half give = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(around * 3, i.rest.y * 3.2) + .37).r * .75
                          + SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(around * 16, i.rest.y * 17) + .71).r * .25;
                float fromOrigin = distance(i.rest, _Origin.xyz);
                float width = _Crack.x * 1.6 * max(saturate((give - .47) * 2.6), 1 - smoothstep(.04, .10, fromOrigin));   // the first crack always opens
                float edge = d2 - d1, aa = fwidth(edge) + 1e-5;
                float crack = (1 - smoothstep(width * .45 - aa, width + aa, edge)) * Ease(_Crack.y, _Crack.y - .03, fromOrigin);
                crack *= step(1e-5, width);
                // faint veins under the lacquer
                float2 cuv = float2(around * 16, i.rest.y * 15);
                half vn = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, cuv).r;
                half vaa = fwidth(vn) + 1e-4;
                half vein = 1 - smoothstep(0, .012 + vaa, abs(vn - .5));

                half3 n = normalize(i.normalWS);
                half3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half nv = saturate(dot(n, v));
                half3 albedo = half3(.006, .011, .035);
                Light main = GetMainLight();
                half3 h = normalize(main.direction + v);
                // the demo's key is a cool white spot on a clear coat: a small white highlight whatever the colour of the studio key
                half3 key = dot(main.color, half3(.2126, .7152, .0722)) * half3(.95, .97, 1);
                half3 col = albedo * key * saturate(dot(n, main.direction)) + key * (pow(saturate(dot(n, h)), 220) * 1.4 + pow(saturate(dot(n, h)), 40) * .05);
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS);
                    half3 hl = normalize(l.direction + v);
                    col += l.color * l.distanceAttenuation * (albedo * saturate(dot(n, l.direction)) + pow(saturate(dot(n, hl)), 80) * .8);
                LIGHT_LOOP_END
                #endif
                half fresnel = .04 + .96 * pow(1 - nv, 5);
                half3 env = GlossyEnvironmentReflection(reflect(-v, n), .12h, 1);
                col += dot(env, half3(.2126, .7152, .0722)) * half3(.85, .92, 1) * fresnel * .8;
                col += half3(.15, .50, 1) * (vein * _Crack.w + crack * _Crack.z + pow(1 - nv, 3) * .25);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
