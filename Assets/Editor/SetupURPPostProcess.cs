using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class SetupURPPostProcess
{
    private const string ScenePath = "Assets/guardado.unity";
    private const string ProfilePath = "Assets/Settings/DungeonVolumeProfile.asset";

    [MenuItem("QLearning/Configurar URP Post-Process")]
    public static void Run()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError("[SetupURPPostProcess] No se pudo abrir la escena: " + ScenePath);
            return;
        }

        // 1. Asegurar Post-Processing habilitado en Main Camera
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            var camData = mainCam.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null)
                camData = mainCam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            EditorUtility.SetDirty(camData);

            // Adjuntar ShaderController directamente en la escena también
            if (mainCam.GetComponent<ShaderController>() == null)
            {
                mainCam.gameObject.AddComponent<ShaderController>();
            }
        }
        else
        {
            Debug.LogWarning("[SetupURPPostProcess] No se encontró Main Camera en la escena.");
        }

        // 2. Crear o cargar el VolumeProfile
        if (!AssetDatabase.IsValidFolder("Assets/Settings"))
            AssetDatabase.CreateFolder("Assets", "Settings");

        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
        }

        // Bloom sutil para resaltar lava, runa, láseres y contornos
        if (!profile.TryGet<Bloom>(out var bloom))
            bloom = profile.Add<Bloom>(true);
        bloom.active = true;
        bloom.threshold.Override(0.95f);
        bloom.intensity.Override(0.35f);
        bloom.scatter.Override(0.60f);

        // Viñeta retro suave
        if (!profile.TryGet<Vignette>(out var vignette))
            vignette = profile.Add<Vignette>(true);
        vignette.active = true;
        vignette.intensity.Override(0.28f);
        vignette.smoothness.Override(0.45f);
        vignette.color.Override(new Color(0.05f, 0.02f, 0.08f, 1f));

        EditorUtility.SetDirty(profile);

        // 3. Crear o actualizar Global Volume en la escena
        GameObject volumeObj = GameObject.Find("Global Volume");
        if (volumeObj == null)
        {
            volumeObj = new GameObject("Global Volume");
        }

        Volume volume = volumeObj.GetComponent<Volume>();
        if (volume == null)
            volume = volumeObj.AddComponent<Volume>();

        volume.isGlobal = true;
        volume.priority = 1f;
        volume.sharedProfile = profile;
        EditorUtility.SetDirty(volume);

        // 4. Guardar escena y assets
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("<color=green>[SetupURPPostProcess]</color> Volume URP (Bloom + Vignette) y ShaderController configurados en " + ScenePath);
    }
}
