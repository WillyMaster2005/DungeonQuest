using UnityEngine;
using UnityEngine.UIElements;

/// <summary>Menú principal basado en UI Toolkit (pixel art 9-slice + banner + transiciones suaves).</summary>
public class MainMenuController : MonoBehaviour
{
    public static bool IsMenuOpen = true;

    private VisualElement menuLayer;
    private VisualElement cardEl;
    private Label progressLabel;
    private bool built = false;

    private void Awake() { IsMenuOpen = true; Time.timeScale = 0f; }

    private void Start()
    {
        if (JuiceManager.Instance != null) JuiceManager.Instance.enabled = false;
        BuildMenu();
    }

    private void BuildMenu()
    {
        if (built) return;
        built = true;

        var host = DungeonUIToolkitRoot.Ensure();
        PixelUITheme.EnsureLoaded();
        menuLayer = host.MenuLayer;
        menuLayer.Clear();

        cardEl = new VisualElement();
        cardEl.AddToClassList("dq-panel");
        cardEl.AddToClassList("dq-menu-card");
        DungeonUIToolkitRoot.SetBg(cardEl, PixelUITheme.PanelFrameTex);
        menuLayer.Add(cardEl);

        // Banner dorado de cinta
        var banner = new VisualElement();
        banner.AddToClassList("dq-menu-banner");
        DungeonUIToolkitRoot.SetBg(banner, PixelUITheme.BannerTex);
        banner.Add(DungeonUIToolkitRoot.MakeIcon(PixelUITheme.LoadEssentialIcon("ChestTreasure"), "dq-star-lg"));
        var title = new Label("DUNGEON QUEST");
        title.AddToClassList("dq-menu-title");
        banner.Add(title);
        banner.Add(DungeonUIToolkitRoot.MakeIcon(PixelUITheme.LoadEssentialIcon("Trophy"), "dq-star-lg"));
        cardEl.Add(banner);

        var sub = new Label("Mago vs Laberinto · Inteligencia Artificial");
        sub.AddToClassList("dq-menu-subtitle");
        cardEl.Add(sub);

        // Placa de progreso global
        var pill = new VisualElement();
        pill.AddToClassList("dq-card");
        pill.AddToClassList("dq-progress-pill");
        DungeonUIToolkitRoot.SetBg(pill, PixelUITheme.CardFrameTex);
        var pStar = DungeonUIToolkitRoot.MakeIcon(PixelUITheme.StarFullTex, "dq-star-md");
        pStar.style.marginRight = 6;
        pill.Add(pStar);
        progressLabel = new Label("0 / 45 estrellas · 0 / 15 mapas");
        progressLabel.AddToClassList("dq-level-meta");
        progressLabel.style.marginRight = 0;
        pill.Add(progressLabel);
        cardEl.Add(pill);

        cardEl.Add(DungeonUIToolkitRoot.MakeOrnateDivider());

        // Descripción en placa
        var descCard = new VisualElement();
        descCard.AddToClassList("dq-card");
        descCard.AddToClassList("dq-menu-desc-card");
        DungeonUIToolkitRoot.SetBg(descCard, PixelUITheme.CardFrameTex);
        var desc = new Label(
            "Guía al Mago por 15 mazmorras llenas de lava y muros.\n" +
            "Usa hechizos de Atracción y Repulsión para\n" +
            "enseñarle el camino al cofre del tesoro.\n" +
            "¡Domina el Q-Learning y consigue las 3 estrellas!");
        desc.AddToClassList("dq-menu-desc");
        descCard.Add(desc);
        cardEl.Add(descCard);

        // Botón primario dorado
        var playBtn = MakeButton("INICIAR MAZMORRA", PixelUITheme.LoadEssentialIcon("Play"), true, () =>
        {
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.LevelStart);
            StartGame();
        });
        playBtn.AddToClassList("dq-menu-primary-btn");
        cardEl.Add(playBtn);

        // Botones secundarios lado a lado
        var secRow = new VisualElement();
        secRow.AddToClassList("dq-row");
        cardEl.Add(secRow);

        var loreBtn = MakeButton("GUÍA Y LORE", PixelUITheme.LoadEssentialIcon("Book"), false, () =>
        {
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            TutorialLoreOverlay.Open(0);
        });
        loreBtn.AddToClassList("dq-menu-sec-btn");
        loreBtn.style.marginRight = 8;
        secRow.Add(loreBtn);

        var scoresBtn = MakeButton("SCORES", PixelUITheme.LoadEssentialIcon("Trophy"), false, () =>
        {
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            ScoresOverlay.Open();
        });
        scoresBtn.AddToClassList("dq-menu-sec-btn");
        secRow.Add(scoresBtn);

        // Salir
        var exitBtn = MakeButton("SALIR DEL JUEGO", PixelUITheme.LoadEssentialIcon("Exit"), false, () =>
        {
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            Application.Quit();
        });
        exitBtn.AddToClassList("dq-menu-exit-btn");
        cardEl.Add(exitBtn);

        var footer = new Label("Proyecto IA · Q-Learning · Música 8-bit · [N] Pista · [M] Silencio");
        footer.AddToClassList("dq-menu-footer");
        cardEl.Add(footer);
    }

    private void Update()
    {
        if (!built) BuildMenu();
        if (menuLayer == null) return;

        bool visible = IsMenuOpen && !TutorialLoreOverlay.IsOpen && !ScoresOverlay.IsOpen;
        DungeonUIToolkitRoot.SetOverlayVisible(menuLayer, cardEl, visible);
        if (!visible) return;

        var gc = GameController.Instance;
        int totalLevels = (gc != null && gc.levelDefinitions != null && gc.levelDefinitions.Length > 0)
            ? gc.levelDefinitions.Length : 15;
        int totalStars = gc != null ? gc.GetTotalStars() : 0;
        int completed = gc != null ? gc.GetCompletedLevelCount() : 0;
        progressLabel.text = $"{totalStars} / {totalLevels * 3} estrellas  ·  {completed} / {totalLevels} mapas";
        progressLabel.style.color = totalStars > 0 ? PixelUITheme.GoldBright : PixelUITheme.MutedText;
    }

    private Button MakeButton(string text, Texture2D iconTex, bool isGold, System.Action onClick)
    {
        var btn = new Button(onClick);
        btn.AddToClassList("dq-btn");
        if (isGold) btn.AddToClassList("dq-btn-gold");
        DungeonUIToolkitRoot.SetBg(btn, isGold ? PixelUITheme.ButtonGoldTex : PixelUITheme.ButtonDarkTex);

        var ic = DungeonUIToolkitRoot.MakeIcon(iconTex, "dq-spell-icon", isGold ? PixelUITheme.DarkInk : PixelUITheme.Parchment);
        ic.style.width = isGold ? 18 : 15;
        ic.style.height = isGold ? 18 : 15;
        ic.style.marginRight = 8;
        btn.Add(ic);

        var lbl = new Label(text);
        lbl.AddToClassList(isGold ? "dq-btn-gold-label" : "dq-btn-dark-label");
        lbl.pickingMode = PickingMode.Ignore;
        btn.Add(lbl);
        DungeonUIToolkitRoot.AttachHoverSfx(btn);
        return btn;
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
