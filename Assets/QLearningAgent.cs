using UnityEngine;
using System.Collections.Generic;
using System.IO;

/// <summary>
/// Agente de Q-Learning para pathfinding 2D. Aprende una política de navegación óptima mediante prueba y error,
/// usando la ecuación de Bellman: Q(s,a) ← Q(s,a) + α·[r + γ·maxQ(s',a') - Q(s,a)].
/// Política ε-greedy: con probabilidad ε explora (acción aleatoria), con 1-ε explota (mejor acción según Q).
/// </summary>
public class QLearningAgent : MonoBehaviour
{
    [Header("Configuración")]
    public QLearningConfig config;
    public LevelDefinition levelDefinition;

    [Header("Inicialización")]
    [SerializeField, Range(0f, 10f)] private float initialQValue = 1.0f;
    [Tooltip("Si está activo, el agente NO usa A* automático al iniciar el nivel y necesita los hechizos del jugador para llegar al cofre.")]
    public bool playerGuidedMode = true;

    [Header("Persistencia")]
    [SerializeField] private bool autoSave = true;

    [Header("Visualización")]
    [SerializeField] private bool showHeatmap = true;

    [Header("Estadísticas")]
    [SerializeField] public int currentEpisode;
    [SerializeField] public float episodeReward;
    [SerializeField] public float bestEpisodeReward = float.MinValue;
    [SerializeField] public int stepsInEpisode;
    [SerializeField] public int totalSteps;
    [SerializeField] public float avgEpisodeReward;
    [SerializeField] public float explorationRate = 1.0f;

    /// <summary>Tasa de aprendizaje α: controla cuánto se actualiza Q por cada paso (0=nada, 1=reemplazo total).</summary>
    public float LearningRate => config != null ? config.learningRate : 0.1f;
    /// <summary>Factor de descuento γ: peso de recompensas futuras (0=corto placista, 1=visionario).</summary>
    public float DiscountFactor => config != null ? config.discountFactor : 0.9f;
    /// <summary>Recompensa por alcanzar el objetivo.</summary>
    public int GoalReward => config != null ? config.goalReward : 100;
    /// <summary>Penalización por cada paso (fomenta caminos más cortos).</summary>
    public int StepPenalty => config != null ? config.stepPenalty : -1;
    /// <summary>Penalización por chocar contra un obstáculo.</summary>
    public int ObstaclePenalty => config != null ? config.obstaclePenalty : -10;
    /// <summary>Penalización por acción inválida (fuera del grid).</summary>
    public int InvalidActionPenalty => config != null ? config.invalidActionPenalty : -5;
    /// <summary>Penalización adicional por revisitar una celda (lineal, por cada visita).</summary>
    public float RevisitPenaltyValue => config != null ? config.revisitPenalty : 0.5f;

    // Las 8 acciones disponibles: 0=↓↙, 1=↓, 2=↓↘, 3=←, 4=→, 5=↑↖, 6=↑, 7=↑↗
    private static readonly Vector2Int[] directions = new Vector2Int[]
    {
        new Vector2Int(-1, -1), new Vector2Int(0, -1), new Vector2Int(1, -1),
        new Vector2Int(-1, 0),                                             new Vector2Int(1, 0),
        new Vector2Int(-1, 1),  new Vector2Int(0, 1),  new Vector2Int(1, 1)
    };

    private Grid2D grid;
    [System.Serializable]
    public struct StateKey
    {
        public int x;
        public int y;
        public bool laserActive;
        public StateKey(int x, int y, bool laser) { this.x = x; this.y = y; laserActive = laser; }
        public override bool Equals(object obj) => obj is StateKey other && x == other.x && y == other.y && laserActive == other.laserActive;
        public override int GetHashCode() => x.GetHashCode() ^ y.GetHashCode() ^ laserActive.GetHashCode();
    }

    private Dictionary<StateKey, float[]> qTable;

    public StateKey GetStateKey(int x, int y)
    {
        bool laser = false;
        if (GameController.Instance != null) laser = GameController.Instance.laserActive;
        return new StateKey(x, y, laser);
    }

    public float[] GetStateActions(StateKey key)
    {
        if (qTable == null) return null;
        if (!qTable.TryGetValue(key, out float[] actions))
        {
            actions = new float[8];
            for (int i = 0; i < 8; i++) actions[i] = initialQValue;
            qTable[key] = actions;
        }
        return actions;
    }
    private int gridSizeX, gridSizeY;
    private bool initialized = false;
    private float totalRewardAllEpisodes = 0;

