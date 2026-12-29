using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Persistent runtime detector that inspects the active GPU graphics API (OpenGL vs Vulkan)
/// and assigns Forward (renderer index 1) for OpenGL or Forward+ (renderer index 0) for Vulkan.
/// Survives all scene transitions via DontDestroyOnLoad.
/// </summary>
public class GraphicsDriverRendererSwitcher : MonoBehaviour
{
    public static GraphicsDriverRendererSwitcher Instance { get; private set; }

    [Header("URP Renderer Indices (matching URP_PipelineAsset m_RendererDataList)")]
    [Tooltip("Renderer index configured with Forward+ (used on Vulkan and default non-OpenGL APIs).")]
    public int forwardPlusRendererIndex = 0;

    [Tooltip("Renderer index configured with Forward (used on OpenGL / OpenGL ES drivers).")]
    public int forwardRendererIndex = 1;

    private int _selectedRendererIndex;
    private GraphicsDeviceType _detectedApi;

    public int SelectedRendererIndex => _selectedRendererIndex;
    public GraphicsDeviceType DetectedApi => _detectedApi;
    public bool IsOpenGLDriver { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoBootstrap()
    {
        if (Instance != null) return;

        var existing = FindFirstObjectByType<GraphicsDriverRendererSwitcher>();
        if (existing != null)
        {
            existing.InitializeSingleton();
            return;
        }

        var go = new GameObject(nameof(GraphicsDriverRendererSwitcher));
        go.AddComponent<GraphicsDriverRendererSwitcher>();
    }

    private void Awake()
    {
        InitializeSingleton();
    }

    private void InitializeSingleton()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        DetectDriverAndSelectRenderer();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplyToAllCameras();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyToAllCameras();
    }

    private void DetectDriverAndSelectRenderer()
    {
        _detectedApi = SystemInfo.graphicsDeviceType;

        bool isOpenGL = _detectedApi == GraphicsDeviceType.OpenGLES3 ||
                        _detectedApi == GraphicsDeviceType.OpenGLCore ||
                        _detectedApi.ToString().IndexOf("OpenGL", StringComparison.OrdinalIgnoreCase) >= 0;

        bool isVulkan = _detectedApi == GraphicsDeviceType.Vulkan;

        IsOpenGLDriver = isOpenGL;
        if (isOpenGL)
            _selectedRendererIndex = forwardRendererIndex;
        else if (isVulkan)
            _selectedRendererIndex = forwardPlusRendererIndex;
        else
            _selectedRendererIndex = forwardPlusRendererIndex;

        Debug.Log($"[GraphicsDriverRendererSwitcher] Graphics API: {_detectedApi} -> Renderer Index {_selectedRendererIndex} ({(IsOpenGLDriver ? "Forward" : "Forward+")})");
    }

    public void ApplyToAllCameras()
    {
        var urpAsset = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
        if (urpAsset == null)
            urpAsset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        int rendererCount = urpAsset != null ? urpAsset.rendererDataList.Length : 1;
        int targetIdx = (_selectedRendererIndex >= 0 && _selectedRendererIndex < rendererCount) ? _selectedRendererIndex : 0;

        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < cameras.Length; i++)
        {
            Camera cam = cameras[i];
            if (cam == null) continue;
            var camData = cam.GetUniversalAdditionalCameraData();
            if (camData != null)
                camData.SetRenderer(targetIdx);
        }
    }

    public static void ApplyIfReady()
    {
        if (Instance != null)
            Instance.ApplyToAllCameras();
    }
}
