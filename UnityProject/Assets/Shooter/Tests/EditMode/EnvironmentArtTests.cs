#nullable enable
using NUnit.Framework;
using Shooter.Presentation.Rendering;
using UnityEditor;
using UnityEngine;

namespace Shooter.Tests
{
    /// <summary>ADR-135 licensed CC0 environment art: catalog, code-owned import settings, licensed materials.</summary>
    public sealed class EnvironmentArtTests
    {
        [Test]
        public void CatalogLoadsEveryRoleAndPresetWithItsTextures()
        {
            var catalog = EnvironmentArtCatalog.Load();
            foreach (string role in EnvironmentArtCatalog.Roles)
            {
                Assert.That(catalog.Surfaces.TryGetValue(role, out var set), Is.True, role);
                Assert.That(set!.Color.width, Is.EqualTo(1024), role);
                Assert.That(set.Normal, Is.Not.Null); Assert.That(set.Occlusion, Is.Not.Null); Assert.That(set.Roughness, Is.Not.Null);
            }
            Assert.That(catalog.Surfaces["cover"].Metalness, Is.Not.Null, "Painted metal keeps its metalness map.");
            foreach (string preset in new[] { "compound", "dusty-yard", "petroleum" })
            {
                Assert.That(catalog.Skies.TryGetValue(preset, out var sky), Is.True, preset);
                Assert.That(sky!.Cubemap.width, Is.EqualTo(EnvironmentArtPostprocessorFaceSize()), preset);
                Assert.That(sky.Exposure, Is.InRange(.05f, 2f));
            }
        }

        // EnvironmentArtPostprocessor.SkyFaceSize (the editor assembly is not referenced by the tests).
        private static int EnvironmentArtPostprocessorFaceSize() => 512;

        [Test]
        public void ImportSettingsAreCodeOwned()
        {
            const string root = "Assets/Shooter/Art/Environment/";
            var color = (TextureImporter)AssetImporter.GetAtPath(root + "ambientcg/Resources/EnvArt/Concrete042A/Concrete042A_1K-JPG_Color.jpg");
            Assert.That(color.sRGBTexture, Is.True); Assert.That(color.mipmapEnabled, Is.True); Assert.That(color.isReadable, Is.False);
            var normal = (TextureImporter)AssetImporter.GetAtPath(root + "ambientcg/Resources/EnvArt/Concrete042A/Concrete042A_1K-JPG_NormalGL.jpg");
            Assert.That(normal.textureType, Is.EqualTo(TextureImporterType.NormalMap));
            var rough = (TextureImporter)AssetImporter.GetAtPath(root + "ambientcg/Resources/EnvArt/Concrete042A/Concrete042A_1K-JPG_Roughness.jpg");
            Assert.That(rough.sRGBTexture, Is.False);
            var sky = (TextureImporter)AssetImporter.GetAtPath(root + "polyhaven/Resources/EnvArt/Sky/kloofendal_48d_partly_cloudy_puresky_2k.hdr");
            Assert.That(sky.textureShape, Is.EqualTo(TextureImporterShape.TextureCube));
            Assert.That(sky.generateCubemap, Is.EqualTo(TextureImporterGenerateCubemap.Cylindrical));
            Assert.That(sky.GetDefaultPlatformTextureSettings().format, Is.EqualTo(TextureImporterFormat.BC6H));
        }

        [Test]
        public void LicensedTintMapsTheSetMeanOntoThePaletteMean()
        {
            var setMean = new Color(.12f, .11f, .10f);
            var palette = new Color(.30f, .28f, .25f);
            var tint = ProductSurfaceMaterial.LicensedTint(setMean, palette, Color.white).linear;
            Assert.That(setMean.r * tint.r, Is.EqualTo(palette.r).Within(.005f));
            Assert.That(setMean.b * tint.b, Is.EqualTo(palette.b).Within(.005f));
        }

