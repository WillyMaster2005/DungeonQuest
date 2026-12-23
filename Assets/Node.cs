using UnityEngine;

/// <summary>Nodo individual de la grilla de pathfinding. Representa una celda del mundo con su costo de movimiento y estado de caminabilidad.</summary>
public class Node : IHeapItem<Node>
{
    /// <summary>Indica si se puede caminar por esta celda (true) o si es un obstáculo (false).</summary>
    public bool walkable;

    /// <summary>Posición del centro de la celda en el mundo 3D de Unity.</summary>
    public Vector3 worldPosition;

    /// <summary>Coordenada X (columna) dentro de la matriz del Grid2D.</summary>
    public int gridX;

    /// <summary>Coordenada Y (fila) dentro de la matriz del Grid2D.</summary>
    public int gridY;

    /// <summary>Indica si este nodo contiene lava (obstáculo mortal).</summary>
    public bool isLava;
    
    /// <summary>Incentivo de recompensa colocado por el jugador (verde = positivo, rojo = negativo).</summary>
    public float playerRewardIncentive = 0f;

    /// <summary>Cantidad de veces que la unidad ha visitado este nodo en el episodio actual.</summary>
    public int visitCount = 0;

    /// <summary>Indica si el nodo es una Trampa de Fuego (Láser bloqueante).</summary>
    public bool isLaser = false;

    /// <summary>Indica si el nodo es una Runa de Desactivación (Placa de presión).</summary>
    public bool isPressurePlate = false;

    /// <summary>Costo acumulado desde el nodo inicial (usado por A*).</summary>
    public int gCost;

    /// <summary>Costo heurístico estimado hasta el nodo destino (usado por A*).</summary>
    public int hCost;

    /// <summary>Costo total fCost = gCost + hCost (usado por A* para priorizar nodos).</summary>
    public int fCost => gCost + hCost;

    /// <summary>Referencia al nodo padre para reconstruir la ruta encontrada por A*.</summary>
    public Node parent;

    /// <summary>Penalización extra por terreno (mayor valor = más costoso de atravesar).</summary>
    public int movementPenalty;

    private int heapIndex;

    /// <summary>Construye un nodo con sus datos de posición, caminabilidad, penalización de terreno y si es lava.</summary>
    public Node(bool _walkable, Vector3 _worldPos, int _gridX, int _gridY, int _penalty, bool _isLava = false)
    {
        walkable = _walkable;
        worldPosition = _worldPos;
        gridX = _gridX;
        gridY = _gridY;
        movementPenalty = _penalty;
        isLava = _isLava;
    }

    /// <summary>Índice del nodo dentro del heap binario (para A* optimizado).</summary>
    public int HeapIndex
    {
        get => heapIndex;
        set => heapIndex = value;
    }

    /// <summary>Compara dos nodos por fCost, y por hCost como desempate. Devuelve negativo si este nodo tiene mayor prioridad.</summary>
    public int CompareTo(Node nodeToCompare)
    {
        int compare = fCost.CompareTo(nodeToCompare.fCost);
        if (compare == 0)
            compare = hCost.CompareTo(nodeToCompare.hCost);
        return -compare;
    }
}
