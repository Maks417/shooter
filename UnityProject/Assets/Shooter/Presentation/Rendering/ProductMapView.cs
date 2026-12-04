#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Shooter.Contracts;
using Shooter.Generation;
using Shooter.Generation.Environment;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shooter.Presentation.Rendering
{
    /// <summary>
    /// Read-only product map surfaces from verified packaged visual payloads + cover metadata.
    /// Adds MeshRenderers only; never installs colliders, mutates authority, or regenerates geometry.
    /// </summary>
    public sealed class ProductMapView : MonoBehaviour
    {
        /// <summary>Presentation-only shrink so metal cover reads as crates instead of coplanar slabs.</summary>
        public const float CoverHorizontalInset = 0.94f;
        public const float CoverVerticalInset = 0.97f;
        /// <summary>ADR-103: overlay top always clears the baked cover top by this much, whatever the cover height.</summary>
        public const float CoverTopClearanceMeters = 0.03f;
        /// <summary>ADR-103: apron sits well below the yard pad so the two horizontal planes never depth-fight at range.</summary>
        public const float ApronTopMeters = -0.12f;
        /// <summary>Inner yard pad as a fraction of map half-extent (apron occupies the outer ring).</summary>
        public const float InnerYardExtentFraction = 0.78f;

        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private readonly List<GameObject> solids = new List<GameObject>();
        /// <summary>ADR-156: cover blocks drawn as licensed props, and the props drawn.</summary>
        public int PropBoxCount { get; private set; }
        public int PropCount { get; private set; }
        private Shader? litShader;
        private Shader? mapShader;
        private static readonly int AoVolumeId = Shader.PropertyToID("_ShooterAoVolume");
        private static readonly int AoVolumeMinId = Shader.PropertyToID("_ShooterAoVolumeMin");
        private static readonly int AoVolumeInvSizeId = Shader.PropertyToID("_ShooterAoVolumeInvSize");
        private Mesh? unitBox;
        // ADR-138: the packaged solids mesh, split into its four probe quadrants on tiers with quadrant probes
        // (null where a quadrant is empty), or whole on Low.
        private Mesh?[] mapSolids = Array.Empty<Mesh?>();
        private MeshData?[] solidsMeshData = Array.Empty<MeshData?>();
        private string[] solidsNames = Array.Empty<string>();
        /// <summary>ADR-138: renderers drawing the packaged solids (four quadrants on Balanced/High, one on Low).</summary>
        public int SolidsRendererCount { get; private set; }
        /// <summary>ADR-134/138: tiers with the four quadrant probes, which also split the solids into probe quadrants.</summary>
        public static bool UsesQuadrantProbes(int qualityLevel) => qualityLevel > 0;
        /// <summary>ADR-140: MapSurface's anti-tiling switch, a global the product map view turns on at install.</summary>
        public static readonly int AntiTilingProperty = Shader.PropertyToID("_ShooterAntiTiling");
        private Material? concrete;
        private Material? trim;
        private Material? cover;
        private Material? ground;
        private Material? asphalt;
        private Material? apron;
        private Material[] architecturalAccents = Array.Empty<Material>();
        private GeneratedSky? sky;
        private Light? productSun;private Quaternion priorSunRotation;private Color priorSunColor;private float priorSunIntensity;
        private GeneratedReflectionProbe? probe;
        private GeneratedReflectionProbe[] quadrantProbes = Array.Empty<GeneratedReflectionProbe>();
        /// <summary>ADR-134: half extent (X, Z) of the playable frame the quadrant probes cover.</summary>
        public static readonly Vector2 PlayableHalfExtent = new Vector2(32f, 40f);
        public const float QuadrantProbeHeightMeters = 14f;
        public const int QuadrantProbeResolution = 128;
        public int QuadrantProbeCount => quadrantProbes.Length;
        private string mapId = "";
        private int solidCount;
        private int coverCount;
        private bool visualsBound;

        private int visualBindEpoch;
        private byte[]? actorAoVolume;
        public float SampleActorVisibility(Float3 feet)
        {
            if(actorAoVolume==null)return 1f;
            int x=Mathf.Clamp((int)((feet.X-MapAmbientOcclusionVolume.MinX)/MapAmbientOcclusionVolume.CellXZ),0,MapAmbientOcclusionVolume.SizeX-1);
            int y=Mathf.Clamp((int)((feet.Y+1.1-MapAmbientOcclusionVolume.MinY)/MapAmbientOcclusionVolume.CellY),0,MapAmbientOcclusionVolume.SizeY-1);
            int z=Mathf.Clamp((int)((feet.Z-MapAmbientOcclusionVolume.MinZ)/MapAmbientOcclusionVolume.CellXZ),0,MapAmbientOcclusionVolume.SizeZ-1);
            return Mathf.Lerp(.55f,1f,actorAoVolume[MapAmbientOcclusionVolume.Index(x,y,z)]/255f);
        }
        public ProductDecals? Decals { get; private set; }
        public string MapId => mapId;
        public int SolidCount => solidCount;
        public int CoverCount => coverCount;
        public bool IsInstalled => solidCount > 0;
        public bool VisualsBound => visualsBound;

        private int licensedAnisoLevel = -1;
        /// <summary>ADR-139: the licensed surfaces' anisotropy follows the active tier (2 / 8 / 16).</summary>
        private void ApplyLicensedAnisotropy(EnvironmentArtCatalog catalog)
        {
            int level = ProductPostProcessing.CurrentTier.AnisoLevel;
            if (level == licensedAnisoLevel) return;
            catalog.ApplyAnisotropy(level);
            licensedAnisoLevel = level;
        }

        private void LateUpdate()
        {
            // A tier change in Settings re-applies post-processing first; follow it with the surfaces' anisotropy.
            if (visualsBound && UseLicensedSurfaces && ProductPostProcessing.CurrentTier.AnisoLevel != licensedAnisoLevel)
                ApplyLicensedAnisotropy(EnvironmentArtCatalog.Load());
        }

        public static ProductMapView Create(Transform parent)
        {
            var root = new GameObject("Product map view").AddComponent<ProductMapView>();
            root.transform.SetParent(parent, false);
            root.InitializeShared();
            return root;
        }

        private void InitializeShared()
        {
            litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null || !litShader.isSupported)
                throw new InvalidOperationException("Required locked URP Lit shader missing; no art fallback.");
            // ADR-081 map surfaces: URP Lit shading plus the baked ambient-occlusion volume.
            mapShader = Shader.Find("Shooter/MapSurface");
            if (mapShader == null || !mapShader.isSupported)
                throw new InvalidOperationException("Required Shooter/MapSurface shader missing; no art fallback.");
        }

        public void Install(IReadOnlyList<CollisionBox> boxes, byte[]? metadataBytes, string installedMapId, PackagedVisualPayloads visuals)
        { foreach(var step in InstallSteps(boxes,metadataBytes,installedMapId,visuals)) { } }
        public IEnumerable<int> InstallSteps(IReadOnlyList<CollisionBox> boxes, byte[]? metadataBytes, string installedMapId, PackagedVisualPayloads visuals)
        {
            if (boxes == null) throw new ArgumentNullException(nameof(boxes));
            if (visuals == null) throw new ArgumentNullException(nameof(visuals));
            if (boxes.Count == 0)
                throw new InvalidOperationException("Verified map visuals require packaged solids; refusing empty/diagnostic fallback.");
            if (string.IsNullOrEmpty(visuals.MapId) || visuals.MapId == "unknown")
                throw new InvalidOperationException("Packaged visual map identity missing.");
            if (!string.IsNullOrEmpty(installedMapId) && visuals.MapId != installedMapId)
                throw new InvalidOperationException("Visual package mapId mismatch.");

            ClearVisuals();
            foreach(var step in BindVisualSteps(visuals))yield return step;
            mapId = installedMapId ?? visuals.MapId;

            HashSet<ulong> coverIds = ParseCoverIds(metadataBytes);
            float half = CompoundPlan.MapHalfExtent;
            float full = half * 2f;
            // Outer apron ring (darker asphalt response) + inner yard pad for lane readability.
            // Presentation-only unit boxes; no colliders.
            // ADR-138: the flat apron and yard pad receive shadows but cast none (they occlude nothing), so they no longer
            // fill every shadow cascade with a map-sized quad.
            Place("Product apron", new Vector3(0f, ApronTopMeters - 0.05f, 0f), new Vector3(full, 0.1f, full), apron!, unitBox!, castShadows: false);
            float inner = full * InnerYardExtentFraction;
            Material yardSurface = UsesAsphaltYard(mapId) ? asphalt! : ground!;
            Place("Product ground", new Vector3(0f, -0.02f, 0f), new Vector3(inner, 0.1f, inner), yardSurface, unitBox!, castShadows: false);

            // Packaged combined solids mesh encodes gameplay + visual boxes with MaterialSlot roles
            // (concrete / metal cover / plaster trim). Discrete metal overlays still inset cover props.
            // ADR-138: on Balanced/High one renderer per probe quadrant (children of one root), so each blends its own
            // quadrant probes and culls on its own; Low has one probe and keeps one renderer (fewer draws).
            var solidsGo = new GameObject("Product map solids") { layer = 11 };
            solidsGo.transform.SetParent(transform, false);
            SolidsRendererCount = 0;
            for (int q = 0; q < mapSolids.Length; q++)
            {
                if (mapSolids[q] == null) continue;
                var chunk = new GameObject("Product map solids " + solidsNames[q]) { layer = 11 };
                chunk.transform.SetParent(solidsGo.transform, false);
                chunk.AddComponent<MeshFilter>().sharedMesh = mapSolids[q];
                AssignSolidsMaterials(chunk.AddComponent<MeshRenderer>(), solidsMeshData[q]!, concrete!, cover!, trim!, architecturalAccents);
                SolidsRendererCount++;
            }
            solids.Add(solidsGo);
            solidCount = boxes.Count;
            for (int i = 0; i < boxes.Count; i++)
            {
                if (coverIds.Contains(boxes[i].StableId) || LooksLikeCover(boxes[i]))
                    coverCount++;
            }

            // Place discrete metal cover props; skip set tracks overlays already placed (not coverIds).
            var placedMetalCovers = new HashSet<ulong>();
            // ADR-103: features drawn by ArenaFeatureDressing (sandbags, vehicles, cargo) get no metal slab overlay;
            // the slab shared planes with the dressing's top course and flickered.
            var publishedFeatures = PublishedFeatures(visuals, mapId);
            foreach (ulong dressed in publishedFeatures.DressedBoxIds) placedMetalCovers.Add(dressed);
            // ADR-156: cover drawn as licensed props has no baked box, so it gets no slab either.
            var featureDressed = new HashSet<ulong>(placedMetalCovers);
            propDrawnBoxes.Clear();
            // ADR-158: a window sill is drawn as part of its wall by the packaged solids, so it gets no slab either.
            for (int i = 0; i < boxes.Count; i++)
                if (ProductMapProps.Draws(boxes[i], featureDressed) || CoverPropDressing.IsWindowSill(boxes[i])) { placedMetalCovers.Add(boxes[i].StableId); propDrawnBoxes.Add(boxes[i]); }
            if (metadataBytes != null && metadataBytes.Length > 0)
                PlaceMetadataCovers(metadataBytes, coverIds, placedMetalCovers);
            PlaceCoverOverlaysFromBoxes(boxes, coverIds, placedMetalCovers);
            yield return 0;
            // ADR-156: licensed props and vehicles in place of the cover, containers, trucks and trailers the packaged solids omit.
            var props = ProductMapProps.Build(transform, boxes, featureDressed, publishedFeatures.Vehicles, value => owned.Add(value), out int propBoxes, out int propItems, out int propTriangles);
            if (props != null) solids.Add(props);
            PropBoxCount = propBoxes; PropCount = propItems;
            Debug.Log("SHOOTER_MAP_PROPS map=" + mapId + " boxes=" + propBoxes + " props=" + propItems + " triangles=" + propTriangles);
            yield return 0;

            Decals=ProductDecals.Create(transform,visuals);
            yield return 0;
            // Atmosphere after materials/meshes so Trilight + one-shot probe sample the installed surfaces.
            GeneratedSkyMath.ResolveProductPalette(mapId, out var zenith, out var horizon, out var groundRgb, out float fogStart, out float fogEnd, out float fogDensity);
            sky = GeneratedSky.Apply(transform, zenith, horizon, groundRgb, true, fogStart, fogEnd, fogDensity,
                GeneratedSky.ProductAmbientIntensity);
            sky.ApplyMap(mapId);
            yield return 0;
            productSun=RenderSettings.sun;
            if(productSun!=null)
            {
                priorSunRotation=productSun.transform.rotation;priorSunColor=productSun.color;priorSunIntensity=productSun.intensity;
                string preset=MapRegistry.Require(mapId).SkyPreset;
                productSun.transform.rotation=Quaternion.Euler(preset=="petroleum"?12:preset=="dusty-yard"?48:28,-32,0);
                // ADR-116: brighter, warm daylight so surfaces show their colour and cast defined shadows (Harbour was a flat .65).
                productSun.color=preset=="petroleum"?new Color(1,.78f,.55f):preset=="dusty-yard"?new Color(1,.95f,.88f):new Color(1,.95f,.86f);
                productSun.intensity=preset=="petroleum"?1.25f:preset=="dusty-yard"?1.25f:1.35f;
                // ADR-135: with a licensed HDRI the light comes from the image's sun azimuth, so skybox, reflections and
                // shadows agree. A visible sun disc (clear sky) also sets the elevation; under cloud or at a horizon glow
                // the preset elevation stays.
                var licensedSky=sky.LicensedSky;
                if(licensedSky!=null)
                {
                    float elevation=licensedSky.SunVisible?licensedSky.SunElevation:productSun.transform.eulerAngles.x;
                    var towardSun=EnvironmentArtCatalog.TowardSun(licensedSky.SunU,elevation);
                    productSun.transform.rotation=Quaternion.LookRotation(-towardSun);
                }
                // ADR-134: HDR sun disc and sky-derived directional ambient, after the sun is set for this map.
                sky.SetSun(productSun);
            }
            ProductPostProcessing.SetMapGrade(mapId);
            // ADR-140: product maps break up photo-texture repetition on upward-facing surfaces (MapSurface).
            Shader.SetGlobalFloat(AntiTilingProperty, 1f);
            probe = GeneratedReflectionProbe.Apply(
                transform,
                GeneratedReflectionProbe.ProductMapBoxSizeMeters,
                GeneratedReflectionProbe.ProductMapIntensity,
                GeneratedReflectionProbe.ProductMapResolution);
            if (UsesQuadrantProbes(QualitySettings.GetQualityLevel()))
                quadrantProbes = GeneratedReflectionProbe.ApplyQuadrants(transform, PlayableHalfExtent, QuadrantProbeHeightMeters,
                    GeneratedReflectionProbe.ProductMapIntensity, QuadrantProbeResolution);
            Debug.Log("SHOOTER_PRODUCT_MAP_VIEW map=" + mapId + " solids=" + solidCount + " covers=" + coverCount + " solidsRenderers=" + SolidsRendererCount + " packaged=1");
            // ADR-136: release smoke reads this line; probes need realtime probes on (they otherwise never render).
            Debug.Log("SHOOTER_MAP_ENVIRONMENT map=" + mapId + " sky=" + (sky.LicensedSky != null ? "licensed" : "numeric")
                + " surfaces=" + (UseLicensedSurfaces ? "licensed" : "procedural") + " probes=" + (1 + quadrantProbes.Length)
                + " realtimeProbes=" + (QualitySettings.realtimeReflectionProbes ? "on" : "off")
                + " fog=" + (RenderSettings.fog ? RenderSettings.fogMode.ToString() : "off"));
        }

        private IEnumerable<int> BindVisualSteps(PackagedVisualPayloads visuals)
        {
            int epoch=++visualBindEpoch;
            ReleaseBoundVisuals();
            bool complete=false;
            try
            {
                var shaderRoot = MapJsonValue.Parse(visuals.Bytes(MapVisualClosure.ShaderPath(visuals.Profile))).Object;
                if (shaderRoot["unityShader"].String != "Universal Render Pipeline/Lit" ||
                    shaderRoot["shaderException"].String != "procedural-urp-lit-v1")
                    throw new InvalidOperationException("Packaged shader provenance rejected.");

                var wholeSolids = MapVisualClosure.DecodeMapMesh(visuals, MapVisualClosure.MapSolidsMeshPath);
                bool split = UsesQuadrantProbes(QualitySettings.GetQualityLevel());
                solidsMeshData = split ? Shooter.Presentation.View.MapSolidsQuadrants.Split(wholeSolids) : new MeshData?[] { wholeSolids };
                solidsNames = split ? Shooter.Presentation.View.MapSolidsQuadrants.Names : new[] { "all" };
                mapSolids = new Mesh?[solidsMeshData.Length];
                for (int q = 0; q < solidsMeshData.Length; q++)
                    mapSolids[q] = solidsMeshData[q] is MeshData part ? Own(UploadMesh(part, "Product map solids " + solidsNames[q])) : null;
                yield return 0;
                unitBox = Own(UploadMesh(MapVisualClosure.DecodeMapMesh(visuals, MapVisualClosure.UnitBoxMeshPath), "Product unit box", true));
                // Combined map solids and scaled unit boxes carry metric UVs; ADR-106 surfaces repeat every four metres.
                float surfaceRepeats = 1000f / MapPackageBuilder.MapNoiseTileMm;
                // Scalar metallic/smoothness only apply when packaged mask planes are absent; T075 masks own response.
                yield return 0;
                concrete = Surface("concrete", visuals, MapVisualClosure.MapMaterialPaths[0], "Numeric concrete",
                    ProductSurfaceResponse.Concrete, surfaceRepeats);
                // Trim reuses packaged concrete planes with a warmer plaster response (no extra material path).
                yield return 0;
                trim = Surface("trim", visuals, MapVisualClosure.MapMaterialPaths[0], "Numeric trim plaster",
                    ProductSurfaceResponse.TrimPlaster, surfaceRepeats);
                yield return 0;
                cover = Surface("cover", visuals, MapVisualClosure.MapMaterialPaths[1], "Numeric cover",
                    ProductSurfaceResponse.CoverMetal, surfaceRepeats);
                architecturalAccents = ProductSurfaceMaterial.ArchitecturalAccents(concrete, cover, value => owned.Add(value), UseLicensedSurfaces ? mapShader : null);
                yield return 0;
                ground = Surface("ground", visuals, MapVisualClosure.MapMaterialPaths[2], "Numeric soil ground",
                    ProductSurfaceResponse.Soil, surfaceRepeats);
                yield return 0;
                asphalt = Surface("asphalt", visuals, MapVisualClosure.MapMaterialPaths[3], "Numeric asphalt",
                    ProductSurfaceResponse.Asphalt, surfaceRepeats);
                // Apron reuses asphalt albedo/normal/mask planes with a darker BaseColor response.
                yield return 0;
                apron = Surface("asphalt", visuals, MapVisualClosure.MapMaterialPaths[3], "Numeric apron asphalt",
                    ProductSurfaceResponse.Apron, surfaceRepeats);
                yield return 0;
                BindAmbientOcclusion(visuals);
                visualsBound = true;complete=true;
            }
            finally { if(!complete&&epoch==visualBindEpoch)ReleaseBoundVisuals(); }
        }

        /// <summary>Upload the packaged ADR-081 volume as a Texture3D (R8, trilinear, clamped) and publish its transform.</summary>
        private void BindAmbientOcclusion(PackagedVisualPayloads visuals)
        {
            byte[] volume = MapVisualClosure.DecodeAmbientOcclusionVolume(visuals);
            actorAoVolume=volume;
            var texture = new Texture3D(MapAmbientOcclusionVolume.SizeX, MapAmbientOcclusionVolume.SizeY, MapAmbientOcclusionVolume.SizeZ,
                TextureFormat.R8, false)
            {
                name = "Product baked AO volume " + visuals.MapId,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            texture.SetPixelData(volume, 0);
            texture.Apply(false, true);
            owned.Add(texture);
            Shader.SetGlobalTexture(AoVolumeId, texture);
            Shader.SetGlobalVector(AoVolumeMinId, new Vector4(
                (float)MapAmbientOcclusionVolume.MinX, (float)MapAmbientOcclusionVolume.MinY, (float)MapAmbientOcclusionVolume.MinZ, 0f));
            Shader.SetGlobalVector(AoVolumeInvSizeId, new Vector4(
                (float)(1.0 / (MapAmbientOcclusionVolume.SizeX * MapAmbientOcclusionVolume.CellXZ)),
                (float)(1.0 / (MapAmbientOcclusionVolume.SizeY * MapAmbientOcclusionVolume.CellY)),
                (float)(1.0 / (MapAmbientOcclusionVolume.SizeZ * MapAmbientOcclusionVolume.CellXZ)), 0f));
            ProductPostProcessing.AoVolumeBound = true;
        }

        public void ClearVisuals()
        {
            visualBindEpoch++;
            if(Decals!=null) DestroyObject(Decals.gameObject);
            Decals=null;
            actorAoVolume=null;
            for (int i = 0; i < solids.Count; i++)
                if (solids[i] != null) DestroyObject(solids[i]);
            solids.Clear();
            solidCount = 0;
            coverCount = 0;
            mapId = "";
            probe?.Dispose();
            probe = null;
            foreach (var quadrant in quadrantProbes) quadrant.Dispose();
            quadrantProbes = Array.Empty<GeneratedReflectionProbe>();
            sky?.Dispose();
            sky = null;
            if(productSun!=null){productSun.transform.rotation=priorSunRotation;productSun.color=priorSunColor;productSun.intensity=priorSunIntensity;}
            productSun=null;
            Shader.SetGlobalVector("_ShooterHeightFog",Vector4.zero);
            ProductPostProcessing.SetMapGrade(null);
            ReleaseBoundVisuals();
        }

        private void PlaceMetadataCovers(byte[] metadataBytes, HashSet<ulong> countedCoverIds, HashSet<ulong> alreadyPlaced)
        {
            try
            {
                var root = MapJsonValue.Parse(metadataBytes).Object;
                if (!root.ContainsKey("covers")) return;
                var covers = root["covers"].Array;
                for (int i = 0; i < covers.Count; i++)
                {
                    var c = covers[i].Object;
                    ulong id = ulong.Parse(c["stableId"].String, CultureInfo.InvariantCulture);
                    if (alreadyPlaced.Contains(id)) continue;
                    var center = c["centerMeters"].Array;
                    var size = c["sizeMeters"].Array;
                    // ADR-156: a cover proxy has its own id; the block it describes may be drawn as licensed props.
                    if (IsPropBox((float)center[0].Number, (float)center[1].Number, (float)center[2].Number, (float)size[0].Number, (float)size[1].Number, (float)size[2].Number)) continue;
                    PlaceCover(
                        "Product cover-meta " + id.ToString(CultureInfo.InvariantCulture),
                        new Vector3((float)center[0].Number, (float)center[1].Number, (float)center[2].Number),
                        new Vector3((float)size[0].Number, (float)size[1].Number, (float)size[2].Number));
                    alreadyPlaced.Add(id);
                    // Overlays do not change SolidCount. CoverCount for ids already tallied from boxes stays put.
                    if (!countedCoverIds.Contains(id))
                        coverCount++;
                }
            }
            catch (Exception error)
            {
                throw new InvalidOperationException("Map cover metadata unreadable for product visuals: " + error.Message);
            }
        }

        private readonly List<CollisionBox> propDrawnBoxes = new List<CollisionBox>();

        private bool IsPropBox(float x, float y, float z, float sx, float sy, float sz)
        {
            foreach (var box in propDrawnBoxes)
                if (Mathf.Abs(box.Center.X - x) < 0.01f && Mathf.Abs(box.Center.Y - y) < 0.01f && Mathf.Abs(box.Center.Z - z) < 0.01f &&
                    Mathf.Abs(box.Size.X - sx) < 0.01f && Mathf.Abs(box.Size.Y - sy) < 0.01f && Mathf.Abs(box.Size.Z - sz) < 0.01f) return true;
            return false;
        }

        private void PlaceCoverOverlaysFromBoxes(
            IReadOnlyList<CollisionBox> boxes,
            HashSet<ulong> coverIds,
            HashSet<ulong> alreadyPlaced)
        {
            for (int i = 0; i < boxes.Count; i++)
            {
                CollisionBox box = boxes[i];
                if (!(coverIds.Contains(box.StableId) || LooksLikeCover(box))) continue;
                if (alreadyPlaced.Contains(box.StableId)) continue;
                PlaceCover(
                    "Product cover " + box.StableId.ToString(CultureInfo.InvariantCulture),
                    new Vector3(box.Center.X, box.Center.Y, box.Center.Z),
                    new Vector3(box.Size.X, box.Size.Y, box.Size.Z));
                alreadyPlaced.Add(box.StableId);
            }
        }

        /// <summary>
        /// ADR-133: the dressing-replaced boxes and vehicles published in the verified package. The release player no
        /// longer re-runs the map planner from the seed (ADR-035); a package without them fails like any missing part.
        /// </summary>
        public static MapPresentationFeatures.Decoded PublishedFeatures(PackagedVisualPayloads visuals, string? mapId) =>
            MapPresentationFeatures.Decode(visuals.Bytes(MapPresentationFeatures.Path), string.IsNullOrEmpty(mapId) ? visuals.MapId : mapId!);

        /// <summary>ADR-103 overlay centre lift: the overlay top clears the baked cover top by CoverTopClearanceMeters.</summary>
        public static float CoverOverlayLift(float sizeY) =>
            CoverTopClearanceMeters + sizeY * 0.5f * (1f - CoverVerticalInset);

        private void PlaceCover(string label, Vector3 center, Vector3 size)
        {
            // Inset + lift only; collision/authority boxes stay untouched.
            var inset = new Vector3(
                size.x * CoverHorizontalInset,
                size.y * CoverVerticalInset,
                size.z * CoverHorizontalInset);
            var lifted = new Vector3(center.x, center.y + CoverOverlayLift(size.y), center.z);
            Place(label, lifted, inset, cover!, unitBox!);
        }

        private static HashSet<ulong> ParseCoverIds(byte[]? metadataBytes)
        {
            var ids = new HashSet<ulong>();
            if (metadataBytes == null || metadataBytes.Length == 0) return ids;
            try
            {
                var root = MapJsonValue.Parse(metadataBytes).Object;
                if (!root.ContainsKey("covers")) return ids;
                var covers = root["covers"].Array;
                for (int i = 0; i < covers.Count; i++)
                    ids.Add(ulong.Parse(covers[i].Object["stableId"].String, CultureInfo.InvariantCulture));
            }
            catch
            {
                // Caller Install will fail loudly on cover placement if metadata is required-corrupt.
            }
            return ids;
        }

        private static bool LooksLikeCover(CollisionBox box) => MapSolidsMesh.LooksLikeMetalCover(box);

        /// <summary>
        /// Maps each Unity submesh to concrete / metal / plaster using MeshData MaterialSlot roles.
        /// Submesh array order follows MeshAssembly's ascending slot sort; empty roles are omitted.
        /// </summary>
        public static void AssignSolidsMaterials(
            MeshRenderer renderer, MeshData meshData, Material concreteMaterial, Material coverMaterial, Material trimMaterial,
            params Material[] accents)
        {
            if (meshData.Submeshes.Count <= 1)
            {
                renderer.sharedMaterial = MaterialForSlot(meshData.Submeshes[0].MaterialSlot, concreteMaterial, coverMaterial, trimMaterial, accents);
                return;
            }
            var materials = new Material[meshData.Submeshes.Count];
            for (int i = 0; i < meshData.Submeshes.Count; i++)
                materials[i] = MaterialForSlot(meshData.Submeshes[i].MaterialSlot, concreteMaterial, coverMaterial, trimMaterial, accents);
            renderer.sharedMaterials = materials;
        }

        private static Material MaterialForSlot(
            ushort slot, Material concreteMaterial, Material coverMaterial, Material trimMaterial, Material[] accents)
        {
            if (slot == (ushort)MapSolidsMaterialRole.MetalCover) return coverMaterial;
            if (slot == (ushort)MapSolidsMaterialRole.Trim) return trimMaterial;
            if (slot == (ushort)MapSolidsMaterialRole.StructureConcrete) return concreteMaterial;
            int accent = slot - (ushort)MapSolidsMaterialRole.DepotBlue;
            if (accent >= 0 && accent < accents.Length) return accents[accent];
            throw new InvalidOperationException("Packaged architectural material role is unsupported: " + slot);
        }

        private void Place(string label, Vector3 center, Vector3 size, Material material, Mesh mesh, bool castShadows = true)
        {
            var item = new GameObject(label) { layer = 11 };
            item.transform.SetParent(transform, false);
            item.transform.position = center;
            item.transform.localScale = size;
            item.AddComponent<MeshFilter>().sharedMesh = ProductSurfaceMaterial.MetricBoxUv(mesh, size, value => owned.Add(value));
            var renderer = item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (!castShadows) renderer.shadowCastingMode = ShadowCastingMode.Off;
            solids.Add(item);
        }

        /// <summary>
        /// ADR-135: when <see cref="UseLicensedSurfaces"/> is on, a map role draws its licensed CC0 PBR set, tinted to the
        /// mean colour of the role's packaged procedural plane (so each map keeps its palette); otherwise the packaged
        /// procedural triplet. A missing licensed set is a failure, never a silent fallback.
        /// </summary>
        private Material Surface(string role, PackagedVisualPayloads visuals, string path, string label, ProductSurfaceResponse response, float tileRepeats)
        {
            if (!UseLicensedSurfaces) return FromPackaged(visuals, path, label, response, tileRepeats);
            var catalog = EnvironmentArtCatalog.Load();
            ApplyLicensedAnisotropy(catalog);
            if (!catalog.Surfaces.TryGetValue(role, out var set))
                throw new InvalidOperationException("ADR-135 environment art has no surface for role " + role + "; no procedural fallback.");
            var palette = ProductSurfaceMaterial.MeanLinearAlbedo(DecodedPlane(visuals, path));
            return ProductSurfaceMaterial.CreateLicensed(mapShader!, set, label, response, palette, value => owned.Add(value));
        }

        /// <summary>ADR-135: licensed CC0 surfaces and skies (product). Off: the procedural planes and numeric sky (tests, tools).</summary>
        public static bool UseLicensedSurfaces { get; set; } = true;

        private Material FromPackaged(
            PackagedVisualPayloads visuals,
            string path,
            string label,
            ProductSurfaceResponse response,
            float tileRepeats)
        {
            // ADR-133: each packaged plane is decoded and uploaded once per bind; trim and apron reuse concrete and
            // asphalt textures with their own response instead of decoding and uploading them again.
            var albedo = DecodedPlane(visuals, path);
            MaterialData? normal = visuals.Has(CompanionPlanePath(path, "normal")) ? DecodedPlane(visuals, CompanionPlanePath(path, "normal")) : null;
            MaterialData? mask = visuals.Has(CompanionPlanePath(path, "mask")) ? DecodedPlane(visuals, CompanionPlanePath(path, "mask")) : null;
            return ProductSurfaceMaterial.Create(mapShader!, albedo, normal, mask, label, tileRepeats,
                value => owned.Add(value), response, boundUploads);
        }

        private readonly Dictionary<string, MaterialData> boundPlanes = new Dictionary<string, MaterialData>(StringComparer.Ordinal);
        private readonly Dictionary<MaterialData, Texture2D> boundUploads = new Dictionary<MaterialData, Texture2D>();

        private MaterialData DecodedPlane(PackagedVisualPayloads visuals, string path)
        {
            if (!boundPlanes.TryGetValue(path, out var plane))
            {
                plane = MapVisualClosure.DecodeMapMaterial(visuals, path);
                boundPlanes[path] = plane;
            }
            return plane;
        }

        /// <summary>ADR-083 registry hint (<c>presentation.groundSurface</c>); unknown maps use soil.</summary>
        public static bool UsesAsphaltYard(string installedMapId) =>
            Shooter.Generation.Environment.MapRegistry.TryGet(installedMapId, out var definition) && definition.GroundSurface == "asphalt";

        private static string CompanionPlanePath(string albedoPath, string plane)
        {
            const string suffix = ".bin";
            if (albedoPath.EndsWith(suffix, StringComparison.Ordinal))
                return albedoPath.Substring(0, albedoPath.Length - suffix.Length) + "-" + plane + suffix;
            return albedoPath + "-" + plane;
        }

        private Mesh UploadMesh(MeshData data, string label, bool keepReadable = false)
        {
            var mesh = new Mesh
            {
                name = label,
                indexFormat = data.Positions.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16
            };
            mesh.vertices = data.Positions.Select(p => new Vector3(p.X, p.Y, p.Z)).ToArray();
            mesh.normals = data.Normals.Select(p => new Vector3(p.X, p.Y, p.Z)).ToArray();
            mesh.tangents = data.Tangents.Select(t => new Vector4(t.X, t.Y, t.Z, t.W)).ToArray();
            mesh.uv = data.Uv.Select(t => new Vector2(t.X, t.Y)).ToArray();
            mesh.subMeshCount = data.Submeshes.Count;
            for (int i = 0; i < data.Submeshes.Count; i++)
            {
                var sub = data.Submeshes[i];
                mesh.SetIndices(
                    data.Indices.Skip((int)sub.FirstIndex).Take((int)sub.IndexCount).Select(v => (int)v).ToArray(),
                    MeshTopology.Triangles,
                    i);
            }
            mesh.RecalculateBounds();
            mesh.UploadMeshData(!keepReadable);
            return mesh;
        }

        private void ReleaseBoundVisuals()
        {
            boundPlanes.Clear();
            boundUploads.Clear(); // the textures are in owned and released with it
            if (ProductPostProcessing.AoVolumeBound) ProductPostProcessing.AoVolumeBound = false;
            visualsBound = false;
            mapSolids = Array.Empty<Mesh?>();
            solidsMeshData = Array.Empty<MeshData?>();
            solidsNames = Array.Empty<string>();
            SolidsRendererCount = 0;
            unitBox = null;
            concrete = null;
            trim = null;
            cover = null;
            ground = null;
            asphalt = null;
            apron = null;
            architecturalAccents = Array.Empty<Material>();
            for (int i = 0; i < owned.Count; i++)
                if (owned[i] != null) DestroyObject(owned[i]);
            owned.Clear();
        }

        private T Own<T>(T value) where T : UnityEngine.Object
        {
            owned.Add(value);
            return value;
        }

        private static void DestroyObject(UnityEngine.Object value)
        {
            if (Application.isPlaying) Destroy(value);
            else DestroyImmediate(value);
        }

        private void OnDestroy()
        {
            ClearVisuals();
        }
    }
}