        [Test]
        public void LicensedMaterialKeepsThePackagedKeywordSetAndRoughnessSwitch()
        {
            var catalog = EnvironmentArtCatalog.Load();
            var shader = Shader.Find("Shooter/MapSurface");
            var owned = new System.Collections.Generic.List<Object>();
            try
            {
                var m = ProductSurfaceMaterial.CreateLicensed(shader, catalog.Surfaces["concrete"], "test", ProductSurfaceResponse.Concrete,
                    new Color(.3f, .3f, .3f), owned.Add);
                foreach (string keyword in new[] { "_NORMALMAP", "_OCCLUSIONMAP", "_METALLICSPECGLOSSMAP" })
                    Assert.That(m.IsKeywordEnabled(keyword), Is.True, keyword);
                Assert.That(m.GetFloat("_ClearCoatMask"), Is.EqualTo(1f));
                Assert.That(m.GetTexture("_SpecGlossMap"), Is.SameAs(catalog.Surfaces["concrete"].Roughness));
                Assert.That(m.GetTextureScale("_BaseMap").x, Is.EqualTo(1f / catalog.Surfaces["concrete"].TileMeters).Within(1e-5f));
                Assert.That(ProductSurfaceMaterial.MeanAlbedo(m), Is.EqualTo(catalog.Surfaces["concrete"].MeanLinear));
            }
            finally { foreach (var o in owned) Object.DestroyImmediate(o); }
        }

        [Test]
        public void AccentPaintsRenderTheirLinearTargetsOverLicensedSets()
        {
            // _BaseColor is sRGB: a linear accent tint written unconverted rendered depot blue ~10x too dark over
            // PaintedMetal012 (mean 0.68) and concrete footing ~3x too bright over Concrete042A (mean 0.12).
            var catalog = EnvironmentArtCatalog.Load();
            var shader = Shader.Find("Shooter/MapSurface");
            var owned = new System.Collections.Generic.List<Object>();
            try
            {
                var metal = ProductSurfaceMaterial.CreateLicensed(shader, catalog.Surfaces["cover"], "metal", ProductSurfaceResponse.CoverMetal,
                    new Color(.3f, .3f, .3f), owned.Add);
                var concrete = ProductSurfaceMaterial.CreateLicensed(shader, catalog.Surfaces["concrete"], "concrete", ProductSurfaceResponse.Concrete,
                    new Color(.3f, .3f, .3f), owned.Add);
                var accents = ProductSurfaceMaterial.ArchitecturalAccents(concrete, metal, owned.Add);
                var sources = new[] { metal, metal, concrete, metal, metal };
                for (int i = 0; i < accents.Length; i++)
                {
                    Color mean = ProductSurfaceMaterial.MeanAlbedo(sources[i]);
                    Color tint = accents[i].GetColor("_BaseColor").linear;
                    Color target = ProductSurfaceMaterial.AccentTargets[i];
                    Assert.That(mean.r * tint.r, Is.EqualTo(target.r).Within(.01f), accents[i].name + " red");
                    Assert.That(mean.g * tint.g, Is.EqualTo(target.g).Within(.01f), accents[i].name + " green");
                    Assert.That(mean.b * tint.b, Is.EqualTo(target.b).Within(.01f), accents[i].name + " blue");
                }
            }
            finally { foreach (var o in owned) Object.DestroyImmediate(o); }
        }

        [Test]
        public void SunDirectionFollowsTheLatLongLayout()
        {
            // Image centre is world +Z at the horizon and U turns toward +X (calibrated by ShooterMapCapture.SunProbe).
            Assert.That(Vector3.Distance(EnvironmentArtCatalog.TowardSun(.5f, 0f), Vector3.forward), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(EnvironmentArtCatalog.TowardSun(.75f, 0f), Vector3.right), Is.LessThan(1e-4f));
            Assert.That(EnvironmentArtCatalog.TowardSun(.6f, 47.7f).y, Is.EqualTo(Mathf.Sin(47.7f * Mathf.Deg2Rad)).Within(1e-4f));
        }
    }
}
