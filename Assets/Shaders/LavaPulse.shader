Shader "Custom/LavaPulse"
{
    Properties
    {
        _MainTex        ("Sprite Texture",  2D)             = "white" {}
        _Color          ("Base Tint",       Color)          = (1,1,1,1)
        _EmberColor     ("Ember Color",     Color)          = (1, 0.35, 0.0, 1)
        _CoolColor      ("Cool Color",      Color)          = (0.15, 0.05, 0.0, 1)
        _PulseSpeed     ("Pulse Speed",     Float)          = 2.5
        _PulseStrength  ("Pulse Strength",  Range(0,1))     = 0.45
        _WobbleAmp      ("Wobble Amplitude",Range(0,0.06))  = 0.018
        _WobbleFreq     ("Wobble Frequency",Float)          = 8.0
        _WobbleSpeed    ("Wobble Speed",    Float)          = 3.0
        _GlowIntensity  ("Glow Intensity",  Range(0,2))     = 0.6
    }

    SubShader
    {
        Tags
        {
            "Queue"           = "Transparent"
            "RenderType"      = "Transparent"
            "IgnoreProjector" = "True"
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
                float4 pos   : SV_POSITION;
                float2 uv    : TEXCOORD0;
                fixed4 color : COLOR;
                float2 world : TEXCOORD1;
            };

            sampler2D _MainTex;
            float4    _MainTex_ST;
            fixed4    _Color;
            fixed4    _EmberColor;
            fixed4    _CoolColor;
            float     _PulseSpeed;
            float     _PulseStrength;
            float     _WobbleAmp;
            float     _WobbleFreq;
            float     _WobbleSpeed;
            float     _GlowIntensity;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.pos   = UnityObjectToClipPos(v.vertex);
                o.uv    = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            // Hash 2D simple para ruido
            float hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 19.19);
                return frac(p.x * p.y);
            }

            // Ruido suave de valor 2D
            float valueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f); // Smoothstep

                float a = hash21(i);
                float b = hash21(i + float2(1,0));
                float c = hash21(i + float2(0,1));
                float d = hash21(i + float2(1,1));

                return lerp(lerp(a,b,u.x), lerp(c,d,u.x), u.y);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // ── Wobble UV ────────────────────────────────────────────
                float t = _Time.y;
                float2 uv = i.uv;
                uv.x += sin(uv.y * _WobbleFreq + t * _WobbleSpeed) * _WobbleAmp;
                uv.y += cos(uv.x * _WobbleFreq * 0.7 + t * _WobbleSpeed * 1.3) * _WobbleAmp * 0.6;

                fixed4 col = tex2D(_MainTex, uv) * i.color * _Color;

                if (col.a < 0.05) return fixed4(0,0,0,0);

                // ── Pulso de calor ───────────────────────────────────────
                // Ruido 2D en espacio de pantalla para variar por tile
                float2 noiseUV = i.world * 3.5 + float2(t * 0.4, t * 0.2);
                float  n1 = valueNoise(noiseUV);
                float  n2 = valueNoise(noiseUV * 2.1 + 5.3);
                float  noise = (n1 * 0.6 + n2 * 0.4);

                // Pulso global + variacion local
                float pulse = 0.5 + 0.5 * sin(t * _PulseSpeed + noise * 6.28);
                pulse = pow(pulse, 1.5); // Mas crujiente

                // Mezclar colores caliente/frio
                fixed3 lavaColor = lerp(_CoolColor.rgb, _EmberColor.rgb, pulse * _PulseStrength + noise * 0.3);
                col.rgb = col.rgb * lavaColor * (1.0 + _GlowIntensity * pulse);

                // Saturacion extra en las zonas calientes
                float luminance  = dot(col.rgb, float3(0.299, 0.587, 0.114));
                col.rgb = lerp(float3(luminance, luminance, luminance), col.rgb, 1.4);

                // Clamp para evitar artefactos HDR en modo no-HDR
                col.rgb = saturate(col.rgb);

                return col;
            }
            ENDCG
        }
    }

    FallBack "Sprites/Default"
}
