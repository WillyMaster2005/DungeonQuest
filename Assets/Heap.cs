using UnityEngine;
using System.Collections;
using System;

/// <summary>Heap binario genérico utilizado por A* para acceder al nodo con mayor prioridad (menor fCost) en tiempo O(log n).</summary>
public class Heap<T> where T : IHeapItem<T>
{
    T[] items;
    int currentItemCount;

    /// <summary>Crea un heap con capacidad máxima fija.</summary>
    public Heap(int maxHeapSize)
    {
        items = new T[maxHeapSize];
    }

    /// <summary>Agrega un elemento al heap y lo reordena hacia arriba según su prioridad.</summary>
    public void Add(T item)
    {
        item.HeapIndex = currentItemCount;
        items[currentItemCount] = item;
        SortUp(item);
        currentItemCount++;
    }

    /// <summary>Extrae y retorna el elemento con mayor prioridad (raíz del heap).</summary>
    public T RemoveFirst()
    {
        T firstItem = items[0];
        currentItemCount--;
        items[0] = items[currentItemCount];
        items[0].HeapIndex = 0;
        SortDown(items[0]);
        return firstItem;
    }

    /// <summary>Reordena un elemento hacia arriba cuando su prioridad cambia (ej. al actualizar gCost en A*).</summary>
    public void UpdateItem(T item)
    {
        SortUp(item);
    }

    /// <summary>Cantidad de elementos actualmente en el heap.</summary>
    public int Count => currentItemCount;

    /// <summary>Verifica si un elemento está en el heap comparando por HeapIndex.</summary>
    public bool Contains(T item)
    {
        return Equals(items[item.HeapIndex], item);
    }

    /// <summary>Reordena un elemento hacia abajo hasta restaurar la propiedad del heap.</summary>
    void SortDown(T item)
    {
        while (true)
        {
            int childIndexLeft = item.HeapIndex * 2 + 1;
            int childIndexRight = item.HeapIndex * 2 + 2;
            int swapIndex = 0;

            if (childIndexLeft < currentItemCount)
            {
                swapIndex = childIndexLeft;

                if (childIndexRight < currentItemCount)
                {
                    if (items[childIndexLeft].CompareTo(items[childIndexRight]) < 0)
                        swapIndex = childIndexRight;
                }

                if (item.CompareTo(items[swapIndex]) < 0)
                    Swap(item, items[swapIndex]);
                else
                    return;
            }
            else
                return;
        }
    }

    /// <summary>Reordena un elemento hacia arriba comparando con su padre.</summary>
    void SortUp(T item)
    {
        int parentIndex = (item.HeapIndex - 1) / 2;

        while (true)
        {
            T parentItem = items[parentIndex];
            if (item.CompareTo(parentItem) > 0)
                Swap(item, parentItem);
            else
                break;

            parentIndex = (item.HeapIndex - 1) / 2;
        }
    }

    /// <summary>Intercambia dos elementos en el array del heap y actualiza sus HeapIndex.</summary>
    void Swap(T itemA, T itemB)
    {
        items[itemA.HeapIndex] = itemB;
        items[itemB.HeapIndex] = itemA;
        int itemAIndex = itemA.HeapIndex;
        itemA.HeapIndex = itemB.HeapIndex;
        itemB.HeapIndex = itemAIndex;
    }
}

/// <summary>Interfaz que deben implementar los elementos almacenados en el Heap. Proporciona acceso al índice dentro del heap y comparación por prioridad.</summary>
public interface IHeapItem<T> : IComparable<T>
{
    int HeapIndex { get; set; }
}