    void Awake() { grid = FindFirstObjectByType<Grid2D>(); }

    void OnApplicationQuit()
    {
        if (initialized && qTable != null)
        {
            SaveQTable();
            Debug.Log("[Q-Learning] Guardado automático al salir. Episodio " + currentEpisode);
        }
    }

    /// <summary>Indica si se debe inicializar la Q-Table usando la heurística de A*.</summary>
    public bool UseAStarInitialization => !playerGuidedMode && (config != null ? config.useAStarInitialization : true);

    void Start()
    {
        if (grid != null) InitializeQTable();
        else Debug.LogError("[Q-Learning] No se encontró Grid2D en la escena.");
    }

    /// <summary>
    /// Inicializa la tabla Q. Primero intenta cargar una tabla guardada desde disco.
    /// Si no existe, crea una nueva con inicialización optimista (initialQValue).
    /// </summary>
    public void InitializeQTable()
    {
        if (LoadQTable()) return;

        gridSizeX = grid.GridSizeX;
        gridSizeY = grid.GridSizeY;
        qTable = new Dictionary<StateKey, float[]>();

        currentEpisode = 0;
        explorationRate = config != null ? config.initialExploration : 1.0f;
        bestEpisodeReward = float.MinValue;
        totalRewardAllEpisodes = 0;
        initialized = true;

        Debug.Log($"[Q-Learning] Tabla Q inicializada: {gridSizeX}x{gridSizeY}x8 (optimista: Q={initialQValue})");
    }

    /// <summary>
    /// Inicializa la Q-Table basándose en la distancia heurística octil de A* hacia el target.
    /// Esto le da al agente un "Warm-Start" guiado para acelerar enormemente el entrenamiento.
    /// </summary>
    public void InitializeFromAStarHeuristic(Node targetNode)
    {
        if (qTable == null || targetNode == null) return;

        int count = 0;
        for (int x = 0; x < gridSizeX; x++)
        {
            for (int y = 0; y < gridSizeY; y++)
            {
                Node node = grid.GetNode(x, y);
                if (node == null || !node.walkable) continue;

                float hCurrent = GetOctileDistance(node, targetNode);

                for (int a = 0; a < 8; a++)
                {
                    Node neighbor = GetNeighborInDirection(node, a);
                    if (neighbor != null && neighbor.walkable)
                    {
                        float hNext = GetOctileDistance(neighbor, targetNode);
                        // El progreso es cuánto nos acerca la acción al target, restando el peso del terreno
                        float improvement = hCurrent - hNext - neighbor.movementPenalty;
                        float weight = config != null ? config.aStarInitWeight : 3f;
                        GetStateActions(GetStateKey(x, y))[a] = improvement * weight;
                        count++;
                    }
                    else
                    {
                        GetStateActions(GetStateKey(x, y))[a] = ObstaclePenalty;
                    }
                }
            }
        }

        float initExploration = config != null ? config.aStarInitExplorationRate : 0.05f;
        explorationRate = initExploration;
        Debug.Log($"[Q-Learning] A* Warm-Start aplicado a Q-Table: {count} celdas pre-entrenadas (ε={initExploration})");
    }

    private float GetOctileDistance(Node nodeA, Node nodeB)
    {
        int dstX = Mathf.Abs(nodeA.gridX - nodeB.gridX);
        int dstY = Mathf.Abs(nodeA.gridY - nodeB.gridY);

        if (dstX > dstY)
            return 14 * dstY + 10 * (dstX - dstY);
        return 14 * dstX + 10 * (dstY - dstX);
    }

    /// <summary>Selecciona la mejor acción conocida para un estado (explotación pura).</summary>
    public int GetBestAction(Node state)
    {
        if (qTable == null) return 0;

        int bestAction = 0;
        float bestValue = float.MinValue;

        for (int a = 0; a < 8; a++)
        {
            float q = GetStateActions(GetStateKey(state.gridX, state.gridY))[a];
            if (q > bestValue) { bestValue = q; bestAction = a; }
        }
        return bestAction;
    }

    /// <summary>Selecciona acción con política ε-greedy: probabilidad ε de explorar (aleatoria), 1-ε de explotar (GetBestAction).</summary>
    public int GetAction(Node state)
    {
        if (qTable == null) return Random.Range(0, 8);
        return Random.value < explorationRate ? Random.Range(0, 8) : GetBestAction(state);
    }

