using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Tabla de Scores basada en UI Toolkit con resumen global, scroll suave,
/// estrellas pixel art reales, salto directo a cada nivel y borrado en 2 clics.
/// </summary>
public class ScoresOverlay : MonoBehaviour
{
    public static bool IsOpen = false;

    private VisualElement scoresLayer;
    private VisualElement cardEl;
    private ScrollView listScroll;
    private Label totalStarsLbl, totalScoreLbl, completedLbl, resetLbl;
    private Button resetBtn;
    private bool confirmReset = false;
    private bool built = false;
    private bool needsRefresh = true;

    public static void Open()
    {
        var inst = EnsureInstance();
        inst.confirmReset = false;
        inst.needsRefresh = true;
        IsOpen = true;
    }

    public static void Close()
    {
        IsOpen = false;
    }

    private static ScoresOverlay EnsureInstance()
    {
        var existing = FindFirstObjectByType<ScoresOverlay>();
        if (existing == null)
        {
            var go = new GameObject("ScoresOverlay");
            existing = go.AddComponent<ScoresOverlay>();
        }
        existing.BuildScores();
        return existing;
    }

    private void Start()
    {
        BuildScores();
    }

    private void BuildScores()
    {
        if (built) return;
        built = true;

        var host = DungeonUIToolkitRoot.Ensure();
        PixelUITheme.EnsureLoaded();
        scoresLayer = host.ScoresLayer;
        scoresLayer.Clear();

        cardEl = new VisualElement();
        cardEl.AddToClassList("dq-panel");
        cardEl.AddToClassList("dq-scores-card");
        DungeonUIToolkitRoot.SetBg(cardEl, PixelUITheme.PanelFrameTex);
        scoresLayer.Add(cardEl);

        // Banner dorado + botón X
        var bannerRow = new VisualElement();
        bannerRow.AddToClassList("dq-scores-banner-row");
        cardEl.Add(bannerRow);

        var banner = new VisualElement();
        banner.AddToClassList("dq-scores-banner");
        DungeonUIToolkitRoot.SetBg(banner, PixelUITheme.BannerTex);
        banner.Add(DungeonUIToolkitRoot.MakeIcon(PixelUITheme.LoadEssentialIcon("Trophy"), "dq-star-md"));
        var title = new Label("TABLA DE SCORES");
        title.AddToClassList("dq-scores-title");
        banner.Add(title);
        bannerRow.Add(banner);

        var closeX = new Button(() =>
        {
            confirmReset = false;
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            Close();
        });
        closeX.AddToClassList("dq-btn");
        closeX.AddToClassList("dq-btn-square");
        DungeonUIToolkitRoot.SetBg(closeX, PixelUITheme.ButtonDarkTex);
        closeX.Add(DungeonUIToolkitRoot.MakeIcon(PixelUITheme.IconCrossTex, "dq-spell-icon"));
        DungeonUIToolkitRoot.AttachHoverSfx(closeX);
        bannerRow.Add(closeX);

        // Resumen superior (3 placas)
        var summaryRow = new VisualElement();
        summaryRow.AddToClassList("dq-summary-row");
        cardEl.Add(summaryRow);

        totalStarsLbl = MakeSummaryCard(summaryRow, "ESTRELLAS", PixelUITheme.GoldBright, true, 6);
        totalScoreLbl = MakeSummaryCard(summaryRow, "SCORE TOTAL", PixelUITheme.ColAttract, false, 6);
        completedLbl  = MakeSummaryCard(summaryRow, "COMPLETADOS", PixelUITheme.Parchment, false, 0);

        // Lista con scroll nativo de UI Toolkit
        listScroll = new ScrollView(ScrollViewMode.Vertical);
        listScroll.AddToClassList("dq-scores-scroll");
        cardEl.Add(listScroll);

        // Pie: Borrar récords + Cerrar
        var footer = new VisualElement();
        footer.AddToClassList("dq-scores-footer");
        cardEl.Add(footer);

        resetBtn = new Button(OnResetClicked);
        resetBtn.AddToClassList("dq-btn");
        resetBtn.AddToClassList("dq-scores-reset-btn");
        DungeonUIToolkitRoot.SetBg(resetBtn, PixelUITheme.ButtonDarkTex);
        var rIc = DungeonUIToolkitRoot.MakeIcon(PixelUITheme.LoadEssentialIcon("Restart"), "dq-spell-icon", PixelUITheme.MutedText);
        rIc.style.width = 13;
        rIc.style.height = 13;
        rIc.style.marginRight = 6;
        resetBtn.Add(rIc);
        resetLbl = new Label("Borrar récords");
        resetLbl.AddToClassList("dq-btn-dark-label");
        resetLbl.style.color = PixelUITheme.MutedText;
        resetBtn.Add(resetLbl);
        DungeonUIToolkitRoot.AttachHoverSfx(resetBtn);
        footer.Add(resetBtn);

        var closeBtn = new Button(() =>
        {
            confirmReset = false;
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            Close();
        });
        closeBtn.AddToClassList("dq-btn");
        closeBtn.AddToClassList("dq-btn-gold");
        closeBtn.AddToClassList("dq-scores-close-btn");
        DungeonUIToolkitRoot.SetBg(closeBtn, PixelUITheme.ButtonGoldTex);
        var closeLbl = new Label("CERRAR");
        closeLbl.AddToClassList("dq-btn-gold-label");
        closeBtn.Add(closeLbl);
        DungeonUIToolkitRoot.AttachHoverSfx(closeBtn);
        footer.Add(closeBtn);
    }

    private void Update()
    {
        if (!built) BuildScores();
        DungeonUIToolkitRoot.SetOverlayVisible(scoresLayer, cardEl, IsOpen);
        if (IsOpen && needsRefresh)
        {
            RefreshList();
            needsRefresh = false;
        }
    }

