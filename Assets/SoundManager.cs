using UnityEngine;

/// <summary>
/// Genera y reproduce efectos de sonido 8-bit por sintesis PCM sin archivos externos.
/// Llama SoundManager.Instance.Play(SoundType) desde cualquier script.
/// </summary>
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Range(0f, 1f)] public float volume = 0.45f;
    [Range(0f, 1f)] public float musicVolume = 0.42f;
    public bool playMusic = true;

    public enum SoundType
    {
        Step,       // Paso del mago
        Treasure,   // Conseguir el tesoro
        Blocked,    // No hay camino
        SpellCast,  // Colocar hechizo
        SpellClear, // Borrar hechizo
        LowHealth,  // Vida baja
        MenuClick,  // Click en menu
        LevelStart, // Iniciar nivel
        Victory,    // Victoria con fanfara
    }

    private AudioSource src;
    private AudioSource musicSrc;

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;

        musicSrc = gameObject.AddComponent<AudioSource>();
        musicSrc.loop = true;
        musicSrc.playOnAwake = false;
        musicSrc.volume = musicVolume;

        if (playMusic)
            StartMusic();
    }

    public void StartMusic()
    {
        if (musicSrc == null) return;
        if (musicSrc.clip == null)
            musicSrc.clip = BuildDungeonMusicLoop();
        musicSrc.volume = musicVolume;
        if (!musicSrc.isPlaying)
            musicSrc.Play();
    }

    public void StopMusic()
    {
        if (musicSrc != null && musicSrc.isPlaying)
            musicSrc.Stop();
    }

    public void Play(SoundType type)
    {
        if (src == null) return;
        AudioClip clip = BuildClip(type);
        src.volume = volume;
        src.PlayOneShot(clip);
    }

    // ── Sintetizador PCM ────────────────────────────────────────────────
    private const int SR = 22050;

    private AudioClip BuildClip(SoundType type)
    {
        float[] data;
        switch (type)
        {
            case SoundType.Step:        data = SynthStep();       break;
            case SoundType.Treasure:    data = SynthTreasure();   break;
            case SoundType.Blocked:     data = SynthBlocked();    break;
            case SoundType.SpellCast:   data = SynthSpellCast();  break;
            case SoundType.SpellClear:  data = SynthSpellClear(); break;
            case SoundType.LowHealth:   data = SynthLowHealth();  break;
            case SoundType.MenuClick:   data = SynthMenuClick();  break;
            case SoundType.LevelStart:  data = SynthLevelStart(); break;
            case SoundType.Victory:     data = SynthVictory();    break;
            default:                    data = SynthMenuClick();  break;
        }
        var clip = AudioClip.Create(type.ToString(), data.Length, 1, SR, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Onda cuadrada: genera mucho caracter 8-bit
    private float Square(float t, float freq, float duty = 0.5f)
    {
        float phase = (t * freq) % 1f;
        return phase < duty ? 0.6f : -0.6f;
    }

    // Onda triangular: mas suave
    private float Tri(float t, float freq)
    {
        float phase = (t * freq) % 1f;
        return phase < 0.5f ? phase * 4f - 1f : 3f - phase * 4f;
    }

    // Ruido blanco
    private float Noise() => Random.Range(-1f, 1f);

    // Envelope ADSR simple
    private float Env(float t, float dur, float attack = 0.01f, float decay = 0.05f, float sustain = 0.7f, float release = 0.1f)
    {
        if (t < attack)                         return t / attack;
        if (t < attack + decay)                 return 1f - (1f - sustain) * ((t - attack) / decay);
        if (t < dur - release)                  return sustain;
        if (t < dur)                            return sustain * (1f - (t - (dur - release)) / release);
        return 0f;
    }

    // ── Sonidos individuales ─────────────────────────────────────────────

    // Paso: click corto de baja frecuencia
    private float[] SynthStep()
    {
        float dur = 0.06f;
        int n = (int)(SR * dur);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SR;
            float freq = Mathf.Lerp(180f, 120f, t / dur);
            d[i] = Square(t, freq, 0.4f) * Env(t, dur, 0.002f, 0.01f, 0.3f, 0.05f) * 0.4f;
        }
        return d;
    }

    // Tesoro: arpegio ascendente DO-MI-SOL-DO (fanfara corta)
    private float[] SynthTreasure()
    {
        float[] notes = { 261.6f, 329.6f, 392f, 523.2f };
        float noteDur = 0.12f;
        float dur = notes.Length * noteDur + 0.2f;
        int n = (int)(SR * dur);
        var d = new float[n];
        for (int ni = 0; ni < notes.Length; ni++)
        {
            float start = ni * noteDur;
            int si = (int)(start * SR);
            int ei = Mathf.Min(si + (int)(noteDur * SR), n);
            for (int i = si; i < ei; i++)
            {
                float t = (float)(i - si) / SR;
                d[i] += Tri(t, notes[ni]) * Env(t, noteDur, 0.01f, 0.03f, 0.8f, 0.05f) * 0.5f;
                d[i] += Square(t, notes[ni] * 2f, 0.3f) * Env(t, noteDur) * 0.15f;
            }
        }
        // Cola de shimmer
        for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(d[i], -1f, 1f);
        return d;
    }

    // Bloqueado: descenso disonante
    private float[] SynthBlocked()
    {
        float dur = 0.25f;
        int n = (int)(SR * dur);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SR;
            float freq = Mathf.Lerp(300f, 180f, t / dur);
            d[i] = Square(t, freq, 0.6f) * Env(t, dur, 0.005f, 0.08f, 0.5f, 0.15f) * 0.5f;
            d[i] += Square(t, freq * 1.05f, 0.5f) * Env(t, dur) * 0.2f; // Disonancia
        }
        return d;
    }

    // Hechizo lanzado: sweep hacia arriba
    private float[] SynthSpellCast()
    {
        float dur = 0.18f;
        int n = (int)(SR * dur);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SR;
            float freq = Mathf.Lerp(200f, 800f, t / dur);
            d[i] = Tri(t, freq) * Env(t, dur, 0.01f, 0.02f, 0.6f, 0.1f) * 0.45f;
            d[i] += Noise() * 0.05f * Env(t, dur);
        }
        return d;
    }

    // Disipar hechizo: sweep hacia abajo
    private float[] SynthSpellClear()
    {
        float dur = 0.15f;
        int n = (int)(SR * dur);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SR;
            float freq = Mathf.Lerp(700f, 200f, t / dur);
            d[i] = Square(t, freq, 0.4f) * Env(t, dur, 0.005f, 0.02f, 0.5f, 0.1f) * 0.4f;
        }
        return d;
    }

    // Vida baja: beep de alerta
    private float[] SynthLowHealth()
    {
        float dur = 0.3f;
        int n = (int)(SR * dur);
        var d = new float[n];
        float[] freqs = { 440f, 0f, 440f };
        float segDur = dur / freqs.Length;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SR;
            int seg = Mathf.Min((int)(t / segDur), freqs.Length - 1);
            float lt = t - seg * segDur;
            if (freqs[seg] > 0f)
                d[i] = Square(lt, freqs[seg], 0.5f) * Env(lt, segDur, 0.005f, 0.02f, 0.7f, 0.08f) * 0.5f;
        }
        return d;
    }

    // Click de menu: click corto y limpio
    private float[] SynthMenuClick()
    {
        float dur = 0.08f;
        int n = (int)(SR * dur);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SR;
            d[i] = Square(t, 600f, 0.3f) * Env(t, dur, 0.002f, 0.03f, 0.4f, 0.05f) * 0.4f;
        }
        return d;
    }

    // Inicio de nivel: acorde mayor ascendente
    private float[] SynthLevelStart()
    {
        float dur = 0.5f;
        int n = (int)(SR * dur);
        var d = new float[n];
        float[] chord = { 261.6f, 329.6f, 392f };
        for (int ci = 0; ci < chord.Length; ci++)
        {
            float delay = ci * 0.08f;
            int si = (int)(delay * SR);
            for (int i = si; i < n; i++)
            {
                float t = (float)(i - si) / SR;
                float remaining = dur - delay;
                d[i] += Tri(t, chord[ci]) * Env(t, remaining, 0.01f, 0.05f, 0.7f, 0.2f) * 0.3f;
            }
        }
        for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(d[i], -1f, 1f);
        return d;
    }

    // Victoria: fanfara completa 8-bit
    private float[] SynthVictory()
    {
        // Melodia: DO-DO-DO-SOL-MI-DO-SOL-DO
        float[] melody = { 261.6f, 261.6f, 261.6f, 196f, 329.6f, 261.6f, 196f, 261.6f };
        float[] lengths = { 0.1f, 0.1f, 0.1f, 0.15f, 0.12f, 0.1f, 0.08f, 0.3f };
        float totalDur = 0f; foreach (var l in lengths) totalDur += l;
        int n = (int)(SR * totalDur);
        var d = new float[n];
        float cursor = 0f;
        for (int ni = 0; ni < melody.Length; ni++)
        {
            int si = (int)(cursor * SR);
            int ei = Mathf.Min(si + (int)(lengths[ni] * SR), n);
            for (int i = si; i < ei; i++)
            {
                float t = (float)(i - si) / SR;
                d[i] += Tri(t, melody[ni]) * Env(t, lengths[ni], 0.01f, 0.02f, 0.85f, 0.05f) * 0.45f;
                d[i] += Square(t, melody[ni] * 2f, 0.25f) * Env(t, lengths[ni]) * 0.12f;
            }
            cursor += lengths[ni];
        }
        for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(d[i], -1f, 1f);
        return d;
    }

    // ── Música 8-bit en bucle (mazmorra misteriosa en Re menor) ─────────
    private AudioClip BuildDungeonMusicLoop()
    {
        // Tempo ~112 BPM -> corchea = 0.268s; 64 corcheas = ~17.1s por loop
        float stepDur = 0.268f;
        int totalSteps = 64;
        float totalDur = stepDur * totalSteps;
        int totalSamples = Mathf.CeilToInt(SR * totalDur);
        float[] mix = new float[totalSamples];

        // Melodía principal (Hz, 0 = silencio) — Re menor / La menor / Sib / Do
        float D4 = 293.66f, E4 = 329.63f, F4 = 349.23f, G4 = 392.00f, A4 = 440.00f, Bb4 = 466.16f, C5 = 523.25f, D5 = 587.33f, E5 = 659.25f, F5 = 698.46f;
        float[] lead = {
            // Compás 1-2 (Dm)
            D4, 0,  F4, A4,  D5, 0,  C5, A4,   Bb4, 0,  A4, G4,  A4, 0,  0, 0,
            // Compás 3-4 (Gm -> A)
            G4, 0,  Bb4, D5, F5, 0,  E5, D5,   C5, 0,   A4, G4,  E4, 0,  A4, 0,
            // Compás 5-6 (Dm -> Bb)
            D5, 0,  C5, A4,  F4, 0,  A4, D5,   Bb4, 0,  F4, D4,  F4, 0,  G4, 0,
            // Compás 7-8 (Gm -> A7 -> Dm resolve)
            A4, 0,  G4, F4,  E4, 0,  F4, G4,   A4, 0,   E4, 0,   D4, 0,  0, 0
        };

        // Bajo (8 tiempos por cada 8 corcheas)
        float D2 = 73.42f, F2 = 87.31f, G2 = 98.00f, A2 = 110.00f, Bb2 = 116.54f, C3 = 130.81f, D3 = 146.83f;
        float[] bass = {
            D2, A2, D2, A2,  D2, A2, D3, A2,   Bb2, F2, Bb2, F2,  A2, E4 * 0.25f, A2, 0,
            G2, D3, G2, D3,  G2, D3, Bb2, G2,  A2, C3, A2, C3,    A2, 0, A2, 0,
            D2, A2, D2, A2,  F2, C3, F2, C3,   Bb2, F2, Bb2, F2,  G2, D3, G2, D3,
            A2, E4 * 0.25f, A2, E4 * 0.25f,    G2, A2, Bb2, A2,   D2, 0, A2, 0, D2, 0, 0, 0
        };

        // Arpegio sutil de fondo (acordes en corcheas)
        float[] arp = {
            D4*0.5f, F4*0.5f, A4*0.5f, F4*0.5f,  D4*0.5f, F4*0.5f, A4*0.5f, F4*0.5f,
            Bb4*0.5f, D4, F4*0.5f, D4,           A4*0.5f, C5*0.5f, E4, C5*0.5f,
            G4*0.5f, Bb4*0.5f, D4, Bb4*0.5f,     G4*0.5f, Bb4*0.5f, D4, Bb4*0.5f,
            A4*0.5f, C5*0.5f, E4, C5*0.5f,       A4*0.5f, E4, A4*0.5f, 0,
            D4*0.5f, F4*0.5f, A4*0.5f, F4*0.5f,  F4*0.5f, A4*0.5f, C5*0.5f, A4*0.5f,
            Bb4*0.5f, D4, F4*0.5f, D4,           G4*0.5f, Bb4*0.5f, D4, Bb4*0.5f,
            A4*0.5f, C5*0.5f, E4, C5*0.5f,       G4*0.5f, A4*0.5f, Bb4*0.5f, A4*0.5f,
            D4*0.5f, F4*0.5f, A4*0.5f, F4*0.5f,  D4*0.5f, A4*0.5f, D4*0.5f, 0
        };

        for (int s = 0; s < totalSteps; s++)
        {
            int start = Mathf.RoundToInt(s * stepDur * SR);
            int end = Mathf.Min(totalSamples, Mathf.RoundToInt((s + 1) * stepDur * SR));
            float lf = lead[s];
            float bf = bass[s];
            float af = arp[s];

            for (int i = start; i < end; i++)
            {
                float lt = (float)(i - start) / SR;
                float tGlobal = (float)i / SR;
                float sample = 0f;

                if (lf > 0f)
                {
                    float e = Env(lt, stepDur, 0.008f, 0.04f, 0.70f, 0.05f);
                    sample += (Square(tGlobal, lf, 0.25f) * 0.38f + Tri(tGlobal, lf) * 0.24f) * e;
                }
                if (bf > 0f)
                {
                    float e = Env(lt, stepDur, 0.006f, 0.03f, 0.75f, 0.04f);
                    sample += Tri(tGlobal, bf) * 0.48f * e;
                }
                if (af > 0f)
                {
                    float e = Env(lt, stepDur, 0.005f, 0.03f, 0.40f, 0.04f);
                    sample += Square(tGlobal, af, 0.125f) * 0.18f * e;
                }

                mix[i] = Mathf.Clamp(sample, -0.95f, 0.95f);
            }
        }

        // Suave crossfade en los últimos/primeros 128 samples para un loop sin clic
        int fade = Mathf.Min(128, totalSamples / 4);
        for (int i = 0; i < fade; i++)
        {
            float w = (float)i / fade;
            mix[i] *= w;
            mix[totalSamples - 1 - i] *= w;
        }

        var clip = AudioClip.Create("DungeonMusic8Bit", totalSamples, 1, SR, false);
        clip.SetData(mix, 0);
        return clip;
    }
}
