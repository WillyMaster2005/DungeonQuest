using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;

public class GridVisualizer : MonoBehaviour
{
    private struct CellView
    {
        public GameObject container;
        public SpriteRenderer backgroundSR;
        public SpriteRenderer arrowSR;
    }

    private Grid2D grid;
    private QLearningAgent qlAgent;
    private CellView[,] cellViews;

    private Sprite arrowSprite;
    private Sprite tileSprite;
    private Sprite hoverSprite;
    private LineRenderer lineRenderer;
    private LineRenderer hintLineRenderer;
    private Material lineMat;
    private Material hintLineMat;
    private Texture2D lineDashTex;
    private readonly List<SpriteRenderer> hoverRenderers = new List<SpriteRenderer>();
    private Transform hoverRoot;

    private static List<Vector3> _hintPoints = null;
    private static float _hintTimer = 0f;
    private static float _hintDuration = 2.6f;

    /// <summary>Muestra una pista arcana temporal (los primeros pasos de la ruta óptima).</summary>
    public static void ShowHintPath(List<Vector3> worldPoints, float duration = 2.6f)
    {
        _hintPoints = worldPoints != null ? new List<Vector3>(worldPoints) : null;
        _hintDuration = Mathf.Max(0.5f, duration);
        _hintTimer = _hintDuration;
    }

    public static void ClearHintPath()
    {
        _hintPoints = null;
        _hintTimer = 0f;
    }

    [Header("Configuración Visual")]
    [SerializeField] private bool showPolicyArrows = false;

    /// <summary>Controla si se muestran las flechas de la política óptima Q en cada celda.</summary>
    public static bool policyArrowsActive = false;

    /// <summary>Controla si se muestra el LineRenderer del path preview (Visión Arcana).</summary>
    public static bool arcaneVisionActive = false;
    /// <summary>Indica si Visión Arcana cambió desde el frame anterior (para activar el pulso al toggle).</summary>
    private static bool _arcaneVisionJustToggled = false;
    /// <summary>Contador de pulso visual al activar/desactivar.</summary>
    private float _arcanePulseTimer = 0f;

    private static readonly float[] actionRotations = new float[]
    {
        225f, 180f, 135f,
        270f,        90f,
        315f,   0f,  45f
    };

    /// <summary>Alterna el estado de Visión Arcana (path preview).</summary>
    public static void ToggleArcaneVision()
    {
        arcaneVisionActive = !arcaneVisionActive;
        _arcaneVisionJustToggled = true;
        Debug.Log($"[GridVisualizer] Visión Arcana {(arcaneVisionActive ? "ACTIVADA" : "DESACTIVADA")}");
    }

    /// <summary>Alterna el estado de las flechas de política Q-Learning.</summary>
    public static void TogglePolicyArrows()
    {
        policyArrowsActive = !policyArrowsActive;
        Debug.Log($"[GridVisualizer] Flechas de Política Q {(policyArrowsActive ? "ACTIVADAS" : "DESACTIVADAS")}");
    }

    private void Start()
    {
        grid = FindFirstObjectByType<Grid2D>();
        qlAgent = FindFirstObjectByType<QLearningAgent>();
        policyArrowsActive = showPolicyArrows;

        CreateProceduralSprites();
        InitializeVisuals();
        InitializeHoverPreview();
        InitializeLineRenderer();
    }

