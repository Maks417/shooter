#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shooter.Build
{
    /// <summary>
    /// ADR-144: code-owned importer for licensed binary glTF (.glb) art. The project has no glTF package (the toolchain
    /// is pinned), and the first-person arms pack ships only as .glb, so this reads the file as data:
    /// <list type="bullet">
    /// <item>the node tree becomes a GameObject hierarchy;</item>
    /// <item>skinned meshes become <see cref="SkinnedMeshRenderer"/>s with their joints, inverse bind matrices and up to four weights per vertex;</item>
    /// <item>materials become <c>Shooter/MapSurface</c> materials: base colour and normal textures, metallic and roughness factors, double-sided;</item>
    /// <item>a metallic-roughness map that varies across the surface becomes the packed Lit mask (R metallic, G occlusion 1,
    /// A smoothness; ADR-152); a flat one only scales the factors;</item>
    /// <item>embedded PNG/JPG images become BC7 textures in the <see cref="EnvironmentArtPostprocessor.MipmapLimitGroup"/> mipmap limit group (512 px on Low).</item>
    /// </list>
    /// glTF is right-handed, Unity left-handed: X is mirrored (positions, normals, rotations, bind matrices), triangle
    /// winding is reversed and V is flipped. Camera nodes are not imported. In a file with skins only the skinned meshes
    /// are (the arms pack's preview crosshair is not); a file without skins is a static prop (ADR-152: the RGD-5), whose
    /// meshes become <see cref="MeshRenderer"/>s on their nodes. Only files under <see cref="Root"/> are accepted. Sparse
    /// accessors, Draco and other extensions are rejected rather than guessed.
    /// </summary>
    [ScriptedImporter(3, "glb")]
    public sealed class GlbArtImporter : ScriptedImporter
    {
        public const string Root = "Assets/Shooter/Art/";

        public override void OnImportAsset(AssetImportContext ctx)
        {
            string path = ctx.assetPath.Replace('\\', '/');
            if (!path.StartsWith(Root, StringComparison.Ordinal)) throw new InvalidOperationException("ADR-144: .glb art is only imported under " + Root + ": " + path);
            var glb = GlbFile.Read(File.ReadAllBytes(ctx.assetPath));
            var built = Build(glb, Path.GetFileNameWithoutExtension(path));
            foreach (var texture in built.Textures) ctx.AddObjectToAsset("tex:" + texture.name, texture);
            foreach (var material in built.Materials) ctx.AddObjectToAsset("mat:" + material.name, material);
            foreach (var mesh in built.Meshes) ctx.AddObjectToAsset("mesh:" + mesh.name, mesh);
            ctx.AddObjectToAsset("root", built.Root);
            ctx.SetMainObject(built.Root);
        }

        public sealed class Built
        {
            public GameObject Root = null!;
            public readonly List<Mesh> Meshes = new List<Mesh>();
            public readonly List<Material> Materials = new List<Material>();
            public readonly List<Texture2D> Textures = new List<Texture2D>();
        }

        /// <summary>Builds the hierarchy, meshes, materials and textures of a parsed .glb (also used by tests).</summary>
        public static Built Build(GlbFile glb, string name)
        {
            var json = glb.Json;
            var built = new Built();
            var root = new GameObject(name);
            built.Root = root;
            var nodes = json.Get("nodes").Items;
            var transforms = new Transform[nodes.Count];
            for (int i = 0; i < nodes.Count; i++)
            {
                transforms[i] = new GameObject(nodes[i].String("name", "node" + i)).transform;
            }
            var parented = new bool[nodes.Count];
            for (int i = 0; i < nodes.Count; i++)
            {
                if (!nodes[i].Has("children")) continue;
                foreach (var child in nodes[i].Get("children").Items) { transforms[child.Int].SetParent(transforms[i], false); parented[child.Int] = true; }
            }
            int scene = json.Has("scene") ? json.Get("scene").Int : 0;
            var sceneRoots = json.Get("scenes").Items[scene].Get("nodes").Items;
            foreach (var r in sceneRoots) transforms[r.Int].SetParent(root.transform, false);
            for (int i = 0; i < nodes.Count; i++)
            {
                if (!parented[i] && transforms[i].parent == null) transforms[i].SetParent(root.transform, false);
                var (t, q, s) = LocalTrs(nodes[i]);
                transforms[i].localPosition = t; transforms[i].localRotation = q; transforms[i].localScale = s;
            }
            // Textures and materials.
            var images = json.Has("images") ? json.Get("images").Items : new List<GlbJson>();
            var textureSources = json.Has("textures") ? json.Get("textures").Items : new List<GlbJson>();
            var textureCache = new Dictionary<(int, bool), Texture2D>();
            Texture2D? Texture(GlbJson? info, bool linear)
            {
                if (info == null) return null;
                int textureIndex = info.Get("index").Int;
                int image = textureSources[textureIndex].Get("source").Int;
                if (textureCache.TryGetValue((image, linear), out var cached)) return cached;
                var bytes = glb.BufferView(images[image].Get("bufferView").Int);
                var texture = DecodeTexture(bytes, linear, name + "_image" + image + (linear ? "_linear" : "_srgb"));
                built.Textures.Add(texture);
                textureCache[(image, linear)] = texture;
                return texture;
            }
            var materials = new List<Material>();
            var shader = Shader.Find("Shooter/MapSurface") ?? throw new InvalidOperationException("Shooter/MapSurface shader missing.");
            if (json.Has("materials"))
            {
                int m = 0;
                foreach (var source in json.Get("materials").Items)
                {
                    var material = new Material(shader) { name = source.String("name", "material" + m) };
                    var pbr = source.Has("pbrMetallicRoughness") ? source.Get("pbrMetallicRoughness") : null;
                    Color baseColor = Color.white;
                    if (pbr != null && pbr.Has("baseColorFactor"))
                    {
                        var f = pbr.Get("baseColorFactor").Items;
                        baseColor = new Color(f[0].Float, f[1].Float, f[2].Float, f[3].Float);
                    }
                    material.SetColor("_BaseColor", baseColor.gamma);
                    var baseMap = Texture(pbr != null && pbr.Has("baseColorTexture") ? pbr.Get("baseColorTexture") : null, false);
                    if (baseMap != null) material.SetTexture("_BaseMap", baseMap);
                    float metallic = pbr != null && pbr.Has("metallicFactor") ? pbr.Get("metallicFactor").Float : 1f;
                    float roughness = pbr != null && pbr.Has("roughnessFactor") ? pbr.Get("roughnessFactor").Float : 1f;
                    // The metallic-roughness texture scales the factors per texel (G roughness, B metal). A flat map (the
                    // arms pack's 1-colour images) only scales the factors by its mean; one that varies (ADR-152: the
                    // RGD-5's painted body and bare fuse) becomes MapSurface's packed mask, smoothness in alpha.
                    Texture2D? mask = null;
                    if (pbr != null && pbr.Has("metallicRoughnessTexture"))
                    {
                        int image = textureSources[pbr.Get("metallicRoughnessTexture").Get("index").Int].Get("source").Int;
                        var bytes = glb.BufferView(images[image].Get("bufferView").Int);
                        mask = PackedMask(bytes, metallic, roughness, name + "_image" + image + "_mask");
                        if (mask == null) { var mean = MeanColor(bytes); metallic *= mean.b; roughness *= mean.g; }
                    }
                    if (mask != null)
                    {
                        built.Textures.Add(mask);
                        material.SetTexture("_MetallicGlossMap", mask);
                        material.SetFloat("_Metallic", 1f); material.SetFloat("_Smoothness", 1f);
                        material.EnableKeyword("_METALLICSPECGLOSSMAP");
                    }
                    else
                    {
                        material.SetFloat("_Metallic", Mathf.Clamp01(metallic));
                        material.SetFloat("_Smoothness", Mathf.Clamp01(1f - roughness));
                    }
                    var normal = Texture(source.Has("normalTexture") ? source.Get("normalTexture") : null, true);
                    if (normal != null)
                    {
                        material.SetTexture("_BumpMap", normal);
                        material.SetFloat("_BumpScale", source.Get("normalTexture").Has("scale") ? source.Get("normalTexture").Get("scale").Float : 1f);
                        material.EnableKeyword("_NORMALMAP");
                    }
                    if (source.Has("doubleSided") && source.Get("doubleSided").Bool) material.SetFloat("_Cull", (float)CullMode.Off);
                    materials.Add(material);
                    built.Materials.Add(material);
                    m++;
                }
            }
            // Skinned meshes (the node carrying both "mesh" and "skin"); camera nodes and unskinned meshes are skipped.
            var meshes = json.Has("meshes") ? json.Get("meshes").Items : new List<GlbJson>();
            var skins = json.Has("skins") ? json.Get("skins").Items : new List<GlbJson>();
            for (int i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                if (!node.Has("mesh") || !node.Has("skin")) continue;
                var skin = skins[node.Get("skin").Int];
                var joints = skin.Get("joints").Items;
                var bones = new Transform[joints.Count];
                for (int j = 0; j < bones.Length; j++) bones[j] = transforms[joints[j].Int];
                var inverseBinds = skin.Has("inverseBindMatrices") ? glb.Matrices(skin.Get("inverseBindMatrices").Int) : null;
                var bindposes = new Matrix4x4[bones.Length];
                for (int j = 0; j < bones.Length; j++) bindposes[j] = inverseBinds != null ? Mirror(inverseBinds[j]) : Matrix4x4.identity;
                var source = meshes[node.Get("mesh").Int];
                int p = 0;
                foreach (var primitive in source.Get("primitives").Items)
                {
                    var mesh = BuildPrimitive(glb, primitive, transforms[i].name + (p == 0 ? "" : "_" + p));
                    mesh.bindposes = bindposes;
                    built.Meshes.Add(mesh);
                    // The renderer sits at the root (identity): glTF skins ignore the mesh node's own transform.
                    var go = new GameObject(mesh.name);
                    go.transform.SetParent(root.transform, false);
                    var renderer = go.AddComponent<SkinnedMeshRenderer>();
                    renderer.sharedMesh = mesh;
                    renderer.bones = bones;
                    renderer.rootBone = skin.Has("skeleton") ? transforms[skin.Get("skeleton").Int] : bones[0];
                    renderer.quality = SkinQuality.Bone4;
                    renderer.updateWhenOffscreen = true;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    renderer.sharedMaterial = primitive.Has("material") ? materials[primitive.Get("material").Int] : null;
                    p++;
                }
            }
            // ADR-152: a file without skins is a static prop; each mesh node draws its primitives in place.
            if (skins.Count == 0)
                for (int i = 0; i < nodes.Count; i++)
                {
                    var node = nodes[i];
                    if (!node.Has("mesh")) continue;
                    var primitives = meshes[node.Get("mesh").Int].Get("primitives").Items;
                    for (int p = 0; p < primitives.Count; p++)
                    {
                        var mesh = BuildPrimitive(glb, primitives[p], transforms[i].name + (p == 0 ? "" : "_" + p));
                        built.Meshes.Add(mesh);
                        var go = transforms[i].gameObject;
                        if (p > 0) { go = new GameObject(mesh.name); go.transform.SetParent(transforms[i], false); }
                        go.AddComponent<MeshFilter>().sharedMesh = mesh;
                        var renderer = go.AddComponent<MeshRenderer>();
                        renderer.sharedMaterial = primitives[p].Has("material") ? materials[primitives[p].Get("material").Int] : null;
                    }
                }
            return built;
        }

        private static Mesh BuildPrimitive(GlbFile glb, GlbJson primitive, string name)
        {
            if (primitive.Has("mode") && primitive.Get("mode").Int != 4) throw new FormatException("ADR-144: only triangle primitives are supported: " + name);
            var attributes = primitive.Get("attributes");
            var positions = glb.Floats(attributes.Get("POSITION").Int, 3);
            int count = positions.Length / 3;
            var vertices = new Vector3[count];
            for (int v = 0; v < count; v++) vertices[v] = new Vector3(-positions[v * 3], positions[v * 3 + 1], positions[v * 3 + 2]);
            var mesh = new Mesh { name = name, indexFormat = count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.vertices = vertices;
            if (attributes.Has("NORMAL"))
            {
                var n = glb.Floats(attributes.Get("NORMAL").Int, 3);
                var normals = new Vector3[count];
                for (int v = 0; v < count; v++) normals[v] = new Vector3(-n[v * 3], n[v * 3 + 1], n[v * 3 + 2]);
                mesh.normals = normals;
            }
            if (attributes.Has("TEXCOORD_0"))
            {
                var t = glb.Floats(attributes.Get("TEXCOORD_0").Int, 2);
                var uv = new Vector2[count];
                for (int v = 0; v < count; v++) uv[v] = new Vector2(t[v * 2], 1f - t[v * 2 + 1]);
                mesh.uv = uv;
            }
            int[] indices = primitive.Has("indices") ? glb.Ints(primitive.Get("indices").Int) : SequentialIndices(count);
            for (int t = 0; t + 2 < indices.Length; t += 3) (indices[t + 1], indices[t + 2]) = (indices[t + 2], indices[t + 1]);
            mesh.SetTriangles(indices, 0, true);
            if (attributes.Has("JOINTS_0") && attributes.Has("WEIGHTS_0"))
            {
                var joints = glb.Ints(attributes.Get("JOINTS_0").Int);
                var weights = glb.Floats(attributes.Get("WEIGHTS_0").Int, 4);
                var perVertex = new byte[count];
                var all = new List<BoneWeight1>(count * 4);
                for (int v = 0; v < count; v++)
                {
                    var slots = new List<BoneWeight1>(4);
                    float total = 0f;
                    for (int k = 0; k < 4; k++)
                    {
                        float w = weights[v * 4 + k];
                        if (w <= 0f) continue;
                        slots.Add(new BoneWeight1 { boneIndex = joints[v * 4 + k], weight = w });
                        total += w;
                    }
                    if (slots.Count == 0 || total <= 0f) throw new FormatException("ADR-144: vertex " + v + " of " + name + " has no skin weight.");
                    // Unity wants the influences of a vertex sorted by weight, heaviest first, and normalised.
                    slots.Sort((a, b) => b.weight.CompareTo(a.weight));
                    for (int k = 0; k < slots.Count; k++) { var s = slots[k]; s.weight /= total; all.Add(s); }
                    perVertex[v] = (byte)slots.Count;
                }
                using var counts = new Unity.Collections.NativeArray<byte>(perVertex, Unity.Collections.Allocator.Temp);
                using var flat = new Unity.Collections.NativeArray<BoneWeight1>(all.ToArray(), Unity.Collections.Allocator.Temp);
                mesh.SetBoneWeights(counts, flat);
            }
            if (!attributes.Has("NORMAL")) mesh.RecalculateNormals();
            // Mirroring flips the tangent frame's handedness; recomputing from normals and UVs is exact.
            if (attributes.Has("TEXCOORD_0")) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            return mesh;
        }

        private static int[] SequentialIndices(int count) { var a = new int[count]; for (int i = 0; i < count; i++) a[i] = i; return a; }

        /// <summary>A node's local translation, rotation and scale, mirrored from glTF's right-handed frame.</summary>
        public static (Vector3, Quaternion, Vector3) LocalTrs(GlbJson node)
        {
            if (node.Has("matrix"))
            {
                var m = Mirror(ReadMatrix(node.Get("matrix").Items));
                return (m.GetColumn(3), m.rotation, m.lossyScale);
            }
            Vector3 t = Vector3.zero; Quaternion q = Quaternion.identity; Vector3 s = Vector3.one;
            if (node.Has("translation")) { var a = node.Get("translation").Items; t = new Vector3(-a[0].Float, a[1].Float, a[2].Float); }
            if (node.Has("rotation")) { var a = node.Get("rotation").Items; q = new Quaternion(a[0].Float, -a[1].Float, -a[2].Float, a[3].Float); }
            if (node.Has("scale")) { var a = node.Get("scale").Items; s = new Vector3(a[0].Float, a[1].Float, a[2].Float); }
            return (t, q, s);
        }

        /// <summary>S·M·S with S = diag(−1, 1, 1, 1): the same transform expressed in the X-mirrored frame.</summary>
        public static Matrix4x4 Mirror(Matrix4x4 m)
        {
            var s = Matrix4x4.Scale(new Vector3(-1f, 1f, 1f));
            return s * m * s;
        }

        private static Matrix4x4 ReadMatrix(IReadOnlyList<GlbJson> a)
        {
            var m = new Matrix4x4();
            for (int c = 0; c < 4; c++) for (int r = 0; r < 4; r++) m[r, c] = a[c * 4 + r].Float; // column-major
            return m;
        }

        private static Texture2D DecodeTexture(byte[] bytes, bool linear, string name)
        {
            var decoded = new Texture2D(2, 2, TextureFormat.RGBA32, true, linear);
            if (!decoded.LoadImage(bytes, false)) throw new FormatException("ADR-144: undecodable image " + name);
            decoded.Apply(true, false);
            return Compress(decoded, linear, name);
        }

        /// <summary>Largest spread of a channel, in 8-bit levels, below which a metallic-roughness map counts as flat.</summary>
        public const int FlatMaskSpread = 8;

        /// <summary>
        /// ADR-152: the packed Lit mask of a glTF metallic-roughness image (B metal, G roughness, each times its factor):
        /// R metallic, G occlusion 1, A smoothness. Null when both channels are flat (within <see cref="FlatMaskSpread"/>).
        /// </summary>
        public static Texture2D? PackedMask(byte[] image, float metallicFactor, float roughnessFactor, string name)
        {
            var decoded = new Texture2D(2, 2, TextureFormat.RGBA32, true, true);
            if (!decoded.LoadImage(image, false)) { UnityEngine.Object.DestroyImmediate(decoded); throw new FormatException("ADR-152: undecodable metallic-roughness image " + name); }
            var pixels = decoded.GetPixels32(0);
            int minG = 255, maxG = 0, minB = 255, maxB = 0;
            foreach (var c in pixels) { minG = Math.Min(minG, c.g); maxG = Math.Max(maxG, c.g); minB = Math.Min(minB, c.b); maxB = Math.Max(maxB, c.b); }
            if (maxG - minG <= FlatMaskSpread && maxB - minB <= FlatMaskSpread) { UnityEngine.Object.DestroyImmediate(decoded); return null; }
            float metal = Mathf.Clamp01(metallicFactor), rough = Mathf.Clamp01(roughnessFactor);
            for (int i = 0; i < pixels.Length; i++)
            {
                var c = pixels[i];
                pixels[i] = new Color32((byte)Mathf.RoundToInt(c.b * metal), 255, 0, (byte)(255 - Mathf.RoundToInt(c.g * rough)));
            }
            decoded.SetPixels32(pixels, 0);
            decoded.Apply(true, false);
            return Compress(decoded, true, name);
        }

        private static Texture2D Compress(Texture2D decoded, bool linear, string name)
        {
            EditorUtility.CompressTexture(decoded, TextureFormat.BC7, TextureCompressionQuality.Normal);
            // Rebuilt with the art mipmap limit group so Low streams at most 512 px (ADR-139).
            var texture = new Texture2D(decoded.width, decoded.height, decoded.format, decoded.mipmapCount, linear, true,
                new MipmapLimitDescriptor(true, EnvironmentArtPostprocessor.MipmapLimitGroup))
            { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            texture.LoadRawTextureData(decoded.GetRawTextureData());
            texture.Apply(false, true);
            UnityEngine.Object.DestroyImmediate(decoded);
            return texture;
        }

        /// <summary>Mean colour of an embedded image, read from its smallest mip on the CPU.</summary>
        public static Color MeanColor(byte[] image)
        {
            var decoded = new Texture2D(2, 2, TextureFormat.RGBA32, true, true);
            try
            {
                if (!decoded.LoadImage(image, false)) throw new FormatException("ADR-144: undecodable metallic-roughness image.");
                decoded.Apply(true, false);
                var pixels = decoded.GetPixels(Math.Max(0, decoded.mipmapCount - 3));
                Color sum = Color.clear;
                foreach (var c in pixels) sum += c;
                return sum / pixels.Length;
            }
            finally { UnityEngine.Object.DestroyImmediate(decoded); }
        }
    }

    /// <summary>A parsed .glb: its JSON chunk and binary chunk, with typed accessor reads (ADR-144).</summary>
    public sealed class GlbFile
    {
        public GlbJson Json { get; }
        private readonly byte[] binary;
        private GlbFile(GlbJson json, byte[] binary) { Json = json; this.binary = binary; }

        public static GlbFile Read(byte[] data)
        {
            if (data.Length < 20 || Encoding.ASCII.GetString(data, 0, 4) != "glTF") throw new FormatException("Not a binary glTF file.");
            if (BitConverter.ToUInt32(data, 4) != 2) throw new FormatException("Only glTF 2.0 is supported.");
            if (BitConverter.ToUInt32(data, 8) != data.Length) throw new FormatException("glTF length header does not match the file.");
            int offset = 12;
            GlbJson? json = null; byte[] bin = Array.Empty<byte>();
            while (offset + 8 <= data.Length)
            {
                int length = (int)BitConverter.ToUInt32(data, offset);
                string type = Encoding.ASCII.GetString(data, offset + 4, 4);
                if (offset + 8 + length > data.Length) throw new FormatException("Truncated glTF chunk.");
                if (type == "JSON") json = GlbJson.Parse(Encoding.UTF8.GetString(data, offset + 8, length));
                else if (type == "BIN\0") { bin = new byte[length]; Buffer.BlockCopy(data, offset + 8, bin, 0, length); }
                offset += 8 + length;
            }
            if (json == null) throw new FormatException("glTF has no JSON chunk.");
            if (json.Has("extensionsRequired") && json.Get("extensionsRequired").Items.Count > 0)
                throw new FormatException("ADR-144: required glTF extensions are not supported.");
            foreach (var buffer in json.Get("buffers").Items)
                if (buffer.Has("uri")) throw new FormatException("ADR-144: external glTF buffers are not supported.");
            return new GlbFile(json, bin);
        }

        public byte[] BufferView(int index)
        {
            var view = Json.Get("bufferViews").Items[index];
            int offset = view.Has("byteOffset") ? view.Get("byteOffset").Int : 0, length = view.Get("byteLength").Int;
            var copy = new byte[length];
            Buffer.BlockCopy(binary, offset, copy, 0, length);
            return copy;
        }

        private (GlbJson accessor, int start, int stride, int components, int componentType, int count) Layout(int accessorIndex)
        {
            var accessor = Json.Get("accessors").Items[accessorIndex];
            if (accessor.Has("sparse")) throw new FormatException("ADR-144: sparse accessors are not supported.");
            int components = accessor.Get("type").Text switch
            {
                "SCALAR" => 1, "VEC2" => 2, "VEC3" => 3, "VEC4" => 4, "MAT4" => 16,
                var other => throw new FormatException("Unsupported accessor type " + other),
            };
            int componentType = accessor.Get("componentType").Int;
            int size = componentType switch { 5120 or 5121 => 1, 5122 or 5123 => 2, 5125 or 5126 => 4, _ => throw new FormatException("Bad component type") };
            var view = Json.Get("bufferViews").Items[accessor.Get("bufferView").Int];
            int start = (view.Has("byteOffset") ? view.Get("byteOffset").Int : 0) + (accessor.Has("byteOffset") ? accessor.Get("byteOffset").Int : 0);
            int stride = view.Has("byteStride") ? view.Get("byteStride").Int : size * components;
            int count = accessor.Get("count").Int;
            if (start + stride * (count - 1) + size * components > binary.Length) throw new FormatException("Accessor runs past the buffer.");
            return (accessor, start, stride, components, componentType, count);
        }

        private float Component(int at, int componentType, bool normalized) => componentType switch
        {
            5126 => BitConverter.ToSingle(binary, at),
            5121 => normalized ? binary[at] / 255f : binary[at],
            5123 => normalized ? BitConverter.ToUInt16(binary, at) / 65535f : BitConverter.ToUInt16(binary, at),
            5120 => normalized ? Math.Max((sbyte)binary[at] / 127f, -1f) : (sbyte)binary[at],
            5122 => normalized ? Math.Max(BitConverter.ToInt16(binary, at) / 32767f, -1f) : BitConverter.ToInt16(binary, at),
            5125 => BitConverter.ToUInt32(binary, at),
            _ => throw new FormatException("Bad component type"),
        };

        public float[] Floats(int accessorIndex, int expectedComponents)
        {
            var (accessor, start, stride, components, type, count) = Layout(accessorIndex);
            if (components != expectedComponents) throw new FormatException("Accessor " + accessorIndex + " has " + components + " components, expected " + expectedComponents);
            bool normalized = accessor.Has("normalized") && accessor.Get("normalized").Bool;
            int size = type is 5120 or 5121 ? 1 : type is 5122 or 5123 ? 2 : 4;
            var result = new float[count * components];
            for (int e = 0; e < count; e++)
                for (int c = 0; c < components; c++)
                    result[e * components + c] = Component(start + e * stride + c * size, type, normalized);
            return result;
        }

        public int[] Ints(int accessorIndex)
        {
            var (_, start, stride, components, type, count) = Layout(accessorIndex);
            if (type == 5126) throw new FormatException("Integer accessor expected.");
            int size = type is 5120 or 5121 ? 1 : type is 5122 or 5123 ? 2 : 4;
            var result = new int[count * components];
            for (int e = 0; e < count; e++)
                for (int c = 0; c < components; c++)
                    result[e * components + c] = (int)Component(start + e * stride + c * size, type, false);
            return result;
        }

        public Matrix4x4[] Matrices(int accessorIndex)
        {
            var f = Floats(accessorIndex, 16);
            var result = new Matrix4x4[f.Length / 16];
            for (int i = 0; i < result.Length; i++)
            {
                var m = new Matrix4x4();
                for (int c = 0; c < 4; c++) for (int r = 0; r < 4; r++) m[r, c] = f[i * 16 + c * 4 + r];
                result[i] = m;
            }
            return result;
        }
    }

    /// <summary>Minimal JSON tree for glTF (objects, arrays, strings, numbers, booleans, null).</summary>
    public sealed class GlbJson
    {
        private readonly Dictionary<string, GlbJson>? members;
        private readonly List<GlbJson>? items;
        private readonly string? text;
        private readonly double number;
        private readonly bool boolean;
        private GlbJson(Dictionary<string, GlbJson>? members, List<GlbJson>? items, string? text, double number, bool boolean)
        { this.members = members; this.items = items; this.text = text; this.number = number; this.boolean = boolean; }

        public bool Has(string key) => members != null && members.ContainsKey(key);
        public GlbJson Get(string key) => members != null && members.TryGetValue(key, out var v) ? v : throw new FormatException("glTF key missing: " + key);
        public List<GlbJson> Items => items ?? throw new FormatException("glTF array expected.");
        public string Text => text ?? throw new FormatException("glTF string expected.");
        public float Float => (float)number;
        public int Int => checked((int)number);
        public bool Bool => boolean;
        public string String(string key, string fallback) => Has(key) && Get(key).text != null ? Get(key).text! : fallback;

        public static GlbJson Parse(string source)
        {
            int i = 0;
            var value = Value(source, ref i);
            Skip(source, ref i);
            if (i != source.Length) throw new FormatException("Trailing JSON content."); // chunk padding is skipped as whitespace
            return value;
        }

        private static void Skip(string s, ref int i) { while (i < s.Length && (char.IsWhiteSpace(s[i]) || s[i] == '\0')) i++; }

        private static GlbJson Value(string s, ref int i)
        {
            Skip(s, ref i);
            if (i >= s.Length) throw new FormatException("Unexpected end of JSON.");
            char c = s[i];
            if (c == '{')
            {
                i++;
                var m = new Dictionary<string, GlbJson>(StringComparer.Ordinal);
                Skip(s, ref i);
                if (s[i] == '}') { i++; return new GlbJson(m, null, null, 0, false); }
                while (true)
                {
                    Skip(s, ref i);
                    string key = StringLiteral(s, ref i);
                    Skip(s, ref i);
                    if (s[i++] != ':') throw new FormatException("JSON ':' expected.");
                    m[key] = Value(s, ref i);
                    Skip(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    if (s[i++] == '}') return new GlbJson(m, null, null, 0, false);
                    throw new FormatException("JSON '}' expected.");
                }
            }
            if (c == '[')
            {
                i++;
                var a = new List<GlbJson>();
                Skip(s, ref i);
                if (s[i] == ']') { i++; return new GlbJson(null, a, null, 0, false); }
                while (true)
                {
                    a.Add(Value(s, ref i));
                    Skip(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    if (s[i++] == ']') return new GlbJson(null, a, null, 0, false);
                    throw new FormatException("JSON ']' expected.");
                }
            }
            if (c == '"') return new GlbJson(null, null, StringLiteral(s, ref i), 0, false);
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return new GlbJson(null, null, null, 1, true); }
            if (s.Length - i >= 5 && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return new GlbJson(null, null, null, 0, false); }
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return new GlbJson(null, null, null, 0, false); }
            int start = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (start == i) throw new FormatException("Unexpected JSON character '" + c + "'.");
            return new GlbJson(null, null, null, double.Parse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture), false);
        }

        private static string StringLiteral(string s, ref int i)
        {
            if (s[i++] != '"') throw new FormatException("JSON string expected.");
            var b = new StringBuilder();
            while (true)
            {
                char c = s[i++];
                if (c == '"') return b.ToString();
                if (c != '\\') { b.Append(c); continue; }
                char e = s[i++];
                switch (e)
                {
                    case '"': b.Append('"'); break;
                    case '\\': b.Append('\\'); break;
                    case '/': b.Append('/'); break;
                    case 'b': b.Append('\b'); break;
                    case 'f': b.Append('\f'); break;
                    case 'n': b.Append('\n'); break;
                    case 'r': b.Append('\r'); break;
                    case 't': b.Append('\t'); break;
                    case 'u': b.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                    default: throw new FormatException("Bad JSON escape.");
                }
            }
        }
    }
}
