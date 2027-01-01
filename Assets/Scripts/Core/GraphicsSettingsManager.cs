using System.Collections.Generic;
using Koenigz.PerfectCulling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Central runtime visual, quality tier, Global Illumination fallback, and Real-time Lights controller.
/// Ensures non-lightmapped URP/Lit props and pickable items never collapse to pure black,
/// while honoring Very Low / Low / Medium / High presets and the Real-time Lights toggle.
/// </summary>
public static class GraphicsSettingsManager
{
    private struct LightSnapshot
    {
        public bool WasNonRealtime;
        public float Intensity;
        public float Range;
        public float SpotAngle;
        public float InnerSpotAngle;
        public Color Color;
        public LightShadows Shadows;
        public bool InitiallyEnabled;
        public Light RuntimeLight;
        public Light ProxyLight;
    }

    private struct SceneFogSnapshot
    {
        public bool Fog;
        public FogMode FogMode;
        public Color FogColor;
        public float FogDensity;
        public float FogStartDistance;
        public float FogEndDistance;
        public float ReflectionIntensity;
    }

    private static readonly Dictionary<int, LightSnapshot> _lightSnapshots = new Dictionary<int, LightSnapshot>();
    private static readonly Dictionary<int, SceneFogSnapshot> _fogSnapshots = new Dictionary<int, SceneFogSnapshot>();
    private static readonly Dictionary<UniversalRenderPipelineAsset, int> _origUrpMaxAddLights = new Dictionary<UniversalRenderPipelineAsset, int>();
    private static bool _quittingHooked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInitializedOnSceneLoad()
    {
        if (!_quittingHooked)
        {
            _quittingHooked = true;
            Application.quitting += RestoreUrpAssetsOnQuit;
        }
        // Only apply baseline settings here; MainMenu.Start and Days.Start invoke ApplyAll with scene refs.
        ApplyQualityAndDisplay(null);
        bool rtLights = GameSettingsKeys.GetBool(GameSettingsKeys.RealtimeLights, true);
        ApplyAmbientGI(rtLights, false);
        ApplyPostProcessing(null);
    }

    private static void RestoreUrpAssetsOnQuit()
    {
        foreach (var kv in _origUrpMaxAddLights)
        {
            if (kv.Key != null)
                kv.Key.maxAdditionalLightsCount = kv.Value;
        }
        _origUrpMaxAddLights.Clear();
        _lightSnapshots.Clear();
        _fogSnapshots.Clear();
    }

    public static void ApplyAll(GameObject fogObject = null, GameObject menuMoonLight = null, bool isImpossibleDifficulty = false)
    {
        ApplyQualityAndDisplay(fogObject);
        bool rtLights = GameSettingsKeys.GetBool(GameSettingsKeys.RealtimeLights, true);
        int qual = Mathf.Clamp(PlayerPrefs.GetInt(GameSettingsKeys.Quality, 2), 0, 3);

        ApplyAmbientGI(rtLights, isImpossibleDifficulty);
        ApplySceneLights(rtLights, qual, menuMoonLight);
        ApplyPostProcessing(null);
    }

