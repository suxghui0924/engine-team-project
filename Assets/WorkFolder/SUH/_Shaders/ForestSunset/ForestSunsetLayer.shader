// 숲 노을 배경 레이어: 스프라이트 색을 하늘 쪽으로 섞고(대기원근), 월드 높이 기준으로 아래쪽을 안개색으로 흐린다.
// 그림은 그대로 두고 _Tint, _Fog 값만으로 레이어 거리감과 스테이지 색을 바꾼다. 타일과 전경에는 쓰지 않는다.
Shader "SUH/ForestSunset/Layer"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _TintColor ("Haze Color", Color) = (0.776, 0.478, 0.302, 1)
        _Tint ("Haze Amount", Range(0, 1)) = 0.3
        _FogColor ("Fog Color", Color) = (0.847, 0.541, 0.333, 1)
        _Fog ("Fog Amount", Range(0, 1)) = 0.35
        _FogTop ("Fog Start Y", Float) = 2
        _FogBottom ("Fog Full Y", Float) = -4
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off Lighting Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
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
                float worldY : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _TintColor, _FogColor;
            float _Tint, _Fog, _FogTop, _FogBottom;

            v2f vert (appdata input)
            {
                v2f output;
                output.clipPos = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                output.color = input.color;
                output.worldY = mul(unity_ObjectToWorld, input.vertex).y;
                return output;
            }

            fixed4 frag (v2f input) : SV_Target
            {
                fixed4 layerColor = tex2D(_MainTex, input.uv) * input.color;
                layerColor.rgb = lerp(layerColor.rgb, _TintColor.rgb, _Tint);
                float fogAmount = saturate((_FogTop - input.worldY) / max(_FogTop - _FogBottom, 1e-4)) * _Fog;
                layerColor.rgb = lerp(layerColor.rgb, _FogColor.rgb, fogAmount);
                return layerColor;
            }
            ENDCG
        }
    }
    Fallback Off
}
