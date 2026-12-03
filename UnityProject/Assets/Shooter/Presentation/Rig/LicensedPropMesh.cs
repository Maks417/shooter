#nullable enable
using System;
using System.Collections.Generic;
using Shooter.Contracts;
using Shooter.Presentation.View;
using UnityEngine;

namespace Shooter.Presentation.Rig
{
    /// <summary>
    /// ADR-152/153: a licensed model baked into the packaged weapon mesh's own space, so it draws wherever that mesh did:
    /// the first-person hand, third-person hands, dropped weapons, the thrown grenade and the HUD and kill-feed icons.
    /// The source is a pinned .glb (<c>GlbArtImporter</c>: every mesh node, merged) or, for a weapon whose definition says
    /// <c>fromView</c>, the weapon's own licensed first-person pack (only its gun slots) posed at rest in its weapon bone's
    /// frame. Vertices go from their node through the model root into weapon space by <see cref="LicensedPropDefinition"/>'s
    /// placement. A gun's magazine and cycle part become meshes of their own (the reload carries the magazine, the cycle
    /// motion moves the bolt or slide). The imported materials are drawn as they are: art that does not load fails,
    /// with no procedural fallback.
    /// </summary>
    public sealed class LicensedPropMesh
    {
        public Mesh Mesh { get; }
        public Material[] Materials { get; }
        public Mesh? Magazine { get; }
        public Material[]? MagazineMaterials { get; }
        public Mesh? Cycle { get; }
        public Material[]? CycleMaterials { get; }
        /// <summary>The baked body in weapon space (grip measurement: <see cref="AuthoredHandGrip"/>).</summary>
        public MeshData Body { get; }
        public MeshData? MagazineData { get; }
        public MeshData? CycleData { get; }
        /// <summary>
        /// The ADR-085 HUD icon trace. A gun is traced as it lies (MeshSilhouette draws +Z right, +Y up); a prop is turned a
        /// quarter around +Y so its +X side faces the icon's right (the RGD-5's spoon and ring stand out in profile).
        /// </summary>
        public MeshData Silhouette { get; }
        /// <summary>ADR-153: the bore's front end (centre of the frontmost vertices) in weapon space.</summary>
        public Float3 Muzzle { get; }

        private LicensedPropMesh(Part body, Part? magazine, Part? cycle, MeshData silhouette, Float3 muzzle)
        {
            Mesh = body.Mesh; Materials = body.Materials; Body = body.Data;
            Magazine = magazine?.Mesh; MagazineMaterials = magazine?.Materials; MagazineData = magazine?.Data;
            Cycle = cycle?.Mesh; CycleMaterials = cycle?.Materials; CycleData = cycle?.Data;
            Silhouette = silhouette; Muzzle = muzzle;
        }

        private sealed class Part
        {
            public Mesh Mesh = null!; public Material[] Materials = null!; public MeshData Data = null!;
        }

        /// <summary>Triangles of one source surface, already in weapon space, each tagged with the part it belongs to.</summary>
        private sealed class Piece
        {
            public Vector3[] Vertices = null!;
            public Vector3[] Normals = null!;
            public Vector2[] Uv = null!;
            public readonly List<(int[] triangles, Material material, byte[] parts)> Submeshes = new List<(int[], Material, byte[])>();
        }

        private const byte BodyPart = 0, MagazinePart = 1, CyclePart = 2, Dropped = 255;

        /// <summary>Loads and bakes <paramref name="definition"/>; created meshes and materials go to <paramref name="own"/>.</summary>
        public static LicensedPropMesh Load(LicensedPropDefinition definition, Action<UnityEngine.Object> own)
        {
            var placement = Placement(definition);
            if (placement.determinant <= 0f) throw new InvalidOperationException("ADR-152: a prop placement must not mirror the model.");
            var pieces = definition.FromView is DefinitionId weapon
                ? FromView(definition, weapon, placement, own)
                : FromModel(definition, placement, own);
            var body = Build(pieces, BodyPart, "Licensed prop " + definition.MeshKey + " (ADR-153)", own)
                ?? throw new InvalidOperationException("ADR-153: " + Describe(definition) + " has no body triangles.");
            var magazine = Build(pieces, MagazinePart, "Licensed prop " + definition.MeshKey + " magazine (ADR-153)", own, definition.Magazine?.Move);
            var cycle = Build(pieces, CyclePart, "Licensed prop " + definition.MeshKey + " cycle (ADR-153)", own, definition.Cycle?.Move);
            if (definition.Magazine != null && magazine == null) throw new InvalidOperationException("ADR-153: " + Describe(definition) + " magazine selector matched no triangles.");
            if (definition.Cycle != null && cycle == null) throw new InvalidOperationException("ADR-153: " + Describe(definition) + " cycle selector matched no triangles.");
            var traced = new List<MeshData> { body.Data };
            if (magazine != null) traced.Add(magazine.Data);
            if (cycle != null) traced.Add(cycle.Data);
            return new LicensedPropMesh(body, magazine, cycle, Trace(traced, quarterTurn: !definition.IsGun), Front(body.Data));
        }

