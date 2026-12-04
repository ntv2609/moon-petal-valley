Shader "Moonpetal/AdditiveLight"
{
    Properties
    {
        _Color ("Outer Light Color", Color) = (1.0, 0.68, 0.28, 1.0)
        _CoreColor ("Hot Core Color", Color) = (1.0, 0.96, 0.84, 1.0)
        _Intensity ("Intensity", Range(0, 3)) = 1.0
        _FalloffPower ("Falloff Power", Range(1.0, 4.5)) = 2.2
        _CoreBoost ("Core Boost", Range(0, 1.5)) = 0.55
        _AspectY ("Ellipse Aspect Y", Range(0.35, 1.5)) = 1.0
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
        // Soft-Screen blending: Result = Dst + (1 - Dst) * Src
        // Gently lifts dark night surfaces into warm/magical light without EVER blowing out to harsh flat white!
        Blend OneMinusDstColor One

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
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            fixed4 _Color;
            fixed4 _CoreColor;
            float _Intensity;
            float _FalloffPower;
            float _CoreBoost;
            float _AspectY;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * 2.0;
                p.y /= max(0.25, _AspectY);
                float r = length(p);
                if (r >= 1.0) return fixed4(0, 0, 0, 0);

                // Smooth, natural, filmic radial falloff with soft non-clipping core
                float edgeMask = smoothstep(1.0, 0.0, r);
                float body = pow(edgeMask, _FalloffPower);
                float core = exp(-r * r * 9.5) * _CoreBoost;

                // Keep outer light richly saturated; only subtle warmth shift at very center
                fixed3 col = lerp(_Color.rgb, _CoreColor.rgb, saturate(core * 0.65));
                col *= i.color.rgb;

                // Soft knee compression prevents overlapping lights from clipping to white
                float rawStrength = (body * 0.78 + core * 0.42) * _Intensity * _Color.a * i.color.a;
                float compressed = rawStrength / (1.0 + rawStrength * 0.75);
                return fixed4(col * saturate(compressed), 1.0);
            }
            ENDCG
        }
    }
}
