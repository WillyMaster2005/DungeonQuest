using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Construye niveles procedimentales con sprites 100% generados en cÃ³digo (pixel art 16x16).
/// No depende de assets externos para garantizar compatibilidad total.
/// </summary>
public class DungeonLevelBuilder : MonoBehaviour
{
    private static DungeonLevelBuilder instance;
    public static DungeonLevelBuilder Instance => instance;

    [Header("Referencias")]
    public Grid2D grid;
    public GameController gameController;

    private GameObject currentLevelContainer;

    // Sprites procedimentales cacheados
    private Sprite wallSprite;
    private Sprite lavaSprite;
    private Sprite runeSprite;
    private Sprite floorSprite;
    private Sprite floorMossSprite;
    private Sprite floorBasaltSprite;
    private Sprite floorCrystalSprite;
    private Sprite shadowSprite;
    private Sprite pebbleSprite;
    private Sprite crackSprite;
    private Sprite boneSprite;
    private Sprite torchSprite;
    private Sprite lavaGlowSprite;
    private Sprite brazierSprite;
    private Sprite mossSprite;
    private Sprite skullPropSprite;
    private Sprite chestCarpetSprite;
    private Sprite chestClosedSprite;
    private Sprite[] chestOpenFrames;
    private Sprite[] playerIdleFrames;
    private Sprite[] playerWalkFrames;

