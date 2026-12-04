#nullable enable
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Shooter.Build
{
    /// <summary>
    /// ADR-135: import settings for the licensed CC0 environment art under Assets/Shooter/Art/Environment are code, so the
    /// committed .meta files are reproducible.
    /// <list type="bullet">
    /// <item>Surface colour: sRGB, BC7 (high-quality compressed), 1024 px, mip-mapped, repeat, trilinear.</item>
    /// <item>OpenGL normal maps: normal-map import (BC5 on desktop).</item>
    /// <item>ADR-139: each set's roughness file imports as its packed URP Lit mask (R metallic, G occlusion,
    /// A smoothness = 1 - roughness; BC7). The packer reads the set's pinned occlusion and metalness files from disk, so
    /// the pinned sources stay unchanged; those two import as 32 px placeholders the player never loads.</item>
    /// <item>ADR-139: surface textures join the <see cref="MipmapLimitGroup"/> mipmap limit group (512 px on Low).</item>
    /// <item>HDRI skies: lat-long cylindrical cubemaps, 512 px faces, BC6H, glossy (specular) convolution in the mips
    /// so they also serve as the reflection environment.</item>
    /// </list>
    /// </summary>
    public sealed class EnvironmentArtPostprocessor : AssetPostprocessor
    {
        public const string Root = "Assets/Shooter/Art/Environment/";
        public const int SurfaceMaxSize = 1024;
        public const int SkyFaceSize = 512;
        /// <summary>Import size of the occlusion and metalness files, which only the mask packer reads (from disk).</summary>
        public const int PackedSourcePlaceholderSize = 32;
        /// <summary>ADR-139: texture mipmap limit group of the licensed surfaces (limits per tier in ShooterBuild).</summary>
        public const string MipmapLimitGroup = "EnvironmentArt";
        public override uint GetVersion() => 2;

        private static bool Owned(string path) => path.Replace('\\', '/').StartsWith(Root, StringComparison.Ordinal);
        private static bool IsMask(string path) => path.EndsWith("_Roughness.jpg", StringComparison.Ordinal);
        private static bool IsPackedSource(string path) =>
            path.EndsWith("_AmbientOcclusion.jpg", StringComparison.Ordinal) || path.EndsWith("_Metalness.jpg", StringComparison.Ordinal);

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
                importer.mipmapLimitGroupName = "";
                var platform = importer.GetDefaultPlatformTextureSettings();
                platform.format = TextureImporterFormat.BC6H;
                platform.maxTextureSize = SkyFaceSize;
                importer.SetPlatformTextureSettings(platform);
                return;
            }
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.wrapMode = UnityEngine.TextureWrapMode.Repeat;
            importer.filterMode = UnityEngine.FilterMode.Trilinear;
            // The import default; ProductMapView sets the tier's level at runtime (ADR-139).
            importer.anisoLevel = 2;
            importer.maxTextureSize = IsPackedSource(path) ? PackedSourcePlaceholderSize : SurfaceMaxSize;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.ignoreMipmapLimit = false;
            importer.mipmapLimitGroupName = MipmapLimitGroup;
            var surfacePlatform = importer.GetDefaultPlatformTextureSettings();
            surfacePlatform.maxTextureSize = importer.maxTextureSize;
            surfacePlatform.format = TextureImporterFormat.Automatic;
            if (path.EndsWith("_NormalGL.jpg", StringComparison.Ordinal))
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.sRGBTexture = false;
                importer.SetPlatformTextureSettings(surfacePlatform);
                return;
            }
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = path.EndsWith("_Color.jpg", StringComparison.Ordinal);
            if (IsMask(path))
            {
                // Smoothness rides in alpha, so the packed mask needs an alpha-capable format.
                importer.alphaSource = TextureImporterAlphaSource.FromGrayScale;
                surfacePlatform.format = TextureImporterFormat.BC7;
            }
            importer.SetPlatformTextureSettings(surfacePlatform);
        }

        private void OnPostprocessTexture(Texture2D texture)
        {
            if (!Owned(assetPath)) return;
            string path = assetPath.Replace('\\', '/');
            if (!IsMask(path)) return;
            string prefix = path.Substring(0, path.Length - "Roughness.jpg".Length);
            string occlusionPath = prefix + "AmbientOcclusion.jpg", metalnessPath = prefix + "Metalness.jpg";
            context.DependsOnSourceAsset(occlusionPath);
            // ADR-157: a set without an occlusion file (PaintedPlaster017) packs full white occlusion.
            bool occluded = File.Exists(occlusionPath);
            bool metal = File.Exists(metalnessPath);
            if (metal) context.DependsOnSourceAsset(metalnessPath);
            PackMask(texture, occluded ? ReadGrey(occlusionPath, texture.width, texture.height) : White(texture.width * texture.height),
                metal ? ReadGrey(metalnessPath, texture.width, texture.height) : null);
        }

        /// <summary>
        /// Rewrites every mip of an imported roughness texture as the Lit mask: R metallic (0 without a metalness map),
        /// G occlusion, B 0, A 255 - roughness. Mips are 2 x 2 box averages of the packed level above (linear data).
        /// </summary>
        public static void PackMask(Texture2D roughness, byte[] occlusion, byte[]? metalness)
        {
            int width = roughness.width, height = roughness.height;
            if (occlusion.Length != width * height || (metalness != null && metalness.Length != width * height))
                throw new InvalidOperationException("Licensed mask sources differ in size from " + roughness.name);
            Color32[] source = roughness.GetPixels32(0);
            var level = new Color32[width * height];
            for (int i = 0; i < level.Length; i++)
                level[i] = new Color32(metalness == null ? (byte)0 : metalness[i], occlusion[i], 0, (byte)(255 - source[i].g));
            roughness.SetPixels32(level, 0);
            for (int mip = 1; mip < roughness.mipmapCount; mip++)
            {
                int w = Math.Max(1, width >> 1), h = Math.Max(1, height >> 1);
                var next = new Color32[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int x0 = Math.Min(2 * x, width - 1), x1 = Math.Min(2 * x + 1, width - 1);
                        int y0 = Math.Min(2 * y, height - 1), y1 = Math.Min(2 * y + 1, height - 1);
                        Color32 a = level[y0 * width + x0], b = level[y0 * width + x1], c = level[y1 * width + x0], d = level[y1 * width + x1];
                        next[y * w + x] = new Color32((byte)((a.r + b.r + c.r + d.r + 2) >> 2), (byte)((a.g + b.g + c.g + d.g + 2) >> 2),
                            (byte)((a.b + b.b + c.b + d.b + 2) >> 2), (byte)((a.a + b.a + c.a + d.a + 2) >> 2));
                    }
                roughness.SetPixels32(next, mip);
                level = next; width = w; height = h;
            }
        }

        private static byte[] White(int count)
        {
            var bytes = new byte[count];
            for (int i = 0; i < count; i++) bytes[i] = 255;
            return bytes;
        }

        /// <summary>Green channel of a pinned greyscale JPG, decoded from disk (the import of that file is a placeholder).</summary>
        private static byte[] ReadGrey(string assetPath, int width, int height)
        {
            var decoded = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                if (!decoded.LoadImage(File.ReadAllBytes(assetPath), false))
                    throw new InvalidOperationException("Cannot decode licensed mask source " + assetPath);
                if (decoded.width != width || decoded.height != height)
                    throw new InvalidOperationException($"Licensed mask source {assetPath} is {decoded.width}x{decoded.height}, expected {width}x{height}");
                Color32[] pixels = decoded.GetPixels32();
                var grey = new byte[pixels.Length];
                for (int i = 0; i < grey.Length; i++) grey[i] = pixels[i].g;
                return grey;
            }
            finally { UnityEngine.Object.DestroyImmediate(decoded); }
        }
    }
}
