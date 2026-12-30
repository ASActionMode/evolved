using UnityEngine;

public class ToggleOn_CertainColor : MonoBehaviour
{
    public string ItemColoredPref;
    public int PrefIntSpecific = 1;
    public string SpecificNameForColorPref;
    public Material slingshotMat;
    public Texture2D textureApplied;
    public bool allowNM;
    public Texture2D nightmareTexture;

    private void Start()
    {
        ApplyIfActive();
    }

    private void OnEnable()
    {
        ApplyIfActive();
    }

    public static void RefreshAll()
    {
        var all = FindObjectsByType<ToggleOn_CertainColor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var item in all)
        {
            if (item != null) item.ApplyIfActive();
        }
    }

    public void ApplyIfActive()
    {
        if (slingshotMat == null) return;
        string active = PlayerPrefs.GetString(GameSettingsKeys.ActiveSkin, "Default");
        if (!string.IsNullOrEmpty(SpecificNameForColorPref) && SpecificNameForColorPref.Contains(active))
        {
            bool nm = allowNM && GameSettingsKeys.IsNightmareActive();
            Texture2D tex = nm && nightmareTexture != null ? nightmareTexture : textureApplied;
            if (tex != null)
            {
                slingshotMat.mainTexture = tex;
                if (slingshotMat.HasProperty("_BaseMap")) slingshotMat.SetTexture("_BaseMap", tex);
                if (slingshotMat.HasProperty("_MainTex")) slingshotMat.SetTexture("_MainTex", tex);
            }
        }
    }
}
