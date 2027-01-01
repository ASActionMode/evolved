#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Keeps Edit-Mode Scene View ambient GI non-black in scenes whose baked LightingData
/// had zeroed SH ambient probes, so non-lightmapped URP/Lit props (nest, traps, items)
/// remain accurately shaded in Scene View as well as Play Mode.
/// </summary>
[InitializeOnLoad]
public static class SceneLightingEditorSync
{
    static SceneLightingEditorSync()
    {
        EditorSceneManager.sceneOpened += OnSceneOpened;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        EditorApplication.delayCall += SyncAmbientInEditMode;
    }

    private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
    {
        EditorApplication.delayCall += SyncAmbientInEditMode;
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
            EditorApplication.delayCall += SyncAmbientInEditMode;
    }

    [MenuItem("Tools/Granny3OSP/Sync Scene Ambient GI")]
    public static void SyncAmbientInEditMode()
    {
        if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        EnsureSceneLightingDataLoaded();
        bool rtLights = GameSettingsKeys.GetBool(GameSettingsKeys.RealtimeLights, true);
        GraphicsSettingsManager.ApplyAmbientGI(rtLights, isImpossibleDifficulty: false);
        SceneView.RepaintAll();
    }

    [MenuItem("Tools/Granny3OSP/Reload Scene LightingData")]
    public static void ReloadSceneLightingDataMenu()
    {
        if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        EnsureSceneLightingDataLoaded(force: true);
        SceneView.RepaintAll();
    }

    private static void EnsureSceneLightingDataLoaded(bool force = false)
    {
        Scene active = SceneManager.GetActiveScene();
        if (!string.Equals(active.path, "Assets/Scenes/Scene.unity", System.StringComparison.OrdinalIgnoreCase))
            return;

        LightmapData[] current = LightmapSettings.lightmaps;
        if (!force && current != null && current.Length >= 16)
            return;

        var ld = AssetDatabase.LoadAssetAtPath<LightingDataAsset>("Assets/Scenes/Scene/LightingData.asset");
        if (ld == null)
            return;

        if (force || Lightmapping.lightingDataAsset == ld)
            Lightmapping.lightingDataAsset = null;
        Lightmapping.lightingDataAsset = ld;

        var binder = Object.FindFirstObjectByType<ExtrasEnhancedLightmaps>(FindObjectsInactive.Include);
        if (binder != null)
            binder.Apply();
    }
}
#endif
