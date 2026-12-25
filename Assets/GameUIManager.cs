using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// HUD en partida basado en UI Toolkit (pixel art 9-slice + transiciones modernas suaves).
/// </summary>
public class GameUIManager : MonoBehaviour
{
    private GameController controller;
    private VisualElement hudShell;
    private bool built = false;

    // Referencias cacheadas para actualización reactiva sin recrear nada
    private VisualElement muteIcon;
    private Label levelMetaLabel, levelNameLabel;
    private VisualElement[] levelStars;
    private VisualElement energyIcon, energyFill;
    private Label energyValueLabel, tipLabel, starsTotalLabel, epsilonLabel, laserLabel;
    private VisualElement laserIcon;
    private VisualElement visionToggleIcon, policyToggleIcon;
    private Label visionToggleLabel, policyToggleLabel;
    private Button visionBtn, policyBtn;
    private Button undoBtn, hintBtn, speedBtn;
    private Label undoLabel, speedLabel;
    private VisualElement statusCard, statusStarsContainer, nextBtnRow, countdownWrap, countdownFill;
    private VisualElement[] victoryStars;
    private Label statusTitleLabel, statusSubLabel, countdownPauseLbl;
    private Button nextLevelBtn, countdownPauseBtn;

    private readonly Dictionary<GameController.PlayerTool, SpellBtnRefs> spellButtons = new Dictionary<GameController.PlayerTool, SpellBtnRefs>();
    private Texture2D iconSpeakerOn, iconSpeakerMute, iconLocked, iconUnlocked;

    private struct SpellBtnRefs
    {
        public Button button;
        public VisualElement accentBar;
        public VisualElement slotBox;
        public VisualElement icon;
        public Label label;
        public VisualElement keycap;
        public Label keyLabel;
        public Color accentColor;
    }

    private void Start()
    {
        controller = FindAnyObjectByType<GameController>();
        SoundManager.OnTrackChanged += HandleTrackChanged;
        BuildHud();
    }

    private void OnDestroy()
    {
        SoundManager.OnTrackChanged -= HandleTrackChanged;
    }

    private void HandleTrackChanged(string trackName)
    {
        DungeonUIToolkitRoot.ShowToast($"♪ {trackName}", 2.4f);
    }

