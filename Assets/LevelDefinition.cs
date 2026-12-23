using UnityEngine;

[CreateAssetMenu(menuName = "QLearning/Level Definition")]
public class LevelDefinition : ScriptableObject
{
    [Header("Identidad")]
    public string id = "level_01";
    public string displayName = "Nivel 1";
    [TextArea] public string learningObjective;

    [Header("Mapa")]
    public Vector2Int gridSize = new Vector2Int(12, 12);
    public Vector2Int agentStart = new Vector2Int(1, 5);
    public Vector2Int goalPosition = new Vector2Int(10, 5);
    
    [Header("Estructura (Obstáculos)")]
    public Vector2Int[] walls;
    public Vector2Int[] lava;
    
    [Header("Mecánicas Dinámicas")]
    public Vector2Int[] lasers;
    public Vector2Int pressurePlate = new Vector2Int(-1, -1);

    [Header("Tema Visual")]
    public Color floorColor = new Color(0.2f, 0.15f, 0.1f);
    public Color wallColor = new Color(0.5f, 0.5f, 0.5f);
    public Color lavaColor = new Color(1f, 0.3f, 0f);

    [Header("Aprendizaje")]
    public QLearningConfig learningConfig;
    public int recommendedEpisodes = 100;
}
