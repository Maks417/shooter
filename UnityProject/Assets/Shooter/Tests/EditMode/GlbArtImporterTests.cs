#nullable enable
using System;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Shooter.Build;
using Shooter.Presentation.Rig;
using UnityEditor;
using UnityEngine;

namespace Shooter.Tests
{
    /// <summary>ADR-144: the code-owned .glb importer and the licensed first-person arms it imports.</summary>
    public sealed class GlbArtImporterTests
    {
        private const string ArmsPath = "Assets/Shooter/Art/Soldiers/just-hand-with-gloves/Resources/SoldierArt/FirstPersonArms/hand_with_gloves.glb";

        [Test]
        public void ImportsTheLicensedArmsAsSkinnedGloveAndSleeve()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArmsPath);
            Assert.That(prefab, Is.Not.Null, "imported main object");
            Assert.That(Resources.Load<GameObject>(AuthoredSoldierBody.FirstPersonSkinResource), Is.SameAs(prefab));
            var skins = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            // Glove and sleeve; the pack's preview crosshair and camera are not imported.
            Assert.That(skins.Select(s => s.sharedMesh.vertexCount).OrderBy(n => n), Is.EqualTo(new[] { 4468, 6678 }));
            Assert.That(prefab.GetComponentsInChildren<MeshRenderer>(true), Is.Empty);
            Assert.That(prefab.GetComponentsInChildren<Camera>(true), Is.Empty);
            foreach (var skin in skins)
            {
                var mesh = skin.sharedMesh;
                Assert.That(skin.bones.Length, Is.EqualTo(61));
                Assert.That(mesh.bindposes.Length, Is.EqualTo(61));
                Assert.That(mesh.isReadable, "the first-person cut reads the mesh");
                var material = skin.sharedMaterial;
                Assert.That(material.shader.name, Is.EqualTo("Shooter/MapSurface"));
                Assert.That(material.IsKeywordEnabled("_NORMALMAP"));
                var albedo = (Texture2D)material.GetTexture("_BaseMap");
                Assert.That(albedo.format, Is.EqualTo(TextureFormat.BC7));
                Assert.That(albedo.mipmapLimitGroup, Is.EqualTo(EnvironmentArtPostprocessor.MipmapLimitGroup));
                Assert.That(albedo.isDataSRGB, Is.True);
                Assert.That(((Texture2D)material.GetTexture("_BumpMap")).isDataSRGB, Is.False);
                // Every vertex is skinned, its weights sum to one.
                var counts = mesh.GetBonesPerVertex();
                var weights = mesh.GetAllBoneWeights();
                int at = 0;
                for (int v = 0; v < counts.Length; v++)
                {
                    float sum = 0f;
                    for (int k = 0; k < counts[v]; k++) sum += weights[at++].weight;
                    Assert.That(sum, Is.EqualTo(1f).Within(1e-4f), "vertex " + v);
                }
                // Mirrored inverse binds agree with the mirrored node tree: every arm bone has the same length in the
                // bind pose as in the file's scene pose (lengths do not depend on the pose).
                var root = skin.transform.localToWorldMatrix;
                int checkedBones = 0;
                for (int b = 0; b < skin.bones.Length; b++)
                {
                    var bone = skin.bones[b]; var parent = bone.parent;
                    int p = Array.IndexOf(skin.bones, parent);
                    if (p < 0 || !bone.name.Contains("arm_L.") && !bone.name.StartsWith("hand_L.")) continue;
                    Vector3 Bind(int index) => root.MultiplyPoint3x4(mesh.bindposes[index].inverse.MultiplyPoint3x4(Vector3.zero));
                    float bindLength = Vector3.Distance(Bind(b), Bind(p)), restLength = Vector3.Distance(bone.position, parent.position);
                    Assert.That(bindLength, Is.EqualTo(restLength).Within(restLength * 1e-3f + 1e-6f), bone.name + " length");
                    checkedBones++;
                }
                Assert.That(checkedBones, Is.GreaterThanOrEqualTo(6));
            }
        }

        [Test]
        public void ParsesGltfJsonAndRejectsUnsupportedFiles()
        {
            var json = GlbJson.Parse("{\"a\":[1,2.5e1,-3],\"b\":{\"c\":\"x\\u0041\"},\"t\":true,\"n\":null}   ");
            Assert.That(json.Get("a").Items.Select(i => i.Float), Is.EqualTo(new[] { 1f, 25f, -3f }));
            Assert.That(json.Get("b").Get("c").Text, Is.EqualTo("xA"));
            Assert.That(json.Get("t").Bool);
            Assert.Throws<FormatException>(() => GlbJson.Parse("{\"a\":1} x"));
            Assert.Throws<FormatException>(() => GlbFile.Read(Encoding.ASCII.GetBytes("not a glb file at all")));
            // A required extension (for example Draco) is refused rather than guessed.
            Assert.Throws<FormatException>(() => GlbFile.Read(Glb("{\"asset\":{\"version\":\"2.0\"},\"extensionsRequired\":[\"KHR_draco_mesh_compression\"],\"buffers\":[]}")));
            Assert.That(GlbFile.Read(Glb("{\"asset\":{\"version\":\"2.0\"},\"buffers\":[]}")).Json.Get("asset").Get("version").Text, Is.EqualTo("2.0"));
        }

        [Test]
        public void MirrorsRightHandedTransformsIntoUnity()
        {
            // A glTF node 1 m along +X turned 90 degrees about +Y lands 1 m along -X, turned -90 degrees.
            var node = GlbJson.Parse("{\"translation\":[1,0,0],\"rotation\":[0,0.70710678,0,0.70710678],\"scale\":[2,2,2]}");
            var (t, q, s) = GlbArtImporter.LocalTrs(node);
            Assert.That(Vector3.Distance(t, new Vector3(-1, 0, 0)), Is.LessThan(1e-6f));
            Assert.That(Quaternion.Angle(q, Quaternion.Euler(0, -90, 0)), Is.LessThan(1e-3f));
            Assert.That(s, Is.EqualTo(new Vector3(2, 2, 2)));
            var m = Matrix4x4.TRS(new Vector3(1, 2, 3), Quaternion.Euler(10, 20, 30), Vector3.one);
            var mirrored = GlbArtImporter.Mirror(m);
            Assert.That(mirrored.GetColumn(3), Is.EqualTo(new Vector4(-1, 2, 3, 1)));
            Assert.That(GlbArtImporter.Mirror(mirrored), Is.EqualTo(m));
        }

        private static byte[] Glb(string json)
        {
            while (json.Length % 4 != 0) json += " ";
            var body = Encoding.UTF8.GetBytes(json);
            var data = new byte[12 + 8 + body.Length];
            Encoding.ASCII.GetBytes("glTF").CopyTo(data, 0);
            BitConverter.GetBytes(2u).CopyTo(data, 4);
            BitConverter.GetBytes((uint)data.Length).CopyTo(data, 8);
            BitConverter.GetBytes((uint)body.Length).CopyTo(data, 12);
            Encoding.ASCII.GetBytes("JSON").CopyTo(data, 16);
            body.CopyTo(data, 20);
            return data;
        }
    }
}
