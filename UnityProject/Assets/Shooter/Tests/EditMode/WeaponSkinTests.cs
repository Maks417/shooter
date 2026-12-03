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
    /// <summary>ADR-150: weapon skins re-dress palette slots with pinned CC0 texture sets; ADR-153 dresses licensed guns by finish.</summary>
    public sealed class WeaponSkinTests
    {
        /// <summary>
        /// ADR-153: the Golden Eagle is ELIZION's licensed Desert Eagle with a gold finish on its slide and frame; no packaged
        /// mesh wears the ADR-150 gold-plate skin any more, and other guns keep their own licensed materials.
        /// </summary>
        [Test]
        public void GoldenEagleIsTheLicensedDeagleWithAGoldFinish()
        {
            var root = new GameObject("Weapon skin test");
            try
            {
                var camera = new GameObject("View").AddComponent<Camera>(); camera.transform.SetParent(root.transform, false);
                var presentation = ProductActorPresentation.Create(root.transform, camera);
                presentation.BindPackagedVisuals(PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound", "low",
                    ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("weapon-skin")))));
                var eagle = presentation.WeaponPaletteFor("golden-eagle");
                Assert.That(eagle, Is.Not.Empty);
                var finished = eagle.Where(m => m.name.EndsWith("(ADR-153 finish)")).ToArray();
                Assert.That(finished.Select(m => m.name.Split(' ')[0]).OrderBy(n => n), Is.EqualTo(new[] { "MainBody", "Slide" }),
                    "the slide and frame wear the gold finish");
                foreach (var gold in finished)
                {
                    var c = gold.GetColor("_BaseColor");
                    Assert.That(c.r > c.g && c.g > c.b, "gold: red over green over blue, " + gold.name + " " + c);
                    Assert.That(c.r, Is.GreaterThan(.35f), gold.name + " is bright");
                }
                Assert.That(eagle.Any(m => m.name.Contains("Metal048A")), Is.False, "no ADR-150 skin texture");
                Assert.That(WeaponSkins.ForMeshKey("golden-eagle"), Is.Null);

                var orsis = presentation.WeaponPaletteFor("mtac338");
                Assert.That(orsis, Is.Not.Empty);
                Assert.That(orsis.Any(m => m.name.Contains("ADR-153 finish") || m.name.Contains("Metal048A")), Is.False,
                    "a finish dresses only its own gun");
                Assert.That(orsis.Intersect(eagle), Is.Empty);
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
