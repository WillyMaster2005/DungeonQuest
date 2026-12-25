using UnityEngine;

/// <summary>
/// Sistema central de tema visual pixel art RPG (9-slice nítido, marcos tallados,
/// botones biselados, estrellas pixel art, banner y sombras de texto).
/// </summary>
public static class PixelUITheme
{
    // Paleta cohesiva de mazmorra oscura arcana
    public static readonly Color Obsidian     = new Color(0.085f, 0.068f, 0.125f, 0.96f);
    public static readonly Color DeepSlate    = new Color(0.118f, 0.098f, 0.168f, 0.98f);
    public static readonly Color SlateHover   = new Color(0.175f, 0.145f, 0.245f, 1.00f);
    public static readonly Color SlateActive  = new Color(0.215f, 0.175f, 0.305f, 1.00f);
    public static readonly Color RecessDark   = new Color(0.055f, 0.044f, 0.085f, 0.98f);

    public static readonly Color GoldBright   = new Color(0.98f, 0.80f, 0.30f, 1f);
    public static readonly Color GoldMid      = new Color(0.76f, 0.56f, 0.17f, 1f);
    public static readonly Color GoldDark     = new Color(0.36f, 0.25f, 0.07f, 1f);

    public static readonly Color Parchment    = new Color(0.95f, 0.91f, 0.82f, 1f);
    public static readonly Color MutedText    = new Color(0.68f, 0.65f, 0.76f, 1f);
    public static readonly Color DarkInk      = new Color(0.18f, 0.11f, 0.06f, 1f);
    public static readonly Color SepiaMuted   = new Color(0.39f, 0.27f, 0.17f, 1f);
    public static readonly Color ShadowCol    = new Color(0.03f, 0.02f, 0.06f, 0.92f);

    public static readonly Color ColAttract   = new Color(0.20f, 0.86f, 0.46f, 1f);
    public static readonly Color ColRepel     = new Color(1.00f, 0.32f, 0.36f, 1f);
    public static readonly Color ColWall      = new Color(0.26f, 0.76f, 0.98f, 1f);
    public static readonly Color ColPortal    = new Color(0.98f, 0.82f, 0.18f, 1f);
    public static readonly Color ColClear     = new Color(0.82f, 0.84f, 0.90f, 1f);
    public static readonly Color ColArcane    = new Color(0.76f, 0.48f, 1.00f, 1f);

    // Sprites importados (Assets/Resources/UI/)
    public static Texture2D BannerTex       { get; private set; }
    public static Texture2D BookCoverTex    { get; private set; }
    public static Texture2D BookLeftTex     { get; private set; }
    public static Texture2D BookRightTex    { get; private set; }
    public static Texture2D SlotTex         { get; private set; }
    public static Texture2D BarFrameTex     { get; private set; }
    public static Texture2D ToggleOnTex     { get; private set; }
    public static Texture2D ToggleOffTex    { get; private set; }
    public static Texture2D StarFullTex     { get; private set; }
    public static Texture2D StarEmptyTex    { get; private set; }
    public static Texture2D EnergyTex       { get; private set; }
    public static Texture2D IconPlayTex     { get; private set; }
    public static Texture2D IconHomeTex     { get; private set; }
    public static Texture2D IconRestartTex  { get; private set; }
    public static Texture2D IconCrossTex    { get; private set; }
    public static Texture2D LineTex         { get; private set; }

    // Texturas 9-slice procedurales pixel art (cero artefactos de padding)
    public static Texture2D PanelFrameTex   { get; private set; } // Marco principal oscuro con esquinas doradas y remaches
    public static Texture2D CardFrameTex    { get; private set; } // Placa interior de piedra oscura biselada
    public static Texture2D ButtonGoldTex   { get; private set; } // Botón dorado RPG con bisel y remaches
    public static Texture2D ButtonDarkTex   { get; private set; } // Botón oscuro biselado
    public static Texture2D KeycapTex       { get; private set; } // Mini tecla pixel art [1]..[5]

    private static bool initialized = false;

