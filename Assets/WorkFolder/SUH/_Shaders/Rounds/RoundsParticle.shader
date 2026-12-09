// 라운즈 풍 GPU 파티클: 쿼드 메쉬 한 장에 위치, 크기, 회전, 소멸을 모두 셰이더가 계산한다.
// _Spawn[i] = (x, y, 생성 시각, 배율). 시각이 -1e6 이면 죽은 입자다. _Loop 가 켜지면 배열 없이 영구 순환한다.
// 모양은 SDF 로 그려서 가장자리가 또렷하고, HDR 색(_Glow)을 내보내 Bloom 이 번지게 한다.
Shader "SUH/Rounds/Particle"
{
    Properties
    {
        [HDR] _ColorA ("Color A", Color) = (1, 1, 1, 1)
        [HDR] _ColorB ("Color B", Color) = (1, 1, 1, 1)
        [HDR] _ColorC ("Color C", Color) = (1, 1, 1, 1)
        _Glow ("Glow", Float) = 1.5
        _Hot ("White Hot", Range(0, 1)) = 0
        _Life ("Life", Float) = 1
        _Size ("Size Min Max", Vector) = (0.1, 0.3, 0, 0)
        _Scale ("Scale Start End", Vector) = (1, 0, 0, 0)
        _Speed ("Speed Min Max", Vector) = (0, 0, 0, 0)
        _Dir ("Dir Arc", Vector) = (0, 360, 0, 0)
        _Drift ("Drift", Vector) = (0, 0, 0, 0)
        _Gravity ("Gravity", Vector) = (0, 0, 0, 0)
        _Drag ("Drag", Float) = 0
        _Spread ("Start Radius", Float) = 0
        _Spin ("Spin Deg Per Sec", Float) = 0
        _Rot ("Fixed Rot Deg", Float) = -1
        _Aspect ("Aspect", Float) = 1
        _Align ("Align Velocity", Float) = 0
        _Shape ("Shape 0 Circle 1 Box 2 Tri 3 Spark 4 Mix 5 Ring", Float) = 0
        _Thick ("Ring Thick", Float) = 0.12
        _Fade ("Fade Power", Float) = 1
        _Alpha ("Alpha", Float) = 1
        _Flicker ("Flicker", Range(0, 1)) = 0
        _Loop ("Loop", Float) = 0
        _LoopLife ("Loop Life", Vector) = (4, 8, 0, 0)
        _Area ("Loop Area", Vector) = (8, 4, 0, 0)
        _Edge ("Edge Softness", Float) = 0.1
        [HideInInspector] _Src ("Src", Float) = 5
        [HideInInspector] _Dst ("Dst", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off ZWrite Off Lighting Off
        Blend [_Src] [_Dst]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            #define MAX_PARTICLES 256

            struct appdata
            {
                float2 corner : TEXCOORD0;
                float2 index : TEXCOORD1;
            };
            struct v2f
            {
                float4 clipPos : SV_POSITION;
                float2 corner : TEXCOORD0;
                float4 data : TEXCOORD1;
            };

            float _RoundsClock;
            float4 _Spawn[MAX_PARTICLES];
            float4 _ColorA, _ColorB, _ColorC;
            float4 _Size, _Scale, _Speed, _Dir, _Drift, _Gravity, _LoopLife, _Area;
            float _Glow, _Hot, _Life, _Drag, _Spread, _Spin, _Rot, _Aspect, _Align, _Shape, _Thick;
            float _Fade, _Alpha, _Flicker, _Loop, _Edge;

            float4 rnd (float n)
            {
                float4 p = frac(n * float4(0.1031, 0.1030, 0.0973, 0.1099));
                p += dot(p, p.wzxy + 33.33);
                return frac((p.xxyz + p.yzzw) * p.zywx);
            }

            v2f vert (appdata input)
            {
                v2f output;
                float id = input.index.x;
                float4 spawn = _Spawn[(int)id];
                float scale = max(spawn.w, 0.0001);
                float age, t;
                float2 pos, vel;
                float4 r;

                if (_Loop > 0.5)
                {
                    float4 seed = rnd(id * 3.17 + 1.0);
                    float life = lerp(_LoopLife.x, _LoopLife.y, seed.y);
                    float cycle = _RoundsClock / life + seed.z;
                    t = frac(cycle);
                    age = t * life;
                    r = rnd(id * 3.17 + floor(cycle) * 19.3 + 7.0);
                    vel = (r.zw * 2.0 - 1.0) * _Drift.xy;
                    pos = (r.xy * 2.0 - 1.0) * _Area.xy + vel * age;
                    scale = 1.0;
                }
                else
                {
                    age = _RoundsClock - spawn.z;
                    t = age / max(_Life, 0.0001);
                    r = rnd(id + frac(spawn.z * 0.7137) * 397.0);
                    float angle = radians(_Dir.x + (r.x - 0.5) * _Dir.y);
                    float2 dir = float2(cos(angle), sin(angle));
                    float2 launch = dir * lerp(_Speed.x, _Speed.y, r.y) * scale + _Drift.xy * scale;
                    float travel = _Drag > 0.001 ? (1.0 - exp(-_Drag * age)) / _Drag : age;
                    pos = spawn.xy + dir * (r.z * _Spread * scale) + launch * travel + 0.5 * _Gravity.xy * scale * age * age;
                    vel = launch * exp(-_Drag * age) + _Gravity.xy * scale * age;
                }

                float size = lerp(_Size.x, _Size.y, r.w) * scale * max(lerp(_Scale.x, _Scale.y, t), 0.0);
                float rot = r.z * 6.2832 + _Spin * age * (r.x - 0.5) * 0.0349;
                if (_Rot >= 0.0)
                    rot = radians(_Rot);
                if (_Align > 0.5 && dot(vel, vel) > 1e-6)
                    rot = atan2(vel.y, vel.x);

                float2 local = float2(input.corner.x * _Aspect, input.corner.y) * size;
                float sn = sin(rot);
                float cs = cos(rot);
                float2 world = pos + float2(local.x * cs - local.y * sn, local.x * sn + local.y * cs);

                bool alive = t >= 0.0 && t < 1.0;
                output.clipPos = alive ? UnityWorldToClipPos(float3(world, 0.0)) : float4(2.0, 2.0, 2.0, 1.0);
                output.corner = input.corner;
                output.data = float4(t, frac(r.x * 13.7 + r.z * 5.3), age, 0.0);
                return output;
            }

            float shapeDistance (float shape, float2 c, float t)
            {
                if (shape < 0.5)
                    return length(c) - 1.0;
                if (shape < 1.5)
                    return max(abs(c.x), abs(c.y)) - 1.0;
                if (shape < 2.5)
                {
                    float2 p = float2(abs(c.x), c.y);
                    return max(-p.y - 0.5, p.x * 0.866 + p.y * 0.5 - 0.5) * 2.0;
                }
                if (shape < 3.5)
                    return abs(c.y) - (1.0 - abs(c.x)) * 0.9;

                float thick = _Thick * (1.0 - t * 0.8);
                return abs(length(c) - (1.0 - thick)) - thick;
            }

            float4 frag (v2f input) : SV_Target
            {
                float t = input.data.x;
                float pick = input.data.y;
                float shape = _Shape;
                if (shape > 3.5 && shape < 4.5)
                    shape = floor(pick * 3.0);

                float dist = shapeDistance(shape, input.corner, t);
                float body = smoothstep(0.0, -_Edge, dist);
                float fade = _Loop > 0.5 ? sin(3.14159 * t) : pow(saturate(1.0 - t), _Fade) * smoothstep(0.0, 0.04, t);
                float flick = lerp(1.0, 0.55 + 0.45 * sin(t * 40.0 + pick * 6.2832), _Flicker);
                float alpha = body * fade * flick * _Alpha;

                float3 color = pick < 0.34 ? _ColorA.rgb : (pick < 0.67 ? _ColorB.rgb : _ColorC.rgb);
                color = lerp(color, float3(1.0, 1.0, 1.0), _Hot * saturate(1.0 - t * 2.5));
                return float4(color * _Glow, alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
