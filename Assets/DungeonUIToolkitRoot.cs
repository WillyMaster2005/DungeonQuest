using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UIElements;

/// <summary>
/// Host único de UI Toolkit (UIDocument + PanelSettings + EventSystem) creado automáticamente en runtime.
/// Mantiene capas ordenadas: HUD, Menú Principal, Tabla de Scores, Grimorio, Toasts y Cortina de transición.
/// </summary>
public class DungeonUIToolkitRoot : MonoBehaviour
{
    public static DungeonUIToolkitRoot Instance { get; private set; }

    public UIDocument Document { get; private set; }
    public VisualElement Root { get; private set; }
    public VisualElement HudLayer { get; private set; }
    public VisualElement MenuLayer { get; private set; }
    public VisualElement ScoresLayer { get; private set; }
    public VisualElement BookLayer { get; private set; }
    public VisualElement ToastLayer { get; private set; }
    public VisualElement FadeCurtain { get; private set; }

    private PanelSettings activePanelSettings;
    private bool ownsPanelSettings = false;
    private readonly Dictionary<VisualElement, bool> overlayStates = new Dictionary<VisualElement, bool>();
    private VisualElement toastCard;
    private Label toastLabel;
    private float toastTimer = 0f;
    private float fadeTimer = 0f;

    public static DungeonUIToolkitRoot Ensure()
    {
        if (Instance != null && Instance.Root != null) return Instance;

        var existing = FindAnyObjectByType<DungeonUIToolkitRoot>();
        if (existing != null)
        {
            existing.Initialize();
            return existing;
        }

        var go = new GameObject("DungeonUIToolkit");
        var rootComp = go.AddComponent<DungeonUIToolkitRoot>();
        rootComp.Initialize();
        return rootComp;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Initialize();
    }

    private void Initialize()
    {
        if (Root != null) return;

        PixelUITheme.EnsureLoaded();
        EnsureEventSystem();

        activePanelSettings = Resources.Load<PanelSettings>("UI/DungeonPanelSettings");
        if (activePanelSettings != null)
        {
            ownsPanelSettings = false;
            if (activePanelSettings.themeStyleSheet == null)
                activePanelSettings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/DungeonTheme");
            if (activePanelSettings.textSettings == null)
                activePanelSettings.textSettings = Resources.Load<PanelTextSettings>("UI/DungeonTextSettings");
        }
        else
        {
            ownsPanelSettings = true;
            activePanelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            activePanelSettings.name = "DungeonRuntimePanelSettings";
            activePanelSettings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/DungeonTheme");
            activePanelSettings.textSettings = Resources.Load<PanelTextSettings>("UI/DungeonTextSettings");
            activePanelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            activePanelSettings.referenceResolution = new Vector2Int(1280, 720);
            activePanelSettings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            activePanelSettings.match = 0.5f;
            activePanelSettings.sortingOrder = 20;
            activePanelSettings.clearColor = false;
            Debug.LogWarning("[DungeonUIToolkitRoot] No se encontró Resources/UI/DungeonPanelSettings.asset. Ejecuta el menú 'QLearning -> Configurar UI Toolkit PanelSettings' para evitar errores de fuente/tema.");
        }

        Document = gameObject.GetComponent<UIDocument>();
        if (Document == null) Document = gameObject.AddComponent<UIDocument>();
        Document.panelSettings = activePanelSettings;

        Root = Document.rootVisualElement;
        Root.Clear();
        Root.AddToClassList("dq-root");
        Root.pickingMode = PickingMode.Ignore;

        StyleSheet sheet = Resources.Load<StyleSheet>("UI/DungeonUI");
        if (sheet != null)
            Root.styleSheets.Add(sheet);
        else
            Debug.LogWarning("[DungeonUIToolkitRoot] No se encontró Resources/UI/DungeonUI.uss");

        // Capas ordenadas de atrás hacia adelante
        HudLayer = new VisualElement();
        HudLayer.AddToClassList("dq-root");
        HudLayer.pickingMode = PickingMode.Ignore;
        Root.Add(HudLayer);

        MenuLayer = new VisualElement();
        MenuLayer.AddToClassList("dq-layer-full");
        MenuLayer.AddToClassList("dq-backdrop-dark");
        MenuLayer.AddToClassList("dq-hidden");
        Root.Add(MenuLayer);

        ScoresLayer = new VisualElement();
        ScoresLayer.AddToClassList("dq-layer-full");
        ScoresLayer.AddToClassList("dq-backdrop-modal");
        ScoresLayer.AddToClassList("dq-hidden");
        Root.Add(ScoresLayer);

        BookLayer = new VisualElement();
        BookLayer.AddToClassList("dq-layer-full");
        BookLayer.AddToClassList("dq-backdrop-modal");
        BookLayer.AddToClassList("dq-hidden");
        Root.Add(BookLayer);

        // Toast flotante superior derecho (música, velocidad, pista, deshacer)
        ToastLayer = new VisualElement();
        ToastLayer.AddToClassList("dq-toast-layer");
        ToastLayer.pickingMode = PickingMode.Ignore;
        toastCard = new VisualElement();
        toastCard.AddToClassList("dq-card");
        toastCard.AddToClassList("dq-toast");
        toastCard.pickingMode = PickingMode.Ignore;
        SetBg(toastCard, PixelUITheme.CardFrameTex, new Color(1.18f, 1.08f, 0.88f, 1f));
        toastLabel = new Label("");
        toastLabel.AddToClassList("dq-toast-label");
        toastLabel.pickingMode = PickingMode.Ignore;
        toastCard.Add(toastLabel);
        ToastLayer.Add(toastCard);
        Root.Add(ToastLayer);

        // Cortina arcana de transición entre niveles
        FadeCurtain = new VisualElement();
        FadeCurtain.AddToClassList("dq-fade-curtain");
        FadeCurtain.pickingMode = PickingMode.Ignore;
        Root.Add(FadeCurtain);
    }

