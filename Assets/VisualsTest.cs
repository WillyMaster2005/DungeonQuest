using UnityEngine;

public class VisualsTest : MonoBehaviour
{
    void Awake()
    {
        Sprite wizard = Resources.Load<Sprite>("Tiles/wizard_hero");
        Sprite chest = Resources.Load<Sprite>("Tiles/magic_chest");
        Sprite rune = Resources.Load<Sprite>("Tiles/purple_rune");
        Sprite floor = Resources.Load<Sprite>("Tiles/stone_floor");

        Debug.Log("[VisualsTest] wizard: " + (wizard != null ? wizard.name : "NULL"));
        Debug.Log("[VisualsTest] chest: " + (chest != null ? chest.name : "NULL"));
        Debug.Log("[VisualsTest] rune: " + (rune != null ? rune.name : "NULL"));
        Debug.Log("[VisualsTest] floor: " + (floor != null ? floor.name : "NULL"));

        if (wizard == null)
        {
            Texture2D tex = Resources.Load<Texture2D>("Tiles/wizard_hero");
            Debug.Log("[VisualsTest] wizard as Texture2D: " + (tex != null ? tex.name : "NULL"));
        }
    }
}