    public static void EnsureLoaded()
    {
        if (initialized && PanelFrameTex != null) return;
        initialized = true;

        BannerTex      = LoadUI("UI_Flat_Banner01a");
        BookCoverTex   = LoadUI("UI_TravelBook_BookCover01a");
        BookLeftTex    = LoadUI("UI_TravelBook_BookPageLeft01a");
        BookRightTex   = LoadUI("UI_TravelBook_BookPageRight01a");
        SlotTex        = LoadUI("UI_TravelBook_Slot01a");
        BarFrameTex    = LoadUI("UI_Flat_Bar01a");
        ToggleOnTex    = LoadUI("UI_Flat_ToggleOn01a");
        ToggleOffTex   = LoadUI("UI_Flat_ToggleOff01a");
        StarFullTex    = LoadUI("UI_TravelBook_IconStar01a");
        StarEmptyTex   = LoadUI("UI_TravelBook_IconStar01e");
        EnergyTex      = LoadUI("UI_TravelBook_IconEnergy01a");
        IconPlayTex    = LoadUI("UI_TravelBook_IconPlay01a");
        IconHomeTex    = LoadUI("UI_TravelBook_IconHome01a");
        IconRestartTex = LoadUI("UI_TravelBook_IconRestart01a");
        IconCrossTex   = LoadUI("UI_TravelBook_IconCross01a");
        LineTex        = LoadUI("UI_TravelBook_Line01a");

        PanelFrameTex  = BuildOrnatePanelTex();
        CardFrameTex   = BuildCardTex(new Color(0.118f, 0.098f, 0.168f, 0.98f), new Color(0.29f, 0.23f, 0.39f, 1f), new Color(0.045f, 0.035f, 0.075f, 1f), new Color(0.21f, 0.17f, 0.29f, 1f));
        ButtonGoldTex  = BuildBevelButtonTex(new Color(0.95f, 0.74f, 0.24f, 1f), new Color(1.00f, 0.91f, 0.56f, 1f), new Color(0.58f, 0.38f, 0.08f, 1f), new Color(0.18f, 0.11f, 0.04f, 1f));
        ButtonDarkTex  = BuildBevelButtonTex(new Color(0.155f, 0.128f, 0.220f, 1f), new Color(0.27f, 0.22f, 0.37f, 1f), new Color(0.075f, 0.058f, 0.115f, 1f), new Color(0.035f, 0.025f, 0.060f, 1f));
        KeycapTex      = BuildKeycapTex();
    }

    public static Texture2D LoadUI(string name)
    {
        Texture2D tex = Resources.Load<Texture2D>("UI/" + name);
        if (tex != null) tex.filterMode = FilterMode.Point;
        return tex;
    }

    public static Texture2D LoadEssentialIcon(string name)
    {
        Texture2D tex = Resources.Load<Texture2D>("utiliza/icons/Icons_Essential/v1.2/Icons/" + name);
        if (tex != null) tex.filterMode = FilterMode.Point;
        return tex;
    }

    // ── Primitivas pixel art ──────────────────────────────────────────────

    public static void DrawSolid(Rect r, Color c)
    {
        Color prev = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = prev;
    }

    public static void DrawPixelBorder(Rect r, Color c, float t = 1f)
    {
        DrawSolid(new Rect(r.x, r.y, r.width, t), c);
        DrawSolid(new Rect(r.x, r.y + r.height - t, r.width, t), c);
        DrawSolid(new Rect(r.x, r.y, t, r.height), c);
        DrawSolid(new Rect(r.x + r.width - t, r.y, t, r.height), c);
    }

