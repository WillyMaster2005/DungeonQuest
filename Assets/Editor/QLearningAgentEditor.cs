using UnityEngine;
using UnityEditor;

/// <summary>Editor personalizado para QLearningAgent. Agrega botones en el Inspector para guardar, cargar y resetear la tabla Q, más indicadores de estado del agente.</summary>
[CustomEditor(typeof(QLearningAgent))]
public class QLearningAgentEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        QLearningAgent agent = (QLearningAgent)target;

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("--- Gestión de Tabla Q ---", EditorStyles.boldLabel);

        EditorGUILayout.BeginVertical("box");

        if (Application.isPlaying)
        {
            EditorGUILayout.LabelField("Estado", agent.IsInitialized ? "Inicializada ✅" : "No inicializada ❌");

            if (agent.IsInitialized)
            {
                EditorGUILayout.LabelField("Episodios", agent.currentEpisode.ToString());
                EditorGUILayout.LabelField("Mejor Recompensa", $"{agent.bestEpisodeReward:F2}");
                EditorGUILayout.LabelField("Exploración (ε)", $"{agent.GetExplorationRate():F3}");
            }
        }
        else
        {
            EditorGUILayout.HelpBox("Los botones están disponibles en Play Mode.", MessageType.Info);
        }

        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(5);

        EditorGUILayout.BeginHorizontal();

        GUI.enabled = Application.isPlaying && agent.IsInitialized;
        if (GUILayout.Button("💾 Guardar", GUILayout.Height(30))) agent.SaveQTable();
        if (GUILayout.Button("📂 Cargar", GUILayout.Height(30)))
        {
            if (agent.LoadQTable()) Debug.Log("[Q-Learning] Tabla Q cargada manualmente.");
            else Debug.LogWarning("[Q-Learning] No se pudo cargar la tabla Q.");
        }
        GUI.enabled = true;

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();

        GUI.enabled = Application.isPlaying;
        if (GUILayout.Button("🔄 Reset (memoria)", GUILayout.Height(30))) agent.ResetQTable();
        GUI.enabled = true;

        if (GUILayout.Button("🗑️ Borrar archivo", GUILayout.Height(30)))
        {
            if (EditorUtility.DisplayDialog("Borrar tabla Q",
                "¿Estás seguro de borrar el archivo guardado de la tabla Q? Esta acción no se puede deshacer.",
                "Sí, borrar", "Cancelar"))
            {
                agent.DeleteSavedQTable();
            }
        }

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("Archivo:", EditorStyles.miniLabel);
        EditorGUILayout.SelectableLabel(agent.GetSavePath(), EditorStyles.miniLabel, GUILayout.Height(16));
    }
}
