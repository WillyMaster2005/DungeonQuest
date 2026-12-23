using UnityEngine;

/// <summary>
/// Apartado de puntuaciones y estrellas guardadas en PlayerPrefs para los 15 niveles.
/// </summary>
public class ScoresOverlay : MonoBehaviour
{
    public static bool IsOpen = false;

    private Vector2 scrollPos = Vector2.zero;
    private bool confirmReset = false;
    private Texture2D iconTrophy, iconPlay, iconRestart;
    private GUIStyle titleStyle, statStyle, rowNameStyle, rowScoreStyle, starStyle, btnStyle, smallBtnStyle, invisibleBtn;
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
    private static readonly Color ColAttract   = new Color(0.18f, 0.84f, 0.45f, 1.00f);
    private static readonly Color ColRepel     = new Color(1.00f, 0.30f, 0.36f, 1.00f);
    private static readonly Color ColDarkInk   = new Color(0.11f, 0.08f, 0.02f, 1.00f);

    public static void Open()
    {
        EnsureInstance();
        IsOpen = true;
    }

    public static void Close()
    {
        IsOpen = false;
    }

    private static void EnsureInstance()
    {
        if (FindFirstObjectByType<ScoresOverlay>() == null)
        {
            var go = new GameObject("ScoresOverlay");
            go.AddComponent<ScoresOverlay>();
        }
    }

