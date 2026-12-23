using UnityEngine;

[CreateAssetMenu(menuName = "QLearning/Config")]
public class QLearningConfig : ScriptableObject
{
    [Range(0f, 1f)] public float learningRate = 0.10f;
    [Range(0f, 1f)] public float discountFactor = 0.90f;

    [Range(0f, 1f)] public float initialExploration = 1f;
    [Range(0f, 1f)] public float explorationDecay = 0.998f;
    [Range(0f, 1f)] public float minExploration = 0.01f;

    public int goalReward = 100;
    public int stepPenalty = -1;
    public int invalidActionPenalty = -5;
    public int obstaclePenalty = -10;
    public float revisitPenalty = 0.5f;
    
    [Tooltip("0 = automático según tamaño del grid")]
    public int maxStepsPerEpisode = 0;
    
    [Header("A* Warm-Start")]
    public bool useAStarInitialization = true;
    [Range(1f, 30f)] public float aStarInitWeight = 3f;
    [Range(0f, 1f)] public float aStarInitExplorationRate = 0.05f;
}
