#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace HoopQuest.EditorTools
{
    /// <summary>Ajustes de importación de audio: música comprimida en memoria (bucle sin cortes), SFX descomprimidos al cargar.</summary>
    public class HoopAudioPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.Contains("/Audio/")) return;
            var imp = (AudioImporter)assetImporter;
            var s = imp.defaultSampleSettings;
            bool music = p.Contains("/Audio/Music/");
            s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.6f : 0.8f;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            s.preloadAudioData = true;
            imp.defaultSampleSettings = s;
            imp.forceToMono = false;

            imp.loadInBackground = false;
        }

        [MenuItem("Kanboku Five/Audio/Reimportar audio")]
        public static void Reimport()
        {
            AssetDatabase.ImportAsset("Assets/Resources/Audio", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            Debug.Log("[Audio] Reimportado Assets/Resources/Audio");
        }
    }
}
#endif
