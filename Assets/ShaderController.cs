using UnityEngine;
using System.Collections;

/// <summary>
/// Aplica los shaders personalizados a los objetos del juego en runtime.
/// 
/// Shaders aplicados:
///  - Custom/PixelOutline  → Mago y Cofre (contorno dorado pulsante)
///  - Custom/LavaPulse     → Tiles de lava (calor animado)
///  - Custom/RetroVignette → Cámara (viñeta + scanlines retro) via OnRenderImage
///
/// Requiere: los .shader estén en Assets/Shaders/
/// Agrega este script al mismo GameObject que la Cámara principal.
/// </summary>
[RequireComponent(typeof(Camera))]
public class ShaderController : MonoBehaviour
{
    [Header("Shaders (auto-cargados)")]
    private Shader outlineShader;
    private Shader lavaPulseShader;
    private Shader energyPulseShader;
    private Shader retroShader;

    [Header("Outline del Mago")]
    public Color wizardOutlineColor  = new Color(0.9f, 0.85f, 0.1f, 1f);  // Dorado
    public float wizardOutlineWidth  = 2.5f;

    [Header("Outline del Cofre")]
    public Color chestOutlineColor   = new Color(0.3f, 0.9f, 1.0f, 1f);   // Cian
    public float chestOutlineWidth   = 1.5f;

    [Header("Energía (Runa / Láser)")]
    public Color runeEnergyColor     = new Color(0.85f, 0.25f, 1.0f, 1f); // Morado brillante
    public Color laserEnergyColor    = new Color(0.0f, 0.95f, 1.0f, 1f);  // Cian brillante

    [Header("Viñeta Post-Process (Solo Built-in RP)")]
    [Range(0f, 1f)] public float vignetteStrength   = 0.45f;
    [Range(0f, 1f)] public float scanlineStrength    = 0.08f;
    [Range(0f, 0.02f)] public float chromaStrength  = 0.003f;
    public Color screenTint = new Color(0.98f, 0.94f, 0.88f, 1f);

    // Materials creados en runtime (compartidos para mejor rendimiento)
    private Material outlineMat;
    private Material wizardOutlineMat;
    private Material chestOutlineMat;
    private Material lavaMat;
    private Material runeEnergyMat;
    private Material laserEnergyMat;
    private Material retroMat;

    private bool isURP = false;

    // Referencias del juego
    private GameController gc;

    // ── Init ────────────────────────────────────────────────────────────
    private void Start()
    {
        isURP = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null;

        // Cargar shaders por nombre (deben estar en Assets/Shaders/)
        outlineShader     = Shader.Find("Custom/PixelOutline");
        lavaPulseShader   = Shader.Find("Custom/LavaPulse");
        energyPulseShader = Shader.Find("Custom/EnergyPulse");
        if (!isURP)
            retroShader   = Shader.Find("Custom/RetroVignette");

        if (outlineShader     == null) Debug.LogWarning("[ShaderController] Custom/PixelOutline no encontrado");
        if (lavaPulseShader   == null) Debug.LogWarning("[ShaderController] Custom/LavaPulse no encontrado");
        if (energyPulseShader == null) Debug.LogWarning("[ShaderController] Custom/EnergyPulse no encontrado");
        if (!isURP && retroShader == null) Debug.LogWarning("[ShaderController] Custom/RetroVignette no encontrado");

        // Crear materiales compartidos
        if (outlineShader != null)
        {
            outlineMat       = new Material(outlineShader);
            wizardOutlineMat = new Material(outlineShader);
            chestOutlineMat  = new Material(outlineShader);
        }
        if (lavaPulseShader != null)
        {
            lavaMat = new Material(lavaPulseShader);
            lavaMat.SetColor("_EmberColor", new Color(1f, 0.35f, 0f, 1f));
            lavaMat.SetFloat("_PulseSpeed", 2.4f);
            lavaMat.SetFloat("_WobbleSpeed", 2.8f);
            lavaMat.SetFloat("_WobbleAmp", 0.016f);
        }
        if (energyPulseShader != null)
        {
            runeEnergyMat = new Material(energyPulseShader);
            runeEnergyMat.SetColor("_EnergyColor", runeEnergyColor);
            runeEnergyMat.SetFloat("_PulseSpeed", 3.2f);
            runeEnergyMat.SetFloat("_WaveSpeed", 4.0f);

            laserEnergyMat = new Material(energyPulseShader);
            laserEnergyMat.SetColor("_EnergyColor", laserEnergyColor);
            laserEnergyMat.SetFloat("_PulseSpeed", 5.5f);
            laserEnergyMat.SetFloat("_WaveSpeed", 7.0f);
        }
        if (retroShader != null) retroMat = new Material(retroShader);

        gc = FindFirstObjectByType<GameController>();

        // Esperar un frame para que DungeonLevelBuilder termine de instanciar
        StartCoroutine(ApplyAfterFrame());
    }

