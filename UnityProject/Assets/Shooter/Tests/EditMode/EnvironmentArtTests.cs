#nullable enable
using NUnit.Framework;
using Shooter.Presentation;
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

        private static float Luminance(Color c) => .2126f * c.r + .7152f * c.g + .0722f * c.b;

        [Test]
        public void SkiesCarryTheirMeasuredHemisphereHorizonAndSunShare()
        {
            // ADR-137 (Tools/measure_env_skies.py): the clear Old Town sky is sun-dominated, the Harbour overcast is not.
            var catalog = EnvironmentArtCatalog.Load();
            foreach (var sky in catalog.Skies.Values)
            {
                Assert.That(sky.SkyCells.Length, Is.EqualTo(EnvironmentArtCatalog.SkyBands * EnvironmentArtCatalog.SkyAzimuths * 3), sky.Preset);
                Assert.That(Luminance(sky.HorizonLinear), Is.GreaterThan(0f), sky.Preset);
            }
            Assert.That(catalog.Skies["compound"].SunFraction, Is.GreaterThan(.5f));
            Assert.That(catalog.Skies["dusty-yard"].SunFraction, Is.LessThan(.1f));
            // A cell centre reads back that cell exactly (band 2 = 30-45 degrees, azimuth cell 5).
            var compound = catalog.Skies["compound"];
            var centre = EnvironmentArtCatalog.TowardSun((5 + .5f) / EnvironmentArtCatalog.SkyAzimuths, 37.5f);
            int index = (2 * EnvironmentArtCatalog.SkyAzimuths + 5) * 3;
            Color read = compound.Radiance(centre);
            Assert.That(read.r, Is.EqualTo(compound.SkyCells[index]).Within(1e-4f));
            Assert.That(read.b, Is.EqualTo(compound.SkyCells[index + 2]).Within(1e-4f));
            Assert.That(compound.Radiance(Vector3.down), Is.EqualTo(compound.HorizonLinear));
        }

        [Test]
        public void LicensedAmbientTakesThePhotoColourAtTheReviewedLevel()
        {
            // Harbour: the ADR-134 probe followed the amber dusty-yard preset under a grey overcast photo.
            var sky = EnvironmentArtCatalog.Load().Skies["dusty-yard"];
            GeneratedSkyMath.ResolveProductPalette("depot-yard", out var z, out var h, out var g, out _, out _, out _);
            Color zenith = new Color(z.R, z.G, z.B).linear, horizon = new Color(h.R, h.G, h.B).linear, ground = new Color(g.R, g.G, g.B).linear;
            var licensed = GeneratedSky.LicensedSkyAmbient(sky, zenith, horizon, ground, .88f);
            var preset = GeneratedSky.SkyAmbient(zenith, horizon, ground, Vector3.up, Color.white, .88f);
            var up = new[] { Vector3.up, Vector3.down };
            var a = new Color[2]; var b = new Color[2];
            licensed.Evaluate(up, a); preset.Evaluate(up, b);
            Assert.That(a[0].b / a[0].r, Is.GreaterThan(b[0].b / b[0].r + .15f), "Overcast sky light is greyer than the amber preset.");
            Assert.That(Luminance(a[0]), Is.GreaterThan(Luminance(a[1])), "Sky above stays brighter than the ground bounce.");
            // Same mean level as the Trilight ambient it replaces (exposure unchanged).
            var sphere = new Vector3[256]; var lit = new Color[256];
            float golden = Mathf.PI * (3f - Mathf.Sqrt(5f)), mean = 0f;
            for (int i = 0; i < sphere.Length; i++)
            {
                float y = 1f - 2f * (i + .5f) / sphere.Length, r = Mathf.Sqrt(1f - y * y);
                sphere[i] = new Vector3(Mathf.Cos(golden * i) * r, y, Mathf.Sin(golden * i) * r);
            }
            licensed.Evaluate(sphere, lit);
            foreach (var c in lit) mean += Luminance(c) / lit.Length;
            float target = (Luminance(zenith) * .25f + Luminance(horizon) * .5f + Luminance(ground) * .25f) * .88f;
            Assert.That(mean, Is.EqualTo(target).Within(target * .05f));
        }

        [Test]
        public void MapFogFadesIntoThePhotoHorizon()
        {
            var catalog = EnvironmentArtCatalog.Load();
            Color harbour = GeneratedSky.LicensedFogColor(catalog.Skies["dusty-yard"]).linear;
            Color oil = GeneratedSky.LicensedFogColor(catalog.Skies["petroleum"]).linear;
            Color oldTown = GeneratedSky.LicensedFogColor(catalog.Skies["compound"]).linear;
            Assert.That(harbour.r / harbour.b, Is.LessThan(1.25f), "Overcast fog is near grey, not the amber preset haze.");
            Assert.That(oil.r / oil.b, Is.GreaterThan(oldTown.r / oldTown.b), "The sunset horizon is warmer than the clear sky's.");
            Assert.That(oldTown.b, Is.GreaterThan(oldTown.r), "Clear-sky haze is blue.");

            // Installed through the real sky: fog, height-fog tint and the ambient probe follow the photo.
            Color savedFog = RenderSettings.fogColor; var savedMode = RenderSettings.ambientMode; var savedProbe = RenderSettings.ambientProbe;
            var light = new GameObject("test sun").AddComponent<Light>();
            light.type = LightType.Directional; light.transform.rotation = Quaternion.Euler(48, -32, 0);
            GeneratedSky? sky = null;
            try
            {
                GeneratedSkyMath.ResolveProductPalette("depot-yard", out var z, out var h, out var g, out float start, out float end, out float density);
                sky = GeneratedSky.Apply(null!, z, h, g, true, start, end, density, GeneratedSky.ProductAmbientIntensity);
                sky.ApplyMap("depot-yard");
                Assert.That(sky.LicensedSky, Is.SameAs(catalog.Skies["dusty-yard"]));
                Assert.That(RenderSettings.fogColor, Is.EqualTo(GeneratedSky.LicensedFogColor(sky.LicensedSky!)));
                Assert.That(Shader.GetGlobalColor("_ShooterFogTint"), Is.EqualTo(sky.FogColor));
                sky.SetSun(light);
                // In Skybox mode Unity reports the stored probe back under one uniform factor (about 0.75; a render test
                // showed the drawn ambient unchanged), so compare the installed probe to ours up to that single scale.
                var expected = GeneratedSky.LicensedSkyAmbient(sky.LicensedSky!, sky.Zenith.linear, sky.Horizon.linear, sky.Ground.linear, RenderSettings.ambientIntensity);
                var dirs = new[] { Vector3.up, Vector3.right, Vector3.down };
                var got = new Color[3]; var want = new Color[3];
                RenderSettings.ambientProbe.Evaluate(dirs, got); expected.Evaluate(dirs, want);
                float k = got[0].g / want[0].g;
                Assert.That(k, Is.InRange(.5f, 1.05f));
                for (int i = 0; i < dirs.Length; i++)
                {
                    Assert.That(got[i].r, Is.EqualTo(want[i].r * k).Within(2e-3f), dirs[i] + " red");
                    Assert.That(got[i].g, Is.EqualTo(want[i].g * k).Within(2e-3f), dirs[i] + " green");
                    Assert.That(got[i].b, Is.EqualTo(want[i].b * k).Within(2e-3f), dirs[i] + " blue");
                }
            }
            finally
            {
                sky?.Dispose(); Object.DestroyImmediate(light.gameObject);
                RenderSettings.fogColor = savedFog; RenderSettings.ambientMode = savedMode; RenderSettings.ambientProbe = savedProbe;
            }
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
