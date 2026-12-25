using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Unidad que puede usar A* o Q-Learning para moverse hacia un objetivo.
/// Modos: AStar (ruta óptima con conocimiento del mapa), QLearning (ejecuta política aprendida),
/// QLearningTraining (entrena al agente por episodios con exploración ε-greedy).
/// </summary>
public class Unit : MonoBehaviour
{
    /// <summary>Modos de IA disponibles para la unidad.</summary>
    public enum AiMode
    {
        /// <summary>Algoritmo A* tradicional: calcula la ruta más corta con conocimiento completo del mapa.</summary>
        AStar,
        /// <summary>Ejecuta la política Q-Learning aprendida (explotación pura, sin exploración).</summary>
        QLearning,
        /// <summary>Entrena al agente Q-Learning con exploración ε-greedy y actualización de la tabla Q.</summary>
        QLearningTraining
    }

    [Header("Modo de IA")]
    /// <summary>Modo actual de IA: AStar, QLearning o QLearningTraining.</summary>
    public AiMode aiMode = AiMode.AStar;

    [Header("Objetivos")]
    /// <summary>Posición destino a la que la unidad debe llegar.</summary>
    public Transform target;
    /// <summary>Posición inicial desde donde la unidad comienza cada episodio.</summary>
    public Transform startPosition;

    [Header("Movimiento")]
    /// <summary>Velocidad de movimiento en unidades por segundo.</summary>
    public float speed = 5;

    [Header("Entrenamiento")]
    /// <summary>True = teletransporte entre nodos (rápido), False = animación suave con MoveSmoothly.</summary>
    public bool fastTraining = true;

    [Header("Q-Learning")]
    /// <summary>Referencia al agente Q-Learning que maneja la tabla Q y las políticas.</summary>
    public QLearningAgent qlAgent;

    [Header("Sprite")]
    /// <summary>SpriteRenderer para mostrar y voltear el sprite según la dirección de movimiento.</summary>
    public SpriteRenderer spriteRenderer;

    [SerializeField] private bool facingRight = true;
    private Vector3[] path;
    private int targetIndex;
    private Grid2D grid;
    private Coroutine qlCoroutine;
    private AiMode previousAiMode;
    private List<Vector3> qlPath = new List<Vector3>();
    private SpriteAnimator animator;

    /// <summary>Cuando es true, el personaje espera que el jugador presione Espacio para iniciar.</summary>
    [HideInInspector] public bool waitingForStart = true;

    void Start()
    {
        grid = FindFirstObjectByType<Grid2D>();
        previousAiMode = aiMode;

        animator = GetComponent<SpriteAnimator>();
        if (animator == null) animator = GetComponentInChildren<SpriteAnimator>();

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        // El personaje espera a que el jugador presione Espacio
        waitingForStart = true;
        Debug.Log("[Unit] Listo. Presiona ESPACIO para iniciar.");
    }

    void Update()
    {
        // ── Detectar Espacio para iniciar o reiniciar el personaje ──────────
        if (waitingForStart)
        {
            bool spacePressed = UnityEngine.InputSystem.Keyboard.current != null &&
                                UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame;
            if (spacePressed)
            {
                // Si está en modo guiado y no se ha lanzado ningún hechizo, avisar con burbuja
                if (GameController.Instance != null && qlAgent != null && qlAgent.playerGuidedMode &&
                    GameController.Instance.spellsUsedThisLevel == 0)
                {
                    if (JuiceManager.Instance != null)
                        JuiceManager.Instance.ShowSpeechBubble(transform, "¡Guíame primero!", 2.0f);
                    if (SoundManager.Instance != null)
                        SoundManager.Instance.Play(SoundManager.SoundType.Blocked);
                    return;
                }

                waitingForStart = false;
                LaunchMovement();
            }
            return; // No procesar cambio de modo mientras espera
        }

        if (Application.isPlaying && aiMode != previousAiMode)
        {
            if (aiMode == AiMode.QLearning || aiMode == AiMode.QLearningTraining ||
                previousAiMode == AiMode.QLearning || previousAiMode == AiMode.QLearningTraining)
            {
                Debug.Log($"[Unit] Modo cambiado: {previousAiMode} → {aiMode}");

                if (qlCoroutine != null) { StopCoroutine(qlCoroutine); qlCoroutine = null; }

                if (aiMode == AiMode.QLearning || aiMode == AiMode.QLearningTraining)
                {
                    if (ValidateQLearning()) qlCoroutine = StartCoroutine(QLearningRoutine());
                }
            }
            previousAiMode = aiMode;
        }
    }

