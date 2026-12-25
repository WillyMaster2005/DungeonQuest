using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

/// <summary>
/// Crea y enlaza de forma determinista los assets de UI Toolkit en Assets/Resources/UI/:
/// - DungeonTheme.tss (hereda de unity-theme://default)
/// - DungeonFontAsset.asset (TextCore SDFAA con caracteres ASCII + español pre-horneados)
/// - DungeonTextSettings.asset (PanelTextSettings apuntando a DungeonFontAsset)
/// - DungeonPanelSettings.asset (PanelSettings listo para runtime, sin atlas corrupto ni warnings)
/// </summary>
[InitializeOnLoad]
public static class SetupUIToolkitPanel
{
    private const string UiFolder = "Assets/Resources/UI";
    private const string ThemePath = UiFolder + "/DungeonTheme.tss";
    private const string FontAssetPath = UiFolder + "/DungeonFontAsset.asset";
    private const string TextSettingsPath = UiFolder + "/DungeonTextSettings.asset";
    private const string PanelSettingsPath = UiFolder + "/DungeonPanelSettings.asset";
    private const string SessionKey = "DQ_UITK_AutoSetupDone";

    private const string PreloadChars =
        " !\"#$%&'()*+,-./0123456789:;<=>?@" +
        "ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`" +
        "abcdefghijklmnopqrstuvwxyz{|}~" +
        "áéíóúÁÉÍÓÚñÑüÜ¿¡·—–•…▶★☆ε×÷°«»";

    static SetupUIToolkitPanel()
    {
        EditorApplication.delayCall += AutoEnsureOnce;
    }

    private static void AutoEnsureOnce()
    {
        if (SessionState.GetBool(SessionKey, false)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += AutoEnsureOnce;
            return;
        }

        if (IsConfigured())
        {
            SessionState.SetBool(SessionKey, true);
            return;
        }

        SessionState.SetBool(SessionKey, true);
        RunInternal(forceRebuildFont: false);
    }

    private static bool IsConfigured()
    {
        var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
        if (panel == null) return false;
        if (panel.themeStyleSheet == null) return false;
        if (panel.textSettings == null) return false;
        return GetDefaultFontAsset(panel.textSettings) != null;
    }

    private static FontAsset GetDefaultFontAsset(PanelTextSettings ts)
    {
        if (ts == null) return null;
        var so = new SerializedObject(ts);
        var prop = so.FindProperty("m_DefaultFontAsset");
        return prop != null ? prop.objectReferenceValue as FontAsset : null;
    }

