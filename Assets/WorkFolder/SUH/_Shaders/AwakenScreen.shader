Shader "SUH/Awaken/Screen"
{
    Properties
    {
        _FocusView ("Focus and View", Vector) = (0.5, 0.5, 1, 10)
        _Pulse ("Pulse", Vector) = (0, 0, -1, 0)
        _Exile ("Exile", Vector) = (0, 0, 0, 0)
        _CoverTint ("Cover", Color) = (0.086, 0.58, 0.933, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _FocusView, _Pulse, _Exile, _CoverTint;
            CBUFFER_END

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

            float WakeRadius(float age, float speed, float life)
            {
                float travel = saturate(age / life);
                return 0.12 + speed * (1.0 - (1.0 - travel) * (1.0 - travel));
            }

            float3 WakeLight(float r, float age, float noise, float warped)
            {
                float flashAge = saturate(age / 0.16);
                float flashRadius = lerp(0.7, 7.8, 1.0 - pow(1.0 - flashAge, 3.0));
                float core = exp2(-5.8 * r * r / (flashRadius * flashRadius));
                float fringe = exp2(-3.2 * r / flashRadius) * 0.44;
                float flash = (core + fringe) * pow(1.0 - flashAge, 1.7) * 4.1;
                float3 flare = lerp(float3(1.0, 1.0, 1.0), float3(0.07, 1.28, 1.76),
                    saturate(flashAge * 2.0 + r / flashRadius * 0.62)) * flash;

                float thin = exp2(-31.0 * abs(r - WakeRadius(age, 7.6, 0.44)));
                float spark = thin * (1.0 - smoothstep(0.13, 0.38, age));
                float delayed = max(0.0, age - 0.085);
                float soft = exp2(-4.1 * abs(r - WakeRadius(delayed, 8.2, 0.43)));
                float echo = soft * smoothstep(0.085, 0.14, age) * (1.0 - smoothstep(0.17, 0.52, age));
                float crackle = exp2(-17.0 * abs(warped)) * (0.22 + noise) * (1.0 - smoothstep(0.1, 0.42, age));
                return flare + float3(0.2, 1.5, 2.15) * crackle
                    + float3(0.44, 2.1, 2.8) * spark + float3(0.04, 0.50, 1.22) * echo;
            }

            float3 InwardLight(float r, float angle, float charge)
            {
                float rays = pow(saturate(sin(angle * 17.0 + sin(angle * 7.0) * 2.0)), 32.0);
                float thin = pow(saturate(sin(angle * 29.0 + 1.5)), 23.0);
                float march = pow(saturate(sin(r * 13.0 + _Pulse.x * 39.0 + sin(angle * 5.0) * 7.0)), 4.0);
                float taper = smoothstep(0.37, 0.73, r) * exp2(-0.34 * r);
                return float3(0.16, 1.0, 2.25) * (rays + 0.4 * thin) * march * taper * charge * 1.8;
            }

            float3 ExileColor(float3 scene, float r, float2 dir, float angle)
            {
                float clock = _Pulse.x;
                float radius = _Exile.x;
                float finish = smoothstep(0.91, 1.0, _Exile.y);
                float noise = Noise(dir * 9.0 + clock * 2.0) + 0.43 * Noise(dir * 23.0 - clock * 3.2);
                float wobble = (noise - 0.70) * min(radius * 0.45, 0.47);
                float edge = r - radius + wobble;
                float aa = max(fwidth(edge), 0.013);
                float fill = 1.0 - smoothstep(-aa, aa, edge);
                float rim = exp2(-24.0 * abs(edge)) + 0.22 * exp2(-6.0 * abs(edge));
                float depth = saturate(r / max(0.1, radius));
                float turn = angle * 4.0 - depth * 27.0 + clock * 4.8;
                float spiral = 0.5 + 0.5 * sin(turn + 2.5 * Noise(dir * 5.0 + depth * 4.0 + clock));
                float3 water = _CoverTint.rgb * lerp(float3(0.24, 0.32, 0.59), float3(0.85, 1.19, 1.12), depth);
                water += float3(0.014, 0.22, 0.58) * pow(spiral, 3.0) * smoothstep(0.01, 0.2, depth);
                float3 disk = lerp(water, _CoverTint.rgb, finish);
                return lerp(scene, disk, fill) + float3(0.2, 1.8, 3.1) * rim * (1.0 - finish);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float2 scale = float2(_FocusView.z, 1.0) * _FocusView.w;
                float2 p = (uv - _FocusView.xy) * scale;
                float r = max(length(p), 0.0001);
                float2 dir = p / r;
                float age = _Pulse.z;
                float noise = 0.0;
                float warped = 0.0;
                float2 offset = 0.0;
                bool wake = age >= 0.0 && age < 0.52;

                if (wake)
                {
                    noise = Noise(dir * 15.0 + _Pulse.x * 4.0) + 0.35 * Noise(dir * 42.0 - _Pulse.x * 7.0);
                    warped = r - WakeRadius(age, 8.9, 0.43) + (noise - 0.67) * 0.49;
                    float bend = exp2(-7.0 * abs(warped)) * sin(warped * 12.0 + noise * 3.5);
                    offset = dir / scale * (bend * 0.51 * (1.0 - smoothstep(0.12, 0.44, age)));
                }

                float4 scene = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, saturate(uv + offset));
                float blackout = smoothstep(0.32, lerp(7.0, 1.36, _Pulse.w), r) * _Pulse.y;
                float3 rgb = scene.rgb * (1.0 - blackout);
                if (wake)
                    rgb += WakeLight(r, age, noise, warped);

                if (_Pulse.w > 0.0 || _Exile.y > 0.0)
                {
                    float angle = atan2(dir.y, dir.x + 0.00001);
                    if (_Pulse.w > 0.0)
                        rgb += InwardLight(r, angle, _Pulse.w);
                    if (_Exile.y > 0.0)
                        rgb = ExileColor(rgb, r, dir, angle);
                }
                return float4(rgb, scene.a);
            }
            ENDHLSL
        }
    }
}
