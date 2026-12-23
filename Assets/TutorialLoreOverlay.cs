using UnityEngine;

/// <summary>
/// Overlay elegante de Lore y Tutorial interactivo (dos pestañas) con el mismo estilo visual del HUD.
/// </summary>
public class TutorialLoreOverlay : MonoBehaviour
{
    public static bool IsOpen = false;
    private static int activeTab = 0; // 0 = Guía Rápida, 1 = Historia

    private Texture2D iconAttract, iconRepel, iconWall, iconEye, iconBook, iconPlay;
    private GUIStyle titleStyle, tabStyle, headingStyle, bodyStyle, stepNumStyle, btnStyle, invisibleBtn;
    private bool stylesReady = false;

    private static readonly Color ColBackdrop  = new Color(0.03f, 0.02f, 0.06f, 0.80f);
    private static readonly Color ColPanel     = new Color(0.085f, 0.068f, 0.125f, 0.98f);
    private static readonly Color ColCard      = new Color(0.125f, 0.102f, 0.185f, 1.00f);
    private static readonly Color ColCardHover = new Color(0.180f, 0.148f, 0.260f, 1.00f);
    private static readonly Color ColGold      = new Color(0.96f, 0.77f, 0.32f, 1.00f);
    private static readonly Color ColGoldDim   = new Color(0.75f, 0.56f, 0.18f, 0.85f);
    private static readonly Color ColBorderDim = new Color(0.32f, 0.26f, 0.44f, 0.80f);
    private static readonly Color ColText      = new Color(0.94f, 0.92f, 0.89f, 1.00f);
    private static readonly Color ColTextMuted = new Color(0.66f, 0.63f, 0.74f, 1.00f);
    private static readonly Color ColDarkInk   = new Color(0.11f, 0.08f, 0.02f, 1.00f);
    private static readonly Color ColAttract   = new Color(0.18f, 0.84f, 0.45f, 1.00f);
    private static readonly Color ColRepel     = new Color(1.00f, 0.30f, 0.36f, 1.00f);
    private static readonly Color ColArcane    = new Color(0.74f, 0.46f, 1.00f, 1.00f);

    public static void Open(int tab = 0)
    {
        EnsureInstance();
        activeTab = Mathf.Clamp(tab, 0, 1);
        IsOpen = true;
    }

    public static void Close()
    {
        IsOpen = false;
    }

    private static void EnsureInstance()
    {
        if (FindFirstObjectByType<TutorialLoreOverlay>() == null)
        {
            var go = new GameObject("TutorialLoreOverlay");
            go.AddComponent<TutorialLoreOverlay>();
        }
    }

