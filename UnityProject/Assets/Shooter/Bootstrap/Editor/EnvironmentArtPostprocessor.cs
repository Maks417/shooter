#nullable enable
using System;
using UnityEditor;

namespace Shooter.Build
{
    /// <summary>
    /// ADR-135: import settings for the licensed CC0 environment art under Assets/Shooter/Art/Environment are code, so the
    /// committed .meta files are reproducible.
    /// <list type="bullet">
    /// <item>Surface colour: sRGB, BC7 (high-quality compressed), 1024 px, mip-mapped, repeat, trilinear.</item>
    /// <item>OpenGL normal maps: normal-map import (BC5 on desktop).</item>
    /// <item>Occlusion, roughness, metalness: linear greyscale, compressed.</item>
    /// <item>HDRI skies: lat-long cylindrical cubemaps, 512 px faces, BC6H, glossy (specular) convolution in the mips
    /// so they also serve as the reflection environment.</item>
    /// </list>
    /// </summary>
    public sealed class EnvironmentArtPostprocessor : AssetPostprocessor
    {
        public const string Root = "Assets/Shooter/Art/Environment/";
        public const int SurfaceMaxSize = 1024;
        public const int SkyFaceSize = 512;
        public override uint GetVersion() => 1;

        private static bool Owned(string path) => path.Replace('\\', '/').StartsWith(Root, StringComparison.Ordinal);

        private void OnPreprocessTexture()
        {
            if (!Owned(assetPath) || assetImporter is not TextureImporter importer) return;
            string path = assetPath.Replace('\\', '/');
            importer.isReadable = false;
            importer.streamingMipmaps = false;
            importer.mipmapEnabled = true;
            importer.npotScale = TextureImporterNPOTScale.ToNearest;
            if (path.EndsWith(".hdr", StringComparison.OrdinalIgnoreCase))
            {
                importer.textureType = TextureImporterType.Default;
                importer.textureShape = TextureImporterShape.TextureCube;
                importer.generateCubemap = TextureImporterGenerateCubemap.Cylindrical;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.cubemapConvolution = TextureImporterCubemapConvolution.Specular;
                importer.SetTextureSettings(settings);
                importer.sRGBTexture = false;
                importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
                importer.filterMode = UnityEngine.FilterMode.Trilinear;
                importer.maxTextureSize = SkyFaceSize;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                var platform = importer.GetDefaultPlatformTextureSettings();
                platform.format = TextureImporterFormat.BC6H;
                platform.maxTextureSize = SkyFaceSize;
                importer.SetPlatformTextureSettings(platform);
                return;
            }
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.wrapMode = UnityEngine.TextureWrapMode.Repeat;
            importer.filterMode = UnityEngine.FilterMode.Trilinear;
            importer.anisoLevel = 8;
            importer.maxTextureSize = SurfaceMaxSize;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.alphaSource = TextureImporterAlphaSource.None;
            if (path.EndsWith("_NormalGL.jpg", StringComparison.Ordinal))
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.sRGBTexture = false;
                return;
            }
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = path.EndsWith("_Color.jpg", StringComparison.Ordinal);
        }
    }
}
