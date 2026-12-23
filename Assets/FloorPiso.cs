using UnityEngine;

/// <summary>Genera automáticamente un piso con textura repetida (tiled) que cubre toda la grilla del Grid2D.</summary>
public class FloorPiso : MonoBehaviour
{
    void Start()
    {
        // El piso ahora lo genera DungeonLevelBuilder. Este script queda como respaldo
        // por si el DungeonLevelBuilder no está presente en la escena.
        if (DungeonLevelBuilder.Instance != null) return;

        Grid2D grid = FindFirstObjectByType<Grid2D>();
        if (grid == null) return;

        // Generar textura de tablón procedimentalmente
        Texture2D tex = new Texture2D(16, 16, TextureFormat.ARGB32, false);
        tex.filterMode = FilterMode.Point;
        Color wood1 = new Color(0.545f, 0.369f, 0.235f);
        Color wood2 = new Color(0.478f, 0.322f, 0.196f);
        Color line  = new Color(0.361f, 0.227f, 0.118f);

        for (int x = 0; x < 16; x++)
        for (int y = 0; y < 16; y++)
        {
            if (y == 0 || y == 8) tex.SetPixel(x, y, line);
            else if (x == 7 && y < 8) tex.SetPixel(x, y, line);
            else if (x == 3 && y >= 8) tex.SetPixel(x, y, line);
            else tex.SetPixel(x, y, y < 8 ? wood1 : wood2);
        }
        tex.Apply();

        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);

        Transform existing = grid.transform.Find("Piso");
        if (existing != null) Destroy(existing.gameObject);

        GameObject obj = new GameObject("Piso");
        obj.transform.position = grid.transform.position;
        obj.transform.SetParent(grid.transform);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = grid.gridWorldSize;
        sr.sortingOrder = -2;
    }
}
