using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

/// <summary>Gestiona solicitudes de pathfinding encoladas y las procesa una por una a través del Pathfinding. Implementa un singleton estático para que cualquier script pueda solicitar rutas.</summary>
public class PathRequestManager : MonoBehaviour
{
    Queue<PathRequest> pathRequestQueue = new Queue<PathRequest>();
    PathRequest currentPathRequest;

    static PathRequestManager instance;
    static Queue<PathRequest> pendingRequests = new Queue<PathRequest>();
    Pathfinding pathfinding;

    bool isProcessingPath;

    void Awake()
    {
        instance = this;
        pathfinding = GetComponent<Pathfinding>();

        while (pendingRequests.Count > 0)
            pathRequestQueue.Enqueue(pendingRequests.Dequeue());

        TryProcessNext();
    }

    /// <summary>Solicita una ruta desde pathStart hasta pathEnd. El resultado se entrega mediante callback(path, success). Si el PathRequestManager aún no se ha inicializado, la solicitud se encola para procesarse después.</summary>
    public static void RequestPath(Vector3 pathStart, Vector3 pathEnd, Action<Vector3[], bool> callback)
    {
        PathRequest newRequest = new PathRequest(pathStart, pathEnd, callback);

        if (instance == null)
        {
            pendingRequests.Enqueue(newRequest);
            return;
        }

        instance.pathRequestQueue.Enqueue(newRequest);
        instance.TryProcessNext();
    }

    /// <summary>Si no hay ninguna ruta procesándose, toma la siguiente solicitud de la cola y la envía al Pathfinding.</summary>
    void TryProcessNext()
    {
        if (!isProcessingPath && pathRequestQueue.Count > 0)
        {
            currentPathRequest = pathRequestQueue.Dequeue();
            isProcessingPath = true;
            pathfinding.StartFindPath(currentPathRequest.pathStart, currentPathRequest.pathEnd);
        }
    }

    /// <summary>Callback invocado por Pathfinding al finalizar. Entrega la ruta al solicitante y procesa la siguiente solicitud en cola.</summary>
    public void FinishedProcessingPath(Vector3[] path, bool success)
    {
        currentPathRequest.callback(path, success);
        isProcessingPath = false;
        TryProcessNext();
    }

    /// <summary>Estructura interna que almacena una solicitud de ruta: origen, destino y callback de respuesta.</summary>
    struct PathRequest
    {
        public Vector3 pathStart;
        public Vector3 pathEnd;
        public Action<Vector3[], bool> callback;

        public PathRequest(Vector3 _start, Vector3 _end, Action<Vector3[], bool> _callback)
        {
            pathStart = _start;
            pathEnd = _end;
            callback = _callback;
        }
    }
}
