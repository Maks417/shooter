#nullable enable
using System;
using System.Collections.Generic;
using Shooter.Generation.Environment;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shooter.Presentation.Rendering
{
    /// <summary>
    /// ADR-156: draws the licensed models that stand in for map objects. <see cref="CoverPropDressing"/> lays out
    /// the models of <see cref="CoverPropCatalog"/> in place of cover and cargo boxes, and the package's
    /// vehicle list places the catalog's vehicles. The packaged solids omit all of them; collision still has every box.
    /// Each box or vehicle is one combined mesh and one renderer, so it culls and takes its reflection probe on its
    /// own. A missing model is a failure, never a silent plain box.
    /// </summary>
    public static class ProductMapProps
    {
        public const string ResourceFolder = "EnvArt/props/";

        /// <summary>
        /// True when props draw this box: cover or cargo that no arena or Oil Depot dressing already draws
        /// (<paramref name="dressed"/> is the package's published dressed-box list, which the generator checks first).
        /// </summary>
        public static bool Draws(CollisionBox box, ICollection<ulong> dressed) => CoverPropDressing.Replaces(box) && !dressed.Contains(box.StableId);

        /// <summary>A model's mesh parts in the turned model space, their materials and the bounds of all parts.</summary>
        public sealed class Source
        {
            public readonly List<Mesh> Meshes = new List<Mesh>();
            public readonly List<Matrix4x4> ToRoot = new List<Matrix4x4>();
            public readonly List<int> MaterialIndex = new List<int>();
            public readonly List<Material> Materials = new List<Material>();
            public Material Material => Materials[0];
            public Bounds Bounds;
            public int Triangles;
        }

        public static Source Load(CoverPropModel model)
        {
            string path = ResourceFolder + model.ModelName;
            var prefab = Resources.Load<GameObject>(path);
            if (prefab == null) throw new InvalidOperationException("ADR-156: licensed map prop is missing: " + path);
            var source = new Source();
            var turn = Matrix4x4.Rotate(Quaternion.Euler(0f, model.TurnDegrees, 0f)) * prefab.transform.worldToLocalMatrix;
            bool any = false;
            var crcs = new List<int>();
            foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                var renderer = filter.GetComponent<MeshRenderer>();
                if (mesh == null || renderer == null || renderer.sharedMaterial == null || Skipped(filter.transform, prefab.transform, model)) continue;
                if (!mesh.isReadable) throw new InvalidOperationException("ADR-156: map prop mesh is not readable: " + path);
                var toRoot = turn * filter.transform.localToWorldMatrix;
                // Materials that differ only by name draw as one (the tanker names twelve over three textures).
                int crc = renderer.sharedMaterial.ComputeCRC();
                int material = crcs.IndexOf(crc);
                if (material < 0) { material = source.Materials.Count; source.Materials.Add(renderer.sharedMaterial); crcs.Add(crc); }
                source.Meshes.Add(mesh); source.ToRoot.Add(toRoot); source.MaterialIndex.Add(material);
                source.Triangles += (int)(mesh.GetIndexCount(0) / 3);
                foreach (var vertex in mesh.vertices)
                {
                    var p = toRoot.MultiplyPoint3x4(vertex);
                    if (!any) { source.Bounds = new Bounds(p, Vector3.zero); any = true; } else source.Bounds.Encapsulate(p);
                }
            }
            if (!any) throw new InvalidOperationException("ADR-156: map prop has no drawable mesh: " + path);
            return source;
        }

        private static bool Skipped(Transform node, Transform root, CoverPropModel model)
        {
            if (model.SkipNodes.Count == 0) return false;
            for (var t = node; t != null && t != root; t = t.parent)
                for (int i = 0; i < model.SkipNodes.Count; i++)
                    if (model.SkipNodes[i] == t.name) return true;
            return false;
        }

        /// <summary>Places the model so its bounds fill the prop's box.</summary>
        public static Matrix4x4 Fit(Source source, CoverProp prop)
        {
            var size = source.Bounds.size;
            var scale = new Vector3(prop.Size.X / size.x, prop.Size.Y / size.y, prop.Size.Z / size.z);
            return Matrix4x4.TRS(new Vector3(prop.Center.X, prop.Center.Y, prop.Center.Z), Quaternion.Euler(0f, prop.YawDegrees, 0f), scale)
                 * Matrix4x4.Translate(-source.Bounds.center);
        }

        /// <summary>
        /// Builds one renderer per dressed box and per licensed vehicle under a new root parented to
        /// <paramref name="parent"/>; null when the map has neither. <paramref name="own"/> receives every created mesh
        /// for the caller to destroy.
        /// </summary>
        public static GameObject? Build(Transform parent, IReadOnlyList<CollisionBox> boxes, ICollection<ulong> dressed,
            IReadOnlyList<MapPresentationFeatures.Vehicle> vehicles, Action<UnityEngine.Object> own, out int boxCount, out int propCount, out int triangles)
        {
            boxCount = 0; propCount = 0; triangles = 0;
            GameObject? root = null;
            var sources = new Dictionary<CoverPropModel, Source>();
            var layout = new List<CoverProp>();
            int vehicleIndex = 0;
            for (int i = 0; i < boxes.Count + vehicles.Count; i++)
            {
                layout.Clear();
                Vector3 origin; string label;
                if (i < boxes.Count)
                {
                    if (!Draws(boxes[i], dressed)) continue;
                    layout.AddRange(CoverPropDressing.Layout(boxes[i]));
                    origin = new Vector3(boxes[i].Center.X, boxes[i].Center.Y, boxes[i].Center.Z);
                    label = boxes[i].StableId.ToString(System.Globalization.CultureInfo.InvariantCulture);
                }
                else
                {
                    var vehicle = vehicles[i - boxes.Count];
                    if (!CoverPropDressing.LicensedVehicle(vehicle.Kind)) continue;
                    layout.Add(CoverPropDressing.Vehicle(vehicle.Kind, vehicle.Center, vehicle.Size, vehicle.Facing));
                    origin = new Vector3(vehicle.Center.X, vehicle.Center.Y, vehicle.Center.Z);
                    label = "vehicle " + (vehicleIndex++).ToString(System.Globalization.CultureInfo.InvariantCulture);
                }
                var model = layout[0].Model;
                if (!sources.TryGetValue(model, out var source)) sources.Add(model, source = Load(model));
                var mesh = Combine(source, layout, Matrix4x4.Translate(-origin), own);
                mesh.name = "Product map prop " + label;
                if (root == null) { root = new GameObject("Product map props") { layer = 11 }; root.transform.SetParent(parent, false); }
                var item = new GameObject("Product map prop " + source.Material.name + " " + label) { layer = 11 };
                item.transform.SetParent(root.transform, false);
                item.transform.position = origin;
                item.AddComponent<MeshFilter>().sharedMesh = mesh;
                item.AddComponent<MeshRenderer>().sharedMaterials = source.Materials.ToArray();
                boxCount++; propCount += layout.Count; triangles += layout.Count * source.Triangles;
            }
            return root;
        }

        /// <summary>One mesh with a submesh per model material, holding every prop of the layout.</summary>
        private static Mesh Combine(Source source, List<CoverProp> layout, Matrix4x4 toLocal, Action<UnityEngine.Object> own)
        {
            var perMaterial = new List<CombineInstance>();
            var temporary = new List<Mesh>();
            var part = new List<CombineInstance>();
            for (int material = 0; material < source.Materials.Count; material++)
            {
                part.Clear();
                foreach (var prop in layout)
                {
                    var fit = toLocal * Fit(source, prop);
                    for (int m = 0; m < source.Meshes.Count; m++)
                        if (source.MaterialIndex[m] == material) part.Add(new CombineInstance { mesh = source.Meshes[m], transform = fit * source.ToRoot[m] });
                }
                var merged = new Mesh { indexFormat = IndexFormat.UInt32 };
                merged.CombineMeshes(part.ToArray(), true, true);
                temporary.Add(merged);
                perMaterial.Add(new CombineInstance { mesh = merged, transform = Matrix4x4.identity });
            }
            Mesh mesh;
            if (temporary.Count == 1) { mesh = temporary[0]; temporary.Clear(); }
            else
            {
                mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(perMaterial.ToArray(), false, false);
            }
            foreach (var t in temporary) { if (Application.isPlaying) UnityEngine.Object.Destroy(t); else UnityEngine.Object.DestroyImmediate(t); }
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            own(mesh);
            return mesh;
        }
    }
}
