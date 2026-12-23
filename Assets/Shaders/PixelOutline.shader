Shader "Custom/PixelOutline"
{
    Properties
    {
        _MainTex        ("Sprite Texture",  2D)     = "white" {}
        _Color          ("Tint",            Color)  = (1,1,1,1)
        _OutlineColor   ("Outline Color",   Color)  = (1,0.85,0.1,1)
        _OutlineWidth   ("Outline Width",   Float)  = 1.5
        _FlashColor     ("Flash Color",     Color)  = (1,1,1,0)
        _FlashAmount    ("Flash Amount",    Range(0,1)) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"           = "Transparent"
            "RenderType"      = "Transparent"
            "IgnoreProjector" = "True"
            "PreviewType"     = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
                fixed4 color  : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv  : TEXCOORD0;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex;
            float4    _MainTex_ST;
            float4    _MainTex_TexelSize;
            fixed4    _Color;
            fixed4    _OutlineColor;
            float     _OutlineWidth;
            fixed4    _FlashColor;
            float     _FlashAmount;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.pos   = UnityObjectToClipPos(v.vertex);
                o.uv    = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv) * i.color * _Color;

                // ── Outline ─────────────────────────────────────────────
                if (col.a < 0.05)
                {
                    float2 ts = _OutlineWidth * _MainTex_TexelSize.xy;

                    // Samplear 8 vecinos en diagonal + ortogonal
                    float maxA = 0;
                    maxA = max(maxA, tex2D(_MainTex, i.uv + float2( ts.x,    0)).a);
                    maxA = max(maxA, tex2D(_MainTex, i.uv + float2(-ts.x,    0)).a);
                    maxA = max(maxA, tex2D(_MainTex, i.uv + float2(    0,  ts.y)).a);
                    maxA = max(maxA, tex2D(_MainTex, i.uv + float2(    0, -ts.y)).a);
                    maxA = max(maxA, tex2D(_MainTex, i.uv + float2( ts.x,  ts.y)).a);
                    maxA = max(maxA, tex2D(_MainTex, i.uv + float2(-ts.x,  ts.y)).a);
                    maxA = max(maxA, tex2D(_MainTex, i.uv + float2( ts.x, -ts.y)).a);
                    maxA = max(maxA, tex2D(_MainTex, i.uv + float2(-ts.x, -ts.y)).a);

                    if (maxA > 0.05)
                    {
                        // Outline con pulso suave
                        float pulse = 0.7 + 0.3 * sin(_Time.y * 4.0);
                        fixed4 outlineCol = _OutlineColor;
                        outlineCol.rgb *= pulse;
                        return outlineCol;
                    }
                    return fixed4(0,0,0,0);
                }

                // ── Hit flash (blanco al recibir daño) ──────────────────
                col.rgb = lerp(col.rgb, _FlashColor.rgb, _FlashAmount);

                return col;
            }
            ENDCG
        }
    }

    FallBack "Sprites/Default"
}