    /// <summary>
    /// Dibuja una textura pixel art en 9-slice real (sin estirar jamás las esquinas ni bordes).
    /// </summary>
    public static void DrawNineSlice(Rect dst, Texture2D tex, int srcBorder, float dstBorder, Color tint)
    {
        if (tex == null)
        {
            DrawSolid(dst, tint);
            return;
        }
        int tw = tex.width;
        int th = tex.height;
        float b = Mathf.Min(dstBorder, Mathf.Min(dst.width, dst.height) * 0.45f);
        float u0 = 0f, u1 = (float)srcBorder / tw, u2 = (float)(tw - srcBorder) / tw, u3 = 1f;
        float v0 = 0f, v1 = (float)srcBorder / th, v2 = (float)(th - srcBorder) / th, v3 = 1f;

        float x0 = dst.x, x1 = dst.x + b, x2 = dst.xMax - b, x3 = dst.xMax;
        float y0 = dst.y, y1 = dst.y + b, y2 = dst.yMax - b, y3 = dst.yMax;
        float cw = Mathf.Max(0f, x2 - x1);
        float ch = Mathf.Max(0f, y2 - y1);

        Color prev = GUI.color;
        GUI.color = tint;

        // Fila superior (UV y2..y3)
        GUI.DrawTextureWithTexCoords(new Rect(x0, y0, b, b),   tex, new Rect(u0, v2, u1 - u0, v3 - v2));
        GUI.DrawTextureWithTexCoords(new Rect(x1, y0, cw, b),  tex, new Rect(u1, v2, u2 - u1, v3 - v2));
        GUI.DrawTextureWithTexCoords(new Rect(x2, y0, b, b),   tex, new Rect(u2, v2, u3 - u2, v3 - v2));
        // Fila central (UV y1..y2)
        GUI.DrawTextureWithTexCoords(new Rect(x0, y1, b, ch),  tex, new Rect(u0, v1, u1 - u0, v2 - v1));
        GUI.DrawTextureWithTexCoords(new Rect(x1, y1, cw, ch), tex, new Rect(u1, v1, u2 - u1, v2 - v1));
        GUI.DrawTextureWithTexCoords(new Rect(x2, y1, b, ch),  tex, new Rect(u2, v1, u3 - u2, v2 - v1));
        // Fila inferior (UV y0..y1)
        GUI.DrawTextureWithTexCoords(new Rect(x0, y2, b, b),   tex, new Rect(u0, v0, u1 - u0, v1 - v0));
        GUI.DrawTextureWithTexCoords(new Rect(x1, y2, cw, b),  tex, new Rect(u1, v0, u2 - u1, v1 - v0));
        GUI.DrawTextureWithTexCoords(new Rect(x2, y2, b, b),   tex, new Rect(u2, v0, u3 - u2, v1 - v0));

        GUI.color = prev;
    }

    public static void DrawPanel(Rect r, float scale = 1f)
    {
        EnsureLoaded();
        // Sombra suave detrás del panel
        DrawSolid(new Rect(r.x + 3f, r.y + 4f, r.width, r.height), new Color(0f, 0f, 0f, 0.45f));
        DrawNineSlice(r, PanelFrameTex, 6, 10f * scale, Color.white);
    }

    public static void DrawCard(Rect r, Color tint)
    {
        EnsureLoaded();
        DrawNineSlice(r, CardFrameTex, 3, 6f, tint);
    }

