#nullable enable
using System;
using Shooter.Contracts;
using Shooter.Presentation.View;
using UnityEngine;

namespace Shooter.Presentation.Rig
{
    /// <summary>
    /// ADR-152: a licensed static prop model (the RGD-5) baked into the built-in prop's space, so it draws wherever the
    /// packaged prop mesh did: the first-person hand, third-person hands and the thrown grenade. The imported .glb
    /// (<c>GlbArtImporter</c>) holds exactly one mesh; its vertices are carried from the mesh node through the model root
    /// into prop space by <see cref="LicensedPropDefinition"/>'s placement. The imported materials (MapSurface with the
    /// pinned textures) are drawn as they are: a model that does not load fails, with no procedural fallback.
    /// </summary>
    public sealed class LicensedPropMesh
    {
        public Mesh Mesh { get; }
        public Material[] Materials { get; }
        /// <summary>
        /// The baked model for the ADR-085 HUD icon trace, turned a quarter around +Y so the prop's +X side faces the
        /// icon's right (<c>MeshSilhouette</c> draws +Z right, +Y up): the RGD-5's spoon and ring stand out in profile.
        /// </summary>
        public MeshData Silhouette { get; }

        private LicensedPropMesh(Mesh mesh, Material[] materials, MeshData silhouette) { Mesh = mesh; Materials = materials; Silhouette = silhouette; }

        /// <summary>Loads and bakes <paramref name="definition"/>; the created mesh goes to <paramref name="own"/>.</summary>
        public static LicensedPropMesh Load(LicensedPropDefinition definition, Action<UnityEngine.Object> own)
        {
            var prefab = Resources.Load<GameObject>(definition.ModelPath)
                ?? throw new InvalidOperationException("ADR-152: prop art missing: " + definition.ModelPath);
            var filters = prefab.GetComponentsInChildren<MeshFilter>(true);
            if (filters.Length != 1) throw new InvalidOperationException("ADR-152: " + definition.ModelPath + " must hold exactly one mesh, found " + filters.Length);
            var filter = filters[0];
            var source = filter.sharedMesh ?? throw new InvalidOperationException("ADR-152: " + definition.ModelPath + " has an empty mesh filter.");
            if (!source.isReadable) throw new InvalidOperationException("ADR-152: " + definition.ModelPath + " mesh is not readable.");
            var renderer = filter.GetComponent<MeshRenderer>()
                ?? throw new InvalidOperationException("ADR-152: " + definition.ModelPath + " mesh has no renderer.");
            var materials = renderer.sharedMaterials;
            if (materials.Length != source.subMeshCount || Array.Exists(materials, m => m == null))
                throw new InvalidOperationException("ADR-152: " + definition.ModelPath + " needs one material per submesh.");

            var placement = Placement(definition) * ModelFromNode(filter.transform, prefab.transform);
            if (placement.determinant <= 0f) throw new InvalidOperationException("ADR-152: a prop placement must not mirror the model.");
            var normalMatrix = placement.inverse.transpose;
            var vertices = source.vertices;
            for (int i = 0; i < vertices.Length; i++) vertices[i] = placement.MultiplyPoint3x4(vertices[i]);
            var normals = source.normals;
            for (int i = 0; i < normals.Length; i++) normals[i] = normalMatrix.MultiplyVector(normals[i]).normalized;

            var mesh = UnityEngine.Object.Instantiate(source);
            mesh.name = "Licensed prop " + definition.MeshKey + " (ADR-152)";
            mesh.vertices = vertices;
            if (normals.Length == vertices.Length) mesh.normals = normals; else mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            own(mesh);
            return new LicensedPropMesh(mesh, materials, SilhouetteOf(vertices, source.triangles));
        }

        /// <summary>Icon-trace copy of the baked vertices: prop (x, y, z) becomes (−z, y, x), a proper rotation.</summary>
        public static MeshData SilhouetteOf(Vector3[] vertices, int[] triangles)
        {
            var positions = new Float3[vertices.Length];
            for (int i = 0; i < vertices.Length; i++) positions[i] = new Float3(-vertices[i].z, vertices[i].y, vertices[i].x);
            var indices = new uint[triangles.Length];
            for (int i = 0; i < triangles.Length; i++) indices[i] = (uint)triangles[i];
            // MeshSilhouette reads positions and indices only; the other streams are placeholders.
            var normals = new Float3[vertices.Length];
            var tangents = new Float4[vertices.Length];
            var uv = new Float2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++) { normals[i] = new Float3(0f, 1f, 0f); tangents[i] = new Float4(1f, 0f, 0f, 1f); }
            return new MeshData(positions, normals, tangents, uv, indices, new[] { new Submesh(0, (uint)indices.Length, 0) });
        }

        /// <summary>Model root space to prop space: R · Scale · (p − Origin).</summary>
        public static Matrix4x4 Placement(LicensedPropDefinition definition)
        {
            var o = definition.Origin; var r = definition.RotationDegrees;
            return Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(r.X, r.Y, r.Z), Vector3.one * definition.Scale)
                * Matrix4x4.Translate(new Vector3(-o.X, -o.Y, -o.Z));
        }

        /// <summary>The mesh node's frame in the model root's frame (the prefab asset's own world matrices are not used).</summary>
        private static Matrix4x4 ModelFromNode(Transform node, Transform root)
        {
            var m = Matrix4x4.identity;
            for (var t = node; t != null && t != root; t = t.parent)
                m = Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale) * m;
            return m;
        }
    }
}
