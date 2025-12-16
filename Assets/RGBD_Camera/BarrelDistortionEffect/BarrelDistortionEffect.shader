Shader "Custom/BarrelDistortionEffect"
{
    Properties
    {
        _MainTex ("Base (RGB)", 2D) = "white" {}
        _K1 ("Distortion K1", Float) = -0.2
        _K2 ("Distortion K2", Float) = 0.0
        _K3 ("Distortion K3", Float) = 0.0
        _K4 ("Distortion K4", Float) = 0.0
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
            float _K1, _K2, _K3, _K4;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Normalize coords to range [-1, 1]
                float2 uv = i.uv * 2.0 - 1.0;
                
                // Radial distance
                float r2 = dot(uv, uv);
                float distortionFactor = 1.0 + _K1 * r2 + _K2 * r2 * r2 + _K3 * r2 * r2 * r2 + _K4 * r2 * r2 * r2 * r2;
                
                float2 distortedUV = uv / distortionFactor;
                
                // Back to [0,1]
                distortedUV = (distortedUV + 1.0) * 0.5;

                // If outside bounds, sample black
                if (distortedUV.x < 0.0 || distortedUV.x > 1.0 || distortedUV.y < 0.0 || distortedUV.y > 1.0)
                    return fixed4(0,0,0,0);

                return tex2D(_MainTex, distortedUV);
            }
            ENDCG
        }
    }
}
