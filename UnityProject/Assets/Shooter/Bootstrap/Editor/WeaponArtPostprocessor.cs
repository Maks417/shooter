#nullable enable
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Shooter.Build
{
    /// <summary>
    /// ADR-145: import settings for licensed first-person weapon art under <see cref="Root"/> are code, so the .meta
    /// files are reproducible. Each pack is a rigged FBX (arms, gun and their bones) plus one FBX per animation clip,
    /// with PBR texture sets named <c>&lt;material&gt;_albedo|normal|metallic|roughness</c> (or <c>_D</c>/<c>_N</c> colour
    /// and normal maps):
    /// <list type="bullet">
    /// <item>models import as Generic rigs, readable, without cameras or lights, with materials kept for their slot names;</item>
    /// <item>each clip takes its file's name (minus the rig prefix) and loops when the name says it is a held state;</item>
    /// <item>textures import at most 2048 px in the <see cref="EnvironmentArtPostprocessor.MipmapLimitGroup"/> mipmap limit group;</item>
    /// <item>each roughness file becomes the packed Lit mask (R metallic from the set's metallic file, G occlusion 1, A smoothness), as ADR-139 does for surfaces;</item>
    /// <item>the metallic file itself is only read by that packer.</item>
    /// </list>
    /// </summary>
    public sealed class WeaponArtPostprocessor : AssetPostprocessor
    {
        public const string Root = "Assets/Shooter/Art/Weapons/";
        public const int MaxSize = 2048, PackedSourcePlaceholderSize = 32;
        public override uint GetVersion() => 4;

        private static bool Owned(string path) => path.Replace('\\', '/').StartsWith(Root, StringComparison.Ordinal);

        /// <summary>Clip name for an animation file: the rig prefix goes ("RIG_UE5_Comando_AK_Reload" → "AK_Reload",
        /// "RIG_UE5_Comando_Aim_Fire" → "Aim_Fire").</summary>
        public static string ClipName(string assetPath)
        {
            const string RigPrefix = "RIG_UE5_Comando_";
            string name = Path.GetFileNameWithoutExtension(assetPath);
            return (name.StartsWith(RigPrefix, StringComparison.Ordinal) ? name.Substring(RigPrefix.Length) : name).Replace("__", "_");
        }

        /// <summary>Held states loop (idle, hold, walk, run, the neutral pose); actions play once.</summary>
        public static bool Loops(string clipName)
        {
            string n = clipName.ToLowerInvariant();
            return n.Contains("idle") || n.Contains("hold") || n.Contains("walk") || n.Contains("run") || n.Contains("natural");
        }

        private void OnPreprocessModel()
        {
            if (!Owned(assetPath) || assetImporter is not ModelImporter importer) return;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.optimizeGameObjects = false;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.isReadable = true;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            // Materials are imported only to keep their slot names; the runtime builds MapSurface materials per slot.
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.importAnimation = true;
            importer.resampleCurves = true;
            importer.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
        }

        /// <summary>
        /// ADR-149: a pack that ships one long take is split here by frame (30 fps source frames, measured from a per-frame
        /// motion trace of the knife and wrists). DJMaesen's knife take: an idle hold, four cuts (each from and back to the
        /// hold) and a dip below the view that rises into the hold, used as the draw from its lowest point.
        /// </summary>
        public static readonly (string file, (string clip, int first, int last)[] segments)[] Splits =
        {
            ("knife-arms", new[] { ("Idle", 0, 42), ("Slash1", 42, 66), ("Flick", 66, 87), ("Slash2", 87, 112), ("Slash3", 112, 138), ("Draw", 143, 153) }),
        };

        private void OnPreprocessAnimation()
        {
            if (!Owned(assetPath) || assetImporter is not ModelImporter importer) return;
            var clips = importer.defaultClipAnimations;
            string name = ClipName(assetPath);
            foreach (var (file, segments) in Splits)
            {
                if (file != name || clips.Length != 1) continue;
                var take = clips[0];
                var split = new ModelImporterClipAnimation[segments.Length];
                for (int i = 0; i < segments.Length; i++)
                {
                    var (clip, first, last) = segments[i];
                    split[i] = new ModelImporterClipAnimation
                    {
                        takeName = take.takeName, name = clip, firstFrame = take.firstFrame + first, lastFrame = take.firstFrame + last,
                        loopTime = Loops(clip), loopPose = false, wrapMode = take.wrapMode,
                    };
                }
                importer.clipAnimations = split;
                return;
            }
            for (int i = 0; i < clips.Length; i++)
            {
                // One take per file (the AK pack) takes the file's name; a multi-take file (the M4 pack) keeps take names.
                clips[i].name = clips.Length == 1 ? name : clips[i].takeName;
                bool loop = Loops(clips[i].name);
                clips[i].loopTime = loop;
                clips[i].loopPose = false;
            }
            importer.clipAnimations = clips;
        }

        // Texture roles by file-name suffix: "_albedo|_normal|_roughness|_metallic.jpg" (the AK pack), "_D|_N.png" (the M4
        // pack), "Color|Normal|Roughness|Metallic.png" (the pistol pack) and ambientCG's
        // "_Color|_NormalGL|_Roughness|_Metalness.jpg" (ADR-150 weapon skins).
        private static bool IsMask(string path) => path.EndsWith("_roughness.jpg", StringComparison.Ordinal) || path.EndsWith("Roughness.png", StringComparison.Ordinal)
            || path.EndsWith("_Roughness.jpg", StringComparison.Ordinal);
        private static bool IsNormal(string path) => path.EndsWith("_normal.jpg", StringComparison.Ordinal) || path.EndsWith("_N.png", StringComparison.Ordinal) || path.EndsWith("Normal.png", StringComparison.Ordinal)
            || path.EndsWith("_NormalGL.jpg", StringComparison.Ordinal);
        private static bool IsColour(string path) => path.EndsWith("_albedo.jpg", StringComparison.Ordinal) || path.EndsWith("_D.png", StringComparison.Ordinal) || path.EndsWith("Color.png", StringComparison.Ordinal)
            || path.EndsWith("_Color.jpg", StringComparison.Ordinal);
        private static bool IsMetal(string path) => path.EndsWith("_metallic.jpg", StringComparison.Ordinal) || path.EndsWith("Metallic.png", StringComparison.Ordinal)
            || path.EndsWith("_Metalness.jpg", StringComparison.Ordinal);
        private static string MetalFor(string maskPath) => maskPath.EndsWith("Roughness.png", StringComparison.Ordinal)
            ? maskPath.Substring(0, maskPath.Length - "Roughness.png".Length) + "Metallic.png"
            : maskPath.EndsWith("_Roughness.jpg", StringComparison.Ordinal)
            ? maskPath.Substring(0, maskPath.Length - "Roughness.jpg".Length) + "Metalness.jpg"
            : maskPath.Substring(0, maskPath.Length - "roughness.jpg".Length) + "metallic.jpg";

        private void OnPreprocessTexture()
        {
            if (!Owned(assetPath) || assetImporter is not TextureImporter importer) return;
            string path = assetPath.Replace('\\', '/');
            bool normal = IsNormal(path);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = IsColour(path);
            importer.mipmapEnabled = true;
            importer.isReadable = false;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.maxTextureSize = IsMetal(path) ? PackedSourcePlaceholderSize : MaxSize;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.alphaSource = IsMask(path) ? TextureImporterAlphaSource.FromGrayScale : TextureImporterAlphaSource.None;
            importer.ignoreMipmapLimit = false;
            importer.mipmapLimitGroupName = EnvironmentArtPostprocessor.MipmapLimitGroup;
            var platform = importer.GetDefaultPlatformTextureSettings();
            platform.maxTextureSize = importer.maxTextureSize;
            platform.format = IsMask(path) ? TextureImporterFormat.BC7 : TextureImporterFormat.Automatic;
            importer.SetPlatformTextureSettings(platform);
        }

        private void OnPostprocessTexture(Texture2D texture)
        {
            if (!Owned(assetPath)) return;
            string path = assetPath.Replace('\\', '/');
            if (!IsMask(path)) return;
            string metalPath = MetalFor(path);
            context.DependsOnSourceAsset(metalPath);
            byte[]? metal = File.Exists(metalPath) ? ReadGrey(metalPath, texture.width, texture.height) : null;
            var occlusion = new byte[texture.width * texture.height];
            for (int i = 0; i < occlusion.Length; i++) occlusion[i] = 255;
            EnvironmentArtPostprocessor.PackMask(texture, occlusion, metal);
        }

        /// <summary>Green channel of a pinned greyscale JPG decoded from disk and resampled (bilinear) to the mask size.</summary>
        private static byte[] ReadGrey(string assetPath, int width, int height)
        {
            var decoded = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                if (!decoded.LoadImage(File.ReadAllBytes(assetPath), false))
                    throw new InvalidOperationException("Cannot decode licensed mask source " + assetPath);
                var grey = new byte[width * height];
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                        grey[y * width + x] = (byte)Mathf.RoundToInt(decoded.GetPixelBilinear((x + .5f) / width, (y + .5f) / height).g * 255f);
                return grey;
            }
            finally { UnityEngine.Object.DestroyImmediate(decoded); }
        }
    }
}