    /// <summary>Lanza el movimiento según el modo de IA activo.</summary>
    private void LaunchMovement()
    {
        // Limpiar estado de victoria si el jugador reinicia manualmente
        if (GameController.Instance != null) GameController.Instance.victoryAchieved = false;

        switch (aiMode)
        {
            case AiMode.AStar:
                if (target == null) { Debug.LogError("[Unit] No hay target asignado."); break; }
                PathRequestManager.RequestPath(transform.position, target.position, OnPathFound);
                break;

            case AiMode.QLearning:
            case AiMode.QLearningTraining:
                if (ValidateQLearning()) qlCoroutine = StartCoroutine(QLearningRoutine());
                break;
        }
        Debug.Log("[Unit] ¡Personaje iniciado por Espacio!");
    }

    /// <summary>Verifica que las referencias de Q-Learning (qlAgent, target) estén configuradas. Busca automáticamente si están ausentes.</summary>
    private bool ValidateQLearning()
    {
        if (qlAgent == null) qlAgent = FindFirstObjectByType<QLearningAgent>();
        if (qlAgent == null) { Debug.LogError("[Unit] No se encontró QLearningAgent en la escena."); return false; }
        if (target == null) { Debug.LogError("[Unit] No hay target asignado."); return false; }
        return true;
    }

    /// <summary>
    /// Bucle único de Q-Learning. Se adapta según el modo:
    /// - QLearningTraining: ejecuta RunEpisode en bucle infinito con ε-greedy, actualiza Q,
    ///   al llegar al objetivo finaliza el entrenamiento, cambia a QLearning y ejecuta la política.
    /// - QLearning: carga la tabla guardada y ejecuta RunEpisode una vez con GetBestAction.
    /// </summary>
    IEnumerator QLearningRoutine()
    {
        yield return new WaitForSeconds(0.1f);

        if (!qlAgent.IsInitialized)
        {
            if (!qlAgent.LoadQTable()) { Debug.Log("[Q-Learning] No hay tabla guardada, creando tabla nueva..."); qlAgent.InitializeQTable(); }
        }

        Node targetNode = grid.NodeFromWorldPoint(target.position);
        if (!targetNode.walkable) { Debug.LogError("[Q-Learning] El nodo objetivo no es caminable."); yield break; }

        if (qlAgent.UseAStarInitialization && qlAgent.IsInitialized)
        {
            qlAgent.InitializeFromAStarHeuristic(targetNode);
            // IMPORTANTE: propagar incentivos de hechizos sobre el warm-start de A*
            // Sin este paso, los hechizos de atracción/repulsión no tienen efecto
            qlAgent.PropagateQValues(targetNode);
        }

        bool isTraining = (aiMode == AiMode.QLearningTraining);

        if (isTraining)
        {
            Vector3 checkStartPos = startPosition != null ? startPosition.position : transform.position;
            Node checkStartNode = grid.NodeFromWorldPoint(checkStartPos);
            if (!checkStartNode.walkable)
            {
                Debug.LogError("[Q-Learning] La posición inicial no es caminable. Ajusta startPosition o la posición del GameObject antes de entrenar.");
                yield break;
            }

            Debug.Log($"[Q-Learning] Iniciando ENTRENAMIENTO (ε={qlAgent.GetExplorationRate():F3})");
            while (aiMode == AiMode.QLearningTraining)
                yield return StartCoroutine(RunEpisode(targetNode, isTraining: true));

            Debug.Log($"[Q-Learning] Ejecutando política aprendida...");
            Vector3 execStart = startPosition != null ? startPosition.position : transform.position;
            transform.position = execStart;
            yield return StartCoroutine(RunEpisode(targetNode, isTraining: false));
            Debug.Log("[Q-Learning] Ejecución completada.");
        }
        else
        {
            // No requerir archivo en disco si ya está inicializado en memoria (por ejemplo, con warm-start de A*)
            if (!qlAgent.IsInitialized)
            {
                if (!qlAgent.LoadQTable())
                {
                    Debug.Log("[Q-Learning] No hay tabla guardada, inicializando tabla nueva...");
                    qlAgent.InitializeQTable();
                    if (target != null && qlAgent.UseAStarInitialization)
                    {
                        qlAgent.InitializeFromAStarHeuristic(targetNode);
                        qlAgent.PropagateQValues(targetNode);
                    }
                }
            }

            Debug.Log("[Q-Learning] Iniciando EJECUCIÓN de política aprendida...");

            // Reintentar hasta 5 veces si el agente se queda sin camino
            int maxRetries = 5;
            int retries = 0;
            bool reached = false;
            while (!reached && retries < maxRetries)
            {
                if (retries > 0)
                {
                    Debug.Log($"[Q-Learning] Reintento {retries}/{maxRetries}: reinicializando tabla Q con A*...");
                    qlAgent.InitializeQTable();
                    if (qlAgent.UseAStarInitialization)
                    {
                        qlAgent.InitializeFromAStarHeuristic(targetNode);
                        qlAgent.PropagateQValues(targetNode);
                    }
                    yield return new WaitForSeconds(0.15f);
                }
                yield return StartCoroutine(RunEpisode(targetNode, isTraining: false, onReached: () => reached = true));
                retries++;
            }

            if (!reached)
                Debug.LogWarning("[Q-Learning] El agente no pudo llegar al objetivo tras " + maxRetries + " intentos.");
            else
                Debug.Log("[Q-Learning] Ejecución completada.");
        }
    }

