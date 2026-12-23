using UnityEngine;
using System.Collections;

public class JuiceManager : MonoBehaviour
{
    private static JuiceManager instance;
    public static JuiceManager Instance => instance;

    private Transform mainCameraTransform;
    private Vector3 originalCameraPos;
    private Coroutine shakeCoroutine;

    private ParticleSystem cachedParticleSystem;

    private void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);

        if (Camera.main != null)
        {
            mainCameraTransform = Camera.main.transform;
            
            // Forzar vista de cámara centrada con espacio para el panel izquierdo del HUD
            Camera.main.orthographic = true;
            Camera.main.orthographicSize = 7.4f;
            Camera.main.backgroundColor = new Color(0.055f, 0.043f, 0.078f, 1f); // #0E0B14

            originalCameraPos = mainCameraTransform.position;
            // Desplazar la cámara a la izquierda para que la grilla 12x12 quede centrada en el área libre derecha
            originalCameraPos.x = -1.75f;
            originalCameraPos.y = 0.0f;
            originalCameraPos.z = mainCameraTransform.position.z;
            mainCameraTransform.position = originalCameraPos;
        }

        InitializeSharedParticleSystem();
    }

    private void InitializeSharedParticleSystem()
    {
        GameObject psObj = new GameObject("SharedParticleEmitter");
        psObj.transform.SetParent(transform);
        psObj.transform.localPosition = Vector3.zero;

        cachedParticleSystem = psObj.AddComponent<ParticleSystem>();

        var main = cachedParticleSystem.main;
        main.startSize = 0.16f;
        main.startSpeed = 2.0f;
        main.startLifetime = 0.4f;
        main.loop = false;
        main.playOnAwake = false;
        main.maxParticles = 1000;
        main.simulationSpace = ParticleSystemSimulationSpace.World; // Asegura que las partículas emitan en coordenadas del mundo

        var emission = cachedParticleSystem.emission;
        emission.enabled = false; // Emitiremos manualmente por código

        var shape = cachedParticleSystem.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.15f;

        var limitVelocity = cachedParticleSystem.limitVelocityOverLifetime;
        limitVelocity.enabled = true;
        limitVelocity.drag = 2.5f;

        ParticleSystemRenderer psRenderer = psObj.GetComponent<ParticleSystemRenderer>();
        if (psRenderer != null)
        {
            psRenderer.material = new Material(Shader.Find("Sprites/Default"));
        }
    }

    public void SpawnSparks(Vector3 position, Color color)
    {
        if (cachedParticleSystem == null) return;

        // Emitir usando EmitParams evita instanciar GameObjects, lo cual elimina por completo el lag.
        ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams();
        emitParams.position = position;
        emitParams.startColor = color;
        emitParams.applyShapeToPosition = true;

        cachedParticleSystem.Emit(emitParams, 12);
    }

    public void ShakeCamera(float duration, float magnitude)
    {
        if (mainCameraTransform == null && Camera.main != null)
        {
            mainCameraTransform = Camera.main.transform;
            originalCameraPos = mainCameraTransform.position;
        }

        if (mainCameraTransform == null) return;

        if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
        shakeCoroutine = StartCoroutine(ShakeCoroutine(duration, magnitude));
    }

    private IEnumerator ShakeCoroutine(float duration, float magnitude)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float x = Random.Range(-1f, 1f) * magnitude;
            float y = Random.Range(-1f, 1f) * magnitude;

            mainCameraTransform.position = new Vector3(originalCameraPos.x + x, originalCameraPos.y + y, originalCameraPos.z);
            elapsed += Time.deltaTime;
            yield return null;
        }

        mainCameraTransform.position = originalCameraPos;
        shakeCoroutine = null;
    }

    /// <summary>Muestra una burbuja de diálogo flotante y animada sobre la cabeza del personaje.</summary>
    public void ShowSpeechBubble(Transform target, string text, float duration)
    {
        StartCoroutine(SpeechBubbleCoroutine(target, text, duration));
    }

    private IEnumerator SpeechBubbleCoroutine(Transform target, string text, float duration)
    {
        if (target == null) yield break;

        // El texto se DIBUJA en píxeles dentro de la textura. Sin TextMesh, sin problemas de capas.
        GameObject bubbleObj = new GameObject("SpeechBubble");
        bubbleObj.transform.position = target.position + Vector3.up * 2.4f;

        SpriteRenderer sr = bubbleObj.AddComponent<SpriteRenderer>();
        sr.sprite     = CreateBubbleWithText(text);
        sr.sortingOrder = 20;
        // Escala grande para que sea claramente legible
        bubbleObj.transform.localScale = new Vector3(0.45f, 0.45f, 1f);

        // Animación de entrada (pop-in)
        float scaleTime = 0.22f;
        float t2 = 0f;
        Vector3 finalScale = bubbleObj.transform.localScale;
        bubbleObj.transform.localScale = Vector3.zero;
        while (t2 < scaleTime)
        {
            if (bubbleObj == null) yield break;
            t2 += Time.deltaTime;
            float p  = Mathf.SmoothStep(0f, 1f, t2 / scaleTime);
            float ov = 1f + Mathf.Sin(p * Mathf.PI) * 0.18f;
            bubbleObj.transform.localScale = finalScale * p * ov;
            yield return null;
        }
        bubbleObj.transform.localScale = finalScale;

        // Flotación suave
        float elapsed = 0f;
        while (elapsed < duration && bubbleObj != null)
        {
            if (target != null)
                bubbleObj.transform.position = target.position + Vector3.up * 2.4f
                    + new Vector3(0f, Mathf.Sin(Time.time * 3.5f) * 0.07f, 0f);
            elapsed += Time.deltaTime;
            yield return null;
        }

        // Desvanecimiento de salida
        float fadeTime = 0.3f;
        float ft = 0f;
        while (ft < fadeTime && bubbleObj != null)
        {
            ft += Time.deltaTime;
            if (sr != null) sr.color = new Color(1, 1, 1, 1f - ft / fadeTime);
            yield return null;
        }
        if (bubbleObj != null) Destroy(bubbleObj);
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  BURBUJA CON TEXTO DIBUJADO EN PÍXELES (sin TextMesh, 100% fiable en 2D)
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>Crea un sprite de burbuja de diálogo con el texto dibujado en píxeles.</summary>
    private Sprite CreateBubbleWithText(string message)
    {
        int W = 256, H = 80;
        Color bg      = new Color(0.97f, 0.95f, 1.00f, 0.98f);
        Color border  = new Color(0.22f, 0.08f, 0.42f, 1.00f);
        Color textCol = new Color(0.10f, 0.04f, 0.22f, 1.00f);
        Color clear   = Color.clear;

        Texture2D tex = new Texture2D(W, H, TextureFormat.ARGB32, false);
        tex.filterMode = FilterMode.Point;
        Color[] pixels = new Color[W * H];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;
        tex.SetPixels(pixels);

        // ── Cuerpo de la burbuja ──────────────────────────────────
        int bodyY0 = 14, bodyY1 = H - 1;
        int r = 7;
        for (int x = 0; x < W; x++)
        for (int y = bodyY0; y <= bodyY1; y++)
        {
            bool corner = false;
            float dist = 0;
            if      (x < r     && y < bodyY0 + r) { dist = Mathf.Sqrt(Mathf.Pow(x-r,2)       + Mathf.Pow(y-bodyY0-r,2)); corner = dist > r; }
            else if (x >= W-r  && y < bodyY0 + r) { dist = Mathf.Sqrt(Mathf.Pow(x-(W-r-1),2) + Mathf.Pow(y-bodyY0-r,2)); corner = dist > r; }
            else if (x < r     && y > bodyY1 - r) { dist = Mathf.Sqrt(Mathf.Pow(x-r,2)       + Mathf.Pow(y-(bodyY1-r),2)); corner = dist > r; }
            else if (x >= W-r  && y > bodyY1 - r) { dist = Mathf.Sqrt(Mathf.Pow(x-(W-r-1),2) + Mathf.Pow(y-(bodyY1-r),2)); corner = dist > r; }
            if (corner) continue;

            bool isBorder = x == 0 || x == W-1 || y == bodyY0 || y == bodyY1
                || (x < r    && y < bodyY0+r && dist >= r-1.5f)
                || (x >= W-r && y < bodyY0+r && dist >= r-1.5f)
                || (x < r    && y > bodyY1-r && dist >= r-1.5f)
                || (x >= W-r && y > bodyY1-r && dist >= r-1.5f);
            tex.SetPixel(x, y, isBorder ? border : bg);
        }

        // ── Colita apuntando al personaje ───────────────────────
        int tailCX = W / 2;
        for (int ty = 0; ty < 14; ty++)
        {
            int hw = 13 - ty;
            for (int tx = tailCX - hw; tx <= tailCX + hw; tx++)
            {
                if (tx < 0 || tx >= W) continue;
                bool tb = tx == tailCX - hw || tx == tailCX + hw;
                tex.SetPixel(tx, ty, tb ? border : bg);
            }
        }

        // ── Texto: cada "píxel" de la fuente = bloque 2x2 para mayor legibilidad ──
        string upper = NormalizeText(message);
        int pxScale = 2;                         // Cada punto de la fuente = 2x2 px reales
        int charW   = 5 * pxScale;               // 10 px por carácter
        int charH   = 5 * pxScale;               // 10 px de alto
        int spacing = 2;                          // 2 px de espacio entre letras
        int totalW  = upper.Length * (charW + spacing) - spacing;
        int startX  = (W - totalW) / 2;
        int startY  = bodyY0 + (H - bodyY0 - charH) / 2;  // centrado vertical

        for (int ci = 0; ci < upper.Length; ci++)
        {
            int cx = startX + ci * (charW + spacing);
            DrawChar(tex, upper[ci], cx, startY, textCol, pxScale);
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0f), 16f);
    }

    /// <summary>Normaliza el texto a mayúsculas sin tildes para la fuente pixel.</summary>
    private string NormalizeText(string s)
    {
        if (s == null) return "";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (char c in s.ToUpper())
        {
            switch (c)
            {
                case 'Á': sb.Append('A'); break;
                case 'É': sb.Append('E'); break;
                case 'Í': sb.Append('I'); break;
                case 'Ó': sb.Append('O'); break;
                case 'Ú': sb.Append('U'); break;
                case 'Ñ': sb.Append('N'); break;
                case 'Ü': sb.Append('U'); break;
                case '¡': sb.Append('!'); break;
                default:   sb.Append(c);   break;
            }
        }
        // Recortar si no cabe (max ~19 caracteres con fuente 2x en 256px)
        string result = sb.ToString();
        if (result.Length > 19) result = result.Substring(0, 18) + ".";
        return result;
    }

    /// <summary>Dibuja un carácter 5x5 escalado (pxScale x pxScale por punto) en la textura.</summary>
    private void DrawChar(Texture2D tex, char c, int ox, int oy, Color col, int pxScale = 1)
    {
        int[] glyph = GetGlyph(c);
        if (glyph == null) return;
        for (int row = 0; row < 5; row++)
        {
            int bits = glyph[row];
            for (int bit = 0; bit < 5; bit++)
            {
                if ((bits & (1 << (4 - bit))) != 0)
                {
                    // Dibujar bloque pxScale x pxScale
                    int px = ox + bit * pxScale;
                    int py = oy + (4 - row) * pxScale;
                    for (int dy = 0; dy < pxScale; dy++)
                    for (int dx = 0; dx < pxScale; dx++)
                        tex.SetPixel(px + dx, py + dy, col);
                }
            }
        }
    }

    /// <summary>Fuente pixel 5x5. Cada int = fila de 5 bits (MSB=izquierda).</summary>
    private int[] GetGlyph(char c)
    {
        switch (c)
        {
            case 'A': return new[]{0b01110,0b10001,0b11111,0b10001,0b10001};
            case 'B': return new[]{0b11110,0b10001,0b11110,0b10001,0b11110};
            case 'C': return new[]{0b01111,0b10000,0b10000,0b10000,0b01111};
            case 'D': return new[]{0b11110,0b10001,0b10001,0b10001,0b11110};
            case 'E': return new[]{0b11111,0b10000,0b11110,0b10000,0b11111};
            case 'F': return new[]{0b11111,0b10000,0b11110,0b10000,0b10000};
            case 'G': return new[]{0b01111,0b10000,0b10111,0b10001,0b01111};
            case 'H': return new[]{0b10001,0b10001,0b11111,0b10001,0b10001};
            case 'I': return new[]{0b11111,0b00100,0b00100,0b00100,0b11111};
            case 'J': return new[]{0b11111,0b00010,0b00010,0b10010,0b01100};
            case 'K': return new[]{0b10001,0b10010,0b11100,0b10010,0b10001};
            case 'L': return new[]{0b10000,0b10000,0b10000,0b10000,0b11111};
            case 'M': return new[]{0b10001,0b11011,0b10101,0b10001,0b10001};
            case 'N': return new[]{0b10001,0b11001,0b10101,0b10011,0b10001};
            case 'O': return new[]{0b01110,0b10001,0b10001,0b10001,0b01110};
            case 'P': return new[]{0b11110,0b10001,0b11110,0b10000,0b10000};
            case 'Q': return new[]{0b01110,0b10001,0b10101,0b10010,0b01101};
            case 'R': return new[]{0b11110,0b10001,0b11110,0b10010,0b10001};
            case 'S': return new[]{0b01111,0b10000,0b01110,0b00001,0b11110};
            case 'T': return new[]{0b11111,0b00100,0b00100,0b00100,0b00100};
            case 'U': return new[]{0b10001,0b10001,0b10001,0b10001,0b01110};
            case 'V': return new[]{0b10001,0b10001,0b10001,0b01010,0b00100};
            case 'W': return new[]{0b10001,0b10001,0b10101,0b11011,0b10001};
            case 'X': return new[]{0b10001,0b01010,0b00100,0b01010,0b10001};
            case 'Y': return new[]{0b10001,0b01010,0b00100,0b00100,0b00100};
            case 'Z': return new[]{0b11111,0b00010,0b00100,0b01000,0b11111};
            case '0': return new[]{0b01110,0b10011,0b10101,0b11001,0b01110};
            case '1': return new[]{0b00100,0b01100,0b00100,0b00100,0b01110};
            case '2': return new[]{0b01110,0b10001,0b00110,0b01000,0b11111};
            case '3': return new[]{0b11111,0b00010,0b00110,0b00001,0b11110};
            case '4': return new[]{0b00010,0b00110,0b01010,0b11111,0b00010};
            case '5': return new[]{0b11111,0b10000,0b11110,0b00001,0b11110};
            case '6': return new[]{0b01110,0b10000,0b11110,0b10001,0b01110};
            case '7': return new[]{0b11111,0b00001,0b00010,0b00100,0b00100};
            case '8': return new[]{0b01110,0b10001,0b01110,0b10001,0b01110};
            case '9': return new[]{0b01110,0b10001,0b01111,0b00001,0b01110};
            case '!': return new[]{0b00100,0b00100,0b00100,0b00000,0b00100};
            case '.': return new[]{0b00000,0b00000,0b00000,0b00000,0b00100};
            case ',': return new[]{0b00000,0b00000,0b00000,0b00100,0b01000};
            case ':': return new[]{0b00000,0b00100,0b00000,0b00100,0b00000};
            case '-': return new[]{0b00000,0b00000,0b11111,0b00000,0b00000};
            case ' ': return new[]{0b00000,0b00000,0b00000,0b00000,0b00000};
            default:  return new[]{0b00000,0b00000,0b00000,0b00000,0b00000};
        }
    }
}
