Shader "Hidden/DepthImageEffectShader"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        // No culling or depth
        Cull Off ZWrite Off ZTest Always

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
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            sampler2D _CameraDepthTexture; // Unity automatically provides this if requested

            fixed4 frag (v2f i) : SV_Target
            {   
                // Laurens Depth Camera Image Renderer
                // Make sure ProjectSettings>Player>OtherSettings>Rendering>ColorSpace>"Gamma" is selected. 
                // In Linear Colorspace depth RGB values are not linearly scaled!
                float rawdepth = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uv);
                float depth = LinearEyeDepth(rawdepth); // Make depth linear to the view frustum

                // Normalize depth by near and far clipping plane
                float near_clipping_plane = _ProjectionParams.y;
                float far_clipping_plane = _ProjectionParams.z;
                float normalized_depth = (depth - near_clipping_plane) / (far_clipping_plane - near_clipping_plane);

                // Invert depth value to make near white and far black.
                normalized_depth = 1-normalized_depth;
                // Make sure it doesnt exceed rgb value range
                normalized_depth = saturate(normalized_depth);
                
                // Output image as grayscale
                return float4(normalized_depth, normalized_depth, normalized_depth, 1.0);
            }
            ENDCG
        }
    }
}
