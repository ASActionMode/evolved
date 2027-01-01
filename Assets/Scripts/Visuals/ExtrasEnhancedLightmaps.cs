using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Restores baked directional lightmap bindings extracted from ExportedProject onto Extras_Enhanced
/// renderers in both Editor Scene View and Play Mode without replacing the main scene's LightingData.
/// </summary>
[ExecuteAlways]
public class ExtrasEnhancedLightmaps : MonoBehaviour
{
    [Serializable]
    public struct LightmapPair
    {
        public Texture2D colorMap;
        public Texture2D dirMap;
    }

    [Serializable]
    public struct RendererLightmapEntry
    {
        public Renderer target;
        public int lightmapSlot;
        public Vector4 scaleOffset;
    }

    [SerializeField] private LightmapPair[] lightmaps = Array.Empty<LightmapPair>();
    [SerializeField] private RendererLightmapEntry[] entries = Array.Empty<RendererLightmapEntry>();

    private void Awake()
    {
        Apply();
    }

    private void OnEnable()
    {
        Apply();
    }

    public void Apply()
    {
        if (lightmaps == null || lightmaps.Length == 0 || entries == null || entries.Length == 0)
            return;

        LightmapData[] current = LightmapSettings.lightmaps;
        var list = current != null ? new List<LightmapData>(current) : new List<LightmapData>();
        int[] slotToGlobal = new int[lightmaps.Length];
        bool added = false;

        for (int i = 0; i < lightmaps.Length; i++)
        {
            Texture2D col = lightmaps[i].colorMap;
            if (col == null)
            {
                slotToGlobal[i] = -1;
                continue;
            }

            int foundIdx = -1;
            for (int j = 0; j < list.Count; j++)
            {
                if (list[j].lightmapColor == col)
                {
                    foundIdx = j;
                    break;
                }
            }

            if (foundIdx < 0)
            {
                foundIdx = list.Count;
                list.Add(new LightmapData
                {
                    lightmapColor = col,
                    lightmapDir = lightmaps[i].dirMap
                });
                added = true;
            }

            slotToGlobal[i] = foundIdx;
        }

        if (added)
        {
            if (current == null || current.Length == 0)
                LightmapSettings.lightmapsMode = LightmapsMode.CombinedDirectional;
            LightmapSettings.lightmaps = list.ToArray();
        }

        for (int i = 0; i < entries.Length; i++)
        {
            Renderer r = entries[i].target;
            int slot = entries[i].lightmapSlot;
            if (r == null || slot < 0 || slot >= slotToGlobal.Length)
                continue;

            int globalIdx = slotToGlobal[slot];
            if (globalIdx < 0)
                continue;

            if (r.lightmapIndex != globalIdx)
                r.lightmapIndex = globalIdx;
            if (r.lightmapScaleOffset != entries[i].scaleOffset)
                r.lightmapScaleOffset = entries[i].scaleOffset;
        }
    }
}