    private void BuildHud()
    {
        if (built) return;
        built = true;

        var host = DungeonUIToolkitRoot.Ensure();
        PixelUITheme.EnsureLoaded();

        iconSpeakerOn   = PixelUITheme.LoadEssentialIcon("SpeakerOn");
        iconSpeakerMute = PixelUITheme.LoadEssentialIcon("SpeakerMute");
        iconLocked      = PixelUITheme.LoadEssentialIcon("Locked");
        iconUnlocked    = PixelUITheme.LoadEssentialIcon("Unlocked");

        host.HudLayer.Clear();

        hudShell = new VisualElement();
        hudShell.AddToClassList("dq-panel");
        hudShell.AddToClassList("dq-hud-shell");
        DungeonUIToolkitRoot.SetBg(hudShell, PixelUITheme.PanelFrameTex);
        host.HudLayer.Add(hudShell);

        var topGroup = new VisualElement();
        topGroup.AddToClassList("dq-hud-top");
        hudShell.Add(topGroup);

        // ── Banner de título + 3 botones rápidos ─────────────────────────
        var headerRow = new VisualElement();
        headerRow.AddToClassList("dq-row");
        topGroup.Add(headerRow);

        var banner = new VisualElement();
        banner.AddToClassList("dq-banner");
        DungeonUIToolkitRoot.SetBg(banner, PixelUITheme.BannerTex);
        var titleLbl = new Label("DUNGEON QUEST");
        titleLbl.AddToClassList("dq-banner-title");
        banner.Add(titleLbl);
        headerRow.Add(banner);

        var scoresBtn = MakeSquareIconButton(PixelUITheme.LoadEssentialIcon("Trophy"), PixelUITheme.GoldBright, () =>
        {
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            ScoresOverlay.Open();
        });
        headerRow.Add(scoresBtn);

        var infoBtn = MakeSquareIconButton(PixelUITheme.LoadEssentialIcon("Info"), PixelUITheme.ColArcane, () =>
        {
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            TutorialLoreOverlay.Open(0);
        });
        headerRow.Add(infoBtn);

        var muteBtn = new Button(() => SoundManager.ToggleMute());
        muteBtn.AddToClassList("dq-btn");
        muteBtn.AddToClassList("dq-btn-square");
        DungeonUIToolkitRoot.SetBg(muteBtn, PixelUITheme.ButtonDarkTex);
        muteIcon = DungeonUIToolkitRoot.MakeIcon(iconSpeakerOn, "dq-spell-icon", PixelUITheme.Parchment);
        muteBtn.Add(muteIcon);
        headerRow.Add(muteBtn);

        // ── Placa de Nivel + estrellas pixel art + < / > ─────────────────
        var lvlCard = new VisualElement();
        lvlCard.AddToClassList("dq-card");
        lvlCard.AddToClassList("dq-level-card");
        DungeonUIToolkitRoot.SetBg(lvlCard, PixelUITheme.CardFrameTex);
        topGroup.Add(lvlCard);

        var lvlInfo = new VisualElement();
        lvlInfo.style.flexGrow = 1;
        lvlInfo.style.overflow = Overflow.Hidden;
        lvlCard.Add(lvlInfo);

        var lvlMetaRow = new VisualElement();
        lvlMetaRow.AddToClassList("dq-row");
        lvlInfo.Add(lvlMetaRow);

        levelMetaLabel = new Label("NV. 1/15");
        levelMetaLabel.AddToClassList("dq-level-meta");
        lvlMetaRow.Add(levelMetaLabel);

        var starHolder = new VisualElement();
        levelStars = DungeonUIToolkitRoot.CreateStarRow(starHolder, "dq-star-sm");
        lvlMetaRow.Add(starHolder);

        levelNameLabel = new Label("Academia");
        levelNameLabel.AddToClassList("dq-level-name");
        lvlInfo.Add(levelNameLabel);

        var navRow = new VisualElement();
        navRow.AddToClassList("dq-row");
        lvlCard.Add(navRow);

        var prevBtn = MakeNavButton("<", () =>
        {
            if (controller == null) return;
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            controller.LoadPreviousLevel();
        });
        var nextBtn = MakeNavButton(">", () =>
        {
            if (controller == null) return;
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            controller.LoadNextLevel();
        });
        navRow.Add(prevBtn);
        navRow.Add(nextBtn);

        // ── Barra de Energía animada ──────────────────────────────────────
        var energyWrap = new VisualElement();
        energyWrap.AddToClassList("dq-energy-wrap");
        topGroup.Add(energyWrap);

        var energyHeader = new VisualElement();
        energyHeader.AddToClassList("dq-row-between");
        energyHeader.style.marginBottom = 3;
        energyWrap.Add(energyHeader);

        var energyLeft = new VisualElement();
        energyLeft.AddToClassList("dq-row");
        energyIcon = DungeonUIToolkitRoot.MakeIcon(PixelUITheme.EnergyTex, "dq-spell-icon", PixelUITheme.ColAttract);
        energyIcon.style.width = 12;
        energyIcon.style.height = 14;
        energyIcon.style.marginRight = 4;
        energyLeft.Add(energyIcon);

        var energyLbl = new Label("Energía");
        energyLbl.AddToClassList("dq-spell-name");
        energyLbl.style.fontSize = 11;
        energyLeft.Add(energyLbl);
        energyHeader.Add(energyLeft);

        energyValueLabel = new Label("100/100");
        energyValueLabel.AddToClassList("dq-level-meta");
        energyValueLabel.style.marginRight = 0;
        energyHeader.Add(energyValueLabel);

        var track = new VisualElement();
        track.AddToClassList("dq-energy-track");
        energyFill = new VisualElement();
        energyFill.AddToClassList("dq-energy-fill");
        energyFill.style.width = Length.Percent(100);
        track.Add(energyFill);

        var gloss = new VisualElement();
        gloss.AddToClassList("dq-energy-gloss");
        gloss.pickingMode = PickingMode.Ignore;
        track.Add(gloss);

        var frame = new VisualElement();
        frame.AddToClassList("dq-energy-frame");
        frame.pickingMode = PickingMode.Ignore;
        DungeonUIToolkitRoot.SetBg(frame, PixelUITheme.BarFrameTex, new Color(0.92f, 0.85f, 0.72f, 1f));
        track.Add(frame);
        energyWrap.Add(track);

        // ── Sección Hechizos ─────────────────────────────────────────────
        var spellsTitle = new Label("HECHIZOS");
        spellsTitle.AddToClassList("dq-section-label");
        topGroup.Add(spellsTitle);
        topGroup.Add(DungeonUIToolkitRoot.MakeOrnateDivider());

        AddSpellButton(topGroup, "Atracción", "1", GameController.PlayerTool.GreenPaint, PixelUITheme.ColAttract, PixelUITheme.LoadEssentialIcon("Lightbulb"));
        AddSpellButton(topGroup, "Repulsión", "2", GameController.PlayerTool.RedPaint,   PixelUITheme.ColRepel,   PixelUITheme.LoadEssentialIcon("Skull"));
        AddSpellButton(topGroup, "Barricada", "3", GameController.PlayerTool.Obstacle,   PixelUITheme.ColWall,    PixelUITheme.LoadEssentialIcon("Hammer"));
        AddSpellButton(topGroup, "Portal",    "4", GameController.PlayerTool.MoveTarget, PixelUITheme.ColPortal,  PixelUITheme.LoadEssentialIcon("ChestTreasure"));
        AddSpellButton(topGroup, "Disipar",   "5", GameController.PlayerTool.Clear,      PixelUITheme.ColClear,   PixelUITheme.LoadEssentialIcon("Trashbin"));

        tipLabel = new Label("Arrastra para atraer al mago");
        tipLabel.AddToClassList("dq-tip");
        topGroup.Add(tipLabel);

        // ── Sección Visualización IA ─────────────────────────────────────
        var iaTitle = new Label("VISUALIZACIÓN IA");
        iaTitle.AddToClassList("dq-section-label");
        topGroup.Add(iaTitle);
        topGroup.Add(DungeonUIToolkitRoot.MakeOrnateDivider());

        var toggleRow = new VisualElement();
        toggleRow.AddToClassList("dq-row");
        topGroup.Add(toggleRow);

        visionBtn = MakeToggleButton("Visión [V]", out visionToggleIcon, out visionToggleLabel, () =>
        {
            GridVisualizer.ToggleArcaneVision();
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.SpellCast);
        });
        visionBtn.style.marginRight = 5;
        toggleRow.Add(visionBtn);

