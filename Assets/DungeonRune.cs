using UnityEngine;

/// <summary>
/// Componente que actúa como identificador físico para la Runa de Desactivación en la escena.
/// Permite al GameController encontrar dinámicamente su posición.
/// </summary>
public class DungeonRune : MonoBehaviour
{
    private void OnDrawGizmos()
    {
        // Dibujar un círculo magenta en la escena para identificarlo fácilmente
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, 0.4f);
    }
}
