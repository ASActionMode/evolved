using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Manages Nightmare/Fogs exclusively: preserves the 9 NightmareFog GameObjects,
/// strips any legacy ParticleSystem components from them, converts them to lightweight
/// playable-area shader mist planes if needed, and disables Fogs when Nightmare is off.
/// </summary>
public static class NightmareFogController
{
    private const string FogShaderName = "Granny3OSP/NightmareFog";
    private static Mesh _planeMesh;

    public static void EnsureNightmareFogs(GameObject nightmareRoot, bool nightmareActive)
    {
        if (nightmareRoot == null)
            return;

        Transform fogsRoot = nightmareRoot.transform.Find("Fogs");
        if (fogsRoot == null)
            return;

        Material runtimeFallbackMat = null;

        for (int i = 0; i < fogsRoot.childCount; i++)
        {
            Transform child = fogsRoot.GetChild(i);
            bool convertedFromParticle = false;

            ParticleSystem ps = child.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                ParticleSystemRenderer psr = child.GetComponent<ParticleSystemRenderer>();
                if (psr != null) Object.Destroy(psr);
                Object.Destroy(ps);
                convertedFromParticle = true;
            }

            if (convertedFromParticle)
            {
                Vector3 lp = child.localPosition;
                child.localRotation = Quaternion.Euler(90f, 0f, 0f);
                child.localPosition = new Vector3(lp.x, 3.0f + (i % 3) * 0.6f, lp.z);
                child.localScale = new Vector3(2.8f, 1f, 1.2f);

                MeshFilter mf = child.GetComponent<MeshFilter>();
                if (mf == null) mf = child.gameObject.AddComponent<MeshFilter>();
                mf.sharedMesh = GetBuiltInPlaneMesh();

                MeshRenderer newMr = child.GetComponent<MeshRenderer>();
                if (newMr == null) newMr = child.gameObject.AddComponent<MeshRenderer>();

                if (runtimeFallbackMat == null)
                    runtimeFallbackMat = BuildRuntimeMistMaterial();
                if (runtimeFallbackMat != null)
                    newMr.sharedMaterial = runtimeFallbackMat;

                ConfigureRendererFlags(newMr);
            }
            else
            {
                MeshRenderer mr = child.GetComponent<MeshRenderer>();
                if (mr != null)
                    ConfigureRendererFlags(mr);
            }

            child.gameObject.SetActive(nightmareActive);
        }

        fogsRoot.gameObject.SetActive(nightmareActive);
        if (nightmareRoot.activeSelf != nightmareActive)
            nightmareRoot.SetActive(nightmareActive);
    }

    private static Mesh GetBuiltInPlaneMesh()
    {
        if (_planeMesh != null)
            return _planeMesh;

        GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Plane);
        MeshFilter mf = temp.GetComponent<MeshFilter>();
        if (mf != null)
            _planeMesh = mf.sharedMesh;
        Object.Destroy(temp);
        return _planeMesh;
    }

    private static void ConfigureRendererFlags(MeshRenderer mr)
    {
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = LightProbeUsage.Off;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        mr.allowOcclusionWhenDynamic = false;
    }

    private static Material BuildRuntimeMistMaterial()
    {
        Shader shader = Shader.Find(FogShaderName);
        if (shader == null)
            return null;

        Texture2D noiseTex = FindExistingCloudTexture();
        Material mat = new Material(shader)
        {
            name = "NightmareFog_Runtime",
            renderQueue = 3000
        };

        if (noiseTex != null)
            mat.SetTexture("_NoiseTex", noiseTex);

        mat.SetFloat("_Cull", (float)CullMode.Off);
        mat.SetColor("_Color", new Color(0.56f, 0.15f, 0.15f, 1f));
        mat.SetColor("_Tint", new Color(0.32f, 0.075f, 0.075f, 1f));
        mat.SetFloat("_Opacity", 0.26f);
        mat.SetFloat("_Coverage", 0.26f);
        mat.SetFloat("_Contrast", 1.05f);
        mat.SetVector("_TileScaleA", new Vector4(1.15f, 0.85f, 0f, 0f));
        mat.SetVector("_TileScaleB", new Vector4(1.85f, 1.35f, 0f, 0f));
        mat.SetVector("_DriftSpeed", new Vector4(0.014f, 0.022f, -0.010f, 0.032f));
        mat.SetFloat("_SoftIntersectionDist", 2f);
        mat.SetFloat("_NearFadeStart", 2.2f);
        mat.SetFloat("_NearFadeEnd", 6f);
        mat.SetFloat("_FarFadeStart", 38f);
        mat.SetFloat("_FarFadeEnd", 78f);
        mat.SetFloat("_SceneFogInfluence", 0.30f);

        return mat;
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
}
