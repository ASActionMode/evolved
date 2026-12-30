using UnityEngine;

public class Texture_Changing : MonoBehaviour
{
    public Material Material;
    public Texture Default;
    public Texture DefaultNM;

    private bool? _lastNm;

    private void Awake()
    {
        ApplyTexture(force: true);
    }

    private void Start()
    {
        ApplyTexture(force: true);
    }

    private void OnEnable()
    {
        ApplyTexture(force: true);
    }

    private void Update()
    {
        bool nm = GameSettingsKeys.IsNightmareActive();
        if (!_lastNm.HasValue || _lastNm.Value != nm)
            ApplyTexture(force: true);
    }

    public static void RefreshAll()
    {
        var all = FindObjectsByType<Texture_Changing>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var tc in all)
        {
            if (tc != null) tc.ApplyTexture(force: true);
        }
    }

    public void ApplyTexture(bool force = false)
    {
        bool nm = GameSettingsKeys.IsNightmareActive();
        if (!force && _lastNm.HasValue && _lastNm.Value == nm) return;
        _lastNm = nm;

        if (Material == null) return;
        Texture tex = nm && DefaultNM != null ? DefaultNM : Default;
        if (tex != null)
        {
            Material.mainTexture = tex;
            if (Material.HasProperty("_BaseMap"))
                Material.SetTexture("_BaseMap", tex);
            if (Material.HasProperty("_MainTex"))
                Material.SetTexture("_MainTex", tex);
            if (Material.HasProperty("_EmissionMap") && Material.GetTexture("_EmissionMap") != null)
                Material.SetTexture("_EmissionMap", tex);
        }
    }
}