    private void InitStyles()
    {
        if (stylesReady) return;
        stylesReady = true;

        iconTrophy  = LoadIcon("Trophy");
        iconPlay    = LoadIcon("Play");
        iconRestart = LoadIcon("Restart");

        titleStyle = new GUIStyle { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
        titleStyle.normal.textColor = ColGold;

        statStyle = new GUIStyle { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        statStyle.normal.textColor = ColText;

        rowNameStyle = new GUIStyle { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };
        rowNameStyle.normal.textColor = ColText;

        rowScoreStyle = new GUIStyle { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
        rowScoreStyle.normal.textColor = ColTextMuted;

        starStyle = new GUIStyle { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        starStyle.normal.textColor = ColGold;

        btnStyle = new GUIStyle { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        btnStyle.normal.textColor = ColDarkInk;

        smallBtnStyle = new GUIStyle { fontSize = 10, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        smallBtnStyle.normal.textColor = ColText;

        invisibleBtn = new GUIStyle();
        invisibleBtn.normal.background = null;
        invisibleBtn.hover.background = null;
        invisibleBtn.active.background = null;
    }

    private void OnGUI()
    {
        if (!IsOpen) return;
        InitStyles();

        GUI.depth = -100;

        int sw = Screen.width, sh = Screen.height;
        DrawRect(new Rect(0, 0, sw, sh), ColBackdrop);

        float pw = Mathf.Min(500f, sw - 40f);
        float ph = Mathf.Min(500f, sh - 40f);
        float px = (sw - pw) * 0.5f;
        float py = (sh - ph) * 0.5f;

        GUI.BeginGroup(new Rect(px, py, pw, ph));

        DrawRect(new Rect(0, 0, pw, ph), ColPanel);
        DrawOutline(new Rect(0, 0, pw, ph), ColGoldDim, 1f);
        DrawRect(new Rect(1, 1, pw - 2f, 2f), new Color(ColGold.r, ColGold.g, ColGold.b, 0.45f));

        float mx = 20f, mw = pw - 40f, cy = 16f;

        // Encabezado
        if (iconTrophy != null && Event.current.type == EventType.Repaint)
        {
            GUI.color = ColGold;
            GUI.DrawTexture(new Rect(mx, cy + 4f, 20f, 20f), iconTrophy);
            GUI.color = Color.white;
        }
        GUI.Label(new Rect(mx + 28f, cy, mw - 60f, 28f), "TABLA DE SCORES", titleStyle);
        if (DrawCloseBtn(new Rect(mx + mw - 26f, cy + 2f, 26f, 24f)))
        {
            confirmReset = false;
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            Close();
        }
        cy += 36f;

        GameController gc = GameController.Instance;
        int totalLevels = (gc != null && gc.levelDefinitions != null && gc.levelDefinitions.Length > 0)
            ? gc.levelDefinitions.Length : 15;

        int totalStars = 0;
        int totalScore = 0;
        int completedCount = 0;
        for (int i = 0; i < totalLevels; i++)
        {
            int st = gc != null ? gc.GetBestStars(i) : 0;
            int sc = gc != null ? gc.GetBestScore(i) : 0;
            totalStars += st;
            totalScore += sc;
            if (st > 0) completedCount++;
        }

        // Resumen superior (3 tarjetas)
        float cardW = (mw - 12f) / 3f;
        DrawSummaryCard(new Rect(mx, cy, cardW, 42f), "ESTRELLAS", $"★ {totalStars} / {totalLevels * 3}", ColGold);
        DrawSummaryCard(new Rect(mx + cardW + 6f, cy, cardW, 42f), "SCORE TOTAL", $"{totalScore:N0} pts", ColAttract);
        DrawSummaryCard(new Rect(mx + (cardW + 6f) * 2f, cy, cardW, 42f), "COMPLETADOS", $"{completedCount} / {totalLevels}", ColText);
        cy += 52f;

        // Lista con scroll de los 15 niveles
        float listH = ph - cy - 62f;
        Rect viewRect = new Rect(mx, cy, mw, listH);
        float rowH = 32f;
        float rowGap = 4f;
        Rect contentRect = new Rect(0, 0, mw - 18f, totalLevels * (rowH + rowGap));

        DrawRect(viewRect, new Color(0.055f, 0.043f, 0.082f, 0.90f));
        DrawOutline(viewRect, ColBorderDim, 1f);

        scrollPos = GUI.BeginScrollView(viewRect, scrollPos, contentRect);
        for (int i = 0; i < totalLevels; i++)
        {
            float ry = i * (rowH + rowGap) + 2f;
            float rw = mw - 22f;
            Rect r = new Rect(2f, ry, rw, rowH);

            int st = gc != null ? gc.GetBestStars(i) : 0;
            int sc = gc != null ? gc.GetBestScore(i) : 0;
            string lvlName = (gc != null && gc.levelDefinitions != null && i < gc.levelDefinitions.Length && gc.levelDefinitions[i] != null)
                ? gc.levelDefinitions[i].displayName
                : $"Nivel {i + 1}";

            bool hover = r.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                DrawRect(r, hover ? ColCardHover : ColCard);
                DrawOutline(r, st == 3 ? ColGoldDim : ColBorderDim, 1f);
                if (st > 0) DrawRect(new Rect(r.x, r.y, 3f, r.height), st == 3 ? ColGold : ColAttract);
            }

            GUI.Label(new Rect(r.x + 10f, r.y, 175f, r.height), $"{i + 1:00}. {lvlName}", rowNameStyle);

            GUIStyle stStyle = new GUIStyle(starStyle);
            stStyle.normal.textColor = st > 0 ? ColGold : ColTextMuted;
            GUI.Label(new Rect(r.x + 188f, r.y, 64f, r.height), FormatStars(st), stStyle);

            GUIStyle scStyle = new GUIStyle(rowScoreStyle);
            scStyle.normal.textColor = sc > 0 ? ColText : ColTextMuted;
            GUI.Label(new Rect(r.x + 252f, r.y, 82f, r.height), sc > 0 ? $"{sc:N0} pts" : "—", scStyle);

            Rect playBtn = new Rect(r.x + r.width - 58f, r.y + 5f, 52f, 22f);
            bool pHover = playBtn.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                DrawRect(playBtn, pHover ? ColGold : new Color(0.20f, 0.16f, 0.28f, 1f));
                DrawOutline(playBtn, pHover ? ColGold : ColBorderDim, 1f);
            }
            GUIStyle ps = new GUIStyle(smallBtnStyle);
            ps.normal.textColor = pHover ? ColDarkInk : ColText;
            GUI.Label(playBtn, "Jugar", ps);
            if (GUI.Button(playBtn, GUIContent.none, invisibleBtn) && gc != null)
            {
                if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.LevelStart);
                confirmReset = false;
                Close();
                if (MainMenuController.IsMenuOpen)
                {
                    MainMenuController.IsMenuOpen = false;
                    Time.timeScale = 1f;
                    if (JuiceManager.Instance != null) JuiceManager.Instance.enabled = true;
                }
                gc.currentLevelIndex = i;
                gc.LoadCurrentLevel();
            }
        }
        GUI.EndScrollView();

        // Botones inferiores
        float footerY = ph - 48f;
        float resetW = 148f;
        Rect resetRect = new Rect(mx, footerY, resetW, 34f);
        bool rHover = resetRect.Contains(Event.current.mousePosition);
        if (Event.current.type == EventType.Repaint)
        {
            DrawRect(resetRect, confirmReset ? new Color(0.45f, 0.12f, 0.14f, 1f) : (rHover ? ColCardHover : ColCard));
            DrawOutline(resetRect, confirmReset ? ColRepel : ColBorderDim, 1f);
            if (iconRestart != null)
            {
                GUI.color = confirmReset ? ColRepel : ColTextMuted;
                GUI.DrawTexture(new Rect(resetRect.x + 10f, resetRect.y + 9f, 14f, 14f), iconRestart);
                GUI.color = Color.white;
            }
        }
        GUIStyle rs = new GUIStyle(smallBtnStyle);
        rs.normal.textColor = confirmReset ? ColRepel : ColTextMuted;
        GUI.Label(new Rect(resetRect.x + 18f, resetRect.y, resetRect.width - 20f, resetRect.height),
            confirmReset ? "¿Seguro? Confirmar" : "Borrar récords", rs);
        if (GUI.Button(resetRect, GUIContent.none, invisibleBtn))
        {
            if (confirmReset && gc != null)
            {
                ResetAllRecords(gc, totalLevels);
                confirmReset = false;
                if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.SpellClear);
            }
            else
            {
                confirmReset = true;
                if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            }
        }

        Rect closeRect = new Rect(mx + resetW + 10f, footerY, mw - resetW - 10f, 34f);
        bool cHover = closeRect.Contains(Event.current.mousePosition);
        if (Event.current.type == EventType.Repaint)
        {
            DrawRect(closeRect, cHover ? new Color(1f, 0.85f, 0.45f, 1f) : ColGold);
            DrawOutline(closeRect, new Color(0.45f, 0.32f, 0.06f, 1f), 1f);
            if (iconPlay != null)
            {
                GUI.color = ColDarkInk;
                GUI.DrawTexture(new Rect(closeRect.x + 18f, closeRect.y + 8f, 16f, 16f), iconPlay);
                GUI.color = Color.white;
            }
        }
        GUI.Label(closeRect, "CERRAR", btnStyle);
        if (GUI.Button(closeRect, GUIContent.none, invisibleBtn))
        {
            confirmReset = false;
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            Close();
        }

        GUI.EndGroup();
    }

    private void ResetAllRecords(GameController gc, int totalLevels)
    {
        for (int i = 0; i < totalLevels; i++)
        {
            string id = (gc.levelDefinitions != null && i < gc.levelDefinitions.Length && gc.levelDefinitions[i] != null)
                ? gc.levelDefinitions[i].id : $"level_{i:00}";
            PlayerPrefs.DeleteKey($"DQ_Stars_{id}");
            PlayerPrefs.DeleteKey($"DQ_Score_{id}");
        }
        PlayerPrefs.Save();
    }

    private void DrawSummaryCard(Rect r, string label, string value, Color valueCol)
    {
        DrawRect(r, ColCard);
        DrawOutline(r, ColBorderDim, 1f);
        GUIStyle ls = new GUIStyle(smallBtnStyle); ls.fontSize = 9; ls.normal.textColor = ColTextMuted;
        GUI.Label(new Rect(r.x, r.y + 4f, r.width, 14f), label, ls);
        GUIStyle vs = new GUIStyle(statStyle); vs.fontSize = 13; vs.normal.textColor = valueCol;
        GUI.Label(new Rect(r.x, r.y + 18f, r.width, 20f), value, vs);
    }

    private bool DrawCloseBtn(Rect r)
    {
        bool hover = r.Contains(Event.current.mousePosition);
        if (Event.current.type == EventType.Repaint)
        {
            DrawRect(r, hover ? ColCardHover : ColCard);
            DrawOutline(r, hover ? ColGold : ColBorderDim, 1f);
        }
        GUIStyle s = new GUIStyle(statStyle);
        s.normal.textColor = hover ? ColGold : ColText;
        GUI.Label(r, "X", s);
        return GUI.Button(r, GUIContent.none, invisibleBtn);
    }

    private string FormatStars(int count)
    {
        count = Mathf.Clamp(count, 0, 3);
        return new string('★', count) + new string('☆', 3 - count);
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