        policyBtn = MakeToggleButton("Política [P]", out policyToggleIcon, out policyToggleLabel, () =>
        {
            GridVisualizer.TogglePolicyArrows();
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
        });
        toggleRow.Add(policyBtn);

        // ── Utilidades rápidas: Deshacer / Pista / Velocidad ────────────
        var utilRow = new VisualElement();
        utilRow.AddToClassList("dq-util-row");
        topGroup.Add(utilRow);

        undoBtn = MakeUtilButton("↩ [Z]", out undoLabel, () =>
        {
            if (controller != null) controller.UndoLastSpell();
        });
        undoBtn.style.marginRight = 4;
        utilRow.Add(undoBtn);

        hintBtn = MakeUtilButton("✦ Pista [H]", out _, () =>
        {
            if (controller != null) controller.TriggerHint();
        });
        hintBtn.style.marginRight = 4;
        utilRow.Add(hintBtn);

        speedBtn = MakeUtilButton("1x [F]", out speedLabel, () =>
        {
            if (controller != null) controller.ToggleSpeedMultiplier();
        });
        utilRow.Add(speedBtn);

        // ── Telemetría ───────────────────────────────────────────────────
        var teleCard = new VisualElement();
        teleCard.AddToClassList("dq-card");
        teleCard.AddToClassList("dq-telemetry-card");
        DungeonUIToolkitRoot.SetBg(teleCard, PixelUITheme.CardFrameTex);
        topGroup.Add(teleCard);

        var teleStars = new VisualElement();
        teleStars.AddToClassList("dq-row");
        teleStars.Add(DungeonUIToolkitRoot.MakeIcon(PixelUITheme.StarFullTex, "dq-star-sm"));
        starsTotalLabel = new Label("0/45");
        starsTotalLabel.AddToClassList("dq-level-meta");
        teleStars.Add(starsTotalLabel);
        teleCard.Add(teleStars);

