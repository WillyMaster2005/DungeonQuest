using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameController : MonoBehaviour
{
    public enum PlayerTool
    {
        GreenPaint, // Reward (+)
        RedPaint,   // Penalty (-)
        Obstacle,   // Walkable toggle
        Clear,      // Reset node values
        MoveTarget  // Move destination target
    }

    [Header("Configuración del Juego")]
    public PlayerTool activeTool = PlayerTool.Obstacle;
    public int maxBattery = 100;
    public int currentBattery;
    
    [Header("Recompensas de Pintura")]
    [Tooltip("Incentivo base de atracción (verde). 15 = guía suave sin secuestrar la política.")]
    public float positiveIncentive = 15f;
    [Tooltip("Castigo base de repulsión (rojo).")]
    public float negativeIncentive = -15f;
    [Tooltip("Radio en celdas para efecto de área del hechizo. 1 = solo la celda clickeada y sus vecinos inmediatos.")]
    public int spellRadius = 1;
    [Tooltip("Factor de decaimiento por distancia (1/d^falloff). Mayor = más concentrado en el centro.")]
    public float spellFalloff = 2.0f;
    [Tooltip("Cuánto se reduce el incentivo por paso del agente (decaimiento temporal). 0 = permanente.")]
    public float spellDecayPerStep = 4f;

    [Header("Referencias Principales")]
    public Grid2D grid;
    public QLearningAgent qlAgent;
    public Unit unit;
    public Transform target; // El tesoro

    [Header("Niveles (Data-Driven)")]
    public LevelDefinition[] levelDefinitions;
    public int currentLevelIndex = 0;

    [Header("Siguiente Nivel")]
    [Tooltip("Escribe el nombre de la escena del siguiente nivel.")]
    public string nextSceneName;

    [HideInInspector] public bool laserActive = true;
    [HideInInspector] public bool victoryAchieved = false;

    [Header("Puntuación y Estrellas")]
    [HideInInspector] public int spellsUsedThisLevel = 0;
    [HideInInspector] public int hintsUsedThisLevel = 0;
    [HideInInspector] public float levelElapsedTime = 0f;
    [HideInInspector] public int lastStepsUsed = 0;
    [HideInInspector] public int lastStarsEarned = 0;
    [HideInInspector] public int lastScore = 0;
    [HideInInspector] public int lastOptimalPar = 0;
    [HideInInspector] public bool lastWasNewRecord = false;
    [HideInInspector] public float speedMultiplier = 1f;
    [HideInInspector] public bool victoryCountdownPaused = false;

    public const float VictoryAutoAdvanceDuration = 4.5f;
    public float VictoryCountdownRemaining => Mathf.Max(0f, victoryAutoAdvanceTimer);
    public float VictoryCountdownRatio => victoryAutoAdvanceTimer > 0f ? Mathf.Clamp01(victoryAutoAdvanceTimer / VictoryAutoAdvanceDuration) : 0f;
    public bool CanUndo => undoStack.Count > 0;
    public int UndoCount => undoStack.Count;

    private struct CellUndoEntry
    {
        public int x, y;
        public float prevIncentive;
        public bool prevWalkable;
    }

    private class SpellUndoSnapshot
    {
        public readonly Dictionary<Vector2Int, CellUndoEntry> cells = new Dictionary<Vector2Int, CellUndoEntry>();
        public bool targetMoved;
        public Vector3 prevTargetPos;
        public int prevSpellsUsed;
    }

    private readonly Stack<SpellUndoSnapshot> undoStack = new Stack<SpellUndoSnapshot>();
    private SpellUndoSnapshot activeStroke = null;
    private const int MaxUndoSteps = 30;
    
    private Vector2Int pressurePlateCoords = new Vector2Int(-1, -1);
    private List<Vector2Int> laserCoords = new List<Vector2Int>();
    private float victoryAutoAdvanceTimer = -1f;

    private static GameController instance;
    public static GameController Instance => instance;

    private void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);

        if (grid == null)   grid   = FindFirstObjectByType<Grid2D>();
        if (qlAgent == null) qlAgent = FindFirstObjectByType<QLearningAgent>();
        if (unit == null)   unit   = FindFirstObjectByType<Unit>();

        // Forzar modo QLearning ANTES de que Unit.Start() se ejecute
        if (unit != null)
        {
            unit.aiMode = Unit.AiMode.QLearning;
            if (unit.GetComponent<AgentView>() == null)
            {
                unit.gameObject.AddComponent<AgentView>();
            }
        }
    }

    private void Start()
    {
        // Asegurar que exista MainMenuController en la escena de forma automática
        if (FindFirstObjectByType<MainMenuController>() == null)
        {
            GameObject menuObj = new GameObject("MainMenuManager");
            menuObj.AddComponent<MainMenuController>();
        }

        // Asegurar que exista SoundManager (música 8-bit y SFX procedurales)
        if (SoundManager.Instance == null)
        {
            new GameObject("SoundManager").AddComponent<SoundManager>();
        }

        // Asegurar que ShaderController esté adjunto a la cámara principal
        if (Camera.main != null && Camera.main.GetComponent<ShaderController>() == null)
        {
            Camera.main.gameObject.AddComponent<ShaderController>();
        }

        if (string.IsNullOrEmpty(nextSceneName) && DungeonLevelBuilder.Instance != null)
        {
            if (levelDefinitions == null || levelDefinitions.Length == 0)
            {
                levelDefinitions = Resources.LoadAll<LevelDefinition>("Levels");
            }
            LoadCurrentLevel();
        }
        else
        {
            ResetGame();
        }
    }

    public void LoadCurrentLevel()
    {
        // Garantía: si no hay definiciones, crearlas en memoria en este momento
        if (levelDefinitions == null || levelDefinitions.Length == 0)
        {
            levelDefinitions = Resources.LoadAll<LevelDefinition>("Levels");
        }
        if (levelDefinitions == null || levelDefinitions.Length == 0)
        {
            levelDefinitions = DungeonLevelBuilder.CreateFallbackLevels();
            Debug.LogWarning("[GameController] No se encontraron LevelDefinition assets. Usando niveles integrados.");
        }

        if (levelDefinitions != null && levelDefinitions.Length > currentLevelIndex)
        {
            LevelDefinition lvlDef = levelDefinitions[currentLevelIndex];
            if (qlAgent != null && lvlDef.learningConfig != null)
            {
                qlAgent.config = lvlDef.learningConfig;
                qlAgent.levelDefinition = lvlDef;
            }
            Debug.Log($"<color=cyan>[Nivel {currentLevelIndex}] Cargando: {lvlDef.displayName}</color>");
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.SetBiomeMusic(lvlDef.id);
            }
            if (unit != null && JuiceManager.Instance != null)
            {
                JuiceManager.Instance.ShowSpeechBubble(unit.transform, $"{lvlDef.displayName}", 3.0f);
            }
        }
        // Ocultar la ruta y flechas por defecto al iniciar cada nivel
        GridVisualizer.arcaneVisionActive = false;
        GridVisualizer.policyArrowsActive = false;
        GridVisualizer.ClearHintPath();
        ClearUndoHistory();
        DungeonUIToolkitRoot.PlayLevelFade();
        DungeonLevelBuilder.Instance.BuildProceduralLevel(currentLevelIndex);
    }

    public void LoadNextLevel()
    {
        victoryAutoAdvanceTimer = -1f;
        CancelInvoke(nameof(LoadNextLevel));
        if (levelDefinitions == null || levelDefinitions.Length == 0) return;

        currentLevelIndex++;
        if (currentLevelIndex >= levelDefinitions.Length)
        {
            currentLevelIndex = 0; // O mostrar pantalla de fin de juego
            Debug.Log("<color=yellow>¡Todos los niveles completados! Reiniciando desde el primero...</color>");
        }

        LoadCurrentLevel();
    }

    public void LoadPreviousLevel()
    {
        victoryAutoAdvanceTimer = -1f;
        CancelInvoke(nameof(LoadNextLevel));
        if (levelDefinitions == null || levelDefinitions.Length == 0) return;

        currentLevelIndex--;
        if (currentLevelIndex < 0)
        {
            currentLevelIndex = levelDefinitions.Length - 1;
        }

        LoadCurrentLevel();
    }

    public string GetCurrentLevelDisplayName()
    {
        if (levelDefinitions != null && currentLevelIndex >= 0 && currentLevelIndex < levelDefinitions.Length)
        {
            var lvl = levelDefinitions[currentLevelIndex];
            if (lvl != null && !string.IsNullOrEmpty(lvl.displayName))
                return lvl.displayName;
        }
        return $"Mazmorra #{currentLevelIndex + 1}";
    }



    // ── Watchdog: detecta mago atascado ─────────────────────────────────
    private Vector3  _lastUnitPos;
    private float    _stuckTimer = 0f;
    private const float STUCK_THRESHOLD = 3.5f; // segundos quieto = atascado

    private void Update()
    {
        HandleKeyboardShortcuts();
        HandleMouseInput();

        // Auto-avance tras victoria que se pausa si hay algún overlay/menú abierto o si el jugador lo pausó
        if (victoryAchieved && victoryAutoAdvanceTimer > 0f && !victoryCountdownPaused &&
            !MainMenuController.IsMenuOpen && !TutorialLoreOverlay.IsOpen && !ScoresOverlay.IsOpen)
        {
            victoryAutoAdvanceTimer -= Time.deltaTime;
            if (victoryAutoAdvanceTimer <= 0f)
            {
                victoryAutoAdvanceTimer = -1f;
                LoadNextLevel();
            }
        }

        // Cronómetro del intento actual
        if (!MainMenuController.IsMenuOpen && !TutorialLoreOverlay.IsOpen && !ScoresOverlay.IsOpen &&
            unit != null && !unit.waitingForStart && !victoryAchieved && currentBattery > 0)
        {
            levelElapsedTime += Time.deltaTime;
        }

        // Watchdog: si el mago lleva STUCK_THRESHOLD segundos en la misma posicion, reiniciar
        // Solo actúa cuando el mago ya está en movimiento (no esperando Espacio ni en victoria)
        if (unit != null && currentBattery > 0 && !unit.waitingForStart && !victoryAchieved)
        {
            if (Vector3.Distance(unit.transform.position, _lastUnitPos) > 0.01f)
            {
                _lastUnitPos  = unit.transform.position;
                _stuckTimer   = 0f;
            }
            else
            {
                _stuckTimer += Time.deltaTime;
                if (_stuckTimer >= STUCK_THRESHOLD)
                {
                    _stuckTimer = 0f;
                    Debug.LogWarning("[GameController] Mago atascado detectado — reiniciando movimiento...");
                    unit.StopAllCoroutines();
                    unit.StartCoroutine(unit.RestartQLearning());
                }
            }
        }
        else
        {
            // Resetear timer en pausa, victoria, o batería agotada
            _lastUnitPos = unit != null ? unit.transform.position : _lastUnitPos;
            _stuckTimer  = 0f;
        }

        // Comprobar si el robot está parado sobre la runa
        if (laserActive && unit != null && grid != null && pressurePlateCoords.x != -1)
        {
            Node currentUnitNode = grid.NodeFromWorldPoint(unit.transform.position);
            if (currentUnitNode != null && currentUnitNode.gridX == pressurePlateCoords.x && currentUnitNode.gridY == pressurePlateCoords.y)
            {
                DisableLaserTrap();
            }
        }
    }

    private void DisableLaserTrap()
    {
        laserActive = false;

        // Apagar todos los láseres y volverlos transitables
        foreach (Vector2Int coords in laserCoords)
        {
            Node node = grid.GetNode(coords.x, coords.y);
            if (node != null)
            {
                node.walkable = true;
                node.isLaser = false;

                if (JuiceManager.Instance != null)
                {
                    JuiceManager.Instance.SpawnSparks(node.worldPosition, Color.cyan);
                }
            }

            // Desactivar el collider del GameObject láser para que no interfiera
            // si la grilla se reconstruye después (p.ej. con RebuildGrid)
            string laserName = $"Laser_{coords.x}_{coords.y}";
            GameObject laserObj = GameObject.Find(laserName);
            if (laserObj != null)
            {
                BoxCollider2D col = laserObj.GetComponent<BoxCollider2D>();
                if (col != null) col.enabled = false;

                // Ocultar el sprite del láser
                SpriteRenderer sr = laserObj.GetComponent<SpriteRenderer>();
                if (sr != null) sr.enabled = false;
            }
        }

        // Efecto visual en la runa
        Node runeNode = grid.GetNode(pressurePlateCoords.x, pressurePlateCoords.y);
        if (runeNode != null && JuiceManager.Instance != null)
        {
            JuiceManager.Instance.SpawnSparks(runeNode.worldPosition, Color.magenta);
            JuiceManager.Instance.ShakeCamera(0.4f, 0.12f);
        }

        // Forzar propagación para recalcular ruta por el nuevo camino transitable
        if (qlAgent != null && target != null)
        {
            Node targetNode = grid.NodeFromWorldPoint(target.position);
            qlAgent.PropagatePlayerGuidance(targetNode);
        }

        Debug.Log("[GameController] ¡Trampa desactivada! — Láseres desactivados físicamente");
    }

    private void HandleKeyboardShortcuts()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        // Esc siempre cierra overlays abiertos
        if (kb.escapeKey.wasPressedThisFrame)
        {
            if (ScoresOverlay.IsOpen)
            {
                ScoresOverlay.Close();
                if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
                return;
            }
            if (TutorialLoreOverlay.IsOpen)
            {
                TutorialLoreOverlay.Close();
                if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
                return;
            }
        }

        if (MainMenuController.IsMenuOpen || TutorialLoreOverlay.IsOpen || ScoresOverlay.IsOpen)
            return;

        if (kb.digit1Key.wasPressedThisFrame) SelectToolShortcut(PlayerTool.GreenPaint);
        else if (kb.digit2Key.wasPressedThisFrame) SelectToolShortcut(PlayerTool.RedPaint);
        else if (kb.digit3Key.wasPressedThisFrame) SelectToolShortcut(PlayerTool.Obstacle);
        else if (kb.digit4Key.wasPressedThisFrame) SelectToolShortcut(PlayerTool.MoveTarget);
        else if (kb.digit5Key.wasPressedThisFrame) SelectToolShortcut(PlayerTool.Clear);
        else if (kb.rKey.wasPressedThisFrame)
        {
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
            ResetGame();
        }
        else if (kb.vKey.wasPressedThisFrame)
        {
            GridVisualizer.ToggleArcaneVision();
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.SpellCast);
        }
        else if (kb.pKey.wasPressedThisFrame)
        {
            GridVisualizer.TogglePolicyArrows();
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
        }
        else if (kb.mKey.wasPressedThisFrame)
        {
            SoundManager.ToggleMute();
        }
        else if (kb.nKey.wasPressedThisFrame)
        {
            if (SoundManager.Instance != null) SoundManager.Instance.NextTrack();
        }
        else if (kb.zKey.wasPressedThisFrame)
        {
            UndoLastSpell();
        }
        else if (kb.fKey.wasPressedThisFrame)
        {
            ToggleSpeedMultiplier();
        }
        else if (kb.hKey.wasPressedThisFrame)
        {
            TriggerHint();
        }
    }

    public void ToggleVictoryCountdownPause()
    {
        if (!victoryAchieved || victoryAutoAdvanceTimer <= 0f) return;
        victoryCountdownPaused = !victoryCountdownPaused;
        if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
        DungeonUIToolkitRoot.ShowToast(victoryCountdownPaused ? "Auto-avance en pausa" : "Auto-avance reanudado", 1.8f);
    }

    public void ToggleSpeedMultiplier()
    {
        speedMultiplier = speedMultiplier > 1.5f ? 1f : 2f;
        if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
        DungeonUIToolkitRoot.ShowToast(speedMultiplier > 1.5f ? "Velocidad: 2x" : "Velocidad: 1x", 1.6f);
    }

    public void TriggerHint()
    {
        if (grid == null || unit == null || target == null || victoryAchieved) return;
        Node start = grid.NodeFromWorldPoint(unit.transform.position);
        Node goal = grid.NodeFromWorldPoint(target.position);
        if (start == null || goal == null) return;

        Node objective = goal;
        bool allowLasers = !laserActive;
        if (laserActive && pressurePlateCoords.x >= 0)
        {
            Node rune = grid.GetNode(pressurePlateCoords.x, pressurePlateCoords.y);
            if (rune != null && start != rune)
            {
                objective = rune;
                allowLasers = false;
            }
        }

        List<Vector3> path = FindBFSWorldPath(start, objective, allowLasers, 4);
        if (path != null && path.Count >= 2)
        {
            hintsUsedThisLevel++;
            GridVisualizer.ShowHintPath(path, 2.6f);
            if (JuiceManager.Instance != null)
                JuiceManager.Instance.SpawnSparks(unit.transform.position, new Color(0.78f, 0.48f, 1f));
            if (SoundManager.Instance != null)
                SoundManager.Instance.Play(SoundManager.SoundType.SpellCast);
            DungeonUIToolkitRoot.ShowToast("Pista arcana revelada (-100 pts)", 2.2f);
        }
        else
        {
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.Blocked);
            DungeonUIToolkitRoot.ShowToast("Sin ruta libre desde aquí", 1.8f);
        }
    }

    private void ClearUndoHistory()
    {
        undoStack.Clear();
        activeStroke = null;
    }

    private void RecordCellForUndo(Node node)
    {
        if (activeStroke == null || node == null) return;
        var key = new Vector2Int(node.gridX, node.gridY);
        if (!activeStroke.cells.ContainsKey(key))
        {
            activeStroke.cells[key] = new CellUndoEntry
            {
                x = node.gridX,
                y = node.gridY,
                prevIncentive = node.playerRewardIncentive,
                prevWalkable = node.walkable
            };
        }
    }

    private void FinalizeUndoStroke()
    {
        if (activeStroke == null) return;
        if (activeStroke.cells.Count > 0 || activeStroke.targetMoved)
        {
            if (undoStack.Count >= MaxUndoSteps)
            {
                var arr = undoStack.ToArray();
                undoStack.Clear();
                for (int i = Mathf.Min(arr.Length - 2, MaxUndoSteps - 2); i >= 0; i--)
                    undoStack.Push(arr[i]);
            }
            undoStack.Push(activeStroke);
        }
        activeStroke = null;
    }

    public void UndoLastSpell()
    {
        if (undoStack.Count == 0 || grid == null)
        {
            if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.Blocked);
            return;
        }

        SpellUndoSnapshot snap = undoStack.Pop();
        foreach (var entry in snap.cells.Values)
        {
            Node n = grid.GetNode(entry.x, entry.y);
            if (n == null) continue;
            n.playerRewardIncentive = entry.prevIncentive;
            if (!n.isLaser && !n.isPressurePlate && n.walkable != entry.prevWalkable)
            {
                n.walkable = entry.prevWalkable;
                if (DungeonLevelBuilder.Instance != null)
                {
                    if (!n.walkable) DungeonLevelBuilder.Instance.SpawnPlayerWallAt(n.gridX, n.gridY);
                    else DungeonLevelBuilder.Instance.RemovePlayerWallAt(n.gridX, n.gridY);
                }
            }
            if (JuiceManager.Instance != null)
                JuiceManager.Instance.SpawnSparks(n.worldPosition, new Color(0.82f, 0.72f, 1f, 0.8f));
        }

        if (snap.targetMoved && target != null)
            target.position = snap.prevTargetPos;

        spellsUsedThisLevel = Mathf.Max(0, snap.prevSpellsUsed);

        if (qlAgent != null && target != null)
        {
            Node targetNode = grid.NodeFromWorldPoint(target.position);
            qlAgent.PropagatePlayerGuidance(targetNode);
        }

        if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.SpellClear);
        DungeonUIToolkitRoot.ShowToast("Último hechizo deshecho", 1.5f);
    }

    private void SelectToolShortcut(PlayerTool tool)
    {
        if (activeTool == tool) return;
        activeTool = tool;
        if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.MenuClick);
    }

    public void NextLevel()
    {
        victoryAutoAdvanceTimer = -1f;
        CancelInvoke(nameof(LoadNextLevel));

        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
            Debug.Log($"[GameController] Cargando escena: {nextSceneName}");
        }
        else if (DungeonLevelBuilder.Instance != null)
        {
            LoadNextLevel();
        }
        else
        {
            Debug.LogWarning("[GameController] No se ha definido nextSceneName en el inspector ni existe DungeonLevelBuilder.");
        }
    }

    public void ResetGame()
    {
        victoryAutoAdvanceTimer = -1f;
        victoryCountdownPaused = false;
        CancelInvoke(nameof(LoadNextLevel));
        currentBattery = maxBattery;
        laserActive = true;
        victoryAchieved = false;
        spellsUsedThisLevel = 0;
        hintsUsedThisLevel = 0;
        levelElapsedTime = 0f;
        lastStepsUsed = 0;
        lastStarsEarned = 0;
        lastScore = 0;
        lastWasNewRecord = false;
        laserCoords = new List<Vector2Int>();
        pressurePlateCoords = new Vector2Int(-1, -1);
        ClearUndoHistory();
        GridVisualizer.ClearHintPath();

        // 1. Limpiar celdas anteriores (sólo valores lógicos, respetando la estructura física)
        if (grid != null)
        {
            for (int x = 0; x < grid.GridSizeX; x++)
            {
                for (int y = 0; y < grid.GridSizeY; y++)
                {
                    Node node = grid.GetNode(x, y);
                    if (node != null)
                    {
                        node.playerRewardIncentive = 0f;
                        node.visitCount = 0;
                        node.isLaser = false;
                        node.isPressurePlate = false;
                    }
                }
            }
        }

        // 2. Auto-Detectar Runa física en la escena
        DungeonRune runeObj = FindFirstObjectByType<DungeonRune>();
        if (runeObj != null && grid != null)
        {
            Node node = grid.NodeFromWorldPoint(runeObj.transform.position);
            if (node != null)
            {
                node.isPressurePlate = true;
                pressurePlateCoords = new Vector2Int(node.gridX, node.gridY);
            }
        }

        // 3. Auto-Detectar Trampas Láser físicas en la escena
        LaserTrap[] traps = FindObjectsByType<LaserTrap>(FindObjectsSortMode.None);
        foreach (LaserTrap trap in traps)
        {
            if (grid != null)
            {
                Node node = grid.NodeFromWorldPoint(trap.transform.position);
                if (node != null)
                {
                    node.isLaser = true;
                    node.walkable = false; // Bloqueado al inicio
                    laserCoords.Add(new Vector2Int(node.gridX, node.gridY));
                }
            }
        }

        // 4. Inicializar o resetear Q-Table respecto a la posición física del cofre
        if (qlAgent != null)
        {
            qlAgent.ResetQTable();
            
            if (target != null && qlAgent.UseAStarInitialization)
            {
                Node targetNode = grid.NodeFromWorldPoint(target.position);
                qlAgent.InitializeFromAStarHeuristic(targetNode);
                qlAgent.PropagateQValues(targetNode);
            }
        }

        // Reset cofre (meta) a frame cerrado
        if (target != null)
        {
            SpriteAnimator chestAnim = target.GetComponent<SpriteAnimator>();
            if (chestAnim == null) chestAnim = target.GetComponentInChildren<SpriteAnimator>();
            if (chestAnim != null) chestAnim.SetFrame(0);
        }

        // 5. Reiniciar Unidad
        if (unit != null)
        {
            unit.StopAllCoroutines();

            // Regresar al mago visualmente a la posición inicial
            Vector3 resetPos = unit.startPosition != null ? unit.startPosition.position : unit.transform.position;
            unit.transform.position = resetPos;

            // Detener animación de caminata del mago (idle down)
            SpriteAnimator wizardAnim = unit.GetComponent<SpriteAnimator>();
            if (wizardAnim == null) wizardAnim = unit.GetComponentInChildren<SpriteAnimator>();
            if (wizardAnim != null) wizardAnim.SetDirection(Vector2.down, false);

            unit.aiMode = Unit.AiMode.QLearning;
            // RestartQLearning refresca la propagación con la tabla recién reseteada y activa waitingForStart=true,
            // así el mago queda quieto hasta que el jugador presione Espacio de nuevo.
            unit.StartCoroutine(unit.RestartQLearning());
        }

        // Calcular par óptimo teórico (BFS considerando runa si existe)
        lastOptimalPar = ComputeOptimalParSteps();

        Debug.Log("[GameController] Mazmorra física inicializada.");

        // Re-aplicar shaders a los objetos del nuevo nivel
        ShaderController shCtrl = FindFirstObjectByType<ShaderController>();
        if (shCtrl != null) shCtrl.ApplyAllShaders();
    }

    private void HandleMouseInput()
    {
        if (MainMenuController.IsMenuOpen || TutorialLoreOverlay.IsOpen || ScoresOverlay.IsOpen) return;
        if (Mouse.current == null || Camera.main == null) return;

        bool isHeld    = Mouse.current.leftButton.isPressed;
        bool isClicked = Mouse.current.leftButton.wasPressedThisFrame;
        bool wasReleased = Mouse.current.leftButton.wasReleasedThisFrame;

        if (wasReleased)
            FinalizeUndoStroke();

        // Obstacle y MoveTarget son acciones de un solo clic (toggle/teleport)
        // Las demás herramientas se pueden aplicar arrastrando
        bool fireInput = (activeTool == PlayerTool.Obstacle || activeTool == PlayerTool.MoveTarget)
            ? isClicked
            : (isHeld || isClicked);

        if (!fireInput) return;

        if (isClicked || activeStroke == null)
        {
            activeStroke = new SpellUndoSnapshot
            {
                prevSpellsUsed = spellsUsedThisLevel
            };
        }

        Vector2 mousePos = Mouse.current.position.ReadValue();
        
        float guiMouseX = mousePos.x;
        float guiMouseY = Screen.height - mousePos.y;

        // Evitar clics sobre la UI Toolkit (funciona a cualquier resolución)
        if (DungeonUIToolkitRoot.IsScreenPointOverUI(mousePos))
            return;
        if (guiMouseX >= 10 && guiMouseX <= 268 && guiMouseY >= 10 && guiMouseY <= Screen.height - 10)
            return;

        // Evitar clics sobre UI de Canvas
        if (UnityEngine.EventSystems.EventSystem.current != null && 
            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            return;

        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(new Vector3(mousePos.x, mousePos.y, 0));
        mouseWorldPos.z = 0;

        Node clickedNode = grid.NodeFromWorldPoint(mouseWorldPos);
        if (clickedNode != null)
        {
            ApplyTool(clickedNode);
        }
    }

    private void ApplyTool(Node node)
    {
        bool changed = false;

        switch (activeTool)
        {
            case PlayerTool.GreenPaint:
                if (node.walkable)
                {
                    // Aplicar incentivo con radio de efecto y decaimiento por distancia
                    ApplySpellArea(node, positiveIncentive, new Color(0f, 1f, 0.2f));
                    changed = true;
                }
                break;

            case PlayerTool.RedPaint:
                if (node.walkable)
                {
                    ApplySpellArea(node, negativeIncentive, new Color(1f, 0.1f, 0.1f));
                    changed = true;
                }
                break;

            case PlayerTool.Clear:
                // Borrar incentivo de pintura
                if (node.playerRewardIncentive != 0f)
                {
                    RecordCellForUndo(node);
                    node.playerRewardIncentive = 0f;
                    changed = true;
                }
                // También quitar muros colocados por el jugador
                if (!node.walkable && !node.isLaser && !node.isPressurePlate)
                {
                    RecordCellForUndo(node);
                    node.walkable = true;
                    if (DungeonLevelBuilder.Instance != null)
                        DungeonLevelBuilder.Instance.RemovePlayerWallAt(node.gridX, node.gridY);
                    changed = true;
                }
                if (changed && JuiceManager.Instance != null)
                    JuiceManager.Instance.SpawnSparks(node.worldPosition, Color.white);
                break;

            case PlayerTool.Obstacle:
                // Solo alternar si no es la posición de la unidad o de la meta
                Node unitNode = grid.NodeFromWorldPoint(unit.transform.position);
                Node targetNode = grid.NodeFromWorldPoint(target.position);
                if (node != unitNode && node != targetNode)
                {
                    RecordCellForUndo(node);
                    node.walkable = !node.walkable;
                    changed = true;
                    
                    if (!node.walkable)
                    {
                        if (DungeonLevelBuilder.Instance != null)
                            DungeonLevelBuilder.Instance.SpawnPlayerWallAt(node.gridX, node.gridY);
                    }
                    else
                    {
                        if (DungeonLevelBuilder.Instance != null)
                            DungeonLevelBuilder.Instance.RemovePlayerWallAt(node.gridX, node.gridY);
                    }

                    if (JuiceManager.Instance != null)
                    {
                        JuiceManager.Instance.SpawnSparks(node.worldPosition, Color.cyan);
                        JuiceManager.Instance.ShakeCamera(0.1f, 0.05f); // Vibración ligera
                    }
                    if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.SpellCast);
                }
                break;

            case PlayerTool.MoveTarget:
                if (node.walkable && target != null)
                {
                    Node uNode = grid.NodeFromWorldPoint(unit.transform.position);
                    if (node != uNode)
                    {
                        if (activeStroke != null && !activeStroke.targetMoved)
                        {
                            activeStroke.targetMoved = true;
                            activeStroke.prevTargetPos = target.position;
                        }
                        target.position = node.worldPosition;
                        if (qlAgent.UseAStarInitialization)
                        {
                            qlAgent.InitializeFromAStarHeuristic(node);
                        }
                        
                        // Si ya se había ganado y movemos el tesoro, reiniciar el estado para que el jugador pueda seguir entrenando
                        if (victoryAchieved)
                        {
                            victoryAchieved = false;
                            if (unit != null)
                            {
                                unit.waitingForStart = true;
                                unit.StopAllCoroutines();
                            }
                        }
                        
                        changed = true;
                        if (JuiceManager.Instance != null)
                        {
                            JuiceManager.Instance.SpawnSparks(node.worldPosition, Color.yellow);
                            JuiceManager.Instance.ShakeCamera(0.08f, 0.03f);
                        }
                    }
                }
                break;
        }

        if (changed)
        {
            spellsUsedThisLevel++;

            // Propagar cambios en la Q-Table SIEMPRE (incluso en waitingForStart)
            // En modo guiado por el jugador solo propaga incentivos locales (sin auto-resolver el mapa).
            if (qlAgent != null && target != null)
            {
                Node targetNode = grid.NodeFromWorldPoint(target.position);
                qlAgent.PropagatePlayerGuidance(targetNode);
            }

            // Reiniciar episodio desde el inicio solo si el mago ya está en movimiento,
            // restaurando la energía para que un reto largo no quede truncado al corregir hechizos.
            if (unit != null && unit.aiMode == Unit.AiMode.QLearning && !unit.waitingForStart && !victoryAchieved)
            {
                currentBattery = maxBattery;
                StopAllCoroutines();
                unit.StopAllCoroutines();
                Vector3 startPos = unit.startPosition != null ? unit.startPosition.position : unit.transform.position;
                unit.transform.position = startPos;
                unit.StartCoroutine("QLearningRoutine");
            }
        }
        if (changed && (activeTool == PlayerTool.Obstacle || activeTool == PlayerTool.MoveTarget))
        {
            FinalizeUndoStroke();
        }
    }

    /// <summary>
    /// Aplica el incentivo de hechizo a todas las celdas dentro del radio,
    /// con decaimiento por distancia (más lejos = menos efecto).
    /// </summary>
    private void ApplySpellArea(Node centerNode, float baseIncentive, Color sparkColor)
    {
        if (grid == null || centerNode == null) return;

        bool playedSound = false;

        for (int dx = -spellRadius; dx <= spellRadius; dx++)
        {
            for (int dy = -spellRadius; dy <= spellRadius; dy++)
            {
                int nx = centerNode.gridX + dx;
                int ny = centerNode.gridY + dy;

                Node target = grid.GetNode(nx, ny);
                if (target == null || !target.walkable) continue;

                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                if (dist > spellRadius) continue;

                // Decaimiento por distancia: más lejos = menos incentivo
                float weight = Mathf.Pow(1f - (dist / spellRadius), spellFalloff);
                if (weight < 0.01f) continue;

                float finalIncentive = baseIncentive * weight;

                // Si ya hay un incentivo del mismo signo, conservar el de mayor magnitud
                if (Mathf.Sign(target.playerRewardIncentive) == Mathf.Sign(baseIncentive))
                {
                    if (Mathf.Abs(target.playerRewardIncentive) >= Mathf.Abs(finalIncentive))
                        continue; // Ya tiene un incentivo más fuerte
                }

                RecordCellForUndo(target);
                target.playerRewardIncentive = finalIncentive;

                // Chispas visuales (solo en el centro y algunas celdas alrededor)
                if (dist < 1.5f || Random.value < 0.3f)
                {
                    float alpha = Mathf.Lerp(0.6f, 0.15f, dist / spellRadius);
                    Color c = sparkColor;
                    c.a = alpha;
                    if (JuiceManager.Instance != null)
                        JuiceManager.Instance.SpawnSparks(target.worldPosition, c);
                }

                if (!playedSound && SoundManager.Instance != null)
                {
                    SoundManager.Instance.Play(SoundManager.SoundType.SpellCast);
                    playedSound = true;
                }
            }
        }

        Debug.Log($"[GameController] Hechizo aplicado: {baseIncentive:F0} en radio {spellRadius}");
    }

    /// <summary>
    /// Decae todos los incentivos de hechizos activos. Se llama en cada paso del agente.
    /// Reduce el valor absoluto en spellDecayPerStep hasta llegar a 0.
    /// </summary>
    public void DecaySpellIncentives()
    {
        if (grid == null || spellDecayPerStep <= 0f) return;
        // Decaimiento suave para que los senderos largos (ej. Serpiente de Magma) no desaparezcan a mitad de ruta
        float effectiveDecay = Mathf.Min(spellDecayPerStep, 0.5f);

        for (int x = 0; x < grid.GridSizeX; x++)
        {
            for (int y = 0; y < grid.GridSizeY; y++)
            {
                Node node = grid.GetNode(x, y);
                if (node == null || node.playerRewardIncentive == 0f) continue;

                float absVal = Mathf.Abs(node.playerRewardIncentive);
                absVal = Mathf.Max(0, absVal - effectiveDecay);
                node.playerRewardIncentive = Mathf.Sign(node.playerRewardIncentive) * absVal;
            }
        }
    }

    public void ConsumeBatteryStep()
    {
        currentBattery--;
        // Decaer hechizos en cada paso del agente
        DecaySpellIncentives();
        if (currentBattery <= 0)
        {
            currentBattery = 0;
            // Detener unidad
            if (unit != null)
            {
                unit.StopAllCoroutines();
                SpriteAnimator wizardAnim = unit.GetComponent<SpriteAnimator>();
                if (wizardAnim == null) wizardAnim = unit.GetComponentInChildren<SpriteAnimator>();
                if (wizardAnim != null) wizardAnim.SetDirection(Vector2.down, false);
            }
            Debug.Log("<color=orange>[Reintento] El agente agotó los pasos. Reiniciando...</color>");

            // Feedback visual: destello blanco y pequeña sacudida al quedarse sin energía
            ShaderController sh = FindFirstObjectByType<ShaderController>();
            if (sh != null) sh.FlashWizard(0.35f);
            if (JuiceManager.Instance != null)
            {
                JuiceManager.Instance.ShakeCamera(0.22f, 0.08f);
                if (unit != null)
                    JuiceManager.Instance.ShowSpeechBubble(unit.transform, "¡Sin energía!", 1.2f);
            }

            // Reinicio silencioso: vuelve al inicio y espera Espacio
            if (unit != null && unit.aiMode == Unit.AiMode.QLearning)
            {
                StartCoroutine(RestartAfterDelay(0.5f));
            }
        }
    }

    public void ReportVictory()
    {
        if (unit != null)
        {
            unit.StopAllCoroutines();
            // Activar espera de Espacio para que el jugador pueda mover el cofre y reiniciar
            unit.waitingForStart = true;
            SpriteAnimator wizardAnim = unit.GetComponent<SpriteAnimator>();
            if (wizardAnim == null) wizardAnim = unit.GetComponentInChildren<SpriteAnimator>();
            if (wizardAnim != null) wizardAnim.SetDirection(Vector2.down, false);
        }
        Debug.Log("<color=green>¡VICTORIA! El robot escapó con éxito.</color>");

        // Sonido de victoria
        if (SoundManager.Instance != null) SoundManager.Instance.Play(SoundManager.SoundType.Victory);
        if (victoryAchieved) return;

        victoryAchieved = true;

        // Calcular estrellas, puntuación y récords locales
        lastStepsUsed = Mathf.Max(1, maxBattery - currentBattery);
        if (lastOptimalPar <= 0) lastOptimalPar = Mathf.Max(1, lastStepsUsed);
        int extraSteps = Mathf.Max(0, lastStepsUsed - lastOptimalPar);
        int efficiencyBonus = Mathf.Max(0, 600 - extraSteps * 30);
        int spellBonus = Mathf.Max(0, 300 - spellsUsedThisLevel * 20);
        int timeBonus = Mathf.Max(0, 150 - Mathf.RoundToInt(levelElapsedTime * 4f));
        int hintPenalty = hintsUsedThisLevel * 100;
        lastScore = Mathf.Max(100, 800 + efficiencyBonus + spellBonus + timeBonus - hintPenalty);

        if (lastScore >= 1450) lastStarsEarned = 3;
        else if (lastScore >= 1100) lastStarsEarned = 2;
        else lastStarsEarned = 1;

        lastWasNewRecord = SaveLevelRecordIfBest(currentLevelIndex, lastStarsEarned, lastScore);

        // Abrir el cofre con su animación + ráfaga dorada
        if (target != null)
        {
            SpriteAnimator chestAnim = target.GetComponent<SpriteAnimator>();
            if (chestAnim == null) chestAnim = target.GetComponentInChildren<SpriteAnimator>();
            if (chestAnim != null) chestAnim.Play();

            if (JuiceManager.Instance != null)
            {
                Vector3 tp = target.position;
                JuiceManager.Instance.SpawnSparks(tp, new Color(1.0f, 0.85f, 0.20f));
                JuiceManager.Instance.SpawnSparks(tp + new Vector3(0.25f, 0.20f, 0f), Color.white);
                JuiceManager.Instance.SpawnSparks(tp + new Vector3(-0.25f, 0.18f, 0f), new Color(1.0f, 0.65f, 0.10f));
                JuiceManager.Instance.ShakeCamera(0.28f, 0.10f);
            }
        }
        
        if (JuiceManager.Instance != null && unit != null)
        {
            JuiceManager.Instance.ShowSpeechBubble(unit.transform, "¡Tengo el tesoro!", 2.0f);
        }
        
        // Dar tiempo para admirar las estrellas y el récord (se pausa si abres Scores/Guía o pulsas Pausar)
        Debug.Log($"<color=green>[Victoria]</color> {lastStarsEarned}★ | Score: {lastScore} | Pasos: {lastStepsUsed} (par {lastOptimalPar}) | Hechizos: {spellsUsedThisLevel}");
        CancelInvoke(nameof(LoadNextLevel));
        victoryCountdownPaused = false;
        victoryAutoAdvanceTimer = VictoryAutoAdvanceDuration;
    }

    private string GetLevelKey(int index)
    {
        if (levelDefinitions != null && index >= 0 && index < levelDefinitions.Length && levelDefinitions[index] != null)
            return levelDefinitions[index].id;
        return $"level_{index:00}";
    }

    public int GetBestStars(int levelIndex) => PlayerPrefs.GetInt($"DQ_Stars_{GetLevelKey(levelIndex)}", 0);
    public int GetBestScore(int levelIndex) => PlayerPrefs.GetInt($"DQ_Score_{GetLevelKey(levelIndex)}", 0);

    public int GetTotalStars()
    {
        int count = (levelDefinitions != null && levelDefinitions.Length > 0) ? levelDefinitions.Length : 1;
        int sum = 0;
        for (int i = 0; i < count; i++) sum += GetBestStars(i);
        return sum;
    }

    public int GetCompletedLevelCount()
    {
        int count = (levelDefinitions != null && levelDefinitions.Length > 0) ? levelDefinitions.Length : 1;
        int done = 0;
        for (int i = 0; i < count; i++)
            if (GetBestStars(i) > 0) done++;
        return done;
    }

    private bool SaveLevelRecordIfBest(int levelIndex, int stars, int score)
    {
        string key = GetLevelKey(levelIndex);
        int prevStars = PlayerPrefs.GetInt($"DQ_Stars_{key}", 0);
        int prevScore = PlayerPrefs.GetInt($"DQ_Score_{key}", 0);
        bool isNew = score > prevScore || stars > prevStars;

        if (stars > prevStars) PlayerPrefs.SetInt($"DQ_Stars_{key}", stars);
        if (score > prevScore) PlayerPrefs.SetInt($"DQ_Score_{key}", score);
        if (isNew) PlayerPrefs.Save();
        return isNew;
    }

    private int ComputeOptimalParSteps()
    {
        if (grid == null || unit == null || target == null) return 0;
        Node start = grid.NodeFromWorldPoint(unit.startPosition != null ? unit.startPosition.position : unit.transform.position);
        Node goal = grid.NodeFromWorldPoint(target.position);
        if (start == null || goal == null) return 0;

        if (pressurePlateCoords.x >= 0)
        {
            Node rune = grid.GetNode(pressurePlateCoords.x, pressurePlateCoords.y);
            if (rune != null)
            {
                int toRune = BFSDistance(start, rune, false);
                int toGoal = BFSDistance(rune, goal, true);
                if (toRune >= 0 && toGoal >= 0) return toRune + toGoal;
            }
        }
        int direct = BFSDistance(start, goal, true);
        return direct > 0 ? direct : 0;
    }

    private List<Vector3> FindBFSWorldPath(Node start, Node goal, bool allowLasers, int maxNodes)
    {
        if (start == goal) return null;
        var parent = new Dictionary<Node, Node> { [start] = null };
        var queue = new Queue<Node>();
        queue.Enqueue(start);
        bool found = false;

        while (queue.Count > 0)
        {
            Node cur = queue.Dequeue();
            if (cur == goal) { found = true; break; }
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                Node next = grid.GetNode(cur.gridX + dx, cur.gridY + dy);
                if (next == null || parent.ContainsKey(next)) continue;
                bool passable = next.walkable || (allowLasers && next.isLaser);
                if (!passable) continue;
                if (dx != 0 && dy != 0)
                {
                    Node c1 = grid.GetNode(cur.gridX + dx, cur.gridY);
                    Node c2 = grid.GetNode(cur.gridX, cur.gridY + dy);
                    bool p1 = c1 != null && (c1.walkable || (allowLasers && c1.isLaser));
                    bool p2 = c2 != null && (c2.walkable || (allowLasers && c2.isLaser));
                    if (!p1 || !p2) continue;
                }
                parent[next] = cur;
                queue.Enqueue(next);
            }
        }

        if (!found) return null;
        var full = new List<Vector3>();
        for (Node n = goal; n != null; n = parent[n]) full.Add(n.worldPosition);
        full.Reverse();
        if (full.Count > maxNodes) full.RemoveRange(maxNodes, full.Count - maxNodes);
        return full;
    }

    private int BFSDistance(Node start, Node goal, bool allowLasers)
    {
        if (start == goal) return 0;
        var visited = new HashSet<Node> { start };
        var queue = new Queue<(Node node, int dist)>();
        queue.Enqueue((start, 0));

        while (queue.Count > 0)
        {
            var (cur, d) = queue.Dequeue();
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                Node next = grid.GetNode(cur.gridX + dx, cur.gridY + dy);
                if (next == null || visited.Contains(next)) continue;
                bool passable = next.walkable || (allowLasers && next.isLaser);
                if (!passable) continue;
                if (dx != 0 && dy != 0)
                {
                    Node c1 = grid.GetNode(cur.gridX + dx, cur.gridY);
                    Node c2 = grid.GetNode(cur.gridX, cur.gridY + dy);
                    bool p1 = c1 != null && (c1.walkable || (allowLasers && c1.isLaser));
                    bool p2 = c2 != null && (c2.walkable || (allowLasers && c2.isLaser));
                    if (!p1 || !p2) continue;
                }
                if (next == goal) return d + 1;
                visited.Add(next);
                queue.Enqueue((next, d + 1));
            }
        }
        return -1;
    }


    private System.Collections.IEnumerator RestartAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        ResetGame();
    }

    public void SetActiveTool(int toolIndex)
    {
        activeTool = (PlayerTool)toolIndex;
        Debug.Log($"[GameController] Herramienta cambiada a: {activeTool}");
    }
}