    private void RefreshList()
    {
        if (listScroll == null) return;
        listScroll.Clear();

        var gc = GameController.Instance;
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

            string lvlName = (gc != null && gc.levelDefinitions != null && i < gc.levelDefinitions.Length && gc.levelDefinitions[i] != null)
                ? gc.levelDefinitions[i].displayName
                : $"Nivel {i + 1}";

            var row = new VisualElement();
            row.AddToClassList("dq-card");
            row.AddToClassList("dq-score-row");
            DungeonUIToolkitRoot.SetBg(row, PixelUITheme.CardFrameTex,
                st == 3 ? new Color(1.20f, 1.09f, 0.85f, 1f) : Color.white);

            if (st > 0)
            {
                var strip = new VisualElement();
                strip.style.position = Position.Absolute;
                strip.style.left = 2;
                strip.style.top = 4;
                strip.style.bottom = 4;
                strip.style.width = 3;
                strip.style.backgroundColor = st == 3 ? PixelUITheme.GoldBright : PixelUITheme.ColAttract;
                row.Add(strip);
            }

            var nameLbl = new Label($"{i + 1:00}. {lvlName}");
            nameLbl.AddToClassList("dq-score-row-name");
            if (st == 3) nameLbl.style.color = PixelUITheme.GoldBright;
            row.Add(nameLbl);

            var starBox = new VisualElement();
            var stars = DungeonUIToolkitRoot.CreateStarRow(starBox, "dq-star-md");
            DungeonUIToolkitRoot.UpdateStarRow(stars, st);
            row.Add(starBox);

            var ptsLbl = new Label(sc > 0 ? $"{sc:N0} pts" : "—");
            ptsLbl.AddToClassList("dq-score-row-pts");
            if (sc > 0) ptsLbl.style.color = PixelUITheme.Parchment;
            row.Add(ptsLbl);

            int levelIndex = i;
            var playBtn = new Button(() =>
            {
                if (gc == null) return;
                if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.LevelStart);
                confirmReset = false;
                Close();
                if (MainMenuController.IsMenuOpen)
                {
                    MainMenuController.IsMenuOpen = false;
                    Time.timeScale = 1f;
                    if (JuiceManager.Instance != null) JuiceManager.Instance.enabled = true;
                }
                gc.currentLevelIndex = levelIndex;
                gc.LoadCurrentLevel();
            });
            playBtn.AddToClassList("dq-btn");
            playBtn.AddToClassList("dq-score-play-btn");
            if (st == 3)
            {
                playBtn.AddToClassList("dq-btn-gold");
                DungeonUIToolkitRoot.SetBg(playBtn, PixelUITheme.ButtonGoldTex);
            }
            else
            {
                DungeonUIToolkitRoot.SetBg(playBtn, PixelUITheme.ButtonDarkTex);
            }
            var pLbl = new Label("Jugar ▶");
            pLbl.AddToClassList(st == 3 ? "dq-btn-gold-label" : "dq-btn-dark-label");
            pLbl.style.fontSize = 10;
            playBtn.Add(pLbl);
            DungeonUIToolkitRoot.AttachHoverSfx(playBtn);
            row.Add(playBtn);

            listScroll.Add(row);
        }

        totalStarsLbl.text = $"{totalStars} / {totalLevels * 3}";
        totalScoreLbl.text = $"{totalScore:N0} pts";
        completedLbl.text  = $"{completedCount} / {totalLevels}";

        resetLbl.text = confirmReset ? "¿Seguro? Confirmar" : "Borrar récords";
        resetLbl.style.color = confirmReset ? PixelUITheme.ColRepel : PixelUITheme.MutedText;
        resetBtn.style.unityBackgroundImageTintColor = confirmReset ? new Color(1.45f, 0.78f, 0.80f, 1f) : Color.white;
    }

    private void OnResetClicked()
    {
        var gc = GameController.Instance;
        if (confirmReset && gc != null)
        {
            int totalLevels = (gc.levelDefinitions != null && gc.levelDefinitions.Length > 0)
                ? gc.levelDefinitions.Length : 15;
            for (int i = 0; i < totalLevels; i++)
            {
                string id = (gc.levelDefinitions != null && i < gc.levelDefinitions.Length && gc.levelDefinitions[i] != null)
                    ? gc.levelDefinitions[i].id : $"level_{i:00}";
                PlayerPrefs.DeleteKey($"DQ_Stars_{id}");
                PlayerPrefs.DeleteKey($"DQ_Score_{id}");
            }
            PlayerPrefs.Save();
            confirmReset = false;
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.SpellClear);
        }
        else
        {
            confirmReset = true;
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
        }
        needsRefresh = true;
    }

    private Label MakeSummaryCard(VisualElement parent, string label, Color valColor, bool showStar, float marginRight)
    {
        var box = new VisualElement();
        box.AddToClassList("dq-card");
        box.AddToClassList("dq-summary-card");
        box.style.marginRight = marginRight;
        DungeonUIToolkitRoot.SetBg(box, PixelUITheme.CardFrameTex);

        var lbl = new Label(label);
        lbl.AddToClassList("dq-summary-lbl");
        box.Add(lbl);

        var valRow = new VisualElement();
        valRow.AddToClassList("dq-row");
        if (showStar)
        {
            var st = DungeonUIToolkitRoot.MakeIcon(PixelUITheme.StarFullTex, "dq-star-sm");
            st.style.marginRight = 4;
            valRow.Add(st);
        }
        var val = new Label("0");
        val.AddToClassList("dq-summary-val");
        val.style.color = valColor;
        valRow.Add(val);
        box.Add(valRow);

        parent.Add(box);
        return val;
    }
}