    /// <summary>
    /// Ejecuta un episodio (intento de ir del inicio al objetivo).
    /// En training: usa ε-greedy, calcula recompensas, actualiza Q, y al llegar al objetivo
    /// llama a EndEpisode, guarda, cambia a modo QLearning y sale del bucle.
    /// En ejecución: usa GetBestAction con fallback ante acciones inválidas y anti-U-turn.
    /// </summary>
    IEnumerator RunEpisode(Node targetNode, bool isTraining, System.Action onReached = null)
    {
        Vector3 startPos = startPosition != null ? startPosition.position : transform.position;
        transform.position = startPos;

        qlPath.Clear();
        qlPath.Add(transform.position);

        Node startNode = grid.NodeFromWorldPoint(startPos);
        if (!startNode.walkable) { Debug.LogWarning("[Q-Learning] El nodo inicial no es caminable."); yield break; }

        Node currentNode = startNode;
        Node previousNode = null;
        int stepCount = 0;
        int maxSteps = qlAgent.GetMaxStepsPerEpisode();
        Dictionary<(int, int), int> visitCount = new Dictionary<(int, int), int>();
        visitCount[(startNode.gridX, startNode.gridY)] = 1;

        while (stepCount < maxSteps)
        {
            int action;
            Node nextNode;

            if (isTraining)
            {
                int attempts = 0;
                do { action = qlAgent.GetAction(currentNode); nextNode = qlAgent.GetNeighborInDirection(currentNode, action); attempts++; }
                while ((nextNode == null || !nextNode.walkable) && attempts < 10);
                if (nextNode == null || !nextNode.walkable)
                {
                    for (int a = 0; a < 8; a++) { Node n = qlAgent.GetNeighborInDirection(currentNode, a); if (n != null && n.walkable) { action = a; nextNode = n; break; } }
                }
            }
            else
            {
                // Construir conjunto de nodos muy visitados para evitar ciclos
                HashSet<Node> avoidSet = new HashSet<Node>();
                foreach (var kv in visitCount)
                {
                    if (kv.Value >= 2) // Evitar nodos visitados 2+ veces
                    {
                        Node n = grid.GetNode(kv.Key.Item1, kv.Key.Item2);
                        if (n != null) avoidSet.Add(n);
                    }
                }

                action = qlAgent.GetNextBestAction(currentNode, previousNode, avoidSet.Count > 0 ? avoidSet : null);

                // Si no hay acción disponible evitando repetidos, intentar sin restricción
                if (action == -1)
                {
                    avoidSet.Clear();
                    action = qlAgent.GetNextBestAction(currentNode, previousNode, null);
                }

                if (action != -1)
                {
                    nextNode = qlAgent.GetNeighborInDirection(currentNode, action);
                }
                else
                {
                    action = 0;
                    nextNode = null;
                    GameEvents.RaiseInvalidActionAttempted(transform.position);
                }
            }

            if (isTraining)
            {
                bool reachedGoal = (nextNode == targetNode);
                float reward = qlAgent.GetReward(currentNode, nextNode, action, reachedGoal, targetNode);
                if (nextNode != null)
                {
                    visitCount.TryGetValue((nextNode.gridX, nextNode.gridY), out int count);
                    visitCount[(nextNode.gridX, nextNode.gridY)] = count + 1;
                    reward -= count * qlAgent.GetRevisitPenalty();
                }
                qlAgent.UpdateQ(currentNode, action, reward, nextNode, targetNode);
                qlAgent.episodeReward += reward;
                qlAgent.stepsInEpisode++;
                qlAgent.totalSteps++;
            }
            else
            {
                // Consumir batería en modo juego y actualizar tabla Q sobre la marcha para aprendizaje continuo
                if (GameController.Instance != null)
                {
                    GameController.Instance.ConsumeBatteryStep();
                }
                if (nextNode != null)
                {
                    // Registrar visita para el anti-ciclo
                    visitCount.TryGetValue((nextNode.gridX, nextNode.gridY), out int visitCnt);
                    visitCount[(nextNode.gridX, nextNode.gridY)] = visitCnt + 1;

                    bool reachedGoal = (nextNode == targetNode);
                    float reward = qlAgent.GetReward(currentNode, nextNode, action, reachedGoal, targetNode);
                    // Penalizar revisitas en modo ejecución también
                    if (visitCnt > 0) reward -= visitCnt * qlAgent.GetRevisitPenalty();
                    qlAgent.UpdateQ(currentNode, action, reward, nextNode, targetNode);
                }
            }

            if (nextNode != null && nextNode.walkable)
            {
                previousNode = currentNode;
                bool teleport = fastTraining && isTraining;
                if (teleport) { transform.position = nextNode.worldPosition; currentNode = nextNode; }
                else { yield return StartCoroutine(MoveSmoothly(nextNode.worldPosition)); currentNode = grid.NodeFromWorldPoint(transform.position); }
                qlPath.Add(currentNode.worldPosition);

                // Disparar evento de paso para la vista
                GameEvents.RaiseAgentStepped(new AgentStepData {
                    position = currentNode.worldPosition,
                    reward = currentNode.playerRewardIncentive,
                    isTraining = isTraining,
                    reachedGoal = false,
                    invalidAction = false
                });

                if (nextNode == targetNode)
                {
                    if (isTraining)
                    {
                        qlAgent.EndEpisode();
                        SaveQTable();
                        aiMode = AiMode.QLearning;
                        previousAiMode = AiMode.QLearning;
                        qlCoroutine = null;
                        Debug.Log($"[Q-Learning] Entrenado en episodio #{qlAgent.currentEpisode}");
                    }
                    else
                    {
                        onReached?.Invoke();
                        if (GameController.Instance != null)
                        {
                            GameController.Instance.ReportVictory();
                            GameEvents.RaiseTargetReached(nextNode.worldPosition);
                        }
                        else
                        {
                            Debug.Log($"<color=green>Te toque corre</color>");
                        }
                    }
                    break;
                }
            }
            else
            {
                if (!isTraining) Debug.LogWarning("[Q-Learning] La ruta aprendida encontró un obstáculo/borde. ¿El agente fue entrenado correctamente?");
                break;
            }

            stepCount++;
            yield return null;
        }

        if (animator != null) animator.SetDirection(Vector2.down, false); // Detener caminata al finalizar el bucle del episodio

        if (isTraining)
        {
            float lastReward = qlAgent.episodeReward;
            qlAgent.EndEpisode();
            Debug.Log($"[Q-Learning] Episodio #{qlAgent.currentEpisode} | Recompensa: {lastReward:F2} | Mejor: {qlAgent.bestEpisodeReward:F2} | ε: {qlAgent.GetExplorationRate():F3} | Pasos: {qlAgent.stepsInEpisode}");
            yield return new WaitForSeconds(fastTraining ? 0.02f : 0.2f);
        }
    }

