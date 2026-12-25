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

        bool rtLights = GameSettingsKeys.GetBool(GameSettingsKeys.RealtimeLights, true);
        GraphicsSettingsManager.ApplyAmbientGI(rtLights, isImpossibleDifficulty: false);
        SceneView.RepaintAll();
    }
}
#endif