    /// <summary>Retorna el nodo vecino en la dirección de la acción (0-7), o null si la acción lleva fuera del grid o atraviesa una esquina bloqueada.</summary>
    public Node GetNeighborInDirection(Node node, int action)
    {
        int nx = node.gridX + directions[action].x;
        int ny = node.gridY + directions[action].y;

        if (nx < 0 || nx >= gridSizeX || ny < 0 || ny >= gridSizeY) return null;

        if (directions[action].x != 0 && directions[action].y != 0)
        {
            if (!grid.GetNode(node.gridX + directions[action].x, node.gridY).walkable ||
                !grid.GetNode(node.gridX, node.gridY + directions[action].y).walkable)
                return null;
        }

        return grid.GetNode(nx, ny);
    }

    /// <summary>
    /// Calcula la recompensa para una transición. Incluye:
    /// - goalReward si alcanza el objetivo
    /// - invalidActionPenalty si la acción es inválida
    /// - obstaclePenalty si el destino es obstáculo o lava
    /// - stepPenalty + movementPenalty del terreno + proximityBonus por acercarse al objetivo
    /// </summary>
    public float GetReward(Node currentNode, Node nextNode, int action, bool reachedGoal, Node targetNode)
    {
        if (reachedGoal) return GoalReward;
        if (nextNode == null) return InvalidActionPenalty;
        if (nextNode.isLava) return ObstaclePenalty * 5; // Penalización extrema si toca lava para desalentar por completo
        if (!nextNode.walkable) return ObstaclePenalty;

        float prevDist = Vector2.Distance(currentNode.worldPosition, targetNode.worldPosition);
        float newDist = Vector2.Distance(nextNode.worldPosition, targetNode.worldPosition);
        float proximityBonus = (prevDist - newDist) * 5f;

        float playerBonus = nextNode.playerRewardIncentive;

        return StepPenalty - nextNode.movementPenalty + proximityBonus + playerBonus;
    }

