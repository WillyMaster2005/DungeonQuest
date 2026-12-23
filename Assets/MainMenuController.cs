using UnityEngine;

/// <summary>Menú principal moderno estilo RPG indie con alto contraste y bordes exactos de 1-2px.</summary>
public class MainMenuController : MonoBehaviour
{
    public static bool IsMenuOpen = true;

    private Texture2D iconPlay, iconExit, iconChest, iconTrophy, iconBook;
    private GUIStyle titleStyle, subtitleStyle, bodyStyle, primaryBtnStyle, secondaryBtnStyle, infoStyle;
    private GUIStyle invisibleBtn;
    private bool stylesReady = false;

    private static readonly Color ColBackdrop  = new Color(0.03f, 0.02f, 0.06f, 0.72f);
    private static readonly Color ColPanel     = new Color(0.08f, 0.065f, 0.12f, 0.96f);
    private static readonly Color ColPlate     = new Color(0.12f, 0.10f, 0.18f, 1.00f);
    private static readonly Color ColGold      = new Color(0.96f, 0.77f, 0.32f, 1.00f);
    private static readonly Color ColGoldDim   = new Color(0.75f, 0.56f, 0.18f, 0.85f);
    private static readonly Color ColGoldHover = new Color(1.00f, 0.85f, 0.45f, 1.00f);
    private static readonly Color ColBorderDim = new Color(0.32f, 0.26f, 0.44f, 0.80f);
    private static readonly Color ColText      = new Color(0.94f, 0.92f, 0.89f, 1.00f);
    private static readonly Color ColTextMuted = new Color(0.66f, 0.63f, 0.74f, 1.00f);
    private static readonly Color ColDarkInk   = new Color(0.11f, 0.08f, 0.02f, 1.00f);

    private void Awake() { IsMenuOpen = true; Time.timeScale = 0f; }

    private void Start()
    {
        if (JuiceManager.Instance != null) JuiceManager.Instance.enabled = false;
    }