        private static string Describe(LicensedPropDefinition d) => d.ModelPath ?? ("the " + d.FromView + " pack");

        /// <summary>A pinned .glb: every mesh node (static or skinned at its bind pose), placed into weapon space.</summary>
        private static List<Piece> FromModel(LicensedPropDefinition definition, Matrix4x4 placement, Action<UnityEngine.Object> own)
        {
            string path = definition.ModelPath!;
            var prefab = Resources.Load<GameObject>(path) ?? throw new InvalidOperationException("ADR-152: prop art missing: " + path);
            var pieces = new List<Piece>();
            // ADR-153: a .fbx model's imported materials only name its slots; each becomes a MapSurface material from the
            // slot's pinned textures, and a slot the definition does not list is an error (no untextured fallback).
            var bySlot = new Dictionary<string, Material>(StringComparer.Ordinal);
            var used = new HashSet<string>(StringComparer.Ordinal);
            Material Slot(Material imported)
            {
                string slot = imported.name;
                if (bySlot.TryGetValue(slot, out var built)) return built;
                foreach (var names in definition.Slots)
                    if (string.Equals(names.Slot, slot, StringComparison.Ordinal))
                    { used.Add(slot); return bySlot[slot] = LicensedWeaponRig.SlotMaterial(definition.Resource!, names, own); }
                throw new InvalidOperationException("ADR-153: " + path + " material slot " + slot + " is not listed in visual.licensedProp.slots.");
            }
            // ADR-153: a finish replaces a .glb material by a changed copy (one per material, shared by every node).
            var finished = new Dictionary<Material, Material>();
            var finishUsed = new HashSet<string>(StringComparer.Ordinal);
            Material Finish(Material imported)
            {
                if (finished.TryGetValue(imported, out var done)) return done;
                Material result = imported;
                foreach (var f in definition.Finishes)
                {
                    if (!string.Equals(f.Material, imported.name, StringComparison.Ordinal)) continue;
                    finishUsed.Add(f.Material);
                    result = new Material(imported) { name = imported.name + " (ADR-153 finish)" };
                    if (f.Tint is Float3 t && result.HasProperty("_BaseColor"))
                    {
                        var c = result.GetColor("_BaseColor");
                        result.SetColor("_BaseColor", new Color(c.r * t.X, c.g * t.Y, c.b * t.Z, c.a));
                    }
                    if (f.Metallic is float m) result.SetFloat("_Metallic", m);
                    if (f.Smoothness is float s) result.SetFloat("_Smoothness", s);
                    own(result);
                    break;
                }
                return finished[imported] = result;
            }
            foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
            {
                Mesh? source = renderer is SkinnedMeshRenderer skinned ? skinned.sharedMesh : renderer.GetComponent<MeshFilter>()?.sharedMesh;
                if (source == null) continue;
                if (!source.isReadable) throw new InvalidOperationException("ADR-152: " + path + " mesh " + source.name + " is not readable.");
                var materials = renderer.sharedMaterials;
                if (materials.Length != source.subMeshCount || Array.Exists(materials, m => m == null))
                    throw new InvalidOperationException("ADR-152: " + path + " needs one material per submesh (" + renderer.name + ").");
                materials = definition.Slots.Count > 0 ? Array.ConvertAll(materials, Slot) : Array.ConvertAll(materials, Finish);
                // A skinned node of a static model sits at its bind pose: the mesh's own space is its node's space.
                var toWeapon = placement * ModelFromNode(renderer.transform, prefab.transform);
                bool namedPart(LicensedPartSelector? s) => s != null && s.ByNodes && UnderNamed(renderer.transform, prefab.transform, s.NodeNames);
                byte nodePart = namedPart(definition.Hide) ? Dropped : namedPart(definition.Magazine) ? MagazinePart
                    : namedPart(definition.Cycle) ? CyclePart : BodyPart;
                var piece = Transformed(source.vertices, source.normals, source.uv, toWeapon);
                for (int sub = 0; sub < source.subMeshCount; sub++)
                {
                    var triangles = source.GetTriangles(sub);
                    var parts = new byte[triangles.Length / 3];
                    for (int t = 0; t < parts.Length; t++)
                    {
                        byte part = nodePart;
                        if (part == BodyPart)
                        {
                            var c = Centroid(piece.Vertices, triangles, t);
                            if (definition.Hide is { HasBox: true } h && h.Contains(c)) part = Dropped;
                            else if (definition.Magazine is { HasBox: true } m && m.Contains(c)) part = MagazinePart;
                            else if (definition.Cycle is { HasBox: true } y && y.Contains(c)) part = CyclePart;
                        }
                        parts[t] = part;
                    }
                    piece.Submeshes.Add((triangles, materials[sub], parts));
                }
                pieces.Add(piece);
            }
            if (pieces.Count == 0) throw new InvalidOperationException("ADR-152: " + path + " holds no mesh.");
            foreach (var f in definition.Finishes)
                if (!finishUsed.Contains(f.Material)) throw new InvalidOperationException("ADR-153: " + path + " has no material " + f.Material + " to finish.");
            foreach (var names in definition.Slots)
                if (!used.Contains(names.Slot)) throw new InvalidOperationException("ADR-153: " + path + " has no material slot " + names.Slot);
            return pieces;
        }

