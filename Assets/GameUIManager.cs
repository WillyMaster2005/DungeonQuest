using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>HUD moderno estilo RPG indie con bordes nítidos de 1-2px, iconos visibles y buen contraste.</summary>
public class GameUIManager : MonoBehaviour
{
    private GameController controller;

    // Iconos pixel art cargados desde Resources (Icons_Essential)
    private Texture2D iconAttract, iconRepel, iconWall, iconPortal, iconClear;
    private Texture2D iconEye, iconPolicy, iconRestart, iconHome, iconPlay, iconTrophy;
    private Texture2D iconBattery, iconLocked, iconUnlocked, iconSpeakerOn, iconSpeakerMute, iconInfo;
    private bool isMuted = false;

    // Estilos
    private GUIStyle titleStyle, sectionStyle, labelStyle, labelRightStyle, levelNameStyle;
    private GUIStyle btnLabelStyle, badgeStyle, statusStyle, smallCenterStyle;
    private GUIStyle invisibleBtn;
    private bool stylesReady = false;

    // Paleta moderna de mazmorra oscura
    private static readonly Color ColBg         = new Color(0.075f, 0.060f, 0.110f, 0.94f); // #130F1C
    private static readonly Color ColCard       = new Color(0.115f, 0.095f, 0.165f, 0.96f); // #1D182A
    private static readonly Color ColCardHover  = new Color(0.165f, 0.135f, 0.235f, 1.00f); // #2A223C
    private static readonly Color ColCardActive = new Color(0.195f, 0.155f, 0.275f, 1.00f);
    private static readonly Color ColBorderGold = new Color(0.78f,  0.60f,  0.20f,  0.85f); // #C79933
    private static readonly Color ColBorderDim  = new Color(0.32f,  0.26f,  0.42f,  0.70f);
    private static readonly Color ColText       = new Color(0.94f,  0.92f,  0.89f,  1.00f); // #F0EBE3
    private static readonly Color ColTextMuted  = new Color(0.65f,  0.62f,  0.72f,  1.00f);
    private static readonly Color ColGold       = new Color(0.96f,  0.77f,  0.32f,  1.00f); // #F5C451

    private static readonly Color ColAttract = new Color(0.18f, 0.84f, 0.45f, 1f);
    private static readonly Color ColRepel   = new Color(1.00f, 0.30f, 0.36f, 1f);
    private static readonly Color ColWall    = new Color(0.22f, 0.74f, 0.97f, 1f);
    private static readonly Color ColPortal  = new Color(0.98f, 0.80f, 0.15f, 1f);
    private static readonly Color ColClear   = new Color(0.78f, 0.82f, 0.88f, 1f);
    private static readonly Color ColArcane  = new Color(0.74f, 0.46f, 1.00f, 1f);

    private void Start() { controller = FindFirstObjectByType<GameController>(); }