    public static void ApplyQualityAndDisplay(GameObject fogObject = null)
    {
        bool vsync = GameSettingsKeys.GetBool(GameSettingsKeys.VSync, true);
        QualitySettings.vSyncCount = vsync ? 1 : 0;

        int qual = Mathf.Clamp(PlayerPrefs.GetInt(GameSettingsKeys.Quality, 2), 0, 3);
        int maxLevel = Mathf.Max(0, QualitySettings.names.Length - 1);
        int targetLevel = Mathf.Clamp(qual, 0, maxLevel);
        if (QualitySettings.GetQualityLevel() != targetLevel)
            QualitySettings.SetQualityLevel(targetLevel, true);

        // Texture mipmap limit: 3=very low, 2=low, 1=medium, 0=high
        QualitySettings.globalTextureMipmapLimit = Mathf.Clamp(3 - qual, 0, 3);

        switch (qual)
        {
            case 0: // Very Low
                QualitySettings.lodBias = 0.35f;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                break;
            case 1: // Low
                QualitySettings.lodBias = 0.55f;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                break;
            case 2: // Medium
                QualitySettings.lodBias = 0.8f;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
                break;
            default: // High
                QualitySettings.lodBias = 1.0f;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                break;
        }

        if (fogObject != null)
            fogObject.SetActive(GameSettingsKeys.GetBool(GameSettingsKeys.FogEnabled, true));

        bool isGameplayScene = string.Equals(SceneManager.GetActiveScene().name, "Scene", System.StringComparison.OrdinalIgnoreCase);
        bool occlu = isGameplayScene && GameSettingsKeys.GetBool(GameSettingsKeys.OcclusionCulling, true);
        bool rtLights = GameSettingsKeys.GetBool(GameSettingsKeys.RealtimeLights, true);
        bool nightmare = GameSettingsKeys.IsNightmareActive();
        bool hardShadows = rtLights && GameSettingsKeys.GetBool(GameSettingsKeys.HardShadows, false);

        if (!hardShadows || qual == 0)
            QualitySettings.shadows = UnityEngine.ShadowQuality.Disable;
        else
            QualitySettings.shadows = UnityEngine.ShadowQuality.HardOnly;

        var activeUrp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
        if (activeUrp == null)
            activeUrp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (activeUrp != null && Application.isPlaying)
        {
            if (!_origUrpMaxAddLights.TryGetValue(activeUrp, out int origMax))
            {
                origMax = activeUrp.maxAdditionalLightsCount;
                _origUrpMaxAddLights[activeUrp] = origMax;
            }
            activeUrp.maxAdditionalLightsCount = rtLights ? origMax : 0;
        }

        int urpMsaa = activeUrp != null ? activeUrp.msaaSampleCount : 1;
        Camera[] cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        List<Camera> securityCameras = null;
        for (int i = 0; i < cameras.Length; i++)
        {
            Camera cam = cameras[i];
            if (cam == null) continue;
            cam.useOcclusionCulling = occlu;

            bool isSecurityRtCam = cam.targetTexture != null &&
                                   (cam.gameObject.name.StartsWith("CameraView", System.StringComparison.OrdinalIgnoreCase));

            if (isSecurityRtCam)
            {
                cam.allowHDR = false;
                cam.allowMSAA = false;
                if (cam.TryGetComponent<UniversalAdditionalCameraData>(out var secData))
                {
                    secData.renderShadows = false;
                    secData.renderPostProcessing = false;
                    secData.antialiasing = AntialiasingMode.None;
                }
                if (securityCameras == null) securityCameras = new List<Camera>(4);
                securityCameras.Add(cam);
            }
            else
            {
                cam.allowHDR = rtLights && qual >= 1;
                if (cam.TryGetComponent<UniversalAdditionalCameraData>(out var camData))
                {
                    camData.renderShadows = hardShadows && qual >= 1;
                    // Avoid running fullscreen SMAA High on top of hardware MSAA (2x/4x).
                    if (urpMsaa > 1 || qual == 0)
                        camData.antialiasing = AntialiasingMode.None;
                    else if (camData.antialiasing == AntialiasingMode.SubpixelMorphologicalAntiAliasing)
                        camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                }
            }
        }

        if (Application.isPlaying && securityCameras != null && securityCameras.Count > 0)
            SecurityCameraThrottler.RegisterCameras(securityCameras);

        ApplyPerfectCulling(occlu);

        GraphicsDriverRendererSwitcher.ApplyIfReady();
    }

    private static void ApplyPerfectCulling(bool enabled)
    {
        if (enabled)
        {
            // Enable volumes before cameras so AllVolumes is populated when cameras subscribe.
            SetBehavioursEnabled<PerfectCullingVolume>(true);
            SetBehavioursEnabled<PerfectCullingCamera>(true);
        }
        else
        {
            SetBehavioursEnabled<PerfectCullingCamera>(false);
            SetBehavioursEnabled<PerfectCullingVolume>(false);
        }
    }

