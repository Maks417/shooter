# Feature: weapons

Weapon geometry is built from code under `Generation/Core/Geometry` and `Generation/Core/Weapons`. Combat mechanics belong to [combat](combat.md), and geometry can never change damage, fire rate or magazine size.

The versioned recipe parameters are in the hash-locked [weapon recipe baseline](../weapon-recipe-baseline.md). The ADRs below explain each step.

## Construction

Parts come from the `ShapeKit` kernel (`Generation/Core/Geometry/ShapeKit.cs`, [ADR-106](../decisions.md#adr-106--accepted-kernel-built-weapons-gloves-soldiers-and-structured-map-surfaces)):
- rounded side-profile slabs for receivers, guards, slides and stocks;
- turned barrels, muzzle devices, scopes and rings;
- superellipse lofts for handguards and stocks;
- a sampled grip loft;
- curved extruded magazines;
- real rail teeth.

All dimensions are real metres. Mechanical parts are closed sections with explicit joins, never general CSG.

**Archetypes.** `ProfileArsenalGeometry` / `ArsenalGeometry` build every named gun from an archetype:
- `ak`, `ar`, `dmr`, `bolt`, `scar`, `pump`;
- `pistol-striker`, `pistol-eagle`.

Each archetype also takes parts: `barrelFrontMm`, `furniture`, `muzzle`, `optic`, `stock` (`fixed`, `collapsible`, `none` …).

**Material slots:**

| Slots | Material |
|---|---|
| 0–4 | Coated metal, polymer, machined steel, recess/rubber, olive enamel |
| 5 | Wood |
| 6 | Gold |
| 7–10 | Knife and grenade finishes |
| 11 | Sight glass |

**Generator versions** (`geometry.weapon`):
- **1.4.0** gives bare-rail primaries ([ADR-107](../decisions.md#adr-107--accepted-armory-loadouts-and-reusable-rail-mounted-sights)).
- **1.5.0** adds `scar`, `pump` and the collapsible stock ([ADR-118](../decisions.md#adr-118--accepted-m4a1-mk-16-m24-sws-and-m870-pellets-shell-reloads-and-geometryweapon-150)). It builds every 1.4.0 recipe byte-identically.
- **Older versions** stay buildable for their fixtures and reject regeneration under a new identity.

**Sockets.** Each socket has a stable semantic ID and a rigid local transform, with no non-uniform scale:
- muzzle (+Z);
- chamber/ejection;
- magazine;
- left and right hand grips;
- shoulder;
- sight eye line;
- rails.

Sockets and collision are declared per archetype. They match across every visual variant to within 1 mm and 0.1°. Invalid lengths or socket orientations return a structured compile error. Extreme seeds cannot detach parts or change gameplay dimensions.

**LODs.** Each gun has four LODs plus separate **magazine** and **cycle** (bolt, slide or pump forend) meshes. The initial triangle ceilings are rifle 18k/8k/3k/800 and pistol 8k/4k/1.5k/400. First-person view uses LOD0 independently of the world LOD. Gameplay collision uses simplified bounds.

**Props.** The knife and grenade are `LoadoutPropGeometry` (`geometry.loadout-prop` 1.1.0, [ADR-111](../decisions.md#adr-111--accepted-knife-and-grenade-overhaul-one-handed-hold-cut-and-throw-half-map-grenade-range-sound-explosion-models)):
- an M-style clip-point knife;
- an M67 grenade with spoon, pin and ring.

Both are held one-handed.

## Rail-mounted sights (ADR-107)

Sights are separate meshes (`ProfileArsenalGeometry.BuildSight`, `WeaponSights.cs`), built in the gun's weapon space for its archetype rail. Packages hold one mesh set per (sight, archetype), named `sight-<sight>-<kind>`. The fingerprint is `geometry.weapon-sight.1.1.0`.

| Sight | Look | ADS |
|---|---|---|
| `irons` | Archetype irons (AR rear block, flip-up pair on DMR/bolt/Mk 16, AK leaf, ghost ring on the M870) | 52/80 hip FOV, soft vignette |
| `collimator` | Open reflex sight with one clear glass pane ([ADR-115](../decisions.md#adr-115--accepted-open-reflex-collimator-with-a-clear-glass-pane)) | 1.2x, gun stays in view, one red dot ([ADR-117](../decisions.md#adr-117--accepted-single-point-collimator-dot-and-12x-collimator-zoom)) |
| `scope2` | M16 prism | PiP 2x |
| `scope4` | Turret scope | PiP 4x |
| `scope8` | Long scope | PiP 8x |

`WeaponSights.EyeFor(kind, sight)` gives the line of sight for first-person ADS and for the third-person head solve. Scoped ADS is a screen-space PiP: digital lens zoom with a blurred hip-FOV periphery ([ADR-065](../decisions.md#adr-065--accepted-screen-space-pip-rifle-scope-blurred-periphery)). Sights never change combat numbers.

## First-person handling

**Hands.** The rig is `fp.hand.v2`, with 17 camera-only joints per hand ([ADR-069](../decisions.md#adr-069--accepted-articulated-near-field-hands-and-global-analytic-reflections)). Only this skeleton is packaged and it is never drawn: the licensed arms below are solved onto its joints. The generated glove meshes left the map packages with ADR-160.

**Licensed arms** ([ADR-129](../decisions.md#adr-129--accepted-licensed-first-person-arms-wrapped-support-grips-strafe-clip-facing-and-grenade-start-contact)). With the authored bodies on (the product), the player sees the arms of their own licensed soldier, not the packaged gloves:
- `ProductActorPresentation` builds a second `AuthoredSoldierBody` of the local player's variant and team under the camera. `ConvertToFirstPersonArms` drops its clips and gear and cuts each skinned mesh to the forearm, hand and outer upper-arm triangles, one renderer per side, with no shadows. The cut is made once per variant.
- The `fp.hand.v2` bones stay posed but hidden. Their wrist (including reload and pin-pull reach) is the target for the slots without a gun socket.
- **Trigger hand.** The gun's pistol grip is fitted from its own vertices (a raked axis and a half width under the `right-hand-grip` socket). The knuckles stack up that axis with the index knuckle under the receiver, the fingers and thumb wrap the grip, and the index finger lies along the trigger guard, curling with the trigger. The knife sits in the fist at the rig wrist; the grenade is cradled palm-up. Hands are drawn at 0.8 of the body's.
- **Support hand.** The palm lies under the gun's own handguard and the fingers wrap its radius (`AuthoredHandGrip`). The handguard is found by slicing the gun's triangles (and its moving part, for a pump forend) across the bore near the `left-hand-grip` socket, which itself sits under the handguard on most recipes. Reload reach moves the wrist, opens the fingers and turns the hand from the handguard to a magazine grab. The support arm shows only when the packaged hand would.
- **Shoulders and elbows** ([ADR-142](../decisions.md#adr-142--accepted-first-person-arms-visible-support-grip-bent-arms-slimmer-sleeves-and-a-view-model-projection)). Camera-local anchors below and beside the eye, close enough that both arms bend; the elbows bend toward fixed poles down and out of view, so each forearm crosses from a lower corner at an angle. The support grip is the palm-up grip rolled 38° toward the view, so the hand shows beside the handguard. Sleeves are drawn 0.8 as thick with smoothed normals and a first-person-only deeper tone.
- **Authored view poses** ([ADR-143](../decisions.md#adr-143--accepted-authored-first-person-view-poses-a-pose-editor-and-the-first-motion-layers)). A weapon definition can author `visual.viewPose`: support wrap (`Under`/`Over`), roll around the bore, finger lean, slide along the bore, an optional handguard radius, and both arms' shoulders and elbow poles. Loadout long guns hold the handguard overhand from its top-left with the back of the hand toward the eye, canted 12°, the support forearm a long diagonal from the lower left; pistols bring both forearms up from the bottom edge. Tune poses live in **Shooter > View Pose Editor** (saves through `Tools/set_weapon_view_pose.py`) or render candidates in batch with `ShooterViewPoseSweep.Capture`.
- **Motion** ([ADR-143](../decisions.md#adr-143--accepted-authored-first-person-view-poses-a-pose-editor-and-the-first-motion-layers)). Strafing rolls the gun up to 3.5°; geometry closer than 0.75 m along the view lowers it (fully at 0.35 m). Both fade at ADS. The gun's travel to the sight, the FOV and the view-model projection share one ease.
- **Licensed first-person arms** ([ADR-144](../decisions.md#adr-144--accepted-licensed-first-person-arms-glove-and-sleeve-through-a-code-owned-glb-importer)). The drawn arms are JUST's CC-BY "Hand With Gloves" (hard-knuckle glove and cloth sleeve, 2K/1K PBR), imported from its `.glb` by the code-owned `GlbArtImporter`. They follow the body's first-person rig bone for bone (`AuthoredSoldierBody.AdoptFirstPersonSkin`), so grips, IK, finger curls and the review metrics still run on that rig. The support thumb's opening is authored per weapon (`viewPose.supportThumbOpenDegrees`).
- **Licensed AK pilot** ([ADR-145](../decisions.md#adr-145--accepted-licensed-first-person-ak-pilot-an-animated-weapon-pack-drives-the-view-model)). In first person the AK-47 is DuqueCD7's CC-BY animated pack: its PBR gun and its authored clips (idle, aim, fire, reload, equip, walk, run) play from the game state through `LicensedViewModel`, with JUST's arms riding the pack's arm bones, the pack camera locked to the game camera, an ADS sight correction (authored since ADR-150) and a 62° view-model framing FOV. Every other gun, and the AK in third person, keep the procedural meshes and IK.
- **Licensed M4A1** ([ADR-147](../decisions.md#adr-147--accepted-licensed-first-person-m4a1-and-per-pack-view-models)). BarcodeGames' CC-BY M4 pack draws the first-person M4A1 the same way (draw, fire, reload and empty reload clips; roles the pack lacks fall back to its idle and the procedural layers). Each pack is a descriptor (clips by role, bones, textures, framing), since ADR-150 the weapon definition's `visual.licensedView` block; while a pack shows, the view-model dolly stays on at ADS so parts at the lens are not cut.
- **Licensed G17** ([ADR-148](../decisions.md#adr-148--accepted-licensed-first-person-g17-from-duquecd7s-pistol-pack)). DuqueCD7's CC-BY pistol pack draws the first-person G17 (idle, walk, run, aimed, fire, reload and equip clips) as a hammer-fired steel pistol. The rig has no eye bone, so the head joint stands in. The pack's framing pulls the rig toward the eye, and its `ActionOffset` steps the reload and draw back out so they stay off the lens. The Golden Eagle stays procedural: the pack offered for it was ripped from a commercial game.
- **Licensed knife** ([ADR-149](../decisions.md#adr-149--accepted-licensed-first-person-knife-from-djmaesens-animated-knife)). DJMaesen's CC-BY animated knife draws the first-person knife. Its single take is split at import into an idle, cuts and a draw. Swings alternate two cuts, aiming keeps the hold, and the blade trail follows the licensed blade.
- **Aimed sight lines, mounted optics and packs as data** ([ADR-150](../decisions.md#adr-150--accepted-aimed-sight-lines-licensed-weapons-as-data-and-weapon-skins)). Each licensed gun authors its iron sight line (rear notch or aperture, front post tip) in its weapon bone's frame, and ADS lays it along the view at an authored eye relief, following the aimed clip's breathing sway so the sights stay centred. A licensed rifle's rail point takes the same packaged ADR-107 collimator and scopes, and ADS aims through them; the M4's rear aperture folds while one is mounted. The packs themselves are data: a weapon definition's `visual.licensedView` block (see below). After a licensed weapon, the IK path shows both hands again (the grenade had lost them).
- **Licensed arsenal** ([ADR-153](../decisions.md#adr-153--accepted-licensed-arsenal-static-guns-held-by-donor-packs)). The AK-102, M16A4, Mk 16, Mk 14 EBR, M24, Orsis T-5000M (id `weapons/mtac338`), M870 and Golden Eagle (a gold-finished Desert Eagle) are pinned CC-BY static models held by a donor pack's rig (AK, M4 or G17) with JUST's arms, their magazine and bolt, slide or pump riding the donor's bones. Every licensed gun, the pack guns included, also draws in third person, dropped and in icons from its licensed model, with mounted sights moved onto its rail. The 2×, 4× and 8× scopes draw the licensed Leupold VX-6 (`Content/Sights/leupold-vx6.sight.json`). The collimator and the weight-0 legacy weapons are still procedural.
- **View-model projection** ([ADR-142](../decisions.md#adr-142--accepted-first-person-arms-visible-support-grip-bent-arms-slimmer-sleeves-and-a-view-model-projection)). First-person renderers (bit 30 of the renderer user value) are drawn through a dolly zoom (`ShooterViewModel.hlsl`, `ViewModelProjection`): the default-80° framing at 40 cm at any hip FOV, smaller near parts, and a depth that keeps walls from cutting the gun. ADS blends to the identity. Effects on the view model use `ViewModelProjection.Apparent`.
- **Reload framing.** The reload choreography lifts the gun toward the screen centre for its whole window: a long gun by (−3, +6, +3) cm and a pistol by (−2, +8, +1) cm, so the well and support hand stay in view. A reach up over the gun (slide rack, charging handle) turns the support hand palm down.
- **Sidearm hip pose.** The G17 and Golden Eagle sit higher and nearer the centre, turned 6° inward with an 8° cant (ADR-143), so both hands show on the grip (their `nearFieldHipBias`, `hipRotationDegrees` and `viewPose` in `Content/Weapons`).
- **Missing data.** No glove fallback: a body without measured hands or arm triangles throws.

**Choreography** comes from per-weapon numeric key tables (`MotionCurve`, [ADR-099](../decisions.md#adr-099--accepted-per-weapon-first-person-hand-and-weapon-choreography)):
- the reload sequence for each handling style (`Rifle`, `Ak`, `Bolt`, `Pistol`, pump shell-by-shell), with a visible magazine exchange and a fresh magazine carried in the support hand;
- per-weapon draw styles that fill the authoritative equip ticks;
- the knife slash and the grenade pin, cook and throw;
- sprint carry, jump and landing, crouch, slide, look inertia and idle breathing.

**Constraints.** Every layer is cosmetic and ADS-safe, and reduced motion scales it down. Presentation drives the magazine and cycle parts from the reload phase and from `ShotAccepted`. Camera-local placement never changes the ballistic origin, the hit pose or the sockets.

## Packages

Weapon meshes ship in one shared `shooter.weapon-package.v1` package beside the map packages ([ADR-078](../decisions.md#adr-078--accepted-shared-weapon-package-separate-from-map-packages)). `weapons.json` names its root hash.

- **Load.** `VerifiedMapPackageStore.TryLoadVisual` loads and hash-checks the package once and attaches it to every map's visual payloads. A missing or corrupt package fails the load, with no regeneration fallback.
- **Release.** `Package-Release.ps1` ships the package and adds `weapons:<root>` to the content closure.

## Adding or tuning a weapon (ADR-077)

Each weapon is one file, `Content/Weapons/<name>.weapon.json`, which holds:
- combat stats (fire mode, burst, falloff, move speed, `spawnWeight`; 0 keeps a gun out of random loadouts; optional `lethalOnHit` for single-projectile guns, [ADR-125](../decisions.md#adr-125--accepted-bolt-action-snipers-kill-on-any-hit));
- near-field handling;
- `visual.sights` (a default plus the allowed list);
- muzzle flash;
- the shot voice, and for a named gun without its own recording `audio.derive` (`from` RifleShot/PistolShot, `pitch`, `gain`): the interim varispeed of the shipped take;
- the kill-feed glyph, and `hud.silhouette` (Rifle, Carbine, Pistol, Knife or Grenade; defaults by family) for the analytic fallback shape;
- optional `visual.skin` ([ADR-150](../decisions.md#adr-150--accepted-aimed-sight-lines-licensed-weapons-as-data-and-weapon-skins)): a skin from `Content/WeaponSkins/<id>.skin.json`, which re-dresses named palette slots (`gold`, `steel`, `wood`, …) with a pinned PBR set from `Art/Weapons/<pack>/Resources/WeaponSkinArt/`: `<prefix>_Color|_NormalGL|_Roughness.jpg`, with an optional `_Metalness.jpg`, plus tiling in metres, tint, smoothness and bump scale. All weapons on one `meshKey` wear the same skin. The `gold-plate` skin (ambientCG's CC0 Metal048A) is kept, but no weapon wears it since the Golden Eagle became a licensed model (ADR-153);
- optional `visual.licensedView` (ADR-150): a licensed first-person pack. It holds the `resource` folder, `model`, `clipFolder`, `armRig` (`rigify`, `mixamo` or `c4d-arms`), `bones` (camera, weapon, magazine, and an optional `spareMagazine` joint drawn only during reloads), `clips` by role (`idle`, `fire`, `reload` and `equip` are required), `alternateFire`, the drawn `slots` and their textures, the `framing` (with an optional `supportOffsetAtAds`, a view-frame shift of the support arm at full ADS that keeps the hand off the sight picture), the iron `sight` (rear, front, eye relief), the `rail` (required when `visual.sights` allows a mounted sight) and `foldWithMountedSight`. Every named file must be pinned in `Tools/art-sources.json`. Tune it live in **Shooter > View Pose Editor**, whose save runs `python Tools/set_weapon_view_pose.py <weapon> --licensed '<json>'`. A donor view ([ADR-153](../decisions.md#adr-153--accepted-licensed-arsenal-static-guns-held-by-donor-packs)) names `rigFrom` (a weapon with its own pack) in place of the pack keys and keeps its own `sight`, `rail` and fold box; the gun it draws is its `visual.licensedProp`;
- optional `visual.licensedProp` (ADR-152, ADR-153): a licensed static model. It names the pinned `resource` and `model` (.glb, or .fbx with `slots`), the model-space `origin`, a uniform `scale` and `rotationDegrees` into weapon space. A gun adds `magazine`, optional `cycle` and `hide` parts (node names, a weapon-space box, or both; a drawn part may take a rigid `move` from, to and rotation), the `support`, `sightEye` and `rail` points, and an optional per-material `finish` (tint, metallic, smoothness). It takes no `skin`. `fromView: true` bakes the weapon's own first-person pack instead.
- a licensed optic is its own file, `Content/Sights/<id>.sight.json` (ADR-153, schema `shooter.licensed-sight.v1`): the mounted `sights` it draws (in loadout order, each drawn by at most one file) and a `licensedProp` with the pinned .glb `resource` and `model`, `origin` (the model point on the rail's top centre), `scale`, optional `rotationDegrees`, `finish` and `hide`, and the `eye` point in rail space;

After editing:

```powershell
python Tools/generate_weapon_catalog.py
./Tools/Test-Simulation.ps1
./Tools/Test-Generation.ps1
./Tools/Compile-GameContent.ps1 -Native
```

The generator rewrites ten files. Never edit a `.g.cs` file by hand; CI runs `--check`.
- `WeaponCatalog.g.cs`
- `WeaponVisualProfiles.g.cs`
- `WeaponMeshCatalog.g.cs`
- the sight catalogs
- `KillFeedGlyphs.g.cs`: icon name, fallback silhouette and review gallery per glyph (T195)
- `WeaponShotVoices.g.cs`: the gun-report voice set and named-report derivations used by the mixer and the bank baker (T195)
- `LicensedViewDefinitions.g.cs` and `WeaponSkins.g.cs`: licensed first-person packs and weapon skins (ADR-150)
- `LicensedProps.g.cs`: licensed static models and licensed optics (`LicensedSights`, from `Content/Sights`) (ADR-152, ADR-153)

**What is still a hand edit for a new gun:**
- a new `KillFeedWeapon` member when it needs its own glyph;
- a new `SynthVoiceKind` member and its `CombatAudioBank` file name, appended so earlier bank indexes stay put, plus the audio bank rebuild (a named provenance exception);
- its feature recipe and career placement.

Kill-feed drawing, mixer classification, baker fallbacks and AI range behaviour all follow from the definition.

**Mesh keys.** `visual.meshKey` names the packaged mesh set. `visual.geometryRecipe` names its recipe. A key always maps to one recipe, but several guns may share a key.

**New shapes.** A new rifle shape needs no code ([ADR-082](../decisions.md#adr-082--accepted-geometryweapon-110-parametric-rifle-parts)). Give the definition `visual.geometryParts` (see the [recipe baseline](../weapon-recipe-baseline.md)) and a new `meshKey`. The C# recipe parser enforces every range when the catalog loads.

**New sounds.** A new sound needs a new `SynthVoiceKind` and bank samples ([audio](audio.md)).

## Acceptance

**Automated tests:** primitive bounds, winding, normals and UVs; stable hashes; every socket validated; LOD transitions keep the sights and silhouette.

**Diagnostics.** Offline source renders come from `ShooterFeatureBuild.CaptureArsenal` and `CaptureHandling`. They are not packaged-player evidence.

**Still open:** named in-game look and feel review of every gun and sight (VD3, [visual direction](../visual-direction.md)).