    private void InitStyles()
    {
        if (stylesReady) return;
        stylesReady = true;

        iconAttract = LoadIcon("Lightbulb");
        iconRepel   = LoadIcon("Skull");
        iconWall    = LoadIcon("Hammer");
        iconEye     = LoadIcon("Eye");
        iconBook    = LoadIcon("Book");
        iconPlay    = LoadIcon("Play");

        titleStyle = new GUIStyle { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
        titleStyle.normal.textColor = ColGold;

        tabStyle = new GUIStyle { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        tabStyle.normal.textColor = ColText;

        headingStyle = new GUIStyle { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
        headingStyle.normal.textColor = ColGold;

        bodyStyle = new GUIStyle { fontSize = 11, wordWrap = true, alignment = TextAnchor.UpperLeft };
        bodyStyle.normal.textColor = ColText;

        stepNumStyle = new GUIStyle { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        stepNumStyle.normal.textColor = ColDarkInk;

        btnStyle = new GUIStyle { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        btnStyle.normal.textColor = ColDarkInk;

        invisibleBtn = new GUIStyle();
        invisibleBtn.normal.background = null;
        invisibleBtn.hover.background = null;
        invisibleBtn.active.background = null;
    }

    private void OnGUI()
    {
        if (!IsOpen) return;
        InitStyles();

        GUI.depth = -100; // Siempre por encima del menú y del HUD

        int sw = Screen.width, sh = Screen.height;
        DrawRect(new Rect(0, 0, sw, sh), ColBackdrop);

        float pw = Mathf.Min(480f, sw - 40f);
        float ph = Mathf.Min(460f, sh - 40f);
        float px = (sw - pw) * 0.5f;
        float py = (sh - ph) * 0.5f;

        GUI.BeginGroup(new Rect(px, py, pw, ph));

        DrawRect(new Rect(0, 0, pw, ph), ColPanel);
        DrawOutline(new Rect(0, 0, pw, ph), ColGoldDim, 1f);
        DrawRect(new Rect(1, 1, pw - 2f, 2f), new Color(ColGold.r, ColGold.g, ColGold.b, 0.45f));

        float mx = 20f, mw = pw - 40f, cy = 16f;

        // Título
        if (iconBook != null && Event.current.type == EventType.Repaint)
        {
            GUI.color = ColGold;
            GUI.DrawTexture(new Rect(mx, cy + 4f, 20f, 20f), iconBook);
            GUI.color = Color.white;
        }
        GUI.Label(new Rect(mx + 28f, cy, mw - 60f, 28f), "CRÓNICAS Y GUÍA", titleStyle);
        if (DrawCloseBtn(new Rect(mx + mw - 26f, cy + 2f, 26f, 24f)))
        {
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            Close();
        }
        cy += 34f;

        // Pestañas
        float tabW = (mw - 8f) * 0.5f;
        if (DrawTab(new Rect(mx, cy, tabW, 30f), "TUTORIAL RÁPIDO", activeTab == 0))
        {
            activeTab = 0;
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
        }
        if (DrawTab(new Rect(mx + tabW + 8f, cy, tabW, 30f), "HISTORIA (LORE)", activeTab == 1))
        {
            activeTab = 1;
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
        }
        cy += 42f;

        if (activeTab == 0)
            DrawTutorialTab(mx, cy, mw);
        else
            DrawLoreTab(mx, cy, mw);

        // Botón cerrar / entender
        Rect okRect = new Rect(mx, ph - 54f, mw, 36f);
        bool okHover = okRect.Contains(Event.current.mousePosition);
        if (Event.current.type == EventType.Repaint)
        {
            DrawRect(okRect, okHover ? new Color(1f, 0.85f, 0.45f, 1f) : ColGold);
            DrawOutline(okRect, new Color(0.45f, 0.32f, 0.06f, 1f), 1f);
            if (iconPlay != null)
            {
                GUI.color = ColDarkInk;
                GUI.DrawTexture(new Rect(okRect.x + 18f, okRect.y + 9f, 18f, 18f), iconPlay);
                GUI.color = Color.white;
            }
        }
        GUI.Label(okRect, "¡ENTENDIDO!", btnStyle);
        if (GUI.Button(okRect, GUIContent.none, invisibleBtn))
        {
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            Close();
        }

        GUI.EndGroup();
    }

    private void DrawTutorialTab(float mx, float cy, float mw)
    {
        cy = DrawStepCard(mx, cy, mw, "1", ColAttract, iconAttract, "Pinta el camino con hechizos",
            "El mago no conoce la ruta. Usa Atracción (Q+) para guiarlo hacia el camino seguro, Repulsión (Q-) cerca de la lava y Barricadas para cerrar desvíos.");
        cy = DrawStepCard(mx, cy, mw, "2", ColArcane, iconWall, "Desactiva los láseres con la runa",
            "Si el cofre está sellado por energía cian, guía primero al mago hasta la runa morada. Al pisarla se abrirá la cámara del tesoro.");
        cy = DrawStepCard(mx, cy, mw, "3", ColGold, iconEye, "Lanza al mago e inspecciona la IA",
            "Pulsa [ESPACIO] para que avance. Puedes activar Visión o Política Q para ver en vivo qué aprendió la tabla de Q-Learning.");
    }

    private void DrawLoreTab(float mx, float cy, float mw)
    {
        Rect box = new Rect(mx, cy, mw, 260f);
        DrawRect(box, ColCard);
        DrawOutline(box, ColBorderDim, 1f);

        float lx = mx + 14f, lw = mw - 28f, ly = cy + 14f;

        GUI.Label(new Rect(lx, ly, lw, 20f), "LAS CRIPTAS DE ÓNIX", headingStyle);
        ly += 24f;
        GUI.Label(new Rect(lx, ly, lw, 88f),
            "Hace siglos, la Academia de Ónix selló 15 cámaras subterráneas llenas de magma, muros encantados y puertas de energía arcana para resguardar las Reliquias de Oro.",
            bodyStyle);
        ly += 66f;

        GUI.Label(new Rect(lx, ly, lw, 20f), "EL MAGO APRENDIZ (IA)", headingStyle);
        ly += 24f;
        GUI.Label(new Rect(lx, ly, lw, 88f),
            "Tú encarnas al Guardián Arcano. Tu misión es entrenar a un joven aprendiz dotado de memoria mágica (Q-Learning). No puede cruzar solo: recuerda cada paso, cada castigo y cada hechizo que trazas en el suelo.",
            bodyStyle);
        ly += 76f;

        GUI.Label(new Rect(lx, ly, lw, 20f), "EL OBJETIVO", headingStyle);
        ly += 24f;
        GUI.Label(new Rect(lx, ly, lw, 56f),
            "Guíalo desde la Academia hasta el Abismo del Maestro, superando los 15 sellos y recuperando cada tesoro perdido.",
            bodyStyle);
    }

    private float DrawStepCard(float mx, float cy, float mw, string num, Color accent, Texture2D icon, string heading, string text)
    {
        float h = 82f;
        Rect r = new Rect(mx, cy, mw, h);
        DrawRect(r, ColCard);
        DrawOutline(r, ColBorderDim, 1f);
        DrawRect(new Rect(r.x, r.y, 3f, r.height), accent);

        Rect badge = new Rect(mx + 12f, cy + 12f, 24f, 24f);
        DrawRect(badge, accent);
        GUI.Label(badge, num, stepNumStyle);

        if (icon != null && Event.current.type == EventType.Repaint)
        {
            GUI.color = accent;
            GUI.DrawTexture(new Rect(mx + mw - 28f, cy + 12f, 16f, 16f), icon);
            GUI.color = Color.white;
        }

        GUIStyle hs = new GUIStyle(headingStyle);
        hs.normal.textColor = accent;
        GUI.Label(new Rect(mx + 44f, cy + 10f, mw - 78f, 20f), heading, hs);
        GUI.Label(new Rect(mx + 44f, cy + 32f, mw - 56f, 44f), text, bodyStyle);

        return cy + h + 10f;
    }

    private bool DrawTab(Rect r, string label, bool active)
    {
        bool hover = r.Contains(Event.current.mousePosition);
        if (Event.current.type == EventType.Repaint)
        {
            DrawRect(r, active ? ColCardHover : ColCard);
            DrawOutline(r, active ? ColGold : ColBorderDim, 1f);
            if (active) DrawRect(new Rect(r.x, r.y + r.height - 2f, r.width, 2f), ColGold);
        }
        GUIStyle s = new GUIStyle(tabStyle);
        s.normal.textColor = active ? ColGold : ColTextMuted;
        GUI.Label(r, label, s);
        return GUI.Button(r, GUIContent.none, invisibleBtn);
    }

    private bool DrawCloseBtn(Rect r)
    {
        bool hover = r.Contains(Event.current.mousePosition);
        if (Event.current.type == EventType.Repaint)
        {
            DrawRect(r, hover ? ColCardHover : ColCard);
            DrawOutline(r, hover ? ColGold : ColBorderDim, 1f);
        }
        GUIStyle s = new GUIStyle(tabStyle);
        s.normal.textColor = hover ? ColGold : ColText;
        GUI.Label(r, "X", s);
        return GUI.Button(r, GUIContent.none, invisibleBtn);
    }

    private Texture2D LoadIcon(string name)
    {
        Texture2D tex = Resources.Load<Texture2D>("utiliza/icons/Icons_Essential/v1.2/Icons/" + name);
        if (tex != null) tex.filterMode = FilterMode.Point;
        return tex;
    }

    private void DrawRect(Rect r, Color c)
    {
        Color prev = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = prev;
    }

    private void DrawOutline(Rect r, Color c, float t)
    {
        DrawRect(new Rect(r.x, r.y, r.width, t), c);
        DrawRect(new Rect(r.x, r.y + r.height - t, r.width, t), c);
        DrawRect(new Rect(r.x, r.y, t, r.height), c);
        DrawRect(new Rect(r.x + r.width - t, r.y, t, r.height), c);
    }
}
