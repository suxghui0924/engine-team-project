Shader "SUH/LevelShadow"
{
    Properties
    {
        _MainTex ("Shadow Mask", 2D) = "black" {}
        _BlurRadius ("Blur Radius", Float) = 4
        _ShadowTint ("Shadow Tint", Vector) = (0, 0, 0, 0.8)
        _LevelBounds ("Level Bounds", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off

        CGINCLUDE
        #include "UnityCG.cginc"

        sampler2D _MainTex;
        float4 _MainTex_TexelSize;
        float _BlurRadius;

        half4 Blur(float2 uv, float2 axis)
        {
            float2 step = axis * _MainTex_TexelSize.xy * (_BlurRadius * 0.25);
            float2 nearTap = step * 1.38461538;
            float2 farTap = step * 3.23076923;
            half strength = tex2D(_MainTex, uv).r * 0.22702703;
            strength += (tex2D(_MainTex, uv - nearTap).r + tex2D(_MainTex, uv + nearTap).r) * 0.31621622;
            strength += (tex2D(_MainTex, uv - farTap).r + tex2D(_MainTex, uv + farTap).r) * 0.07027027;
            return half4(strength, 0, 0, 1);
        }
        ENDCG

        Pass
        {
            Name "Mask"
            Tags { "LightMode"="LevelShadowMask" }
            ZTest Always
            Blend One One
            BlendOp Max
            ColorMask R

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            float4x4 _ShadowProjection;

            struct Attributes
            {
                float4 vertex : POSITION;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                half strength : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.position = mul(_ShadowProjection, input.vertex);
                output.strength = input.color.a;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                return half4(input.strength, 0, 0, 1);
            }
            ENDCG
        }

        Pass
        {
            Name "Blur Horizontal"
            Tags { "LightMode"="LevelShadowHorizontal" }
            ZTest Always

            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            half4 frag(v2f_img input) : SV_Target
            {
                return Blur(input.uv, float2(1, 0));
            }
            ENDCG
        }

        Pass
        {
            Name "Blur Vertical"
            Tags { "LightMode"="LevelShadowVertical" }
            ZTest Always

            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            half4 frag(v2f_img input) : SV_Target
            {
                return Blur(input.uv, float2(0, 1));
            }
            ENDCG
        }

        Pass
        {
            Name "Composite"
            Tags { "LightMode"="Universal2D" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            float4 _ShadowTint;
            float4 _LevelBounds;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD1;
            };

            Varyings vert(appdata_img input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord;
                output.world = mul(unity_ObjectToWorld, input.vertex).xy;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                clip(float4(input.world - _LevelBounds.xy, _LevelBounds.zw - input.world));
                half strength = tex2D(_MainTex, input.uv).r;
                return half4(_ShadowTint.rgb, strength * _ShadowTint.a);
            }
            ENDCG
        }
    }
}