    private void InitStyles()
    {
        if (stylesReady) return;
        stylesReady = true;

        iconAttract     = LoadEssentialIcon("Lightbulb", "Key");
        iconRepel       = LoadEssentialIcon("Skull", "Skull");
        iconWall        = LoadEssentialIcon("Hammer", "PotionRed");
        iconPortal      = LoadEssentialIcon("ChestTreasure", "ChestTreasure");
        iconClear       = LoadEssentialIcon("Trashbin", "Restart");
        iconEye         = LoadEssentialIcon("Eye", null);
        iconPolicy      = LoadEssentialIcon("MagnifyingGlass", null);
        iconRestart     = LoadEssentialIcon("Restart", "Restart");
        iconHome        = LoadEssentialIcon("Home", "Home");
        iconPlay        = LoadEssentialIcon("Play", "Play");
        iconTrophy      = LoadEssentialIcon("Trophy", "ChestTreasure");
        iconBattery     = LoadEssentialIcon("Battery", null);
        iconLocked      = LoadEssentialIcon("Locked", null);
        iconUnlocked    = LoadEssentialIcon("Unlocked", null);
        iconSpeakerOn   = LoadEssentialIcon("SpeakerOn", null);
        iconSpeakerMute = LoadEssentialIcon("SpeakerMute", null);
        iconInfo        = LoadEssentialIcon("Info", null);

        titleStyle = new GUIStyle { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
        titleStyle.normal.textColor = ColGold;

        sectionStyle = new GUIStyle { fontSize = 10, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
        sectionStyle.normal.textColor = ColTextMuted;

        labelStyle = new GUIStyle { fontSize = 11, alignment = TextAnchor.MiddleLeft };
        labelStyle.normal.textColor = ColText;

        labelRightStyle = new GUIStyle { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
        labelRightStyle.normal.textColor = ColText;

        levelNameStyle = new GUIStyle { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };
        levelNameStyle.normal.textColor = ColText;

        btnLabelStyle = new GUIStyle { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
        btnLabelStyle.normal.textColor = ColText;

        badgeStyle = new GUIStyle { fontSize = 9, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
        badgeStyle.normal.textColor = ColTextMuted;

        smallCenterStyle = new GUIStyle { fontSize = 10, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        smallCenterStyle.normal.textColor = ColText;

        statusStyle = new GUIStyle { fontSize = 11, fontStyle = FontStyle.Bold, wordWrap = true, alignment = TextAnchor.MiddleCenter };
        statusStyle.normal.textColor = ColText;

        invisibleBtn = new GUIStyle();
        invisibleBtn.normal.background = null;
        invisibleBtn.hover.background = null;
        invisibleBtn.active.background = null;
    }

    private void OnGUI()
    {
        if (controller == null) return;
        if (MainMenuController.IsMenuOpen) return;
        InitStyles();

        float panelX = 14f;
        float panelY = 14f;
        float panelW = 248f;
        float panelH = Screen.height - 28f;

        GUI.BeginGroup(new Rect(panelX, panelY, panelW, panelH));

        // Panel principal limpio con borde fino dorado
        DrawRect(new Rect(0, 0, panelW, panelH), ColBg);
        DrawOutline(new Rect(0, 0, panelW, panelH), ColBorderGold, 1f);
        DrawRect(new Rect(1, 1, panelW - 2f, 2f), new Color(ColGold.r, ColGold.g, ColGold.b, 0.35f));

        float mx = 12f;
        float mw = panelW - 24f;
        float cy = 12f;

        // ── Encabezado ───────────────────────────────────────────────────
        GUI.Label(new Rect(mx, cy, mw - 84f, 24f), "DUNGEON QUEST", titleStyle);
        if (DrawIconSquareBtn(new Rect(mx + mw - 78f, cy, 24f, 24f), iconTrophy, ColGold))
        {
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            ScoresOverlay.Open();
        }
        if (DrawIconSquareBtn(new Rect(mx + mw - 51f, cy, 24f, 24f), iconInfo, ColGold))
        {
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            TutorialLoreOverlay.Open(0);
        }
        if (DrawIconSquareBtn(new Rect(mx + mw - 24f, cy, 24f, 24f), isMuted ? iconSpeakerMute : iconSpeakerOn, isMuted ? ColRepel : ColText))
        {
            isMuted = !isMuted;
            AudioListener.volume = isMuted ? 0f : 1f;
            if (!isMuted && SoundManager.Instance != null)
                SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
        }
        cy += 26f;
        DrawDivider(mx, cy, mw);
        cy += 8f;

        // ── Selector de nivel ────────────────────────────────────────────
        string lvlName = string.IsNullOrEmpty(controller.nextSceneName)
            ? controller.GetCurrentLevelDisplayName()
            : SceneManager.GetActiveScene().name;
        int totalLvls = (controller.levelDefinitions != null && controller.levelDefinitions.Length > 0)
            ? controller.levelDefinitions.Length : 1;

        Rect lvlCard = new Rect(mx, cy, mw, 40f);
        DrawRect(lvlCard, ColCard);
        DrawOutline(lvlCard, ColBorderDim, 1f);
        int bestStars = controller.GetBestStars(controller.currentLevelIndex);
        string starsTxt = FormatStars(bestStars);
        GUI.Label(new Rect(mx + 8f, cy + 4f, mw - 66f, 14f), $"NIVEL {controller.currentLevelIndex + 1}/{totalLvls}  ·  {starsTxt}", sectionStyle);
        GUI.Label(new Rect(mx + 8f, cy + 17f, mw - 66f, 18f), lvlName, levelNameStyle);

        if (string.IsNullOrEmpty(controller.nextSceneName) && DungeonLevelBuilder.Instance != null)
        {
            if (DrawTextSquareBtn(new Rect(mx + mw - 54f, cy + 8f, 22f, 24f), "<"))
            {
                if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
                controller.LoadPreviousLevel();
            }
            if (DrawTextSquareBtn(new Rect(mx + mw - 28f, cy + 8f, 22f, 24f), ">"))
            {
                if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
                controller.LoadNextLevel();
            }
        }
        cy += 44f;

        // ── Energía / Vida del mago ──────────────────────────────────────
        float pct = controller.maxBattery > 0 ? Mathf.Clamp01((float)controller.currentBattery / controller.maxBattery) : 0f;
        Color hpCol = Color.Lerp(ColRepel, ColAttract, pct);

        if (iconBattery != null && Event.current.type == EventType.Repaint)
        {
            GUI.color = hpCol;
            GUI.DrawTexture(new Rect(mx, cy + 1f, 14f, 14f), iconBattery);
            GUI.color = Color.white;
        }
        GUI.Label(new Rect(mx + 19f, cy, 100f, 16f), "Energía", labelStyle);
        GUI.Label(new Rect(mx, cy, mw, 16f), $"{controller.currentBattery} / {controller.maxBattery}", labelRightStyle);
        cy += 19f;

        Rect barOuter = new Rect(mx, cy, mw, 8f);
        DrawRect(barOuter, new Color(0.05f, 0.04f, 0.08f, 1f));
        DrawOutline(barOuter, ColBorderDim, 1f);
        if (pct > 0f)
            DrawRect(new Rect(barOuter.x + 1f, barOuter.y + 1f, (barOuter.width - 2f) * pct, barOuter.height - 2f), hpCol);
        cy += 13f;

        // ── Sección Hechizos ─────────────────────────────────────────────
        GUI.Label(new Rect(mx, cy, mw, 14f), "HECHIZOS", sectionStyle);
        cy += 15f;
        DrawDivider(mx, cy, mw);
        cy += 5f;

        cy = DrawToolBtn(mx, cy, mw, "Atracción", "Q +", GameController.PlayerTool.GreenPaint, ColAttract, iconAttract);
        cy = DrawToolBtn(mx, cy, mw, "Repulsión", "Q -", GameController.PlayerTool.RedPaint,   ColRepel,   iconRepel);
        cy = DrawToolBtn(mx, cy, mw, "Barricada", "MURO", GameController.PlayerTool.Obstacle,  ColWall,    iconWall);
        cy = DrawToolBtn(mx, cy, mw, "Portal",    "META", GameController.PlayerTool.MoveTarget, ColPortal, iconPortal);
        cy = DrawToolBtn(mx, cy, mw, "Disipar",   "BORRA", GameController.PlayerTool.Clear,    ColClear,   iconClear);

        cy += 2f;

        // ── Toggles de Visualización IA (lado a lado) ────────────────────
        GUI.Label(new Rect(mx, cy, mw, 14f), "VISUALIZACIÓN IA", sectionStyle);
        cy += 15f;
        DrawDivider(mx, cy, mw);
        cy += 5f;

        float halfW = (mw - 6f) * 0.5f;
        if (DrawToggleBtn(new Rect(mx, cy, halfW, 28f), "Visión", iconEye, GridVisualizer.arcaneVisionActive, ColArcane))
        {
            GridVisualizer.ToggleArcaneVision();
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.SpellCast);
        }
        if (DrawToggleBtn(new Rect(mx + halfW + 6f, cy, halfW, 28f), "Política Q", iconPolicy, GridVisualizer.policyArrowsActive, ColGold))
        {
            GridVisualizer.TogglePolicyArrows();
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
        }
        cy += 32f;

        // ── Telemetría compacta ──────────────────────────────────────────
        if (controller.qlAgent != null)
        {
            Rect statRect = new Rect(mx, cy, mw, 26f);
            DrawRect(statRect, ColCard);
            DrawOutline(statRect, ColBorderDim, 1f);

            GUI.Label(new Rect(mx + 8f, cy, 128f, 26f), $"ε={controller.qlAgent.GetExplorationRate():F2} · ★ {controller.GetTotalStars()}/{totalLvls * 3}", labelStyle);

            Texture2D lockIcon = controller.laserActive ? iconLocked : iconUnlocked;
            Color laserCol = controller.laserActive ? ColWall : ColAttract;
            if (lockIcon != null && Event.current.type == EventType.Repaint)
            {
                GUI.color = laserCol;
                GUI.DrawTexture(new Rect(mx + mw - 78f, cy + 6f, 14f, 14f), lockIcon);
                GUI.color = Color.white;
            }
            GUIStyle ls = new GUIStyle(badgeStyle);
            ls.normal.textColor = laserCol;
            GUI.Label(new Rect(mx + mw - 64f, cy, 56f, 26f), controller.laserActive ? "Láser ON" : "Láser OFF", ls);
            cy += 30f;
        }

        // ── Botones de control (lado a lado) ─────────────────────────────
        if (DrawActionBtn(new Rect(mx, cy, halfW, 28f), "Reiniciar", iconRestart, ColText))
        {
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            controller.ResetGame();
        }
        if (DrawActionBtn(new Rect(mx + halfW + 6f, cy, halfW, 28f), "Menú", iconHome, ColText))
        {
            MainMenuController.IsMenuOpen = true;
            Time.timeScale = 0f;
            if (JuiceManager.Instance != null) JuiceManager.Instance.enabled = false;
        }
        cy += 34f;

        // ── Tarjeta de estado ────────────────────────────────────────────
        if (controller.victoryAchieved)
        {
            Rect box = new Rect(mx, cy, mw, 98f);
            DrawRect(box, new Color(0.10f, 0.22f, 0.14f, 0.97f));
            DrawOutline(box, ColAttract, 1f);

            string earnedStars = FormatStars(controller.lastStarsEarned);
            GUIStyle starBig = new GUIStyle(smallCenterStyle);
            starBig.fontSize = 15;
            starBig.normal.textColor = ColGold;
            GUI.Label(new Rect(mx + 6f, cy + 5f, mw - 12f, 22f), earnedStars, starBig);

            GUIStyle vs = new GUIStyle(statusStyle);
            vs.normal.textColor = controller.lastWasNewRecord ? ColGold : ColAttract;
            GUI.Label(new Rect(mx + 6f, cy + 25f, mw - 12f, 18f),
                controller.lastWasNewRecord ? $"¡RÉCORD!  {controller.lastScore} pts" : $"Puntuación: {controller.lastScore} pts", vs);

            GUIStyle cmp = new GUIStyle(sectionStyle);
            cmp.alignment = TextAnchor.MiddleCenter;
            cmp.normal.textColor = ColText;
            GUI.Label(new Rect(mx + 6f, cy + 43f, mw - 12f, 16f),
                $"Pasos: {controller.lastStepsUsed} (A*: {controller.lastOptimalPar}) · Hechizos: {controller.spellsUsedThisLevel}", cmp);

            if (DrawActionBtn(new Rect(mx + 10f, cy + 63f, mw - 20f, 26f), "Siguiente Nivel", iconPlay, ColGold))
            {
                if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.LevelStart);
                controller.NextLevel();
            }
        }
        else if (controller.unit != null && controller.unit.waitingForStart)
        {
            Rect box = new Rect(mx, cy, mw, 48f);
            DrawRect(box, new Color(0.22f, 0.17f, 0.06f, 0.92f));
            DrawOutline(box, ColGold, 1f);
            GUIStyle ws = new GUIStyle(statusStyle); ws.normal.textColor = ColGold;
            GUI.Label(box, "Guía al mago con hechizos\ny presiona [ESPACIO]", ws);
        }
        else if (controller.currentBattery <= 0)
        {
            Rect box = new Rect(mx, cy, mw, 48f);
            DrawRect(box, new Color(0.26f, 0.08f, 0.10f, 0.95f));
            DrawOutline(box, ColRepel, 1f);
            GUIStyle ds = new GUIStyle(statusStyle); ds.normal.textColor = ColRepel;
            GUI.Label(box, "Energía agotada\nReiniciando intento...", ds);
        }
        else
        {
            Rect box = new Rect(mx, cy, mw, 44f);
            DrawRect(box, ColCard);
            DrawOutline(box, ColBorderDim, 1f);
            GUIStyle es = new GUIStyle(statusStyle); es.normal.textColor = ColTextMuted;
            GUI.Label(box, "Explorando mazmorra...\nUsa hechizos para guiarlo", es);
        }

        GUI.EndGroup();
    }

    // ── Componentes de UI nítidos (orden correcto: fondo -> borde -> icono -> texto -> botón invisible) ──

    private float DrawToolBtn(float mx, float cy, float mw, string label, string badge, GameController.PlayerTool tool, Color accent, Texture2D icon)
    {
        float h = 27f;
        Rect r = new Rect(mx, cy, mw, h);
        bool active = controller.activeTool == tool;
        bool hover = r.Contains(Event.current.mousePosition);

        if (Event.current.type == EventType.Repaint)
        {
            DrawRect(r, active ? ColCardActive : (hover ? ColCardHover : ColCard));
            DrawOutline(r, active ? accent : ColBorderDim, 1f);
            if (active)
                DrawRect(new Rect(r.x, r.y, 3f, r.height), accent);

            if (icon != null)
            {
                GUI.color = active ? accent : (hover ? Color.white : new Color(0.85f, 0.85f, 0.90f, 0.9f));
                GUI.DrawTexture(new Rect(r.x + 10f, r.y + (r.height - 16f) * 0.5f, 16f, 16f), icon);
                GUI.color = Color.white;
            }
        }

        GUIStyle ls = new GUIStyle(btnLabelStyle);
        ls.normal.textColor = active ? accent : ColText;
        GUI.Label(new Rect(r.x + 32f, r.y, r.width - 78f, r.height), label, ls);

        GUIStyle bs = new GUIStyle(badgeStyle);
        bs.normal.textColor = active ? new Color(accent.r, accent.g, accent.b, 0.9f) : ColTextMuted;
        GUI.Label(new Rect(r.x + r.width - 52f, r.y, 44f, r.height), badge, bs);

        if (GUI.Button(r, GUIContent.none, invisibleBtn))
        {
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.SpellCast);
            controller.activeTool = tool;
        }
        return cy + h + 5f;
    }

    private bool DrawToggleBtn(Rect r, string label, Texture2D icon, bool active, Color accent)
    {
        bool hover = r.Contains(Event.current.mousePosition);
        if (Event.current.type == EventType.Repaint)
        {
            DrawRect(r, active ? ColCardActive : (hover ? ColCardHover : ColCard));
            DrawOutline(r, active ? accent : ColBorderDim, 1f);
            if (active) DrawRect(new Rect(r.x, r.y + r.height - 2f, r.width, 2f), accent);

            if (icon != null)
            {
                GUI.color = active ? accent : ColTextMuted;
                GUI.DrawTexture(new Rect(r.x + 8f, r.y + (r.height - 14f) * 0.5f, 14f, 14f), icon);
                GUI.color = Color.white;
            }
        }

        GUIStyle ls = new GUIStyle(btnLabelStyle);
        ls.fontSize = 10;
        ls.normal.textColor = active ? accent : ColTextMuted;
        GUI.Label(new Rect(r.x + 26f, r.y, r.width - 30f, r.height), label, ls);
        return GUI.Button(r, GUIContent.none, invisibleBtn);
    }

    private bool DrawActionBtn(Rect r, string label, Texture2D icon, Color textCol)
    {
        bool hover = r.Contains(Event.current.mousePosition);
        if (Event.current.type == EventType.Repaint)
        {
            DrawRect(r, hover ? ColCardHover : ColCard);
            DrawOutline(r, hover ? ColBorderGold : ColBorderDim, 1f);
            if (icon != null)
            {
                GUI.color = hover ? ColGold : textCol;
                GUI.DrawTexture(new Rect(r.x + 10f, r.y + (r.height - 14f) * 0.5f, 14f, 14f), icon);
                GUI.color = Color.white;
            }
        }

        GUIStyle ls = new GUIStyle(btnLabelStyle);
        ls.alignment = TextAnchor.MiddleCenter;
        ls.normal.textColor = hover ? ColGold : textCol;
        GUI.Label(new Rect(r.x + (icon != null ? 14f : 0f), r.y, r.width - (icon != null ? 14f : 0f), r.height), label, ls);
        return GUI.Button(r, GUIContent.none, invisibleBtn);
    }

    private bool DrawIconSquareBtn(Rect r, Texture2D icon, Color tint)
    {
        bool hover = r.Contains(Event.current.mousePosition);
        if (Event.current.type == EventType.Repaint)
        {
            DrawRect(r, hover ? ColCardHover : ColCard);
            DrawOutline(r, hover ? ColBorderGold : ColBorderDim, 1f);
            if (icon != null)
            {
                GUI.color = tint;
                GUI.DrawTexture(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, r.height - 8f), icon);
                GUI.color = Color.white;
            }
        }
        return GUI.Button(r, GUIContent.none, invisibleBtn);
    }

    private bool DrawTextSquareBtn(Rect r, string label)
    {
        bool hover = r.Contains(Event.current.mousePosition);
        if (Event.current.type == EventType.Repaint)
        {
            DrawRect(r, hover ? ColCardHover : ColCard);
            DrawOutline(r, hover ? ColBorderGold : ColBorderDim, 1f);
        }
        GUIStyle s = new GUIStyle(smallCenterStyle);
        s.normal.textColor = hover ? ColGold : ColText;
        GUI.Label(r, label, s);
        return GUI.Button(r, GUIContent.none, invisibleBtn);
    }

    private string FormatStars(int count)
    {
        count = Mathf.Clamp(count, 0, 3);
        return new string('★', count) + new string('☆', 3 - count);
    }

    private void DrawDivider(float x, float y, float w)
    {
        DrawRect(new Rect(x, y, w, 1f), new Color(ColBorderGold.r, ColBorderGold.g, ColBorderGold.b, 0.35f));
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

    private Texture2D LoadEssentialIcon(string resourceName, string fallbackSpriteIcon)
    {
        Texture2D tex = Resources.Load<Texture2D>("utiliza/icons/Icons_Essential/v1.2/Icons/" + resourceName);
        if (tex != null)
        {
            tex.filterMode = FilterMode.Point;
            return tex;
        }
        if (!string.IsNullOrEmpty(fallbackSpriteIcon))
            return LoadIcon(fallbackSpriteIcon);
        return null;
    }

    private Texture2D LoadIcon(string name)
    {
        string path = Application.dataPath + "/Sprites/Icons/" + name + ".png";
        if (!System.IO.File.Exists(path)) return null;
        byte[] bytes = System.IO.File.ReadAllBytes(path);
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        if (!tex.LoadImage(bytes)) return null;
        return tex;
    }
}