        /// <summary>
        /// ADR-153: the weapon's own licensed first-person pack, gun slots only, posed at the start of its idle clip and
        /// read in its weapon bone's frame (metres, bone rotation). Triangles carried by the magazine bone (skin weight or
        /// parenting) become the magazine; a spare magazine the reload brings in is left out.
        /// </summary>
        private static List<Piece> FromView(LicensedPropDefinition definition, DefinitionId weapon, Matrix4x4 placement, Action<UnityEngine.Object> own)
        {
            var view = LicensedViewDefinitions.For(weapon) ?? throw new InvalidOperationException("ADR-153: " + weapon + " has no licensed pack to bake.");
            if (view.Slots.Count == 0) throw new InvalidOperationException("ADR-153: " + weapon + " pack draws no gun of its own.");
            var holder = new GameObject("ADR-153 bake " + weapon);
            holder.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                using var rig = LicensedWeaponRig.Load(view.Resource, view.Model, holder.transform, own, view.Slots, view.CameraBone, view.ClipFolder);
                rig.Sample(view.ClipFor(LicensedClipRole.Idle), 0f);
                var bone = rig.Bone(view.WeaponBone) ?? throw new InvalidOperationException("ADR-153: " + weapon + " has no weapon bone " + view.WeaponBone);
                // A pack without a magazine (the knife) names its weapon bone as the magazine: nothing splits off.
                var magazineBone = view.MagazineBone == view.WeaponBone ? null : rig.Bone(view.MagazineBone);
                var spareBone = view.SpareMagazineBone != null ? rig.Bone(view.SpareMagazineBone) : null;
                var weaponFromWorld = Matrix4x4.TRS(bone.position, bone.rotation, Vector3.one).inverse;
                var pieces = new List<Piece>();
                foreach (var renderer in rig.Renderers)
                {
                    if (spareBone != null && renderer.transform.IsChildOf(spareBone)) continue;
                    Mesh source; Matrix4x4 worldFromMesh; BoneWeight[]? weights = null; Transform[]? bones = null;
                    if (renderer is SkinnedMeshRenderer skinned)
                    {
                        source = new Mesh();
                        skinned.BakeMesh(source, false);
                        // BakeMesh leaves the renderer's own scale out.
                        worldFromMesh = Matrix4x4.TRS(renderer.transform.position, renderer.transform.rotation, Vector3.one);
                        weights = skinned.sharedMesh.boneWeights; bones = skinned.bones;
                    }
                    else
                    {
                        source = renderer.GetComponent<MeshFilter>()!.sharedMesh;
                        worldFromMesh = renderer.transform.localToWorldMatrix;
                    }
                    try
                    {
                        var piece = Transformed(source.vertices, source.normals, source.uv, placement * weaponFromWorld * worldFromMesh);
                        bool rigidMagazine = magazineBone != null && renderer.transform.IsChildOf(magazineBone);
                        var materials = renderer.sharedMaterials;
                        for (int sub = 0; sub < source.subMeshCount && sub < materials.Length; sub++)
                        {
                            var triangles = source.GetTriangles(sub);
                            var parts = new byte[triangles.Length / 3];
                            for (int t = 0; t < parts.Length; t++)
                            {
                                if (rigidMagazine) { parts[t] = MagazinePart; continue; }
                                if (weights == null || bones == null) continue;
                                var carrier = Carrier(weights, bones, triangles, t);
                                if (carrier == null) continue;
                                if (spareBone != null && carrier.IsChildOf(spareBone)) parts[t] = Dropped;
                                else if (magazineBone != null && carrier.IsChildOf(magazineBone)) parts[t] = MagazinePart;
                            }
                            piece.Submeshes.Add((triangles, materials[sub], parts));
                        }
                        pieces.Add(piece);
                    }
                    finally { if (renderer is SkinnedMeshRenderer) UnityEngine.Object.DestroyImmediate(source); }
                }
                return pieces;
            }
            finally
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(holder); else UnityEngine.Object.DestroyImmediate(holder);
            }
        }

        /// <summary>The bone carrying most of a triangle's skin weight.</summary>
        private static Transform? Carrier(BoneWeight[] weights, Transform[] bones, int[] triangles, int t)
        {
            var sums = new Dictionary<int, float>();
            for (int k = 0; k < 3; k++)
            {
                int v = triangles[t * 3 + k];
                if (v >= weights.Length) continue;
                var w = weights[v];
                void Add(int i, float x) { if (x > 0f) sums[i] = (sums.TryGetValue(i, out var s) ? s : 0f) + x; }
                Add(w.boneIndex0, w.weight0); Add(w.boneIndex1, w.weight1); Add(w.boneIndex2, w.weight2); Add(w.boneIndex3, w.weight3);
            }
            int best = -1; float most = 0f;
            foreach (var pair in sums) if (pair.Value > most) { most = pair.Value; best = pair.Key; }
            return best >= 0 && best < bones.Length ? bones[best] : null;
        }

        private static Piece Transformed(Vector3[] vertices, Vector3[] normals, Vector2[] uv, Matrix4x4 m)
        {
            var normalMatrix = m.inverse.transpose;
            var p = new Piece { Vertices = new Vector3[vertices.Length], Normals = new Vector3[vertices.Length], Uv = new Vector2[vertices.Length] };
            for (int i = 0; i < vertices.Length; i++)
            {
                p.Vertices[i] = m.MultiplyPoint3x4(vertices[i]);
                p.Normals[i] = i < normals.Length ? normalMatrix.MultiplyVector(normals[i]).normalized : Vector3.up;
                p.Uv[i] = i < uv.Length ? uv[i] : Vector2.zero;
            }
            return p;
        }

        private static Float3 Centroid(Vector3[] v, int[] triangles, int t)
        {
            var c = (v[triangles[t * 3]] + v[triangles[t * 3 + 1]] + v[triangles[t * 3 + 2]]) / 3f;
            return new Float3(c.x, c.y, c.z);
        }

        /// <summary>One mesh of every triangle tagged <paramref name="part"/>, one submesh per distinct material; null when none.</summary>
        private static Part? Build(List<Piece> pieces, byte part, string label, Action<UnityEngine.Object> own, LicensedPartMove? move = null)
        {
            var vertices = new List<Vector3>(); var normals = new List<Vector3>(); var uv = new List<Vector2>();
            var byMaterial = new List<(Material material, List<int> indices)>();
            foreach (var piece in pieces)
            {
                var remap = new Dictionary<int, int>();
                foreach (var (triangles, material, parts) in piece.Submeshes)
                {
                    List<int>? target = null;
                    for (int t = 0; t < parts.Length; t++)
                    {
                        if (parts[t] != part) continue;
                        if (target == null)
                        {
                            int slot = byMaterial.FindIndex(e => e.material == material);
                            if (slot < 0) { byMaterial.Add((material, new List<int>())); slot = byMaterial.Count - 1; }
                            target = byMaterial[slot].indices;
                        }
                        for (int k = 0; k < 3; k++)
                        {
                            int source = triangles[t * 3 + k];
                            if (!remap.TryGetValue(source, out int index))
                            {
                                index = vertices.Count; remap[source] = index;
                                vertices.Add(piece.Vertices[source]); normals.Add(piece.Normals[source]); uv.Add(piece.Uv[source]);
                            }
                            target.Add(index);
                        }
                    }
                }
            }
            if (byMaterial.Count == 0) return null;
            if (move != null)
            {
                // ADR-153: a part modelled out of place is set where it belongs, as one rigid piece.
                var turn = Quaternion.Euler(move.RotationDegrees.X, move.RotationDegrees.Y, move.RotationDegrees.Z);
                var from = new Vector3(move.From.X, move.From.Y, move.From.Z); var to = new Vector3(move.To.X, move.To.Y, move.To.Z);
                for (int i = 0; i < vertices.Count; i++) { vertices[i] = to + turn * (vertices[i] - from); normals[i] = turn * normals[i]; }
            }
            var mesh = new Mesh { name = label };
            if (vertices.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uv);
            mesh.subMeshCount = byMaterial.Count;
            for (int s = 0; s < byMaterial.Count; s++) mesh.SetTriangles(byMaterial[s].indices, s, false);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            own(mesh);
            var positions = new Float3[vertices.Count];
            for (int i = 0; i < positions.Length; i++) positions[i] = new Float3(vertices[i].x, vertices[i].y, vertices[i].z);
            var all = new List<uint>();
            foreach (var e in byMaterial) foreach (var i in e.indices) all.Add((uint)i);
            return new Part { Mesh = mesh, Materials = byMaterial.ConvertAll(e => e.material).ToArray(), Data = Data(positions, all.ToArray()) };
        }

        /// <summary>Position-and-index mesh data (grip slicing and MeshSilhouette read only those; the other streams are placeholders).</summary>
        private static MeshData Data(Float3[] positions, uint[] indices)
        {
            var normals = new Float3[positions.Length];
            var tangents = new Float4[positions.Length];
            var uv = new Float2[positions.Length];
            for (int i = 0; i < positions.Length; i++) { normals[i] = new Float3(0f, 1f, 0f); tangents[i] = new Float4(1f, 0f, 0f, 1f); }
            return new MeshData(positions, normals, tangents, uv, indices, new[] { new Submesh(0, (uint)indices.Length, 0) });
        }

        /// <summary>The icon trace of the given parts; a prop's (x, y, z) becomes (−z, y, x), a proper rotation.</summary>
        private static MeshData Trace(List<MeshData> parts, bool quarterTurn)
        {
            var positions = new List<Float3>(); var indices = new List<uint>();
            foreach (var part in parts)
            {
                uint first = (uint)positions.Count;
                foreach (var p in part.Positions) positions.Add(quarterTurn ? new Float3(-p.Z, p.Y, p.X) : p);
                foreach (var i in part.Indices) indices.Add(first + i);
            }
            return Data(positions.ToArray(), indices.ToArray());
        }

        /// <summary>Icon-trace copy of baked prop vertices turned a quarter around +Y (kept for the ADR-152 tests).</summary>
        public static MeshData SilhouetteOf(Vector3[] vertices, int[] triangles)
        {
            var positions = new Float3[vertices.Length];
            for (int i = 0; i < vertices.Length; i++) positions[i] = new Float3(-vertices[i].z, vertices[i].y, vertices[i].x);
            var indices = new uint[triangles.Length];
            for (int i = 0; i < triangles.Length; i++) indices[i] = (uint)triangles[i];
            return Data(positions, indices);
        }

        /// <summary>The centre of the vertices within 1 cm of the frontmost one (+Z).</summary>
        private static Float3 Front(MeshData body)
        {
            float front = float.MinValue;
            foreach (var p in body.Positions) front = Math.Max(front, p.Z);
            double x = 0, y = 0; int n = 0;
            foreach (var p in body.Positions) if (p.Z > front - .01f) { x += p.X; y += p.Y; n++; }
            return n == 0 ? default : new Float3((float)(x / n), (float)(y / n), front);
        }

        /// <summary>Model root space to prop space: R · Scale · (p − Origin).</summary>
        public static Matrix4x4 Placement(LicensedPropDefinition definition)
        {
            var o = definition.Origin; var r = definition.RotationDegrees;
            return Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(r.X, r.Y, r.Z), Vector3.one * definition.Scale)
                * Matrix4x4.Translate(new Vector3(-o.X, -o.Y, -o.Z));
        }

        private static bool UnderNamed(Transform node, Transform root, IReadOnlyList<string> names)
        {
            for (var t = node; t != null && t != root; t = t.parent)
                for (int i = 0; i < names.Count; i++)
                    if (string.Equals(t.name, names[i], StringComparison.Ordinal)) return true;
            return false;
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
