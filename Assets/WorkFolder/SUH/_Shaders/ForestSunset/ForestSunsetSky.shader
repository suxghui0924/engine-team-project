// 숲 노을 하늘: 세로 3색 그라데이션 + 태양 원반 + 방사형 글로우. 하늘은 이미지 없이 셰이더로만 만든다.
// 카메라 자식으로 둔 스프라이트(화면을 덮는 크기)에 쓴다. 디더링으로 밴딩을 막는다.
Shader "SUH/ForestSunset/Sky"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _TopColor ("Top", Color) = (0.478, 0.290, 0.243, 1)
        _MidColor ("Middle", Color) = (0.690, 0.404, 0.259, 1)
        _HorizonColor ("Horizon Glow", Color) = (0.847, 0.541, 0.333, 1)
        _MidPos ("Middle Position", Range(0.05, 0.95)) = 0.55
        _SunColor ("Sun", Color) = (0.996, 0.871, 0.561, 1)
        _SunPos ("Sun Position (UV)", Vector) = (0.63, 0.53, 0, 0)
        _SunRadius ("Sun Radius", Range(0, 0.3)) = 0.064
        _GlowRadius ("Glow Radius", Range(0, 1.5)) = 0.42
        _GlowStrength ("Glow Strength", Range(0, 1)) = 0.55
        _Aspect ("Aspect", Float) = 1.7778
        _Dither ("Dither", Range(0, 4)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Opaque" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off Lighting Off
        Blend One Zero

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };
            struct v2f
            {
                float4 clipPos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                float4 screenPos : TEXCOORD1;
            };

            fixed4 _TopColor, _MidColor, _HorizonColor, _SunColor;
            float _MidPos, _SunRadius, _GlowRadius, _GlowStrength, _Aspect, _Dither;
            float4 _SunPos;

            v2f vert (appdata input)
            {
                v2f output;
                output.clipPos = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                output.color = input.color;
                output.screenPos = ComputeScreenPos(output.clipPos);
                return output;
            }

            float hash12(float2 pixel)
            {
                float3 hashPos = frac(float3(pixel.xyx) * 0.1031);
                hashPos += dot(hashPos, hashPos.yzx + 33.33);
                return frac((hashPos.x + hashPos.y) * hashPos.z);
            }

            fixed4 frag (v2f input) : SV_Target
            {
                float gradientPos = 1.0 - input.uv.y;
                float3 skyColor = gradientPos < _MidPos
                    ? lerp(_TopColor.rgb, _MidColor.rgb, gradientPos / _MidPos)
                    : lerp(_MidColor.rgb, _HorizonColor.rgb, (gradientPos - _MidPos) / (1.0 - _MidPos));
                float sunDist = length((input.uv - _SunPos.xy) * float2(_Aspect, 1.0));
                float glow = pow(saturate(1.0 - sunDist / max(_GlowRadius, 1e-4)), 2.2) * _GlowStrength;
                skyColor = lerp(skyColor, _SunColor.rgb, glow);
                float edgeWidth = fwidth(sunDist) * 1.5 + 1e-5;
                skyColor = lerp(skyColor, _SunColor.rgb, saturate((_SunRadius - sunDist) / edgeWidth + 0.5));
                float2 screenPixel = (input.screenPos.xy / max(input.screenPos.w, 1e-5)) * _ScreenParams.xy;
                skyColor += (hash12(screenPixel) - 0.5) * (_Dither / 255.0);
                return fixed4(skyColor * input.color.rgb, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
