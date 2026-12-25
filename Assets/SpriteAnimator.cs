using UnityEngine;

/// <summary>
/// Animador de sprites reutilizable.
/// Soporta dos modos:
///  1) SetupSimpleAnimation  — un array de frames, se reproduce en loop o una sola vez (cofre).
///  2) SetupPlayerAnimations — sets de frames idle/walk por dirección (mago).
/// API compatible con GameController, Unit y DungeonLevelBuilder.
/// </summary>
public class SpriteAnimator : MonoBehaviour
{
    // ── Estado interno ───────────────────────────────────────────────────
    private enum Mode { None, Simple, Player }
    private Mode mode = Mode.None;

    // Modo Simple (cofre)
    private Sprite[] simpleFrames;
    private float simpleInterval = 0.12f;
    private bool simpleLoop = false;
    private bool simplePlaying = false;

    // Modo Player (mago)
    private Sprite[] idleDown, idleLeft, idleRight, idleUp;
    private Sprite[] walkDown, walkLeft, walkRight, walkUp;
    private float playerInterval = 0.15f;

    // Estado de dirección/caminata
    private Vector2 currentDir  = Vector2.down;
    private bool    isWalking   = false;

    // Temporizador y frame actual
    private float timer     = 0f;
    private int   frameIdx  = 0;

    private SpriteRenderer sr;

    // ── Unity ────────────────────────────────────────────────────────────
    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
    }

    private void Update()
    {
        switch (mode)
        {
            case Mode.Simple: UpdateSimple(); break;
            case Mode.Player: UpdatePlayer(); break;
        }
    }

    // ── API pública ──────────────────────────────────────────────────────

    /// <summary>
    /// Configura animación simple (cofre, objeto).
    /// loop=false → se detiene en el último frame.
    /// </summary>
    public void SetupSimpleAnimation(Sprite[] frames, float interval, bool loop)
    {
        mode            = Mode.Simple;
        simpleFrames    = frames;
        simpleInterval  = interval > 0f ? interval : 0.12f;
        simpleLoop      = loop;
        simplePlaying   = false;
        frameIdx        = 0;
        timer           = 0f;
        ApplyFrame();
    }

    /// <summary>
    /// Configura animación de personaje con conjuntos de frames por dirección (sin arriba).
    /// </summary>
    public void SetupPlayerAnimations(
        Sprite[] idleD, Sprite[] idleL, Sprite[] idleR,
        Sprite[] walkD, Sprite[] walkL, Sprite[] walkR,
        float interval)
    {
        SetupPlayerAnimations(idleD, idleL, idleR, idleD, walkD, walkL, walkR, walkD, interval);
    }

    /// <summary>
    /// Configura animación de personaje en las 4 direcciones (abajo, izquierda, derecha, arriba).
    /// </summary>
    public void SetupPlayerAnimations(
        Sprite[] idleD, Sprite[] idleL, Sprite[] idleR, Sprite[] idleU,
        Sprite[] walkD, Sprite[] walkL, Sprite[] walkR, Sprite[] walkU,
        float interval)
    {
        mode           = Mode.Player;
        idleDown       = idleD;
        idleLeft       = idleL;
        idleRight      = idleR;
        idleUp         = idleU;
        walkDown       = walkD;
        walkLeft       = walkL;
        walkRight      = walkR;
        walkUp         = walkU;
        playerInterval = interval > 0f ? interval : 0.15f;
        isWalking      = false;
        currentDir     = Vector2.down;
        frameIdx       = 0;
        timer          = 0f;
        ApplyFrame();
    }

    /// <summary>
    /// Establece dirección y si está caminando (mago).
    /// Equivalente a SetDirection(Vector2, bool).
    /// </summary>
    public void SetDirection(Vector2 dir, bool walking)
    {
        Vector2 cardinal = ToCardinal(dir);
        bool changed = (cardinal != currentDir) || (walking != isWalking);
        currentDir = cardinal;
        isWalking  = walking;
        if (sr != null)
            sr.flipX = (currentDir == Vector2.left);
        if (changed) { frameIdx = 0; timer = 0f; ApplyFrame(); }
    }

    private static Vector2 ToCardinal(Vector2 dir)
    {
        if (dir.sqrMagnitude < 0.0001f) return Vector2.down;
        if (Mathf.Abs(dir.x) >= Mathf.Abs(dir.y))
            return dir.x < 0f ? Vector2.left : Vector2.right;
        return dir.y > 0f ? Vector2.up : Vector2.down;
    }

    /// <summary>
    /// Pone al personaje en idle mirando hacia abajo.
    /// </summary>
    public void SetIdle()
    {
        SetDirection(Vector2.down, false);
    }

    /// <summary>
    /// Fija un frame concreto y detiene la reproducción (cofre cerrado = frame 0).
    /// </summary>
    public void SetFrame(int frame)
    {
        simplePlaying = false;
        if (simpleFrames != null && frame >= 0 && frame < simpleFrames.Length)
        {
            frameIdx = frame;
            ApplyFrame();
        }
    }

    /// <summary>
    /// Inicia reproducción de la animación simple desde el frame 0.
    /// Usado en GameController.ReportVictory() para abrir el cofre.
    /// </summary>
    public void Play()
    {
        simplePlaying = true;
        frameIdx      = 0;
        timer         = 0f;
        ApplyFrame();
    }

    // ── Lógica de animación ──────────────────────────────────────────────

    private void UpdateSimple()
    {
        if (!simplePlaying || simpleFrames == null || simpleFrames.Length <= 1) return;

        timer += Time.deltaTime;
        if (timer < simpleInterval) return;
        timer = 0f;

        if (frameIdx < simpleFrames.Length - 1)
        {
            frameIdx++;
            ApplyFrame();
        }
        else if (simpleLoop)
        {
            frameIdx = 0;
            ApplyFrame();
        }
        else
        {
            simplePlaying = false; // Detener en último frame
        }
    }

    private void UpdatePlayer()
    {
        timer += Time.deltaTime;
        if (timer < playerInterval) return;
        timer = 0f;

        Sprite[] set = GetCurrentSet();
        if (set == null || set.Length == 0) return;

        frameIdx = (frameIdx + 1) % set.Length;
        ApplyFrame();
    }

    private Sprite[] GetCurrentSet()
    {
        if (isWalking)
        {
            if (currentDir == Vector2.left)  return walkLeft  ?? walkRight ?? walkDown;
            if (currentDir == Vector2.right) return walkRight ?? walkDown;
            if (currentDir == Vector2.up)    return walkUp    ?? walkDown;
            return walkDown;
        }
        else
        {
            if (currentDir == Vector2.left)  return idleLeft  ?? idleRight ?? idleDown;
            if (currentDir == Vector2.right) return idleRight ?? idleDown;
            if (currentDir == Vector2.up)    return idleUp    ?? idleDown;
            return idleDown;
        }
    }

    private void ApplyFrame()
    {
        if (sr == null) return;

        Sprite s = null;
        switch (mode)
        {
            case Mode.Simple:
                if (simpleFrames != null && frameIdx < simpleFrames.Length)
                    s = simpleFrames[frameIdx];
                break;
            case Mode.Player:
                Sprite[] set = GetCurrentSet();
                if (set != null && set.Length > 0)
                    s = set[Mathf.Clamp(frameIdx, 0, set.Length - 1)];
                break;
        }

        if (s != null) sr.sprite = s;
    }
}
