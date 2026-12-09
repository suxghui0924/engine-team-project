Shader "SUH/Boot/Tile Field"
{
    Properties
    {
        [PerRendererData] _MainTex ("Tile", 2D) = "white" {}
        _DarkColor ("Shadow", Color) = (0.025, 0.033, 0.055, 1)
        _MetalColor ("Lit metal", Color) = (0.29, 0.35, 0.39, 1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            struct Vertex
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 screen : TEXCOORD1;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex;
            fixed4 _DarkColor;
            fixed4 _MetalColor;

            Varyings Vert(Vertex input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                output.screen = ComputeScreenPos(output.position);
                output.color = input.color;
                return output;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                float2 screen = input.screen.xy / input.screen.w;
                float2 tiles = input.uv;
                tiles.x += (screen.y - 0.5) * 0.85;
                tiles.x += fmod(floor(tiles.y), 2.0) * 0.5;

                float2 cell = floor(tiles);
                float2 tileUV = frac(tiles);
                float shade = frac(dot(cell, float2(0.618, 0.382)));
                float tone = tex2D(_MainTex, tileUV).r;
                float2 edge = min(tileUV, 1.0 - tileUV);
                float seam = smoothstep(0.012, 0.035, min(edge.x, edge.y));
                float band = abs(screen.y - 0.76 + screen.x * 0.54);
                float light = 1.0 - smoothstep(0.0, 0.62, band);
                float tint = saturate((tone * 2.8 + shade * 0.37) * light * seam);
                fixed3 metal = lerp(_DarkColor.rgb, _MetalColor.rgb, tint);
                return fixed4(metal * input.color.rgb, input.color.a);
            }
            ENDCG
        }
    }
}