    /// <summary>Guarda la tabla Q actual a disco.</summary>
    public void SaveQTable() { if (qlAgent != null && qlAgent.IsInitialized) qlAgent.SaveQTable(); }

    /// <summary>Reinicia el Q-Learning desde cero con warm-start A*. Llamado por GameController en Reset.
    /// Tras el reinicio el personaje vuelve a esperar que el jugador presione Espacio.</summary>
    public IEnumerator RestartQLearning()
    {
        yield return new WaitForSeconds(0.15f); // Dar tiempo a DungeonLevelBuilder para recolocar objetos
        if (!ValidateQLearning()) yield break;

        // Resetear la tabla en memoria SIN intentar cargar de disco (InitializeQTable hace LoadQTable)
        // ResetGame() ya se encargó de preparar el warm-start antes de llamarnos.
        // Aquí solo refrescamos la propagación por si el target cambió.
        Node targetNode = grid.NodeFromWorldPoint(target.position);
        if (targetNode != null && qlAgent != null && qlAgent.IsInitialized)
        {
            if (qlAgent.UseAStarInitialization)
            {
                qlAgent.InitializeFromAStarHeuristic(targetNode);
                qlAgent.PropagateQValues(targetNode);
            }
        }
        else if (targetNode != null && qlAgent != null && !qlAgent.IsInitialized)
        {
            // Solo si no está inicializada, crear tabla nueva (nunca cargar de disco aquí)
            qlAgent.ResetQTable();
            if (qlAgent.UseAStarInitialization)
            {
                qlAgent.InitializeFromAStarHeuristic(targetNode);
                qlAgent.PropagateQValues(targetNode);
            }
        }

        // Volver a modo espera — el jugador debe presionar Espacio para continuar
        waitingForStart = true;
        Debug.Log("[Unit] Mazmorra reiniciada. Presiona ESPACIO para continuar.");
    }

