using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Animates and coordinates all GroundFog layers under Details/GroundFog,
/// ensuring URP scene depth is active for soft geometry intersection,
/// driving subtle wind gusts via MaterialPropertyBlock, and honoring FogEnabled & Nightmare mode.
/// </summary>
[ExecuteAlways]
public class GroundFogController : MonoBehaviour
{
    [Header("Wind & Animation")]
    [SerializeField] private Vector2 primaryGustAmplitude = new Vector2(0.008f, 0.005f);
    [SerializeField] private Vector2 secondaryGustAmplitude = new Vector2(-0.006f, 0.007f);
    [SerializeField] private float gustFrequency = 0.18f;
    [SerializeField] private float nightmareSpeedMultiplier = 1.20f;

    [Header("Materials")]
    [SerializeField] private Material normalFogMaterial;
    [SerializeField] private Material nightmareFogMaterial;

    private static readonly int WindPhaseId = Shader.PropertyToID("_WindPhase");

    private readonly List<MeshRenderer> _fogRenderers = new List<MeshRenderer>();
    private MaterialPropertyBlock _propBlock;
    private Vector4 _windPhase;
    private bool? _lastNightmare;

    private void Awake()
    {
        CacheRenderers();
        EnsureDepthTextureEnabled();
    }

    private void OnEnable()
    {
        CacheRenderers();
        EnsureDepthTextureEnabled();
        ApplyNightmareMaterial(force: true);
    }

    private void Start()
    {
        if (Application.isPlaying)
        {
            bool fogEnabled = GameSettingsKeys.GetBool(GameSettingsKeys.FogEnabled, true);
            if (gameObject.activeSelf != fogEnabled)
                gameObject.SetActive(fogEnabled);
        }

        EnsureDepthTextureEnabled();
        ApplyNightmareMaterial(force: true);
    }

    private void Update()
    {
        if (_propBlock == null)
            _propBlock = new MaterialPropertyBlock();

        bool nm = Application.isPlaying && GameSettingsKeys.IsNightmareActive();
        if (!_lastNightmare.HasValue || _lastNightmare.Value != nm)
            ApplyNightmareMaterial(force: false);

        float dt = Application.isPlaying ? Time.deltaTime : Time.unscaledDeltaTime;
        if (dt <= 0f || dt > 0.25f) dt = 0.016f;

        float t = Application.isPlaying ? Time.time : Time.realtimeSinceStartup;
        float speedMul = nm ? nightmareSpeedMultiplier : 1f;
        float gust = Mathf.Sin(t * gustFrequency) * 0.5f + 0.5f;

        _windPhase.x = Mathf.Repeat(_windPhase.x + primaryGustAmplitude.x * (0.5f + gust) * speedMul * dt, 100f);
        _windPhase.y = Mathf.Repeat(_windPhase.y + primaryGustAmplitude.y * (0.5f + (1f - gust)) * speedMul * dt, 100f);
        _windPhase.z = Mathf.Repeat(_windPhase.z + secondaryGustAmplitude.x * (0.5f + gust) * speedMul * dt, 100f);
        _windPhase.w = Mathf.Repeat(_windPhase.w + secondaryGustAmplitude.y * (0.5f + (1f - gust)) * speedMul * dt, 100f);

        _propBlock.SetVector(WindPhaseId, _windPhase);
        for (int i = 0; i < _fogRenderers.Count; i++)
        {
            MeshRenderer mr = _fogRenderers[i];
            if (mr != null && mr.gameObject.activeInHierarchy)
                mr.SetPropertyBlock(_propBlock);
        }
    }

    public void CacheRenderers()
    {
        _fogRenderers.Clear();
        GetComponentsInChildren(true, _fogRenderers);
        for (int i = _fogRenderers.Count - 1; i >= 0; i--)
        {
            MeshRenderer mr = _fogRenderers[i];
            if (mr == null)
            {
                _fogRenderers.RemoveAt(i);
                continue;
            }
            if (normalFogMaterial == null && mr.sharedMaterial != null &&
                mr.sharedMaterial.name.IndexOf("FogNM", System.StringComparison.OrdinalIgnoreCase) < 0)
            {
                normalFogMaterial = mr.sharedMaterial;
            }
        }
    }

    public void ApplyNightmareMaterial(bool force)
    {
        bool nm = Application.isPlaying && GameSettingsKeys.IsNightmareActive();
        if (!force && _lastNightmare.HasValue && _lastNightmare.Value == nm)
            return;
        _lastNightmare = nm;

        Material target = nm && nightmareFogMaterial != null ? nightmareFogMaterial : normalFogMaterial;
        if (target == null) return;

        for (int i = 0; i < _fogRenderers.Count; i++)
        {
            MeshRenderer mr = _fogRenderers[i];
            if (mr == null) continue;
            if (mr.gameObject.name.IndexOf("FogUnit", System.StringComparison.OrdinalIgnoreCase) >= 0)
                mr.sharedMaterial = target;
        }
    }

    private static void EnsureDepthTextureEnabled()
    {
        var urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset
                  ?? GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp != null && !urp.supportsCameraDepthTexture)
            urp.supportsCameraDepthTexture = true;
    }
}
