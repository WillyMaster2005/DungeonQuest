Shader "Custom/RetroVignette"
{
    Properties
    {
        _MainTex            ("Screen Texture",      2D)         = "white" {}
        _VignetteStrength   ("Vignette Strength",   Range(0,1)) = 0.45
        _VignetteRadius     ("Vignette Radius",     Range(0,1)) = 0.55
        _VignetteSoftness   ("Vignette Softness",   Range(0,1)) = 0.35
        _ScanlineStrength   ("Scanline Strength",   Range(0,1)) = 0.08
        _ScanlineDensity    ("Scanline Density",    Float)      = 360
        _ChromaStrength     ("Chromatic Aberration",Range(0,0.02)) = 0.003
        _ColorTint          ("Color Tint",          Color)      = (0.98, 0.92, 0.88, 1)
        _FlickerSpeed       ("Flicker Speed",       Float)      = 8.0
        _FlickerStrength    ("Flicker Strength",    Range(0,0.05)) = 0.015
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        ZTest Always
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4    _MainTex_TexelSize;

            float  _VignetteStrength;
            float  _VignetteRadius;
            float  _VignetteSoftness;
            float  _ScanlineStrength;
            float  _ScanlineDensity;
            float  _ChromaStrength;
            fixed4 _ColorTint;
            float  _FlickerSpeed;
            float  _FlickerStrength;

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;

                // ── Aberración cromática suave ────────────────────────────
                float2 dir = uv - 0.5;
                float  dist = length(dir);
                float  aberr = _ChromaStrength * dist * dist;

                float r = tex2D(_MainTex, uv + dir * aberr * 1.0).r;
                float g = tex2D(_MainTex, uv).g;
                float b = tex2D(_MainTex, uv - dir * aberr * 0.8).b;
                float a = tex2D(_MainTex, uv).a;

                fixed4 col = fixed4(r, g, b, a);

                // ── Tinte de color retro cálido ──────────────────────────
                col.rgb *= _ColorTint.rgb;

                // ── Scanlines horizontales ───────────────────────────────
                float scanline = sin(uv.y * _ScanlineDensity * 3.14159) * 0.5 + 0.5;
                scanline = pow(scanline, 2.0); // Mas definidas
                col.rgb *= 1.0 - _ScanlineStrength * (1.0 - scanline);

                // ── Flicker de pantalla (muy sutil) ─────────────────────
                float flicker = 1.0 - _FlickerStrength * (0.5 + 0.5 * sin(_Time.y * _FlickerSpeed * 6.28));
                col.rgb *= flicker;

                // ── Viñeta radial ────────────────────────────────────────
                float2 vigUV   = uv - 0.5;
                       vigUV.x *= _MainTex_TexelSize.w / _MainTex_TexelSize.z; // Aspect ratio
                float  vigDist = length(vigUV);
                float  vignette = smoothstep(_VignetteRadius, _VignetteRadius - _VignetteSoftness, vigDist);
                vignette = 1.0 - (1.0 - vignette) * _VignetteStrength;
                col.rgb *= vignette;

                // ── Pixelado suave en bordes de viñeta ───────────────────
                // Discretizar ligeramente el brillo (pixel art feeling)
                col.rgb = floor(col.rgb * 32.0 + 0.5) / 32.0;

                return col;
            }
            ENDCG
        }
    }
}
