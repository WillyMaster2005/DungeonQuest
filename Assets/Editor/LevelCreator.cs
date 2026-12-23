using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class LevelCreator
{
    [MenuItem("QLearning/Generar Niveles Base")]
    public static void CreateLevels()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/Levels")) AssetDatabase.CreateFolder("Assets/Resources", "Levels");

        QLearningConfig config = ScriptableObject.CreateInstance<QLearningConfig>();
        config.learningRate = 0.1f; config.discountFactor = 0.9f;
        config.initialExploration = 1.0f; config.explorationDecay = 0.998f; config.minExploration = 0.01f;
        config.goalReward = 100; config.stepPenalty = -1; config.invalidActionPenalty = -5;
        config.obstaclePenalty = -10; config.revisitPenalty = 0.5f; config.useAStarInitialization = true;
        AssetDatabase.CreateAsset(config, "Assets/Resources/Levels/BasicQConfig.asset");

        LevelDefinition[] fallbackLevels = DungeonLevelBuilder.CreateFallbackLevels();
        foreach (var lvl in fallbackLevels)
        {
            // Set learning config before saving
            lvl.learningConfig = config;
            string numStr = lvl.id.Replace("level_", "");
            AssetDatabase.CreateAsset(lvl, $"Assets/Resources/Levels/Level_{numStr}.asset");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"<color=green>[QLearning]</color> {fallbackLevels.Length} Niveles generados exitosamente en Assets/Resources/Levels/");
    }
}
