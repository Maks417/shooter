#nullable enable
using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shooter.Contracts;
using Shooter.Generation;
using Shooter.Generation.Environment;
using Shooter.Presentation.Rendering;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests
{
    public sealed class ProductSurfaceMaterialTests
    {
        // These tests pin the packaged procedural surfaces; the ADR-135 licensed path has EnvironmentArtTests.
        [NUnit.Framework.SetUp] public void ProceduralSurfaces() => Shooter.Presentation.Rendering.ProductMapView.UseLicensedSurfaces = false;
        [NUnit.Framework.TearDown] public void RestoreLicensedSurfaces() => Shooter.Presentation.Rendering.ProductMapView.UseLicensedSurfaces = true;

        [Test]
        public void NonuniformBoxRetainsTwoMetreTexelScaleOnEveryFaceWithoutChangingSource()
        {
            var source = new Mesh();
            Mesh? result = null;
            try
            {
                // One UV edge on each of the XY, XZ and YZ faces.
                source.vertices = new Vector3[6];
                source.normals = new[] { Vector3.forward, Vector3.forward, Vector3.up, Vector3.up, Vector3.right, Vector3.right };
                source.tangents = new[] { new Vector4(1,0,0,1), new Vector4(1,0,0,1), new Vector4(1,0,0,-1), new Vector4(1,0,0,-1), new Vector4(0,1,0,1), new Vector4(0,1,0,1) };
                source.uv = new[] { Vector2.zero, Vector2.one, Vector2.zero, Vector2.one, Vector2.zero, Vector2.one };
                result = ProductSurfaceMaterial.MetricBoxUv(source, new Vector3(12, 3, 8), _ => { });
                Assert.That(result.uv[1], Is.EqualTo(new Vector2(12, 3)));
                Assert.That(result.uv[3], Is.EqualTo(new Vector2(12, 8)));
                Assert.That(result.uv[5], Is.EqualTo(new Vector2(3, 8)));
                Assert.That(source.uv[1], Is.EqualTo(Vector2.one));
                Assert.That(result.vertices, Is.EqualTo(source.vertices));
                Assert.That(result.tangents, Is.EqualTo(source.tangents));
            }
            finally { Object.DestroyImmediate(result); Object.DestroyImmediate(source); }
        }

        [Test]
        public void MaskConversionPreservesSpatialMetallicAndOcclusionAndInvertsRoughness()
        {
            byte[] source = { 7, 231, 0, 255, 204, 36, 255, 255, 60, 128, 90, 255 };
            byte[] converted = ProductSurfaceMaterial.ConvertMaskMip(source);
            Assert.That(converted, Is.EqualTo(new byte[] { 7, 231, 0, 255, 204, 36, 0, 0, 60, 128, 0, 165 }));
            Assert.That(source[6], Is.EqualTo(255), "Upload conversion cannot mutate verified source bytes.");
            Assert.Throws<ArgumentException>(() => ProductSurfaceMaterial.ConvertMaskMip(new byte[3]));
        }

        [Test]
        public void LitMaterialBindsSpatialPlanesWithCompleteMipsAndSharedMaskUpload()
        {
            var owned = new List<Object>();
            try
            {
                var albedo = Plane("rgba8-srgb", new byte[] { 140, 130, 120, 255 });
                var normal = Plane("rgba8-linear", new byte[] { 153, 102, 250, 255 });
                var mask = Plane("rgba8-linear", new byte[] { 35, 202, 176, 255 });
                Material material = ProductSurfaceMaterial.Create(Shader.Find("Universal Render Pipeline/Lit"),
                    albedo, normal, mask, "Product surface test", 8f, value => owned.Add(value));
                Assert.That(material.IsKeywordEnabled("_METALLICSPECGLOSSMAP"), Is.True);
                Assert.That(material.IsKeywordEnabled("_OCCLUSIONMAP"), Is.True);
                Assert.That(material.IsKeywordEnabled("_NORMALMAP"), Is.True);
                Assert.That(material.GetTexture("_MetallicGlossMap"), Is.SameAs(material.GetTexture("_OcclusionMap")));
                Assert.That(((Texture2D)material.GetTexture("_MetallicGlossMap")).mipmapCount, Is.EqualTo(2));
                Assert.That(((Texture2D)material.GetTexture("_BumpMap")).isDataSRGB, Is.False);
                Assert.That(((Texture2D)material.GetTexture("_BaseMap")).isDataSRGB, Is.True);
                Assert.That(material.GetTextureScale("_BaseMap"), Is.EqualTo(new Vector2(8, 8)));
                Assert.That(material.GetFloat("_Smoothness"), Is.EqualTo(1f), "Do not attenuate authored roughness with a first-texel scalar.");
                Assert.That(owned.Count, Is.EqualTo(4), "One material plus three planes; no duplicate mask texture.");
            }
            finally { foreach (Object value in owned) if (value != null) Object.DestroyImmediate(value); }
        }

        [Test]
        public void AccentTintsRenderTheirPaintColourOverDarkSteelPlanes()
        {
            // ADR-116: over a dark teal painted-steel mean the old fixed tints rendered "white" teal and "yellow" olive.
            var darkTeal = new Color(.08f, .14f, .17f);
            Color Rendered(Color target) { Color t = ProductSurfaceMaterial.AccentTint(target, darkTeal); return new Color(t.r * darkTeal.r, t.g * darkTeal.g, t.b * darkTeal.b); }
            Color white = Rendered(ProductSurfaceMaterial.AccentTargets[3]);
            Assert.That(.2126f * white.r + .7152f * white.g + .0722f * white.b, Is.GreaterThan(.5f), "Tank enamel must read white.");
            Color yellow = Rendered(ProductSurfaceMaterial.AccentTargets[4]);
            Assert.That(yellow.r, Is.GreaterThan(yellow.g)); Assert.That(yellow.g, Is.GreaterThan(yellow.b)); Assert.That(yellow.b, Is.LessThan(.15f));
            Color tint = ProductSurfaceMaterial.AccentTint(new Color(1, 1, 1), new Color(.001f, .5f, .5f));
            Assert.That(tint.r, Is.LessThanOrEqualTo(8f), "Tints stay inside the validated BaseColor range.");
            var plane = new MaterialData(1, 1, "rgba8-srgb", new[] { new byte[] { 188, 188, 188, 255 } });
            Assert.That(ProductSurfaceMaterial.MeanLinearAlbedo(plane).r, Is.EqualTo(.5f).Within(.01f));
        }

        [Test]
        public void SurfaceResponseProfilesDriveBaseColorBumpAndOcclusionWithoutMutatingMaskScalars()
        {
            var owned = new List<Object>();
            try
            {
                var albedo = Plane("rgba8-srgb", new byte[] { 140, 130, 120, 255 });
                var normal = Plane("rgba8-linear", new byte[] { 153, 102, 250, 255 });
                var mask = Plane("rgba8-linear", new byte[] { 35, 202, 176, 255 });
                Material concrete = ProductSurfaceMaterial.Create(Shader.Find("Universal Render Pipeline/Lit"),
                    albedo, normal, mask, "Concrete response", 2f, value => owned.Add(value), ProductSurfaceResponse.Concrete);
                Material cover = ProductSurfaceMaterial.Create(Shader.Find("Universal Render Pipeline/Lit"),
                    albedo, normal, mask, "Cover response", 2f, value => owned.Add(value), ProductSurfaceResponse.CoverMetal);
                Assert.That(concrete.GetColor("_BaseColor").b, Is.GreaterThan(cover.GetColor("_BaseColor").b - 0.01f),
                    "Concrete stays cooler/brighter than steel cover.");
                Assert.That(cover.GetColor("_BaseColor").r, Is.LessThan(concrete.GetColor("_BaseColor").r));
                Assert.That(concrete.GetFloat("_BumpScale"), Is.GreaterThan(cover.GetFloat("_BumpScale")));
                Assert.That(cover.GetFloat("_OcclusionStrength"), Is.LessThan(concrete.GetFloat("_OcclusionStrength")));
                Assert.That(concrete.GetFloat("_Smoothness"), Is.EqualTo(1f));
                Assert.That(cover.GetFloat("_Metallic"), Is.EqualTo(1f), "Mask path still drives metallic via map, not fallback scalar.");
                Assert.That(ProductSurfaceResponse.Apron.BaseColor.r, Is.LessThan(ProductSurfaceResponse.Asphalt.BaseColor.r),
                    "Apron ring must read darker than inner asphalt/yard pad.");
            }
            finally { foreach (Object value in owned) if (value != null) Object.DestroyImmediate(value); }
        }

        [TestCase("training-compound")]
        [TestCase("depot-yard")]
        public void ProductMapView_InstallsApronInnerYardAndInsetCoverOverlays(string mapId)
        {
            var hash = ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("product-surface-apron-cover"));
            var visuals = PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build(mapId, "low", hash));
            var boxes = new[]
            {
                new CollisionBox(1001, 2001, 1, new Float3(0, 1, 0), new Float3(2, 2, 2), true),
                // 0.8 m deep: thinner than the block cover ADR-156 draws as props, thicker than a window sill (ADR-158).
                new CollisionBox(1002, 2002, 2, new Float3(4, 0.6f, 0), new Float3(0.8f, 1.2f, 1.2f), true)
            };
            var root = new GameObject("Product surface apron cover");
            try
            {
                ProductMapView view = ProductMapView.Create(root.transform);
                view.Install(boxes, null, mapId, visuals);
                Assert.That(view.CoverCount, Is.EqualTo(1), "Heuristic cover box must count as metal overlay.");
                Transform apron = view.transform.Find("Product apron");
                Transform ground = view.transform.Find("Product ground");
                Assert.That(apron, Is.Not.Null);
                Assert.That(ground, Is.Not.Null);
                Assert.That(apron!.localScale.x, Is.GreaterThan(ground!.localScale.x));
                Assert.That(apron.GetComponent<MeshRenderer>().sharedMaterial.GetColor("_BaseColor").r,
                    Is.LessThan(ground.GetComponent<MeshRenderer>().sharedMaterial.GetColor("_BaseColor").r));
                Transform cover = view.transform.Find("Product cover 1002");
                Assert.That(cover, Is.Not.Null);
                Assert.That(cover!.localScale.x, Is.EqualTo(0.8f * ProductMapView.CoverHorizontalInset).Within(0.0001f));
                Assert.That(cover.localScale.y, Is.EqualTo(1.2f * ProductMapView.CoverVerticalInset).Within(0.0001f));
                Assert.That(cover.position.y, Is.EqualTo(0.6f + ProductMapView.CoverOverlayLift(1.2f)).Within(0.0001f));
                Assert.That(cover.GetComponent<MeshRenderer>().sharedMaterial.GetFloat("_BumpScale"),
                    Is.EqualTo(ProductSurfaceResponse.CoverMetal.BumpScale).Within(0.0001f));
                Assert.That(root.GetComponentsInChildren<Collider>().Length, Is.Zero,
                    "Apron/cover overlays must stay presentation-only.");
                // ADR-138: the solids renderers share their materials.
                MeshRenderer[] chunks = view.transform.Find("Product map solids").GetComponentsInChildren<MeshRenderer>();
                Assert.That(chunks.Length, Is.EqualTo(ProductMapView.UsesQuadrantProbes(QualitySettings.GetQualityLevel()) ? 4 : 1),
                    "One packaged solids renderer per probe quadrant on Balanced/High, one on Low.");
                Assert.That(view.SolidsRendererCount, Is.EqualTo(chunks.Length));
                var solidsList = new List<Material>();
                foreach (MeshRenderer chunk in chunks)
                {
                    Assert.That(chunk.sharedMaterials.Length, Is.EqualTo(chunk.GetComponent<MeshFilter>().sharedMesh.subMeshCount));
                    foreach (Material m in chunk.sharedMaterials) if (!solidsList.Contains(m)) solidsList.Add(m);
                }
                Material[] solidsMats = solidsList.ToArray();
                Material Named(string prefix) => solidsList.Find(m => m.name.StartsWith(prefix, StringComparison.Ordinal))
                    ?? throw new AssertionException("No solids material named " + prefix);
                if (mapId == "depot-yard")
                {
                    Assert.That(solidsMats.Length, Is.EqualTo(12), "Harbour adds the water slot (ADR-141), all four building surfaces (ADR-157) and woodwork (ADR-158).");
                    foreach (string surface in new[] { "Brick wall", "Painted plaster wall", "Corrugated sheet steel", "Clay roof tiles", "Weathered woodwork" })
                        Assert.That(Named(surface), Is.Not.Null);
                    Assert.That(Named("Harbour water").shader.name, Is.EqualTo("Shooter/Water"));
                    Material steel = Named("Numeric cover"), blue = Named("Weathered depot blue"), oxide = Named("Weathered oxide paint");
                    Assert.That(blue.GetTexture("_BaseMap"), Is.SameAs(steel.GetTexture("_BaseMap")),
                        "Painted cargo variants share verified steel planes without extra texture residency.");
                    Assert.That(oxide.GetTexture("_BumpMap"), Is.SameAs(steel.GetTexture("_BumpMap")));
                    Assert.That(blue.GetColor("_BaseColor").b, Is.GreaterThan(blue.GetColor("_BaseColor").r));
                    Assert.That(oxide.GetColor("_BaseColor").r, Is.GreaterThan(oxide.GetColor("_BaseColor").b));
                }
                Assert.That(solidsMats.Length, Is.GreaterThanOrEqualTo(2), "Packaged solids must expose multi-material submeshes.");
                Assert.That(Approximately(Named("Numeric concrete").GetColor("_BaseColor"), ProductSurfaceResponse.Concrete.BaseColor), Is.True,
                    "Structure submesh uses the concrete response (float round-trip tolerant).");
                Assert.That(view.transform.Find("Product ground").GetComponent<MeshRenderer>().shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off),
                    "ADR-138: the flat yard pad casts no shadow.");
                Assert.That(view.transform.Find("Product apron").GetComponent<MeshRenderer>().shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off));
                bool sawMetal = false, sawTrim = false;
                for (int i = 0; i < solidsMats.Length; i++)
                {
                    Color c = solidsMats[i].GetColor("_BaseColor");
                    if (Approximately(c, ProductSurfaceResponse.CoverMetal.BaseColor)) sawMetal = true;
                    if (Approximately(c, ProductSurfaceResponse.TrimPlaster.BaseColor)) sawTrim = true;
                }
                Assert.That(sawMetal, Is.True, "Metal cover submesh material missing on packaged solids.");
                Assert.That(sawTrim, Is.True, "Trim plaster submesh material missing on packaged solids.");
                view.ClearVisuals();
                Assert.That(view.GetComponentsInChildren<MeshRenderer>().Length, Is.Zero);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static bool Approximately(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.0001f && Mathf.Abs(a.g - b.g) < 0.0001f &&
            Mathf.Abs(a.b - b.b) < 0.0001f && Mathf.Abs(a.a - b.a) < 0.0001f;

        [Test]
        public void InvalidCompanionCannotSilentlyBecomeFlatMaterial()
        {
            var owned = new List<Object>();
            try
            {
                var albedo = Plane("rgba8-srgb", new byte[] { 140, 130, 120, 255 });
                var invalidNormal = Plane("rgba8-linear", new byte[] { 128, 128, 255, 128 });
                Assert.Throws<InvalidOperationException>(() => ProductSurfaceMaterial.Create(
                    Shader.Find("Universal Render Pipeline/Lit"), albedo, invalidNormal, null, "Invalid surface", 1,
                    value => owned.Add(value)));
                var wrongSize = new MaterialData(1, 1, "rgba8-linear", new[] { new byte[] { 0, 255, 200, 255 } });
                Assert.Throws<InvalidOperationException>(() => ProductSurfaceMaterial.Create(
                    Shader.Find("Universal Render Pipeline/Lit"), albedo, null, wrongSize, "Invalid mask", 1,
                    value => owned.Add(value)));
            }
            finally { foreach (Object value in owned) if (value != null) Object.DestroyImmediate(value); }
        }

        [Test]
        public void ReinstallAndClearReleasePreviousMaterialTextureAndMeshResources()
        {
            var hash = ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("product-surface-lifecycle"));
            var visuals = PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound", "low", hash));
            var boxes = new[] { new CollisionBox(1001, 2001, 1, new Float3(0, 1, 0), new Float3(2, 2, 2), true) };
            var root = new GameObject("Product surface lifetime");
            try
            {
                ProductMapView view = ProductMapView.Create(root.transform);
                view.Install(boxes, null, "training-compound", visuals);
                Assert.That(view.transform.Find("Product map solids").GetComponentInChildren<MeshRenderer>()
                    .sharedMaterial.GetTextureScale("_BaseMap"), Is.EqualTo(new Vector2(.25f, .25f)),
                    "Metric map UVs must retain the numeric four-metre material scale (ADR-106).");
                Material previous = view.transform.Find("Product ground").GetComponent<MeshRenderer>().sharedMaterial;
                Texture previousTexture = previous.GetTexture("_BaseMap");
                Mesh previousMesh = view.transform.Find("Product ground").GetComponent<MeshFilter>().sharedMesh;
                view.Install(boxes, null, "training-compound", visuals);
                Assert.That(previous == null && previousTexture == null && previousMesh == null, Is.True,
                    "Replacing a map must release its prior GPU resources.");
                Material current = view.transform.Find("Product ground").GetComponent<MeshRenderer>().sharedMaterial;
                Texture currentTexture = current.GetTexture("_BaseMap");
                view.ClearVisuals();
                Assert.That(view.VisualsBound, Is.False);
                Assert.That(current == null && currentTexture == null, Is.True);
                Assert.That(view.GetComponentsInChildren<MeshRenderer>().Length, Is.Zero);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static MaterialData Plane(string format, byte[] pixel)
        {
            var first = new byte[16];
            for (int i = 0; i < 4; i++) Array.Copy(pixel, 0, first, i * 4, 4);
            return new MaterialData(2, 2, format, new[] { first, pixel });
        }
    }
}