    private void Update()
    {
        if (toastTimer > 0f && toastCard != null)
        {
            toastTimer -= Time.unscaledDeltaTime;
            if (toastTimer <= 0f)
                toastCard.RemoveFromClassList("dq-toast-show");
        }

        if (fadeTimer > 0f && FadeCurtain != null)
        {
            fadeTimer -= Time.unscaledDeltaTime;
            if (fadeTimer <= 0f)
                FadeCurtain.style.opacity = 0f;
            else
                FadeCurtain.style.opacity = Mathf.Clamp01(fadeTimer / 0.36f) * 0.72f;
        }
    }

    public static void ShowToast(string message, float duration = 2.2f)
    {
        if (Instance == null || Instance.toastCard == null || Instance.toastLabel == null) return;
        Instance.toastLabel.text = message;
        Instance.toastTimer = Mathf.Max(0.8f, duration);
        Instance.toastCard.AddToClassList("dq-toast-show");
    }

    public static void PlayLevelFade(float duration = 0.36f)
    {
        if (Instance == null || Instance.FadeCurtain == null) return;
        Instance.fadeTimer = Mathf.Max(0.15f, duration);
        Instance.FadeCurtain.style.opacity = 0.72f;
    }

    public static void AttachHoverSfx(VisualElement el)
    {
        if (el == null) return;
        el.RegisterCallback<PointerEnterEvent>(_ =>
        {
            if (SoundManager.Instance != null)
                SoundManager.Instance.Play(SoundManager.SoundType.Hover);
        });
    }

