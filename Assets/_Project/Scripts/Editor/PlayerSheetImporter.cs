#if UNITY_EDITOR
using UnityEditor;

namespace HoopQuest.EditorTools
{
    /// <summary>Los spritesheets de personajes (Resources/PlayerSheets) son pixel art: sin filtrado, sin compresión, legibles desde código.</summary>
    public class PlayerSheetImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/PlayerSheets/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.isReadable = true;
            ti.filterMode = UnityEngine.FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 4096;   // Ryu: 252 x 2160
        }
    }
}
#endif
