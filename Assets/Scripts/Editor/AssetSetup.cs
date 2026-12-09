// ---------------------------------------------------------------------------
//  AssetSetup.cs  (Editor only)
//
//  Puts every generated PNG and WAV on the import settings the game wants:
//  sprites at 128 pixels per unit with no compression and no mip maps (crisp,
//  no dark halos around the cut-out art), and audio as uncompressed PCM so the
//  ambient loop does not click.
//
//  It runs itself once when the project is opened and can be re-run from
//  KittyZoo → 修正美术与音频导入设置.
// ---------------------------------------------------------------------------
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace KittyZoo
{
    public static class AssetSetup
    {
        const string ArtFolder = "Assets/Resources/Art";
        const string AudioFolder = "Assets/Resources/Audio";

        /// <summary>Runs on every editor load.  It only touches assets that are not
        /// already on the right settings, so dropping new art into the project just
        /// works instead of silently importing as a 3D texture.</summary>
        [InitializeOnLoadMethod]
        static void AutoRun()
        {
            Apply(false);
        }

        [MenuItem("KittyZoo/修正美术与音频导入设置", false, 5)]
        public static void ApplyFromMenu()
        {
            Apply(true);
        }

        public static void Apply(bool verbose)
        {
            int textures = FixTextures();
            int clips = FixAudio();
            if (verbose)
            {
                Debug.Log("[KittyZoo] 导入设置已修正：贴图 " + textures + " 张，音频 " + clips + " 个。");
            }
        }

        static int FixTextures()
        {
            if (!AssetDatabase.IsValidFolder(ArtFolder)) return 0;
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtFolder });
            int count = 0;
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    dirty = true;
                }
                if (!Mathf.Approximately(importer.spritePixelsPerUnit, GameConfig.PixelsPerUnit))
                {
                    importer.spritePixelsPerUnit = GameConfig.PixelsPerUnit;
                    dirty = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }
                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    dirty = true;
                }
                if (importer.filterMode != FilterMode.Bilinear)
                {
                    importer.filterMode = FilterMode.Bilinear;
                    dirty = true;
                }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    dirty = true;
                }

                if (dirty)
                {
                    importer.SaveAndReimport();
                    count++;
                }
            }
            return count;
        }

        static int FixAudio()
        {
            if (!AssetDatabase.IsValidFolder(AudioFolder)) return 0;
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioFolder });
            int count = 0;
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;

                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                bool dirty = false;
                if (settings.compressionFormat != AudioCompressionFormat.PCM)
                {
                    settings.compressionFormat = AudioCompressionFormat.PCM;
                    dirty = true;
                }
                if (settings.loadType != AudioClipLoadType.DecompressOnLoad)
                {
                    settings.loadType = AudioClipLoadType.DecompressOnLoad;
                    dirty = true;
                }
                if (!settings.preloadAudioData)
                {
                    settings.preloadAudioData = true;
                    dirty = true;
                }
                if (dirty)
                {
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                    count++;
                }
            }
            return count;
        }
    }
}
#endif
