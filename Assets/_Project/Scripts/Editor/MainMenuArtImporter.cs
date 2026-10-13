#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace HoopQuest.EditorTools
{
    /// <summary>
    /// Ajusta automáticamente los sprites de Resources/UI/MainMenu (tipo Sprite, sin mipmaps, 9-slice en botones y paneles).
    /// Se aplica en el importado, así Resources.Load&lt;Sprite&gt; funciona sin pasos manuales.
    /// </summary>
    public class MainMenuArtImporter : AssetPostprocessor
    {
        private const string Folder = "Resources/UI/MainMenu/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.Contains(Folder)) return;
            var ti = (TextureImporter)assetImporter;
            string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100f;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 4096;
            ti.textureCompression = TextureImporterCompression.Uncompressed;

            // borders (left, bottom, right, top)
            Vector4 b = Vector4.zero;
            if (n == "ui_btn_normal" || n == "ui_btn_selected" || n == "ui_btn_disabled") b = new Vector4(30, 24, 30, 24);
            else if (n == "ui_btn_glow") b = new Vector4(60, 60, 60, 60);
            else if (n == "ui_panel") b = new Vector4(44, 44, 44, 44);
            else if (n == "ui_tab") b = new Vector4(26, 20, 26, 20);
            ti.spriteBorder = b;
        }
    }
}
#endif