    private static void SetBehavioursEnabled<T>(bool enabled) where T : Behaviour
    {
        T[] behaviours = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < behaviours.Length; i++)
        {
            T behaviour = behaviours[i];
            if (behaviour != null && behaviour.enabled != enabled)
                behaviour.enabled = enabled;
        }
    }

    public static void ApplyAmbientGI(bool rtLights, bool isImpossibleDifficulty)
    {
        bool nightmare = GameSettingsKeys.IsNightmareActive();

        int sceneHandle = SceneManager.GetActiveScene().handle;
        if (!_fogSnapshots.TryGetValue(sceneHandle, out var fogSnap))
        {
            bool looksLikeBakedNightmareFog =
                RenderSettings.fog &&
                RenderSettings.fogMode == FogMode.ExponentialSquared &&
                RenderSettings.fogColor.r <= 0.14f &&
                RenderSettings.fogColor.g <= 0.04f &&
                RenderSettings.fogDensity >= 0.02f;

            fogSnap = new SceneFogSnapshot
            {
                Fog = looksLikeBakedNightmareFog ? false : RenderSettings.fog,
                FogMode = RenderSettings.fogMode,
                FogColor = looksLikeBakedNightmareFog ? new Color(0.5f, 0.5f, 0.5f, 1f) : RenderSettings.fogColor,
                FogDensity = looksLikeBakedNightmareFog ? 0.01f : RenderSettings.fogDensity,
                FogStartDistance = RenderSettings.fogStartDistance,
                FogEndDistance = RenderSettings.fogEndDistance,
                ReflectionIntensity = looksLikeBakedNightmareFog ? 1f : RenderSettings.reflectionIntensity
            };
            _fogSnapshots[sceneHandle] = fogSnap;
        }

        // Always provide non-black Trilight spherical-harmonics GI so dynamic / non-lightmapped
        // URP/Lit items (traps, nest, pickables, Granny, Grandpa) never collapse to black.
        // Static baked house surfaces (LIGHTMAP_ON) bypass SampleSH, so when Real-time Lights is OFF
        // the house keeps its exact baked look while dynamic objects sit near Unlit readability.
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientIntensity = nightmare ? 0.55f : 1f;
        RenderSettings.subtractiveShadowColor = nightmare
            ? new Color(0.06f, 0.03f, 0.04f, 1f)
            : (rtLights ? new Color(0.20f, 0.22f, 0.28f, 1f) : new Color(0.32f, 0.34f, 0.38f, 1f));

        Color baseEq = rtLights ? new Color(0.26f, 0.28f, 0.33f, 1f) : new Color(0.82f, 0.82f, 0.84f, 1f);
        Color topSky = rtLights ? new Color(0.36f, 0.42f, 0.52f, 1f) : new Color(0.92f, 0.94f, 0.98f, 1f);
        Color botGnd = rtLights ? new Color(0.14f, 0.14f, 0.16f, 1f) : new Color(0.68f, 0.68f, 0.72f, 1f);
        float topWeight = rtLights ? 0.20f : 0.32f;
        float botWeight = rtLights ? 0.09f : 0.12f;

        if (isImpossibleDifficulty)
        {
            float scale = rtLights ? 0.78f : 0.85f;
            baseEq *= scale;
            topSky *= scale;
            botGnd *= scale;
        }

        if (nightmare)
        {
            float nmScale = rtLights ? 0.32f : 0.24f;
            baseEq = new Color(baseEq.r * nmScale * 1.25f, baseEq.g * nmScale * 0.72f, baseEq.b * nmScale * 0.72f, 1f);
            topSky = new Color(topSky.r * nmScale * 1.20f, topSky.g * nmScale * 0.68f, topSky.b * nmScale * 0.68f, 1f);
            botGnd = new Color(botGnd.r * nmScale * 1.15f, botGnd.g * nmScale * 0.72f, botGnd.b * nmScale * 0.72f, 1f);

            bool isMenu = string.Equals(SceneManager.GetActiveScene().name, "Menu", System.StringComparison.OrdinalIgnoreCase);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.11f, 0.025f, 0.025f, 1f);
            RenderSettings.fogDensity = isMenu ? 0.016f : 0.022f;
            RenderSettings.reflectionIntensity = 0.28f;
        }
        else
        {
            RenderSettings.fog = fogSnap.Fog;
            RenderSettings.fogMode = fogSnap.FogMode;
            RenderSettings.fogColor = fogSnap.FogColor;
            RenderSettings.fogDensity = fogSnap.FogDensity;
            RenderSettings.fogStartDistance = fogSnap.FogStartDistance;
            RenderSettings.fogEndDistance = fogSnap.FogEndDistance;
            RenderSettings.reflectionIntensity = fogSnap.ReflectionIntensity;
        }

        RenderSettings.ambientSkyColor = topSky;
        RenderSettings.ambientEquatorColor = baseEq;
        RenderSettings.ambientGroundColor = botGnd;
        DynamicGI.UpdateEnvironment();

        // Explicitly write RenderSettings.ambientProbe AFTER DynamicGI.UpdateEnvironment() so baked
        // LightingData assets (which stored black 0,0,0 SH with m_RealtimeEnvironmentLighting=0)
        // cannot keep unity_SH* stuck at zero in Editor or Play Mode.
        var probe = new SphericalHarmonicsL2();
        probe.Clear();
        probe.AddAmbientLight(baseEq);
        probe.AddDirectionalLight(Vector3.up, topSky, topWeight);
        probe.AddDirectionalLight(Vector3.down, botGnd, botWeight);
        RenderSettings.ambientProbe = probe;
    }

    public static void ApplySceneLights(bool rtLights, int qualityTier, GameObject menuMoonLight = null)
    {
        if (menuMoonLight != null)
            menuMoonLight.SetActive(rtLights);

        Light[] allLights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var aliveIds = new HashSet<int>();
        for (int i = 0; i < allLights.Length; i++)
        {
            if (allLights[i] != null)
                aliveIds.Add(allLights[i].GetInstanceID());
        }

        var deadKeys = new List<int>();
        foreach (var k in _lightSnapshots.Keys)
        {
            if (!aliveIds.Contains(k))
                deadKeys.Add(k);
        }
        for (int i = 0; i < deadKeys.Count; i++)
            _lightSnapshots.Remove(deadKeys[i]);

        bool nightmare = GameSettingsKeys.IsNightmareActive();
        bool hardShadows = rtLights && GameSettingsKeys.GetBool(GameSettingsKeys.HardShadows, false);
        var culledPunctualLights = rtLights ? new List<RealtimeLightDistanceCuller.ManagedLightEntry>(48) : null;
        int windowProxied = 0;
        int windowDirect = 0;
        int moonApplied = 0;

        for (int i = 0; i < allLights.Length; i++)
        {
            Light l = allLights[i];
            if (l == null) continue;
            if (l.gameObject.name == "__RuntimeRealtimeProxy") continue;

            string goName = l.gameObject.name;
            bool isMoonLight = l.type == LightType.Directional ||
                               goName.IndexOf("MoonLight", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                               (menuMoonLight != null && l.transform.IsChildOf(menuMoonLight.transform));
            bool isWindowLight = goName.IndexOf("WindowLight", System.StringComparison.OrdinalIgnoreCase) >= 0;
            bool isSubwayLight = goName.IndexOf("LightSubway", System.StringComparison.OrdinalIgnoreCase) >= 0;
            bool isFlameLight = goName.IndexOf("FlameLight", System.StringComparison.OrdinalIgnoreCase) >= 0;
            bool isEnvSpotOrPoint = isWindowLight || isSubwayLight ||
                                    goName.IndexOf("LightPointTrain", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    goName.IndexOf("LightTrainSpot", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    goName.IndexOf("LightSubmarine", System.StringComparison.OrdinalIgnoreCase) >= 0;

            var rtChecker = l.GetComponentInParent<RealtimeChecker>(true);
            bool isCheckerManaged = rtChecker != null && rtChecker.offLightsViaToggle;
            bool isToggleableWorldLight = isMoonLight || isEnvSpotOrPoint || isCheckerManaged;

            int id = l.GetInstanceID();
            if (!_lightSnapshots.TryGetValue(id, out var snap))
            {
#if UNITY_EDITOR
                bool isNonRealtime = l.lightmapBakeType != LightmapBakeType.Realtime;
#else
                bool isNonRealtime = l.bakingOutput.lightmapBakeType != LightmapBakeType.Realtime;
#endif
                snap = new LightSnapshot
                {
                    WasNonRealtime = isNonRealtime,
                    Intensity = l.intensity,
                    Range = l.range,
                    SpotAngle = l.spotAngle,
                    InnerSpotAngle = l.innerSpotAngle,
                    Color = l.color,
                    Shadows = l.shadows,
                    InitiallyEnabled = l.enabled,
                    RuntimeLight = l
                };

                // Static map geometry already uses baked lightmaps, while dynamic items/props rely on runtime lights.
                // Lazy-create a build-safe runtime Light proxy ONLY when RealtimeLights is enabled so
                // turning RealtimeLights OFF incurs zero proxy allocation or runtime light overhead.
                if (rtLights && isNonRealtime && (isMoonLight || isWindowLight || isSubwayLight))
                    snap.ProxyLight = EnsureRealtimeProxy(l, snap, isMoonLight, isWindowLight, isSubwayLight);

                _lightSnapshots[id] = snap;
            }
            else if (rtLights && snap.ProxyLight == null && snap.WasNonRealtime && (isMoonLight || isWindowLight || isSubwayLight))
            {
                snap.ProxyLight = EnsureRealtimeProxy(l, snap, isMoonLight, isWindowLight, isSubwayLight);
                _lightSnapshots[id] = snap;
            }

            Light targetLight = snap.ProxyLight != null ? snap.ProxyLight : l;
            if (snap.ProxyLight != null)
            {
                // Disable the original Mixed light so it never double-lights or casts leftover soft shadows alongside the proxy.
                l.enabled = false;
                l.shadows = LightShadows.None;

                snap.ProxyLight.color = (nightmare && isMoonLight) ? new Color(0.50f, 0.18f, 0.18f, 1f) : snap.Color;
                snap.ProxyLight.gameObject.SetActive(rtLights && snap.InitiallyEnabled);
                snap.ProxyLight.enabled = rtLights && snap.InitiallyEnabled;
                if (rtLights)
                {
                    ApplyTargetLightSettings(snap.ProxyLight, l, snap, isMoonLight, isWindowLight, isSubwayLight, nightmare);
                    if (isWindowLight) windowProxied++;
                    else if (isMoonLight) moonApplied++;
                }
            }
            else if (isToggleableWorldLight)
            {
                l.enabled = rtLights && snap.InitiallyEnabled;
                if (isMoonLight)
                    l.color = nightmare ? new Color(0.50f, 0.18f, 0.18f, 1f) : snap.Color;
                if (rtLights && (isMoonLight || isWindowLight || isSubwayLight))
                {
                    ApplyTargetLightSettings(l, l, snap, isMoonLight, isWindowLight, isSubwayLight, nightmare);
                    if (isWindowLight) windowDirect++;
                    else if (isMoonLight) moonApplied++;
                }
                else if (rtLights && isEnvSpotOrPoint)
                {
                    l.intensity = snap.Intensity * (nightmare ? 0.65f : 1.6f);
                    l.range = snap.Range * (nightmare ? 0.9f : 1.25f);
                }
                else
                {
                    l.intensity = snap.Intensity * (nightmare ? 0.45f : 1f);
                    l.range = snap.Range;
                    if (l.type == LightType.Spot)
                    {
                        l.spotAngle = snap.SpotAngle;
                        l.innerSpotAngle = snap.InnerSpotAngle;
                    }
                }
            }
            else if (isFlameLight)
            {
                l.intensity = rtLights ? Mathf.Max(snap.Intensity * 15f, 16f) : snap.Intensity;
                l.range = rtLights ? Mathf.Max(snap.Range * 2.4f, 10f) : snap.Range;
            }

            // Shadow quality scaling per preset (0=VeryLow, 1=Low, 2=Medium, 3=High)
            // Keep 43 WindowLight cookies and 3 LightSubway point lights shadow-map-free at runtime
            // (their static shadows are already baked) so punctual shadow cubemaps/atlases never bottleneck the GPU.
            // Hard Shadows toggle enables dynamic Hard shadows when Real-time Lights is on; off skips dynamic shadow passes.
            if (!hardShadows || qualityTier == 0 || snap.Shadows == LightShadows.None || isWindowLight || isSubwayLight)
            {
                targetLight.shadows = LightShadows.None;
            }
            else if (qualityTier == 1 && !isMoonLight)
            {
                targetLight.shadows = LightShadows.None;
            }
            else
            {
                targetLight.shadows = LightShadows.Hard;
            }

            if (rtLights && (isWindowLight || isSubwayLight))
            {
                culledPunctualLights.Add(new RealtimeLightDistanceCuller.ManagedLightEntry
                {
                    Light = targetLight,
                    Position = l.transform.position,
                    TargetIntensity = targetLight.intensity,
                    ActiveInHierarchy = snap.InitiallyEnabled
                });
            }
        }

        float cullDist = qualityTier <= 1 ? 22f : 28f;
        RealtimeLightDistanceCuller.Configure(culledPunctualLights, rtLights, cullDist);
        Debug.Log($"[GraphicsSettingsManager] ApplySceneLights: rtLights={rtLights}, quality={qualityTier}, moon={moonApplied}, windows(proxied={windowProxied}, direct={windowDirect}), culledLights={(culledPunctualLights != null ? culledPunctualLights.Count : 0)}, cullDist={cullDist}");
    }

    private static Light EnsureRealtimeProxy(Light l, LightSnapshot snap, bool isMoonLight, bool isWindowLight, bool isSubwayLight)
    {
        Transform existingProxy = l.transform.Find("__RuntimeRealtimeProxy");
        GameObject proxyGo = existingProxy != null ? existingProxy.gameObject : new GameObject("__RuntimeRealtimeProxy");
        if (existingProxy == null)
            proxyGo.transform.SetParent(l.transform, false);

        if (!proxyGo.TryGetComponent<Light>(out var proxy))
            proxy = proxyGo.AddComponent<Light>();
        proxy.type = l.type;
        proxy.color = l.color;
        proxy.cookie = l.cookie;
        proxy.cullingMask = l.cullingMask;
        proxy.renderingLayerMask = l.renderingLayerMask == 0 ? 1 : l.renderingLayerMask;
        proxy.renderMode = l.renderMode;
        ApplyTargetLightSettings(proxy, l, snap, isMoonLight, isWindowLight, isSubwayLight, GameSettingsKeys.IsNightmareActive());
        return proxy;
    }

    private static void ApplyTargetLightSettings(Light target, Light source, LightSnapshot snap, bool isMoonLight, bool isWindowLight, bool isSubwayLight, bool nightmare)
    {
        float nmMul = nightmare ? 0.38f : 1f;
        target.range = (isWindowLight ? snap.Range * 0.92f : (isSubwayLight ? snap.Range * 1.25f : snap.Range)) * (nightmare ? 0.88f : 1f);
        if (target.type == LightType.Spot)
        {
            target.spotAngle = isWindowLight ? Mathf.Min(100f, snap.SpotAngle * 1.1f) : snap.SpotAngle;
            target.innerSpotAngle = Mathf.Max(snap.InnerSpotAngle, target.spotAngle * 0.72f);
        }
        target.intensity = (isMoonLight
            ? 1.0f
            : (isWindowLight ? Mathf.Clamp(snap.Intensity * 9.5f, 30f, 40f) : Mathf.Clamp(snap.Intensity * 1.45f, 36f, 48f))) * nmMul;
    }

    public static void ApplyPostProcessing(VolumeProfile preferredProfile)
    {
        Volume vol = Object.FindFirstObjectByType<Volume>();
        VolumeProfile activeProfile = preferredProfile != null ? preferredProfile : (vol != null ? vol.sharedProfile : null);

        bool masterEffects = GameSettingsKeys.GetBool("ImageEffects", true);
        bool cg = masterEffects && GameSettingsKeys.GetBool(GameSettingsKeys.EffectColorGrading, true);
        bool mb = masterEffects && GameSettingsKeys.GetBool(GameSettingsKeys.EffectMotionBlur, false);
        bool dof = masterEffects && GameSettingsKeys.GetBool(GameSettingsKeys.EffectDepthOfField, false);
        bool bloom = masterEffects && GameSettingsKeys.GetBool(GameSettingsKeys.EffectBloom, false);
        bool chase = masterEffects && GameSettingsKeys.GetBool(GameSettingsKeys.EffectChase, true);

        if (activeProfile != null)
        {
            if (activeProfile.TryGet<ColorAdjustments>(out var ca)) ca.active = cg;
            if (activeProfile.TryGet<Tonemapping>(out var tm)) tm.active = cg;
            if (activeProfile.TryGet<MotionBlur>(out var mblur)) mblur.active = mb;
            if (activeProfile.TryGet<DepthOfField>(out var depth)) depth.active = dof;
            if (activeProfile.TryGet<Bloom>(out var bl)) bl.active = bloom;
            if (activeProfile.TryGet<ChromaticAberration>(out var chr)) chr.active = chase;
        }
    }
}