    /// <summary>
    /// Propaga los incentivos del jugador de forma localizada (cuando playerGuidedMode está activo)
    /// para que el agente obedezca los hechizos sin auto-resolver todo el laberinto con A*.
    /// </summary>
    public void PropagatePlayerGuidance(Node targetNode)
    {
        if (qTable == null || !initialized || targetNode == null) return;

        if (!playerGuidedMode)
        {
            PropagateQValues(targetNode);
            return;
        }

        // Propagación corta (8 barridos): los hechizos del jugador guían al agente,
        // pero el cofre SIEMPRE domina matemáticamente sobre cualquier pintura verde
        // para evitar que el mago esquive o orbite alrededor del tesoro.
        float goalQ = GoalReward;
        float nonGoalMaxQ = goalQ * 0.85f;
        float greenBonusScale = 0.25f; // Evita que positiveIncentive=80 sature la tabla Q

        for (int iter = 0; iter < 8; iter++)
        {
            for (int x = 0; x < gridSizeX; x++)
            {
                for (int y = 0; y < gridSizeY; y++)
                {
                    Node node = grid.GetNode(x, y);
                    if (node == null || !node.walkable || node == targetNode) continue;

                    for (int a = 0; a < 8; a++)
                    {
                        Node neighbor = GetNeighborInDirection(node, a);
                        if (neighbor == targetNode)
                        {
                            // El cofre siempre tiene la recompensa máxima absoluta
                            GetStateActions(GetStateKey(x, y))[a] = goalQ;
                            continue;
                        }

                        float r;
                        if (neighbor == null)
                            r = InvalidActionPenalty;
                        else if (neighbor.isLava)
                            r = ObstaclePenalty * 5;
                        else if (!neighbor.walkable)
                            r = ObstaclePenalty;
                        else
                        {
                            float shapedSpell = neighbor.playerRewardIncentive > 0f
                                ? Mathf.Min(neighbor.playerRewardIncentive * greenBonusScale, 18f)
                                : Mathf.Max(neighbor.playerRewardIncentive * 0.5f, -40f);
                            r = StepPenalty - neighbor.movementPenalty + shapedSpell;
                        }

                        float maxNextQ = 0;
                        if (neighbor != null && neighbor.walkable)
                        {
                            maxNextQ = float.MinValue;
                            for (int na = 0; na < 8; na++)
                            {
                                float q = GetStateActions(GetStateKey(neighbor.gridX, neighbor.gridY))[na];
                                if (q > maxNextQ) maxNextQ = q;
                            }
                        }

                        float updatedQ = r + DiscountFactor * maxNextQ;
                        // Nunca permitir que una celda intermedia supere el valor del cofre
                        if (updatedQ > nonGoalMaxQ) updatedQ = nonGoalMaxQ;
                        GetStateActions(GetStateKey(x, y))[a] = updatedQ;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Realiza barridos rápidos de programación dinámica para propagar los valores Q instantáneamente
    /// cuando el jugador pinta recompensas/castigos.
    /// </summary>
    public void PropagateQValues(Node targetNode)
    {
        if (qTable == null || !initialized || targetNode == null) return;

        // Aumentamos a 40 barridos e implementamos actualización completa (DP Value Iteration)
        // para garantizar que los valores del objetivo alcancen cada rincón de la cuadrícula.
        for (int iter = 0; iter < 40; iter++)
        {
            for (int x = 0; x < gridSizeX; x++)
            {
                for (int y = 0; y < gridSizeY; y++)
                {
                    Node node = grid.GetNode(x, y);
                    if (node == null || !node.walkable || node == targetNode) continue;

                    for (int a = 0; a < 8; a++)
                    {
                        Node neighbor = GetNeighborInDirection(node, a);
                        float r = GetReward(node, neighbor, a, neighbor == targetNode, targetNode);

                        float maxNextQ = 0;
                        if (neighbor != null && neighbor.walkable && neighbor != targetNode)
                        {
                            maxNextQ = float.MinValue;
                            for (int na = 0; na < 8; na++)
                            {
                                float q = GetStateActions(GetStateKey(neighbor.gridX, neighbor.gridY))[na];
                                if (q > maxNextQ) maxNextQ = q;
                            }
                        }

                        // Ecuación de Bellman directa (Programación Dinámica pura)
                        GetStateActions(GetStateKey(x, y))[a] = r + DiscountFactor * maxNextQ;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Actualiza la tabla Q usando la ecuación de Bellman:
    /// Q(s,a) = Q(s,a) + α · [r + γ · max Q(s',a') - Q(s,a)].
    /// Si nextState es terminal (objetivo, obstáculo o nulo), maxNextQ = 0.
    /// </summary>
    public void UpdateQ(Node state, int action, float reward, Node nextState, Node targetNode)
    {
        if (qTable == null) return;

        float maxNextQ = 0;
        if (nextState != null && nextState.walkable && nextState != targetNode)
        {
            maxNextQ = float.MinValue;
            for (int a = 0; a < 8; a++)
            {
                float q = GetStateActions(GetStateKey(nextState.gridX, nextState.gridY))[a];
                if (q > maxNextQ) maxNextQ = q;
            }
        }

        float currentQ = GetStateActions(GetStateKey(state.gridX, state.gridY))[action];
        GetStateActions(GetStateKey(state.gridX, state.gridY))[action] = currentQ + LearningRate * (reward + DiscountFactor * maxNextQ - currentQ);
    }

    /// <summary>Decae la tasa de exploración ε multiplicándola por explorationDecay, sin bajar de minExplorationRate.</summary>
    public void DecayExploration()
    {
        if (config != null)
        {
            explorationRate *= config.explorationDecay;
            if (explorationRate < config.minExploration)
                explorationRate = config.minExploration;
        }
    }

    /// <summary>
    /// Finaliza un episodio: incrementa contador, actualiza estadísticas (mejor recompensa, promedio),
    /// resetea contadores del episodio, decae ε y guarda la tabla si autoSave está activo.
    /// </summary>
    public void EndEpisode()
    {
        currentEpisode++;
        totalRewardAllEpisodes += episodeReward;
        avgEpisodeReward = totalRewardAllEpisodes / currentEpisode;

        if (episodeReward > bestEpisodeReward)
            bestEpisodeReward = episodeReward;

        episodeReward = 0;
        stepsInEpisode = 0;
        DecayExploration();

        if (autoSave) SaveQTable();
    }

    /// <summary>Indica si la tabla Q ya fue inicializada (en memoria).</summary>
    public bool IsInitialized => initialized;

    /// <summary>Retorna la tasa de exploración actual ε.</summary>
    public float GetExplorationRate() => explorationRate;

    /// <summary>Retorna el máximo de pasos por episodio: el valor configurado o (gridSizeX+gridSizeY)*3 si está en 0.</summary>
    public int GetMaxStepsPerEpisode()
    {
        if (config != null && config.maxStepsPerEpisode > 0) return config.maxStepsPerEpisode;
        return Mathf.Max(100, (gridSizeX + gridSizeY) * 3);
    }

    /// <summary>Valor de penalización por revisitar una celda.</summary>
    public float GetRevisitPenalty() => config != null ? config.revisitPenalty : 0.5f;

    /// <summary>Ruta completa del archivo de guardado de la tabla Q en persistentDataPath.</summary>
    public string GetSavePath() 
    {
        string lvlId = levelDefinition != null ? levelDefinition.id : "default";
        string size = grid != null ? $"{grid.GridSizeX}x{grid.GridSizeY}" : "unknown";
        return Path.Combine(Application.persistentDataPath, $"qtable_{lvlId}_{size}.dat");
    }

    /// <summary>Elimina el archivo de guardado de la tabla Q del disco.</summary>
    [ContextMenu("Delete Saved Q-Table")]
    public void DeleteSavedQTable()
    {
        string path = GetSavePath();
        if (File.Exists(path)) { File.Delete(path); Debug.Log("[Q-Learning] Archivo de guardado eliminado."); }
        else Debug.Log("[Q-Learning] No hay archivo de guardado que eliminar.");
    }

    /// <summary>Resetea la tabla Q en memoria con valores iniciales optimistas. No afecta el archivo en disco.</summary>
    [ContextMenu("Reset Q-Table (Memory)")]
    public void ResetQTable()
    {
        if (grid == null) grid = FindFirstObjectByType<Grid2D>();
        if (grid == null) return;

        gridSizeX = grid.GridSizeX;
        gridSizeY = grid.GridSizeY;
        qTable = new Dictionary<StateKey, float[]>();

        currentEpisode = 0;
        explorationRate = config != null ? config.initialExploration : 1.0f;
        bestEpisodeReward = float.MinValue;
        totalRewardAllEpisodes = 0;
        episodeReward = 0;
        stepsInEpisode = 0;
        totalSteps = 0;
        avgEpisodeReward = 0;
        initialized = true;

        Debug.Log($"[Q-Learning] Tabla Q reseteada en memoria ({gridSizeX}x{gridSizeY}x8, Q={initialQValue})");
    }

    /// <summary>Guarda la tabla Q a disco en formato binario: dimensiones, episodio, ε, y todos los valores Q.</summary>
    public void SaveQTable()
    {
        if (qTable == null || !initialized) { Debug.LogWarning("[Q-Learning] No hay tabla Q que guardar."); return; }

        string path = GetSavePath();
        using (BinaryWriter writer = new BinaryWriter(File.Open(path, FileMode.Create)))
        {
            writer.Write(gridSizeX);
            writer.Write(gridSizeY);
            writer.Write(currentEpisode);
            writer.Write(explorationRate);
            
            writer.Write(qTable.Count);
            foreach (var kvp in qTable)
            {
                writer.Write(kvp.Key.x);
                writer.Write(kvp.Key.y);
                writer.Write(kvp.Key.laserActive);
                for (int a = 0; a < 8; a++)
                    writer.Write(kvp.Value[a]);
            }
        }
        Debug.Log($"[Q-Learning] Tabla Q guardada ({gridSizeX}x{gridSizeY}x8, ep.{currentEpisode})");
    }

    /// <summary>Verifica si existe un archivo de guardado en disco.</summary>
    public bool HasSavedData() => File.Exists(GetSavePath());

    /// <summary>Carga la tabla Q desde disco. Retorna true si se cargó correctamente, false si no existe o las dimensiones no coinciden.</summary>
    public bool LoadQTable()
    {
        string path = GetSavePath();
        if (!File.Exists(path)) { Debug.Log($"[Q-Learning] No hay archivo de guardado en: {path}"); return false; }

        try
        {
            using (BinaryReader reader = new BinaryReader(File.Open(path, FileMode.Open)))
            {
                int sx = reader.ReadInt32();
                int sy = reader.ReadInt32();

                if (sx != grid.GridSizeX || sy != grid.GridSizeY)
                {
                    Debug.LogWarning("[Q-Learning] Dimensiones de grilla no coinciden (guardado: " +
                                     $"{sx}x{sy}, actual: {grid.GridSizeX}x{grid.GridSizeY}). Se ignorará la tabla guardada.");
                    return false;
                }

                gridSizeX = sx;
                gridSizeY = sy;
                qTable = new Dictionary<StateKey, float[]>();

                currentEpisode = reader.ReadInt32();
                explorationRate = reader.ReadSingle();

                int count = reader.ReadInt32();
                for (int i = 0; i < count; i++)
                {
                    int x = reader.ReadInt32();
                    int y = reader.ReadInt32();
                    bool laser = reader.ReadBoolean();
                    float[] actions = new float[8];
                    for (int a = 0; a < 8; a++)
                        actions[a] = reader.ReadSingle();
                    qTable[new StateKey(x, y, laser)] = actions;
                }
            }

            initialized = true;
            Debug.Log($"[Q-Learning] Tabla Q cargada ({gridSizeX}x{gridSizeY}x8, ep.{currentEpisode})");
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Q-Learning] Error al cargar tabla Q: {e.Message}\nRuta: {path}");
            return false;
        }
    }

    /// <summary>Retorna el valor Q para un par estado-acción específico.</summary>
    public float GetQValue(int x, int y, int a)
    {
        if (qTable == null) return 0;
        return GetStateActions(GetStateKey(x, y))[a];
    }

    /// <summary>
    /// Selecciona la mejor acción considerando nodos caminables y penalización por regresar sobre los propios pasos.
    /// Usado por la IA del robot y por la línea visualizadora para garantizar sincronización perfecta.
    /// </summary>
    public int GetNextBestAction(Node currentNode, Node previousNode, HashSet<Node> visited)
    {
        Node goalNode = null;
        if (GameController.Instance != null && GameController.Instance.target != null && grid != null)
            goalNode = grid.NodeFromWorldPoint(GameController.Instance.target.position);

        // Si el cofre es adyacente y alcanzable, entrar siempre en él de inmediato
        if (goalNode != null)
        {
            for (int a = 0; a < 8; a++)
            {
                Node neighbor = GetNeighborInDirection(currentNode, a);
                if (neighbor != null && neighbor == goalNode && neighbor.walkable)
                    return a;
            }
        }

        int bestAction = -1;
        float bestQ = float.MinValue;

        for (int a = 0; a < 8; a++)
        {
            Node neighbor = GetNeighborInDirection(currentNode, a);
            if (neighbor != null && neighbor.walkable)
            {
                if (visited != null && visited.Contains(neighbor)) continue;

                float qVal = GetQValue(currentNode.gridX, currentNode.gridY, a);
                if (previousNode != null && neighbor == previousNode)
                {
                    qVal -= 50f; // Penalizar U-turn
                }

                if (qVal > bestQ)
                {
                    bestQ = qVal;
                    bestAction = a;
                }
            }
        }

        // En modo guiado por el jugador, no caminar a ciegas bordeando paredes
        // cuando la tabla Q todavía no tiene ninguna señal de hechizos ni del cofre.
        if (playerGuidedMode && bestAction != -1 && bestQ <= initialQValue + 0.01f)
            return -1;

        return bestAction;
    }

    /// <summary>Retorna el valor Q máximo para un nodo (útil para visualización y normalización).</summary>
    public float GetMaxQValue(int x, int y)
    {
        if (qTable == null) return 0;
        float maxQ = float.MinValue;
        float[] actions = GetStateActions(GetStateKey(x, y));
        for (int a = 0; a < 8; a++)
            if (actions[a] > maxQ) maxQ = actions[a];
        return maxQ;
    }

    /// <summary>Normaliza el valor Q máximo de un nodo entre 0 y 1 para colorear el heatmap. Si todos los Q son negativos, escala linealmente.</summary>
    public float GetNormalizedQ(int x, int y)
    {
        float maxQ = GetMaxQValue(x, y);
        if (maxQ <= 0) return Mathf.Clamp01((maxQ - ObstaclePenalty) / (GoalReward - ObstaclePenalty));
        return Mathf.Clamp01(maxQ / GoalReward);
    }

    /// <summary>Dibuja un heatmap en la vista Scene: rojo = Q bajo, amarillo = Q medio, verde = Q alto.</summary>
    void OnDrawGizmos()
    {
        if (!Application.isPlaying || !showHeatmap || qTable == null || grid == null) return;

        for (int x = 0; x < gridSizeX; x++)
        {
            for (int y = 0; y < gridSizeY; y++)
            {
                Node node = grid.GetNode(x, y);
                if (node == null || !node.walkable) continue;

                float normalizedQ = GetNormalizedQ(x, y);
                Gizmos.color = new Color(1.0f - normalizedQ, normalizedQ, 0f, 0.5f);
                Gizmos.DrawCube(node.worldPosition, Vector3.one * (grid.NodeDiameter - 0.2f));
            }
        }
    }
}