    private IEnumerator ApplyAfterFrame()
    {
        yield return new WaitForSeconds(0.5f);
        ApplyAllShaders();
    }

    // ── Aplicar shaders al mundo ─────────────────────────────────────────
    public void ApplyAllShaders()
    {
        if (gc == null) gc = FindFirstObjectByType<GameController>();
        ApplyWizardOutline();
        ApplyChestOutline();
        ApplyWorldTileShaders();
    }

    private void ApplyWizardOutline()
    {
        if (wizardOutlineMat == null || gc == null || gc.unit == null) return;

        SpriteRenderer sr = gc.unit.GetComponent<SpriteRenderer>();
        if (sr == null) sr = gc.unit.GetComponentInChildren<SpriteRenderer>();
        if (sr == null) return;

        // Garantizar que el mago siempre renderice encima de la línea de ruta (order 3)
        sr.sortingOrder = 10;

        wizardOutlineMat.SetColor("_OutlineColor", wizardOutlineColor);
        wizardOutlineMat.SetFloat("_OutlineWidth", wizardOutlineWidth);
        sr.material = wizardOutlineMat;
    }

    private void ApplyChestOutline()
    {
        if (chestOutlineMat == null || gc == null || gc.target == null) return;

        SpriteRenderer sr = gc.target.GetComponent<SpriteRenderer>();
        if (sr == null) sr = gc.target.GetComponentInChildren<SpriteRenderer>();
        if (sr == null) return;

        // Garantizar que el cofre esté encima de la línea de ruta (3) pero debajo del mago (10)
        sr.sortingOrder = 5;

        chestOutlineMat.SetColor("_OutlineColor", chestOutlineColor);
        chestOutlineMat.SetFloat("_OutlineWidth", chestOutlineWidth);
        sr.material = chestOutlineMat;
    }

    private void ApplyWorldTileShaders()
    {
        if (lavaMat == null && runeEnergyMat == null && laserEnergyMat == null) return;

        GameObject[] all = FindObjectsByType<GameObject>(FindObjectsSortMode.None);
        int lavaCount = 0;
        int energyCount = 0;

        foreach (GameObject obj in all)
        {
            if (lavaMat != null && obj.name.StartsWith("Lava_"))
            {
                SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.sharedMaterial = lavaMat;
                    lavaCount++;
                }
            }
            else if (laserEnergyMat != null && obj.name.StartsWith("Laser_"))
            {
                SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.sharedMaterial = laserEnergyMat;
                    energyCount++;
                }
            }
            else if (runeEnergyMat != null && obj.name == "Rune_Switch")
            {
                SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.sharedMaterial = runeEnergyMat;
                    energyCount++;
                }
            }
        }

        if (lavaCount > 0 || energyCount > 0)
            Debug.Log($"[ShaderController] Shaders aplicados — Lava: {lavaCount} tiles (compartido), Energía: {energyCount} objetos");
    }

    // ── Hit Flash en el mago ─────────────────────────────────────────────
    /// <summary>Llama esto para hacer que el mago flashee en blanco (daño/derrota).</summary>
    public void FlashWizard(float duration = 0.2f)
    {
        if (gc == null || gc.unit == null) return;
        SpriteRenderer sr = gc.unit.GetComponent<SpriteRenderer>();
        if (sr == null) return;
        StartCoroutine(FlashRoutine(sr, duration));
    }

    private IEnumerator FlashRoutine(SpriteRenderer sr, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            float a = Mathf.Sin(t / duration * Mathf.PI); // Sube y baja suavemente
            if (sr != null && sr.material.HasProperty("_FlashAmount"))
                sr.material.SetFloat("_FlashAmount", a);
            t += Time.deltaTime;
            yield return null;
        }
        if (sr != null && sr.material.HasProperty("_FlashAmount"))
            sr.material.SetFloat("_FlashAmount", 0f);
    }

    // ── Post-process: OnRenderImage (solo Built-in RP; URP lo ignora) ────
    private void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (isURP || retroMat == null) { Graphics.Blit(src, dst); return; }

        retroMat.SetFloat("_VignetteStrength",  vignetteStrength);
        retroMat.SetFloat("_ScanlineStrength",  scanlineStrength);
        retroMat.SetFloat("_ChromaStrength",    chromaStrength);
        retroMat.SetColor("_ColorTint",         screenTint);

        Graphics.Blit(src, dst, retroMat);
    }

    // ── Cleanup ──────────────────────────────────────────────────────────
    private void OnDestroy()
    {
        if (outlineMat       != null) Destroy(outlineMat);
        if (wizardOutlineMat != null) Destroy(wizardOutlineMat);
        if (chestOutlineMat  != null) Destroy(chestOutlineMat);
        if (lavaMat          != null) Destroy(lavaMat);
        if (runeEnergyMat    != null) Destroy(runeEnergyMat);
        if (laserEnergyMat   != null) Destroy(laserEnergyMat);
        if (retroMat         != null) Destroy(retroMat);
    }
}