    private void InitializeLineRenderer()
    {
        lineRenderer = gameObject.AddComponent<LineRenderer>();
        lineRenderer.startWidth = 0.24f;
        lineRenderer.endWidth = 0.24f;
        lineRenderer.useWorldSpace = true;
        lineRenderer.textureMode = LineTextureMode.Tile;

        // Textura de energía punteada para que la ruta "fluya" hacia el cofre
        lineDashTex = new Texture2D(32, 8, TextureFormat.ARGB32, false);
        lineDashTex.filterMode = FilterMode.Point;
        lineDashTex.wrapMode = TextureWrapMode.Repeat;
        for (int x = 0; x < 32; x++)
        {
            float fade = x < 20 ? 1f : Mathf.Clamp01(1f - (x - 20) / 6f);
            bool on = x < 24;
            for (int y = 0; y < 8; y++)
            {
                float distCenter = Mathf.Abs(y - 3.5f) / 3.5f;
                float core = Mathf.Clamp01(1f - distCenter * distCenter);
                float alpha = on ? core * fade : 0f;
                lineDashTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        lineDashTex.Apply();

        lineMat = new Material(Shader.Find("Sprites/Default"));
        lineMat.mainTexture = lineDashTex;
        lineRenderer.material = lineMat;
        lineRenderer.startColor = new Color(1f, 0.92f, 0.15f, 0.95f); // Amarillo brillante
        lineRenderer.endColor = new Color(0.0f, 0.95f, 1f, 0.70f);    // Cian energético
        lineRenderer.sortingOrder = 3; // Debajo del mago (10) y cofre (5)

        // LineRenderer independiente para Pista Arcana [H]
        var hintGo = new GameObject("HintLine");
        hintGo.transform.SetParent(transform, false);
        hintLineRenderer = hintGo.AddComponent<LineRenderer>();
        hintLineRenderer.startWidth = 0.28f;
        hintLineRenderer.endWidth = 0.20f;
        hintLineRenderer.useWorldSpace = true;
        hintLineRenderer.textureMode = LineTextureMode.Tile;
        hintLineMat = new Material(Shader.Find("Sprites/Default"));
        hintLineMat.mainTexture = lineDashTex;
        hintLineRenderer.material = hintLineMat;
        hintLineRenderer.sortingOrder = 4;
        hintLineRenderer.positionCount = 0;
    }

    private void OnDestroy()
    {
        if (lineMat != null) Destroy(lineMat);
        if (hintLineMat != null) Destroy(hintLineMat);
        if (lineDashTex != null) Destroy(lineDashTex);
    }

    private void CreateProceduralSprites()
    {
        // Crear sprite de flecha procedimental
        Texture2D arrowTex = new Texture2D(32, 32);
        arrowTex.filterMode = FilterMode.Point;
        for (int x = 0; x < 32; x++)
        {
            for (int y = 0; y < 32; y++)
            {
                // Flecha apuntando hacia el Norte (Up)
                bool isArrowBody = (x >= 14 && x <= 17 && y >= 6 && y <= 22);
                bool isArrowHead = (y >= 18 && y <= 25 && Mathf.Abs(x - 15) <= (y - 18));
                if (isArrowBody || isArrowHead)
                {
                    arrowTex.SetPixel(x, y, Color.white);
                }
                else
                {
                    arrowTex.SetPixel(x, y, Color.clear);
                }
            }
        }
        arrowTex.Apply();
        arrowSprite = Sprite.Create(arrowTex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32);

        // Crear sprite plano para fondo de baldosa
        Texture2D tileTex = new Texture2D(16, 16);
        tileTex.filterMode = FilterMode.Point;
        for (int x = 0; x < 16; x++)
        {
            for (int y = 0; y < 16; y++)
            {
                // Borde sutil
                if (x == 0 || x == 15 || y == 0 || y == 15)
                    tileTex.SetPixel(x, y, new Color(1f, 1f, 1f, 0.15f));
                else
                    tileTex.SetPixel(x, y, Color.white);
            }
        }
        tileTex.Apply();
        tileSprite = Sprite.Create(tileTex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16);

        // Crear sprite nítido para hover preview (borde brillante + relleno translúcido)
        Texture2D hoverTex = new Texture2D(16, 16, TextureFormat.ARGB32, false);
        hoverTex.filterMode = FilterMode.Point;
        for (int x = 0; x < 16; x++)
        for (int y = 0; y < 16; y++)
        {
            bool border = x == 0 || x == 15 || y == 0 || y == 15;
            bool inner  = x == 1 || x == 14 || y == 1 || y == 14;
            if (border) hoverTex.SetPixel(x, y, new Color(1f, 1f, 1f, 0.95f));
            else if (inner) hoverTex.SetPixel(x, y, new Color(1f, 1f, 1f, 0.45f));
            else hoverTex.SetPixel(x, y, new Color(1f, 1f, 1f, 0.24f));
        }
        hoverTex.Apply();
        hoverSprite = Sprite.Create(hoverTex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16);
    }

    private void InitializeHoverPreview()
    {
        hoverRoot = new GameObject("HoverPreviewRoot").transform;
        hoverRoot.SetParent(transform, false);
    }

    private SpriteRenderer GetHoverRenderer(int index)
    {
        while (hoverRenderers.Count <= index)
        {
            var go = new GameObject($"HoverCell_{hoverRenderers.Count}");
            go.transform.SetParent(hoverRoot, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = hoverSprite;
            sr.sortingOrder = 6; // Encima del tablero/ruta, debajo del mago (10)
            go.transform.localScale = Vector3.one * (grid != null ? grid.NodeDiameter * 0.98f : 0.98f);
            go.SetActive(false);
            hoverRenderers.Add(sr);
        }
        return hoverRenderers[index];
    }

    private void HideAllHover()
    {
        for (int i = 0; i < hoverRenderers.Count; i++)
        {
            if (hoverRenderers[i] != null && hoverRenderers[i].gameObject.activeSelf)
                hoverRenderers[i].gameObject.SetActive(false);
        }
    }

    private void UpdateHoverPreview()
    {
        if (grid == null || GameController.Instance == null || Mouse.current == null || Camera.main == null || hoverSprite == null)
        {
            HideAllHover();
            return;
        }
        if (MainMenuController.IsMenuOpen || TutorialLoreOverlay.IsOpen || ScoresOverlay.IsOpen)
        {
            HideAllHover();
            return;
        }

        Vector2 mousePos = Mouse.current.position.ReadValue();
        float guiMouseX = mousePos.x;
        float guiMouseY = Screen.height - mousePos.y;
        if (DungeonUIToolkitRoot.IsScreenPointOverUI(mousePos))
        {
            HideAllHover();
            return;
        }
        if (guiMouseX >= 10 && guiMouseX <= 268 && guiMouseY >= 10 && guiMouseY <= Screen.height - 10)
        {
            HideAllHover();
            return;
        }

        Vector3 worldPos = Camera.main.ScreenToWorldPoint(new Vector3(mousePos.x, mousePos.y, 0f));
        worldPos.z = 0f;

        // Ignorar si el cursor está fuera del área de la grilla
        float halfW = grid.gridWorldSize.x * 0.5f;
        float halfH = grid.gridWorldSize.y * 0.5f;
        if (worldPos.x < grid.transform.position.x - halfW || worldPos.x > grid.transform.position.x + halfW ||
            worldPos.y < grid.transform.position.y - halfH || worldPos.y > grid.transform.position.y + halfH)
        {
            HideAllHover();
            return;
        }

        Node centerNode = grid.NodeFromWorldPoint(worldPos);
        if (centerNode == null)
        {
            HideAllHover();
            return;
        }

        GameController gc = GameController.Instance;
        Color baseCol;
        switch (gc.activeTool)
        {
            case GameController.PlayerTool.GreenPaint: baseCol = new Color(0.18f, 0.84f, 0.45f, 1f); break;
            case GameController.PlayerTool.RedPaint:   baseCol = new Color(1.00f, 0.30f, 0.36f, 1f); break;
            case GameController.PlayerTool.Obstacle:   baseCol = new Color(0.22f, 0.74f, 0.97f, 1f); break;
            case GameController.PlayerTool.MoveTarget: baseCol = new Color(0.98f, 0.80f, 0.15f, 1f); break;
            default:                                   baseCol = new Color(0.88f, 0.91f, 0.96f, 1f); break;
        }

        float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 6f);
        int used = 0;

        bool isAreaSpell = (gc.activeTool == GameController.PlayerTool.GreenPaint ||
                            gc.activeTool == GameController.PlayerTool.RedPaint);

        if (isAreaSpell && centerNode.walkable)
        {
            int r = Mathf.Max(0, gc.spellRadius);
            for (int dx = -r; dx <= r; dx++)
            for (int dy = -r; dy <= r; dy++)
            {
                Node n = grid.GetNode(centerNode.gridX + dx, centerNode.gridY + dy);
                if (n == null || !n.walkable) continue;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                if (dist > r) continue;
                float weight = r > 0 ? Mathf.Pow(1f - (dist / r), gc.spellFalloff) : 1f;
                if (weight < 0.01f && dist > 0.01f) continue;

                float alpha = Mathf.Clamp(Mathf.Lerp(0.32f, 0.92f, weight) * pulse, 0.15f, 1f);
                var sr = GetHoverRenderer(used++);
                sr.transform.position = n.worldPosition;
                sr.transform.localScale = Vector3.one * grid.NodeDiameter * (dist < 0.01f ? 1.0f : 0.94f);
                sr.color = new Color(baseCol.r, baseCol.g, baseCol.b, alpha);
                sr.gameObject.SetActive(true);
            }
        }
        else
        {
            bool invalid = false;
            if (gc.activeTool == GameController.PlayerTool.MoveTarget && !centerNode.walkable) invalid = true;
            if ((gc.activeTool == GameController.PlayerTool.GreenPaint || gc.activeTool == GameController.PlayerTool.RedPaint) && !centerNode.walkable) invalid = true;
            if (gc.activeTool == GameController.PlayerTool.Obstacle && gc.unit != null && gc.target != null)
            {
                Node uNode = grid.NodeFromWorldPoint(gc.unit.transform.position);
                Node tNode = grid.NodeFromWorldPoint(gc.target.position);
                if (centerNode == uNode || centerNode == tNode) invalid = true;
            }

            Color col = invalid ? new Color(1f, 0.2f, 0.2f, 0.55f * pulse) : new Color(baseCol.r, baseCol.g, baseCol.b, 0.85f * pulse);
            var sr = GetHoverRenderer(used++);
            sr.transform.position = centerNode.worldPosition;
            sr.transform.localScale = Vector3.one * grid.NodeDiameter * 0.98f;
            sr.color = col;
            sr.gameObject.SetActive(true);
        }

        for (int i = used; i < hoverRenderers.Count; i++)
        {
            if (hoverRenderers[i] != null && hoverRenderers[i].gameObject.activeSelf)
                hoverRenderers[i].gameObject.SetActive(false);
        }
    }

    private void InitializeVisuals()
    {
        if (grid == null) return;

        cellViews = new CellView[grid.GridSizeX, grid.GridSizeY];

        GameObject parent = new GameObject("GridVisualizerParent");
        parent.transform.SetParent(transform);

        for (int x = 0; x < grid.GridSizeX; x++)
        {
            for (int y = 0; y < grid.GridSizeY; y++)
            {
                Node node = grid.GetNode(x, y);
                if (node == null) continue;

                GameObject cellObj = new GameObject($"Cell_{x}_{y}");
                cellObj.transform.position = node.worldPosition;
                cellObj.transform.SetParent(parent.transform);

                // Configurar SpriteRenderer de fondo
                GameObject bgObj = new GameObject("Background");
                bgObj.transform.SetParent(cellObj.transform);
                bgObj.transform.localPosition = Vector3.zero;
                SpriteRenderer bgSR = bgObj.AddComponent<SpriteRenderer>();
                bgSR.sprite = tileSprite;
                bgSR.sortingOrder = -1; // Detrás del jugador, pero delante del piso base
                // Escalar para ajustar al diámetro del nodo
                float scaleFactor = grid.NodeDiameter;
                bgObj.transform.localScale = new Vector3(scaleFactor, scaleFactor, 1f);

                // Configurar SpriteRenderer de la flecha
                GameObject arrowObj = new GameObject("Arrow");
                arrowObj.transform.SetParent(cellObj.transform);
                arrowObj.transform.localPosition = Vector3.zero;
                SpriteRenderer arrowSR = arrowObj.AddComponent<SpriteRenderer>();
                arrowSR.sprite = arrowSprite;
                arrowSR.sortingOrder = 0;
                arrowObj.transform.localScale = new Vector3(scaleFactor * 0.6f, scaleFactor * 0.6f, 1f);

                cellViews[x, y] = new CellView
                {
                    container = cellObj,
                    backgroundSR = bgSR,
                    arrowSR = arrowSR
                };
            }
        }
    }

    private void Update()
    {
        if (grid == null || cellViews == null || qlAgent == null) return;

        for (int x = 0; x < grid.GridSizeX; x++)
        {
            for (int y = 0; y < grid.GridSizeY; y++)
            {
                Node node = grid.GetNode(x, y);
                if (node == null) continue;

                CellView view = cellViews[x, y];

                // 1. Actualizar el color de fondo basado en el estado caminable y los incentivos del jugador
                if (node.isLaser)
                {
                    float pulse = 0.5f + Mathf.PingPong(Time.time * 2.5f, 0.5f);
                    view.backgroundSR.color = new Color(1f, 0.3f, 0f, pulse * 0.75f); // Fuego brillante parpadeante
                    view.arrowSR.gameObject.SetActive(false);
                    continue;
                }

                if (node.isPressurePlate)
                {
                    view.backgroundSR.color = new Color(0.6f, 0f, 0.9f, 0.7f); // Runa morada
                }
                else if (!node.walkable)
                {
                    view.backgroundSR.color = new Color(0.3f, 0.1f, 0.1f, 0.8f); // Oscuro bloqueado
                    view.arrowSR.gameObject.SetActive(false);
                    continue;
                }

                if (!node.isPressurePlate)
                {
                    if (node.playerRewardIncentive > 0)
                    {
                        // Pintura verde de recompensa (transparencia media)
                        view.backgroundSR.color = new Color(0f, 0.8f, 0.2f, 0.35f);
                    }
                    else if (node.playerRewardIncentive < 0)
                    {
                        // Pintura roja de castigo
                        view.backgroundSR.color = new Color(0.9f, 0.1f, 0.1f, 0.35f);
                    }
                    else
                    {
                        // Baldosa estándar neutral
                        view.backgroundSR.color = new Color(1f, 1f, 1f, 0.05f);
                    }
                }

                // 2. Actualizar flechas de dirección de la Q-Table
                if (policyArrowsActive && qlAgent.IsInitialized)
                {
                    int bestAction = qlAgent.GetBestAction(node);
                    float maxQ = qlAgent.GetMaxQValue(node.gridX, node.gridY);

                    // Si el valor Q es extremadamente bajo (no entrenado o muro cercano), ocultamos o atenuamos la flecha
                    if (maxQ < -90)
                    {
                        view.arrowSR.color = new Color(1f, 1f, 1f, 0.05f);
                    }
                    else
                    {
                        // Rotar la flecha según la acción óptima
                        view.arrowSR.transform.localRotation = Quaternion.Euler(0, 0, actionRotations[bestAction]);
                        // Intensidad del color basada en la magnitud de Q
                        float intensity = Mathf.Clamp01((maxQ + 10) / (qlAgent.GoalReward + 10));
                        view.arrowSR.color = Color.Lerp(new Color(1f, 1f, 1f, 0.2f), new Color(1f, 0.9f, 0.2f, 0.8f), intensity);
                    }

                    if (node.isPressurePlate)
                    {
                        view.arrowSR.gameObject.SetActive(node.walkable);
                    }
                    else
                    {
                        view.arrowSR.gameObject.SetActive(true);
                    }
                }
                else
                {
                    view.arrowSR.gameObject.SetActive(false);
                }
            }
        }

        UpdatePathPreview();
        UpdateHintPreview();
        UpdateHoverPreview();
    }

    private void UpdateHintPreview()
    {
        if (hintLineRenderer == null) return;
        if (_hintTimer <= 0f || _hintPoints == null || _hintPoints.Count < 2)
        {
            if (hintLineRenderer.positionCount != 0) hintLineRenderer.positionCount = 0;
            return;
        }

        _hintTimer -= Time.deltaTime;
        float fade = Mathf.Clamp01(_hintTimer / 0.8f);
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 9f);
        float a = fade * pulse;

        hintLineRenderer.startColor = new Color(0.86f, 0.50f, 1f, 0.95f * a);
        hintLineRenderer.endColor = new Color(0.98f, 0.85f, 0.30f, 0.80f * a);
        hintLineRenderer.positionCount = _hintPoints.Count;
        hintLineRenderer.SetPositions(_hintPoints.ToArray());

        if (hintLineMat != null)
        {
            Vector2 offset = hintLineMat.mainTextureOffset;
            offset.x -= Time.deltaTime * 3.0f;
            hintLineMat.mainTextureOffset = offset;
        }
    }

    private void UpdatePathPreview()
    {
        if (lineRenderer == null || qlAgent == null || grid == null || GameController.Instance == null) return;
        
        // Si Visión Arcana está desactivada, ocultar el LineRenderer
        if (!arcaneVisionActive)
        {
            lineRenderer.positionCount = 0;
            return;
        }

        Unit unit = GameController.Instance.unit;
        Transform target = GameController.Instance.target;
        if (unit == null || target == null)
        {
            lineRenderer.positionCount = 0;
            return;
        }

        // Efecto de pulso al activar/desactivar
        if (_arcaneVisionJustToggled)
        {
            _arcanePulseTimer = 0.5f;
            _arcaneVisionJustToggled = false;
        }
        if (_arcanePulseTimer > 0f)
        {
            _arcanePulseTimer -= Time.deltaTime;
            float pulseAlpha = 0.5f + Mathf.PingPong(_arcanePulseTimer * 8f, 0.5f);
            lineRenderer.startColor = new Color(0.8f, 0.5f, 1.0f, pulseAlpha);
            lineRenderer.endColor = new Color(0.3f, 0.0f, 0.8f, pulseAlpha * 0.6f);
        }
        else
        {
            // Colores normales
            lineRenderer.startColor = new Color(1f, 0.9f, 0.0f, 0.95f);
            lineRenderer.endColor = new Color(0.0f, 0.9f, 1f, 0.4f);
        }

        List<Vector3> pathPoints = new List<Vector3>();
        pathPoints.Add(unit.transform.position);

        Node currentNode = grid.NodeFromWorldPoint(unit.transform.position);
        Node targetNode = grid.NodeFromWorldPoint(target.position);

        int maxPathSteps = 100;
        int step = 0;
        HashSet<Node> visited = new HashSet<Node>();
        visited.Add(currentNode);
        Node prevNode = null;

        while (currentNode != null && currentNode != targetNode && step < maxPathSteps)
        {
            // Usar exactamente la misma función de toma de decisiones que el robot
            int action = qlAgent.GetNextBestAction(currentNode, prevNode, visited);
            Node nextNode = null;

            if (action != -1)
            {
                nextNode = qlAgent.GetNeighborInDirection(currentNode, action);
            }

            if (nextNode != null)
            {
                pathPoints.Add(nextNode.worldPosition);
                visited.Add(nextNode);
                prevNode = currentNode;
                currentNode = nextNode;
            }
            else
            {
                break;
            }
            step++;
        }

        lineRenderer.positionCount = pathPoints.Count;
        lineRenderer.SetPositions(pathPoints.ToArray());

        // Animar el flujo de energía hacia el cofre
        if (lineMat != null)
        {
            Vector2 offset = lineMat.mainTextureOffset;
            offset.x -= Time.deltaTime * 2.2f;
            lineMat.mainTextureOffset = offset;
        }
    }
}
