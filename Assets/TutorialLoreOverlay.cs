using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Grimorio abierto basado en UI Toolkit (UI_TravelBook_BookCover01a + páginas izquierda/derecha).
/// Página izquierda = Guía rápida de 3 pasos · Página derecha = Lore de las Criptas de Ónix.
/// </summary>
public class TutorialLoreOverlay : MonoBehaviour
{
    public static bool IsOpen = false;

    private VisualElement bookLayer;
    private VisualElement wrapEl;
    private bool built = false;

    public static void Open(int tab = 0)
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
        var existing = FindFirstObjectByType<TutorialLoreOverlay>();
        if (existing == null)
        {
            var go = new GameObject("TutorialLoreOverlay");
            existing = go.AddComponent<TutorialLoreOverlay>();
        }
        existing.BuildBook();
    }

    private void Start()
    {
        BuildBook();
    }

    private void BuildBook()
    {
        if (built) return;
        built = true;

        var host = DungeonUIToolkitRoot.Ensure();
        PixelUITheme.EnsureLoaded();
        bookLayer = host.BookLayer;
        bookLayer.Clear();

        wrapEl = new VisualElement();
        wrapEl.AddToClassList("dq-book-wrap");
        bookLayer.Add(wrapEl);

        // Tapa de cuero y oro
        var cover = new VisualElement();
        cover.AddToClassList("dq-book-cover");
        DungeonUIToolkitRoot.SetBg(cover, PixelUITheme.BookCoverTex);
        wrapEl.Add(cover);

        // Página izquierda (Tutorial)
        var leftPage = new VisualElement();
        leftPage.AddToClassList("dq-book-page");
        DungeonUIToolkitRoot.SetBg(leftPage, PixelUITheme.BookLeftTex);
        cover.Add(leftPage);

        var leftTitle = new Label("GUÍA RÁPIDA");
        leftTitle.AddToClassList("dq-book-title");
        leftPage.Add(leftTitle);

        var leftLine = new VisualElement();
        leftLine.AddToClassList("dq-book-line");
        DungeonUIToolkitRoot.SetBg(leftLine, PixelUITheme.LineTex);
        leftPage.Add(leftLine);

        AddStep(leftPage, "1", new Color(0.16f, 0.52f, 0.28f, 1f),
            "Pinta el camino (Teclas 1–5)",
            "El mago no conoce la ruta. Arrastra Atracción (Q+) para guiarlo, Repulsión (Q-) cerca de la lava y coloca Barricadas si hace falta.");
        AddStep(leftPage, "2", new Color(0.45f, 0.20f, 0.62f, 1f),
            "Runas y barreras láser",
            "Si el cofre está sellado por energía cian, guía primero al mago hasta la runa morada para desactivarla.");
        AddStep(leftPage, "3", new Color(0.68f, 0.44f, 0.08f, 1f),
            "Lanza e inspecciona la IA",
            "Pulsa [ESPACIO] para que avance. Usa [V] Visión, [P] Política Q, [R] Reiniciar, [N] Música y [M] Silencio.");

        // Lomo central
        var spine = new VisualElement();
        spine.AddToClassList("dq-book-spine");
        cover.Add(spine);

        // Página derecha (Lore)
        var rightPage = new VisualElement();
        rightPage.AddToClassList("dq-book-page");
        DungeonUIToolkitRoot.SetBg(rightPage, PixelUITheme.BookRightTex);
        cover.Add(rightPage);

        var rightTitle = new Label("CRÓNICAS DE ÓNIX");
        rightTitle.AddToClassList("dq-book-title");
        rightPage.Add(rightTitle);

        var rightLine = new VisualElement();
        rightLine.AddToClassList("dq-book-line");
        DungeonUIToolkitRoot.SetBg(rightLine, PixelUITheme.LineTex);
        rightPage.Add(rightLine);

        AddLoreSection(rightPage, "I. Las 15 Criptas Selladas",
            "Hace siglos, la Academia de Ónix encerró las Reliquias de Oro en quince cámaras de piedra, basalto y cristal protegidas por ríos de magma y sellos láser.");
        AddLoreSection(rightPage, "II. El Aprendiz con Memoria",
            "Como Guardián Arcano, entrenas a un joven mago dotado de memoria mágica (Q-Learning). No puede adivinar el laberinto: aprende de cada paso, cada peligro y cada hechizo tuyo.");
        AddLoreSection(rightPage, "III. Tu Misión",
            "Guíalo desde la Academia hasta el Abismo del Maestro con el menor esfuerzo posible y reúne las 45 estrellas.");

        var decorStars = new VisualElement();
        decorStars.style.alignSelf = Align.Center;
        decorStars.style.marginTop = 18;
        var stArr = DungeonUIToolkitRoot.CreateStarRow(decorStars, "dq-star-md");
        DungeonUIToolkitRoot.UpdateStarRow(stArr, 3);
        rightPage.Add(decorStars);

        // Botón cerrar (X) en la esquina superior derecha del libro
        var closeX = new Button(() =>
        {
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            Close();
        });
        closeX.AddToClassList("dq-btn");
        closeX.AddToClassList("dq-book-close-x");
        DungeonUIToolkitRoot.SetBg(closeX, PixelUITheme.ButtonDarkTex);
        closeX.Add(DungeonUIToolkitRoot.MakeIcon(PixelUITheme.IconCrossTex, "dq-spell-icon"));
        DungeonUIToolkitRoot.AttachHoverSfx(closeX);
        cover.Add(closeX);

        // Botón inferior dorado
        var okBtn = new Button(() =>
        {
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            Close();
        });
        okBtn.AddToClassList("dq-btn");
        okBtn.AddToClassList("dq-btn-gold");
        okBtn.AddToClassList("dq-book-ok-btn");
        DungeonUIToolkitRoot.SetBg(okBtn, PixelUITheme.ButtonGoldTex);
        var okLbl = new Label("¡ENTENDIDO!");
        okLbl.AddToClassList("dq-btn-gold-label");
        okBtn.Add(okLbl);
        DungeonUIToolkitRoot.AttachHoverSfx(okBtn);
        wrapEl.Add(okBtn);
    }

    private void Update()
    {
        if (!built) BuildBook();
        DungeonUIToolkitRoot.SetOverlayVisible(bookLayer, wrapEl, IsOpen);
    }

    private void AddStep(VisualElement page, string num, Color badgeCol, string heading, string body)
    {
        var row = new VisualElement();
        row.AddToClassList("dq-book-step");

        var badge = new VisualElement();
        badge.AddToClassList("dq-step-badge");
        badge.style.backgroundColor = badgeCol;
        var numLbl = new Label(num);
        numLbl.AddToClassList("dq-step-num");
        badge.Add(numLbl);
        row.Add(badge);

        var col = new VisualElement();
        col.style.flexGrow = 1;
        col.style.flexShrink = 1;

        var h = new Label(heading);
        h.AddToClassList("dq-book-heading");
        h.style.color = badgeCol;
        col.Add(h);

        var b = new Label(body);
        b.AddToClassList("dq-book-body");
        b.style.marginBottom = 0;
        col.Add(b);

        row.Add(col);
        page.Add(row);
    }

    private void AddLoreSection(VisualElement page, string heading, string body)
    {
        var h = new Label(heading);
        h.AddToClassList("dq-book-heading");
        page.Add(h);

        var b = new Label(body);
        b.AddToClassList("dq-book-body");
        page.Add(b);
    }
}
