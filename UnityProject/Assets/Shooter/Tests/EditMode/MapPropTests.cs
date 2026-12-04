#nullable enable
using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shooter.Contracts;
using Shooter.Generation.Environment;
using Shooter.Presentation.Rendering;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests
{
    /// <summary>ADR-156: licensed Poly Haven props draw block cover inside its collision box.</summary>
    public sealed class MapPropTests
    {
        [Test]
        public void EveryPropModelLoadsWithTheMapSurfaceMaterialAndItsMeasuredSize()
        {
            var nominal = new Dictionary<CoverPropKind, Vector3>
            {
                [CoverPropKind.WoodenCrate] = new Vector3(CoverPropDressing.CrateX, CoverPropDressing.CrateY, CoverPropDressing.CrateZ),
                [CoverPropKind.CementBag] = new Vector3(CoverPropDressing.BagX, CoverPropDressing.BagY, CoverPropDressing.BagZ) / 1.35f,
                [CoverPropKind.BarrelA] = new Vector3(CoverPropDressing.BarrelADiameter, CoverPropDressing.BarrelAHeight, CoverPropDressing.BarrelADiameter),
                [CoverPropKind.BarrelB] = new Vector3(CoverPropDressing.BarrelBDiameter, CoverPropDressing.BarrelBHeight, CoverPropDressing.BarrelBDiameter),
            };
            foreach (var kind in nominal.Keys)
            {
                var source = ProductMapProps.Load(kind);
                Assert.That(source.Material.shader.name, Is.EqualTo("Shooter/MapSurface"), kind.ToString());
                Assert.That(source.Material.GetTexture("_BaseMap"), Is.Not.Null);
                Assert.That(source.Material.IsKeywordEnabled("_NORMALMAP"));
                Assert.That(source.Triangles, Is.InRange(500, 6000), kind.ToString());
                var size = source.Bounds.size;
                Assert.That(size.x, Is.EqualTo(nominal[kind].x).Within(0.02f), kind + " x");
                Assert.That(size.y, Is.EqualTo(nominal[kind].y).Within(0.02f), kind + " y");
                Assert.That(size.z, Is.EqualTo(nominal[kind].z).Within(0.02f), kind + " z");
            }
        }

        [Test]
        public void VehiclesAndContainersFillTheirBoxesAndWindowSillsAreNotProps()
        {
            var boxes = new List<CollisionBox>
            {
                // ADR-158: a sill-shaped cover slab is part of its wall; no prop is drawn for it.
                new CollisionBox(1, 1, ArenaBoxBuilder.TagCover, new Float3(3f, 0.55f, 1f), new Float3(1.6f, 1.1f, 0.4f), true),
                new CollisionBox(2, 2, ArenaBoxBuilder.TagSolid, new Float3(-9f, 2.6f, -20f), new Float3(6f, 5.2f, 2.5f), true),
            };
            var vehicles = new[]
            {
                new MapPresentationFeatures.Vehicle(ArenaFeatureKind.Truck, new Float3(20f, 1.4f, 0f), new Float3(6f, 2.8f, 2.4f), 1f),
                new MapPresentationFeatures.Vehicle(ArenaFeatureKind.Trailer, new Float3(0f, 1.5f, 30f), new Float3(2.5f, 3f, 9f), -1f),
                new MapPresentationFeatures.Vehicle(ArenaFeatureKind.Tanker, new Float3(40f, 1.6f, 0f), new Float3(9f, 3.2f, 2.6f), 1f),
            };
            var owned = new List<Object>();
            var parent = new GameObject("map vehicle test");
            try
            {
                var root = ProductMapProps.Build(parent.transform, boxes, new HashSet<ulong>(), vehicles, owned.Add, out int count, out int props, out _);
                Assert.That(count, Is.EqualTo(4));
                Assert.That(props, Is.EqualTo(5), "two stacked containers");
                var expected = new[]
                {
                    new Bounds(new Vector3(-9f, 2.6f, -20f), new Vector3(6f, 5.2f, 2.5f)),
                    new Bounds(new Vector3(20f, 1.4f, 0f), new Vector3(6f, 2.8f, 2.4f)),
                    new Bounds(new Vector3(0f, 1.5f, 30f), new Vector3(2.5f, 3f, 9f)),
                    new Bounds(new Vector3(40f, 1.6f, 0f), new Vector3(9f, 3.2f, 2.6f)),
                };
                for (int i = 0; i < 4; i++)
                {
                    var renderer = root!.transform.GetChild(i).GetComponent<MeshRenderer>();
                    var bounds = renderer.bounds;
                    Assert.That(Vector3.Distance(bounds.center, expected[i].center), Is.LessThan(0.02f), renderer.name);
                    Assert.That(Vector3.Distance(bounds.size, expected[i].size), Is.LessThan(0.04f), renderer.name);
                    Assert.That(renderer.sharedMaterials.Length, Is.EqualTo(renderer.GetComponent<MeshFilter>().sharedMesh.subMeshCount));
                }
                Assert.That(root!.transform.GetChild(2).GetComponent<MeshRenderer>().sharedMaterials.Length, Is.EqualTo(2), "the trailer has two materials");
                Assert.That(root.transform.GetChild(3).GetComponent<MeshRenderer>().sharedMaterials.Length, Is.LessThan(12), "the tanker's same-looking materials are merged");
            }
            finally
            {
                foreach (var o in owned) Object.DestroyImmediate(o);
                Object.DestroyImmediate(parent);
            }
        }

        [Test]
        public void ADressedBlockIsOneRendererWhoseBoundsStayInsideTheCollisionBox()
        {
            var boxes = new List<CollisionBox>();
            for (ulong id = 1; id <= 8; id++)
                boxes.Add(new CollisionBox(id, id, ArenaBoxBuilder.TagCover, new Float3(id * 5f, 0.6f, 2f), new Float3(2.5f, 1.2f, 1.2f), true));
            boxes.Add(new CollisionBox(20, 20, ArenaBoxBuilder.TagCover, new Float3(0f, 0.6f, 9f), new Float3(0.8f, 1.2f, 1.6f), true));
            var owned = new List<Object>();
            var parent = new GameObject("map prop test");
            try
            {
                var root = ProductMapProps.Build(parent.transform, boxes, new HashSet<ulong> { 8 }, Array.Empty<MapPresentationFeatures.Vehicle>(), owned.Add, out int boxCount, out int propCount, out int triangles);
                Assert.That(root, Is.Not.Null);
                Assert.That(boxCount, Is.EqualTo(7), "the 0.8 m slab and the feature-dressed box keep their own drawing");
                Assert.That(root!.transform.childCount, Is.EqualTo(7));
                Assert.That(propCount, Is.GreaterThan(7));
                Assert.That(triangles, Is.LessThan(400000));
                var kinds = new HashSet<string>();
                for (int i = 0; i < 7; i++)
                {
                    var renderer = root.transform.GetChild(i).GetComponent<MeshRenderer>();
                    kinds.Add(renderer.sharedMaterial.name);
                    var bounds = renderer.bounds; var box = boxes[i];
                    Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(box.Center.X - 1.25f - 0.02f));
                    Assert.That(bounds.max.x, Is.LessThanOrEqualTo(box.Center.X + 1.25f + 0.02f));
                    Assert.That(bounds.min.y, Is.GreaterThanOrEqualTo(-0.02f));
                    Assert.That(bounds.max.y, Is.EqualTo(1.2f).Within(0.03f));
                    Assert.That(bounds.min.z, Is.GreaterThanOrEqualTo(2f - 0.6f - 0.02f));
                    Assert.That(bounds.max.z, Is.LessThanOrEqualTo(2f + 0.6f + 0.02f));
                }
                Assert.That(kinds.Count, Is.GreaterThanOrEqualTo(2), "blocks vary");
            }
            finally
            {
                foreach (var o in owned) Object.DestroyImmediate(o);
                Object.DestroyImmediate(parent);
            }
        }
    }
}
