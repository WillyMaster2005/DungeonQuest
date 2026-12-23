using UnityEngine;

/// <summary>
/// Desacopla la vista y el audio del agente de su lógica interna.
/// Escucha GameEvents para disparar partículas y sonidos.
/// </summary>
public class AgentView : MonoBehaviour
{
    private void OnEnable()
    {
        GameEvents.AgentStepped += OnAgentStepped;
        GameEvents.InvalidActionAttempted += OnInvalidAction;
        GameEvents.TargetReached += OnTargetReached;
    }

    private void OnDisable()
    {
        GameEvents.AgentStepped -= OnAgentStepped;
        GameEvents.InvalidActionAttempted -= OnInvalidAction;
        GameEvents.TargetReached -= OnTargetReached;
    }

    private void OnAgentStepped(AgentStepData data)
    {
        if (data.isTraining) return; // Sin ruido en entrenamiento rápido

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.Play(SoundManager.SoundType.Step);
        }

        if (JuiceManager.Instance != null)
        {
            if (data.reward > 0 && !data.reachedGoal)
            {
                JuiceManager.Instance.SpawnSparks(data.position, Color.green);
            }
            else if (data.reward < -5) // Penalizaciones (lava, pared, revisar)
            {
                JuiceManager.Instance.SpawnSparks(data.position, new Color(1f, 0.3f, 0f));
            }
        }
    }

    private void OnInvalidAction(Vector3 position)
    {
        if (JuiceManager.Instance != null)
        {
            JuiceManager.Instance.ShowSpeechBubble(transform, "¡No hay camino!", 2.0f);
        }
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.Play(SoundManager.SoundType.Blocked);
        }
    }

    private void OnTargetReached(Vector3 position)
    {
        if (JuiceManager.Instance != null)
        {
            JuiceManager.Instance.SpawnSparks(position, Color.yellow);
            JuiceManager.Instance.ShakeCamera(0.35f, 0.12f);
        }
    }
}
