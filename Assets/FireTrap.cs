using UnityEngine;

/// <summary>
/// Componente que actúa como identificador físico para la Trampa de Fuego en la escena.
/// Permite al GameController encontrar dinámicamente sus posiciones.
/// </summary>
public class FireTrap : MonoBehaviour
{
    private void OnDrawGizmos()
    {
        // Dibujar un cubo rojo/naranja en la escena para identificarlo fácilmente
        Gizmos.color = new Color(1f, 0.4f, 0f);
        Gizmos.DrawWireCube(transform.position, Vector3.one * 0.8f);
    }
}
