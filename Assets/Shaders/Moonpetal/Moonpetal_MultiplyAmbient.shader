Shader "Moonpetal/MultiplyAmbient"
{
    Properties
    {
        _TopColor ("Top Ambient Color", Color) = (1, 1, 1, 1)
        _BottomColor ("Bottom Ambient Color", Color) = (0.96, 0.96, 1, 1)
        _SunBiasColor ("Sun Corner Warmth", Color) = (1, 1, 1, 1)
        _SunCorner ("Sun Corner UV (XY)", Vector) = (0.15, 0.92, 0.35, 0)
        _VignetteStrength ("Edge Vignette Strength", Range(0, 0.45)) = 0.08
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
        Blend DstColor Zero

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

            fixed4 _TopColor;
            fixed4 _BottomColor;
            fixed4 _SunBiasColor;
            float4 _SunCorner;
            float _VignetteStrength;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Smooth sky-to-ground multiply gradient
                fixed3 baseCol = lerp(_BottomColor.rgb, _TopColor.rgb, smoothstep(0.0, 1.0, i.uv.y));

                // Subtle directional sunlight warmth from sun corner
                float2 dSun = i.uv - _SunCorner.xy;
                float sunDist = length(dSun);
                float sunGlow = saturate(1.0 - sunDist * 0.95) * _SunCorner.z;
                baseCol = lerp(baseCol, baseCol * _SunBiasColor.rgb, saturate(sunGlow));

                // Soft atmospheric edge vignette (keeps center crisp and vibrant)
                float2 centered = (i.uv - 0.5) * 2.0;
                float edge = smoothstep(0.45, 1.38, length(centered));
                float vig = 1.0 - edge * _VignetteStrength;

                return fixed4(saturate(baseCol * vig), 1.0);
            }
            ENDCG
        }
    }
}
