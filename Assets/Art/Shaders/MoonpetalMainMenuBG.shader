Shader "UI/MoonpetalMainMenuBG"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15

        _WaterRippleAmp ("Water Ripple Amplitude", Range(0, 0.01)) = 0.0022
        _WaterRippleSpeed ("Water Ripple Speed", Range(0.2, 4.0)) = 1.45
        _BlossomSwayAmp ("Blossom Sway Amplitude", Range(0, 0.005)) = 0.0014
        _ScarfSwayAmp ("Wen Scarf Sway Amplitude", Range(0, 0.006)) = 0.0018
        _GlowPulseAmp ("Window & Moonpetal Pulse", Range(0, 0.25)) = 0.09
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "MoonpetalMainMenuBG"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float2 texcoord      : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _ClipRect;
            float4 _MainTex_ST;

            float _WaterRippleAmp;
            float _WaterRippleSpeed;
            float _BlossomSwayAmp;
            float _ScarfSwayAmp;
            float _GlowPulseAmp;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 uv = IN.texcoord;
                float t = _Time.y;
                fixed4 baseCol = tex2D(_MainTex, uv);

                // Unity UV.y=0 is bottom, UV.y=1 is top
                float2 sampleUV = uv;

                // 1. Silky slow lake water ripple (lower-center lake: uv.y in [0.04..0.28], uv.x in [0.39..0.85])
                float inLakeBox = step(0.04, uv.y) * step(uv.y, 0.28) * step(0.39, uv.x) * step(uv.x, 0.85);
                float isWaterColor = smoothstep(0.03, 0.11, baseCol.b - baseCol.r) * smoothstep(0.38, 0.50, baseCol.b);
                float lakeMask = inLakeBox * isWaterColor;
                float waterWave = sin(uv.y * 130.0 - t * _WaterRippleSpeed * 2.0) * _WaterRippleAmp;
                sampleUV.x += waterWave * lakeMask;

                // 2. Gentle cherry blossom canopy breeze sway (top-left & mid-valley pink blossoms)
                float inBlossomRegion = step(0.35, uv.y) * max(step(uv.x, 0.30), step(0.36, uv.x) * step(uv.x, 0.76));
                float isPinkBlossom = smoothstep(0.06, 0.14, baseCol.r - baseCol.g) * smoothstep(0.55, 0.70, baseCol.r) * smoothstep(0.42, 0.55, baseCol.b);
                float blossomMask = inBlossomRegion * isPinkBlossom;
                sampleUV.x += sin(uv.y * 28.0 + t * 1.25) * _BlossomSwayAmp * blossomMask;

                // 3. Gentle Wen scarf & cloak hem breeze wave (uv.x in [0.18..0.34], uv.y in [0.28..0.59])
                float inWenBox = step(0.18, uv.x) * step(uv.x, 0.34) * step(0.28, uv.y) * step(uv.y, 0.59);
                float wenFrac = saturate((0.59 - uv.y) / 0.31);
                float isScarf = smoothstep(0.48, 0.58, baseCol.r) * smoothstep(0.28, 0.38, baseCol.g) * (1.0 - smoothstep(0.30, 0.42, baseCol.b));
                float isCloak = smoothstep(0.03, 0.10, baseCol.g - baseCol.r) * smoothstep(0.18, 0.28, baseCol.g) * (1.0 - smoothstep(0.30, 0.42, baseCol.b)) * smoothstep(0.45, 0.60, wenFrac);
                float clothMask = inWenBox * saturate(isScarf + isCloak);
                sampleUV.x += sin(t * 1.4 + wenFrac * 3.0) * _ScarfSwayAmp * wenFrac * clothMask;

                fixed4 col = tex2D(_MainTex, saturate(sampleUV));

                // 4. Warm breathing glow on greenhouse & cottage windows
                float inWindowBox = step(0.28, uv.y) * step(uv.y, 0.60) * max(step(uv.x, 0.22), step(0.74, uv.x));
                float isWarmWindow = smoothstep(0.74, 0.85, col.r) * smoothstep(0.54, 0.66, col.g) * (1.0 - smoothstep(0.54, 0.66, col.b));
                float warmMask = inWindowBox * isWarmWindow;
                float warmPulse = 1.0 + _GlowPulseAmp * (0.7 * sin(t * 2.1) + 0.3 * sin(t * 3.3 + 0.8));
                col.rgb = lerp(col.rgb, saturate(col.rgb * warmPulse + float3(0.03, 0.02, 0.0) * max(0.0, sin(t * 2.1))), warmMask);

                // 5. Soft breathing moonlight glow on blue moonpetal flowers & moon reflection
                float inMoonRegion = step(uv.y, 0.44);
                float isMoonGlow = smoothstep(0.72, 0.82, col.b) * smoothstep(0.64, 0.76, col.g);
                float moonMask = inMoonRegion * isMoonGlow;
                float moonPulse = 1.0 + (_GlowPulseAmp * 1.1) * sin(t * 1.25);
                col.rgb = lerp(col.rgb, saturate(col.rgb * moonPulse), moonMask);

                col *= IN.color;
                col.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                return col;
            }
            ENDCG
        }
    }
}
