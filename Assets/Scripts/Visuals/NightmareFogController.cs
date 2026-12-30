using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Ensures Nightmare/Fogs uses volumetric shader sky domes (no ParticleSystems)
/// with occlusion culling disabled so the crimson storm sky renders reliably.
/// </summary>
public static class NightmareFogController
{
    private const string SkyShaderName = "Granny3OSP/NightmareFog";
    private const string SkyDomeName = "NightmareFog_SkyDome";
    private const string AirVeilName = "NightmareFog_AirVeil";

    public static void EnsureNightmareFogs(GameObject nightmareRoot)
    {
        if (nightmareRoot == null)
            return;

        Transform fogsRoot = nightmareRoot.transform.Find("Fogs");
        if (fogsRoot == null)
            return;

        // Disable occlusion culling on any pre-configured dome renderers from Scene.unity.
        bool hasSkyDome = false;
        bool hasAirVeil = false;
        for (int i = fogsRoot.childCount - 1; i >= 0; i--)
        {
            Transform child = fogsRoot.GetChild(i);
            if (child.name == SkyDomeName && child.GetComponent<MeshRenderer>() != null)
            {
                hasSkyDome = true;
                ConfigureRendererFlags(child.GetComponent<MeshRenderer>());
                continue;
            }
            if (child.name == AirVeilName && child.GetComponent<MeshRenderer>() != null)
            {
                hasAirVeil = true;
                ConfigureRendererFlags(child.GetComponent<MeshRenderer>());
                continue;
            }

            if (child.GetComponent<ParticleSystem>() != null)
                Object.Destroy(child.gameObject);
        }

        if (hasSkyDome && hasAirVeil)
            return;

        Shader fogShader = Shader.Find(SkyShaderName);
        if (fogShader == null)
            return;

        Texture2D noiseTex = FindExistingCloudTexture();

        if (!hasSkyDome)
        {
            Material skyMat = BuildRuntimeMaterial("NightmareFog_Runtime", fogShader, noiseTex, isAirVeil: false);
            CreateDomeChild(
                fogsRoot,
                SkyDomeName,
                new Vector3(8f, 2f, 16f),
                new Vector3(150f, 100f, 150f),
                skyMat);
        }

        if (!hasAirVeil)
        {
            Material veilMat = BuildRuntimeMaterial("NightmareFogAirVeil_Runtime", fogShader, noiseTex, isAirVeil: true);
            CreateDomeChild(
                fogsRoot,
                AirVeilName,
                new Vector3(8f, 6.5f, 16f),
                new Vector3(96f, 44f, 96f),
                veilMat);
        }
    }

