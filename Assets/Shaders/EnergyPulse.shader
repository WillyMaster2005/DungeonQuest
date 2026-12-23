Shader "Custom/EnergyPulse"
{
    Properties
    {
        _MainTex        ("Sprite Texture",  2D)             = "white" {}
        _Color          ("Base Tint",       Color)          = (1,1,1,1)
        _EnergyColor    ("Energy Color",    Color)          = (0.0, 1.0, 1.0, 1.0)
        _PulseSpeed     ("Pulse Speed",     Float)          = 4.0
        _PulseMin       ("Pulse Min",       Range(0,1))     = 0.55
        _PulseMax       ("Pulse Max",       Range(0,2))     = 1.45
        _WaveSpeed      ("Wave Speed",      Float)          = 5.0
        _WaveDensity    ("Wave Density",    Float)          = 10.0
    }

    SubShader
    {
        Tags
        {
            "Queue"             = "Transparent"
            "RenderType"        = "Transparent"
            "IgnoreProjector"   = "True"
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
                float4 pos   : SV_POSITION;
                float2 uv    : TEXCOORD0;
                fixed4 color : COLOR;
                float2 world : TEXCOORD1;
            };

            sampler2D _MainTex;
            float4    _MainTex_ST;
            fixed4    _Color;
            fixed4    _EnergyColor;
            float     _PulseSpeed;
            float     _PulseMin;
            float     _PulseMax;
            float     _WaveSpeed;
            float     _WaveDensity;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.pos   = UnityObjectToClipPos(v.vertex);
                o.uv    = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv) * i.color * _Color;
                if (tex.a < 0.05) return fixed4(0, 0, 0, 0);

                float t = _Time.y;
                float wave = 0.5 + 0.5 * sin(i.world.x * _WaveDensity * 0.25 + i.world.y * _WaveDensity * 0.25 - t * _WaveSpeed);
                float pulse = lerp(_PulseMin, _PulseMax, 0.5 + 0.5 * sin(t * _PulseSpeed + i.world.x * 1.7 + i.world.y * 1.3));

                fixed3 col = lerp(tex.rgb, _EnergyColor.rgb, 0.35 + wave * 0.35) * pulse;
                return fixed4(saturate(col), tex.a);
            }
            ENDCG
        }
    }

    FallBack "Sprites/Default"
}
