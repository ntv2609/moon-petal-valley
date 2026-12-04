Shader "Moonpetal/Sunbeam"
{
    Properties
    {
        _BeamColor ("Beam Color", Color) = (1.0, 0.90, 0.68, 1.0)
        _BeamIntensity ("Beam Intensity", Range(0, 0.35)) = 0.0
        _BeamSlope ("Beam Diagonal Slope", Range(-1.2, 1.2)) = 0.55
    }
    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha One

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
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            fixed4 _BeamColor;
            float _BeamIntensity;
            float _BeamSlope;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                if (_BeamIntensity <= 0.001) return fixed4(0, 0, 0, 0);

                float t = _Time.y * 0.14;
                float diag = i.uv.x + (1.0 - i.uv.y) * _BeamSlope;

                // Layered organic sun-shaft bands
                float band1 = pow(0.5 + 0.5 * sin(diag * 11.5 + t), 3.0);
                float band2 = pow(0.5 + 0.5 * sin(diag * 19.0 - t * 0.7 + 1.4), 4.0) * 0.55;
                float shafts = saturate(band1 * 0.72 + band2);

                // Fade softly from top sky downward and gently near left/right borders
                float verticalFade = smoothstep(0.05, 0.95, i.uv.y) * smoothstep(1.0, 0.78, i.uv.y * 0.85);
                float horizFade = smoothstep(0.0, 0.16, i.uv.x) * smoothstep(1.0, 0.84, i.uv.x);

                float a = shafts * verticalFade * horizFade * _BeamIntensity;
                return fixed4(_BeamColor.rgb, a);
            }
            ENDCG
        }
    }
}