    private static void CreateDomeChild(
        Transform parent,
        string objectName,
        Vector3 worldPosition,
        Vector3 worldScale,
        Material mat)
    {
        GameObject dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dome.name = objectName;

        Collider col = dome.GetComponent<Collider>();
        if (col != null)
            Object.Destroy(col);

        dome.transform.SetParent(parent, worldPositionStays: false);
        dome.transform.position = worldPosition;
        dome.transform.rotation = Quaternion.identity;

        Vector3 parentLossy = parent.lossyScale;
        dome.transform.localScale = new Vector3(
            parentLossy.x != 0f ? worldScale.x / parentLossy.x : worldScale.x,
            parentLossy.y != 0f ? worldScale.y / parentLossy.y : worldScale.y,
            parentLossy.z != 0f ? worldScale.z / parentLossy.z : worldScale.z);

        MeshRenderer mr = dome.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sharedMaterial = mat;
            ConfigureRendererFlags(mr);
        }
    }

    private static void ConfigureRendererFlags(MeshRenderer mr)
    {
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = LightProbeUsage.Off;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        mr.allowOcclusionWhenDynamic = false;
    }

    private static Texture2D FindExistingCloudTexture()
    {
        Texture2D[] textures = Resources.FindObjectsOfTypeAll<Texture2D>();
        for (int i = 0; i < textures.Length; i++)
        {
            if (textures[i] != null && textures[i].name == "clouds 1")
                return textures[i];
        }
        return CreateFallbackCloudNoiseTexture();
    }

    private static Texture2D CreateFallbackCloudNoiseTexture()
    {
        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.R8, mipChain: false)
        {
            name = "NightmareFog_FallbackNoise",
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Bilinear
        };

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Seamless periodic value blend via 2D torus-mapped Perlin coordinates.
                float u = x / (float)size;
                float v = y / (float)size;
                float angleX = u * Mathf.PI * 2f;
                float angleY = v * Mathf.PI * 2f;
                float n1 = Mathf.PerlinNoise(Mathf.Cos(angleX) * 1.8f + 5.2f, Mathf.Sin(angleY) * 1.8f + 3.1f);
                float n2 = Mathf.PerlinNoise(Mathf.Sin(angleX) * 3.6f + 11.7f, Mathf.Cos(angleY) * 3.6f + 7.4f);
                float val = Mathf.Clamp01(n1 * 0.65f + n2 * 0.35f);
                pixels[y * size + x] = new Color(val, val, val, 1f);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return tex;
    }

    private static Material BuildRuntimeMaterial(string matName, Shader shader, Texture2D noiseTex, bool isAirVeil)
    {
        Material mat = new Material(shader)
        {
            name = matName,
            renderQueue = isAirVeil ? 2980 : 2970
        };

        if (noiseTex != null)
            mat.SetTexture("_NoiseTex", noiseTex);

        mat.SetFloat("_Cull", (float)CullMode.Front);
        mat.SetColor("_Color", Color.white);
        mat.SetFloat("_SceneFogInfluence", 0f);
        mat.SetFloat("_SoftIntersectionDist", 4f);

        if (isAirVeil)
        {
            mat.SetColor("_HighlightColor", new Color(0.72f, 0.022f, 0.018f, 1f));
            mat.SetColor("_MidColor", new Color(0.40f, 0.010f, 0.010f, 1f));
            mat.SetColor("_ShadowColor", new Color(0.075f, 0.003f, 0.004f, 1f));
            mat.SetColor("_HorizonTint", new Color(0.74f, 0.022f, 0.016f, 1f));
            mat.SetFloat("_HorizonGlowStrength", 0.45f);
            mat.SetFloat("_Opacity", 0.32f);
            mat.SetFloat("_CloudCoverage", 0.34f);
            mat.SetFloat("_DensityContrast", 1.25f);
            mat.SetFloat("_SelfShadowStrength", 0.65f);
            mat.SetFloat("_HorizonFlatten", 0.32f);
            mat.SetFloat("_CloudScale", 2.05f);
            mat.SetVector("_DriftSpeed", new Vector4(-0.028f, 0.019f, 0.021f, -0.015f));
            mat.SetFloat("_SwirlSpeed", 0.28f);
            mat.SetFloat("_SwirlStrength", 0.32f);
            mat.SetFloat("_MaxCameraDistance", 72f);
            mat.SetFloat("_MinWorldY", 6.5f);
            mat.SetFloat("_FloorFadeRange", 4.5f);
        }
        else
        {
            mat.SetColor("_HighlightColor", new Color(0.66f, 0.018f, 0.018f, 1f));
            mat.SetColor("_MidColor", new Color(0.36f, 0.008f, 0.008f, 1f));
            mat.SetColor("_ShadowColor", new Color(0.055f, 0.002f, 0.003f, 1f));
            mat.SetColor("_HorizonTint", new Color(0.68f, 0.018f, 0.015f, 1f));
            mat.SetFloat("_HorizonGlowStrength", 0.78f);
            mat.SetFloat("_Opacity", 0.82f);
            mat.SetFloat("_CloudCoverage", 0.24f);
            mat.SetFloat("_DensityContrast", 1.15f);
            mat.SetFloat("_SelfShadowStrength", 0.78f);
            mat.SetFloat("_HorizonFlatten", 0.26f);
            mat.SetFloat("_CloudScale", 1.45f);
            mat.SetVector("_DriftSpeed", new Vector4(0.022f, 0.014f, -0.016f, 0.019f));
            mat.SetFloat("_SwirlSpeed", 0.20f);
            mat.SetFloat("_SwirlStrength", 0.26f);
            mat.SetFloat("_MaxCameraDistance", 76f);
            mat.SetFloat("_MinWorldY", -20f);
            mat.SetFloat("_FloorFadeRange", 5f);
        }

        return mat;
    }
}