    /// <summary>Detiene el entrenamiento y ejecuta la política aprendida.</summary>
    [ContextMenu("Stop Training & Execute Policy")]
    public void StopTrainingAndExecute()
    {
        if (qlCoroutine != null) { StopCoroutine(qlCoroutine); qlCoroutine = null; }
        SaveQTable();
        aiMode = AiMode.QLearning;
        previousAiMode = AiMode.QLearning;
        qlCoroutine = StartCoroutine(QLearningRoutine());
    }

    /// <summary>Guarda la tabla Q y detiene todo movimiento. Accesible desde el Inspector.</summary>
    [ContextMenu("Save Q-Table & Stop")]
    public void SaveAndStop()
    {
        if (qlCoroutine != null) { StopCoroutine(qlCoroutine); qlCoroutine = null; }
        SaveQTable();
        aiMode = AiMode.AStar;
        previousAiMode = AiMode.AStar;
        qlPath.Clear();
        Debug.Log("[Unit] Tabla Q guardada. Unidad detenida.");
    }

    /// <summary>Mueve la unidad suavemente hacia targetPos usando Vector3.MoveTowards, volteando el sprite según la dirección.</summary>
    IEnumerator MoveSmoothly(Vector3 targetPos)
    {
        Vector3 dir = targetPos - transform.position;
        if (animator != null) animator.SetDirection(dir, true); // Iniciar caminata direccional

        while (Vector3.Distance(transform.position, targetPos) > 0.05f)
        {
            float mult = GameController.Instance != null ? GameController.Instance.speedMultiplier : 1f;
            transform.position = Vector3.MoveTowards(transform.position, targetPos, speed * mult * Time.deltaTime);
            yield return null;
        }
        transform.position = targetPos;
    }

