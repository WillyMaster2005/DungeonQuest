using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

/// <summary>Implementación del algoritmo A* para pathfinding 2D. Opera sobre la grilla de Grid2D y entrega rutas optimizadas al PathRequestManager.</summary>
public class Pathfinding : MonoBehaviour
{
    PathRequestManager requestManager;
    Grid2D grid;

    void Awake()
    {
        grid = GetComponent<Grid2D>();
        requestManager = GetComponent<PathRequestManager>();
    }

    /// <summary>Inicia la corrutina de búsqueda de ruta desde startPos hasta targetPos.</summary>
    public void StartFindPath(Vector3 startPos, Vector3 targetPos)
    {
        StartCoroutine(FindPath(startPos, targetPos));
    }

    /// <summary>Ejecuta A*: expande nodos usando un heap ordenado por fCost, retrocede la ruta y la simplifica. Al terminar notifica al PathRequestManager.</summary>
    IEnumerator FindPath(Vector3 startPos, Vector3 targetPos)
    {
        Vector3[] waypoints = new Vector3[0];
        bool pathSuccess = false;

        Node startNode = grid.NodeFromWorldPoint(startPos);
        Node targetNode = grid.NodeFromWorldPoint(targetPos);

        if (startNode.walkable && targetNode.walkable)
        {
            Heap<Node> openSet = new Heap<Node>(grid.MaxSize);
            HashSet<Node> closedSet = new HashSet<Node>();
            openSet.Add(startNode);

            while (openSet.Count > 0)
            {
                Node currentNode = openSet.RemoveFirst();
                closedSet.Add(currentNode);

                if (currentNode == targetNode)
                {
                    pathSuccess = true;
                    break;
                }

                foreach (Node neighbor in grid.GetNeighbors(currentNode))
                {
                    if (!neighbor.walkable || closedSet.Contains(neighbor)) continue;

                    int newMovementCostToNeighbor = currentNode.gCost + GetDistance(currentNode, neighbor) + neighbor.movementPenalty;
                    if (newMovementCostToNeighbor < neighbor.gCost || !openSet.Contains(neighbor))
                    {
                        neighbor.gCost = newMovementCostToNeighbor;
                        neighbor.hCost = GetDistance(neighbor, targetNode);
                        neighbor.parent = currentNode;

                        if (!openSet.Contains(neighbor))
                            openSet.Add(neighbor);
                        else
                            openSet.UpdateItem(neighbor);
                    }
                }
            }
        }
        yield return null;
        if (pathSuccess)
            waypoints = RetracePath(startNode, targetNode);
        requestManager.FinishedProcessingPath(waypoints, pathSuccess);
    }

    /// <summary>Reconstruye la ruta desde el nodo destino hasta el inicio siguiendo la cadena de padres, luego la simplifica.</summary>
    Vector3[] RetracePath(Node startNode, Node endNode)
    {
        List<Node> path = new List<Node>();
        Node currentNode = endNode;

        while (currentNode != startNode)
        {
            path.Add(currentNode);
            currentNode = currentNode.parent;
        }
        return SimplifyPath(path);
    }

    /// <summary>Simplifica la ruta eliminando waypoints intermedios que no cambian de dirección, manteniendo solo los puntos de quiebre.</summary>
    Vector3[] SimplifyPath(List<Node> path)
    {
        List<Vector3> waypoints = new List<Vector3>();
        if (path.Count <= 1)
        {
            if (path.Count == 1) waypoints.Add(path[0].worldPosition);
            return waypoints.ToArray();
        }

        Vector2 directionOld = new Vector2(
            path[path.Count - 1].gridX - path[path.Count - 2].gridX,
            path[path.Count - 1].gridY - path[path.Count - 2].gridY
        );

        waypoints.Add(path[path.Count - 1].worldPosition);

        for (int i = path.Count - 2; i >= 0; i--)
        {
            Node nextNode = path[i];
            Node prevNode = path[i + 1];

            Vector2 directionNew = new Vector2(
                prevNode.gridX - nextNode.gridX,
                prevNode.gridY - nextNode.gridY
            );

            if (directionNew != directionOld)
                waypoints.Add(prevNode.worldPosition);

            directionOld = directionNew;
        }

        waypoints.Add(path[0].worldPosition);
        return waypoints.ToArray();
    }

    /// <summary>Calcula la distancia heurística entre dos nodos usando costo 10 para movimiento cardinal y 14 para diagonal (aproximación de distancia euclidiana).</summary>
    int GetDistance(Node nodeA, Node nodeB)
    {
        int dstX = Mathf.Abs(nodeA.gridX - nodeB.gridX);
        int dstY = Mathf.Abs(nodeA.gridY - nodeB.gridY);

        if (dstX > dstY)
            return 14 * dstY + 10 * (dstX - dstY);
        return 14 * dstX + 10 * (dstY - dstX);
    }
}