        epsilonLabel = new Label("ε 1.00");
        epsilonLabel.AddToClassList("dq-tip");
        epsilonLabel.style.marginTop = 0;
        epsilonLabel.style.marginBottom = 0;
        teleCard.Add(epsilonLabel);

        var teleLaser = new VisualElement();
        teleLaser.AddToClassList("dq-row");
        laserIcon = DungeonUIToolkitRoot.MakeIcon(iconLocked, "dq-spell-icon", PixelUITheme.ColWall);
        laserIcon.style.width = 13;
        laserIcon.style.height = 13;
        laserIcon.style.marginRight = 4;
        teleLaser.Add(laserIcon);
        laserLabel = new Label("Láser ON");
        laserLabel.AddToClassList("dq-btn-dark-label");
        laserLabel.style.fontSize = 10;
        teleLaser.Add(laserLabel);
        teleCard.Add(teleLaser);

        // ── Botones Reiniciar / Menú ─────────────────────────────────────
        var actionsRow = new VisualElement();
        actionsRow.AddToClassList("dq-actions-row");
        topGroup.Add(actionsRow);

        var resetBtn = MakeActionButton("Reiniciar [R]", PixelUITheme.LoadEssentialIcon("Restart"), () =>
        {
            if (controller == null) return;
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            controller.ResetGame();
        });
        resetBtn.style.marginRight = 5;
        actionsRow.Add(resetBtn);

        var menuBtn = MakeActionButton("Menú", PixelUITheme.LoadEssentialIcon("Home"), () =>
        {
            MainMenuController.IsMenuOpen = true;
            Time.timeScale = 0f;
            if (JuiceManager.Instance != null) JuiceManager.Instance.enabled = false;
        });
        actionsRow.Add(menuBtn);

        // ── Tarjeta inferior de Estado / Victoria ────────────────────────
        statusCard = new VisualElement();
        statusCard.AddToClassList("dq-card");
        statusCard.AddToClassList("dq-status-card");
        DungeonUIToolkitRoot.SetBg(statusCard, PixelUITheme.CardFrameTex);
        hudShell.Add(statusCard);

        statusStarsContainer = new VisualElement();
        statusStarsContainer.style.marginBottom = 4;
        victoryStars = DungeonUIToolkitRoot.CreateStarRow(statusStarsContainer, "dq-star-lg");
        statusCard.Add(statusStarsContainer);

        statusTitleLabel = new Label("Guía al mago con hechizos\ny pulsa [ESPACIO]");
        statusTitleLabel.AddToClassList("dq-status-text");
        statusCard.Add(statusTitleLabel);

        statusSubLabel = new Label("");
        statusSubLabel.AddToClassList("dq-tip");
        statusSubLabel.style.marginTop = 2;
        statusSubLabel.style.color = PixelUITheme.Parchment;
        statusCard.Add(statusSubLabel);

        nextBtnRow = new VisualElement();
        nextBtnRow.style.width = Length.Percent(100);
        nextBtnRow.style.marginTop = 6;
        statusCard.Add(nextBtnRow);

