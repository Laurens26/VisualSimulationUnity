Shader "KannalaBrandt_KB8_EquidistantProjection"
{
    Properties
    {
        _MainTex ("Base (RGB)", 2D) = "white" {}
        _K1 ("Distortion K1", Float) = -0.02
        _K2 ("Distortion K2", Float) = 0.0
        _K3 ("Distortion K3", Float) = 0.0
        _K4 ("Distortion K4", Float) = 0.0
        _Fx ("Focal Length X", Float) = 0.4491021050110129 // [0, 1] e.g. 0.4491021050110129 = 862.2760416211447px / 1920px
        _Fy ("Focal Length Y", Float) = 0.4491021050110129 // [0, 1] e.g. Eigentlich 0.7988040746893008 = 862.7084006644449px /1080px aber scheint falsch zu sein
                                                                        // ich habe gelesen bei bildsensoren mit quadratischen pixeln ist fx und fy gleich (ist bei uns auch so)
                                                                        // --> also am besten für _Fy den gleichen Wert 0.4491021050110129 verwenden
        _Cx ("Principal Point X", Float) = 0.5 // [0, 1]
        _Cy ("Principal Point Y", Float) = 0.5 // [0, 1]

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
            float _Fx, _Fy, _Cx, _Cy;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {   
                
                // NOTE: UNITY UVs already correspond linearly to the first projection’s r = f₁·tan(θ) mapping

                // --- 1. Undo P1 projection ---
                // Convert UV [0,1] → normalized camera coordinates (for P1)
                float2 uv = i.uv;

                // Projection P1: perspective projection of virtual unity camera 
                float _Fx1 = 1.0;
                float _Fy1 = 1.0;
                float x_cam = (uv.x - _Cx) / _Fx1;
                float y_cam = (uv.y - _Cy) / _Fy1;

                // Direction vector in camera space (assume z=1)
                float3 dir_cam = normalize(float3(x_cam, y_cam, 1.0));

                // // --- 2. Compute geometric quantities ---
                float2 xy = dir_cam.xy / dir_cam.z; // normalized direction
                float l = length(xy);               // radial distance in camera plane
                // float theta = atan(l);              // angle of incidence (Should invert the perspective projection from Unity P1, but doesnt)
                float theta = tan(l);            // angle of incidence (The opposit, but seem to work)

                // --- 3. Define projection model for P2 Projection ---
                // a) perspective projection
                float r_persp = tan(theta);

                // b) equidistant projection
                float theta_d = theta + _K1*pow(theta,3) + _K2*pow(theta,5) + _K3*pow(theta,7) + _K4*pow(theta,9);
                float r_equidist = theta_d;

                // --- 4. Apply P2 projection ---
                // Scale r by focal lengths, preserving angle
                // EQ: x = r * X / sqrt(X^2 + Y^2) = X / l
                //     x = r * Y / sqrt(X^2 + Y^2) = Y / l
                float x = r_equidist * xy.x/l;
                float y = r_equidist * xy.y/l;
            
                // Apply intrinsics of P2
                float2 uv2;
                uv2.x = _Fx * x + _Cx;
                uv2.y = _Fy * y + _Cy;

                // If outside bounds, sample black
                if (uv2.x < 0.0 || uv2.x > 1.0 || uv2.y < 0.0 || uv2.y > 1.0)
                    return fixed4(0,0,0,1);

                return tex2D(_MainTex, uv2);
            }
            ENDCG
        }
    }
}
