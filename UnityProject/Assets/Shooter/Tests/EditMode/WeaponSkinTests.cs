#nullable enable
using System.Linq;
using NUnit.Framework;
using Shooter.Generation;
using Shooter.Generation.Environment;
using Shooter.Presentation.Rig;
using Shooter.Presentation.View;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests
{
    /// <summary>ADR-150: weapon skins re-dress palette slots with pinned CC0 texture sets (the Golden Eagle's gold plating).</summary>
    public sealed class WeaponSkinTests
    {
        [Test]
        public void GoldenEagleWearsThePinnedGoldAndOtherGunsKeepTheFactoryPalette()
        {
            var root = new GameObject("Weapon skin test");
            try
            {
                var camera = new GameObject("View").AddComponent<Camera>(); camera.transform.SetParent(root.transform, false);
                var presentation = ProductActorPresentation.Create(root.transform, camera);
                presentation.BindPackagedVisuals(PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound", "low",
                    ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("weapon-skin")))));
                var eagle = presentation.WeaponPaletteFor("golden-eagle");
                Assert.That(eagle.Length, Is.GreaterThan(6), "the Golden Eagle draws its gold plating slot");
                var gold = eagle[6];
                Assert.That(gold.GetTexture("_BaseMap").name, Is.EqualTo("Metal048A_1K-JPG_Color"));
                Assert.That(gold.GetTexture("_BumpMap").name, Is.EqualTo("Metal048A_1K-JPG_NormalGL"));
                Assert.That(gold.GetTexture("_MetallicGlossMap").name, Is.EqualTo("Metal048A_1K-JPG_Roughness"));
                Assert.That(gold.IsKeywordEnabled("_NORMALMAP") && gold.IsKeywordEnabled("_METALLICSPECGLOSSMAP"));
                Assert.That(gold.GetTextureScale("_BaseMap").x, Is.EqualTo(4f).Within(1e-4f), "metre UVs: one repeat per 25 cm");

                // The roughness file imported as the packed Lit mask: metalness in red, 1 - roughness in alpha.
                var mask = (Texture2D)gold.GetTexture("_MetallicGlossMap");
                var target = RenderTexture.GetTemporary(8, 8, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                var read = new Texture2D(8, 8, TextureFormat.RGBA32, false, true);
                try
                {
                    Graphics.Blit(mask, target);
                    var previous = RenderTexture.active; RenderTexture.active = target;
                    read.ReadPixels(new Rect(0, 0, 8, 8), 0, 0); read.Apply();
                    RenderTexture.active = previous;
                    var pixels = read.GetPixels();
                    Assert.That(pixels.Average(p => p.r), Is.GreaterThan(.95f), "gold is metal");
                    Assert.That(pixels.Average(p => p.a), Is.InRange(.85f, .95f), "smoothness is 1 - the set's roughness (~.09)");
                }
                finally { RenderTexture.ReleaseTemporary(target); Object.DestroyImmediate(read); }

                // Only the skinned slot changes; other guns keep the factory palette, gold included.
                var m870 = presentation.WeaponPaletteFor("m870");
                Assert.That(eagle[0], Is.SameAs(m870[0]), "unskinned slots are the shared factory finishes");
                Assert.That(m870.Any(m => m.name.Contains("Metal048A")), Is.False, "the skin dresses only its own mesh");
                Assert.That(WeaponSkins.ForMeshKey("m870"), Is.Null);
                presentation.ClearAll();
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void EverySkinTextureLoads()
        {
            foreach (var skin in WeaponSkins.All)
                foreach (var slot in skin.Slots)
                    foreach (var path in new[] { slot.ColorTexture, slot.NormalTexture, slot.MaskTexture })
                        Assert.That(Resources.Load<Texture2D>(path), Is.Not.Null, skin.Id + " " + path);
        }
    }
}
