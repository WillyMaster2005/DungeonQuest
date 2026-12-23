using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Aplica una oscilación suave (parpadeo orgánico o pulso arcano) a un Light2D.
/// </summary>
[RequireComponent(typeof(Light2D))]
public class Light2DPulse : MonoBehaviour
{
    public float baseIntensity = 0.85f;
    public float intensityAmplitude = 0.12f;
    public float pulseSpeed = 3.2f;
    public float baseRadius = 3.0f;
    public float radiusAmplitude = 0.18f;

    private Light2D targetLight;
    private float phaseOffset;

    private void Awake()
    {
        targetLight = GetComponent<Light2D>();
        phaseOffset = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Update()
    {
        if (targetLight == null) return;
        float t = Time.time * pulseSpeed + phaseOffset;
        float wave = Mathf.Sin(t) * 0.7f + Mathf.Sin(t * 2.3f) * 0.3f;
        targetLight.intensity = Mathf.Max(0f, baseIntensity + wave * intensityAmplitude);
        targetLight.pointLightOuterRadius = Mathf.Max(0.2f, baseRadius + wave * radiusAmplitude);
    }
}
