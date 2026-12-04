# Adding content

How to add art, weapons, props, surfaces, soldier skins and sound. Rules for what may be added are in the [art boundary](vision.md#art-boundary). No ADR is needed for adding an asset; write one only when the change alters behaviour or a format.

## Any licensed art file

1. **Check the licence.** CC0, CC-BY 4.0 or CC-BY 3.0, redistributable, with a credible original author. Reject Fuse/Mixamo characters and re-uploads.
2. **Place the files** under `UnityProject/Assets/Shooter/Art/<Category>/<pack-id>/` (`Weapons`, `Environment`, `Soldiers`, `Fx`). Runtime-loaded files go in a `Resources/` subfolder as the existing packs do. Allowed types: `.fbx`, `.glb`, `.png`, `.tga`, `.jpg`, `.hdr`. Pack a `.gltf` first with `python Tools/pack_gltf_glb.py`.
3. **Add the pack entry** to `Tools/art-sources.json`: `id`, `title`, `author`, `sourceUrl`, `license`, `notes`, and for CC-BY an `attribution` line that names any changes.
4. **Pin the files:** `./Tools/Update-ArtSources.ps1` rewrites the per-file hash list.
5. **Open Unity once** so the code postprocessors import the files, and commit the `.meta` files.
6. **Regenerate credits:** `python Tools/generate_credits.py`.
7. **Check:** `./Tools/Test-SourceProvenance.ps1` and `python Tools/generate_credits.py --check`.

## A weapon

1. Add the art pack as above, under `Art/Weapons/<pack>/Resources/WeaponArt/<gun>/`.
2. Add or edit `Content/Weapons/<id>.weapon.json`: gameplay values, a `visual.licensedProp` block (world, dropped and icon model) and a `visual.licensedView` block (first person; `rigFrom` names a donor animated pack). An optic also needs `Content/Sights/<id>.sight.json`.
3. Survey the support, sight and rail points with the editor tool (`-shooterDescribe`), then tune the pose with the View Pose Editor or `python Tools/set_weapon_view_pose.py`.
4. Run `python Tools/generate_weapon_catalog.py`; it rewrites the generated `.g.cs` tables.
5. A weapon id that has never existed also needs a recipe in `UnityProject/Assets/Shooter/Generation/FeatureRecipes/` until that dependency is removed ([ADR-160](decisions.md#adr-160--accepted-licensed-art-first-retired-character-and-weapon-generators-networking-removed-lighter-process), step 3).
6. Run `./Tools/Test-All.ps1` and the Unity EditMode tests.

Details: [weapons](features/geometry-weapons.md).

## A map prop or vehicle

1. Add the art pack under `Art/Environment/<pack>/Resources/EnvArt/props/`.
2. Add its entry to `env-art.json` in the environment art `Resources` folder.
3. Add the placement rule in `Generation/Core/Environment/CoverPropDressing.cs` and the draw mapping in `Presentation/.../ProductMapProps.cs`.
4. Recompile content: `./Tools/Compile-GameContent.ps1`.

Details: [maps](features/tdm-map-layouts.md).

## A surface or sky

Add the ambientCG set or Poly Haven HDRI as an art pack, then map it to a material role or map in `env-art.json`. Details: [materials and rendering](features/materials-rendering.md).

## A soldier skin

Add the model as an art pack under `Art/Soldiers/`, rig it if needed (`./Tools/Rig-SoldierArt.ps1`, needs Blender 5.3), and add a variant to `Resources/SoldierArt/soldier-skins.json`. Details: [soldiers and animation](features/soldiers-animation.md).

## Sound

The combat bank and music are built by the audio tools from provenance-recorded sources. Details: [audio](features/audio.md).

## A map

See [adding a map](features/tdm-map-layouts.md).
