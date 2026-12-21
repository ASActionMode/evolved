using UnityEditor;
using UnityEngine;

public class Texture2DCrunchBulkSetup
{
    private const int CrunchQuality = 70;

    [MenuItem("Tools/Textures/Apply Crunch To Texture2D")]
    private static void ApplyToAllTexture2D()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" });
        int updated = 0;

        try
        {
            AssetDatabase.StartAssetEditing();
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null || importer.textureType == TextureImporterType.Sprite)
                    continue;

                EditorUtility.DisplayProgressBar(
                    "Texture2D Crunch Override",
                    path,
                    (float)i / guids.Length
                );

                TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
                android.overridden = true;
                android.crunchedCompression = true;
                android.compressionQuality = CrunchQuality;
                android.format = TextureImporterFormat.ETC2_RGBA8Crunched;
                importer.SetPlatformTextureSettings(android);

                TextureImporterPlatformSettings standalone = importer.GetPlatformTextureSettings("Standalone");
                standalone.overridden = true;
                standalone.crunchedCompression = true;
                standalone.compressionQuality = CrunchQuality;
                standalone.format = TextureImporterFormat.DXT5Crunched;
                importer.SetPlatformTextureSettings(standalone);

                importer.SaveAndReimport();
                updated++;
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            EditorUtility.ClearProgressBar();
        }

        Debug.Log($"Updated Android and Standalone Crunch settings on {updated} Texture2D assets.");
    }
}