    private void InitStyles()
    {
        if (stylesReady) return;
        stylesReady = true;

        iconPlay   = LoadMenuIcon("Play");
        iconExit   = LoadMenuIcon("Exit");
        iconChest  = LoadMenuIcon("ChestTreasure");
        iconTrophy = LoadMenuIcon("Trophy");
        iconBook   = LoadMenuIcon("Book");

        titleStyle = new GUIStyle { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        titleStyle.normal.textColor = ColGold;

        subtitleStyle = new GUIStyle { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        subtitleStyle.normal.textColor = ColTextMuted;

        bodyStyle = new GUIStyle { fontSize = 13, wordWrap = true, alignment = TextAnchor.MiddleCenter };
        bodyStyle.normal.textColor = ColText;

        primaryBtnStyle = new GUIStyle { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        primaryBtnStyle.normal.textColor = ColDarkInk;

        secondaryBtnStyle = new GUIStyle { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        secondaryBtnStyle.normal.textColor = ColText;

        infoStyle = new GUIStyle { fontSize = 10, wordWrap = true, alignment = TextAnchor.MiddleCenter };
        infoStyle.normal.textColor = new Color(0.55f, 0.52f, 0.62f, 1f);

        invisibleBtn = new GUIStyle();
        invisibleBtn.normal.background = null;
        invisibleBtn.hover.background = null;
        invisibleBtn.active.background = null;
    }

    private void OnGUI()
    {
        if (!IsMenuOpen) return;
        if (TutorialLoreOverlay.IsOpen || ScoresOverlay.IsOpen) return;
        InitStyles();

        int sw = Screen.width, sh = Screen.height;
        DrawRect(new Rect(0, 0, sw, sh), ColBackdrop);

        float pw = Mathf.Min(420f, sw - 40f);
        float ph = 492f;
        float px = (sw - pw) * 0.5f;
        float py = (sh - ph) * 0.5f;

        GUI.BeginGroup(new Rect(px, py, pw, ph));

        // Tarjeta principal limpia con borde fino dorado
        DrawRect(new Rect(0, 0, pw, ph), ColPanel);
        DrawOutline(new Rect(0, 0, pw, ph), ColGoldDim, 1f);
        DrawRect(new Rect(1, 1, pw - 2f, 2f), new Color(ColGold.r, ColGold.g, ColGold.b, 0.45f));

        float mx = 26f, mw = pw - 52f, cy = 26f;

        // Encabezado con alto contraste (oro sobre oscuro)
        Rect titleRect = new Rect(mx, cy, mw, 56f);
        DrawRect(titleRect, ColPlate);
        DrawOutline(titleRect, ColGoldDim, 1f);
        if (iconChest != null && Event.current.type == EventType.Repaint)
            GUI.DrawTexture(new Rect(mx + 16f, cy + 16f, 24f, 24f), iconChest);
        if (iconTrophy != null && Event.current.type == EventType.Repaint)
            GUI.DrawTexture(new Rect(mx + mw - 40f, cy + 16f, 24f, 24f), iconTrophy);
        GUI.Label(titleRect, "DUNGEON QUEST", titleStyle);
        cy += 64f;

        // Subtítulo
        GUI.Label(new Rect(mx, cy, mw, 22f), "Mago vs Laberinto · Inteligencia Artificial", subtitleStyle);
        cy += 30f;

        // Divisor fino
        DrawRect(new Rect(mx, cy, mw, 1f), new Color(ColGoldDim.r, ColGoldDim.g, ColGoldDim.b, 0.40f));
        cy += 18f;

        // Descripción corregida
        GUI.Label(new Rect(mx, cy, mw, 86f),
            "Guía al Mago por mazmorras llenas de lava y muros.\n" +
            "Usa hechizos de Atracción y Repulsión para\n" +
            "enseñarle el camino al cofre del tesoro.\n" +
            "El agente aprende y mejora en cada intento.",
            bodyStyle);
        cy += 100f;

        // Botón primario: INICIAR MAZMORRA
        if (DrawPrimaryBtn(new Rect(mx, cy, mw, 48f), "INICIAR MAZMORRA", iconPlay))
        {
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.LevelStart);
            StartGame();
        }
        cy += 58f;

        // Botones secundarios lado a lado: TUTORIAL / SCORES
        float halfW = (mw - 8f) * 0.5f;
        if (DrawSecondaryBtn(new Rect(mx, cy, halfW, 38f), "GUÍA Y LORE", iconBook))
        {
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            TutorialLoreOverlay.Open(0);
        }
        if (DrawSecondaryBtn(new Rect(mx + halfW + 8f, cy, halfW, 38f), "SCORES", iconTrophy))
        {
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            ScoresOverlay.Open();
        }
        cy += 48f;

        // Botón secundario: SALIR DEL JUEGO
        if (DrawSecondaryBtn(new Rect(mx, cy, mw, 38f), "SALIR DEL JUEGO", iconExit))
        {
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            Application.Quit();
        }
        cy += 48f;

        // Pie
        GUI.Label(new Rect(mx, cy, mw, 20f), "Proyecto IA  ·  Q-Learning  ·  A* Warm-Start", infoStyle);

        GUI.EndGroup();
    }

    private bool DrawPrimaryBtn(Rect r, string label, Texture2D icon)
    {
        bool hover = r.Contains(Event.current.mousePosition);
        if (Event.current.type == EventType.Repaint)
        {
            DrawRect(r, hover ? ColGoldHover : ColGold);
            DrawOutline(r, new Color(0.45f, 0.32f, 0.06f, 1f), 1f);
            if (icon != null)
            {
                GUI.color = ColDarkInk;
                GUI.DrawTexture(new Rect(r.x + 22f, r.y + (r.height - 20f) * 0.5f, 20f, 20f), icon);
                GUI.color = Color.white;
            }
        }
        GUI.Label(r, label, primaryBtnStyle);
        return GUI.Button(r, GUIContent.none, invisibleBtn);
    }

    private bool DrawSecondaryBtn(Rect r, string label, Texture2D icon)
    {
        bool hover = r.Contains(Event.current.mousePosition);
        if (Event.current.type == EventType.Repaint)
        {
            DrawRect(r, hover ? new Color(0.18f, 0.14f, 0.25f, 1f) : ColPlate);
            DrawOutline(r, hover ? ColGoldDim : ColBorderDim, 1f);
            if (icon != null)
            {
                GUI.color = hover ? ColGold : ColTextMuted;
                GUI.DrawTexture(new Rect(r.x + 22f, r.y + (r.height - 18f) * 0.5f, 18f, 18f), icon);
                GUI.color = Color.white;
            }
        }
        GUIStyle s = new GUIStyle(secondaryBtnStyle);
        s.normal.textColor = hover ? ColGold : ColText;
        GUI.Label(r, label, s);
        return GUI.Button(r, GUIContent.none, invisibleBtn);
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

    private Texture2D LoadMenuIcon(string name)
    {
        Texture2D tex = Resources.Load<Texture2D>("utiliza/icons/Icons_Essential/v1.2/Icons/" + name);
        if (tex != null) tex.filterMode = FilterMode.Point;
        return tex;
    }

    private void StartGame()
    {
        IsMenuOpen = false;
        Time.timeScale = 1f;
        if (SoundManager.Instance == null) new GameObject("SoundManager").AddComponent<SoundManager>();
        if (JuiceManager.Instance != null) { JuiceManager.Instance.enabled = true; JuiceManager.Instance.ShakeCamera(0.4f, 0.08f); }
        if (GameController.Instance != null) GameController.Instance.ResetGame();
    }
}
