Shader "Moonpetal/DynamicCastShadow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _FootY ("Foot Local Y", Float) = -0.5
        _SpriteHeight ("Sprite Local Height", Float) = 1.0
        _FlipSign ("World Flip Sign", Float) = 1.0
        _LocalAlpha ("Local Shadow Alpha Multiplier", Range(0, 1.5)) = 1.0
        _MaxShearMultiplier ("Local Shear Multiplier", Range(0.2, 1.5)) = 1.0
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

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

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
                float heightRatio : TEXCOORD1;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex;
            float _FootY;
            float _SpriteHeight;
            float _FlipSign;
            float _LocalAlpha;
            float _MaxShearMultiplier;

            // Global sun-driven shadow uniforms updated once per frame by MoonpetalLightingManager
            float _MoonpetalShadowShearX;
            float _MoonpetalShadowScaleY;
            float _MoonpetalShadowAlpha;
            fixed4 _MoonpetalShadowColor;

            v2f vert(appdata v)
            {
                v2f o;
                float4 pos = v.vertex;

                float dy = max(0.0, pos.y - _FootY);
                float safeHeight = max(0.15, _SpriteHeight);
                float hRatio = saturate(dy / safeHeight);

                // Default fallback values when previewing in Edit Mode before Play
                float shearX = (_MoonpetalShadowAlpha > 0.001) ? _MoonpetalShadowShearX : 0.42;
                float scaleY = (_MoonpetalShadowAlpha > 0.001) ? _MoonpetalShadowScaleY : 0.28;

                // Project silhouette onto ground plane anchored tightly at _FootY
                pos.x += dy * shearX * _FlipSign * _MaxShearMultiplier;
                pos.y = _FootY + dy * scaleY;

                o.vertex = UnityObjectToClipPos(pos);
                o.uv = v.uv;
                o.heightRatio = hRatio;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);
                if (tex.a < 0.12) discard;

                float globalAlpha = (_MoonpetalShadowAlpha > 0.001) ? _MoonpetalShadowAlpha : 0.34;
                fixed3 shadowCol = (_MoonpetalShadowAlpha > 0.001)
                    ? _MoonpetalShadowColor.rgb
                    : fixed3(0.07, 0.08, 0.16);

                // Realistic penumbra: darker & crisper at the base/feet, softer toward shadow tip
                float penumbra = lerp(1.0, 0.42, i.heightRatio);
                float finalAlpha = saturate(tex.a * globalAlpha * _LocalAlpha * penumbra * i.color.a);

                return fixed4(shadowCol, finalAlpha);
            }
            ENDCG
        }
    }
}
