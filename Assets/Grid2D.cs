using UnityEngine;
using System.Collections.Generic;

/// <summary>Grilla 2D que divide el mundo en nodos cuadrados para pathfinding. Detecta obstáculos y terrenos con penalización mediante Physics2D.</summary>
public class Grid2D : MonoBehaviour
{
    /// <summary>Máscara de layers que se consideran obstáculos (bloquean el paso).</summary>
    public LayerMask obstacleMask;

    /// <summary>Tamaño total de la grilla en unidades del mundo.</summary>
    public Vector2 gridWorldSize;

    /// <summary>Radio de cada nodo; el diámetro (nodeRadius*2) determina el tamaño de cada celda.</summary>
    public float nodeRadius;

    /// <summary>Máscara de layers que se consideran terreno lento (aplican penalización de movimiento).</summary>
    public LayerMask terrainMask;

    /// <summary>Máscara de layers que se consideran lava (obstáculo definitivo y mortal).</summary>
    public LayerMask lavaMask;

    /// <summary>Penalización de movimiento que se aplica a los nodos que caen dentro de terrainMask.</summary>
    public int terrainPenalty = 10;

    /// <summary>Si está activo, dibuja la grilla en la vista Scene con Gizmos (blanco=caminable, rojo=obstáculo, naranja=lava).</summary>
    public bool displayGridGizmos;

    Node[,] grid;
    float nodeDiameter;
    int gridSizeX, gridSizeY;

    /// <summary>Número total de nodos en la grilla (gridSizeX * gridSizeY).</summary>
    public int MaxSize => gridSizeX * gridSizeY;

    /// <summary>Cantidad de columnas de la grilla.</summary>
    public int GridSizeX => gridSizeX;

    /// <summary>Cantidad de filas de la grilla.</summary>
    public int GridSizeY => gridSizeY;

    /// <summary>Diámetro de cada nodo (nodeRadius * 2).</summary>
    public float NodeDiameter => nodeDiameter;

    void Awake()
    {
        // Forzar grilla a 12x12 con celdas de 1x1 para vista cenital pixel art
        gridWorldSize = new Vector2(12f, 12f);
        nodeRadius = 0.5f;

        nodeDiameter = nodeRadius * 2;
        gridSizeX = Mathf.RoundToInt(gridWorldSize.x / nodeDiameter);
        gridSizeY = Mathf.RoundToInt(gridWorldSize.y / nodeDiameter);

        // Auto-configurar máscaras basadas en los nombres de capa del proyecto
        AutoConfigureMasks();

        // Crear grilla inicial (vacía, sin objetos físicos aún)
        RebuildGrid();
    }

    /// <summary>
    /// Configura automáticamente obstacleMask, lavaMask y terrainMask buscando
    /// las capas por nombre. Esto asegura que la detección por física funcione
    /// sin necesidad de configuración manual en el Inspector.
    /// </summary>
    private void AutoConfigureMasks()
    {
        int obstacleLayer = LayerMask.NameToLayer("obstaculos");
        if (obstacleLayer >= 0)
            obstacleMask |= 1 << obstacleLayer;

        int lavaLayer = LayerMask.NameToLayer("Lava");
        if (lavaLayer >= 0)
            lavaMask |= 1 << lavaLayer;
        
        int waterLayer = LayerMask.NameToLayer("Agua");
        if (waterLayer >= 0)
            terrainMask |= 1 << waterLayer;

        Debug.Log($"[Grid2D] Máscaras auto-configuradas: obstacleMask={obstacleMask.value}, lavaMask={lavaMask.value}, terrainMask={terrainMask.value}");
    }

    /// <summary>Construye la matriz de nodos. Por cada celda detecta obstáculos (capa obstacleMask) y penalización de terreno (capa terrainMask).
    /// Es pública para que DungeonLevelBuilder pueda reconstruir la grilla después de instanciar objetos físicos.</summary>
    public void RebuildGrid()
    {
        grid = new Node[gridSizeX, gridSizeY];
        Vector3 worldBottomLeft = transform.position - Vector3.right * gridWorldSize.x / 2 - Vector3.up * gridWorldSize.y / 2;

        for (int x = 0; x < gridSizeX; x++)
        {
            for (int y = 0; y < gridSizeY; y++)
            {
                Vector3 worldPoint = worldBottomLeft + Vector3.right * (x * nodeDiameter + nodeRadius) + Vector3.up * (y * nodeDiameter + nodeRadius);
                
                // Si toca lavaMask o toca obstacleMask, no es caminable
                bool isLava = Physics2D.OverlapCircle(worldPoint, nodeRadius, lavaMask);
                bool walkable = !isLava && !(Physics2D.OverlapCircle(worldPoint, nodeRadius, obstacleMask));
                
                int movementPenalty = 0;
                if (walkable && Physics2D.OverlapCircle(worldPoint, nodeRadius, terrainMask))
                    movementPenalty = terrainPenalty;
                
                grid[x, y] = new Node(walkable, worldPoint, x, y, movementPenalty, isLava);
            }
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.DrawWireCube(transform.position, new Vector3(gridWorldSize.x, gridWorldSize.y, 1));

        if (displayGridGizmos && grid != null)
        {
            foreach (Node n in grid)
            {
                if (n.isLava)
                    Gizmos.color = new Color(1.0f, 0.4f, 0.0f); // Naranja brillante para lava
                else
                    Gizmos.color = n.walkable ? Color.white : Color.red;
                
                Gizmos.DrawCube(n.worldPosition, Vector3.one * (nodeDiameter - .1f));
            }
        }
    }

    /// <summary>Convierte una posición del mundo 3D al nodo de la grilla que la contiene.</summary>
    public Node NodeFromWorldPoint(Vector3 worldPosition)
    {
        float percentX = (worldPosition.x + gridWorldSize.x / 2) / gridWorldSize.x;
        float percentY = (worldPosition.y + gridWorldSize.y / 2) / gridWorldSize.y;
        percentX = Mathf.Clamp01(percentX);
        percentY = Mathf.Clamp01(percentY);

        int x = Mathf.RoundToInt((gridSizeX - 1) * percentX);
        int y = Mathf.RoundToInt((gridSizeY - 1) * percentY);
        return grid[x, y];
    }

    /// <summary>Retorna el nodo en las coordenadas (x, y) de la grilla, o null si están fuera de rango.</summary>
    public Node GetNode(int x, int y)
    {
        if (x < 0 || x >= gridSizeX || y < 0 || y >= gridSizeY) return null;
        return grid[x, y];
    }

    /// <summary>Retorna los 8 vecinos de un nodo (incluyendo diagonales). Aplica anti-corner-cutting: no permite diagonales si alguno de los dos cardinales adyacentes es obstáculo.</summary>
    public List<Node> GetNeighbors(Node node)
    {
        List<Node> neighbors = new List<Node>();

        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                if (x == 0 && y == 0) continue;

                int checkX = node.gridX + x;
                int checkY = node.gridY + y;

                if (checkX >= 0 && checkX < gridSizeX && checkY >= 0 && checkY < gridSizeY)
                {
                    if (x != 0 && y != 0)
                    {
                        if (!grid[checkX - x, checkY].walkable || !grid[checkX, checkY - y].walkable)
                            continue;
                    }
                    neighbors.Add(grid[checkX, checkY]);
                }
            }
        }
        return neighbors;
    }
}