    private void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);

        if (grid == null) grid = FindFirstObjectByType<Grid2D>();
        if (gameController == null) gameController = FindFirstObjectByType<GameController>();

        // Destruir AHORA todos los objetos legacy del editor antes del primer frame
        DestroyAllLegacySceneObjects();
    }

    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    //  ENTRADA PRINCIPAL
    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    public void BuildProceduralLevel(int levelIndex)
    {
        // 1. Limpiar nivel anterior (desactivar primero para que FindObjectsByType no vea runas/láseres viejos en este mismo frame)
        if (currentLevelContainer != null)
        {
            currentLevelContainer.SetActive(false);
            Destroy(currentLevelContainer);
        }
        currentLevelContainer = new GameObject("ProceduralLevel_Layout");

        // Ocultar objetos legado del editor
        DeactivateLegacySceneObjects();

        // 2. Generar sprites procedimentales (solo la primera vez)
        EnsureSprites();

        if (grid == null || gameController == null) return;

        LevelDefinition lvlDef = null;
        if (gameController.levelDefinitions != null && gameController.levelDefinitions.Length > levelIndex)
            lvlDef = gameController.levelDefinitions[levelIndex];

        // 3. Definir layout del nivel
        Vector2Int heroStart   = lvlDef != null ? lvlDef.agentStart : new Vector2Int(1, 5);
        Vector2Int treasurePos = lvlDef != null ? lvlDef.goalPosition : new Vector2Int(10, 5);
        Vector2Int runePos     = lvlDef != null ? lvlDef.pressurePlate : new Vector2Int(-1, -1);
        List<Vector2Int> lavaList  = new List<Vector2Int>();
        List<Vector2Int> wallList  = new List<Vector2Int>();
        List<Vector2Int> laserList = new List<Vector2Int>();

        if (lvlDef != null)
        {
            if (lvlDef.walls != null) wallList.AddRange(lvlDef.walls);
            if (lvlDef.lava != null) lavaList.AddRange(lvlDef.lava);
            if (lvlDef.lasers != null) laserList.AddRange(lvlDef.lasers);
        }
        else
        {
            Debug.LogWarning($"[DungeonLevelBuilder] No hay LevelDefinition para el nivel {levelIndex}. Generando mapa vacÃ­o.");
        }

        int obstacleLayer = LayerMask.NameToLayer("obstaculos");
        if (obstacleLayer < 0) obstacleLayer = 0;
        int lavaLayerId = LayerMask.NameToLayer("Lava");
        if (lavaLayerId < 0) lavaLayerId = obstacleLayer;
        int laserLayerId = obstacleLayer;

        // 4. Instanciar Muros
        foreach (Vector2Int w in wallList)
        {
            Node node = grid.GetNode(w.x, w.y);
            if (node == null) continue;
            node.walkable = false; // Â¡IMPORTANTE! Actualizar la grilla lÃ³gica
            GameObject obj = new GameObject($"Wall_{w.x}_{w.y}");
            obj.transform.position = node.worldPosition;
            obj.transform.SetParent(currentLevelContainer.transform);
            obj.layer = obstacleLayer;
            BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
            col.size = Vector2.one * (grid.NodeDiameter - 0.05f);
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = wallSprite;
            sr.sortingOrder = 1;
            if (lvlDef != null) sr.color = lvlDef.wallColor;
            obj.transform.localScale = Vector3.one * grid.NodeDiameter;
        }

        // 5. Instanciar Lava (con collider y capa "Lava" para detecciÃ³n fÃ­sica)
        foreach (Vector2Int lv in lavaList)
        {
            Node node = grid.GetNode(lv.x, lv.y);
            if (node == null) continue;
            node.walkable = false;
            node.isLava = true;
            GameObject obj = new GameObject($"Lava_{lv.x}_{lv.y}");
            obj.transform.position = node.worldPosition;
            obj.transform.SetParent(currentLevelContainer.transform);
            obj.layer = lavaLayerId;
            obj.AddComponent<FireTrap>();
            // AÃ±adir BoxCollider2D para detecciÃ³n por Physics2D.OverlapCircle
            BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
            col.size = Vector2.one * (grid.NodeDiameter - 0.05f);
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = lavaSprite;
            sr.sortingOrder = 0;
            if (lvlDef != null) sr.color = lvlDef.lavaColor;
            obj.transform.localScale = Vector3.one * grid.NodeDiameter;
        }

        // 5.5. Instanciar LÃ¡seres (con collider y capa de obstÃ¡culo para detecciÃ³n fÃ­sica)
        foreach (Vector2Int lv in laserList)
        {
            Node node = grid.GetNode(lv.x, lv.y);
            if (node == null) continue;
            GameObject obj = new GameObject($"Laser_{lv.x}_{lv.y}");
            obj.transform.position = node.worldPosition;
            obj.transform.SetParent(currentLevelContainer.transform);
            obj.layer = laserLayerId;
            obj.AddComponent<LaserTrap>();
            // AÃ±adir BoxCollider2D para detecciÃ³n por Physics2D.OverlapCircle
            BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
            col.size = Vector2.one * (grid.NodeDiameter - 0.05f);
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = lavaSprite; // Usamos el mismo sprite pero con color diferente
            sr.sortingOrder = 0;
            sr.color = new Color(0.0f, 1.0f, 1.0f); // Cyan brillante para lÃ¡ser
            obj.transform.localScale = Vector3.one * grid.NodeDiameter;
        }

        // 6. Instanciar Runa
        if (runePos.x >= 0)
        {
            Node node = grid.GetNode(runePos.x, runePos.y);
            if (node != null)
            {
                GameObject obj = new GameObject("Rune_Switch");
                obj.transform.position = node.worldPosition;
                obj.transform.SetParent(currentLevelContainer.transform);
                obj.AddComponent<DungeonRune>();
                SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
                sr.sprite = runeSprite;
                sr.sortingOrder = 1;
                obj.transform.localScale = Vector3.one * grid.NodeDiameter;
                AddPointLight2D(obj, new Color(0.85f, 0.25f, 1.0f), 0.95f, 2.7f, 0.58f, 3.8f, 0.20f);
            }
        }

        // 7. Posicionar Cofre (meta)
        if (gameController.target != null)
        {
            Node tNode = grid.GetNode(treasurePos.x, treasurePos.y);
            if (tNode != null)
            {
                gameController.target.position = tNode.worldPosition;
                SpriteRenderer tsr = gameController.target.GetComponent<SpriteRenderer>();
                if (tsr == null) tsr = gameController.target.gameObject.AddComponent<SpriteRenderer>();
                tsr.sprite = chestClosedSprite;
                tsr.sortingOrder = 5; // Encima de la linea de ruta (3), debajo del mago (10)
                tsr.color = Color.white;
                gameController.target.localScale = Vector3.one * grid.NodeDiameter * 2.8f;
                AddPointLight2D(gameController.target.gameObject, new Color(1.0f, 0.82f, 0.30f), 0.88f, 2.9f, 0.62f, 2.2f, 0.14f);
                AddDropShadow(gameController.target.gameObject, new Vector3(0f, -0.09f, 0f), new Vector3(0.42f, 0.18f, 1f), 4);

                // Configurar animador del cofre
                SpriteAnimator chestAnim = gameController.target.GetComponent<SpriteAnimator>();
                if (chestAnim == null) chestAnim = gameController.target.gameObject.AddComponent<SpriteAnimator>();
                if (chestOpenFrames != null && chestOpenFrames.Length > 0)
                {
                    chestAnim.SetupSimpleAnimation(chestOpenFrames, 0.12f, false);
                    chestAnim.SetFrame(0);
                }
            }
        }

        // 8. Posicionar Mago (hÃ©roe)
        if (gameController.unit != null)
        {
            Node sNode = grid.GetNode(heroStart.x, heroStart.y);
            if (sNode != null)
            {
                gameController.unit.transform.position = sNode.worldPosition;
                if (gameController.unit.startPosition != null)
                    gameController.unit.startPosition.position = sNode.worldPosition;

                SpriteRenderer usr = gameController.unit.GetComponent<SpriteRenderer>();
                if (usr == null) usr = gameController.unit.gameObject.AddComponent<SpriteRenderer>();
                usr.sprite = playerIdleFrames != null && playerIdleFrames.Length > 0 ? playerIdleFrames[0] : chestClosedSprite;
                usr.sortingOrder = 10;  // Siempre encima de todo: lava(0), muros(1), runa(1), cofre(2), linea(3)
                usr.color = Color.white;
                gameController.unit.transform.localScale = Vector3.one * grid.NodeDiameter * 3.8f;
                AddPointLight2D(gameController.unit.gameObject, new Color(1.0f, 0.90f, 0.65f), 0.90f, 3.8f, 0.55f, 4.6f, 0.12f);
                AddDropShadow(gameController.unit.gameObject, new Vector3(0f, -0.03f, 0f), new Vector3(0.32f, 0.14f, 1f), 9);

                // Configurar animador del mago
                SpriteAnimator wizAnim = gameController.unit.GetComponent<SpriteAnimator>();
                if (wizAnim == null) wizAnim = gameController.unit.gameObject.AddComponent<SpriteAnimator>();
                if (playerIdleFrames != null && playerWalkFrames != null)
                {
                    wizAnim.SetupPlayerAnimations(
                        playerIdleFrames, playerIdleFrames, playerIdleFrames,
                        playerWalkFrames, playerWalkFrames, playerWalkFrames,
                        0.15f
                    );
                }
            }
        }

        // 9. Piso procedural
        BuildFloor(lvlDef);

        // 9.2. Decoración ambiental de la mazmorra (marco exterior, detalles del piso, antorchas, halo de lava)
        DecorateDungeon(levelIndex, lvlDef, heroStart, treasurePos, runePos, wallList, lavaList, laserList);

        // 9.5. Ajustar iluminaciÃ³n ambiental global para que resalten las luces 2D y shaders
        TuneGlobalLight2D();

        // 9.6. PartÃ­culas ambientales (brasas/polvo mÃ¡gico flotante)
        SpawnAmbientEmbers();

        // 10. Reconstruir la grilla lÃ³gica detectando los objetos fÃ­sicos reciÃ©n colocados
        // Ocultar temporalmente el collider del jugador para que Grid2D no lo detecte como obstÃ¡culo
        Collider2D unitCol = gameController.unit.GetComponent<Collider2D>();
        if (unitCol != null) unitCol.enabled = false;
        
        // Sincronizar Physics2D antes de reconstruir la grilla (los colliders nuevos se crearon en este frame)
        Physics2D.SyncTransforms();

        // Reconstruir grilla
        grid.RebuildGrid();

        // Garantía lógica: aplicar explícitamente muros, lava y láseres de LevelDefinition
        // para que nunca queden celdas transitables por desfase de Physics2D
        foreach (Vector2Int w in wallList)
        {
            Node n = grid.GetNode(w.x, w.y);
            if (n != null) n.walkable = false;
        }
        foreach (Vector2Int lv in lavaList)
        {
            Node n = grid.GetNode(lv.x, lv.y);
            if (n != null) { n.walkable = false; n.isLava = true; }
        }
        foreach (Vector2Int ls in laserList)
        {
            Node n = grid.GetNode(ls.x, ls.y);
            if (n != null) { n.walkable = false; n.isLaser = true; }
        }

        if (unitCol != null) unitCol.enabled = true;
        
        gameController.ResetGame();
    }

    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    //  NIVELES INTEGRADOS (fuente de verdad garantizada)
    //  Se usan cuando NO existen LevelDefinition assets en Resources/Levels/
    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    public static LevelDefinition[] CreateFallbackLevels()
    {
        return new LevelDefinition[]
        {
            CreateLevel0(),
            CreateLevel1(),
            CreateLevel2(),
            CreateLevel3(),
            CreateLevel4(),
            CreateLevel5(),
            CreateLevel6(),
            CreateLevel7(),
            CreateLevel8(),
            CreateLevel9(),
            CreateLevel10(),
            CreateLevel11(),
            CreateLevel12(),
            CreateLevel13(),
            CreateLevel14()
        };
    }

    private static LevelDefinition CreateLevel0()
    {
        // â”€â”€ NIVEL 0: "LA ACADEMIA" â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // TopologÃ­a: pasillo en U. El camino directo al tesoro (este) estÃ¡
        // cerrado por un muro vertical con un Ãºnico hueco en y=5.
        // Al este de ese hueco hay lava que fuerza al agente a navegar
        // por el hueco correcto. Ruta Ã³ptima: ir al sur, cruzar, subir.
        // MecÃ¡nica a aprender: no ir en lÃ­nea recta; encontrar el pasillo.
        var d = ScriptableObject.CreateInstance<LevelDefinition>();
        d.id = "level_00";
        d.displayName = "Academia";
        d.agentStart   = new Vector2Int(1, 6);
        d.goalPosition  = new Vector2Int(10, 6);
        d.floorColor   = new Color(0.22f, 0.18f, 0.14f);
        d.wallColor    = new Color(0.55f, 0.55f, 0.55f);
        d.lavaColor    = new Color(1.00f, 0.38f, 0.00f);

        var w = new List<Vector2Int>();
        // Muro vertical central â€“ hueco en y=6 (donde estÃ¡ el agente)
        for (int y = 0; y < 5;  y++) w.Add(new Vector2Int(5, y));
        for (int y = 7; y < 12; y++) w.Add(new Vector2Int(5, y));
        // Muro este que cierra la secciÃ³n derecha por arriba y abajo
        for (int x = 6; x < 10; x++) w.Add(new Vector2Int(x, 10));
        for (int x = 6; x < 10; x++) w.Add(new Vector2Int(x, 2));
        // Muro adicional que cierra la salida rÃ¡pida por la derecha alta
        for (int y = 10; y < 12; y++) w.Add(new Vector2Int(8, y));
        for (int y = 0; y  < 3;  y++) w.Add(new Vector2Int(8, y));
        d.walls = w.ToArray();

        // Lava que penaliza intentar rodear el muro por zona equivocada
        d.lava = new Vector2Int[]
        {
            new Vector2Int(6,6), new Vector2Int(7,6),          // justo al otro lado del hueco
            new Vector2Int(6,4), new Vector2Int(6,8),          // estrecha la salida hacia el cofre
            new Vector2Int(3,3), new Vector2Int(3,4),          // trampas en zona suroeste
            new Vector2Int(3,8), new Vector2Int(3,9),          // trampas en zona noroeste
            new Vector2Int(9,5), new Vector2Int(9,6), new Vector2Int(9,7) // frente al cofre
        };
        ValidateLevel(d);
        return d;
    }

    private static LevelDefinition CreateLevel1()
    {
        // â”€â”€ NIVEL 1: "EL PANTANO" â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // TopologÃ­a: dos rutas de (1,1) â†’ (10,10).
        //   RUTA CORTA (diagonal): pasa por zona de lava densa. Alta recompensa
        //     si se sobrevive, alta penalizaciÃ³n si no.
        //   RUTA LARGA (perimeter): bordea el mapa por el este y el norte.
        //     MÃ¡s pasos pero cero lava.
        // El agente empieza abajo-izquierda, meta arriba-derecha.
        // MecÃ¡nica a aprender: evaluar riesgo vs. longitud de ruta.
        var d = ScriptableObject.CreateInstance<LevelDefinition>();
        d.id = "level_01";
        d.displayName = "Pantano";
        d.agentStart   = new Vector2Int(1, 1);
        d.goalPosition  = new Vector2Int(10, 10);
        d.floorColor   = new Color(0.08f, 0.22f, 0.10f);
        d.wallColor    = new Color(0.15f, 0.35f, 0.15f);
        d.lavaColor    = new Color(0.35f, 0.85f, 0.00f);

        var w = new List<Vector2Int>();
        // Muro horizontal que divide el mapa en dos mitades
        for (int x = 2; x < 10; x++) w.Add(new Vector2Int(x, 5));
        // Apertura en x=5 y x=6 para que la ruta corta sea posible por ahÃ­
        w.RemoveAll(v => v.x == 5 || v.x == 6);
        // Muro vertical corto que obliga a elegir: pasar por el gap o bordear
        for (int y = 6; y < 10; y++) w.Add(new Vector2Int(3, y));
        // Cierre este arriba para forzar la decisiÃ³n final
        for (int y = 7; y < 10; y++) w.Add(new Vector2Int(8, y));
        w.Add(new Vector2Int(8,10)); w.Add(new Vector2Int(7,10));
        d.walls = w.ToArray();

        // Lava densa en la zona diagonal directa â€” ruta corta pero peligrosa
        d.lava = new Vector2Int[]
        {
            new Vector2Int(4,4), new Vector2Int(5,4), new Vector2Int(6,4),
            new Vector2Int(4,5), new Vector2Int(7,5),                       // zona del gap
            new Vector2Int(5,6), new Vector2Int(6,6), new Vector2Int(7,6),
            new Vector2Int(4,7), new Vector2Int(5,7),
            new Vector2Int(6,8), new Vector2Int(7,8),
            new Vector2Int(9,3), new Vector2Int(9,4),                       // bloqueando salida este baja
            new Vector2Int(8,4), new Vector2Int(7,7), new Vector2Int(3,3),  // trampas extra en los desvíos
            new Vector2Int(2,8), new Vector2Int(2,9)                        // bloqueando ruta oeste alta
        };
        ValidateLevel(d);
        return d;
    }

    private static LevelDefinition CreateLevel2()
    {
        // â”€â”€ NIVEL 2: "LA MAZMORRA VOLCÃNICA" â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // TopologÃ­a: laberinto de espiral/caracol.
        // El agente parte de (1,10) esquina superior-izquierda.
        // El cofre estÃ¡ en (10,1) esquina inferior-derecha.
        // Hay tres "anillos" de muros concÃ©ntricos incompletos.
        // No hay ruta directa. El agente debe aprender a "desenvolver"
        // los anillos en sentido horario. La lava cubre las salidas
        // incorrectas de cada anillo.
        // MecÃ¡nica a aprender: planificaciÃ³n a largo plazo, no exploraciÃ³n miope.
        var d = ScriptableObject.CreateInstance<LevelDefinition>();
        d.id = "level_02";
        d.displayName = "Mazmorra Volcánica";
        d.agentStart   = new Vector2Int(1, 10);
        d.goalPosition  = new Vector2Int(10, 1);
        d.floorColor   = new Color(0.20f, 0.08f, 0.05f);
        d.wallColor    = new Color(0.45f, 0.20f, 0.08f);
        d.lavaColor    = new Color(1.00f, 0.20f, 0.00f);

        var w = new List<Vector2Int>();
        // Anillo exterior incompleto (apertura al sur en x=1, apertura este en y=1)
        for (int x = 2; x < 11; x++) w.Add(new Vector2Int(x, 9));  // techo del anillo exterior
        for (int y = 2; y < 9;  y++) w.Add(new Vector2Int(10, y)); // pared derecha exterior
        // Anillo medio incompleto (apertura al este en y=7, apertura sur en x=8)
        for (int x = 3; x < 9;  x++) w.Add(new Vector2Int(x, 7));  // techo anillo medio
        for (int x = 3; x < 9;  x++) w.Add(new Vector2Int(x, 3));  // base anillo medio
        for (int y = 4; y < 7;  y++) w.Add(new Vector2Int(3, y));   // pared izq media
        // Apertura del anillo medio: falta (9,7) â†’ no se agrega â†’ hueco al este
        // Anillo interior pequeÃ±o â€” obliga rodeo final
        for (int x = 5; x < 8;  x++) w.Add(new Vector2Int(x, 5));  // techo interior
        for (int y = 3; y < 5;  y++) w.Add(new Vector2Int(5, y));   // pared izq interior
        // Apertura interior: falta base sur â†’ acceso desde (x,2) libre entre x=5..7
        d.walls = w.ToArray();

        // Lava en los callejones sin salida de cada anillo
        d.lava = new Vector2Int[]
        {
            // CallejÃ³n norte falso
            new Vector2Int(2,10), new Vector2Int(3,10), new Vector2Int(4,10),
            // CallejÃ³n entre anillo exterior y medio por el sur
            new Vector2Int(5,8), new Vector2Int(6,8), new Vector2Int(7,8),
            // CallejÃ³n oeste del anillo medio
            new Vector2Int(2,5), new Vector2Int(2,6), new Vector2Int(2,7),
            // Interior del anillo interior – para quien intente cortar
            new Vector2Int(6,4), new Vector2Int(7,4),
            new Vector2Int(4,4), new Vector2Int(8,4), new Vector2Int(4,8),
            // Zona final antes del cofre
            new Vector2Int(9,1), new Vector2Int(9,2)
        };
        ValidateLevel(d);
        return d;
    }

    private static LevelDefinition CreateLevel3()
    {
        // â”€â”€ NIVEL 3: "TORRE DE CRISTAL" â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        var d = ScriptableObject.CreateInstance<LevelDefinition>();
        d.id = "level_03";
        d.displayName = "Torre de Cristal";
        d.agentStart   = new Vector2Int(1, 10);
        d.goalPosition  = new Vector2Int(10, 1);
        d.floorColor   = new Color(0.8f, 0.2f, 0.8f);
        d.wallColor    = new Color(0.5f, 0.1f, 0.5f);
        d.lavaColor    = new Color(1.0f, 0.5f, 1.0f);

        var w = new List<Vector2Int>();
        // Zig-zag
        for (int x = 2; x < 9; x++) w.Add(new Vector2Int(x, 7));
        for (int x = 4; x < 11; x++) w.Add(new Vector2Int(x, 4));
        d.walls = w.ToArray();

        d.lava = new Vector2Int[]
        {
            new Vector2Int(5,8), new Vector2Int(6,8),
            new Vector2Int(2,8), new Vector2Int(9,7),
            new Vector2Int(8,5), new Vector2Int(3,4),
            new Vector2Int(4,3), new Vector2Int(5,3),
            new Vector2Int(7,2)
        };
        ValidateLevel(d);
        return d;
    }

    private static LevelDefinition CreateLevel4()
    {
        // â”€â”€ NIVEL 4: "PASILLO SELLADO" â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // MecÃ¡nica: el cofre estÃ¡ en una habitaciÃ³n sellada con puerta lÃ¡ser.
        // El mago nace arriba-izquierda, la runa estÃ¡ abajo-izquierda.
        // Al pisar la runa, el lÃ¡ser se desactiva y se abre el paso al cofre.
        // Ruta: (1,10)â†’(1,1) runa â†’ (1,4)â†’(5,4)â†’(9,4)â†’(9,3)â†’(9,2)â†’(9,1) cofre
        var d = ScriptableObject.CreateInstance<LevelDefinition>();
        d.id = "level_04";
        d.displayName = "Pasillo Sellado";
        d.agentStart   = new Vector2Int(1, 10);
        d.goalPosition  = new Vector2Int(9, 1);
        d.pressurePlate = new Vector2Int(1, 1);
        d.floorColor   = new Color(0.15f, 0.18f, 0.22f);
        d.wallColor    = new Color(0.35f, 0.40f, 0.50f);
        d.lavaColor    = new Color(0.0f, 0.70f, 1.0f);

        var w = new List<Vector2Int>();
        // â”€â”€ HabitaciÃ³n del cofre (Ãºnica entrada = (9,2), bloqueada por lÃ¡ser) â”€â”€
        w.Add(new Vector2Int(8, 1));  // Pared izquierda
        w.Add(new Vector2Int(10, 1)); // Pared derecha
        w.Add(new Vector2Int(9, 0));  // Piso
        w.Add(new Vector2Int(8, 2));  // Marco izquierdo de la puerta
        w.Add(new Vector2Int(10, 2)); // Marco derecho de la puerta

        // â”€â”€ Barrera superior (obliga al mago a bajar por la izquierda) â”€â”€
        for (int x = 2; x <= 11; x++) w.Add(new Vector2Int(x, 10));

        // â”€â”€ Muro vertical separador con hueco en y=4 â”€â”€
        for (int y = 0; y <= 3; y++)  w.Add(new Vector2Int(4, y));
        for (int y = 5; y <= 11; y++) w.Add(new Vector2Int(4, y));

        // â”€â”€ Barrera horizontal en fila 2 (solo deja pasar por x=1) â”€â”€
        // Â¡CUIDADO! No cubrir x=9 porque es la posiciÃ³n del lÃ¡ser
        for (int x = 2; x <= 8; x++)  w.Add(new Vector2Int(x, 2));
        for (int x = 10; x <= 11; x++) w.Add(new Vector2Int(x, 2));

        d.walls = w.ToArray();
        d.lava = new Vector2Int[]
        {
            new Vector2Int(2, 7), new Vector2Int(2, 5),
            new Vector2Int(6, 5), new Vector2Int(7, 7)
        };
        d.lasers = new Vector2Int[] { new Vector2Int(9, 2) };
        ValidateLevel(d);
        return d;
    }

    private static LevelDefinition CreateLevel5()
    {
        // â”€â”€ NIVEL 5: "DOBLE DESVÃO" â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // MecÃ¡nica: el cofre estÃ¡ en la misma habitaciÃ³n sellada.
        // El mago nace arriba-izquierda, la runa estÃ¡ abajo-derecha.
        // El agente debe cruzar todo el mapa en diagonal para activar la runa
        // y regresar. Esto fuerza aprendizaje de ruta larga con desvÃ­o.
        // Ruta: (1,10)â†’abajoâ†’derechaâ†’(10,1) runa â†’ regresoâ†’(9,1) cofre
        var d = ScriptableObject.CreateInstance<LevelDefinition>();
        d.id = "level_05";
        d.displayName = "Doble Desvío";
        d.agentStart   = new Vector2Int(1, 10);
        d.goalPosition  = new Vector2Int(9, 1);
        d.pressurePlate = new Vector2Int(1, 7);
        d.floorColor   = new Color(0.25f, 0.15f, 0.10f);
        d.wallColor    = new Color(0.50f, 0.35f, 0.25f);
        d.lavaColor    = new Color(1.0f, 0.50f, 0.0f);

        var w = new List<Vector2Int>();
        // â”€â”€ HabitaciÃ³n del cofre (misma que nivel 4) â”€â”€
        w.Add(new Vector2Int(8, 1));
        w.Add(new Vector2Int(9, 0));
        w.Add(new Vector2Int(8, 2));
        w.Add(new Vector2Int(10, 1));  // Pared derecha
        w.Add(new Vector2Int(10, 2));  // Marco derecho

        // â”€â”€ Barrera superior (obliga a bajar por la izquierda) â”€â”€
        for (int x = 2; x <= 11; x++) w.Add(new Vector2Int(x, 10));

        // â”€â”€ Pared vertical Ãºnica con hueco ancho en y=6,7,8 â”€â”€
        for (int y = 0; y <= 5; y++)  w.Add(new Vector2Int(4, y));
        for (int y = 9; y <= 11; y++) w.Add(new Vector2Int(4, y));

        d.walls = w.ToArray();
        d.lava = new Vector2Int[]
        {
            new Vector2Int(6, 4), new Vector2Int(6, 5), new Vector2Int(6, 8), new Vector2Int(6, 9),
            new Vector2Int(2, 8), new Vector2Int(8, 6), new Vector2Int(10, 5)
        };
        d.lasers = new Vector2Int[] { new Vector2Int(9, 2) };
        ValidateLevel(d);
        return d;
    }

    private static LevelDefinition CreateLevel6()
    {
        // â”€â”€ NIVEL 6: "SANTUARIO CERRADO" â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // MecÃ¡nica: minimalista. El cofre estÃ¡ en una repisa aislada con
        // LA ÃšNICA entrada bloqueada por el lÃ¡ser en (9,2). No hay muros
        // horizontales extras. El agente baja por la izquierda, cruza por
        // el hueco en y=4, sube por la derecha directamente al cofre.
        // Ruta: (1,10)â†’(1,1) runa â†’ (1,4)â†’(4,4)â†’(9,4)â†’(9,3)â†’(9,2)â†’(9,1) cofre
        var d = ScriptableObject.CreateInstance<LevelDefinition>();
        d.id = "level_06";
        d.displayName = "Santuario Cerrado";
        d.agentStart   = new Vector2Int(1, 10);
        d.goalPosition  = new Vector2Int(9, 1);
        d.pressurePlate = new Vector2Int(1, 1);
        d.floorColor   = new Color(0.08f, 0.05f, 0.12f);
        d.wallColor    = new Color(0.25f, 0.15f, 0.35f);
        d.lavaColor    = new Color(0.60f, 0.0f, 0.80f);

        var w = new List<Vector2Int>();
        // â”€â”€ Paredes que aÃ­slan el cofre â”€â”€
        // Solo 3 muros: izquierda, derecha y abajo (la entrada es (9,2))
        w.Add(new Vector2Int(8, 1));  // Pared izquierda
        w.Add(new Vector2Int(10, 1)); // Pared derecha
        w.Add(new Vector2Int(9, 0));  // Piso

        // â”€â”€ Barrera superior (obliga a bajar por la izquierda) â”€â”€
        for (int x = 2; x <= 11; x++) w.Add(new Vector2Int(x, 10));

        // â”€â”€ Ãšnica pared vertical con hueco en y=4 â”€â”€
        for (int y = 0; y <= 3; y++)  w.Add(new Vector2Int(4, y));
        for (int y = 5; y <= 11; y++) w.Add(new Vector2Int(4, y));

        // Sin barreras horizontales â€” el lÃ¡ser en (9,2) es el ÃšNICO obstÃ¡culo

        d.walls = w.ToArray();
        d.lava = new Vector2Int[]
        {
            new Vector2Int(3, 5), new Vector2Int(3, 6),
            new Vector2Int(2, 2), new Vector2Int(6, 6),
            new Vector2Int(7, 3), new Vector2Int(10, 5)
        };
        d.lasers = new Vector2Int[] { new Vector2Int(9, 2) };
        ValidateLevel(d);
        return d;
    }

    private static LevelDefinition CreateLevel7()
    {
        // â”€â”€ NIVEL 7: "LA CIUDADELA" â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // MecÃ¡nica: el cofre estÃ¡ en la misma habitaciÃ³n sellada con lÃ¡ser.
        // El mago nace arriba-izquierda, baja por el borde izquierdo hasta la
        // runa en (1,1), luego cruza horizontalmente por el gap en y=4
        // atravesando dos paredes verticales con hueco alineado.
        // Ruta: (1,10)â†’(1,1) runa â†’ (1,4)â†’(6,4)â†’(9,4)â†’(9,2)â†’(9,1) cofre
        var d = ScriptableObject.CreateInstance<LevelDefinition>();
        d.id = "level_07";
        d.displayName = "Ciudadela";
        d.agentStart   = new Vector2Int(1, 10);
        d.goalPosition  = new Vector2Int(9, 1);
        d.pressurePlate = new Vector2Int(1, 1);
        d.floorColor   = new Color(0.15f, 0.20f, 0.18f);
        d.wallColor    = new Color(0.30f, 0.45f, 0.40f);
        d.lavaColor    = new Color(0.0f, 0.80f, 0.60f);

        var w = new List<Vector2Int>();
        // â”€â”€ HabitaciÃ³n del cofre â”€â”€
        w.Add(new Vector2Int(8, 1));
        w.Add(new Vector2Int(10, 1));
        w.Add(new Vector2Int(9, 0));
        w.Add(new Vector2Int(8, 2));
        w.Add(new Vector2Int(10, 2));

        // â”€â”€ Barrera superior (obliga a bajar por la izquierda) â”€â”€
        for (int x = 2; x <= 11; x++) w.Add(new Vector2Int(x, 10));

        // â”€â”€ Pared vertical izq con hueco en y=4 â”€â”€
        for (int y = 5; y <= 11; y++) w.Add(new Vector2Int(3, y));

        // â”€â”€ Pared vertical centro con hueco en y=4 (alineado con la izq) â”€â”€
        for (int y = 0; y <= 3; y++)  w.Add(new Vector2Int(6, y));
        for (int y = 5; y <= 11; y++) w.Add(new Vector2Int(6, y));

        // â”€â”€ Barrera horizontal baja en fila 2 (obliga a cruzar por y=4) â”€â”€
        // Â¡CUIDADO! No cubrir x=9 porque es la posiciÃ³n del lÃ¡ser
        for (int x = 4; x <= 8; x++)  w.Add(new Vector2Int(x, 2));
        for (int x = 10; x <= 11; x++) w.Add(new Vector2Int(x, 2));

        d.walls = w.ToArray();
        d.lava = new Vector2Int[]
        {
            new Vector2Int(2, 7), new Vector2Int(2, 5),
            new Vector2Int(5, 6), new Vector2Int(7, 6), new Vector2Int(8, 5)
        };
        d.lasers = new Vector2Int[] { new Vector2Int(9, 2) };
        ValidateLevel(d);
        return d;
    }

    private static LevelDefinition CreateLevel8()
    {
        // â”€â”€ NIVEL 8: "LAS CATACUMBAS" â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // MecÃ¡nica: el mago nace arriba-derecha, la runa estÃ¡ abajo-izquierda.
        // Debe bajar por el borde derecho hasta y=4, cruzar hacia la izquierda
        // por el hueco en la pared vertical central, y luego bajar a la runa.
        // Al activarla, sube y cruza de vuelta a la derecha para llegar al cofre.
        // Ruta: (10,10)â†’(10,4)â†’(5,4)â†’(1,4)â†’(1,1) runa â†’
        //       (1,1)â†’(1,4)â†’(5,4)â†’(9,4)â†’(9,2)â†’(9,1) cofre
        var d = ScriptableObject.CreateInstance<LevelDefinition>();
        d.id = "level_08";
        d.displayName = "Catacumbas";
        d.agentStart   = new Vector2Int(10, 10);
        d.goalPosition  = new Vector2Int(9, 1);
        d.pressurePlate = new Vector2Int(1, 1);
        d.floorColor   = new Color(0.08f, 0.08f, 0.12f);
        d.wallColor    = new Color(0.25f, 0.25f, 0.35f);
        d.lavaColor    = new Color(0.50f, 0.30f, 0.80f);

        var w = new List<Vector2Int>();
        // â”€â”€ HabitaciÃ³n del cofre â”€â”€
        w.Add(new Vector2Int(8, 1));
        w.Add(new Vector2Int(10, 1));
        w.Add(new Vector2Int(9, 0));
        w.Add(new Vector2Int(8, 2));
        w.Add(new Vector2Int(10, 2));

        // â”€â”€ Barrera superior derecha (obliga a bajar por el borde derecho) â”€â”€
        for (int x = 2; x <= 8; x++) w.Add(new Vector2Int(x, 10));

        // â”€â”€ Pared vertical central con hueco ancho en y=4,5,6 â”€â”€
        for (int y = 0; y <= 3; y++)  w.Add(new Vector2Int(5, y));
        for (int y = 7; y <= 11; y++) w.Add(new Vector2Int(5, y));

        // â”€â”€ Pared horizontal media (fuerza a cruzar por y=4 o por x=10,11) â”€â”€
        for (int x = 0; x <= 4; x++)  w.Add(new Vector2Int(x, 7));
        for (int x = 6; x <= 9; x++) w.Add(new Vector2Int(x, 7));

        d.walls = w.ToArray();
        d.lava = new Vector2Int[]
        {
            new Vector2Int(5, 5), new Vector2Int(5, 6),
            new Vector2Int(3, 5), new Vector2Int(2, 3),
            new Vector2Int(8, 5), new Vector2Int(10, 8)
        };
        d.lasers = new Vector2Int[] { new Vector2Int(9, 2) };
        ValidateLevel(d);
        return d;
    }

    private static LevelDefinition CreateLevel9()
    {
        // â”€â”€ NIVEL 9: "EL BASTIÃ“N FINAL" â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // MecÃ¡nica: la mÃ¡s extrema. El mago nace abajo-izquierda y la runa
        // estÃ¡ arriba-derecha â€” el agente debe cruzar TODO el mapa en diagonal.
        // Una barrera baja le impide salir por la derecha desde abajo,
        // obligÃ¡ndolo a subir por el borde izquierdo, cruzar por el centro
        // a travÃ©s de x=5 en y=6, y luego subir a la runa. Al activarla,
        // debe bajar por el borde derecho hasta el cofre.
        // Ruta: (1,1)â†’arribaâ†’(5,6)â†’derechaâ†’(10,10) runa â†’
        //       (10,10)â†’abajoâ†’(9,3)â†’(9,2)â†’(9,1) cofre
        var d = ScriptableObject.CreateInstance<LevelDefinition>();
        d.id = "level_09";
        d.displayName = "Bastión Final";
        d.agentStart   = new Vector2Int(1, 1);
        d.goalPosition  = new Vector2Int(9, 1);
        d.pressurePlate = new Vector2Int(10, 10);
        d.floorColor   = new Color(0.20f, 0.10f, 0.05f);
        d.wallColor    = new Color(0.45f, 0.25f, 0.15f);
        d.lavaColor    = new Color(1.0f, 0.40f, 0.0f);

        var w = new List<Vector2Int>();
        // â”€â”€ HabitaciÃ³n del cofre â”€â”€
        w.Add(new Vector2Int(8, 1));
        w.Add(new Vector2Int(10, 1));
        w.Add(new Vector2Int(9, 0));
        w.Add(new Vector2Int(8, 2));
        w.Add(new Vector2Int(10, 2));

        // â”€â”€ Barrera baja: impide ir a la derecha desde la posiciÃ³n inicial â”€â”€
        // Â¡CUIDADO! No cubrir x=9 porque es la posiciÃ³n del cofre
        for (int x = 2; x <= 8; x++)  w.Add(new Vector2Int(x, 1));
        for (int x = 10; x <= 11; x++) w.Add(new Vector2Int(x, 1));

        // â”€â”€ Pared horizontal media con hueco en x=5 â”€â”€
        for (int x = 0; x <= 4; x++)  w.Add(new Vector2Int(x, 6));
        for (int x = 6; x <= 11; x++) w.Add(new Vector2Int(x, 6));

        // â”€â”€ Pared vertical derecha baja (cierra paso directo desde abajo) â”€â”€
        for (int y = 2; y <= 4; y++) w.Add(new Vector2Int(10, y));

        d.walls = w.ToArray();
        d.lava = new Vector2Int[]
        {
            new Vector2Int(6, 9), new Vector2Int(7, 9), new Vector2Int(8, 9),
            new Vector2Int(2, 4), new Vector2Int(4, 8), new Vector2Int(8, 7), new Vector2Int(10, 8)
        };
        d.lasers = new Vector2Int[] { new Vector2Int(9, 2) };
        ValidateLevel(d);
        return d;
    }

    private static LevelDefinition CreateLevel10()
    {
        // â”€â”€ NIVEL 10: "SERPIENTE DE MAGMA" â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // Pasillo serpenteante estrecho con trampas de lava en cada curva.
        var d = ScriptableObject.CreateInstance<LevelDefinition>();
        d.id = "level_10";
        d.displayName = "Serpiente de Magma";
        d.agentStart   = new Vector2Int(0, 10);
        d.goalPosition = new Vector2Int(11, 1);
        d.floorColor   = new Color(0.18f, 0.11f, 0.08f);
        d.wallColor    = new Color(0.48f, 0.32f, 0.24f);
        d.lavaColor    = new Color(1.00f, 0.32f, 0.00f);

        var w = new List<Vector2Int>();
        for (int x = 0; x <= 9; x++)  w.Add(new Vector2Int(x, 8));
        for (int x = 2; x <= 11; x++) w.Add(new Vector2Int(x, 6));
        for (int x = 0; x <= 9; x++)  w.Add(new Vector2Int(x, 4));
        for (int x = 2; x <= 11; x++) w.Add(new Vector2Int(x, 2));

        d.walls = w.ToArray();
        // Lava en esquinas falsas y bordes, dejando SIEMPRE libre el pasillo principal
        d.lava = new Vector2Int[]
        {
            new Vector2Int(5, 11), new Vector2Int(9, 11),
            new Vector2Int(11, 9), new Vector2Int(0, 7),
            new Vector2Int(11, 5), new Vector2Int(0, 3),
            new Vector2Int(5, 0),  new Vector2Int(8, 0)
        };
        ValidateLevel(d);
        return d;
    }

    private static LevelDefinition CreateLevel11()
    {
        // â”€â”€ NIVEL 11: "PRISIÃ“N DE CRISTAL" â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // Laberinto en espiral con doble puerta lÃ¡ser y runa en la esquina opuesta.
        var d = ScriptableObject.CreateInstance<LevelDefinition>();
        d.id = "level_11";
        d.displayName = "Prisión de Cristal";
        d.agentStart    = new Vector2Int(5, 5);
        d.goalPosition  = new Vector2Int(10, 1);
        d.pressurePlate = new Vector2Int(1, 10);
        d.floorColor    = new Color(0.08f, 0.14f, 0.20f);
        d.wallColor     = new Color(0.32f, 0.50f, 0.62f);
        d.lavaColor     = new Color(0.20f, 0.85f, 1.00f);

        var w = new List<Vector2Int>();
        // CÃ¡mara del cofre sellada (solo se abre por x=10, y=2..3)
        w.Add(new Vector2Int(9, 0));
        w.Add(new Vector2Int(9, 1));
        w.Add(new Vector2Int(9, 2));
        w.Add(new Vector2Int(10, 0));
        w.Add(new Vector2Int(11, 0));
        w.Add(new Vector2Int(11, 1));
        w.Add(new Vector2Int(11, 2));

        // Muros interiores que obligan a dar la vuelta larga
        for (int y = 2; y <= 9; y++)  w.Add(new Vector2Int(3, y));
        for (int x = 5; x <= 10; x++) w.Add(new Vector2Int(x, 8));
        for (int x = 4; x <= 8; x++)  w.Add(new Vector2Int(x, 3));

        d.walls = w.ToArray();
        d.lava = new Vector2Int[]
        {
            new Vector2Int(1, 6), new Vector2Int(2, 6),
            new Vector2Int(6, 6), new Vector2Int(7, 6),
            new Vector2Int(5, 1), new Vector2Int(6, 1),
            new Vector2Int(7, 9), new Vector2Int(8, 9)
        };
        d.lasers = new Vector2Int[] { new Vector2Int(10, 2), new Vector2Int(10, 3) };
        ValidateLevel(d);
        return d;
    }

    private static LevelDefinition CreateLevel12()
    {
        // â”€â”€ NIVEL 12: "PUENTE DE CENIZA" â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // Islas y pasos estrechos rodeados de grandes lagos de lava.
        var d = ScriptableObject.CreateInstance<LevelDefinition>();
        d.id = "level_12";
        d.displayName = "Puente de Ceniza";
        d.agentStart   = new Vector2Int(1, 1);
        d.goalPosition = new Vector2Int(10, 10);
        d.floorColor   = new Color(0.14f, 0.12f, 0.12f);
        d.wallColor    = new Color(0.38f, 0.34f, 0.34f);
        d.lavaColor    = new Color(0.95f, 0.22f, 0.10f);

        var w = new List<Vector2Int>();
        for (int y = 0; y <= 4; y++)  w.Add(new Vector2Int(3, y));
        for (int y = 6; y <= 8; y++)  w.Add(new Vector2Int(3, y));
        for (int y = 3; y <= 5; y++)  w.Add(new Vector2Int(8, y));
        for (int y = 7; y <= 11; y++) w.Add(new Vector2Int(8, y));

        d.walls = w.ToArray();
        d.lava = new Vector2Int[]
        {
            new Vector2Int(1, 4), new Vector2Int(2, 4),
            new Vector2Int(1, 7), new Vector2Int(2, 7),
            new Vector2Int(5, 2), new Vector2Int(6, 2),
            new Vector2Int(5, 3), new Vector2Int(6, 3),
            new Vector2Int(5, 8), new Vector2Int(6, 8),
            new Vector2Int(5, 9), new Vector2Int(6, 9),
            new Vector2Int(9, 4), new Vector2Int(10, 4),
            new Vector2Int(9, 7), new Vector2Int(10, 7)
        };
        ValidateLevel(d);
        return d;
    }

    private static LevelDefinition CreateLevel13()
    {
        // â”€â”€ NIVEL 13: "CÃMARA DEL SELLO" â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // El cofre estÃ¡ al lado del mago tras un lÃ¡ser; la runa estÃ¡ en el extremo opuesto.
        var d = ScriptableObject.CreateInstance<LevelDefinition>();
        d.id = "level_13";
        d.displayName = "Cámara del Sello";
        d.agentStart    = new Vector2Int(1, 10);
        d.goalPosition  = new Vector2Int(1, 8);
        d.pressurePlate = new Vector2Int(10, 1);
        d.floorColor    = new Color(0.14f, 0.08f, 0.20f);
        d.wallColor     = new Color(0.45f, 0.28f, 0.58f);
        d.lavaColor     = new Color(1.00f, 0.20f, 0.65f);

        var w = new List<Vector2Int>();
        // CÃ¡mara del cofre sellada por un Ãºnico lÃ¡ser en (1, 9)
        w.Add(new Vector2Int(0, 7));
        w.Add(new Vector2Int(0, 8));
        w.Add(new Vector2Int(0, 9));
        w.Add(new Vector2Int(1, 7));
        w.Add(new Vector2Int(2, 7));
        w.Add(new Vector2Int(2, 8));
        w.Add(new Vector2Int(2, 9));

        // Barreras del recorrido hacia la runa (10, 1)
        for (int x = 0; x <= 8; x++) w.Add(new Vector2Int(x, 6));
        for (int y = 0; y <= 4; y++) w.Add(new Vector2Int(6, y));
        for (int x = 0; x <= 4; x++) w.Add(new Vector2Int(x, 3));
        for (int y = 2; y <= 4; y++) w.Add(new Vector2Int(9, y));

        d.walls = w.ToArray();
        d.lava = new Vector2Int[]
        {
            new Vector2Int(4, 10), new Vector2Int(5, 10),
            new Vector2Int(7, 8),  new Vector2Int(8, 8),
            new Vector2Int(4, 5),  new Vector2Int(5, 5),
            new Vector2Int(8, 2),  new Vector2Int(8, 3)
        };
        d.lasers = new Vector2Int[] { new Vector2Int(1, 9) };
        ValidateLevel(d);
        return d;
    }

    private static LevelDefinition CreateLevel14()
    {
        // â”€â”€ NIVEL 14: "ABISMO DEL MAESTRO" â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // Reto final: santuario central con doble lÃ¡ser y anillo exterior de muros y lava.
        var d = ScriptableObject.CreateInstance<LevelDefinition>();
        d.id = "level_14";
        d.displayName = "Abismo del Maestro";
        d.agentStart    = new Vector2Int(0, 0);
        d.goalPosition  = new Vector2Int(6, 6);
        d.pressurePlate = new Vector2Int(11, 11);
        d.floorColor    = new Color(0.10f, 0.08f, 0.06f);
        d.wallColor     = new Color(0.62f, 0.48f, 0.22f);
        d.lavaColor     = new Color(1.00f, 0.50f, 0.05f);

        var w = new List<Vector2Int>();
        // Santuario central sellado (solo se abre por x=6, y=7..8)
        w.Add(new Vector2Int(5, 5));
        w.Add(new Vector2Int(5, 6));
        w.Add(new Vector2Int(5, 7));
        w.Add(new Vector2Int(6, 5));
        w.Add(new Vector2Int(7, 5));
        w.Add(new Vector2Int(7, 6));
        w.Add(new Vector2Int(7, 7));

        // Anillo exterior de muros con pasos estrechos
        for (int x = 2; x <= 9; x++) w.Add(new Vector2Int(x, 2));
        for (int y = 3; y <= 9; y++) w.Add(new Vector2Int(2, y));
        for (int y = 3; y <= 9; y++) w.Add(new Vector2Int(9, y));
        for (int x = 4; x <= 7; x++) w.Add(new Vector2Int(x, 9));

        d.walls = w.ToArray();
        d.lava = new Vector2Int[]
        {
            new Vector2Int(0, 5),  new Vector2Int(0, 6),
            new Vector2Int(11, 5), new Vector2Int(11, 6),
            new Vector2Int(5, 1),  new Vector2Int(6, 1),
            new Vector2Int(5, 11), new Vector2Int(6, 11),
            new Vector2Int(4, 4),  new Vector2Int(8, 4)
        };
        d.lasers = new Vector2Int[] { new Vector2Int(6, 7), new Vector2Int(6, 8) };
        ValidateLevel(d);
        return d;
    }

    /// <summary>
    /// Valida que agentStart y goalPosition no coincidan con obstÃ¡culos y que exista
    /// conectividad BFS entre los puntos clave. Para niveles con pressurePlate:
    ///   - Debe haber ruta agenteâ†’runa
    ///   - Sin lÃ¡seres no debe haber ruta agenteâ†’cofre (el lÃ¡ser bloquea)
    ///   - Con lÃ¡seres abiertos debe haber ruta agenteâ†’cofre
    /// Para niveles sin pressurePlate: debe haber ruta agenteâ†’cofre directa.
    /// </summary>
    private static void ValidateLevel(LevelDefinition d)
    {
        const int GRID = 12;
        var occupied = new HashSet<Vector2Int>();
        if (d.walls != null) foreach (var v in d.walls) occupied.Add(v);
        if (d.lava  != null) foreach (var v in d.lava)  occupied.Add(v);

        // Los lÃ¡seres tambiÃ©n bloquean (como los muros) hasta que se activa la runa
        var lasers = d.lasers != null ? new HashSet<Vector2Int>(d.lasers) : new HashSet<Vector2Int>();
        foreach (var l in lasers) occupied.Add(l);

        // 1. Validar que agentStart, goalPosition y pressurePlate no estÃ©n sobre obstÃ¡culos
        bool startBlocked = occupied.Contains(d.agentStart);
        bool goalBlocked  = occupied.Contains(d.goalPosition);
        bool runeBlocked  = d.pressurePlate.x >= 0 && occupied.Contains(d.pressurePlate);

        if (startBlocked)
            Debug.LogError($"[Level {d.id}] agentStart {d.agentStart} está sobre un obstáculo. Ajusta el diseño del nivel.");
        if (goalBlocked)
            Debug.LogError($"[Level {d.id}] goalPosition {d.goalPosition} está sobre un obstáculo. Ajusta el diseño del nivel.");
        if (runeBlocked)
            Debug.LogError($"[Level {d.id}] pressurePlate {d.pressurePlate} está sobre un obstáculo. La runa es inalcanzable.");

        if (startBlocked || goalBlocked || runeBlocked) return;

        // 2. Construir grilla lÃ³gica para BFS
        bool IsBlocked(int x, int y)
        {
            if (x < 0 || x >= GRID || y < 0 || y >= GRID) return true;
            return occupied.Contains(new Vector2Int(x, y));
        }

        bool BFS(Vector2Int start, Vector2Int goal, HashSet<Vector2Int> extraWalkable)
        {
            if (start == goal) return true;
            var visited = new HashSet<Vector2Int>();
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            visited.Add(start);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = current.x + dx;
                        int ny = current.y + dy;
                        var next = new Vector2Int(nx, ny);
                        if (visited.Contains(next)) continue;
                        if (IsBlocked(nx, ny))
                        {
                            // Si estÃ¡ bloqueado pero estÃ¡ en extraWalkable, permitir
                            if (extraWalkable == null || !extraWalkable.Contains(next))
                                continue;
                        }
                        // Anti-corner-cutting: no diagonales si el cardinal adyacente estÃ¡ bloqueado
                        if (dx != 0 && dy != 0)
                        {
                            var card1 = new Vector2Int(current.x + dx, current.y);
                            var card2 = new Vector2Int(current.x, current.y + dy);
                            bool card1Blocked = IsBlocked(card1.x, card1.y) && (extraWalkable == null || !extraWalkable.Contains(card1));
                            bool card2Blocked = IsBlocked(card2.x, card2.y) && (extraWalkable == null || !extraWalkable.Contains(card2));
                            if (card1Blocked || card2Blocked) continue;
                        }
                        if (next == goal) return true;
                        visited.Add(next);
                        queue.Enqueue(next);
                    }
                }
            }
            return false;
        }

        bool hasRune = d.pressurePlate.x >= 0;

        if (hasRune)
        {
            // 3a. Validar ruta agente â†’ runa (debe existir)
            bool pathToRune = BFS(d.agentStart, d.pressurePlate, null);
            if (!pathToRune)
                Debug.LogError($"[Level {d.id}] No hay ruta desde agentStart {d.agentStart} hasta la runa {d.pressurePlate}. El agente no puede activar el interruptor.");
            else
                Debug.Log($"[Level {d.id}] ✅ Ruta agente → runa existe");

            // 3b. Validar que SIN lÃ¡seres NO haya ruta al cofre (el lÃ¡ser debe bloquear)
            bool pathToGoalBlocked = BFS(d.agentStart, d.goalPosition, null);
            if (pathToGoalBlocked && lasers.Count > 0)
                Debug.LogError($"[Level {d.id}] Hay ruta directa agente→cofre SIN activar la runa. El láser no bloquea el paso.");
            else if (lasers.Count > 0)
                Debug.Log($"[Level {d.id}] ✅ Láser bloquea correctamente la ruta al cofre");

            // 3c. Validar que CON lÃ¡seres abiertos SÃ haya ruta al cofre
            bool pathToGoalOpen = BFS(d.agentStart, d.goalPosition, lasers);
            if (!pathToGoalOpen && lasers.Count > 0)
                Debug.LogError($"[Level {d.id}] No hay ruta agente→cofre INCLUSO tras abrir láseres. El nivel es imposible.");
            else if (lasers.Count > 0)
                Debug.Log($"[Level {d.id}] ✅ Con láseres abiertos hay ruta al cofre");
        }
        else
        {
            // 4. Sin runa: validar ruta directa agente â†’ cofre
            bool pathToGoal = BFS(d.agentStart, d.goalPosition, null);
            if (!pathToGoal)
                Debug.LogError($"[Level {d.id}] No hay ruta desde agentStart {d.agentStart} hasta goalPosition {d.goalPosition}. El nivel es imposible.");
            else
                Debug.Log($"[Level {d.id}] ✅ Ruta directa agente → cofre existe");
        }
    }

    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    //  PISO TILEADO
    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private void BuildFloor(LevelDefinition lvlDef)
    {
        Sprite chosenFloor = GetFloorSpriteForLevel(lvlDef);
        if (chosenFloor == null) return;
        // Buscar y destruir piso anterior
        Transform existingFloor = grid.transform.Find("Piso");
        if (existingFloor != null) Destroy(existingFloor.gameObject);

        GameObject obj = new GameObject("Piso");
        obj.transform.position = grid.transform.position;
        obj.transform.SetParent(grid.transform);
        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = chosenFloor;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = grid.gridWorldSize;
        sr.sortingOrder = -2;
        // Mezclar hacia blanco para que el color propio de cada bioma luzca sin apagarse a gris
        sr.color = lvlDef != null ? Color.Lerp(lvlDef.floorColor, Color.white, 0.58f) : Color.white;
    }

    private Sprite GetFloorSpriteForLevel(LevelDefinition lvlDef)
    {
        if (lvlDef == null) return floorSprite;
        switch (lvlDef.id)
        {
            case "level_01": // Pantano
            case "level_07": // Ciudadela
                return floorMossSprite ?? floorSprite;

            case "level_02": // Mazmorra Volcánica
            case "level_05": // Doble Desvío
            case "level_09": // Bastión Final
            case "level_10": // Serpiente de Magma
            case "level_12": // Puente de Ceniza
            case "level_14": // Abismo del Maestro
                return floorBasaltSprite ?? floorSprite;

            case "level_03": // Torre de Cristal
            case "level_11": // Prisión de Cristal
                return floorCrystalSprite ?? floorSprite;

            default:
                return floorSprite;
        }
    }

    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    //  GENERACIÃ“N DE SPRITES PROCEDIMENTALES
    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private void EnsureSprites()
    {
        if (floorSprite        == null) floorSprite        = MakeFloorSprite();
        if (floorMossSprite    == null) floorMossSprite    = MakeMossFloorSprite();
        if (floorBasaltSprite  == null) floorBasaltSprite  = MakeBasaltFloorSprite();
        if (floorCrystalSprite == null) floorCrystalSprite = MakeCrystalFloorSprite();
        if (wallSprite         == null) wallSprite         = MakeWallSprite();
        if (lavaSprite     == null) lavaSprite     = MakeLavaSprite();
        if (runeSprite     == null) runeSprite     = MakeRuneSprite();
        if (shadowSprite   == null) shadowSprite   = MakeShadowSprite();
        if (pebbleSprite   == null) pebbleSprite   = MakePebbleSprite();
        if (crackSprite    == null) crackSprite    = MakeCrackSprite();
        if (boneSprite     == null) boneSprite     = MakeBoneSprite();
        if (torchSprite       == null) torchSprite       = MakeTorchSprite();
        if (lavaGlowSprite    == null) lavaGlowSprite    = MakeLavaGlowSprite();
        if (brazierSprite     == null) brazierSprite     = MakeBrazierSprite();
        if (mossSprite        == null) mossSprite        = MakeMossSprite();
        if (skullPropSprite   == null) skullPropSprite   = MakeSkullPropSprite();
        if (chestCarpetSprite == null) chestCarpetSprite = MakeChestCarpetSprite();

        if (chestClosedSprite == null || chestOpenFrames == null)
        {
            var chest = MakeChestSprites();
            chestClosedSprite = chest[0];
            chestOpenFrames   = chest;
        }

        if (playerIdleFrames == null) playerIdleFrames = MakePlayerIdleFrames();
        if (playerWalkFrames == null) playerWalkFrames  = MakePlayerWalkFrames();
    }

    private void AddPointLight2D(GameObject targetObj, Color color, float intensity, float outerRadius, float falloff, float pulseSpeed = 3.2f, float pulseAmp = 0.12f)
    {
        if (targetObj == null) return;
        Transform existing = targetObj.transform.Find("DungeonPointLight2D");
        Light2D light2D;
        if (existing != null)
        {
            light2D = existing.GetComponent<Light2D>();
            if (light2D == null) light2D = existing.gameObject.AddComponent<Light2D>();
        }
        else
        {
            GameObject lightObj = new GameObject("DungeonPointLight2D");
            lightObj.transform.SetParent(targetObj.transform, false);
            lightObj.transform.localPosition = Vector3.zero;
            light2D = lightObj.AddComponent<Light2D>();
        }

        light2D.lightType = Light2D.LightType.Point;
        light2D.color = color;
        light2D.intensity = intensity;
        light2D.pointLightInnerRadius = 0.25f;
        light2D.pointLightOuterRadius = outerRadius;
        light2D.falloffIntensity = falloff;

        Light2DPulse pulse = light2D.GetComponent<Light2DPulse>();
        if (pulse == null) pulse = light2D.gameObject.AddComponent<Light2DPulse>();
        pulse.baseIntensity = intensity;
        pulse.intensityAmplitude = pulseAmp;
        pulse.pulseSpeed = pulseSpeed;
        pulse.baseRadius = outerRadius;
        pulse.radiusAmplitude = outerRadius * 0.06f;
    }

    private void AddDropShadow(GameObject targetObj, Vector3 localOffset, Vector3 localScale, int sortingOrder)
    {
        if (targetObj == null || shadowSprite == null) return;
        Transform existing = targetObj.transform.Find("DropShadow");
        GameObject shadowObj;
        if (existing != null)
        {
            shadowObj = existing.gameObject;
        }
        else
        {
            shadowObj = new GameObject("DropShadow");
            shadowObj.transform.SetParent(targetObj.transform, false);
        }
        shadowObj.transform.localPosition = localOffset;
        shadowObj.transform.localScale = localScale;

        SpriteRenderer sr = shadowObj.GetComponent<SpriteRenderer>();
        if (sr == null) sr = shadowObj.AddComponent<SpriteRenderer>();
        sr.sprite = shadowSprite;
        sr.sortingOrder = sortingOrder;
        sr.color = new Color(0f, 0f, 0f, 0.42f);
    }

    private Sprite MakeShadowSprite()
    {
        int w = 24, h = 12;
        Texture2D tex = MakeBlankTex(w, h, FilterMode.Bilinear);
        Vector2 c = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
        {
            float dx = (x - c.x) / (w * 0.5f);
            float dy = (y - c.y) / (h * 0.5f);
            float d = dx * dx + dy * dy;
            float a = Mathf.Clamp01(1f - d);
            tex.SetPixel(x, y, new Color(0f, 0f, 0f, a * a));
        }
        tex.Apply();
        return MakeSprite(tex, new Vector2(0.5f, 0.5f), 24f);
    }

    // ── PISO PANTANO: adoquines con musgo verde 32x32 ────────────────
    private Sprite MakeMossFloorSprite()
    {
        int s = 32;
        Texture2D tex = MakeBlankTex(s, s, FilterMode.Point);
        Color mossDeep  = HexColor("1F3B20");
        Color mossMid   = HexColor("2F5E2E");
        Color mossHi    = HexColor("4F8A3A");
        Color stoneBase = HexColor("4C5A4B");
        Color stoneHi   = HexColor("667864");
        Color stoneDark = HexColor("354035");

        for (int x = 0; x < s; x++)
        for (int y = 0; y < s; y++)
        {
            int tx = x % 16;
            int ty = (y + ((x / 16) * 8)) % 16;
            int hash = (x * 73856093 ^ y * 19349663) & 255;

            bool border = (tx == 0 || tx == 15 || ty == 0 || ty == 15);
            bool corner = (tx == 1 && ty == 1) || (tx == 14 && ty == 1) || (tx == 1 && ty == 14) || (tx == 14 && ty == 14);
            if (border || corner)
            {
                tex.SetPixel(x, y, hash < 90 ? mossHi : (hash < 180 ? mossMid : mossDeep));
                continue;
            }
            if (ty == 14 || tx == 2) tex.SetPixel(x, y, stoneHi);
            else if (ty == 2 || tx == 14) tex.SetPixel(x, y, stoneDark);
            else if (hash < 28) tex.SetPixel(x, y, mossMid);
            else if (hash > 228) tex.SetPixel(x, y, stoneHi);
            else tex.SetPixel(x, y, stoneBase);
        }
        tex.Apply();
        return MakeSprite(tex, new Vector2(0.5f, 0.5f), 32f);
    }

    // ── PISO VOLCÁNICO: basalto oscuro con grietas de brasa 32x32 ────
    private Sprite MakeBasaltFloorSprite()
    {
        int s = 32;
        Texture2D tex = MakeBlankTex(s, s, FilterMode.Point);
        Color basaltDark = HexColor("261A18");
        Color basaltBase = HexColor("382522");
        Color basaltHi   = HexColor("523732");
        Color emberDim   = HexColor("8C2D12");
        Color emberHot   = HexColor("D9531E");

        for (int x = 0; x < s; x++)
        for (int y = 0; y < s; y++)
        {
            int tx = x % 16;
            int ty = y % 16;
            int hash = (x * 83492791 ^ y * 297121507) & 255;

            if (tx == 0 || ty == 0)
            {
                tex.SetPixel(x, y, hash < 65 ? emberHot : (hash < 155 ? emberDim : basaltDark));
                continue;
            }
            if (ty == 15 || tx == 1) tex.SetPixel(x, y, basaltHi);
            else if (ty == 1 || tx == 15) tex.SetPixel(x, y, basaltDark);
            else if ((x == 10 && y >= 5 && y <= 11) || (y == 22 && x >= 18 && x <= 25))
                tex.SetPixel(x, y, hash < 120 ? emberDim : basaltDark);
            else if (hash < 35) tex.SetPixel(x, y, basaltDark);
            else if (hash > 232) tex.SetPixel(x, y, basaltHi);
            else tex.SetPixel(x, y, basaltBase);
        }
        tex.Apply();
        return MakeSprite(tex, new Vector2(0.5f, 0.5f), 32f);
    }

    // ── PISO CRISTAL: baldosas romboidales arcanas 32x32 ─────────────
    private Sprite MakeCrystalFloorSprite()
    {
        int s = 32;
        Texture2D tex = MakeBlankTex(s, s, FilterMode.Point);
        Color darkTile  = HexColor("2A2E4D");
        Color midTile   = HexColor("3F4975");
        Color lightTile = HexColor("5C6DA3");
        Color rim       = HexColor("1B1E33");
        Color glint     = HexColor("8EC5FC");

        for (int x = 0; x < s; x++)
        for (int y = 0; y < s; y++)
        {
            int tx = x % 16;
            int ty = y % 16;
            int diamond = Mathf.Abs(tx - 8) + Mathf.Abs(ty - 8);
            if (tx == 0 || ty == 0)
            {
                tex.SetPixel(x, y, rim);
            }
            else if (diamond == 7)
            {
                tex.SetPixel(x, y, lightTile);
            }
            else if (diamond < 7)
            {
                int hash = (x * 73856093 ^ y * 19349663) & 255;
                tex.SetPixel(x, y, hash > 235 ? glint : (diamond < 3 ? lightTile : midTile));
            }
            else
            {
                tex.SetPixel(x, y, darkTile);
            }
        }
        tex.Apply();
        return MakeSprite(tex, new Vector2(0.5f, 0.5f), 32f);
    }

    private void SpawnAmbientEmbers()
    {
        if (currentLevelContainer == null || grid == null) return;
        GameObject emberObj = new GameObject("AmbientEmbers");
        emberObj.transform.SetParent(currentLevelContainer.transform, false);
        emberObj.transform.position = grid.transform.position;

        ParticleSystem ps = emberObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3.0f, 5.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.13f);
        main.maxParticles = 35;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1.0f, 0.65f, 0.25f, 0.55f),
            new Color(1.0f, 0.90f, 0.55f, 0.35f));

        var emission = ps.emission;
        emission.rateOverTime = 7f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(grid.gridWorldSize.x, grid.gridWorldSize.y, 0.1f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.y = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
        vel.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(new Color(1f, 0.78f, 0.3f), 0f),
                new GradientColorKey(new Color(1f, 0.45f, 0.1f), 1f)
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.75f, 0.25f),
                new GradientAlphaKey(0.5f, 0.75f),
                new GradientAlphaKey(0f, 1f)
            });
        col.color = grad;

        var psr = emberObj.GetComponent<ParticleSystemRenderer>();
        if (psr != null)
        {
            psr.material = new Material(Shader.Find("Sprites/Default"));
            psr.sortingOrder = 15;
        }
    }

    // ─────────────────────────────────────────────────────────────────
    //  DECORACIÓN AMBIENTAL (sin colliders, no afecta pathfinding)
    // ─────────────────────────────────────────────────────────────────
    private void DecorateDungeon(
        int levelIndex,
        LevelDefinition lvlDef,
        Vector2Int heroStart,
        Vector2Int treasurePos,
        Vector2Int runePos,
        List<Vector2Int> wallList,
        List<Vector2Int> lavaList,
        List<Vector2Int> laserList)
    {
        if (currentLevelContainer == null || grid == null) return;

        GameObject decoRoot = new GameObject("DungeonDecorations");
        decoRoot.transform.SetParent(currentLevelContainer.transform, false);

        var occupied = new HashSet<Vector2Int>();
        foreach (var v in wallList) occupied.Add(v);
        foreach (var v in lavaList) occupied.Add(v);
        foreach (var v in laserList) occupied.Add(v);
        occupied.Add(heroStart);
        occupied.Add(treasurePos);
        if (runePos.x >= 0) occupied.Add(runePos);

        // 1. Marco de piedra decorativo alrededor de la grilla 12x12
        Color frameTint = lvlDef != null
            ? Color.Lerp(lvlDef.wallColor, new Color(0.18f, 0.16f, 0.22f), 0.55f)
            : new Color(0.28f, 0.26f, 0.32f);

        Vector3 center = grid.transform.position;
        float halfW = grid.gridWorldSize.x * 0.5f;
        float halfH = grid.gridWorldSize.y * 0.5f;
        float step = grid.NodeDiameter;

        for (int x = -1; x <= grid.GridSizeX; x++)
        {
            SpawnFrameTile(decoRoot.transform, center + new Vector3((x + 0.5f) * step - halfW, -0.5f * step - halfH, 0f), step, frameTint);
            SpawnFrameTile(decoRoot.transform, center + new Vector3((x + 0.5f) * step - halfW, (grid.GridSizeY + 0.5f) * step - halfH, 0f), step, frameTint);
        }
        for (int y = 0; y < grid.GridSizeY; y++)
        {
            SpawnFrameTile(decoRoot.transform, center + new Vector3(-0.5f * step - halfW, (y + 0.5f) * step - halfH, 0f), step, frameTint);
            SpawnFrameTile(decoRoot.transform, center + new Vector3((grid.GridSizeX + 0.5f) * step - halfW, (y + 0.5f) * step - halfH, 0f), step, frameTint);
        }

        // 2. Halo cálido suave bajo cada tile de lava (solo visual)
        if (lavaGlowSprite != null && lavaList.Count > 0)
        {
            Color glowCol = lvlDef != null
                ? new Color(lvlDef.lavaColor.r, lvlDef.lavaColor.g, lvlDef.lavaColor.b, 0.22f)
                : new Color(1f, 0.4f, 0.05f, 0.22f);
            foreach (var lv in lavaList)
            {
                Node n = grid.GetNode(lv.x, lv.y);
                if (n == null) continue;
                GameObject g = new GameObject($"LavaGlow_{lv.x}_{lv.y}");
                g.transform.SetParent(decoRoot.transform, false);
                g.transform.position = n.worldPosition;
                g.transform.localScale = Vector3.one * step * 1.85f;
                var sr = g.AddComponent<SpriteRenderer>();
                sr.sprite = lavaGlowSprite;
                sr.sortingOrder = -1;
                sr.color = glowCol;
            }
        }

        // 3. Detalles determinísticos sobre baldosas vacías (piedritas, grietas, huesos)
        var rng = new System.Random(1337 + levelIndex * 7919);
        for (int x = 0; x < grid.GridSizeX; x++)
        {
            for (int y = 0; y < grid.GridSizeY; y++)
            {
                var pos = new Vector2Int(x, y);
                if (occupied.Contains(pos)) continue;

                int roll = rng.Next(100);
                Sprite chosen = null;
                Color tint = Color.white;
                if (roll < 10) { chosen = crackSprite;  tint = new Color(0.15f, 0.13f, 0.18f, 0.55f); }
                else if (roll < 20) { chosen = pebbleSprite; tint = new Color(0.75f, 0.72f, 0.68f, 0.65f); }
                else if (roll < 23) { chosen = boneSprite;   tint = new Color(0.92f, 0.88f, 0.78f, 0.80f); }
                if (chosen == null) continue;

                Node n = grid.GetNode(x, y);
                if (n == null) continue;
                GameObject prop = new GameObject($"Prop_{x}_{y}");
                prop.transform.SetParent(decoRoot.transform, false);
                prop.transform.position = n.worldPosition + new Vector3(
                    (float)(rng.NextDouble() - 0.5) * 0.25f,
                    (float)(rng.NextDouble() - 0.5) * 0.25f,
                    0f);
                prop.transform.localScale = Vector3.one * step * (chosen == boneSprite ? 0.68f : 0.82f);
                var sr = prop.AddComponent<SpriteRenderer>();
                sr.sprite = chosen;
                sr.sortingOrder = -1;
                sr.color = tint;
            }
        }

        // 4. Antorchas con luz cálida parpadeante sobre hasta 4 muros separados
        if (torchSprite != null && wallList.Count > 0)
        {
            var placedTorches = new List<Vector2Int>();
            int stride = Mathf.Max(1, wallList.Count / 4);
            for (int i = 0; i < wallList.Count && placedTorches.Count < 4; i += stride)
            {
                Vector2Int wp = wallList[i];
                bool tooClose = false;
                foreach (var prev in placedTorches)
                {
                    if (Vector2Int.Distance(prev, wp) < 3.2f) { tooClose = true; break; }
                }
                if (tooClose) continue;

                Node n = grid.GetNode(wp.x, wp.y);
                if (n == null) continue;
                placedTorches.Add(wp);

                GameObject torch = new GameObject($"WallTorch_{wp.x}_{wp.y}");
                torch.transform.SetParent(decoRoot.transform, false);
                torch.transform.position = n.worldPosition + new Vector3(0f, 0.14f, 0f);
                torch.transform.localScale = Vector3.one * step * 0.85f;
                var sr = torch.AddComponent<SpriteRenderer>();
                sr.sprite = torchSprite;
                sr.sortingOrder = 2;

                AddPointLight2D(torch, new Color(1.0f, 0.62f, 0.22f), 0.72f, 2.5f, 0.68f, 5.2f + placedTorches.Count * 0.4f, 0.16f);
            }
        }

        // 5. Braseros en las 4 esquinas del marco exterior
        if (brazierSprite != null)
        {
            Vector3[] corners =
            {
                center + new Vector3(-0.5f * step - halfW, -0.5f * step - halfH, 0f),
                center + new Vector3((grid.GridSizeX + 0.5f) * step - halfW, -0.5f * step - halfH, 0f),
                center + new Vector3(-0.5f * step - halfW, (grid.GridSizeY + 0.5f) * step - halfH, 0f),
                center + new Vector3((grid.GridSizeX + 0.5f) * step - halfW, (grid.GridSizeY + 0.5f) * step - halfH, 0f)
            };
            for (int i = 0; i < corners.Length; i++)
            {
                GameObject brazier = new GameObject($"CornerBrazier_{i}");
                brazier.transform.SetParent(decoRoot.transform, false);
                brazier.transform.position = corners[i] + new Vector3(0f, 0.08f, 0f);
                brazier.transform.localScale = Vector3.one * step * 0.95f;
                var sr = brazier.AddComponent<SpriteRenderer>();
                sr.sprite = brazierSprite;
                sr.sortingOrder = 2;
                AddPointLight2D(brazier, new Color(1.0f, 0.55f, 0.18f), 0.65f, 2.8f, 0.70f, 4.4f + i * 0.35f, 0.14f);
            }
        }

        // 6. Círculo/sello arcano bajo el cofre y bajo el inicio del mago
        if (chestCarpetSprite != null)
        {
            Node goalN = grid.GetNode(treasurePos.x, treasurePos.y);
            if (goalN != null)
            {
                GameObject gSeal = new GameObject("GoalSeal");
                gSeal.transform.SetParent(decoRoot.transform, false);
                gSeal.transform.position = goalN.worldPosition;
                gSeal.transform.localScale = Vector3.one * step * 1.15f;
                var sr = gSeal.AddComponent<SpriteRenderer>();
                sr.sprite = chestCarpetSprite;
                sr.sortingOrder = 0;
                sr.color = new Color(1.0f, 0.85f, 0.32f, 0.55f);
            }

            Node startN = grid.GetNode(heroStart.x, heroStart.y);
            if (startN != null)
            {
                GameObject sSeal = new GameObject("StartSeal");
                sSeal.transform.SetParent(decoRoot.transform, false);
                sSeal.transform.position = startN.worldPosition;
                sSeal.transform.localScale = Vector3.one * step * 1.08f;
                var sr = sSeal.AddComponent<SpriteRenderer>();
                sr.sprite = chestCarpetSprite;
                sr.sortingOrder = 0;
                sr.color = new Color(0.45f, 0.82f, 1.0f, 0.42f);
            }
        }

        // 7. Musgo sutil y calaveras en algunos muros aleatorios
        if (wallList.Count > 0)
        {
            for (int i = 0; i < wallList.Count; i++)
            {
                int r = rng.Next(100);
                if (r < 18 && mossSprite != null)
                {
                    Node wn = grid.GetNode(wallList[i].x, wallList[i].y);
                    if (wn == null) continue;
                    GameObject m = new GameObject($"WallMoss_{i}");
                    m.transform.SetParent(decoRoot.transform, false);
                    m.transform.position = wn.worldPosition;
                    m.transform.localScale = Vector3.one * step * 0.95f;
                    var sr = m.AddComponent<SpriteRenderer>();
                    sr.sprite = mossSprite;
                    sr.sortingOrder = 2;
                    sr.color = new Color(0.32f, 0.58f, 0.28f, 0.72f);
                }
                else if (r >= 94 && skullPropSprite != null)
                {
                    Node wn = grid.GetNode(wallList[i].x, wallList[i].y);
                    if (wn == null) continue;
                    GameObject sk = new GameObject($"WallSkull_{i}");
                    sk.transform.SetParent(decoRoot.transform, false);
                    sk.transform.position = wn.worldPosition + new Vector3(0f, -0.05f, 0f);
                    sk.transform.localScale = Vector3.one * step * 0.65f;
                    var sr = sk.AddComponent<SpriteRenderer>();
                    sr.sprite = skullPropSprite;
                    sr.sortingOrder = 2;
                    sr.color = new Color(0.95f, 0.92f, 0.82f, 0.88f);
                }
            }
        }
    }

    private void SpawnFrameTile(Transform parent, Vector3 pos, float size, Color tint)
    {
        if (wallSprite == null) return;
        GameObject obj = new GameObject("FrameWall");
        obj.transform.SetParent(parent, false);
        obj.transform.position = pos;
        obj.transform.localScale = Vector3.one * size;
        var sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = wallSprite;
        sr.sortingOrder = 0;
        sr.color = tint;
    }

    private Sprite MakePebbleSprite()
    {
        int s = 16;
        Texture2D tex = MakeBlankTex(s, s, FilterMode.Point);
        Color dark = HexColor("4A443D");
        Color mid  = HexColor("7B7368");
        Color hi   = HexColor("A69E92");
        tex.SetPixel(4, 4, dark); tex.SetPixel(5, 4, mid); tex.SetPixel(4, 5, hi); tex.SetPixel(5, 5, mid);
        tex.SetPixel(10, 9, dark); tex.SetPixel(11, 9, dark); tex.SetPixel(10, 10, mid); tex.SetPixel(11, 10, hi);
        tex.SetPixel(12, 9, mid); tex.SetPixel(7, 11, mid);
        tex.Apply();
        return MakeSprite(tex, new Vector2(0.5f, 0.5f), 16f);
    }

    private Sprite MakeCrackSprite()
    {
        int s = 16;
        Texture2D tex = MakeBlankTex(s, s, FilterMode.Point);
        Color c = Color.white;
        tex.SetPixel(3, 12, c); tex.SetPixel(4, 11, c); tex.SetPixel(5, 10, c);
        tex.SetPixel(6, 10, c); tex.SetPixel(7, 9, c);  tex.SetPixel(8, 8, c);
        tex.SetPixel(7, 8, c);  tex.SetPixel(6, 7, c);  tex.SetPixel(9, 7, c);
        tex.SetPixel(10, 6, c); tex.SetPixel(11, 5, c);
        tex.Apply();
        return MakeSprite(tex, new Vector2(0.5f, 0.5f), 16f);
    }

    private Sprite MakeBoneSprite()
    {
        int s = 16;
        Texture2D tex = MakeBlankTex(s, s, FilterMode.Point);
        Color bone = HexColor("E8DEC8");
        Color shade = HexColor("B5A992");
        for (int i = 4; i <= 11; i++)
        {
            tex.SetPixel(i, i, bone);
            tex.SetPixel(i, i - 1, shade);
        }
        tex.SetPixel(3, 4, bone); tex.SetPixel(4, 3, shade);
        tex.SetPixel(12, 11, bone); tex.SetPixel(11, 12, bone);
        tex.Apply();
        return MakeSprite(tex, new Vector2(0.5f, 0.5f), 16f);
    }

    private Sprite MakeTorchSprite()
    {
        int s = 16;
        Texture2D tex = MakeBlankTex(s, s, FilterMode.Point);
        Color wood = HexColor("6B4226");
        Color iron = HexColor("3E3E4A");
        Color flameOut = HexColor("FF5500");
        Color flameMid = HexColor("FFAA00");
        Color flameCore = HexColor("FFF5AA");
        for (int y = 2; y <= 7; y++) { tex.SetPixel(7, y, wood); tex.SetPixel(8, y, wood); }
        for (int x = 6; x <= 9; x++) tex.SetPixel(x, 8, iron);
        for (int x = 6; x <= 9; x++) tex.SetPixel(x, 9, flameOut);
        tex.SetPixel(5, 10, flameOut); tex.SetPixel(10, 10, flameOut);
        tex.SetPixel(6, 10, flameMid); tex.SetPixel(9, 10, flameMid);
        tex.SetPixel(7, 10, flameCore); tex.SetPixel(8, 10, flameCore);
        tex.SetPixel(6, 11, flameOut); tex.SetPixel(9, 11, flameOut);
        tex.SetPixel(7, 11, flameMid); tex.SetPixel(8, 11, flameCore);
        tex.SetPixel(7, 12, flameOut); tex.SetPixel(8, 12, flameMid);
        tex.SetPixel(7, 13, flameMid);
        tex.Apply();
        return MakeSprite(tex, new Vector2(0.5f, 0.5f), 16f);
    }

    private Sprite MakeLavaGlowSprite()
    {
        int s = 32;
        Texture2D tex = MakeBlankTex(s, s, FilterMode.Bilinear);
        Vector2 c = new Vector2((s - 1) * 0.5f, (s - 1) * 0.5f);
        for (int x = 0; x < s; x++)
        for (int y = 0; y < s; y++)
        {
            float d = Vector2.Distance(new Vector2(x, y), c) / (s * 0.5f);
            float a = Mathf.Clamp01(1f - d);
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
        }
        tex.Apply();
        return MakeSprite(tex, new Vector2(0.5f, 0.5f), 32f);
    }

    private Sprite MakeBrazierSprite()
    {
        int s = 16;
        Texture2D tex = MakeBlankTex(s, s, FilterMode.Point);
        Color ironDark = HexColor("262630");
        Color brass    = HexColor("A67C2E");
        Color flameOut = HexColor("FF4500");
        Color flameMid = HexColor("FF9900");
        Color flameHot = HexColor("FFF2A6");

        // Base de hierro y cuenco de bronce
        for (int x = 5; x <= 10; x++) tex.SetPixel(x, 2, ironDark);
        for (int x = 6; x <= 9; x++)  tex.SetPixel(x, 3, ironDark);
        for (int x = 4; x <= 11; x++) tex.SetPixel(x, 4, ironDark);
        for (int x = 3; x <= 12; x++) tex.SetPixel(x, 5, brass);
        for (int x = 4; x <= 11; x++) tex.SetPixel(x, 6, ironDark);

        // Llama ancha y cálida
        for (int x = 4; x <= 11; x++) tex.SetPixel(x, 7, flameOut);
        for (int x = 5; x <= 10; x++) tex.SetPixel(x, 8, flameMid);
        for (int x = 6; x <= 9; x++)  tex.SetPixel(x, 9, flameHot);
        tex.SetPixel(5, 9, flameOut); tex.SetPixel(10, 9, flameOut);
        tex.SetPixel(6, 10, flameMid); tex.SetPixel(7, 10, flameHot); tex.SetPixel(8, 10, flameHot); tex.SetPixel(9, 10, flameMid);
        tex.SetPixel(7, 11, flameOut); tex.SetPixel(8, 11, flameMid);
        tex.SetPixel(7, 12, flameMid);
        tex.Apply();
        return MakeSprite(tex, new Vector2(0.5f, 0.5f), 16f);
    }

    private Sprite MakeMossSprite()
    {
        int s = 16;
        Texture2D tex = MakeBlankTex(s, s, FilterMode.Point);
        Color w = Color.white;
        // Pequeñas enredaderas / musgo colgando desde arriba del muro
        tex.SetPixel(2, 14, w); tex.SetPixel(3, 14, w); tex.SetPixel(4, 14, w);
        tex.SetPixel(2, 13, w); tex.SetPixel(3, 13, w); tex.SetPixel(3, 12, w);
        tex.SetPixel(3, 11, w);
        tex.SetPixel(11, 14, w); tex.SetPixel(12, 14, w); tex.SetPixel(12, 13, w);
        tex.SetPixel(11, 13, w); tex.SetPixel(12, 12, w);
        tex.SetPixel(7, 14, w); tex.SetPixel(8, 14, w); tex.SetPixel(7, 13, w);
        tex.Apply();
        return MakeSprite(tex, new Vector2(0.5f, 0.5f), 16f);
    }

    private Sprite MakeSkullPropSprite()
    {
        int s = 16;
        Texture2D tex = MakeBlankTex(s, s, FilterMode.Point);
        Color bone = Color.white;
        Color shade = HexColor("B8B0A0");
        // Calavera compacta
        for (int x = 5; x <= 10; x++)
        for (int y = 6; y <= 11; y++)
            tex.SetPixel(x, y, y == 6 ? shade : bone);
        tex.SetPixel(6, 5, bone); tex.SetPixel(7, 5, shade); tex.SetPixel(8, 5, bone); tex.SetPixel(9, 5, shade);
        // Cuencas de ojos (transparentes)
        tex.SetPixel(6, 8, Color.clear); tex.SetPixel(7, 8, Color.clear);
        tex.SetPixel(9, 8, Color.clear); tex.SetPixel(10, 8, Color.clear);
        tex.SetPixel(8, 7, Color.clear);
        tex.Apply();
        return MakeSprite(tex, new Vector2(0.5f, 0.5f), 16f);
    }

    private Sprite MakeChestCarpetSprite()
    {
        int s = 24;
        Texture2D tex = MakeBlankTex(s, s, FilterMode.Point);
        Color w = Color.white;
        Vector2 c = new Vector2(11.5f, 11.5f);
        for (int x = 0; x < s; x++)
        for (int y = 0; y < s; y++)
        {
            float d = Vector2.Distance(new Vector2(x, y), c);
            if ((d >= 9.0f && d <= 10.6f) || (d >= 5.2f && d <= 6.2f))
                tex.SetPixel(x, y, w);
        }
        // 4 marcas cardinales
        tex.SetPixel(11, 1, w);  tex.SetPixel(12, 1, w);
        tex.SetPixel(11, 22, w); tex.SetPixel(12, 22, w);
        tex.SetPixel(1, 11, w);  tex.SetPixel(1, 12, w);
        tex.SetPixel(22, 11, w); tex.SetPixel(22, 12, w);
        tex.Apply();
        return MakeSprite(tex, new Vector2(0.5f, 0.5f), 24f);
    }

    // ── PISO PANTANO: adoquines con musgo verde 32x32 ────────────────
    private void TuneGlobalLight2D()
    {
        Light2D[] lights = FindObjectsByType<Light2D>(FindObjectsSortMode.None);
        foreach (var l in lights)
        {
            if (l.lightType == Light2D.LightType.Global)
            {
                l.intensity = 0.80f;
                l.color = new Color(0.86f, 0.84f, 0.96f, 1f);
                break;
            }
        }
    }

    // â”€â”€ SUELO: losas de piedra de mazmorra 32x32 pixel art â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private Sprite MakeFloorSprite()
    {
        int s = 32;
        Texture2D tex = MakeBlankTex(s, s, FilterMode.Point);
        Color baseStone  = HexColor("6E665C");
        Color stoneLight = HexColor("82796D");
        Color stoneDark  = HexColor("564F47");
        Color mortar     = HexColor("322D28");
        Color highlight  = HexColor("988F82");
        Color speck      = HexColor("4A443D");

        for (int x = 0; x < s; x++)
        for (int y = 0; y < s; y++)
        {
            int tileX = x % 16;
            int tileY = y % 16;
            bool isOddTile = ((x / 16) + (y / 16)) % 2 == 1;

            // Juntas de mortero
            if (tileX == 0 || tileY == 0)
            {
                tex.SetPixel(x, y, mortar);
                continue;
            }

            // Bisel superior/izquierdo (luz) e inferior/derecho (sombra)
            if (tileY == 15 || tileX == 1)
            {
                tex.SetPixel(x, y, highlight);
                continue;
            }
            if (tileY == 1 || tileX == 15)
            {
                tex.SetPixel(x, y, stoneDark);
                continue;
            }

            // VariaciÃ³n orgÃ¡nica determinÃ­stica por pÃ­xel
            int hash = (x * 73856093 ^ y * 19349663) & 255;
            Color c = isOddTile ? stoneLight : baseStone;
            if (hash < 24) c = speck;
            else if (hash < 52) c = stoneDark;
            else if (hash > 225) c = highlight;

            // PequeÃ±a grieta decorativa en una esquina de una de las losas
            if ((x == 21 && y >= 5 && y <= 8) || (x == 22 && y == 8) || (x == 23 && y == 9))
                c = mortar;

            tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return MakeSprite(tex, new Vector2(0.5f, 0.5f), 32f);
    }

    private Sprite MakeWallSprite()
    {
        int s = 32;
        Texture2D tex = MakeBlankTex(s, s, FilterMode.Point);
        Color topLight  = HexColor("B8B8C4");
        Color topBase   = HexColor("8C8C9A");
        Color topDark   = HexColor("6C6C78");
        Color faceBase  = HexColor("52525E");
        Color faceDark  = HexColor("3A3A44");
        Color mortar    = HexColor("202028");
        Color edgeHi    = HexColor("D2D2DE");

        for (int x = 0; x < s; x++)
        for (int y = 0; y < s; y++)
        {
            int hash = (x * 83492791 ^ y * 297121507) & 255;

            // Borde exterior oscuro para silueta clara
            if (x == 0 || x == s - 1 || y == 0 || y == s - 1)
            {
                tex.SetPixel(x, y, mortar);
                continue;
            }

            // Cara frontal (parte inferior del muro: profundidad top-down)
            if (y < 11)
            {
                bool vMortar = (y < 6 && x == 16) || (y >= 6 && (x == 8 || x == 24));
                if (y == 5 || vMortar) tex.SetPixel(x, y, mortar);
                else if (y == 10) tex.SetPixel(x, y, topDark);
                else if (y == 1 || y == 6) tex.SetPixel(x, y, faceDark);
                else tex.SetPixel(x, y, hash < 45 ? faceDark : faceBase);
            }
            // Tapa superior del muro
            else
            {
                bool hMortar = (y == 21);
                bool vMortar = (y < 21 && x == 16) || (y > 21 && (x == 8 || x == 24));
                if (hMortar || vMortar) tex.SetPixel(x, y, mortar);
                else if (y == s - 2 || y == 22 || y == 11) tex.SetPixel(x, y, edgeHi);
                else if (x == 1 || x == 17) tex.SetPixel(x, y, topLight);
                else if (x == s - 2 || y == 20) tex.SetPixel(x, y, topDark);
                else tex.SetPixel(x, y, hash < 35 ? topDark : (hash > 220 ? topLight : topBase));
            }
        }
        tex.Apply();
        return MakeSprite(tex, new Vector2(0.5f, 0.5f), 32f);
    }

    private Sprite MakeLavaSprite()
    {
        int s = 32;
        Texture2D tex = MakeBlankTex(s, s, FilterMode.Point);
        Color crust = HexColor("8F1D00");
        Color lava1 = HexColor("D93800");
        Color lava2 = HexColor("FF6600");
        Color lava3 = HexColor("FF9900");
        Color core  = HexColor("FFE066");

        for (int x = 0; x < s; x++)
        for (int y = 0; y < s; y++)
        {
            float nx = x / (float)s;
            float ny = y / (float)s;
            float v =
                0.45f * Mathf.Sin(nx * Mathf.PI * 4f + Mathf.Cos(ny * Mathf.PI * 2f) * 1.4f) +
                0.35f * Mathf.Cos(ny * Mathf.PI * 4f - Mathf.Sin(nx * Mathf.PI * 2f) * 1.2f) +
                0.20f * Mathf.Sin((nx + ny) * Mathf.PI * 6f);

            // Burbujas brillantes
            float d1 = Vector2.Distance(new Vector2(x, y), new Vector2(9f, 22f));
            float d2 = Vector2.Distance(new Vector2(x, y), new Vector2(23f, 10f));
            float d3 = Vector2.Distance(new Vector2(x, y), new Vector2(18f, 25f));
            if (d1 < 2.2f || d2 < 2.6f || d3 < 1.8f) v += 0.75f;

            Color c;
            if (v > 0.68f) c = core;
            else if (v > 0.35f) c = lava3;
            else if (v > 0.02f) c = lava2;
            else if (v > -0.35f) c = lava1;
            else c = crust;

            tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return MakeSprite(tex, new Vector2(0.5f, 0.5f), 32f);
    }

    private Sprite MakeRuneSprite()
    {
        int s = 32;
        Texture2D tex = MakeBlankTex(s, s, FilterMode.Point);
        Color darkViolet = HexColor("4A0080");
        Color outerGlow  = HexColor("9922FF");
        Color bright     = HexColor("E066FF");
        Color whiteCore  = HexColor("FFF0FF");
        Vector2 center = new Vector2(15.5f, 15.5f);

        for (int x = 0; x < s; x++)
        for (int y = 0; y < s; y++)
        {
            float dx = x - center.x;
            float dy = y - center.y;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float adx = Mathf.Abs(dx);
            float ady = Mathf.Abs(dy);

            Color c = Color.clear;

            // Anillo exterior y halo
            if (d >= 11.5f && d <= 13.8f) c = outerGlow;
            if (d >= 12.1f && d <= 13.1f) c = bright;
            else if (d >= 9.2f && d <= 11.5f) c = darkViolet;
            else if (d >= 7.8f && d < 9.2f) c = outerGlow;

            // Estrella arcana de 4 puntas + rombo diagonal
            float starCross = (adx < 1.3f && ady < 10.5f) || (ady < 1.3f && adx < 10.5f) ? 1f : 0f;
            float diamond = Mathf.Abs(adx + ady - 7.5f) < 1.0f ? 1f : 0f;
            if (starCross > 0f || diamond > 0f) c = bright;

            // NÃºcleo brillante
            if (d < 4.0f) c = bright;
            if (d < 2.2f) c = whiteCore;

            tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return MakeSprite(tex, new Vector2(0.5f, 0.5f), 32f);
    }

    private Sprite[] MakeChestSprites()
    {
        // Intentar cargar desde Resources primero
        Texture2D chestTex = Resources.Load<Texture2D>("utiliza/mystic_woods/sprites/objects/chest_01");
        if (chestTex == null)
        {
            var sp = Resources.Load<Sprite>("Tiles/magic_chest");
            if (sp != null) chestTex = sp.texture;
        }

        if (chestTex != null)
        {
            // Leer con RenderTexture (bypass read-write)
            RenderTexture rt = RenderTexture.GetTemporary(chestTex.width, chestTex.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(chestTex, rt);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D readable = new Texture2D(chestTex.width, chestTex.height, TextureFormat.ARGB32, false);
            readable.ReadPixels(new Rect(0, 0, chestTex.width, chestTex.height), 0, 0);
            readable.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            return SliceRowAndResize(readable, 0, 16, 16, 4, 16, 16, new Vector2(0.5f, 0.5f));
        }

        // Fallback: generar 4 frames procedimentales
        Sprite[] frames = new Sprite[4];
        for (int f = 0; f < 4; f++) frames[f] = MakeChestFrame(f);
        return frames;
    }

    private Sprite MakeChestFrame(int frame)
    {
        int s = 16;
        Texture2D tex = MakeBlankTex(s, s, FilterMode.Point);
        Color gold   = HexColor("FFD700");
        Color brown  = HexColor("8B4513");
        Color dark   = HexColor("5C2E00");
        Color bright = HexColor("FFF0A0");
        Color shine  = HexColor("FFFFFF");

        // Base del cofre
        for (int x = 1; x < 15; x++)
        for (int y = 1; y < 8; y++)
            tex.SetPixel(x, y, brown);

        // Borde exterior
        for (int x = 0; x < 16; x++) { tex.SetPixel(x, 0, dark); tex.SetPixel(x, 8, dark); }
        for (int y = 0; y < 9; y++)  { tex.SetPixel(0, y, dark); tex.SetPixel(15, y, dark); }

        // Cerradura dorada
        tex.SetPixel(7, 4, gold);
        tex.SetPixel(8, 4, gold);
        tex.SetPixel(7, 3, gold);
        tex.SetPixel(8, 3, gold);

        // Herrajes
        for (int x = 1; x < 15; x++) tex.SetPixel(x, 5, gold);
        tex.SetPixel(3, 2, gold); tex.SetPixel(3, 3, gold);
        tex.SetPixel(12, 2, gold); tex.SetPixel(12, 3, gold);

        // Tapa del cofre (se abre segÃºn frame)
        int lidHeight = 4 - frame; // frame 0 = cerrado, frame 3 = abierto
        for (int x = 1; x < 15; x++)
        for (int y = 8; y < 8 + Mathf.Max(1, lidHeight); y++)
            tex.SetPixel(x, y, dark);
        for (int x = 0; x < 16; x++) tex.SetPixel(x, 7 + Mathf.Max(1, lidHeight), gold);

        // Brillo al abrirse
        if (frame >= 2)
        {
            tex.SetPixel(6, 6, bright);
            tex.SetPixel(9, 6, bright);
            tex.SetPixel(7, 7, shine);
            tex.SetPixel(8, 7, shine);
        }
        if (frame == 3) // Totalmente abierto - destellos
        {
            for (int x = 3; x < 13; x++) for (int y = 2; y < 7; y++) tex.SetPixel(x, y, gold);
            tex.SetPixel(7, 4, shine); tex.SetPixel(8, 4, shine);
        }

        tex.Apply();
        return MakeSprite(tex, new Vector2(0.5f, 0.25f));
    }

    // â”€â”€ MAGO: sprite procedimentales (idle y walk) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private Sprite[] MakePlayerIdleFrames()
    {
        // Intentar cargar el spritesheet de Mystic Woods
        Texture2D playerTex = Resources.Load<Texture2D>("utiliza/mystic_woods/sprites/characters/player");
        if (playerTex == null)
        {
            Sprite sp = Resources.Load<Sprite>("utiliza/mystic_woods/sprites/characters/player");
            if (sp != null) playerTex = sp.texture;
        }

        if (playerTex != null)
        {
            // Leer via RenderTexture
            RenderTexture rt = RenderTexture.GetTemporary(playerTex.width, playerTex.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(playerTex, rt);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D readable = new Texture2D(playerTex.width, playerTex.height, TextureFormat.ARGB32, false);
            readable.ReadPixels(new Rect(0, 0, playerTex.width, playerTex.height), 0, 0);
            readable.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);

            // Mantener frames a 48x48 nativos para maxima definicion pixel art
            var frames = SliceRowAndResize(readable, 0, 48, 48, 6, 48, 48, new Vector2(0.5f, 0.15f));
            if (frames != null && frames.Length > 0) return frames;
        }

        // Fallback: 4 frames procedimentales del mago
        Sprite[] idle = new Sprite[4];
        for (int f = 0; f < 4; f++) idle[f] = MakeWizardSprite(false, f);
        return idle;
    }

    private Sprite[] MakePlayerWalkFrames()
    {
        Texture2D playerTex = Resources.Load<Texture2D>("utiliza/mystic_woods/sprites/characters/player");
        if (playerTex == null)
        {
            Sprite sp = Resources.Load<Sprite>("utiliza/mystic_woods/sprites/characters/player");
            if (sp != null) playerTex = sp.texture;
        }

        if (playerTex != null)
        {
            RenderTexture rt = RenderTexture.GetTemporary(playerTex.width, playerTex.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(playerTex, rt);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D readable = new Texture2D(playerTex.width, playerTex.height, TextureFormat.ARGB32, false);
            readable.ReadPixels(new Rect(0, 0, playerTex.width, playerTex.height), 0, 0);
            readable.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);

            // Fila 3 = walk down
            // Mantener frames a 48x48 nativos para maxima definicion pixel art
            var frames = SliceRowAndResize(readable, 3, 48, 48, 6, 48, 48, new Vector2(0.5f, 0.15f));
            if (frames != null && frames.Length > 0) return frames;
        }

        // Fallback procedural
        Sprite[] walk = new Sprite[4];
        for (int f = 0; f < 4; f++) walk[f] = MakeWizardSprite(true, f);
        return walk;
    }

    private Sprite MakeWizardSprite(bool walking, int frame)
    {
        int s = 16;
        Texture2D tex = MakeBlankTex(s, s, FilterMode.Point);

        Color robe    = HexColor("4444CC");
        Color robeDark= HexColor("222288");
        Color skin    = HexColor("FFCC99");
        Color hat     = HexColor("222266");
        Color star    = HexColor("FFFF44");
        Color beard   = HexColor("CCCCCC");
        Color staff   = HexColor("996633");
        Color magic   = HexColor("AA44FF");

        // Piernas / base (animadas al caminar)
        int legOffset = walking ? (frame % 2 == 0 ? 1 : -1) : 0;
        tex.SetPixel(6, 1, robe); tex.SetPixel(9, 1, robe);
        tex.SetPixel(6 + legOffset, 2, robe); tex.SetPixel(9 - legOffset, 2, robe);

        // Cuerpo / tÃºnica
        for (int x = 4; x < 12; x++) for (int y = 3; y < 9; y++) tex.SetPixel(x, y, robe);
        for (int x = 5; x < 11; x++) { tex.SetPixel(x, 3, robeDark); tex.SetPixel(x, 8, robeDark); }
        tex.SetPixel(4, 5, robeDark); tex.SetPixel(11, 5, robeDark);

        // Cara
        for (int x = 5; x < 11; x++) for (int y = 9; y < 12; y++) tex.SetPixel(x, y, skin);
        // Barba
        tex.SetPixel(5, 9, beard); tex.SetPixel(10, 9, beard);
        tex.SetPixel(5, 10, beard); tex.SetPixel(6, 10, beard);
        tex.SetPixel(9, 10, beard); tex.SetPixel(10, 10, beard);

        // Sombrero de mago
        for (int x = 4; x < 12; x++) tex.SetPixel(x, 12, hat);
        for (int x = 5; x < 11; x++) tex.SetPixel(x, 13, hat);
        for (int x = 6; x < 10; x++) tex.SetPixel(x, 14, hat);
        tex.SetPixel(7, 15, hat); tex.SetPixel(8, 15, hat);

        // Estrella en el sombrero
        tex.SetPixel(8, 13, star);

        // BÃ¡culo
        int staffX = 12;
        int staffBob = walking ? (frame % 2 == 0 ? 0 : 1) : 0;
        for (int y = 2; y < 13 - staffBob; y++) tex.SetPixel(staffX, y, staff);
        // Orbe mÃ¡gico
        tex.SetPixel(11, 12 - staffBob, magic);
        tex.SetPixel(12, 13 - staffBob, magic);
        tex.SetPixel(13, 12 - staffBob, magic);
        tex.SetPixel(12, 11 - staffBob, magic);

        tex.Apply();
        return MakeSprite(tex, new Vector2(0.5f, 0.15f));
    }

    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    //  INTERACCIÃ“N DEL JUGADOR (Muros dinÃ¡micos)
    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    public void SpawnPlayerWallAt(int x, int y)
    {
        if (wallSprite == null) EnsureSprites();
        Node node = grid.GetNode(x, y);
        if (node == null) return;
        
        // Evitar duplicados
        Transform existing = currentLevelContainer.transform.Find($"PlayerWall_{x}_{y}");
        if (existing != null) return;

        GameObject obj = new GameObject($"PlayerWall_{x}_{y}");
        obj.transform.position = node.worldPosition;
        obj.transform.SetParent(currentLevelContainer.transform);
        int obstacleLayer = LayerMask.NameToLayer("obstaculos");
        if (obstacleLayer >= 0) obj.layer = obstacleLayer;
        BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
        col.size = Vector2.one * (grid.NodeDiameter - 0.05f);
        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = wallSprite;
        sr.sortingOrder = 1;

        LevelDefinition lvlDef = null;
        if (gameController.levelDefinitions != null && gameController.levelDefinitions.Length > gameController.currentLevelIndex)
            lvlDef = gameController.levelDefinitions[gameController.currentLevelIndex];
        sr.color = lvlDef != null ? lvlDef.wallColor : Color.white;
        
        obj.transform.localScale = Vector3.one * grid.NodeDiameter;
    }

    public void RemovePlayerWallAt(int x, int y)
    {
        Transform w = currentLevelContainer.transform.Find($"PlayerWall_{x}_{y}");
        if (w != null) Destroy(w.gameObject);
    }

    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    //  LIMPIEZA Y UTILIDADES
    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private Texture2D MakeBlankTex(int w, int h, FilterMode fm)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.ARGB32, false);
        t.filterMode = fm;
        Color[] px = new Color[w * h];
        for (int i = 0; i < px.Length; i++) px[i] = Color.clear;
        t.SetPixels(px);
        return t;
    }

    private Sprite MakeSprite(Texture2D tex, Vector2 pivot, float pixelsPerUnit = 16f)
    {
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, pixelsPerUnit,
                             0, SpriteMeshType.FullRect);
    }

    private Color HexColor(string hex)
    {
        Color c;
        ColorUtility.TryParseHtmlString("#" + hex, out c);
        return c;
    }

    /// <summary>Corta una fila especÃ­fica de una textura ya legible y la escala a newWidth x newHeight.</summary>
    public static Sprite[] SliceRowAndResize(Texture2D readable, int rowFromTop, int fw, int fh, int count, int nw, int nh, Vector2 pivot)
    {
        if (readable == null) return null;
        int yStart = readable.height - (rowFromTop + 1) * fh;
        if (yStart < 0) yStart = 0;

        Sprite[] frames = new Sprite[count];
        for (int i = 0; i < count; i++)
        {
            int xStart = i * fw;
            if (xStart + fw > readable.width) break;

            Texture2D ft = new Texture2D(fw, fh, TextureFormat.ARGB32, false);
            Color[] cols = readable.GetPixels(xStart, yStart, fw, fh);
            ft.SetPixels(cols);
            ft.Apply();

            RenderTexture rt = RenderTexture.GetTemporary(nw, nh, 0, RenderTextureFormat.ARGB32);
            rt.filterMode = FilterMode.Point;
            Graphics.Blit(ft, rt);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D small = new Texture2D(nw, nh, TextureFormat.ARGB32, false);
            small.filterMode = FilterMode.Point;
            small.ReadPixels(new Rect(0, 0, nw, nh), 0, 0);
            small.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            Object.Destroy(ft);

            frames[i] = Sprite.Create(small, new Rect(0, 0, nw, nh), pivot, 48f);
        }
        return frames;
    }

    public static Sprite ResizeSpriteOnly(Sprite original, int nw, int nh)
    {
        if (original == null) return null;
        RenderTexture rt = RenderTexture.GetTemporary(nw, nh, 0, RenderTextureFormat.ARGB32);
        rt.filterMode = FilterMode.Point;
        Graphics.Blit(original.texture, rt);
        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;
        Texture2D small = new Texture2D(nw, nh, TextureFormat.ARGB32, false);
        small.filterMode = FilterMode.Point;
        small.ReadPixels(new Rect(0, 0, nw, nh), 0, 0);
        small.Apply();
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);
        Vector2 pv = original.pivot;
        pv.x /= original.rect.width; pv.y /= original.rect.height;
        return Sprite.Create(small, new Rect(0, 0, nw, nh), pv, 16f);
    }

    public static Sprite CleanAndResizeSprite(Sprite original, int nw, int nh)
        => ResizeSpriteOnly(original, nw, nh);

    public static Sprite[] CleanAndResizeSpritesheet(Sprite original, int frameCount, int nw, int nh)
    {
        if (original == null) return null;
        Texture2D src = original.texture;
        RenderTexture rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(src, rt);
        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;
        Texture2D readable = new Texture2D(src.width, src.height, TextureFormat.ARGB32, false);
        readable.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
        readable.Apply();
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);
        int fw = src.width / frameCount;
        return SliceRowAndResize(readable, 0, fw, src.height, frameCount, nw, nh, new Vector2(0.5f, 0.5f));
    }

    public static Sprite SliceTileAndResize(Texture2D tex, int col, int rowFromTop, int tw, int th, int nw, int nh)
    {
        if (tex == null) return null;
        RenderTexture rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(tex, rt);
        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;
        Texture2D readable = new Texture2D(tex.width, tex.height, TextureFormat.ARGB32, false);
        readable.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
        readable.Apply();
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);

        int yStart = tex.height - (rowFromTop + 1) * th;
        int xStart = col * tw;
        if (yStart < 0 || xStart + tw > readable.width || yStart + th > readable.height) return null;

        Texture2D tile = new Texture2D(tw, th, TextureFormat.ARGB32, false);
        tile.SetPixels(readable.GetPixels(xStart, yStart, tw, th));
        tile.Apply();

        RenderTexture rt2 = RenderTexture.GetTemporary(nw, nh, 0, RenderTextureFormat.ARGB32);
        rt2.filterMode = FilterMode.Point;
        Graphics.Blit(tile, rt2);
        RenderTexture.active = rt2;
        Texture2D small = new Texture2D(nw, nh, TextureFormat.ARGB32, false);
        small.filterMode = FilterMode.Point;
        small.ReadPixels(new Rect(0, 0, nw, nh), 0, 0);
        small.Apply();
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt2);
        Object.Destroy(tile);
        Object.Destroy(readable);

        return Sprite.Create(small, new Rect(0, 0, nw, nh), new Vector2(0.5f, 0.5f), 16f);
    }

    private void DeactivateLegacySceneObjects()
    {
        DestroyAllLegacySceneObjects();
    }

    /// <summary>
    /// Destruye en el acto todos los GameObjects del editor que no pertenecen
    /// al sistema del juego. Se ejecuta en Awake() y tambiÃ©n al construir nivel.
    /// </summary>
    private void DestroyAllLegacySceneObjects()
    {
        // Nombres/tags de objetos del SISTEMA que NUNCA deben tocarse
        string[] safeNames = new string[]
        {
            "MainMenu", "Camera", "Light", "Directional",
            "GridManager", "Grid", "JuiceManager", "SoundManager",
            "GameController", "EventSystem", "Canvas", "ProceduralLevel",
            "PathRequestManager", "ShaderController", "QLearning",
            "GridVisualizer", "DungeonLevelBuilder"
        };

        GameObject[] all = FindObjectsByType<GameObject>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (GameObject obj in all)
        {
            if (obj == null) continue;

            // Nunca tocar objetos raÃ­z del sistema
            bool isSafe = false;
            foreach (string s in safeNames)
                if (obj.name.Contains(s)) { isSafe = true; break; }
            if (isSafe) continue;

            // Nunca tocar el propio DungeonLevelBuilder ni sus hijos
            if (obj.transform.IsChildOf(transform)) continue;

            // Nunca tocar el mago ni el cofre
            if (gameController != null)
            {
                if (gameController.unit   != null && obj.transform.IsChildOf(gameController.unit.transform))   continue;
                if (gameController.target != null && obj.transform.IsChildOf(gameController.target.transform)) continue;
                if (gameController.unit   != null && obj == gameController.unit.gameObject)   continue;
                if (gameController.target != null && obj == gameController.target.gameObject) continue;
            }

            // Solo destruir objetos RAÃZ (sin padre) que tengan renderer visual
            // Esto evita destruir GameObjects lÃ³gicos (scripts puros)
            if (obj.transform.parent != null) continue;

            bool hasRenderer = obj.GetComponentInChildren<SpriteRenderer>() != null
                            || obj.GetComponentInChildren<MeshRenderer>()   != null
                            || obj.GetComponentInChildren<LineRenderer>()    != null;

            if (!hasRenderer) continue;

            // Si llegÃ³ hasta aquÃ­: es un objeto visual legacy â†’ destruir
            Destroy(obj);
        }
    }
}
