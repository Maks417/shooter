#nullable enable
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shooter.Presentation.Rendering
{
    /// <summary>
    /// Compiles the bound match's shader programs behind the loading screen. The driver builds a program on the
    /// first draw that needs it, so the first look at the Harbour water and the first muzzle-flash point light
    /// (which switches every lit material to its additional-lights variant) stalled a playing frame for 0.1–0.2 s
    /// in the 0.3.31 play log. One offscreen render of the whole map from above, once without and once with a
    /// point light, plus every effect and actor material drawn on a quad in front of the lens, builds them first.
    /// Nothing is left behind: the camera, light, target and quad are destroyed before this returns.
    /// </summary>
    public static class SceneShaderWarmup
    {
        private const int TargetWidth = 320, TargetHeight = 180;

        /// <summary>Distinct shader/keyword combinations among the materials, first material of each kept.</summary>
        public static List<Material> Distinct(IEnumerable<Material?> materials)
        {
            var seen = new HashSet<string>();
            var result = new List<Material>();
            foreach (var material in materials)
            {
                if (material == null || material.shader == null) continue;
                var keywords = material.shaderKeywords;
                System.Array.Sort(keywords, System.StringComparer.Ordinal);
                if (seen.Add(material.shader.name + "|" + string.Join(" ", keywords) + "|" + material.renderQueue))
                    result.Add(material);
            }
            return result;
        }

        /// <summary>Materials of every renderer under the roots, active or not.</summary>
        public static void CollectRendererMaterials(Transform root, List<Material?> into)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                foreach (var material in renderer.sharedMaterials)
                    into.Add(material);
        }

        /// <summary>
        /// Render <paramref name="worldBounds"/> from above with <paramref name="template"/>'s settings and draw each of
        /// <paramref name="materials"/> once. Returns the number of materials drawn.
        /// </summary>
        public static int Run(Camera template, Bounds worldBounds, IReadOnlyList<Material> materials)
        {
            var target = new RenderTexture(TargetWidth, TargetHeight, 24, RenderTextureFormat.ARGB32) { name = "Shader warm-up" };
            var cameraObject = new GameObject("Shader warm-up camera") { hideFlags = HideFlags.DontSave };
            var lightObject = new GameObject("Shader warm-up light") { hideFlags = HideFlags.DontSave };
            var quad = BuildQuad();
            try
            {
                var camera = cameraObject.AddComponent<Camera>();
                camera.CopyFrom(template);
                camera.enabled = false;
                camera.targetTexture = target;
                ProductPostProcessing.Attach(camera);
                float radius = Mathf.Max(10f, worldBounds.extents.magnitude);
                camera.nearClipPlane = 0.3f;
                camera.farClipPlane = Mathf.Max(template.farClipPlane, radius * 4f);

                var light = lightObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.renderMode = LightRenderMode.ForcePixel;
                light.shadows = LightShadows.None;
                light.range = radius * 3f;
                light.intensity = 0.01f;
                light.transform.position = worldBounds.center + Vector3.up * 2f;

                // An overview that holds the whole map, its skyline and the water, then four views from 30 m over the
                // middle: those sit inside the sun's shadow distance, so they build the shadowed programs play uses.
                // Each view renders without and with an additional pixel light (both variants of every lit material).
                var center = worldBounds.center;
                var overview = center + new Vector3(0f, radius * 1.1f, -radius * 0.9f);
                for (int v = 0; v < 5; v++)
                {
                    // Close views look outward across a quarter of the map, 30 degrees down.
                    var across = Quaternion.Euler(0f, v * 90f, 0f) * Vector3.forward;
                    var eye = v == 0 ? overview : center + Vector3.up * 30f - across * 20f;
                    var look = v == 0 ? center - overview : across + Vector3.down * 0.58f;
                    camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look, Vector3.up));
                    camera.fieldOfView = v == 0 ? 70f : 100f;
                    light.enabled = false;
                    RenderOnce(camera, quad, materials);
                    light.enabled = true;
                    RenderOnce(camera, quad, materials);
                }
                ProductPostProcessing.Detach(camera);
                camera.targetTexture = null;
                return materials.Count;
            }
            finally
            {
                Object.Destroy(cameraObject);
                Object.Destroy(lightObject);
                Object.Destroy(quad);
                target.Release();
                Object.Destroy(target);
            }
        }

        private static void RenderOnce(Camera camera, Mesh quad, IReadOnlyList<Material> materials)
        {
            // A row of small quads a few metres in front of the lens: each material's program is drawn, and so built.
            var forward = camera.transform.forward;
            var right = camera.transform.right;
            var origin = camera.transform.position + forward * 4f;
            for (int i = 0; i < materials.Count; i++)
            {
                var at = origin + right * ((i % 16) - 7.5f) * 0.25f + camera.transform.up * ((i / 16) - 2f) * 0.25f;
                var rp = new RenderParams(materials[i])
                {
                    camera = camera,
                    layer = FirstLayer(camera.cullingMask),
                    shadowCastingMode = ShadowCastingMode.Off,
                    receiveShadows = true,
                    worldBounds = new Bounds(at, Vector3.one)
                };
                Graphics.RenderMesh(rp, quad, 0, Matrix4x4.TRS(at, Quaternion.LookRotation(-forward), Vector3.one * 0.2f));
            }
            camera.Render();
        }

        /// <summary>A layer the camera draws, so the quads are not culled by its mask.</summary>
        private static int FirstLayer(int mask)
        {
            for (int layer = 0; layer < 32; layer++)
                if ((mask & (1 << layer)) != 0) return layer;
            return 0;
        }

        private static Mesh BuildQuad()
        {
            var mesh = new Mesh { name = "Shader warm-up quad", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(new[] { new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(-.5f, .5f, 0), new Vector3(.5f, .5f, 0) });
            mesh.SetNormals(new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
            mesh.SetTangents(new[] { new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1) });
            mesh.SetColors(new[] { Color.white, Color.white, Color.white, Color.white });
            mesh.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) });
            mesh.SetTriangles(new[] { 0, 2, 1, 2, 3, 1 }, 0);
            return mesh;
        }
    }
}