    private static void SetDefaultFontAsset(PanelTextSettings ts, FontAsset font)
    {
        if (ts == null) return;
        var so = new SerializedObject(ts);
        var prop = so.FindProperty("m_DefaultFontAsset");
        if (prop != null)
        {
            prop.objectReferenceValue = font;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    [MenuItem("QLearning/Configurar UI Toolkit PanelSettings")]
    public static void Run()
    {
        RunInternal(forceRebuildFont: true);
    }

    /// <summary>Entrada pensada para Unity CLI (-executeMethod SetupUIToolkitPanel.RunBatch).</summary>
    public static void RunBatch()
    {
        RunInternal(forceRebuildFont: true);
    }

    private static void RunInternal(bool forceRebuildFont)
    {
        EnsureFolders();

        // 1. ThemeStyleSheet (.tss heredando unity-theme://default)
        ThemeStyleSheet theme = EnsureThemeAsset();

        // 2. FontAsset TextCore SDFAA con glifos españoles pre-horneados
        FontAsset fontAsset = EnsureFontAsset(forceRebuildFont);

        // 3. PanelTextSettings con defaultFontAsset
        PanelTextSettings textSettings = EnsureTextSettings(fontAsset);

        // 4. PanelSettings real listo para runtime
        PanelSettings panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
        if (panelSettings == null)
        {
            panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            AssetDatabase.CreateAsset(panelSettings, PanelSettingsPath);
        }

        panelSettings.name = "DungeonPanelSettings";
        panelSettings.themeStyleSheet = theme;
        panelSettings.textSettings = textSettings;
        panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        panelSettings.referenceResolution = new Vector2Int(1280, 720);
        panelSettings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        panelSettings.match = 0.5f;
        panelSettings.sortingOrder = 20;
        panelSettings.clearColor = false;

        EditorUtility.SetDirty(panelSettings);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (panelSettings.themeStyleSheet == null || panelSettings.textSettings == null || GetDefaultFontAsset(panelSettings.textSettings) == null)
        {
            Debug.LogWarning("[SetupUIToolkitPanel] Configuración parcial: verifica DungeonTheme.tss / DungeonFontAsset.asset en " + UiFolder);
        }
        else
        {
            Debug.Log("<color=green>[SetupUIToolkitPanel]</color> UI Toolkit PanelSettings, ThemeStyleSheet, PanelTextSettings y FontAsset configurados en " + PanelSettingsPath);
        }
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder(UiFolder))
            AssetDatabase.CreateFolder("Assets/Resources", "UI");
    }

    private static ThemeStyleSheet EnsureThemeAsset()
    {
        if (!File.Exists(ThemePath))
        {
            File.WriteAllText(ThemePath, "@import url(\"unity-theme://default\");\n");
            AssetDatabase.ImportAsset(ThemePath, ImportAssetOptions.ForceSynchronousImport);
        }

        ThemeStyleSheet theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
        if (theme != null) return theme;

        // Reimportar una vez por si recién se creó el archivo
        AssetDatabase.ImportAsset(ThemePath, ImportAssetOptions.ForceSynchronousImport);
        theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
        if (theme != null) return theme;

        // Fallback: buscar cualquier UnityDefaultRuntimeTheme existente en el proyecto
        string[] guids = AssetDatabase.FindAssets("t:ThemeStyleSheet");
        foreach (string guid in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            var candidate = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(p);
            if (candidate != null) return candidate;
        }

        return null;
    }

    private static FontAsset EnsureFontAsset(bool forceRebuild)
    {
        FontAsset existing = AssetDatabase.LoadAssetAtPath<FontAsset>(FontAssetPath);
        if (existing != null && !forceRebuild && existing.atlasTexture != null && existing.material != null)
            return existing;

        if (existing != null && forceRebuild)
        {
            AssetDatabase.DeleteAsset(FontAssetPath);
            existing = null;
        }

        Font sourceFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        FontAsset fontAsset = null;

        if (sourceFont != null)
        {
            fontAsset = FontAsset.CreateFontAsset(
                sourceFont,
                36,
                6,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true);
        }

        if (fontAsset == null || fontAsset.atlasTexture == null)
        {
            // Fallback a fuente del sistema sin empaquetar archivos .ttf propietarios
            fontAsset = FontAsset.CreateFontAsset("Arial", "Regular", 36);
        }

        if (fontAsset == null)
        {
            Debug.LogError("[SetupUIToolkitPanel] No se pudo crear FontAsset para UI Toolkit.");
            return null;
        }

        fontAsset.name = "DungeonFontAsset";
        fontAsset.isMultiAtlasTexturesEnabled = true;

        // Pre-hornear ASCII + acentos españoles + símbolos para evitar repacks en runtime
        string missingChars;
        fontAsset.TryAddCharacters(PreloadChars, out missingChars, false);

        // Limpiar datos dinámicos en builds si la propiedad serializada existe
        AssetDatabase.CreateAsset(fontAsset, FontAssetPath);

        if (fontAsset.material != null && !AssetDatabase.Contains(fontAsset.material))
        {
            fontAsset.material.name = "DungeonFontAsset Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        }

        if (fontAsset.atlasTextures != null)
        {
            for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
            {
                Texture2D tex = fontAsset.atlasTextures[i];
                if (tex != null && !AssetDatabase.Contains(tex))
                {
                    tex.name = $"DungeonFontAsset Atlas {i}";
                    AssetDatabase.AddObjectToAsset(tex, fontAsset);
                }
            }
        }
        else if (fontAsset.atlasTexture != null && !AssetDatabase.Contains(fontAsset.atlasTexture))
        {
            fontAsset.atlasTexture.name = "DungeonFontAsset Atlas 0";
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
        }

        var so = new SerializedObject(fontAsset);
        var clearProp = so.FindProperty("m_ClearDynamicDataOnBuild");
        if (clearProp != null)
        {
            clearProp.boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
        return fontAsset;
    }

    private static PanelTextSettings EnsureTextSettings(FontAsset defaultFont)
    {
        PanelTextSettings textSettings = AssetDatabase.LoadAssetAtPath<PanelTextSettings>(TextSettingsPath);
        if (textSettings == null)
        {
            textSettings = ScriptableObject.CreateInstance<PanelTextSettings>();
            AssetDatabase.CreateAsset(textSettings, TextSettingsPath);
        }

        textSettings.name = "DungeonTextSettings";
        SetDefaultFontAsset(textSettings, defaultFont);
        textSettings.displayWarnings = true;
        EditorUtility.SetDirty(textSettings);
        return textSettings;
    }
}