    public static void DrawBevelButton(Rect r, bool isGold, bool hover, bool active = false, Color? accentOutline = null)
    {
        EnsureLoaded();
        // Sombra sutil abajo
        DrawSolid(new Rect(r.x + 1f, r.y + 2f, r.width, r.height), new Color(0f, 0f, 0f, 0.35f));

        Color tint;
        if (isGold)
            tint = hover ? new Color(1.08f, 1.04f, 0.92f, 1f) : Color.white;
        else if (active)
            tint = new Color(1.38f, 1.32f, 1.52f, 1f);
        else if (hover)
            tint = new Color(1.24f, 1.20f, 1.35f, 1f);
        else
            tint = Color.white;

        DrawNineSlice(r, isGold ? ButtonGoldTex : ButtonDarkTex, 4, 7f, tint);

        if (accentOutline.HasValue)
            DrawPixelBorder(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, r.height - 2f), accentOutline.Value, 1f);
    }

    public static void DrawRibbonBanner(Rect r, Color tint)
    {
        EnsureLoaded();
        if (BannerTex != null)
        {
            Color prev = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(r, BannerTex, ScaleMode.StretchToFill);
            GUI.color = prev;
        }
        else
        {
            DrawCard(r, tint);
        }
    }

    public static void DrawOrnateDivider(float x, float y, float w)
    {
        float cx = x + w * 0.5f;
        DrawSolid(new Rect(x, y + 2f, w * 0.5f - 7f, 1f), new Color(GoldMid.r, GoldMid.g, GoldMid.b, 0.45f));
        DrawSolid(new Rect(cx + 7f, y + 2f, w * 0.5f - 7f, 1f), new Color(GoldMid.r, GoldMid.g, GoldMid.b, 0.45f));
        // Rombo central pixel art dorado
        DrawSolid(new Rect(cx - 2f, y, 4f, 5f), GoldMid);
        DrawSolid(new Rect(cx - 3f, y + 1f, 6f, 3f), GoldBright);
        DrawSolid(new Rect(cx - 1f, y + 2f, 2f, 1f), new Color(1f, 0.96f, 0.78f, 1f));
    }

    public static void DrawShadowedLabel(Rect r, string text, GUIStyle style, Color textColor, Color? shadowColor = null)
    {
        Color prev = style.normal.textColor;
        style.normal.textColor = shadowColor ?? ShadowCol;
        GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), text, style);
        style.normal.textColor = textColor;
        GUI.Label(r, text, style);
        style.normal.textColor = prev;
    }

    public static void DrawPixelStars(float x, float y, int earned, int size, float gap = 2f)
    {
        EnsureLoaded();
        earned = Mathf.Clamp(earned, 0, 3);
        for (int i = 0; i < 3; i++)
        {
            Texture2D tex = i < earned ? StarFullTex : StarEmptyTex;
            if (tex != null)
            {
                GUI.DrawTexture(new Rect(x + i * (size + gap), y, size, size), tex, ScaleMode.ScaleToFit);
            }
        }
    }

    public static void DrawEnergyBar(Rect r, float pct, Color fillCol)
    {
        EnsureLoaded();
        pct = Mathf.Clamp01(pct);
        // Fondo oscuro interior
        DrawSolid(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f), RecessDark);

        // Relleno con brillo superior estilo SNES
        float maxW = r.width - 4f;
        float fw = maxW * pct;
        if (fw > 1f)
        {
            DrawSolid(new Rect(r.x + 2f, r.y + 2f, fw, r.height - 4f), fillCol);
            DrawSolid(new Rect(r.x + 2f, r.y + 2f, fw, 2f), Color.Lerp(fillCol, Color.white, 0.42f));
            DrawSolid(new Rect(r.x + 2f, r.yMax - 4f, fw, 2f), Color.Lerp(fillCol, Color.black, 0.35f));

            // Segmentos sutiles pixel art cada 16px
            Color segCol = new Color(0f, 0f, 0f, 0.22f);
            for (float sx = 16f; sx < fw - 2f; sx += 16f)
                DrawSolid(new Rect(r.x + 2f + sx, r.y + 2f, 1f, r.height - 4f), segCol);
        }

        // Marco pixel art encima
        if (BarFrameTex != null)
            DrawNineSlice(r, BarFrameTex, 3, 4f, new Color(0.90f, 0.84f, 0.72f, 1f));
        else
            DrawPixelBorder(r, GoldDark, 2f);
    }

    public static void DrawKeycap(Rect r, string label, GUIStyle style, bool active)
    {
        EnsureLoaded();
        DrawNineSlice(r, KeycapTex, 2, 3f, active ? new Color(1.25f, 1.15f, 0.85f, 1f) : Color.white);
        Color prev = style.normal.textColor;
        style.normal.textColor = active ? GoldBright : Parchment;
        GUI.Label(new Rect(r.x, r.y - 1f, r.width, r.height), label, style);
        style.normal.textColor = prev;
    }

    // ── Generadores de texturas 9-slice nítidas ───────────────────────────

    private static Texture2D BuildOrnatePanelTex()
    {
        int s = 20;
        var t = new Texture2D(s, s, TextureFormat.ARGB32, false) { filterMode = FilterMode.Point };
        Color outer = new Color(0.03f, 0.02f, 0.05f, 1f);
        Color goldH = new Color(0.96f, 0.78f, 0.30f, 1f);
        Color goldM = new Color(0.72f, 0.52f, 0.16f, 1f);
        Color goldD = new Color(0.36f, 0.25f, 0.08f, 1f);
        Color trim  = new Color(0.18f, 0.14f, 0.26f, 1f);
        Color fill  = new Color(0.085f, 0.068f, 0.125f, 0.96f);

        for (int x = 0; x < s; x++)
        for (int y = 0; y < s; y++)
        {
            bool isCornerCut = (x == 0 && y == 0) || (x == s - 1 && y == 0) || (x == 0 && y == s - 1) || (x == s - 1 && y == s - 1);
            if (isCornerCut) { t.SetPixel(x, y, Color.clear); continue; }

            bool onOuter = x == 0 || y == 0 || x == s - 1 || y == s - 1;
            bool onFrame = x == 1 || y == 1 || x == s - 2 || y == s - 2;
            bool onInner = x == 2 || y == 2 || x == s - 3 || y == s - 3;
            bool onRim   = x == 3 || y == 3 || x == s - 4 || y == s - 4;

            // Esquinas metálicas ornamentadas
            bool cornerStud = (x <= 4 && y <= 4) || (x >= s - 5 && y <= 4) || (x <= 4 && y >= s - 5) || (x >= s - 5 && y >= s - 5);
            bool rivetDot = (x == 3 && y == 3) || (x == s - 4 && y == 3) || (x == 3 && y == s - 4) || (x == s - 4 && y == s - 4);

            if (onOuter) t.SetPixel(x, y, outer);
            else if (rivetDot) t.SetPixel(x, y, new Color(1f, 0.94f, 0.68f, 1f));
            else if (onFrame) t.SetPixel(x, y, (y == s - 2 || x == 1) ? goldH : goldM);
            else if (onInner) t.SetPixel(x, y, goldD);
            else if (cornerStud && (x == 4 || y == 4 || x == s - 5 || y == s - 5)) t.SetPixel(x, y, goldM);
            else if (onRim) t.SetPixel(x, y, trim);
            else t.SetPixel(x, y, fill);
        }
        t.Apply();
        return t;
    }

    private static Texture2D BuildCardTex(Color fill, Color hi, Color lo, Color inner)
    {
        int s = 12;
        var t = new Texture2D(s, s, TextureFormat.ARGB32, false) { filterMode = FilterMode.Point };
        for (int x = 0; x < s; x++)
        for (int y = 0; y < s; y++)
        {
            if ((x == 0 || x == s - 1) && (y == 0 || y == s - 1)) { t.SetPixel(x, y, Color.clear); continue; }
            if (x == 0 || y == 0 || x == s - 1 || y == s - 1) t.SetPixel(x, y, lo);
            else if (y == s - 2 || x == 1) t.SetPixel(x, y, hi);
            else if (y == 1 || x == s - 2) t.SetPixel(x, y, inner);
            else t.SetPixel(x, y, fill);
        }
        t.Apply();
        return t;
    }

    private static Texture2D BuildBevelButtonTex(Color face, Color hi, Color lo, Color outline)
    {
        int s = 14;
        var t = new Texture2D(s, s, TextureFormat.ARGB32, false) { filterMode = FilterMode.Point };
        for (int x = 0; x < s; x++)
        for (int y = 0; y < s; y++)
        {
            if ((x == 0 || x == s - 1) && (y == 0 || y == s - 1)) { t.SetPixel(x, y, Color.clear); continue; }
            if (x == 0 || y == 0 || x == s - 1 || y == s - 1) t.SetPixel(x, y, outline);
            else if (y == s - 2) t.SetPixel(x, y, hi);
            else if (y == 1 || y == 2) t.SetPixel(x, y, lo);
            else if (x == 1) t.SetPixel(x, y, Color.Lerp(face, hi, 0.45f));
            else if (x == s - 2) t.SetPixel(x, y, Color.Lerp(face, lo, 0.45f));
            else t.SetPixel(x, y, face);
        }
        t.Apply();
        return t;
    }

    private static Texture2D BuildKeycapTex()
    {
        int s = 10;
        var t = new Texture2D(s, s, TextureFormat.ARGB32, false) { filterMode = FilterMode.Point };
        Color out_ = new Color(0.03f, 0.02f, 0.05f, 1f);
        Color hi   = new Color(0.42f, 0.36f, 0.54f, 1f);
        Color face = new Color(0.20f, 0.17f, 0.28f, 1f);
        Color bot  = new Color(0.10f, 0.08f, 0.15f, 1f);
        for (int x = 0; x < s; x++)
        for (int y = 0; y < s; y++)
        {
            if ((x == 0 || x == s - 1) && (y == 0 || y == s - 1)) { t.SetPixel(x, y, Color.clear); continue; }
            if (x == 0 || y == 0 || x == s - 1 || y == s - 1) t.SetPixel(x, y, out_);
            else if (y == 1) t.SetPixel(x, y, bot);
            else if (y == s - 2) t.SetPixel(x, y, hi);
            else t.SetPixel(x, y, face);
        }
        t.Apply();
        return t;
    }
}
