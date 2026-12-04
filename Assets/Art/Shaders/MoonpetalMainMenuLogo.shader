Shader "UI/MoonpetalMainMenuLogo"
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

        _MoonPulseStrength ("Moonpetal Glow Pulse", Range(0, 0.5)) = 0.22
        _ShimmerStrength ("Periodic Shimmer Strength", Range(0, 0.5)) = 0.16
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
            Name "MoonpetalMainMenuLogo"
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

            float _MoonPulseStrength;
            float _ShimmerStrength;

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
                fixed4 col = tex2D(_MainTex, uv);

                // 1. Soft moonlight pulse on twin blue crescent OO & glowing moonpetal blossoms
                float isMoonBlue = smoothstep(0.06, 0.18, col.b - col.r) * smoothstep(0.55, 0.78, col.b);
                float pulse = 0.5 + 0.5 * sin(t * 2.1);
                col.rgb += float3(0.28, 0.46, 0.62) * (isMoonBlue * pulse * _MoonPulseStrength);

                // 2. Subtle periodic diagonal starlight shimmer every 5.0s
                float cycle = frac(t / 5.0);
                float bandCenter = lerp(-0.35, 1.45, saturate(cycle / 0.36));
                float diag = uv.x + uv.y * 0.25;
                float band = exp(-pow((diag - bandCenter) * 10.5, 2.0));
                float activeWindow = step(cycle, 0.36) * sin(saturate(cycle / 0.36) * 3.14159265);
                col.rgb += float3(1.0, 0.96, 0.84) * (band * activeWindow * _ShimmerStrength * col.a);

                col.rgb = saturate(col.rgb);
                col *= IN.color;
                col.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                return col;
            }
            ENDCG
        }
    }
}