        nextLevelBtn = new Button(() =>
        {
            if (controller == null) return;
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.LevelStart);
            controller.NextLevel();
        });
        nextLevelBtn.AddToClassList("dq-btn");
        nextLevelBtn.AddToClassList("dq-btn-gold");
        nextLevelBtn.style.height = 28;
        DungeonUIToolkitRoot.SetBg(nextLevelBtn, PixelUITheme.ButtonGoldTex);
        var nextLbl = new Label("Siguiente Nivel ▶");
        nextLbl.AddToClassList("dq-btn-gold-label");
        nextLbl.style.fontSize = 11;
        nextLevelBtn.Add(nextLbl);
        DungeonUIToolkitRoot.AttachHoverSfx(nextLevelBtn);
        nextBtnRow.Add(nextLevelBtn);

        countdownWrap = new VisualElement();
        countdownWrap.AddToClassList("dq-countdown-wrap");
        var cdTrack = new VisualElement();
        cdTrack.AddToClassList("dq-countdown-track");
        countdownFill = new VisualElement();
        countdownFill.AddToClassList("dq-countdown-fill");
        cdTrack.Add(countdownFill);
        countdownWrap.Add(cdTrack);

        countdownPauseBtn = new Button(() =>
        {
            if (controller != null) controller.ToggleVictoryCountdownPause();
        });
        countdownPauseBtn.AddToClassList("dq-btn");
        countdownPauseBtn.AddToClassList("dq-countdown-pause-btn");
        DungeonUIToolkitRoot.SetBg(countdownPauseBtn, PixelUITheme.ButtonDarkTex);
        countdownPauseLbl = new Label("Pausa");
        countdownPauseLbl.AddToClassList("dq-util-label");
        countdownPauseLbl.style.fontSize = 9;
        countdownPauseLbl.pickingMode = PickingMode.Ignore;
        countdownPauseBtn.Add(countdownPauseLbl);
        DungeonUIToolkitRoot.AttachHoverSfx(countdownPauseBtn);
        countdownWrap.Add(countdownPauseBtn);
        statusCard.Add(countdownWrap);
    }

    private void Update()
    {
        if (!built) BuildHud();
        if (controller == null) controller = FindFirstObjectByType<GameController>();
        if (controller == null || hudShell == null) return;

        bool showHud = !MainMenuController.IsMenuOpen;
        DungeonUIToolkitRoot.SetLayerVisible(hudShell, showHud);
        if (!showHud) return;

        // Audio mute icon
        DungeonUIToolkitRoot.SetBg(muteIcon, SoundManager.IsMuted ? iconSpeakerMute : iconSpeakerOn,
            SoundManager.IsMuted ? PixelUITheme.ColRepel : PixelUITheme.Parchment);

        // Nivel y estrellas
        int totalLvls = (controller.levelDefinitions != null && controller.levelDefinitions.Length > 0)
            ? controller.levelDefinitions.Length : 15;
        levelMetaLabel.text = $"NV. {controller.currentLevelIndex + 1}/{totalLvls}";
        levelNameLabel.text = string.IsNullOrEmpty(controller.nextSceneName)
            ? controller.GetCurrentLevelDisplayName()
            : SceneManager.GetActiveScene().name;
        DungeonUIToolkitRoot.UpdateStarRow(levelStars, controller.GetBestStars(controller.currentLevelIndex));

        // Energía
        float pct = controller.maxBattery > 0 ? Mathf.Clamp01((float)controller.currentBattery / controller.maxBattery) : 0f;
        Color hpCol = Color.Lerp(PixelUITheme.ColRepel, PixelUITheme.ColAttract, pct);
        energyFill.style.width = Length.Percent(pct * 100f);
        energyFill.style.backgroundColor = hpCol;
        energyIcon.style.unityBackgroundImageTintColor = hpCol;
        energyValueLabel.text = $"{controller.currentBattery}/{controller.maxBattery}";
        energyValueLabel.style.color = hpCol;

        // Hechizo activo
        foreach (var kv in spellButtons)
        {
            bool active = controller.activeTool == kv.Key;
            var r = kv.Value;
            r.accentBar.style.opacity = active ? 1f : 0f;
            r.button.style.borderTopColor    = active ? r.accentColor : Color.clear;
            r.button.style.borderBottomColor = active ? r.accentColor : Color.clear;
            r.button.style.borderLeftColor   = active ? r.accentColor : Color.clear;
            r.button.style.borderRightColor  = active ? r.accentColor : Color.clear;
            r.button.style.borderTopWidth    = active ? 1 : 0;
            r.button.style.borderBottomWidth = active ? 1 : 0;
            r.button.style.borderLeftWidth   = active ? 1 : 0;
            r.button.style.borderRightWidth  = active ? 1 : 0;
            r.slotBox.style.unityBackgroundImageTintColor = active ? Color.Lerp(r.accentColor, Color.white, 0.4f) : new Color(0.55f, 0.50f, 0.65f, 1f);
            r.icon.style.unityBackgroundImageTintColor = active ? r.accentColor : new Color(0.88f, 0.88f, 0.92f, 0.95f);
            r.label.style.color = active ? r.accentColor : PixelUITheme.Parchment;
            r.keycap.style.unityBackgroundImageTintColor = active ? new Color(1.30f, 1.18f, 0.85f, 1f) : Color.white;
            r.keyLabel.style.color = active ? PixelUITheme.GoldBright : PixelUITheme.Parchment;
        }
        tipLabel.text = GetToolHint(controller.activeTool);

        // Toggles IA
        UpdateToggleVisual(visionBtn, visionToggleIcon, visionToggleLabel, GridVisualizer.arcaneVisionActive, PixelUITheme.ColArcane);
        UpdateToggleVisual(policyBtn, policyToggleIcon, policyToggleLabel, GridVisualizer.policyArrowsActive, PixelUITheme.GoldBright);

        // Utilidades: Deshacer / Velocidad
        if (undoBtn != null && undoLabel != null)
        {
            bool canUndo = controller.CanUndo;
            undoBtn.style.opacity = canUndo ? 1f : 0.45f;
            undoLabel.text = canUndo ? $"↩ ({controller.UndoCount}) [Z]" : "↩ [Z]";
        }
        if (speedBtn != null && speedLabel != null)
        {
            bool fast = controller.speedMultiplier > 1.5f;
            speedLabel.text = fast ? "⚡ 2x [F]" : "1x [F]";
            speedLabel.style.color = fast ? PixelUITheme.GoldBright : PixelUITheme.Parchment;
            SetBorderColor(speedBtn, fast ? PixelUITheme.GoldBright : Color.clear);
            speedBtn.style.borderTopWidth = fast ? 1 : 0;
            speedBtn.style.borderBottomWidth = fast ? 1 : 0;
            speedBtn.style.borderLeftWidth = fast ? 1 : 0;
            speedBtn.style.borderRightWidth = fast ? 1 : 0;
        }

        // Telemetría
        starsTotalLabel.text = $"{controller.GetTotalStars()}/{totalLvls * 3}";
        if (controller.qlAgent != null)
            epsilonLabel.text = $"ε {controller.qlAgent.GetExplorationRate():F2}";

        Color laserCol = controller.laserActive ? PixelUITheme.ColWall : PixelUITheme.ColAttract;
        DungeonUIToolkitRoot.SetBg(laserIcon, controller.laserActive ? iconLocked : iconUnlocked, laserCol);
        laserLabel.text = controller.laserActive ? "Láser ON" : "Láser OFF";
        laserLabel.style.color = laserCol;

        // Tarjeta de estado / Victoria
        if (controller.victoryAchieved)
        {
            statusStarsContainer.style.display = DisplayStyle.Flex;
            statusSubLabel.style.display = DisplayStyle.Flex;
            nextBtnRow.style.display = DisplayStyle.Flex;
            countdownWrap.style.display = controller.VictoryCountdownRemaining > 0f ? DisplayStyle.Flex : DisplayStyle.None;
            countdownFill.style.width = Length.Percent(controller.VictoryCountdownRatio * 100f);
            countdownFill.style.backgroundColor = controller.victoryCountdownPaused ? PixelUITheme.MutedText : PixelUITheme.GoldBright;
            countdownPauseLbl.text = controller.victoryCountdownPaused ? "Seguir" : "Pausa";
            DungeonUIToolkitRoot.UpdateStarRow(victoryStars, controller.lastStarsEarned);
            statusTitleLabel.text = controller.lastWasNewRecord
                ? $"¡RÉCORD! {controller.lastScore:N0} pts"
                : $"Score: {controller.lastScore:N0} pts";
            statusTitleLabel.style.color = controller.lastWasNewRecord ? PixelUITheme.GoldBright : PixelUITheme.ColAttract;
            statusSubLabel.text = $"Pasos: {controller.lastStepsUsed} (A*: {controller.lastOptimalPar}) · Hechizos: {controller.spellsUsedThisLevel}";
            statusCard.style.unityBackgroundImageTintColor = new Color(0.75f, 1.18f, 0.85f, 1f);
            SetBorderColor(statusCard, PixelUITheme.ColAttract);
        }
        else if (controller.unit != null && controller.unit.waitingForStart)
        {
            statusStarsContainer.style.display = DisplayStyle.None;
            statusSubLabel.style.display = DisplayStyle.None;
            nextBtnRow.style.display = DisplayStyle.None;
            countdownWrap.style.display = DisplayStyle.None;
            statusTitleLabel.text = "Guía al mago con hechizos\ny pulsa [ESPACIO]";
            statusTitleLabel.style.color = PixelUITheme.GoldBright;
            statusCard.style.unityBackgroundImageTintColor = new Color(1.20f, 1.04f, 0.72f, 1f);
            SetBorderColor(statusCard, PixelUITheme.GoldMid);
        }
        else if (controller.currentBattery <= 0)
        {
            statusStarsContainer.style.display = DisplayStyle.None;
            statusSubLabel.style.display = DisplayStyle.None;
            nextBtnRow.style.display = DisplayStyle.None;
            countdownWrap.style.display = DisplayStyle.None;
            statusTitleLabel.text = "Energía agotada\nReiniciando intento...";
            statusTitleLabel.style.color = PixelUITheme.ColRepel;
            statusCard.style.unityBackgroundImageTintColor = new Color(1.30f, 0.78f, 0.80f, 1f);
            SetBorderColor(statusCard, PixelUITheme.ColRepel);
        }
        else
        {
            statusStarsContainer.style.display = DisplayStyle.None;
            statusSubLabel.style.display = DisplayStyle.None;
            nextBtnRow.style.display = DisplayStyle.None;
            countdownWrap.style.display = DisplayStyle.None;
            statusTitleLabel.text = "Explorando mazmorra...\nUsa hechizos para guiarlo";
            statusTitleLabel.style.color = PixelUITheme.MutedText;
            statusCard.style.unityBackgroundImageTintColor = Color.white;
            SetBorderColor(statusCard, new Color(0.28f, 0.23f, 0.38f, 1f));
        }
    }

    private void AddSpellButton(VisualElement parent, string name, string keyStr, GameController.PlayerTool tool, Color accent, Texture2D iconTex)
    {
        var btn = new Button(() =>
        {
            if (controller == null) return;
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.SpellCast);
            controller.activeTool = tool;
        });
        btn.AddToClassList("dq-btn");
        btn.AddToClassList("dq-spell-btn");
        DungeonUIToolkitRoot.SetBg(btn, PixelUITheme.ButtonDarkTex);

        var accentBar = new VisualElement();
        accentBar.AddToClassList("dq-spell-accent");
        accentBar.style.backgroundColor = accent;
        accentBar.pickingMode = PickingMode.Ignore;
        btn.Add(accentBar);

        var left = new VisualElement();
        left.AddToClassList("dq-spell-left");
        left.pickingMode = PickingMode.Ignore;

        var slot = new VisualElement();
        slot.AddToClassList("dq-spell-slot");
        slot.pickingMode = PickingMode.Ignore;
        DungeonUIToolkitRoot.SetBg(slot, PixelUITheme.SlotTex);
        var icon = DungeonUIToolkitRoot.MakeIcon(iconTex, "dq-spell-icon", PixelUITheme.Parchment);
        slot.Add(icon);
        left.Add(slot);

        var lbl = new Label(name);
        lbl.AddToClassList("dq-spell-name");
        lbl.pickingMode = PickingMode.Ignore;
        left.Add(lbl);
        btn.Add(left);

        var keycap = new VisualElement();
        keycap.AddToClassList("dq-keycap");
        keycap.pickingMode = PickingMode.Ignore;
        DungeonUIToolkitRoot.SetBg(keycap, PixelUITheme.KeycapTex);
        var keyLbl = new Label(keyStr);
        keyLbl.AddToClassList("dq-keycap-label");
        keyLbl.pickingMode = PickingMode.Ignore;
        keycap.Add(keyLbl);
        btn.Add(keycap);

        parent.Add(btn);
        DungeonUIToolkitRoot.AttachHoverSfx(btn);
        spellButtons[tool] = new SpellBtnRefs
        {
            button = btn,
            accentBar = accentBar,
            slotBox = slot,
            icon = icon,
            label = lbl,
            keycap = keycap,
            keyLabel = keyLbl,
            accentColor = accent
        };
    }

    private Button MakeUtilButton(string text, out Label lbl, System.Action onClick)
    {
        var btn = new Button(onClick);
        btn.AddToClassList("dq-btn");
        btn.AddToClassList("dq-util-btn");
        DungeonUIToolkitRoot.SetBg(btn, PixelUITheme.ButtonDarkTex);
        lbl = new Label(text);
        lbl.AddToClassList("dq-util-label");
        lbl.pickingMode = PickingMode.Ignore;
        btn.Add(lbl);
        DungeonUIToolkitRoot.AttachHoverSfx(btn);
        return btn;
    }

    private Button MakeToggleButton(string text, out VisualElement swIcon, out Label lbl, System.Action onClick)
    {
        var btn = new Button(onClick);
        btn.AddToClassList("dq-btn");
        btn.AddToClassList("dq-toggle-btn");
        DungeonUIToolkitRoot.SetBg(btn, PixelUITheme.ButtonDarkTex);
        swIcon = DungeonUIToolkitRoot.MakeIcon(PixelUITheme.ToggleOffTex, "dq-toggle-icon", PixelUITheme.MutedText);
        lbl = new Label(text);
        lbl.AddToClassList("dq-toggle-label");
        lbl.pickingMode = PickingMode.Ignore;
        btn.Add(swIcon);
        btn.Add(lbl);
        DungeonUIToolkitRoot.AttachHoverSfx(btn);
        return btn;
    }

    private void UpdateToggleVisual(Button btn, VisualElement swIcon, Label lbl, bool active, Color accent)
    {
        DungeonUIToolkitRoot.SetBg(swIcon, active ? PixelUITheme.ToggleOnTex : PixelUITheme.ToggleOffTex,
            active ? accent : new Color(0.65f, 0.62f, 0.72f, 1f));
        lbl.style.color = active ? accent : PixelUITheme.MutedText;
        btn.style.borderTopWidth = active ? 1 : 0;
        btn.style.borderBottomWidth = active ? 1 : 0;
        btn.style.borderLeftWidth = active ? 1 : 0;
        btn.style.borderRightWidth = active ? 1 : 0;
        SetBorderColor(btn, active ? accent : Color.clear);
    }

    private Button MakeActionButton(string text, Texture2D iconTex, System.Action onClick)
    {
        var btn = new Button(onClick);
        btn.AddToClassList("dq-btn");
        btn.AddToClassList("dq-action-btn");
        DungeonUIToolkitRoot.SetBg(btn, PixelUITheme.ButtonDarkTex);
        var ic = DungeonUIToolkitRoot.MakeIcon(iconTex, "dq-spell-icon", PixelUITheme.Parchment);
        ic.style.width = 13;
        ic.style.height = 13;
        ic.style.marginRight = 5;
        btn.Add(ic);
        var lbl = new Label(text);
        lbl.AddToClassList("dq-btn-dark-label");
        lbl.pickingMode = PickingMode.Ignore;
        btn.Add(lbl);
        DungeonUIToolkitRoot.AttachHoverSfx(btn);
        return btn;
    }

    private Button MakeSquareIconButton(Texture2D iconTex, Color tint, System.Action onClick)
    {
        var btn = new Button(onClick);
        btn.AddToClassList("dq-btn");
        btn.AddToClassList("dq-btn-square");
        DungeonUIToolkitRoot.SetBg(btn, PixelUITheme.ButtonDarkTex);
        btn.Add(DungeonUIToolkitRoot.MakeIcon(iconTex, "dq-spell-icon", tint));
        DungeonUIToolkitRoot.AttachHoverSfx(btn);
        return btn;
    }

    private Button MakeNavButton(string text, System.Action onClick)
    {
        var btn = new Button(onClick);
        btn.AddToClassList("dq-btn");
        btn.AddToClassList("dq-btn-nav");
        DungeonUIToolkitRoot.SetBg(btn, PixelUITheme.ButtonDarkTex);
        var lbl = new Label(text);
        lbl.AddToClassList("dq-btn-nav-label");
        lbl.pickingMode = PickingMode.Ignore;
        btn.Add(lbl);
        DungeonUIToolkitRoot.AttachHoverSfx(btn);
        return btn;
    }

    private void SetBorderColor(VisualElement el, Color c)
    {
        el.style.borderTopColor = c;
        el.style.borderBottomColor = c;
        el.style.borderLeftColor = c;
        el.style.borderRightColor = c;
    }

    private string GetToolHint(GameController.PlayerTool tool)
    {
        switch (tool)
        {
            case GameController.PlayerTool.GreenPaint: return "Arrastra para atraer al mago";
            case GameController.PlayerTool.RedPaint:   return "Arrastra para alejar de peligros";
            case GameController.PlayerTool.Obstacle:   return "Clic para poner o quitar muro";
            case GameController.PlayerTool.MoveTarget: return "Clic en suelo libre: mueve cofre";
            default:                                   return "Arrastra para borrar hechizos";
        }
    }
}
