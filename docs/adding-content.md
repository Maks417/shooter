# Adding content

How to add art, weapons, props, surfaces, soldier skins and sound. Rules for what may be added are in the [art boundary](vision.md#art-boundary). No ADR is needed for adding an asset; write one only when the change alters behaviour or a format.

## Any licensed art file

1. **Check the licence.** CC0, CC-BY 4.0 or CC-BY 3.0, redistributable, with a credible original author. Reject Fuse/Mixamo characters and re-uploads.
2. **Place the files** under `UnityProject/Assets/Shooter/Art/<Category>/<pack-id>/` (`Weapons`, `Environment`, `Soldiers`, `Fx`). Runtime-loaded files go in a `Resources/` subfolder as the existing packs do. Allowed types: `.fbx`, `.glb`, `.png`, `.tga`, `.jpg`, `.hdr`. Pack a `.gltf` first with `python Tools/pack_gltf_glb.py`.
3. **Register the pack** in one step:

   ```powershell
   ./Tools/Add-ArtPack.ps1 -Category Weapons -PackId <author-model> -Title '<title>' -Author '<author>' -SourceUrl https://... -License CC-BY-4.0 -Attribution '"<title>" by <author> (<profile url>), licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/)' -Notes '<what the files are and any changes>'
   ```

   It adds the pack entry to `Tools/art-sources.json`, pins every file by hash (`Update-ArtSources.ps1`), regenerates `CREDITS.md` and runs `Test-SourceProvenance.ps1`. Run it once before copying files to create the folder; run it again after changing files to re-pin them.
4. **Open Unity once** so the code postprocessors import the files, commit the `.meta` files, and run `./Tools/Test-SourceProvenance.ps1` again.

## A weapon

1. Add the art pack as above, under `Art/Weapons/<pack>/Resources/WeaponArt/<gun>/`.
2. Add or edit `Content/Weapons/<id>.weapon.json`: gameplay values, a `visual.licensedProp` block (world, dropped and icon model) and a `visual.licensedView` block (first person; `rigFrom` names a donor animated pack). An optic also needs `Content/Sights/<id>.sight.json`.
3. Survey the support, sight and rail points with the editor tool (`ShooterLicensedArsenalTools`, `-shooterDescribe`); it puts the model's pistol grip top on `visual.sockets.grip`, then tune the pose with the View Pose Editor or `python Tools/set_weapon_view_pose.py`.
4. Run `python Tools/generate_weapon_catalog.py`; it rewrites the generated `.g.cs` tables.
5. A gun names its own points under `visual.sockets` (trigger grip at the origin, support hand, magazine, shoulder, sight eye, muzzle; metres in weapon space) and, when it mounts sights, `visual.sights.mountKind`. Sight rail data per mount kind is in `Content/Sights/mounts.json`. Every weapon needs a `licensedProp`: there is no generated gun, recipe, ADR or lock refreeze. A gun without art of its own can borrow another weapon's pack with `licensedProp.fromView: "weapons/<id>"`. Until the old generator is deleted a gun still names a `geometryRecipe` in `UnityProject/Assets/Shooter/Generation/FeatureRecipes/`, and adding a recipe there needs a feature-lock refreeze ([ADR-160](decisions.md#adr-160--accepted-licensed-art-first-retired-character-and-weapon-generators-networking-removed-lighter-process)).
6. Run `./Tools/Test-All.ps1` and the Unity EditMode tests.

Details: [weapons](features/geometry-weapons.md).

## A map prop or vehicle

1. Add the art pack with `./Tools/Add-ArtPack.ps1`; the model goes in `Art/Environment/<pack>/Resources/EnvArt/props/<model>.glb`.
2. Add a row to `Content/Props/cover-props.json`:
   - `cover`: a model drawn in place of block cover. `layout` is `stack` (box-like, tiles the block; `size` is the model's X, Y, Z in metres with Z the long axis) or `barrels` (upright, `size` is diameter, height, diameter). `metal` picks the bullet impact sound. Optional: `fileScale` (draw larger than the file), `flipLayers`, `turnDegrees`, `skipNodes`.
   - `vehicles`: the model for a parked vehicle feature, keyed by `ArenaFeatureKind` name. `turnDegrees` brings the model's front onto +Z.
   - `container`: the cargo-container model.
3. Run `python Tools/generate_prop_catalog.py`; it checks the file is pinned and rewrites `CoverPropCatalog.g.cs`. No C# edit is needed.
4. Recompile content: `./Tools/Compile-GameContent.ps1`.

A cover block picks its model by `hash(box id) % rows`, so adding a cover row changes which block shows which model on every map. Collision never changes. The layout code is `Generation/Core/Environment/CoverPropDressing.cs`; drawing is `Presentation/Rendering/ProductMapProps.cs`.

Details: [maps](features/tdm-map-layouts.md).

## A surface or sky

Add the ambientCG set or Poly Haven HDRI as an art pack, then map it to a material role or map in `env-art.json`. Details: [materials and rendering](features/materials-rendering.md).

## A soldier skin

Add the model as an art pack under `Art/Soldiers/`, rig it if needed (`./Tools/Rig-SoldierArt.ps1`, needs Blender 5.3), and add a variant to `Resources/SoldierArt/soldier-skins.json`. Details: [soldiers and animation](features/soldiers-animation.md).

## Sound

The combat bank and music are built by the audio tools from provenance-recorded sources. Details: [audio](features/audio.md).

## A map

See [adding a map](features/tdm-map-layouts.md).
