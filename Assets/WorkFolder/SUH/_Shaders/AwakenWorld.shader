Shader "SUH/Awaken/World"
{
    Properties
    {
        _Fx ("Effect", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off
        Blend One OneMinusSrcAlpha, Zero One

        Pass
        {
            Tags { "LightMode"="Universal2D" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Fx;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 t = frac(p);
                t = t * t * (3.0 - 2.0 * t);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), t.x),
                    lerp(Hash(cell + float2(0, 1)), Hash(cell + 1.0), t.x), t.y);
            }

            float4 Spirit(float2 p)
            {
                float radius = length(p);
                float clock = _Fx.z;
                float angle = clock * 2.6 + radius * 7.7;
                float sn, cs;
                sincos(angle, sn, cs);
                float2 twist = mul(float2x2(cs, -sn, sn, cs), p);
                float turbulence = Noise(twist * 9.0 + clock * 0.8)
                    + 0.45 * Noise(twist * 19.0 - clock * 1.5);
                float edge = radius + (turbulence - 0.72) * 0.085;
                float alpha = (1.0 - smoothstep(0.40, 0.47, edge)) * _Fx.y;
                float polar = atan2(p.y, p.x + 0.00001);
                float swirl = pow(0.5 + 0.5 * sin(polar * 3.0 + radius * 31.0 + turbulence * 4.2 - clock * 8.0), 3.0);
                float rim = exp2(-150.0 * abs(edge - 0.43));
                float halo = exp2(-8.0 * radius * radius) * (1.0 - smoothstep(0.67, 1.0, radius));
                float heart = exp2(-32.0 * dot(p, p));
                float flicker = 0.88 + 0.07 * sin(clock * 24.0) + 0.11 * Noise(float2(clock * 16.0, 7.0));
                float3 core = lerp(float3(0.014, 0.13, 0.58), float3(0.19, 1.7, 3.5),
                    saturate(swirl * turbulence * 0.77 + heart * 0.94));
                float3 glow = float3(0.07, 1.08, 2.7) * rim * 1.9 + float3(0.02, 0.28, 0.96) * halo * 0.75;
                return float4((core * alpha + glow * _Fx.y) * flicker, alpha);
            }

            float4 Beam(float2 uv)
            {
                float across = uv.y * 2.0 - 1.0;
                float scroll = uv.x * 19.0 - _Fx.z * 12.0;
                float noise = Noise(float2(scroll, uv.y * 4.0));
                float thread = exp2(-42.0 * abs(across + (noise - 0.5) * 0.38));
                float halo = exp2(-5.5 * across * across) * (1.0 - smoothstep(0.75, 1.0, abs(across)));
                float ends = smoothstep(0.0, 0.08, uv.x) * (1.0 - smoothstep(0.90, 1.0, uv.x));
                float3 rgb = float3(0.48, 2.5, 4.0) * thread + float3(0.03, 0.38, 1.75) * halo * (0.3 + noise);
                return float4(rgb * (_Fx.y * ends), 0.0);
            }

            float4 Aura(float2 p)
            {
                float r = length(p);
                float a = atan2(p.y, p.x + 0.00001);
                float breath = 0.55 + 0.04 * sin(_Fx.z * 11.0) + 0.035 * sin(a * 6.0 + _Fx.z * 5.0);
                float rim = exp2(-29.0 * abs(r - breath)) * _Fx.y;
                float halo = exp2(-5.0 * r) * (1.0 - smoothstep(0.62, 1.0, r));
                float shafts = pow(saturate(sin(a * 9.0 + sin(a * 3.0) * 2.2 + _Fx.z * 1.3)), 26.0);
                shafts += 0.54 * pow(saturate(sin(a * 13.0 - _Fx.z * 2.5)), 17.0);
                float rays = shafts * exp2(-2.6 * r) * (1.0 - smoothstep(0.5, 1.0, r)) * _Fx.w * 3.5;
                return float4(float3(0.035, 0.5, 2.0) * (rim + halo) + float3(0.3, 1.9, 3.0) * rays, 0.0);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                if (_Fx.x < 0.5)
                    return Spirit(p);
                if (_Fx.x < 1.5)
                    return Beam(input.uv);
                return Aura(p);
            }
            ENDHLSL
        }
    }
}
