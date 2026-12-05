Shader "SUH/Awaken/Particles"
{
    Properties
    {
        _Mode ("Mode", Float) = 0
        _Motion ("Motion", Vector) = (0, 0, 0, 0)
        _Spirit ("Spirit", Vector) = (0, 0, 0, 0)
        _Focus ("Focus", Vector) = (0, 0, 0, 0)
        _FlowFrame ("Frame", Vector) = (1, 1, 0, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off
        Blend One One, Zero One

        Pass
        {
            Tags { "LightMode"="Universal2D" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Motion, _Spirit, _Focus, _FlowFrame;
                float _Mode;
            CBUFFER_END

            float4 _Spawn[256];
            float _RoundsClock;

            struct Attributes
            {
                float2 corner : TEXCOORD0;
                float2 index : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 corner : TEXCOORD0;
                float2 light : TEXCOORD1;
            };

            float4 Random(float id)
            {
                float4 p = frac(id * float4(0.1031, 0.1030, 0.0973, 0.1099));
                p += dot(p, p.wzxy + 33.33);
                return frac((p.xxyz + p.yzzw) * p.zywx);
            }

            float2 Direction(float angle)
            {
                float sn, cs;
                sincos(angle, sn, cs);
                return float2(cs, sn);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                output.positionCS = float4(2.0, 2.0, 2.0, 1.0);
                float id = input.index.x;
                float4 rng = Random(id + 0.83);
                float clock = _Motion.x;
                float2 pos, dir;
                float width, reach, light;

                if (_Mode < 0.5)
                {
                    if (_Motion.y <= 0.0)
                        return output;

                    float angle = rng.x * TWO_PI + clock * lerp(1.9, 4.3, rng.z);
                    float2 orbit = Direction(angle);
                    float radius = lerp(0.55, 0.95, rng.y) * _Motion.z;
                    pos = _Spirit.xy + orbit * float2(1.0, 0.78) * radius;
                    dir = normalize(float2(-orbit.y, 0.78 * orbit.x));
                    width = lerp(0.009, 0.027, rng.z) * _Motion.z;
                    reach = width * lerp(2.4, 5.5, rng.w);
                    light = _Motion.y * (0.6 + 0.4 * sin(clock * 12.0 + rng.z * TWO_PI));
                }
                else if (_Mode < 1.5)
                {
                    float pull = _Motion.y;
                    if (pull <= 0.0)
                        return output;

                    bool edge = id >= 108.0;
                    float peak = _Motion.z;
                    float gate = saturate((pull - rng.w * 0.92) * 8.0);
                    float cycle = frac(clock * lerp(1.2, 2.3, rng.x) * (1.0 + peak * 0.72) + rng.z);
                    float2 path = _Focus.xy - _Spirit.xy;
                    if (edge)
                    {
                        float2 end = Direction(rng.x * TWO_PI);
                        float2 frame = max(_FlowFrame.xy, 0.001);
                        float distanceToEdge = rcp(max(abs(end.x) / frame.x, abs(end.y) / frame.y));
                        float left = pow(saturate(1.0 - cycle), 1.45);
                        float2 side = float2(-end.y, end.x);
                        pos = _Focus.xy + end * (distanceToEdge * left * 1.03)
                            + side * (sin(cycle * 5.0 + rng.z * TWO_PI) * 0.55 * left);
                        dir = normalize(_Focus.xy - pos + float2(0.00001, 0.0));
                        gate *= smoothstep(0.15, 0.55, pull);
                    }
                    else
                    {
                        if (dot(path, path) < 0.003)
                            return output;

                        float2 side = normalize(float2(-path.y, path.x));
                        float angle = cycle * 16.0 - clock * 7.0 + rng.x * TWO_PI;
                        float spread = sin(PI * cycle) * lerp(0.15, 0.49, rng.y);
                        pos = lerp(_Spirit.xy, _Focus.xy, cycle) + side * (sin(angle) * spread);
                        dir = normalize(path + side * (cos(angle) * spread * 16.0));
                    }
                    width = lerp(0.012, 0.039, rng.y) * (0.7 + 0.5 * pull);
                    reach = width * (1.9 + pull * 3.8 + peak * 9.0);
                    light = gate * smoothstep(0.0, 0.11, cycle) * (1.0 - smoothstep(0.84, 1.0, cycle));
                }
                else
                {
                    float4 spawn = _Spawn[(int)id];
                    float age = _RoundsClock - spawn.z;
                    bool ember = _Mode > 2.5;
                    float life = ember ? lerp(0.82, 1.29, rng.z) : lerp(0.20, 0.58, rng.z);
                    if (age < 0.0 || age >= life)
                        return output;

                    float phase = age / life;
                    float2 launch = Direction(rng.x * TWO_PI) * (ember ? lerp(1.1, 6.5, rng.y) : lerp(13.0, 34.0, rng.y));
                    float drag = exp(-age * 7.0);
                    float2 lift = ember ? float2(sin(age * 5.0 + rng.w * TWO_PI) * age * 0.34, age * (0.75 + rng.y))
                        : float2(0.0, -age * age * 2.0);
                    pos = spawn.xy + launch * ((1.0 - drag) / 7.0) + lift;
                    dir = normalize(launch * drag + float2(0.00001, ember ? 1.0 : -4.0 * age));
                    width = lerp(0.017, 0.057, rng.w) * lerp(1.0, 0.5, phase);
                    reach = width * (ember ? lerp(1.1, 2.2, rng.x) : lerp(3.0, 18.0, drag));
                    light = pow(saturate(1.0 - phase), ember ? 1.35 : 1.9);
                    if (ember)
                        light *= 0.75 + 0.25 * sin(age * 21.0 + rng.w * TWO_PI);
                }

                float2 sideAxis = float2(-dir.y, dir.x);
                float2 corner = input.corner;
                float2 worldPos = pos + dir * corner.x * reach + sideAxis * corner.y * width;
                output.positionCS = TransformWorldToHClip(float3(worldPos, 0.0));
                output.corner = corner;
                output.light = float2(light, rng.w);
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.corner;
                float taper = saturate(1.0 - abs(p.x));
                float core = (1.0 - smoothstep(0.0, taper + 0.01, abs(p.y))) * taper;
                float glow = exp2(-5.0 * dot(p, p)) * (1.0 - smoothstep(0.78, 1.0, max(abs(p.x), abs(p.y))));
                float3 tint = lerp(float3(0.025, 0.36, 2.2), float3(0.20, 1.8, 3.3), input.light.y);
                float hot = _Mode > 1.5 && _Mode < 2.5 ? 1.1 : 0.25;
                return float4((tint * (0.62 * glow + core) + float3(0.8, 1.0, 1.0) * core * hot) * input.light.x, 0.0);
            }
            ENDHLSL
        }
    }
}
