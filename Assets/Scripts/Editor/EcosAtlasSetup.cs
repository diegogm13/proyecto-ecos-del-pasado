using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Ecos.EditorTools
{
    /// <summary>
    /// Optimización (criterio AU): agrupa los sprites en Sprite Atlas V2 para que personajes, enemigos,
    /// objetos del mundo y tiles compartan textura. Con una sola textura por grupo, el SRP Batcher del
    /// Renderer 2D puede dibujar muchos sprites seguidos sin cambiar de material/textura (menos SetPass).
    /// </summary>
    public static class EcosAtlasSetup
    {
        private const string Folder = "Assets/Art/Atlas";

        private static readonly (string name, string[] folders)[] Atlases =
        {
            ("Atlas_Personajes", new[] { "Assets/Art/Sprites/Characters", "Assets/Art/Sprites/Enemies", "Assets/Art/Sprites/FX" }),
            ("Atlas_Mundo", new[] { "Assets/Art/Sprites/World", "Assets/Art/Tiles" }),
        };

        public static void CreateAll()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Art", "Atlas");

            foreach (var (name, folders) in Atlases)
            {
                string path = $"{Folder}/{name}.spriteatlasv2";
                var atlas = new SpriteAtlasAsset();
                foreach (string f in folders)
                {
                    Object folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(f);
                    if (folder != null) atlas.Add(new[] { folder });
                }
                SpriteAtlasAsset.Save(atlas, path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

                // Pixel art: sin filtrado, sin mipmaps, sin compresión y con relleno de 2 px para evitar sangrado.
                if (AssetImporter.GetAtPath(path) is SpriteAtlasImporter importer)
                {
                    importer.includeInBuild = true;
                    importer.packingSettings = new SpriteAtlasPackingSettings
                    {
                        enableRotation = false,
                        enableTightPacking = false,
                        enableAlphaDilation = false,
                        padding = 2,
                        blockOffset = 1,
                    };
                    importer.textureSettings = new SpriteAtlasTextureSettings
                    {
                        filterMode = FilterMode.Point,
                        generateMipMaps = false,
                        readable = false,
                        sRGB = true,
                    };
                    TextureImporterPlatformSettings platform = importer.GetPlatformSettings("DefaultTexturePlatform");
                    platform.textureCompression = TextureImporterCompression.Uncompressed;
                    platform.maxTextureSize = 2048;
                    importer.SetPlatformSettings(platform);
                    importer.SaveAndReimport();
                }
            }

            SpriteAtlasUtility.PackAllAtlases(EditorUserBuildSettings.activeBuildTarget);
            Debug.Log("[Ecos] Sprite Atlas creados: " + Atlases.Length);
        }
    }
}
