#if UNITY_EDITOR
using UnityEditor;

namespace HoopQuest.EditorTools
{
    /// <summary>Los iconos de elementos son pixel art: sin filtrado, sin compresión y sin mipmaps.</summary>
    public class ElementIconImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/ElementIcons/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 16;
            ti.filterMode = UnityEngine.FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
        }
    }
}
#endif