    private void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;
        var esObj = new GameObject("EventSystem");
        esObj.AddComponent<EventSystem>();
        esObj.AddComponent<InputSystemUIInputModule>();
    }

    /// <summary>Comprueba si una posición de pantalla (Input System) está sobre algún elemento interactivo de UI Toolkit.</summary>
    public static bool IsScreenPointOverUI(Vector2 screenPos)
    {
        if (Instance == null || Instance.Root == null || Instance.Root.panel == null) return false;
        Vector2 panelPos = RuntimePanelUtils.ScreenToPanel(
            Instance.Root.panel,
            new Vector2(screenPos.x, Screen.height - screenPos.y));
        VisualElement picked = Instance.Root.panel.Pick(panelPos);
        return picked != null && picked != Instance.Root && picked != Instance.HudLayer;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (ownsPanelSettings && activePanelSettings != null) Destroy(activePanelSettings);
    }

    // ── Utilidades de construcción de VisualElements ──────────────────────

    public static void SetBg(VisualElement el, Texture2D tex, Color? tint = null)
    {
        if (tex != null)
            el.style.backgroundImage = new StyleBackground(tex);
        if (tint.HasValue)
            el.style.unityBackgroundImageTintColor = tint.Value;
    }

    public static VisualElement MakeIcon(Texture2D tex, string className, Color? tint = null)
    {
        var el = new VisualElement();
        el.AddToClassList(className);
        el.pickingMode = PickingMode.Ignore;
        SetBg(el, tex, tint);
        return el;
    }

    public static VisualElement MakeOrnateDivider()
    {
        var row = new VisualElement();
        row.AddToClassList("dq-divider");
        row.pickingMode = PickingMode.Ignore;

        var left = new VisualElement();
        left.AddToClassList("dq-divider-line");
        var gem = new VisualElement();
        gem.AddToClassList("dq-divider-gem");
        var right = new VisualElement();
        right.AddToClassList("dq-divider-line");

        row.Add(left);
        row.Add(gem);
        row.Add(right);
        return row;
    }

    public static VisualElement[] CreateStarRow(VisualElement container, string starClass)
    {
        container.AddToClassList("dq-stars-row");
        var stars = new VisualElement[3];
        for (int i = 0; i < 3; i++)
        {
            var s = new VisualElement();
            s.AddToClassList(starClass);
            s.pickingMode = PickingMode.Ignore;
            SetBg(s, PixelUITheme.StarEmptyTex);
            container.Add(s);
            stars[i] = s;
        }
        return stars;
    }

    public static void UpdateStarRow(VisualElement[] stars, int earned)
    {
        if (stars == null) return;
        earned = Mathf.Clamp(earned, 0, stars.Length);
        for (int i = 0; i < stars.Length; i++)
        {
            if (stars[i] != null)
                SetBg(stars[i], i < earned ? PixelUITheme.StarFullTex : PixelUITheme.StarEmptyTex);
        }
    }

    public static void SetLayerVisible(VisualElement layer, bool visible)
    {
        if (layer == null) return;
        if (visible) layer.RemoveFromClassList("dq-hidden");
        else layer.AddToClassList("dq-hidden");
    }

    /// <summary>Alterna un overlay activando las transiciones CSS reales de opacidad y escala.</summary>
    public static void SetOverlayVisible(VisualElement layer, VisualElement contentCard, bool visible)
    {
        if (layer == null) return;
        if (Instance != null)
        {
            if (Instance.overlayStates.TryGetValue(layer, out bool prev) && prev == visible)
                return;
            Instance.overlayStates[layer] = visible;
        }

        if (visible)
        {
            layer.RemoveFromClassList("dq-hidden");
            layer.RemoveFromClassList("dq-open");
            if (contentCard != null) contentCard.RemoveFromClassList("dq-open");
            layer.schedule.Execute(() =>
            {
                layer.AddToClassList("dq-open");
                if (contentCard != null) contentCard.AddToClassList("dq-open");
            }).StartingIn(16);
        }
        else
        {
            layer.RemoveFromClassList("dq-open");
            if (contentCard != null) contentCard.RemoveFromClassList("dq-open");
            layer.AddToClassList("dq-hidden");
        }
    }
}
