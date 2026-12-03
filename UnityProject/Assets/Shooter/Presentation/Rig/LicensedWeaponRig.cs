#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Shooter.Presentation.View;
using UnityEngine;

namespace Shooter.Presentation.Rig
{
    /// <summary>
    /// ADR-145: a licensed first-person weapon pack (arms, gun and their animation clips on one rig) instanced for the
    /// first-person view. Only the gun is drawn from the pack: material slots the pack's definition does not list (the
    /// pack's own body, shirt and gloves) are stripped from the meshes, and each listed slot gets a MapSurface material
    /// built from its pinned textures (ADR-150: <c>visual.licensedView.slots</c>; the mask import is the packed Lit mask).
    /// </summary>
    public sealed class LicensedWeaponRig : IDisposable
    {
        public GameObject Root { get; }
        public IReadOnlyDictionary<string, AnimationClip> Clips { get; }
        public IReadOnlyList<Renderer> Renderers { get; }
        /// <summary>The pack's authored first-person camera bone.</summary>
        public Transform? CameraBone { get; }
        private readonly Dictionary<string, Transform> bones;

        private LicensedWeaponRig(GameObject root, Dictionary<string, AnimationClip> clips, List<Renderer> renderers, Dictionary<string, Transform> bones, string cameraBone)
        {
            Root = root; Clips = clips; Renderers = renderers; this.bones = bones;
            CameraBone = Bone(cameraBone);
        }

        public Transform? Bone(string name) => bones.TryGetValue(name, out var t) ? t : null;

        /// <summary>Loads and instances a pack under <paramref name="parent"/>; created meshes and materials go to <paramref name="own"/>.</summary>
        /// <param name="slots">The drawn material slots and their textures; every other slot is stripped.</param>
        public static LicensedWeaponRig Load(string pack, string model, Transform parent, Action<UnityEngine.Object> own,
            IReadOnlyList<LicensedSlotTextures> slots, string cameraBone, string clipFolder)
        {
            var bySlot = new Dictionary<string, LicensedSlotTextures>(StringComparer.Ordinal);
            foreach (var s in slots) bySlot[s.Slot] = s;
            Texture2D Texture(string name) => Resources.Load<Texture2D>(pack + "/" + name)
                ?? throw new InvalidOperationException("ADR-150: weapon texture missing: " + pack + "/" + name);
            var prefab = Resources.Load<GameObject>(pack + "/" + model) ?? throw new InvalidOperationException("ADR-145: weapon art missing: " + pack + "/" + model);
            var root = UnityEngine.Object.Instantiate(prefab, parent, false);
            root.name = "Licensed weapon " + pack;
            var clips = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
            foreach (var clip in Resources.LoadAll<AnimationClip>(pack + (clipFolder.Length > 0 ? "/" + clipFolder : "")))
                if (!clip.name.StartsWith("__preview__", StringComparison.Ordinal)) clips[clip.name] = clip;
            var shader = Shader.Find("Shooter/MapSurface") ?? throw new InvalidOperationException("Shooter/MapSurface shader missing.");
            var materials = new Dictionary<string, Material?>(StringComparer.Ordinal);
            Material? Build(string slot)
            {
                if (materials.TryGetValue(slot, out var cached)) return cached;
                Material? material = null;
                if (bySlot.TryGetValue(slot, out var names))
                {
                    // A listed texture that does not load fails here: no silent untextured fallback (AGENTS.md).
                    material = new Material(shader) { name = slot + " (ADR-145)" };
                    material.SetTexture("_BaseMap", Texture(names.Albedo));
                    material.SetColor("_BaseColor", Color.white);
                    if (names.Normal != null) { material.SetTexture("_BumpMap", Texture(names.Normal)); material.EnableKeyword("_NORMALMAP"); }
                    if (names.Mask != null)
                    {
                        material.SetTexture("_MetallicGlossMap", Texture(names.Mask));
                        material.SetFloat("_Metallic", 1f); material.SetFloat("_Smoothness", 1f);
                        material.EnableKeyword("_METALLICSPECGLOSSMAP");
                    }
                    else { material.SetFloat("_Metallic", names.Metallic); material.SetFloat("_Smoothness", names.Smoothness); }
                    own(material);
                }
                materials[slot] = material;
                return material;
            }
            var drawn = new List<Renderer>();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var rendererSlots = renderer.sharedMaterials;
                var built = rendererSlots.Select(m => m != null ? Build(m.name) : null).ToArray();
                if (built.All(m => m == null)) { renderer.enabled = false; continue; }
                Mesh? mesh = renderer is SkinnedMeshRenderer s ? s.sharedMesh : renderer.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh != null && built.Any(m => m == null))
                {
                    // Keep only the gun's submeshes: the pack's body slots lose their triangles.
                    var cut = UnityEngine.Object.Instantiate(mesh);
                    cut.name = mesh.name + " (ADR-145 gun)";
                    var kept = new List<Material>();
                    var triangles = new List<int[]>();
                    for (int sub = 0; sub < mesh.subMeshCount && sub < built.Length; sub++)
                        if (built[sub] != null) { triangles.Add(mesh.GetTriangles(sub)); kept.Add(built[sub]!); }
                    cut.subMeshCount = triangles.Count;
                    for (int sub = 0; sub < triangles.Count; sub++) cut.SetTriangles(triangles[sub], sub, false);
                    cut.RecalculateBounds();
                    own(cut);
                    if (renderer is SkinnedMeshRenderer skinned) skinned.sharedMesh = cut; else renderer.GetComponent<MeshFilter>()!.sharedMesh = cut;
                    renderer.sharedMaterials = kept.ToArray();
                }
                else renderer.sharedMaterials = built.Select(m => m!).ToArray();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                if (renderer is SkinnedMeshRenderer smr) { smr.updateWhenOffscreen = true; smr.quality = SkinQuality.Bone4; }
                drawn.Add(renderer);
            }
            // A listed slot the model does not have (a renamed material) would leave that part of the gun undrawn.
            var unused = bySlot.Keys.Where(slot => !materials.ContainsKey(slot)).ToArray();
            if (unused.Length > 0) throw new InvalidOperationException("ADR-150: " + pack + " has no material slot " + string.Join(", ", unused));
            var bones = new Dictionary<string, Transform>(StringComparer.Ordinal);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (!bones.ContainsKey(t.name)) bones[t.name] = t;
            return new LicensedWeaponRig(root, clips, drawn, bones, cameraBone);
        }

        /// <summary>Poses the rig at <paramref name="seconds"/> into <paramref name="clip"/> (editor review and tests).</summary>
        public void Sample(string clip, float seconds)
        {
            if (!Clips.TryGetValue(clip, out var c)) throw new KeyNotFoundException("ADR-145: no clip " + clip);
            c.SampleAnimation(Root, seconds);
        }

        public void Dispose()
        {
            if (Root == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(Root); else UnityEngine.Object.DestroyImmediate(Root);
        }
    }
}