    /// <summary>Callback recibido del PathRequestManager cuando A* encuentra (o no) una ruta. Inicia FollowPath si fue exitosa.</summary>
    public void OnPathFound(Vector3[] newPath, bool pathSuccessful)
    {
        if (pathSuccessful) 
        { 
            path = newPath; 
            targetIndex = 0; 
            StopCoroutine("FollowPath"); 
            StartCoroutine("FollowPath"); 
        }
        else
        {
            GameEvents.RaiseInvalidActionAttempted(transform.position);
        }
    }

    /// <summary>Corrutina que sigue la ruta calculada por A*, waypoint por waypoint, moviendo la unidad y volteando el sprite.</summary>
    IEnumerator FollowPath()
    {
        Vector3 currentWaypoint = path[0];
        while (true)
        {
            Vector3 dir = currentWaypoint - transform.position;
            if (animator != null) animator.SetDirection(dir, true); // Iniciar caminata direccional

            if (Vector3.Distance(transform.position, currentWaypoint) < 0.05f)
            {
                targetIndex++;
                if (targetIndex >= path.Length) 
                { 
                    if (animator != null) animator.SetDirection(Vector2.down, false); // Detener caminata
                    if (GameController.Instance != null)
                    {
                        GameController.Instance.ReportVictory();
                        GameEvents.RaiseTargetReached(transform.position);
                    }
                    else
                    {
                        Debug.Log($"<color=green>Te toque corre</color>");
                    }
                    yield break; 
                }
                currentWaypoint = path[targetIndex];
            }
            float mult = GameController.Instance != null ? GameController.Instance.speedMultiplier : 1f;
            transform.position = Vector3.MoveTowards(transform.position, currentWaypoint, speed * mult * Time.deltaTime);
            yield return null;
        }
    }

    /// <summary>Voltea el sprite horizontalmente según la dirección de movimiento (flipX).</summary>
    void FlipSprite(Vector3 direction)
    {
        if (spriteRenderer == null) return;
        if (direction.x > 0 && !facingRight) { spriteRenderer.flipX = false; facingRight = true; }
        else if (direction.x < 0 && facingRight) { spriteRenderer.flipX = true; facingRight = false; }
    }

    /// <summary>Dibuja Gizmos en la vista Scene: la ruta de A* (negro) o la ruta de Q-Learning (cian con inicio verde y fin rojo).</summary>
    public void OnDrawGizmos()
    {
        if (aiMode == AiMode.AStar && path != null)
        {
            for (int i = targetIndex; i < path.Length; i++)
            {
                Gizmos.color = Color.black;
                Gizmos.DrawCube(path[i], Vector3.one);
                if (i == targetIndex) Gizmos.DrawLine(transform.position, path[i]);
                else Gizmos.DrawLine(path[i - 1], path[i]);
            }
        }

        if (aiMode == AiMode.QLearningTraining && qlPath != null && qlPath.Count > 0)
        {
            // Dibujar solo los últimos 12 pasos como una estela
            int startIdx = Mathf.Max(0, qlPath.Count - 12);
            Gizmos.color = new Color(0f, 0.9f, 1f, 0.4f);
            
            for (int i = startIdx; i < qlPath.Count; i++)
            {
                if (i > startIdx)
                {
                    Gizmos.DrawLine(qlPath[i - 1], qlPath[i]);
                }
                Gizmos.DrawCube(qlPath[i], Vector3.one * 0.25f);
            }

            // Inicio de la estela en verde
            Gizmos.color = Color.green;
            Gizmos.DrawCube(qlPath[startIdx], Vector3.one * 0.4f);

            // Cabeza de la estela en rojo (posición actual)
            Gizmos.color = Color.red;
            Gizmos.DrawCube(qlPath[qlPath.Count - 1], Vector3.one * 0.4f);
        }
    }
}
