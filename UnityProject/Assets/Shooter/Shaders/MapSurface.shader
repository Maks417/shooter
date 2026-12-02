// ADR-081 map surface: URP Lit (17.3) shading with the baked ambient-occlusion volume applied to indirect light.
// Shadow and meta passes are URP Lit's own; depth and depth-normals (SSAO) are Lit's with the ADR-142 view-model
// projection applied to flagged first-person renderers, like the forward pass. The volume and its transform are
// global shader properties set by ProductMapView, so the per-material CBUFFER matches Lit (SRP batcher compatible).
Shader "Shooter/MapSurface"
{
    Properties
    {
        // Specular vs Metallic workflow
        _WorkflowMode("WorkflowMode", Float) = 1.0

        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1,1,1,1)

        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5

        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.5
        _SmoothnessTextureChannel("Smoothness texture channel", Float) = 0

        _Metallic("Metallic", Range(0.0, 1.0)) = 0.0
        _MetallicGlossMap("Metallic", 2D) = "white" {}

        _SpecColor("Specular", Color) = (0.2, 0.2, 0.2)
        _SpecGlossMap("Specular", 2D) = "white" {}

        [ToggleOff] _SpecularHighlights("Specular Highlights", Float) = 1.0
        [ToggleOff] _EnvironmentReflections("Environment Reflections", Float) = 1.0

        _BumpScale("Scale", Float) = 1.0
        _BumpMap("Normal Map", 2D) = "bump" {}

        _Parallax("Scale", Range(0.005, 0.08)) = 0.005
        _ParallaxMap("Height Map", 2D) = "black" {}

        _OcclusionStrength("Strength", Range(0.0, 1.0)) = 1.0
        _OcclusionMap("Occlusion", 2D) = "white" {}

        [HDR] _EmissionColor("Color", Color) = (0,0,0)
        _EmissionMap("Emission", 2D) = "white" {}

        _DetailMask("Detail Mask", 2D) = "white" {}
        _DetailAlbedoMapScale("Scale", Range(0.0, 2.0)) = 1.0
        _DetailAlbedoMap("Detail Albedo x2", 2D) = "linearGrey" {}
        _DetailNormalMapScale("Scale", Range(0.0, 2.0)) = 1.0
        [Normal] _DetailNormalMap("Normal Map", 2D) = "bump" {}

        // SRP batching compatibility for Clear Coat (Not used in Lit)
        [HideInInspector] _ClearCoatMask("_ClearCoatMask", Float) = 0.0
        [HideInInspector] _ClearCoatSmoothness("_ClearCoatSmoothness", Float) = 0.0

        // Blending state
        _Surface("__surface", Float) = 0.0
        _Blend("__blend", Float) = 0.0
        _Cull("__cull", Float) = 2.0
        [ToggleUI] _AlphaClip("__clip", Float) = 0.0
        [HideInInspector] _SrcBlend("__src", Float) = 1.0
        [HideInInspector] _DstBlend("__dst", Float) = 0.0
        [HideInInspector] _SrcBlendAlpha("__srcA", Float) = 1.0
        [HideInInspector] _DstBlendAlpha("__dstA", Float) = 0.0
        [HideInInspector] _ZWrite("__zw", Float) = 1.0
        [HideInInspector] _BlendModePreserveSpecular("_BlendModePreserveSpecular", Float) = 1.0
        [HideInInspector] _AlphaToMask("__alphaToMask", Float) = 0.0
        [HideInInspector] _AddPrecomputedVelocity("_AddPrecomputedVelocity", Float) = 0.0
        [HideInInspector] _XRMotionVectorsPass("_XRMotionVectorsPass", Float) = 1.0

        [ToggleUI] _ReceiveShadows("Receive Shadows", Float) = 1.0
        // Editmode props
        _QueueOffset("Queue offset", Float) = 0.0

        // ObsoleteProperties
        [HideInInspector] _MainTex("BaseMap", 2D) = "white" {}
        [HideInInspector] _Color("Base Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _GlossMapScale("Smoothness", Float) = 0.0
        [HideInInspector] _Glossiness("Smoothness", Float) = 0.0
        [HideInInspector] _GlossyReflections("EnvironmentReflections", Float) = 0.0

        [HideInInspector][NoScaleOffset]unity_Lightmaps("unity_Lightmaps", 2DArray) = "" {}
        [HideInInspector][NoScaleOffset]unity_LightmapsInd("unity_LightmapsInd", 2DArray) = "" {}
        [HideInInspector][NoScaleOffset]unity_ShadowMasks("unity_ShadowMasks", 2DArray) = "" {}
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
            "IgnoreProjector" = "True"
        }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend[_SrcBlend][_DstBlend], [_SrcBlendAlpha][_DstBlendAlpha]
            ZWrite[_ZWrite]
            Cull[_Cull]
            AlphaToMask[_AlphaToMask]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex MapPassVertex
            #pragma fragment MapPassFragment

            // -------------------------------------
            // Material Keywords
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _RECEIVE_SHADOWS_OFF
            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
            #pragma shader_feature_local_fragment _OCCLUSIONMAP

            // -------------------------------------
            // Universal Pipeline keywords
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SCREEN_SPACE_IRRADIANCE
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"


            // -------------------------------------
            // Unity defined keywords
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fragment _ LIGHTMAP_BICUBIC_SAMPLING
            #pragma multi_compile_fragment _ REFLECTION_PROBE_ROTATION
            #pragma multi_compile _ DYNAMICLIGHTMAP_ON
            #pragma multi_compile _ USE_LEGACY_LIGHTMAPS
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fragment _ DEBUG_DISPLAY
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"

            //--------------------------------------
            // GPU Instancing
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #define REQUIRES_WORLD_SPACE_POS_INTERPOLATOR
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            #include "ShooterViewModel.hlsl"

            // ADR-142: first-person renderers take the view-model projection; everything else is Lit's vertex stage.
            Varyings MapPassVertex(Attributes input)
            {
                Varyings output = LitPassVertex(input);
                output.positionCS = ShooterViewModelClip(output.positionWS, output.positionCS);
                return output;
            }

            TEXTURE3D(_ShooterAoVolume);
            SAMPLER(sampler_ShooterAoVolume);
            float4 _ShooterAoVolumeMin;      // xyz = volume minimum corner (m)
            float4 _ShooterAoVolumeInvSize;  // xyz = 1 / volume extent (m)
            // ADR-132: actors pass their ambient visibility in the renderer user value (bit 31 = actor, low 16 bits =
            // visibility), which is per draw and SRP Batcher compatible; map renderers keep the default 0.
            bool ShooterIsActor() { return (unity_RendererUserValue & 0x80000000u) != 0u; }
            half ShooterActorAo() { return (half)((float)(unity_RendererUserValue & 0xFFFFu) * (1.0 / 65535.0)); }
            float4 _ShooterHeightFog; float4 _ShooterFogTint;
            float _ShooterAoVolumeStrength;  // 0 = off (no map bound or tier off)
            // ADR-140: 1 = break up photo-texture repetition on upward-facing map surfaces (set by ProductMapView).
            float _ShooterAntiTiling;
            // ADR-140: the alternate tiling is the material UV turned 37 degrees and offset; its tangent-space normals turn back.
            static const float2x2 ShooterAntiTileRotation = float2x2(0.7986355, -0.6018150, 0.6018150, 0.7986355);

            half ShooterAmbientOcclusion(float3 positionWS, half3 normalWS)
            {
                // Half a cell along the normal keeps surfaces from sampling the dilated solid interior behind them.
                float3 uvw = saturate((positionWS + normalWS * 0.35 - _ShooterAoVolumeMin.xyz) * _ShooterAoVolumeInvSize.xyz);
                half visibility = SAMPLE_TEXTURE3D_LOD(_ShooterAoVolume, sampler_ShooterAoVolume, uvw, 0).r;
                return lerp(1.0h, visibility, (half)saturate(_ShooterAoVolumeStrength));
            }

            void MapPassFragment(Varyings input, out half4 outColor : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // Gradients of the alternate tiling are taken here, in uniform flow, so it can be sampled inside a branch.
                float2 uvAlt = mul(ShooterAntiTileRotation, input.uv) + float2(0.37, 0.71);
                float2 uvAltDx = ddx(uvAlt), uvAltDy = ddy(uvAlt);
                SurfaceData surfaceData;
                InitializeStandardLitSurfaceData(input.uv, surfaceData);
                // ADR-139: licensed PBR sets use the same packed Lit mask as the procedural surfaces (smoothness in alpha).

                bool actor = ShooterIsActor();
                half ao = actor ? ShooterActorAo() : ShooterAmbientOcclusion(input.positionWS, normalize(input.normalWS));
                surfaceData.occlusion *= ao;
                float3 world = input.positionWS;
                half3 detailWorld=normalize(input.normalWS);
                if(!actor)
                {
                // ADR-140: anti-tiling. On upward-facing surfaces (ground, apron, flat roofs) a ~27 m world-space field
                // blends in the same albedo and normal at the alternate tiling, so a 2-4 m photo tile stops repeating in a
                // grid. About 40 % of the ground keeps the base tiling and skips the branch (no extra fetch); walls never
                // take it. Occlusion and smoothness stay on the base tiling.
                half up = (half)saturate(normalize(input.normalWS).y * 4.0 - 3.0);
                float field = 0.5 + 0.5 * sin(world.x * 0.23 + 1.7 * sin(world.z * 0.17)) * sin(world.z * 0.21 + 1.3 * sin(world.x * 0.11));
                half alternate = (half)(smoothstep(0.38, 0.62, field) * up * _ShooterAntiTiling);
                UNITY_BRANCH if (alternate > 0.002h)
                {
                    half4 albedoAlt = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, uvAlt, uvAltDx, uvAltDy);
                    surfaceData.albedo = lerp(surfaceData.albedo, albedoAlt.rgb * _BaseColor.rgb, alternate);
                    #ifdef _NORMALMAP
                    half3 normalAlt = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_BumpMap, sampler_BumpMap, uvAlt, uvAltDx, uvAltDy), _BumpScale);
                    normalAlt.xy = (half2)mul(transpose(ShooterAntiTileRotation), (float2)normalAlt.xy);
                    surfaceData.normalTS = normalize(lerp(surfaceData.normalTS, normalAlt, alternate));
                    #endif
                }
                // Numeric macro variation: no texture fetch, ~20 m and ~7 m bands break up the 4 m tile (ADR-106).
                // Smooth low-frequency spatial modulation avoids a visible grid at cell edges.
                float variation = .935 + .045 * sin(world.x * .19 + sin(world.z * .13)) + .02 * sin(world.z * .61 + 1.7 * sin(world.x * .43));
                // ADR-116: the same bands also shift hue (sun-bleached warm vs shaded cool) so large walls do not read flat grey.
                half warmth = (half)saturate(.5 + .5 * sin(world.x * .11 + 1.3 * sin(world.z * .17)) * sin(world.z * .07 + .8));
                half3 hueShift = lerp(half3(.96h, .98h, 1.03h), half3(1.04h, 1.0h, .93h), warmth);
                half3 baseNormal0 = normalize(input.normalWS);
                // Rain streaks: walls darken in vertical runs below their tops (world-space, no texture fetch).
                half wall = (half)saturate(1 - abs(baseNormal0.y) * 3);
                half runs = (half)saturate(sin(world.x * 2.3 + world.z * 1.9 + 3.1 * sin(world.x * .37 - world.z * .29)) * 1.6 - .6);
                half streaks = wall * runs * (half)saturate(1 - frac(world.y * .25) * .9) * .16h;
                half dirt = saturate(1-world.y/1.25) * .18h + (1-ao)*.26h;
                surfaceData.albedo *= variation * hueShift * (1 - streaks) * lerp(half3(1,1,1), half3(.52h,.44h,.33h), dirt);
                surfaceData.smoothness *= 1-dirt*.65h;
                #ifdef _NORMALMAP
                half3 weights = pow(abs(normalize(input.normalWS)), 4); weights /= max(dot(weights,half3(1,1,1)),.001h);
                // ADR-106: a gentle 0.55/m re-sample (was 1.7/m) adds near variation without high-frequency glitter.
                half3 nx = SampleNormal(world.zy * .55, TEXTURE2D_ARGS(_BumpMap,sampler_BumpMap));
                half3 ny = SampleNormal(world.xz * .55, TEXTURE2D_ARGS(_BumpMap,sampler_BumpMap));
                half3 nz = SampleNormal(world.xy * .55, TEXTURE2D_ARGS(_BumpMap,sampler_BumpMap));
                half3 baseNormal=normalize(input.normalWS);
                half3 xWorld=half3(nx.z*sign(baseNormal.x),nx.y,nx.x);
                half3 yWorld=half3(ny.x,ny.z*sign(baseNormal.y),ny.y);
                half3 zWorld=half3(nz.x,nz.y,nz.z*sign(baseNormal.z));
                detailWorld=normalize(xWorld*weights.x+yWorld*weights.y+zWorld*weights.z);
                #endif
                }

            #ifdef LOD_FADE_CROSSFADE
                LODFadeCrossFade(input.positionCS);
            #endif

                InputData inputData;
                InitializeInputData(input, surfaceData.normalTS, inputData);
                if(!actor)inputData.normalWS=normalize(inputData.normalWS+(detailWorld-normalize(input.normalWS))*.14h); // ADR-116: .10 -> .14 (still the gentle 0.55/m re-sample)
                SETUP_DEBUG_TEXTURE_DATA(inputData, UNDO_TRANSFORM_TEX(input.uv, _BaseMap));

            #if defined(_DBUFFER)
                ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);
            #endif

                InitializeBakedGIData(input, inputData);

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                float heightDensity=_ShooterHeightFog.x*exp(-max(0,world.y)*_ShooterHeightFog.y);
                float heightFog=saturate(1-exp(-distance(world,_WorldSpaceCameraPos)*heightDensity));
                color.rgb=lerp(color.rgb,_ShooterFogTint.rgb,heightFog*.22); // ADR-116: .35 -> .22 keeps distant colour
                color.a = OutputAlpha(color.a, IsSurfaceTypeTransparent(_Surface));
                outColor = color;

            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        // Lit's DepthOnly pass with the ADR-142 view-model projection.
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull[_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex MapDepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            #include "ShooterViewModel.hlsl"
            Varyings MapDepthOnlyVertex(Attributes input)
            {
                Varyings output = DepthOnlyVertex(input);
                output.positionCS = ShooterViewModelClip(TransformObjectToWorld(input.position.xyz), output.positionCS);
                return output;
            }
            ENDHLSL
        }

        // Lit's DepthNormals pass (SSAO on Balanced/High) with the ADR-142 view-model projection.
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull[_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex MapDepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _PARALLAXMAP
            #pragma shader_feature_local _ _DETAIL_MULX2 _DETAIL_SCALED
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            #include "ShooterViewModel.hlsl"
            Varyings MapDepthNormalsVertex(Attributes input)
            {
                Varyings output = DepthNormalsVertex(input);
                output.positionCS = ShooterViewModelClip(TransformObjectToWorld(input.positionOS.xyz), output.positionCS);
                return output;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/META"
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
