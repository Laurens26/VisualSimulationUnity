Shader "Custom/ChessboardShader"
{
    Properties
    {
        _Density ("Density", Range(2,50)) = 10
    }
    SubShader
    {
        Pass
        {
            ZTest Always Cull Off ZWrite Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Squares;

            // v2f vert (appdata v)
            // {
            //     v2f o;
            //     o.vertex = UnityObjectToClipPos(v.vertex);
            //     o.uv = v.uv;
            //     return o;
            // }

            // fixed4 frag(v2f i) : SV_Target
            // {
            //     // Scale UVs by the number of squares
            //     float2 uvScaled = i.uv * _Squares;

            //     // Create checker pattern
            //     float checker = fmod(floor(uvScaled.x) + floor(uvScaled.y), 2);

            //     // Convert 0/1 to black/white
            //     return fixed4(checker, checker, checker, 1.0);
            // }


            float _Density;

            v2f vert (float4 pos : POSITION, float2 uv : TEXCOORD0)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(pos);
                o.uv = uv * _Density;
                return o;
            }
            
            fixed4 frag (v2f i) : SV_Target
            {
                float2 c = i.uv;
                c = floor(c) / 2;
                float checker = frac(c.x + c.y) * 2;
                return checker;
            }
            ENDCG
        }
    }
}
