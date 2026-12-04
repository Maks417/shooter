# M11 — Playable build and acceptance — handoff

Evidence log for M11, newest first. Each delivery and change records identities, results and what stays Pending. Records before 2026-11-15 (deliveries up to 0.3.12, T062–T085) are in git history. Current status is in [next playable build](../../next-playable-build.md) and gates are in [acceptance](../../acceptance.md).

## ADR-159 licensed soldier body — 2026-12-04

The owner asked for soldiers after the windows and doors. Recorded in [ADR-159](../../decisions.md#adr-159--accepted-licensed-textured-soldier-body-rigged-by-script-in-place-of-the-low-poly-bodies).

**Art in:** "SF Operator (CC0)" by britdawgmasterfunk (Sketchfab, CC-BY 4.0; owner download). The download is an unrigged mesh; `Tools/Rig-SoldierArt.ps1` rigs and skins it in Blender 5.3 (owner installed it) and writes the FBX and nine 1024 px PNGs. `art-sources.json` now lists 136 files in 27 packs (ten in, four Quaternius head models out).

**Rejected on licence:** doctortex "Soldier" (labelled CC-BY) is an Adobe Fuse character; it was downloaded by the owner at the agent's request and not used. The agent could not tell before the download that one candidate had no skeleton and the other was Fuse output.

**Changed:** every soldier seen in the world is the textured operator with its own helmet, headset and vest: woodland for team one, a derived desert recolour for team two. The first-person arms keep the earlier Quaternius rig, because the new body put hands on four weapons under the first-person visibility floors. Simulation, hit volumes, clips, schemas and locks are unchanged; no lock was refrozen.

**Checks (working tree on `85958cc`, run folders under `Artifacts/m0-foundation/85958cc975fab199efbaf9a3f6ccccdf4c6433bb/`):**

| Check | Result | Run |
|---|---|---|
| Pure suites (`Test-All`) | PASS | `test-all-20261204T141259244Z-4986b079` |
| EditMode | PASS, 176/176 | `tests-editmode-20261204T142200163Z-1b627ebd` |
| PlayMode | PASS, 39/39 | `tests-playmode-20261204T141914288Z-a0866d28` |
| Soldier review capture (`Capture-SoldierSkins`) | PASS (editor diagnostic) | `capture-soldier-skins-20261204T141219252Z-2ae5f499` |
| Source provenance | PASS, 1,818 entries | printed by `Test-SourceProvenance` |

Test failures on the way, all fixed: `FoundationEditorTests` (art not yet hash-pinned), `FirstPersonHandVisibilityTests` (hands too small with the new body; first-person arms moved back to the earlier rig), `ProductViewBindingTests` (asserted a flat uniform colour; now asserts the colour and normal maps), `MenuStagingLifetimeTests` (counted shared texture assets as owned).

Review images are kept in `Artifacts/visual-design/adr-159-soldier/` (the wrapper prunes superseded runs).

**Pending:** owner review in play; frame cost of 36k-triangle soldiers in a player build (no LOD exists for the body); nothing is in an installer. Known limits: one look per team, automatic skin weights (stretching at the waist in a deep crouch), first-person sleeves differ from the world body.

## ADR-158 windows and doors — 2026-12-04

The owner asked for windows and doors after the building surfaces. Recorded in [ADR-158](../../decisions.md#adr-158--accepted-door-and-window-joinery-on-site-buildings-window-sills-drawn-as-wall).

**Defect found and fixed (from ADR-156):** every thin cover slab the props step drew as a concrete barrier was the sill under a ground-floor window (20 across the three maps), so a jersey barrier stood in each of those windows. The agent's review of the ADR-156 captures missed it. Sills are wall again; with the owner's approval the barrier rule and the `emran-bayati-jersey-barrier` pack are removed.

**Art in:** ambientCG Planks023A (CC0, owner approved the download), bytes unchanged. `art-sources.json` now lists 130 files in 26 packs (the wood set in, the barrier pack out).

**Changed:** each door and window has a casing on both wall faces; windows have a sill board; outdoors, shutters and door leaves are folded back against the wall where they fit. Wood on Old Town and Harbour, painted steel on sheet-steel buildings and Oil Depot. Nothing is drawn inside an opening. Collision, navigation, the plan, the content schemas and the locks are unchanged; no lock was refrozen.

| Map | Openings dressed | Leaves hung | Props after the sill fix (boxes / props / triangles) |
|---|---|---|---|
| Old Town (`training-compound`) | 58 | 60 | 20 / 227 / 399,774 |
| Harbour (`depot-yard`) | 53 | 78 | 29 / 126 / 595,908 |
| Oil Depot (`oil-depot`) | 51 | 54 | 21 / 163 / 463,046 |

**Checks on this source** (uncommitted tree on `ddfba8d`; diagnostic, not acceptance):
- Pure `Test-All.ps1` PASS (`test-all-20261204T131035742Z-c18a0cdd`), with the new `BuildingOpeningsTests`.
- Unity EditMode 176/176 (`tests-editmode-20261204T131322999Z-b3c9b2a4`) and PlayMode 39/39 (`tests-playmode-20261204T132027046Z-f5c9d1c6`).
- `Capture-Maps.ps1` PASS (`m0-foundation/ddfba8d…/capture-maps-20261204T130830023Z-0ea6286b`), now with a door and a window close-up per map. Kept in `Artifacts/visual-design/adr-158-windows-doors` (door and window views at Low and High, High overviews). Reviewed by the agent: sills draw as wall, shutters and leaves lie flat beside their openings with boards running up, steel leaves on Oil Depot, all at Low and High. The Old Town door view shows a door with a casing only (no room for leaves).
- `Test-SourceProvenance.ps1` PASS (1,798 entries).

**Pending / NotClaimed:**
- owner review in play: joinery colour, how many doors have leaves, the look of windows without glass;
- cost in a player build; not in an installer.

**Not done:** no glass or glazing bars (windows are shot through); interior door gaps without a lintel have no casing; upper-floor doors have a casing only.

## ADR-157 building surfaces — 2026-12-04

The owner asked for building surfaces after the map props. Recorded in [ADR-157](../../decisions.md#adr-157--accepted-licensed-brick-plaster-sheet-steel-and-roof-tile-surfaces-on-site-buildings).

**Art in:** four ambientCG CC0 sets (owner approved the downloads): Bricks097, PaintedPlaster017, CorrugatedSteel007A, RoofingTiles012A, 1K JPG, bytes unchanged, added to the `ambientcg` pack. `art-sources.json` now lists 127 files in 27 packs.

**Changed:** building walls and pitched roofs no longer share one concrete and one painted metal.

| Map | Brick walls | Plaster walls | Sheet-steel walls | Pitched roofs |
|---|---|---|---|---|
| Old Town (`training-compound`) | Town Hall, Stable, Granary, Tailor, Market Hall | Cottage, Inn, Smithy, Bakery, Apothecary, Newsagent | none | clay tiles |
| Harbour (`depot-yard`) | Transit Shed, Ice Plant, Customs House | Chandlery, Harbour Office, Pilot House | Net Loft, Fish Market | clay tiles |
| Oil Depot (`oil-depot`) | Drum Store, Pump House, Manifold House | Lab, Control Room | Rack House, Foam Store, Switch House, Meter House | sheet steel |

Shops take brick or plaster by a hash of their name. The chapel, floors, flat roofs, perimeter walls, footings and trim keep their surfaces. Collision, navigation, the plan, the content schemas and the locks are unchanged; no lock was refrozen.

**Draw calls of the solids** (editor log `SHOOTER_MAP_CAPTURE_DRAWS`, overview shot, Low / High): Old Town 9 / 32, Harbour 11 / 36, Oil Depot 10 / 38. No before figure was kept, so the increase is not stated.

**Checks on this source** (uncommitted tree on `601aa6d`; diagnostic, not acceptance):
- Pure `Test-All.ps1` PASS (`m0-foundation/601aa6d…/test-all-20261204T123111781Z-8788e15a`), with the new `BuildingSurfacesTests`.
- Unity EditMode 176/176 (`tests-editmode-20261204T124425957Z-41661d16`), with the new building-surface test, and PlayMode 39/39 (`tests-playmode-20261204T124137969Z-031a5449`). A first EditMode run failed one test that counted Harbour's solids materials (7 expected, now 11); the test was updated.
- `Capture-Maps.ps1` PASS (`capture-maps-20261204T122842521Z-e78e486a`), six views of each map at Low and High. Kept in `Artifacts/visual-design/adr-157-building-surfaces` (overview, team-1 and west views at High, overviews at Low). Reviewed by the agent: brick courses run level on all four sides, steel ribs run upright on walls and from eave to ridge on roofs, tile rows follow the ridge, and all four sets draw at Low and High.
- `Test-SourceProvenance.ps1` PASS (1,796 entries).
- The wrapper has since pruned the superseded `601aa6d…` run folders; the kept captures remain in `Artifacts/visual-design/adr-157-building-surfaces`.

**Pending / NotClaimed:**
- owner review in play: the colours, the brick and plaster mix on Old Town, plaster walls in shade (they read as plain grey from the team-1 spawn view);
- texture memory and frame cost of four more sets in a player build, above all at Low; not in an installer;
- which way the tile overlap faces was reasoned from the normal map, not seen at capture distance.

**Not done:** flat roofs, floors, perimeter walls and the chapel are unchanged; bullet impacts on sheet-steel walls still use the non-metal effect; windows and doors are still openings without frames or glass.

## ADR-156 licensed map props and vehicles — 2026-12-04

The owner asked to start on map art, props first, under the unchanged CC0/CC-BY rule. Recorded in [ADR-156](../../decisions.md#adr-156--accepted-licensed-map-props-and-vehicles-in-place-of-code-drawn-cover-containers-trucks-and-trailers).

**Art in:** four Poly Haven CC0 models (owner approved the download; MD5 checked against the Poly Haven API) and five Sketchfab CC-BY 4.0 models the owner downloaded (Ural 4320, Truck Trailer, Classic Shipping Container, Jersey Barrier and, later the same day, zairiqzairiq's Fuel Truck). The first four had their textures scaled from 2K–4K to 1K when packed (the manifest notes and attribution lines say so); the fuel truck's bytes are unchanged. A fifth owner download, "Sandbags", is not imported: no product map has a sandbag feature.

**Changed:** block cover draws as crate stacks, cement-bag stacks or barrel clusters, thin cover slabs as concrete barriers, cargo-container boxes as shipping containers, trucks, tankers and trailers as vehicle models. Each fills its own collision box; collision, navigation and the content schemas are unchanged, and no lock was refrozen.

**Counts** (editor log `SHOOTER_MAP_PROPS`, same on Low and High):

| Map | Replaced boxes and vehicles | Props | Triangles added |
|---|---|---|---|
| Harbour (`depot-yard`) | 35 | 132 | 606,192 |
| Oil Depot (`oil-depot`) | 25 | 167 | 469,902 |
| Old Town (`training-compound`) | 30 | 237 | 416,914 |

**Checks on this source** (uncommitted tree on `7d2b80d`; diagnostic, not acceptance):
- Pure `Test-All.ps1` PASS (`m0-foundation/7d2b80d…/test-all-20261204T113546420Z-6ff98042`), with the new `CoverPropDressingTests`.
- Unity EditMode 175/175 (`tests-editmode-20261204T113834188Z-f352326a`), with the new `MapPropTests`, and PlayMode 39/39 (`tests-playmode-20261204T114629407Z-ab9a8152`).
- `Capture-Maps.ps1` PASS (`capture-maps-20261204T114918299Z-a69a2a42`): a close view of each model on each map at Low and High. Kept in `Artifacts/visual-design/adr-156-map-props` (High prop views of all maps, Low prop views of Harbour, High overview and team-1 views). Reviewed by the agent: every model draws in place with its textures; the cover slab no longer covers replaced boxes.
- `Test-SourceProvenance.ps1` PASS (1,744 entries); `art-sources.json` lists 110 files in 26 packs.

**Tanker amendment, checked on the uncommitted tree on `a192b98`** (diagnostic, not acceptance): pure `Test-All.ps1` PASS (`m0-foundation/a192b98…/test-all-20261204T120055480Z-b49cc556`), EditMode 175/175 (`tests-editmode-20261204T120409711Z-b82c9964`), PlayMode 39/39 (`tests-playmode-20261204T121158476Z-c06ad034`), `Capture-Maps.ps1` PASS (`capture-maps-20261204T115902838Z-16282989`; tanker views at Low and High kept in `Artifacts/visual-design/adr-156-map-props`), `Test-SourceProvenance.ps1` PASS; `art-sources.json` lists 111 files in 27 packs. The first-pass run ids above are for the tree without the tanker. The wrapper has since pruned the `a192b98…` run folders; the tanker captures remain in `Artifacts/visual-design/adr-156-map-props`.

**Pending / NotClaimed:**
- owner review of every model in play (the squeezed trailer on Old Town, the half-width barrier, the container's open door);
- the frame cost of the added triangles in a player build at Low and High (a play log of the next release); not in an installer;

**Not done:** storage tanks, cargo loads, booths, tarp fences and pipe racks stay code-drawn; building facades and soldiers are untouched.

## ADR-154 frame cost round three — 2026-12-04

The owner asked for an analysis of the performance gaps and for every finding to be fixed. Recorded in [ADR-154](../../decisions.md#adr-154--accepted-frame-cost-round-three-pose-rate-by-distance-budgeted-spawns-a-lighter-high-tier-and-depth-priming) and, for the settings key, [ADR-155](../../decisions.md#adr-155--accepted-render-scale-user-setting-game-v1-additive). Source is on top of `074f330`.

**What the play logs showed** (installed client, 10v10, High, 1920×1080, reference laptop; copies in `Artifacts/visual-design/adr-154-frame-cost`):

| | Harbour (latest log, 0.3.33 by file time) | Old Town (previous log, 0.3.32 by file time) |
|---|---|---|
| FPS, mean / worst 10 s window | 30.2 / 28.2 | 35.1 / 27.3 |
| GPU ms, mean of window p50 | 31.3 | 26.2 |
| Main thread ms, mean of window p95 | 26.8 | 28.0 |
| Simulation ms per tick, worst window p95 | 1.3 | 1.3 |
| Main thread p50 against fully posed soldiers | 3.3 + 1.4 ms each (r = 0.81) | 10.4 + 0.9 ms each (r = 0.58) |
| First playing frame | 967 ms | 1,007 ms |
| Path goal misses / paths | 225 / 4,103 | 636 / 3,105 |
| Stuck events | 48 | 56 |

`SoldierMotion.Evaluate` measured about 3 µs per call in a .NET 10 Release loop on the dev machine (diagnostic), so the per-soldier cost is the Unity side of the pose.

**Changed:** see the two ADRs. In short: pose rate by distance, fingers only at the near LOD, soldier bodies built within 6 ms per frame, a taller floor probe for path goals, High at 2× MSAA with Medium soft shadows, SSAO normals from depth, depth priming on Low with a `-shooterDepthPriming` switch, a `DepthOnly` pass on the water, cached reader delegates and HUD number strings, `poses=full/culled/deferred`, and the `renderScale` setting with its Display slider.

**Checks on this source** (uncommitted tree on `074f330`; dev machine = reference laptop; diagnostic, not acceptance):
- Pure `Test-All.ps1` PASS (`m0-foundation/074f330…/test-all-20261204T104601421Z-e730bbb4`), including the new `UserSettingsTests.RenderScale_defaults_for_older_files_roundtrips_and_is_bounded`.
- Unity EditMode 172/172 (`tests-editmode-20261204T104858697Z-09de2752`) and PlayMode 39/39 (`tests-playmode-20261204T105630573Z-93ddd010`).
- Settings regenerated by `ShooterBuild.InitializeFoundation`: `High.asset` (MSAA 2, soft shadow quality 2), the Balanced and High renderer SSAO source, `provenance.json`, and `QualitySettings.asset` back to the generator's current tier 0.
- Game-v1 lock refrozen under ADR-155 (`python Tools/verify_game_contract_lock.py` PASS).
- `Capture-Maps.ps1` PASS (`capture-maps-20261204T105919266Z-00fdaafe`): the editor log has `SHOOTER_DEPTH_PRIMING tier=0 on=1`, and the Low captures of all three maps draw the solids, props and the Harbour water. Overview and team-1 views at Low and High are kept in `Artifacts/visual-design/adr-154-frame-cost`.

**Pending / NotClaimed:**
- a client build and installer of this source (the owner builds the next release);
- a play log of that release at High and at Low 1280×720: no first-frame freeze, `poses=` with deferred soldiers, main-thread and GPU time against the table above, `navGoalMiss`;
- whether depth priming is a net gain on the reference GPU: one match with `-shooterDepthPriming 0` and one with `1` at Low, or the TDM-5v5 Low benchmark both ways; the default follows that result;
- owner review of soldiers beyond 25 m (half-rate animation), of High with 2× MSAA and Medium shadows, and of the render-scale slider;
- per-tick allocation still above 0 B, so T070 stays FAIL.

**Not done:**
- The map stays one solids renderer on Low.
- The ambient level is unchanged: it is owner-reviewed (ADR-137), and shaded Harbour walls still read dark in the new captures.
- Licensed art for soldiers, facades and props: no files were downloaded. Candidates need the owner's choice and download first (ADR-124).

## Delivery 0.3.33 — 2026-12-03

`Tools/Deliver.ps1 -ForceContent -ReleaseVersion 0.3.33` on clean `3bc5a9c` PASS (`m11-playable-release/3bc5a9c…/deliver-20261203T201744470Z-4efc31fb`). It carries the ADR-152 HUD grenade icon (`c3e8d02`) and ADR-153 on top of 0.3.32.

**Steps:**
- Native content and IL2CPP Client: `m8-runtime-composition/3bc5a9c…/compile-gamecontent-20261203T201744714Z-d852dc74`, `m0-foundation/3bc5a9c…/build-client-20261203T201826588Z-37198271`.
- Smoke PASS (`smoke-client-20261203T202312979Z-8849171b`). Shader warm-up: Depot Yard 5 materials in 52.8 ms, Oil Depot 4 in 48.7 ms, Training Compound 4 in 101.1 ms.
- Package PASS (`package-20261203T202359931Z-245c1ace`). Its `LICENSES.txt` lists every pinned pack, including the eight ADR-153 guns and the Leupold scope.
- Installer `Shooter-Setup-0.3.33.exe`: 205,126,533 bytes (170,381,428 for 0.3.32), SHA-256 `2af6b1a6949c43350efea42ce761abf47e48096f95c2b06869b0576d7c169be6`, workspace clean (`installer-20261203T202407157Z-c0fe72fe`). It is copied with its report to `Artifacts/deliveries/`.

**Published:** GitHub pre-release `v0.3.33` (tag on `3bc5a9c`) with the installer and its `.sha256`. The site and README point at it. The release notes credit every CC-BY pack and keep the DuqueCD7 upstream credit under known issues. They list the borrowed animations (magazine-style reloads on the bolt-action rifles and the shotgun) and the procedural red dot as known issues.

**Tests on the delivered source (`3bc5a9c`):**
- Unity EditMode 171/171 (`tests-editmode-20261203T202640135Z-81a8a4ab`), PlayMode 39/39 (`tests-playmode-20261203T203413381Z-c0bf1095`).
- Pure `Test-All.ps1` PASS (`test-all-20261203T202639304Z-75203cca`); docs and provenance PASS.
- The earlier runs cited in the ADR-153 record were on the uncommitted tree and were pruned when these superseded them.

**Pending / NotClaimed:**
- an install and upgrade over 0.3.32;
- owner review in play of every licensed gun and the scopes, in first and third person;
- GPU time at Low with up to 29 bots carrying licensed guns;
- a real-client play log at High showing no match-start freeze (ADR-151);
- the upstream credit of the DuqueCD7 gun meshes;
- the TDM-5v5 Low benchmark;
- REL01–REL06.

## ADR-153 licensed arsenal — 2026-12-03

The owner asked for every weapon to use licensed models with the AK's JUST hands. They downloaded the art into a local folder; the models in use are listed with their pins in [ADR-153](../../decisions.md#adr-153--accepted-licensed-arsenal-static-guns-held-by-donor-packs). Developed on top of `c3e8d02`.

**Change:**
- Eight static CC-BY guns are imported, pinned and placed in weapon space: AK-102, M16A4, Mk 16 (SCAR-L), Mk 14 EBR, M24, Orsis T-5000M (id `weapons/mtac338`), M870 and the Golden Eagle (ELIZION's Desert Eagle with a gold `finish` on its slide and frame).
- Each is held by a donor pack's rig in first person: the AK rig for the AK-102, M24, Orsis and M870, the M4 rig for the M16A4, Mk 16 and Mk 14, and the G17 rig for the Golden Eagle. Magazine and bolt, slide or pump parts ride the donor's bones.
- Third person, dropped guns and icons draw the licensed model for these eight and for the four pack guns (`fromView`).
- The 2×, 4× and 8× scopes draw 3DYAROSLAV2's Leupold VX-6 on its cantilever mount (`Content/Sights/leupold-vx6.sight.json`) in first and third person and in icons. The collimator stays procedural.
- The Orsis file's magazine lies beside the rifle: it is cut by a box and moved under the receiver (`move`); its stand and loose round are hidden.
- The M-TAC 338 is labelled Orsis T-5000M.
- From the captures: the Deagle sits 2.5 cm lower so the G17 rig's trigger finger reaches its trigger, and its gold is toned down. From EditMode: the Mk 14's iron line is 1.5 cm higher so the M4 rig's support hand stays below it at ADS.

**Results (uncommitted tree, committed as `3bc5a9c`; pruned by the runs on the delivered source, see [Delivery 0.3.33](#delivery-0333--2026-12-03)):**
- Pure `Test-All.ps1` PASS (`test-all-20261203T195613735Z-f72e1d90`).
- Unity EditMode 171/171 (`tests-editmode-20261203T200701325Z-10d05f19`), PlayMode 39/39 (`tests-playmode-20261203T201357404Z-2d7613fe`). The first EditMode run failed 1 of 171 (the Mk 14 support hand 1.0° over the sight line), fixed by the higher Mk 14 line (−1.68°).
- `Test-SourceProvenance.ps1` PASS (1,682 asset entries).
- `generate_weapon_catalog.py --check` PASS; `test_generate_weapon_catalog.py` 60/60; asmdef graph, C0 lock and fixtures PASS.

**Captures** (`Artifacts/visual-design/adr-153-licensed-arsenal`), editor captures, not a client:
- `first-person-sheet.png`: hip, side, mid-reload and aimed views for the first six guns.
- `aim-views-ak47-ak102-m870-m24-mk14-mk16.png`: aimed views against the AK-47 pack.
- `golden-eagle-first-person.png`: the Golden Eagle hip, side, mid-reload and aimed after the placement and gold fixes. `golden-eagle-orsis-first-person-before.png`: the Orsis views and the Golden Eagle before them.
- `leupold-scope-first-person.png`, `leupold-scope-m16-close.png`: the scope at the hip on the Orsis, M24 and M16. At full ADS the analytic scope overlay hides the gun, as before.
- `third-person-sheet.png`, `third-person-front-sheet.png`: every weapon held by a soldier.

**Downloads that could not be used:** the first Desert Eagle archive (Prabhath077's dragon-engraved model, CC-BY-SA, which ADR-124 does not allow) and a different `orsis-t-5000m` archive. The owner then downloaded the correct models. No red dot was downloaded.

**Pending:**
- The licensed red dot (not downloaded).
- The AKM reload pack for the AK-102.
- The legacy weapons, the fallbacks and the completeness gate.
- The M24 and the Orsis are over the 15k triangle budget.
- Real-client recordings, owner review in play and GPU time at Low.

## ADR-152 HUD grenade icon — 2026-12-03

After 0.3.32 the owner asked for the HUD grenade icon to show the RGD-5 outline. Recorded as an amendment to [ADR-152](../../decisions.md#adr-152--accepted-licensed-rgd-5-grenade-prop-from-trips-model). The source is on `1f4ecfa`.

**Change:**
- The icon atlas now traces the grenade from the baked RGD-5 mesh instead of the packaged M67-style LOD0.
- The trace is turned a quarter around +Y so the spoon side faces right.
- This covers the HUD and the kill feed, which both draw `weapon.grenade` from the atlas.

**Results:**
- EditMode 155/155 PASS (`m0-foundation/1f4ecfa…/tests-editmode-20261203T102106023Z-5d3904c0`), including the new `LicensedPropTests.TheHudIconTracesTheRgd5InProfile`.
- PlayMode PASS (`tests-playmode-20261203T102651097Z-ce19a7f8`).
- Pure `Test-All.ps1` PASS (`test-all-20261203T102932191Z-43afbb20`) and `Test-SourceProvenance.ps1` PASS.
- These runs pruned the `b3bdd3e` EditMode, PlayMode and `Test-All` runs cited in [Delivery 0.3.32](#delivery-0332--2026-12-03); their results stay recorded there.

**Captures** (`Artifacts/visual-design/adr-152-rgd5`), rendered from the atlas in the editor, not in a client:
- `hud-icon-before-after.png`: the old round outline (top) and the RGD-5 (bottom) at 14 px, 32 px and 192 px.
- `hud-icon-view-angles.png`: the eight view angles compared.

**Pending:**
- not in an installer (0.3.32 still draws the round outline);
- no real-client capture of the HUD or kill feed;
- owner review.

## Delivery 0.3.32 — 2026-12-03

`Tools/Deliver.ps1 -ForceContent -ReleaseVersion 0.3.32` on clean `b3bdd3e` PASS (`m11-playable-release/b3bdd3e…/deliver-20261203T095305109Z-9c92937b`). It carries ADR-150 to ADR-152 on top of 0.3.31: the `fix/play-log-0331` branch (ADR-151) was merged into `main` with ADR-150 and ADR-152 at the owner's request.

**Steps:**
- Native content and IL2CPP Client: `m8-runtime-composition/b3bdd3e…/compile-gamecontent-20261203T095305353Z-99cba166`, `m0-foundation/b3bdd3e…/build-client-20261203T095339827Z-81cbb671`.
- Smoke PASS (`smoke-client-20261203T095933725Z-4895d615`). Each map logs its ADR-151 `shader-warmup` phase: Depot Yard 5 materials in 68.0 ms, Oil Depot 4 in 50.7 ms, Training Compound 4 in 124.0 ms.
- Package PASS (`package-20261203T100018592Z-ee46ca76`). Its `LICENSES.txt` lists every pinned pack, including Trip's CC-BY RGD-5.
- Installer `Shooter-Setup-0.3.32.exe`: 170,381,428 bytes, SHA-256 `fa09d2ea83013464695c78a1623ed641a21e580d0ba2a006a1b7f880d0b36f19`, workspace clean (`installer-20261203T100025843Z-cd5264ad`). It is copied with its report to `Artifacts/deliveries/`.

**Published:** GitHub pre-release `v0.3.32` (tag on `b3bdd3e`) with the installer and its `.sha256`. The site and README point at it. The release notes credit every CC-BY pack, including the RGD-5, and keep the DuqueCD7 upstream credit under known issues. They describe the ADR-151 freeze and hitch fixes as not yet confirmed by a real play log.

**Tests on the delivered source (`b3bdd3e`):**
- Unity EditMode 154/154 (`tests-editmode-20261203T094341499Z-ba85508d`), PlayMode 39/39 (`tests-playmode-20261203T095023586Z-31b314fe`).
- Pure `Test-All.ps1` PASS (`test-all-20261203T094340448Z-cf7f5e48`); docs, fixtures, contract lock, asmdef graph and provenance PASS.
- The earlier runs cited in the ADR-150 and ADR-152 records were on the uncommitted tree and were pruned when these superseded them.

**Pending / NotClaimed:**
- an install and upgrade over 0.3.31;
- a real-client play log at High showing no match-start freeze (ADR-151);
- owner review in play of the aimed sights, mounted optics, Golden Eagle gold and RGD-5;
- the upstream credit of the DuqueCD7 gun meshes;
- the TDM-5v5 Low benchmark;
- REL01–REL06.

## ADR-152 licensed RGD-5 grenade — 2026-12-03

The owner downloaded Trip's CC-BY 4.0 "RGD-5 GRENADE" from Sketchfab to replace the procedural grenade. Recorded in [ADR-152](../../decisions.md#adr-152--accepted-licensed-rgd-5-grenade-prop-from-trips-model). The source sits on top of the uncommitted ADR-150 work, on `0030b46`.

**Owner choices (2026-12-03):**
- The 4K download (57.8 MB) was refused for the public repo, and the owner re-downloaded the 1K conversion: `rgd-5_grenade.glb`, 4,165,552 bytes, sha256 `44fba949…dc48`.
- ADR-150 stays uncommitted. This work builds on it and commits nothing.

**Import and placement:**
- The file's glTF asset block names Trip (https://sketchfab.com/Triptonic), CC-BY-4.0 and the source URL. It is pinned as `trip-rgd5` with the attribution line in `Tools/art-sources.json`.
- One static mesh (3,764 triangles) and one material. The metallic-roughness map is not flat: 46 % of texels have metal near 0 (paint) and 18 % near 1 (fuse, spoon, ring). `GlbArtImporter` v3 packs it per texel. Its red (occlusion) channel equals the green (roughness), so it is not used.
- The mesh's slices put the body axis at model (0.001, *, 0.046) and the body's 0.55-unit waist at y 0.52, with the fuse up and the spoon on +X. Scale 0.105 gives the RGD-5's 58 mm body and a 134 mm overall height.

**Defect found during the work (fixed):**
- The bound grenade first drew with the packaged "coated weapon metal". The palette cache is cleared a second time at the end of the bind, which dropped the licensed entry. Licensed props now keep their materials in their own map.
- The ADR-150 session reported it through `FirstPersonHandlingTests` (slot 3 expected the olive-enamel palette slot), and that test now expects the RGD-5.

**Results:**
- `Test-All.ps1`: 4 pure suites PASS (`test-all-20261203T092346049Z-08bb1d0b`; Simulation 814 including the 3 new `LicensedPropTests`).
- EditMode 154/154 PASS (`tests-editmode-20261203T092347051Z-255f4d65`), including the 4 new `LicensedPropTests` and `FirstPersonHandlingTests`.
- PlayMode 39/39 PASS (`tests-playmode-20261203T093030791Z-cb36e93c`).
- These three runs were on the uncommitted tree and were pruned by the runs on the delivered source; see [Delivery 0.3.32](#delivery-0332--2026-12-03).
- `test_generate_weapon_catalog.py` 44 tests, `test_set_weapon_view_pose.py`, generator `--check`, `Test-SourceProvenance.ps1` (after the PlayMode lane, which leaves a transient init scene while it runs), fixtures, contract lock and asmdef graph: all PASS.
- No client build, smoke or installer.

**Captures** (`Artifacts/visual-design/adr-152-rgd5`, editor pose stage after the G17):
- `grenade-view.png` and `grenade-under.png`: the RGD-5 in the same cradle as the M67 it replaces (`before-m67-view.png`), with the body in the palm and the fuse, spoon and ring above the fingers.
- The `right` and `grip` views are framed for rifles and show only the hand.

**Pending:**
- owner review in play: first person, bots' hands, the throw and the flight;
- a real-client recording;
- GPU time at Low (3,764 triangles at every distance);
- not in an installer.
- The HUD icon keeps the procedural outline.

## ADR-150 sights, licensed data and skins — 2026-12-03

The owner reviewed 0.3.31 in play. The hands and the licensed AK-47 and G17 at the hip were good. The defects were:
- sights missing or misaligned at ADS, with the M4A1 badly off;
- no hands on the grenade;
- no new textures on the Golden Eagle.

The owner asked for code that keeps the current hands, makes weapon textures easy to change, and makes new weapons easy to add. Recorded in [ADR-150](../../decisions.md#adr-150--accepted-aimed-sight-lines-licensed-weapons-as-data-and-weapon-skins). The source is on top of `0030b46` (Delivery 0.3.31 record).

**Owner choices (2026-12-03):**
- all three phases;
- the Golden Eagle's gold is ambientCG's CC0 Metal048A. The set name, URL and size were confirmed before the download: `https://ambientcg.com/get?file=Metal048A_1K-JPG.zip`, 2,595,307 bytes, matching the API. The Hitman files stay unused.

**Root causes and fixes:**
- **Grenade hands.** After a licensed pack, the IK trigger arm was never shown again. The IK path now owns both arms' visibility.
- **Sights.** The guessed bore and front sight missed the M4's post (the eye sat at the buffer tube) and took the G17's rear sight as its front. Each pack now authors its sight line from a vertex survey of the pack (`ShooterLicensedSightSurvey`, `Artifacts/visual-design/adr-150-sights/survey`, `survey-b`):
  - M4 aperture .0855 m at −.0635, post .087 at .345;
  - AK notch .0662 at .150, post .0655 at .495;
  - G17 notch .0754 at −.1186, post .0768 at .2005.
- **Mounted sights.** The collimator and scopes mount on the AK dust cover and the M4 flat-top. The M4's rear aperture folds while one is mounted.
- **M4 finish.** Metallic .15, smoothness .35 (no gloss map; near-black albedo).
- **Golden Eagle.** Slot 6 wears Metal048A, pinned as `ambientcg-weapon-metals` (colour, OpenGL normal, roughness, metalness). `WeaponArtPostprocessor` packs roughness and metalness into the Lit mask (read back in the test: metal ≈1, smoothness ≈.91).

**Data path:**
- The four licensed packs moved from C# into `visual.licensedView` (ak47, m4a1, g17, knife), with the same values. The generated rows were checked against the old table.
- Skins are `Content/WeaponSkins/gold-plate.skin.json` plus `visual.skin`.
- The generator writes `LicensedViewDefinitions.g.cs` and `WeaponSkins.g.cs`.
- The View Pose Editor and `set_weapon_view_pose.py --licensed` tune and save a pack.

**Tests:**
- EditMode 150/150 (`m0-foundation/0030b46…/tests-editmode-20261203T075810486Z-72645722`). New cases:
  - sights on the view axis at the authored eye relief;
  - a mounted collimator on the rail;
  - slot textures and clips from the definition;
  - the rail against the generator;
  - IK hands on the grenade and Golden Eagle after a licensed gun;
  - `WeaponSkinTests`.
- PlayMode 39/39 (`tests-playmode-20261203T080547819Z-62dd5bb3`).
- Pure `Test-All.ps1` PASS (`test-all-20261203T075808994Z-65821c6e`), with the new `LicensedViewDefinitionTests` and `WeaponSkinTests`.
- `test_generate_weapon_catalog.py` 39 tests, `test_set_weapon_view_pose.py`, generator `--check`, `Test-SourceProvenance.ps1`, fixtures, contract lock and asmdef graph: all PASS.
- IL2CPP client build PASS (`build-client-20261203T081119482Z-c4b25a29`); map-load smoke PASS (`smoke-client-20261203T081440882Z-00bb6f20`).

**Captures** (`Artifacts/visual-design/adr-150-sights/final`, editor pose stage, `sheet.png`):
- AK and M4 irons and collimator at ADS, and scope2 at the hip, with the sights on the view axis.
- The G17 notch and post line up.
- The grenade, shown after the G17, holds in a visible hand.
- The Golden Eagle draws in the Metal048A gold. In the flat diagnostic light it reads as a pale, even gold.

**Owner follow-ups (2026-12-03), after the first recordings:**
- **Aim sway.** The ADS correction now follows the aimed clip's pose. It is sampled 64 times over the loop and recomputed every frame at ADS. The test reads the rear and front sights within 0.5 mm of the axis at five points across the sway; before this they sat 1–4 mm off.
- **M4 spare magazine.** `Mag2` (the one the reload brings in) draws only while a reload clip plays (`licensedView.bones.spareMagazine: "Mag2_j"`). The test sees it hidden at rest and drawn during the reload.
- **Rectangle when firing.** This was ADR-056's screen overlay, not the flash: two hard-edged white rectangles at 28% opacity for 0.09 s over the middle of the screen on every local shot. It is removed. The world flash, fire ball, smoke and light carry the shot.
- **AK hand over the front post.** At ADS the AK clip's support-hand middle knuckle sat 2.2° above the sight line. `framing.supportOffsetAtAds: [0, -0.03, 0]` (view frame) drops the drawn support arm 3 cm at full ADS, leaving it 2.1° below. A new test checks every licensed gun's drawn hands against the sight line near the post (M4 −2.9°, G17 −9.8°). Editor captures: `Artifacts/visual-design/adr-150-sights/ak-hand` (`before-after.png`, `centre-before-after.png`).

**Real-client recordings** (`Tools/Record-ViewModel.ps1` on the IL2CPP client; the loadout was checked in `player.log`, and the owner's armory, career and settings files were restored with matching checksums):
- `client-ak-eagle`: AK-47 on irons, Golden Eagle sidearm. The Golden Eagle draws gold with its sights centred. Firing still showed the rectangle at that point.
- `client-m4-g17`: M4A1 with the collimator, G17 sidearm. The collimator dot and the G17 sights are centred, and the grenade sits in a drawn hand.
- `client-ak-eagle-2`, after all four follow-ups: firing shows only the flash and smoke (`fire-sheet.png`), and at ADS the AK's notch and post are clear of the glove (`ads-grenade.png`).
  - The grenade step stayed on the knife (the HUD reads KNIFE), as it did in `client-ak-eagle`.
  - The scripted walk ended against a wall, where the wall lowering takes the knife off-screen. Neither is a verdict on the grenade.

**Tests after the follow-ups:**
- EditMode 149/150 (`tests-editmode-20261203T090308264Z-a6e665c9`). The one failure is `FirstPersonHandlingTests.EveryLoadoutSlotKeepsSemanticMaterialsAndHidesAbsentMovingParts`: slot 3 now draws "Licensed prop grenade (ADR-152)", one material, from another session's unfinished ADR-152 work in the same checkout. It is not caused by ADR-150. Before ADR-152 landed, EditMode was 150/150 (`tests-editmode-20261203T084543803Z-28b62adc`, with the sway, spare magazine and overlay fixes).
- PlayMode 39/39 (`tests-playmode-20261203T090921101Z-01aaf554`).
- IL2CPP client build PASS (`build-client-20261203T091152015Z-6eeb6e76`); smoke PASS (`smoke-client-20261203T091833004Z-5136dfbc`). The build also carries the ADR-152 work as it stood at 09:11Z.
- Pure `Test-All.ps1`: Contracts, Simulation and Game PASS. Generation failed once on `SoldierMotionTests.ReusedPoseEvaluationDoesNotAllocateAfterWarmup` (7,752 bytes allocated while the Unity lane compiled alongside). It passed 3 of 3 alone; it is in code this work does not touch.
- **Combined ADR-150 and ADR-152 tree** (after the grenade session fixed its palette and the slot test):
  - EditMode 154/154 (`tests-editmode-20261203T092347051Z-255f4d65`);
  - PlayMode 39/39 (`tests-playmode-20261203T093030791Z-cb36e93c`);
  - pure `Test-All.ps1` PASS, all four suites (`test-all-20261203T092346049Z-08bb1d0b`).
- `test_generate_weapon_catalog.py` (45 tests, including ADR-152's), `test_set_weapon_view_pose.py` and the generator `--check`: PASS.

**Pending / NotClaimed:**
- owner review in play: sights on every gun, the AK hand drop, grenade hands, and the Golden Eagle gold (its tint is a one-line skin value);
- GPU time at Low;
- not in an installer.

## ADR-151 0.3.31 play-log fixes — 2026-12-03

The owner played three 10v10 matches on the installed 0.3.31 client (binary `4d4ab9f`; Oil Depot, Old Town, Harbour; High, 1920×1080, reference laptop) and asked for the glitches in `Player.log` to be fixed. Recorded in [ADR-151](../../decisions.md#adr-151--accepted-0331-play-log-fixes-music-decoded-at-load-shader-warm-up-gpu-attribution-and-stuck-sites); the source is on top of `0030b46`.

**What the log showed** (no error or exception in 4,085 lines):
- `SHOOTER_HITCH elapsed=0.719` right after `SHOOTER_MUSIC_PLAY cue=MatchCalm … length=345.3` (first match only), and `0.187` right after `cue=MatchTension … length=88.6`: 2.1 ms per second of music either way. The 0.3.30 log (`Player-prev.log`) has the same 0.713 s freeze.
- Harbour, 16 s in, as the first fight started: hitches of 0.14 s and 0.20 s and a 200 ms GPU frame.
- Old Town, about 75–95 s in: 45 hitches, frames 80–260 ms, GPU p95 143.6 ms (main thread p95 49 ms).
- Harbour: GPU-bound for most of the match, 21–27 fps, GPU p95 about 55 ms (Oil Depot and Old Town 30–44 fps, GPU p95 about 30–35 ms).
- Stuck events 53 / 57 / 19, failed paths 7 / 5 / 16 (Oil Depot was 79 and 18 on 0.3.30).
- Load: 74 presentation-bind steps in about 1 s; the first step overran by 131–157 ms (loading screen only).

**Checks on this source (dev machine = reference laptop; diagnostic, not acceptance):**
- Pure `Test-All.ps1` PASS (`test-all-20261203T082727855Z-bc231612`), and the extended `BotMovementTests.Repeated_stuck_failures_request_spawn_relocation` PASS.
- `test_smoke.ps1` 37/37 PASS, with the new missing and empty warm-up cases.
- Fixtures, asmdef graph and contract lock PASS.
- Unity EditMode 145/145 (`tests-editmode-20261203T081551715Z-e9c95626`) and PlayMode 39/39 (`tests-playmode-20261203T082425352Z-593e75b5`; the worktree needs the `map-packages` and `map-packages-native` caches, or 11 navigation and locomotion cases are inconclusive).
- `Test-SourceProvenance.ps1` PASS (1538 asset entries).
- IL2CPP client build PASS (`build-client-20261203T080430053Z-b0fd2e10`). Map-load smoke PASS with the native 0.3.31 cache (`smoke-client-20261203T081147774Z-06ed059d`): each map logs one `shader-warmup` phase, Old Town 4 materials in 160.1 ms, Harbour 5 (the water) in 68.9 ms, Oil Depot 4 in 113.2 ms, with no error or exception.
- Merged into `main` with ADR-150 and ADR-152: pure `Test-All.ps1` PASS (`test-all-20261203T093914863Z-8436375f`), docs, fixtures, contract lock and asmdef graph PASS. The worktree runs above are kept locally in `Artifacts/visual-design/adr-151-evidence` (the client build without its player files).

**Pending:**
- a real-client play log at High on the reference laptop showing no freeze at match start, the `music-prepare` and `shader-warmup` phases, and the new summary fields;
- the GPU fix the new fields attribute, and map or navigation fixes at the logged stuck sites;
- not in an installer.

## Delivery 0.3.31 — 2026-12-02

`Tools/Deliver.ps1 -ForceContent -ReleaseVersion 0.3.31` on clean `4d4ab9f` PASS (`m11-playable-release/4d4ab9f…/deliver-20261202T220531858Z-bc7c01b4`). It carries ADR-131 to ADR-149 on top of 0.3.30.

**Steps:**
- Native content and IL2CPP Client: `m8-runtime-composition/4d4ab9f…/compile-gamecontent-20261202T220532104Z-c85e6c78`, `m0-foundation/4d4ab9f…/build-client-20261202T220607626Z-48646b1f`.
- Smoke PASS (`smoke-client-20261202T220930691Z-567c6af3`).
- Package PASS (`package-20261202T221016377Z-f9dddaff`). Its `LICENSES.txt` lists every pinned pack, including the five CC-BY first-person packs.
- Installer `Shooter-Setup-0.3.31.exe`: 166,227,439 bytes, SHA-256 `646103ec4b2e356612c8f58e21094e2196ab162e7c5b764028410e4221219bbd`, workspace clean (`installer-20261202T221024972Z-9771966a`). It is copied with its report to `Artifacts/deliveries/`. The installer grew from 98 MB to 166 MB with the licensed surfaces, skies and first-person packs.

**Published:** GitHub pre-release `v0.3.31` (tag on `4d4ab9f`) with the installer and its `.sha256`; the site and README point at it, and their art descriptions now name the CC0 surfaces and skies and the CC-BY first-person packs.

**Owner decision:** DuqueCD7's AK and pistol packs credit unnamed "free elements" from Sketchfab, and neither Sketchfab page names them. The owner chose to publish with DuqueCD7 credited and the unresolved upstream credit listed under the release's known issues.

**Tests on the delivered source:**
- Unity EditMode 145/145 (`tests-editmode-20261202T214358679Z-40304118`), PlayMode 39/39 (`tests-playmode-20261202T214910042Z-864cd806`), on the same runtime source as `4d4ab9f`.
- Pure `Test-All.ps1` PASS (`test-all-20261202T220005283Z-be56a784`); fixtures, docs, contract lock and asmdef graph PASS.

**Pending / NotClaimed:**
- an install and upgrade over 0.3.30;
- a playtest of the first-person rework and the visual uplift;
- the upstream credit of the DuqueCD7 gun meshes;
- the TDM-5v5 Low benchmark;
- REL01–REL06.

## ADR-149 licensed knife — 2026-12-02

The owner offered `knife-animated.zip` after JUST's knife pack was rejected. Recorded in [ADR-149](../../decisions.md#adr-149--accepted-licensed-first-person-knife-from-djmaesens-animated-knife); the source is on top of `af4cb99` (ADR-148).

**Intake.** DJMaesen's CC-BY 4.0 "knife Animated" was matched to its Sketchfab page through the API and the FBX creation date (2020-01-18, Cinema 4D R19). It carries no rip markers or brand marks. The FBX (renamed) and the knife's four maps are pinned; the pack's arm textures and AO maps are not imported.

**Review sets** (`Artifacts/visual-design/adr-149-knife/`):
- `clips/`: the whole take every 0.25 s, with the bone list and a per-frame trace (`clips.txt`) from which the take is split.
- `sweep-a`: the native rig through JUST's arms. The root at shoulder depth put the sleeves and right upper arm across the lower right.
- `sweep-b`: framing.
- `final/`: the chosen framing (hold, FOV 100, side, two swings at 0.2 and 0.35 s), with the AK and G17 unchanged.
- `knife-review.png`.

**Checks on this source (dev machine; diagnostic, not reference hardware):**
- EditMode 145/145 (`tests-editmode-20261202T212433675Z-e7f2cc6d`), with the new knife case in `LicensedViewModelTests`.
- PlayMode 39/39 (`tests-playmode-20261202T212943037Z-8e65524c`).
- `Test-SourceProvenance.ps1` PASS (1536 asset entries).
- IL2CPP client build PASS (`build-client-20261202T213209535Z-9c193ed9`); map-load smoke PASS (`smoke-client-20261202T213340858Z-560b8165`).

**Real-client recordings** (owner approved; `Tools/Record-ViewModel.ps1` with the native map cache, the armory sidearm switched to the G17 and restored afterwards; the timeline gains `knife-cuts` and `knife-ads` steps):
- **`client-g17-knife`:**
  - G17 hip, ADS, walk, fire and empty reload as in the editor;
  - the pistol reload did not trigger, because the magazine was full;
  - the player was killed at the start of the knife cuts.
- **`client-g17-knife-2`:**
  - the knife hold, swings and aim-hold play as reviewed;
  - the player died during the pistol idle and ADS, which the first run covers.
- **Both runs:** the G17's own run clip carried the pistol below the frame while sprinting. The G17 now keeps the procedural sprint carry (ADR-148 note). Verified by EditMode 145/145 (`tests-editmode-20261202T214358679Z-40304118`), PlayMode 39/39 (`tests-playmode-20261202T214910042Z-864cd806`), the build (`build-client-20261202T215134626Z-bbc4ce50`), the map-load smoke (`smoke-client-20261202T215238520Z-40766b52`) and `Test-SourceProvenance.ps1`; the fix is **not yet recorded**.

**Pending:**
- a recording of the G17 sprint fix;
- owner review in play;
- GPU time at Low;
- not in an installer.

## ADR-148 licensed G17 — 2026-12-02

The owner judged the first-person pistols and knife "terrible" and downloaded two more packs. Recorded in [ADR-148](../../decisions.md#adr-148--accepted-licensed-first-person-g17-from-duquecd7s-pistol-pack); the source is on top of `a592a93` (ADR-147 player fixes).

**Intake.**
- DuqueCD7's CC-BY pistol pack: the rig, 11 clips and 2K pistol maps are pinned unchanged. The gun mesh's upstream credit is unresolved, as with the AK pack.
- JUST's knife pack is rejected: its arm is a ripped Devil May Cry 5 asset.
- The owner's "Hitman Golden Desert Eagle" is refused: its page states it is from Hitman: Blood Money and Contracts.
- The owner kept JUST's glove and sleeve (ADR-144) and accepted the provenance risk after the knife finding.

**Review sets** (`Artifacts/visual-design/adr-148-pistol/`):
- `clips/`: the clips from the pack's camera-bone views.
- `sweep-a`–`sweep-e`: framing through `CB-Head`.
- `sweep-f`: probe of the arm and gun bones. The upper arms sat 1 m ahead of the eye and the hammer ahead of the trigger: `CB-Head` is a control a metre in front of the gun, not an eye, so the character faced the lens.
- `sweep-g`–`sweep-k`: the head joint as the eye, framing, and the reload action offset.
- `final/`: the chosen framing, with the AK and M4 unchanged.
- `scan/`: the bones the reload moves.
- `g17-review.png`.

**Checks on this source (dev machine; diagnostic, not reference hardware):**
- EditMode 144/144 (`tests-editmode-20261202T210813238Z-5d1490c4`), with `LicensedViewModelTests` for the AK, M4 and G17. The G17 case first failed because the test's reload named slot 0 while the G17 sits in slot 1; it now names the held slot.
- PlayMode 39/39 (`tests-playmode-20261202T210419097Z-fce894d2`; the later change touched only the test).
- `Test-SourceProvenance.ps1` PASS.
- IL2CPP client build PASS (`build-client-20261202T211313397Z-c253641a`); map-load smoke PASS (`smoke-client-20261202T211420561Z-a0c6d1ca`).

**Pending:**
- the pistol mesh's upstream credit, before any release;
- a real-client recording;
- owner review in play;
- GPU time at Low;
- not in an installer.

**Next:** DJMaesen's CC-BY "knife Animated" for the knife ([ADR-149](#adr-149-licensed-knife--2026-12-02)).

## ADR-147 licensed M4A1 — 2026-12-02

The owner asked for the M4 pack after the elbow fix. Recorded in [ADR-147](../../decisions.md#adr-147--accepted-licensed-first-person-m4a1-and-per-pack-view-models); the source is on top of `6494e47` (ADR-146).

**Intake.** BarcodeGames' CC-BY M4 pack has clean provenance (no third-party credits). It was confirmed through the Sketchfab API. `M4.fbx` and the M4 and 5.56 cartridge colour and normal maps are pinned unchanged.

**Review sets** (`Artifacts/visual-design/adr-147-m4-pilot/`):
- `clips/`: the six takes from the pack's eye.
- `m1`–`m8`: framing iterations:
  - the pack's idle is a shouldered aim, so a hip offset carries it low right;
  - at ADS the trigger sleeve reached the lens (hidden once aiming passes 60 %), and the dolly now stays on at ADS;
  - the M4's rigid gun parts were missed by the muzzle measurement (fixed: muzzle 0.75 m ahead, sights centred).
- `after/`: `CaptureHandling`.
- `before-after.png`.

**Checks on this source (dev machine; diagnostic, not reference hardware):**
- EditMode 143/143 (`tests-editmode-20261202T191605649Z-fa7b75d6`), with `LicensedViewModelTests` for the AK and the M4.
- PlayMode 39/39 (`tests-playmode-20261202T192057670Z-8d648316`).
- `Test-SourceProvenance.ps1` PASS.
- IL2CPP client build PASS (`build-client-20261202T192354408Z-01df52f3`); map-load smoke PASS (`smoke-client-20261202T192650946Z-88216c24`).

**Real-client recordings** (owner approved; `Tools/Record-ViewModel.ps1` with the native map cache):
- **`client-ak47`:** ADS was off the sight line. `SampleAnimation` does not pose the clips in a player; measurements now go through the Playables graph.
- **`client-ak47-2` and `client-m4a1`:** both rifles aim on the crosshair; the M4's muzzle flash sits at its muzzle. Both lost the gun during reload at the wall the bot run sprints into.
- **`client-ak47-3`:** the reload shows at the wall. Idle and sprint at the wall still hid the gun, so licensed packs now keep half the wall lowering. Verified by EditMode 143/143 (`tests-editmode-20261202T202342344Z-e34c8a05`), the build (`build-client-20261202T202840519Z-c238f82d`) and the map-load smoke (`smoke-client-20261202T202944789Z-d8385d41`), but **not yet recorded**.

During the M4 recording the armory primary was switched to the M4A1 and then restored.

**Pending:**
- a recording of the half wall lowering;
- owner review in play;
- GPU time at Low;
- the AK pack's gun-mesh credit;
- sight choices are ignored by the licensed guns (they show their iron sights, while the ADS FOV follows the chosen sight);
- not in an installer.

## ADR-146 bent support elbows — 2026-12-02

The owner noted that the support elbow looked too long and unnatural. Recorded in [ADR-146](../../decisions.md#adr-146--accepted-bent-first-person-support-elbows-an-authored-elbow-limit-and-low-forward-support-shoulders); the source is on top of `020f11f` (ADR-145).

**Diagnosis.** A new elbow-angle metric showed every long gun's support elbow at 152°, whatever the shoulder: the out-of-reach shoulder pull always stopped at 97 % of full reach.

**Fix.** An authored elbow limit (122° on long guns), with the support shoulder moved low and forward below the view. The sweeps are under `Artifacts/visual-design/adr-146-elbows/`:
- `e1`: the 152° finding;
- `e2`: limits alone pull the upper-arm stump into view;
- `e3`, `e4`: shoulders below the view;
- `after/`: `CaptureHandling`;
- `before-after.png`.

**Measured** (`FirstPersonHandVisibilityTests`): support elbow 122° on the AK-47 (IK fallback), M4A1, Mk14 and M870. Visible support hand 1.5–2.2 %, trigger hand 6.1–6.6 % (unchanged within noise).

**Checks on this source (dev machine; diagnostic, not reference hardware):**
- EditMode 142/142 (`tests-editmode-20261202T184231121Z-52b3b96d`);
- PlayMode 39/39 (`tests-playmode-20261202T184720766Z-d705fda4`);
- pure view tests 157/157; weapon catalog `--check` PASS;
- IL2CPP client build PASS (`build-client-20261202T185018258Z-82354e26`);
- map-load smoke PASS (`smoke-client-20261202T185200910Z-bc306b94`).

**Pending:** owner review in play; real-client recording; not in an installer.

## ADR-145 licensed AK pilot — 2026-12-02

The owner asked for the AK pilot and supplied three CC-BY animated first-person packs, choosing DuqueCD7's "FPS Character Animation Pack Ak-47" (11 clips, Rigify rig). Recorded in [ADR-145](../../decisions.md#adr-145--accepted-licensed-first-person-ak-pilot-an-animated-weapon-pack-drives-the-view-model); the source is on top of `c8f316d` (ADR-144).

**Intake** (`.local/art-intake/`, ignored).
- **Packs reviewed:** all three were read as data:
  - AKM reload (Vlasov Daniil): one clip, no credits;
  - M4 FPS pack (BarcodeGames): six clips, clean provenance;
  - DuqueCD7 AK-47: Rigify, not Epic's mannequin.

  Sources and licenses were confirmed through the Sketchfab API (all CC-BY 4.0).
- **Pinned:** the rig FBX, the 11 clip FBX files and the two 4K gun texture sets, unchanged from the pack's inner `AK_firsp.zip`.
- **Open:** the upstream credit of the pack's gun mesh (the author names "free elements" of the platform). It must be traced before release.

**Review sets** (`Artifacts/visual-design/adr-145-ak-pilot/`):
- `clips/` and `clips-sheet.png`: every clip from the pack's own eye at FOV 80.
- `handling1`, `p1`–`p4`: framing iterations. They cover the pack's low hip idle, the sleeve beside the eye, near-plane cuts when brought closer, the sights below the pack camera (now the measured ADS correction) and the 62° view-model framing FOV.
- `after/`: `CaptureHandling`.
- `before-after.png`: ADR-144 against ADR-145 for the AK.

**Checks on this source (dev machine; diagnostic, not reference hardware):**
- Unity EditMode 142/142 (`tests-editmode-20261202T182102671Z-956038c3`), including `LicensedViewModelTests`. The IK-path tests run with the pilot off.
- PlayMode 39/39 (`tests-playmode-20261202T182625738Z-fc7b8021`).
- `Test-SourceProvenance.ps1` PASS with the new pack pinned.
- IL2CPP client build PASS, with only pinned art in the player (`build-client-20261202T182925041Z-ad4e432c`).
- Map-load smoke PASS (`smoke-client-20261202T183237883Z-ac47069a`).

**Pending / NotClaimed:**
- the gun mesh's upstream credit;
- a real-client recording (fire, reload, equip, sprint and walk in play);
- owner review in play;
- GPU time on the reference laptop at Low;
- the support thumb standing up (the pack's pose);
- the M4 pack, the other guns and IK elbow retuning;
- not in an installer.

## ADR-144 licensed first-person arms — 2026-12-02

The owner chose JUST's CC-BY "Hand With Gloves" (tactical sleeve and hard-knuckle glove) over BAMEN's bare-forearm arms, imported through our own GLB importer because no Blender or glTF package is available. Recorded in [ADR-144](../../decisions.md#adr-144--accepted-licensed-first-person-arms-glove-and-sleeve-through-a-code-owned-glb-importer); the source is on top of `5c17b43` (ADR-143).

**Intake.**
- The owner downloaded the pack (Sketchfab's converted 2K GLB: `hand_with_gloves.glb`, 8.6 MB, sha256 `77042c51…`).
- It was read as data only: the asset block records the author, CC-BY-4.0 and the source; there are 61 joints, the glove and sleeve meshes, and preview camera and crosshair nodes.
- The textures carry no logos; the label patch is blank.
- BAMEN's FBX was inspected too (bare forearms, fingerless glove) and not used. Both intakes are kept in the ignored `.local/art-intake/`.

**Review sets** (`Artifacts/visual-design/adr-144-arms/`):
- `s1`–`s5`, iterations:
  - the open sleeve cut at the lower-left;
  - the support thumb standing up (now `supportThumbOpenDegrees` 0 on long guns);
  - the glove's padded palm sinking into the handguard (now a palm-depth offset);
  - the open shoulder end (the shoulder now rides with the upper arm).
- `s4-final`: every loadout gun.
- `after/`: `CaptureHandling`, 125 frames.
- `before-after.png`: ADR-143 against ADR-144.

**Measured visible hand area** (`FirstPersonHandVisibilityTests`, 640 × 360):

| Weapon | Support, ADR-143 | Support, ADR-144 | Trigger, ADR-143 | Trigger, ADR-144 |
|---|---|---|---|---|
| AK-47 | 0.60 % | 2.25 % | 2.56 % | 6.56 % |
| M4A1 | 0.49 % | 1.76 % | 2.61 % | 6.62 % |
| Mk14 | 0.43 % | 1.51 % | 2.66 % | 6.12 % |
| M870 | 0.51 % | 1.64 % | 2.82 % | 6.59 % |
| G17 | 0.53 % | 1.07 % | 0.73 % | 2.02 % |
| Golden Eagle | 0.51 % | 1.14 % | 0.75 % | 2.38 % |

The floors are raised to 1.2 % (long-gun support), 0.8 % (sidearm support) and 1.5 % (trigger).

**Checks on this source (dev machine; diagnostic, not reference hardware):**
- Unity EditMode 141/141 with the raised floors (`tests-editmode-20261202T175508805Z-7588295d`), including `GlbArtImporterTests` (3).
- PlayMode 39/39 (`tests-playmode-20261202T174739970Z-bf613220`).
- Settings provenance regenerated through `ShooterBuild.InitializeFoundation` (the player art guard changed). `Test-SourceProvenance.ps1` PASS; `test_source_provenance.ps1` 44 cases PASS.
- Pure view tests 157/157; weapon catalog `--check` and both catalog tool tests PASS.
- IL2CPP client build PASS (`build-client-20261202T175035627Z-dfaf4dea`); map-load smoke PASS (`smoke-client-20261202T175422347Z-7c189d32`).
- The editor's `QualitySettings` churn was not kept.

**Pending / NotClaimed:**
- the owner's note that the support elbow looks too long and unnatural (next change);
- GPU time on the reference laptop at Low;
- a real-client recording;
- owner review in play;
- a delivery and installer.

## ADR-143 authored first-person poses — 2026-12-02

The owner rejected the ADR-142 placement options A, B and C against a AAA reference frame and chose a full rework: authored poses and motion first, then licensed first-person arms, then licensed first-person guns (AK pilot), with CC-BY art allowed. This is the first phase, recorded in [ADR-143](../../decisions.md#adr-143--accepted-authored-first-person-view-poses-a-pose-editor-and-the-first-motion-layers). The source is on top of `2fe7ce3` (ADR-142).

**Pose sweeps** (`ShooterViewPoseSweep.Capture`, the editor's first-person stage). All are kept under `Artifacts/visual-design/adr-143-sweeps/`:
- `s1`–`s3`: sign conventions, cant, yaw and distance, and support wraps. The `base`/`native` frames in `s1` and `dbg` show shoulders at the eye: an uncommitted zero-initialised default (`new FirstPersonViewPose()` on a struct), fixed before anything landed.
- `s4`: per-family candidates and pistol shoulders.
- `s5-authored`: every authored definition rendered natively.
- `s6`–`s8`: the AK-102 overhand palm floated because its handguard measures 56 mm in radius at the grip point (AK-47: 32 mm). It authors 30 mm.

**Final review set:** `Artifacts/visual-design/adr-143-fp-poses/`:
- `after/`: `CaptureHandling`, 125 frames;
- `before/`: the ADR-142 frames;
- `before-after.png`.

The change on screen is real but modest: the overhand glove on the handguard, a 12° cant and a longer support forearm. The remaining gap to the reference is mostly art (phases 2 and 3).

**Measured visible hand area** (`FirstPersonHandVisibilityTests`, 640 × 360):

| Weapon | Support, ADR-142 | Support, ADR-143 | Back facing the eye (cos) | Trigger, ADR-143 |
|---|---|---|---|---|
| AK-47 | 0.34 % | 0.60 % | 0.17 | 2.56 % |
| M4A1 | 0.31 % | 0.49 % | 0.14 | 2.61 % |
| Mk14 | 0.28 % | 0.43 % | 0.17 | 2.66 % |
| M870 | 0.36 % | 0.51 % | 0.19 | 2.82 % |
| G17 | 0.50 % | 0.53 % | — | 0.73 % |
| Golden Eagle | 0.47 % | 0.51 % | — | 0.75 % |

The long-gun support floor is raised from 0.26 % to 0.38 %, and a back-facing floor of 0.1 is added.

**Bolt and pump fix:** the product path (`ProceduralViewModel.ConsumeEvents`) never advanced the bolt cycle. The new test fails without the fix and passes with it.

**Checks on this source (dev machine; diagnostic, not reference hardware):**
- `Test-All.ps1 -Offline`: the four pure suites PASS (`test-all-20261202T163547246Z-dc3a9604`).
- Unity EditMode 138/138 with the raised floors (`tests-editmode-20261202T164758470Z-a34cfb82`; the earlier run that measured the table was pruned).
- PlayMode 39/39 (`tests-playmode-20261202T164228306Z-bb3b2416`).
- `Test-SourceProvenance.ps1` PASS; fixtures, contract lock and asmdef graph PASS.
- Weapon catalog `--check`, `test_generate_weapon_catalog.py` and `test_set_weapon_view_pose.py` PASS.
- IL2CPP client build PASS (`build-client-20261202T164449737Z-624f43f5`).
- Map-load smoke PASS (`smoke-client-20261202T164709557Z-f33e2a41`).

**Pending / NotClaimed:**
- a real-client recording (`Tools/Record-ViewModel.ps1`, which takes over the desktop for about 1.5 minutes) for the strafe lean, wall lowering, ADS ease and bolt cycle in play;
- owner review in play;
- a delivery and installer;
- phase 2 (licensed first-person arms; each download is confirmed with the owner first) and phase 3 (licensed AK pilot).

## ADR-142 first-person arms — 2026-12-02

Owner screenshot (AK, hip): oversized faceted support sleeve, no support hand, the gun hand barely visible. Owner approved all six planned steps. Recorded in [ADR-142](../../decisions.md#adr-142--accepted-first-person-arms-visible-support-grip-bent-arms-slimmer-sleeves-and-a-view-model-projection); source is on top of `7b4e87f` (ADR-141).

**Diagnosis:** the ADR-129 real-client recording (`Artifacts/visual-design/adr-129-fp-hands/rifle5/sheet.png`) shows the same pose. The editor capture's metrics put the AK support wrist at camera-local (0.03, −0.10, 0.55) against a shoulder at (−0.27, −0.32, −0.16): 80 cm apart, beyond reach, so the arm ran straight along the view.

**Iterations** (editor `ShooterFeatureBuild.CaptureHandling`; every set kept under `Artifacts/visual-design/adr-142-fp-hands/`, outside the pruned run folders):
- `iter1`: side grip, 53° roll. The wrist rose above the handguard and the forearm draped over the gun; trimming the upper arm left an open cuff on screen. Rejected.
- `iter2`: palm-up grip rolled 25°, lower shoulder, original upper-arm cut. The forearm is angled; the hand is still mostly hidden.
- `iter3`: rolled 38°, thinned and smoothed sleeves, toned materials. The glove shows on the handguard's lower-left.
- `iter4`: the first projection kept the world-FOV framing at the pivot, so FOV 100 shrank the view model (`ak47-ready-fov100`). Fixed: the reference-80° framing at the pivot.
- `iter5`: geometry behind the eye was pulled in front of the lens (a slab in `rifle-sprint`); a near-clip branch was added.
- `after`: placement options B and C showed a flared stock butt from that branch's wrong near-clip interpolation. Replaced by the linear depth ndc = (near + dz) ÷ (depth + dz). This set is the final review set: `before-after.png`, `placement-options.png`, 134 frames.

**Measured visible hand area** (`FirstPersonHandVisibilityTests`, 640 × 360, through the real render path):

| Weapon | Support, ADR-129 | Support, ADR-142 | Trigger, ADR-129 | Trigger, ADR-142 |
|---|---|---|---|---|
| AK-47 | 0.20 % | 0.34 % | 2.85 % | 2.66 % |
| M4A1 | 0.19 % | 0.31 % | 3.27 % | 2.72 % |
| Mk14 | 0.15 % | 0.28 % | 3.15 % | 2.51 % |
| M870 | 0.25 % | 0.36 % | 2.56 % | 2.87 % |
| G17 | 0.58 % | 0.50 % | 1.01 % | 0.70 % |
| Golden Eagle | 0.60 % | 0.47 % | 1.12 % | 0.72 % |

The ADR-129 column was measured by temporarily restoring the ADR-129 values in the same source, then restored. A 45° roll measured 0.27–0.35 % and was not kept.

**Checks on this source (dev machine; diagnostic, not reference hardware):**
- Unity EditMode 138/138 (`tests-editmode-20261202T155342283Z-7526ada4`), including `FirstPersonHandVisibilityTests` (2 tests).
- PlayMode 39/39 (`tests-playmode-20261202T154400934Z-6bc861a9`).
- `Test-SourceProvenance.ps1` PASS after allowing `.hlsl`; `test_source_provenance.ps1` 44 cases PASS.
- IL2CPP client build PASS (`build-client-20261202T154639042Z-6407eb14`).
- Map-load smoke PASS (`smoke-client-20261202T155024956Z-dd8c3210`).
- The editor's `m_CurrentQuality` churn from the capture tool was not kept.

**Pending / NotClaimed:**
- the owner's choice of long-gun placement (A current, B, C);
- a real-client recording (`Tools/Record-ViewModel.ps1`, which takes over the desktop for about 1.5 minutes) to check the muzzle flash and blade trail on the moved view model, FOV settings and walls;
- owner review in play;
- a delivery and installer.

## ADR-141 Harbour water — 2026-12-02

Owner request: the water half of the ADR-136 backlog item. Recorded in [ADR-141](../../decisions.md#adr-141--accepted-harbour-water-its-own-material-slot-a-code-only-water-shader-and-a-visible-slab); source is on top of `8698587` (ADR-140).

**Found while capturing:** the first `west` views, with the new shader, looked unchanged. A generator query placed the slab at X −103…−33 m, Y −0.10…0.00 m. The 200 m presentation yard pad (top +0.03 m) covered all of it except a 3 m strip at its edge. The slab was raised to top +0.08 m.

**Content:**
- `Compile-GameContent -Native -Force -AndBuildClient` PASS (final: `m8-runtime-composition/8698587…`; client `build-client-20261202T145837737Z-cff0c4f7`).
- The non-navigation byte-identity guard PASS for 12 packages; `nativeUnityNavBake` PASS.
- A first run stopped at the package validation tests, which bounded material slots at 7 and at Foundation. Both tests now include the water slot.

**Checks on this source (dev machine; diagnostic, not reference hardware):**
- `Test-All.ps1` PASS (Contracts, Generation, Simulation, Game), including `HarbourWaterTests`.
- Unity EditMode 136/136 (`tests-editmode-20261202T150620224Z-44230e92`); PlayMode 39/39 (`tests-playmode-20261202T151047474Z-761a93f7`). An earlier EditMode run failed on a material lookup of `_BaseColor`, so the shader's facing colour is now `_BaseColor`.
- `Test-SourceProvenance.ps1` PASS.
- `Capture-Maps.ps1` PASS, 36 captures with the new `west` view. Review set: `Artifacts/visual-design/adr-141-harbour-water/before/` (the water changes stashed; the sea is the grey yard pad) and `Artifacts/visual-design/adr-141-harbour-water/after/` (`high-depot-yard-west.png`, `low-depot-yard-west.png`).
- Map-load smoke PASS (`smoke-client-20261202T150254731Z-0b67bd25`), all three maps with the prebuilt NavMesh. Two earlier smoke attempts on the first rebuild failed outside the change: the player window lost focus (`Benchmark window lost focus`, then a paused match at tick 0). No error was logged, and the next run passed.

**Pending / NotClaimed:**
- an owner visual review of the water at Low and High;
- a delivery and installer of this source.

## ADR-140 anti-tiling — 2026-12-02

Owner request: next ADR-136 backlog item (ground tiling). Recorded in [ADR-140](../../decisions.md#adr-140--accepted-anti-tiling-for-upward-facing-map-surfaces); source is on top of `6776e4e` (ADR-139). The Harbour water half of the item needs a content change and is not part of this.

**Checks on this source (dev machine; diagnostic, not reference hardware):**
- Unity EditMode 136/136 (`tests-editmode-20261202T135447626Z-2cc8577b`), including the MapSurface compile check and the anti-tiling switch on map install. PlayMode 39/39 (`tests-playmode-20261202T135918037Z-14e528fd`).
- `Test-SourceProvenance.ps1` PASS.
- `Capture-Maps.ps1` PASS, 30 captures with the new `ground` view. Review set: `Artifacts/visual-design/adr-140-anti-tiling/before/` (same source with the shader change stashed) and `Artifacts/visual-design/adr-140-anti-tiling/after/`. The 2× crops of the Old Town yard are `Artifacts/visual-design/adr-140-anti-tiling/crop-before.png` and `crop-after.png`: the regular stripes of the repeated sand tile toward the horizon break up; near ground and walls look the same.
- IL2CPP client build PASS (`build-client-20261202T140152871Z-8d42d965`); no tracked file changed.
- Map-load smoke PASS (`smoke-client-20261202T140343124Z-fad8f171`).

**Pending / NotClaimed:**
- an owner visual review of the ground at Low and High;
- the reference-laptop cost of the two extra ground fetches;
- a delivery and installer of this source.

## ADR-139 licensed surfaces on Low — 2026-12-02

Owner request: next ADR-136 backlog item, the Low cost of the licensed surfaces. Recorded in [ADR-139](../../decisions.md#adr-139--accepted-licensed-surfaces-on-low-packed-lit-mask-tier-anisotropy-and-a-512-px-low-mip-limit); source is on top of `9191739` (ADR-138).

**Generator and import:** `ShooterBuild.InitializeFoundation` PASS (`m0-foundation/9191739…/initialize-foundation-20261202T132652125Z-514de457`). It also re-imported the environment art under importer version 2. Kept:
- `QualitySettings.asset` (the `EnvironmentArt` group and its per-tier settings);
- `provenance.json`;
- the 21 surface `.meta` files (anisotropy 2, mipmap limit group, BC7 and grey alpha for the masks, 32 px for occlusion and metalness).

The editor's unrelated `QualitySettings.asset` churn (current tier, High MSAA mirror) was not kept.

**Checks on this source (dev machine; diagnostic, not reference hardware):**
- Unity EditMode 136/136 (`tests-editmode-20261202T133619067Z-7a4a1eb1`), including:
  - the packed mask read back through the GPU against the pinned JPGs (concrete and painted metal; occlusion, smoothness and metalness means within 0.02);
  - `activeMipmapLimit` of 1 on Low and 0 on Balanced/High;
  - anisotropy applied per tier.
- Unity PlayMode 39/39 (`tests-playmode-20261202T134049895Z-82605b7b`). `Test-SourceProvenance.ps1` PASS.
- `Capture-Maps.ps1` PASS. Review sets are kept outside the pruned run folders: `Artifacts/visual-design/adr-139-low-textures/before/` (source `9191739`) and `Artifacts/visual-design/adr-139-low-textures/after/`, each with its capture log. The Low views are visually unchanged at 720p.
- IL2CPP client build PASS (`build-client-20261202T134325997Z-5be4c2ea`); no tracked file changed.
- Map-load smoke PASS (`smoke-client-20261202T134526057Z-bd03350d`), all three maps.

**Pending / NotClaimed:**
- an owner visual review at Low and High;
- the reference-laptop GPU cost and texture memory (the 29 → 21 / 5 MB figures are estimates by format);
- a delivery and installer of this source.

## ADR-138 map solids quadrant split — 2026-12-02

Owner request: next ADR-136 backlog item, chunk the map for per-region probes and culling. Recorded in [ADR-138](../../decisions.md#adr-138--accepted-map-solids-split-into-probe-quadrants-on-balancedhigh-and-shadowless-ground); source is on top of `fb910f7`.

**Design data (pure generator, dev machine):**
- Solids per map: Old Town 47,876 triangles, Harbour 43,488, Oil Depot 55,920; 6–8 submeshes.
- Extents: about ±40–56 m in X and ±41–61 m in Z (Harbour reaches X −103 m). About 80 % of triangles are inside the playable frame.
- So culling saves little vertex work, and every chunk multiplies map draws. The split follows the four probe quadrants only.

**First attempt, rejected:** whole triangles assigned by centroid. Long wall faces kept each quadrant's bounds nearly map-sized, and the probe blend stayed 0.50 / 0.50. Clipping at the lines fixed it (0.93 / 0.07).

**Second decision:** limited to Balanced/High after the draw count. The first split on Low added about 18 map draws per spawn view and 6 % triangles, and Low has a single probe.

**Checks on this source (dev machine; diagnostic, not reference hardware):**
- `MapSolidsQuadrantsTests` 6/6; `Test-Simulation.ps1` 781 PASS; `Test-All.ps1` PASS (Contracts, Generation, Simulation, Game); `verify_asmdef_graph.py` PASS.
- Unity EditMode 134/134 (`tests-editmode-20261202T130304806Z-562200b9`), including the new quadrant install test at Low and High. PlayMode 39/39 (`tests-playmode-20261202T130932944Z-073a0bbe`).
- `Test-SourceProvenance.ps1` PASS.
- `Capture-Maps.ps1` PASS (`Artifacts/m0-foundation/fb910f7…/capture-maps-20261202T130803846Z-60f92183`). **Correction:** the run, including its `before-fb910f7/` set, was later deleted by the wrapper's superseded-run pruning. The probe and draw numbers above are the surviving record. The same 24 views from `fb910f7`, with their draw/probe log, are in `before-fb910f7/`. The probe and draw numbers are in the ADR. Reviewed: no seam along X = 0 or Z = 0; the High surfaces otherwise match.
- IL2CPP client build PASS (`build-client-20261202T131652188Z-ab3dd38a`); no tracked file changed.
- Map-load smoke PASS (`smoke-client-20261202T131803583Z-ba1001be`): all three maps at Low with `solidsRenderers=1`, NavMesh prebuilt.
- The same player at High, each map loaded through the diagnostic TDM path: `solidsRenderers=4` and `probes=5` on all three. The run then stops at the benchmark's Low-only reference check, as designed.
- Split time (.NET 10 console, dev machine): 14.1–24.6 ms per map.

**Pending / NotClaimed:**
- an owner review on Balanced/High;
- the High frame cost on the reference laptop;
- a delivery and installer of this source.

## ADR-137 HDRI sky ambient and fog — 2026-12-02

Owner request: start on the first ADR-136 backlog item. Recorded in [ADR-137](../../decisions.md#adr-137--accepted-hdri-sky-ambient-and-fog-from-the-photo); source is on top of `98e364e` (ADR-136).

**Measurement:** `python Tools/measure_env_skies.py --write` (about 10 s, pure Python RGBE decoder). It checks each `.hdr` against its `art-sources.json` pin. The brightest texel lands on the catalog's pinned sun positions (U 0.595 at 47.9°, 0.467 at 34.72°, 0.6047 at 2.02°), which confirms the decoder and the layout. Values:

| Sky | sunFraction | Horizon at exposure (linear) | Preset horizon (linear) |
|---|---|---|---|
| Old Town (kloofendal) | 0.732 | 0.213 / 0.229 / 0.278 | 0.296 / 0.368 / 0.448 |
| Harbour (overcast_soil) | 0.0165 | 0.132 / 0.123 / 0.114 | 0.477 / 0.342 / 0.214 |
| Oil Depot (belfast_sunset) | 0.0073 | 0.553 / 0.341 / 0.202 | 0.367 / 0.253 / 0.147 |

**Engine finding (diagnostic, editor):** in `AmbientMode.Skybox`, `RenderSettings.ambientProbe` reads back about 0.75 × the probe written, uniformly per channel. Custom mode reads it back exactly. A white Lit sphere lit only by ambient rendered sRGB 0.800 in Skybox mode and 0.808 in Custom, so the drawn level is the one written. `MapFogFadesIntoThePhotoHorizon` therefore compares the installed probe up to one uniform factor. The debug render code was removed.

**Checks on this source (dev machine; diagnostic, not reference hardware):**
- `python Tools/measure_env_skies.py` PASS (catalog equals the measurement); added to the CI pure lane.
- Unity EditMode 133/133 (`m0-foundation/98e364e…/tests-editmode-20261202T122615707Z-92bebe51`), including the three new `EnvironmentArtTests`. An earlier run failed `MapFogFadesIntoThePhotoHorizon` on the read-back factor above.
- Unity PlayMode 39/39 (`tests-playmode-20261202T123347975Z-8c6847b5`).
- `Test-SourceProvenance.ps1` PASS.
- `Capture-Maps.ps1` PASS, 24 captures (`capture-maps-20261202T123204286Z-039415de/captures`). **Correction:** the run, including its `before-98e364e/` set, was later deleted by the wrapper's superseded-run pruning. Review sets from ADR-139 on are kept under `Artifacts/visual-design/`. The same views from `98e364e` are kept beside them in `before-98e364e/`. Reviewed:
  - Harbour shaded walls lose the amber cast;
  - Harbour and Old Town distant buildings fade into the visible horizon, not a brighter haze;
  - the Oil Depot ground haze is warmer.
- IL2CPP client build PASS (`build-client-20261202T123614347Z-06e85d0e`); no tracked file changed.
- Map-load smoke PASS (`smoke-client-20261202T123744830Z-d13f1d66`): all three maps `source=prebuilt` (204.6–208.9 ms) with the licensed sky, surfaces, realtime probes and linear fog.

**Owner decision, 2026-12-02:** Harbour keeps its 1.25 sun and defined shadows under the overcast sky.

**Pending / NotClaimed:**
- an owner visual review at Low and High of ambient colour and fog on all three maps;
- a delivery and installer of this source.

## ADR-136 round review fixes — 2026-12-02

Owner request: check what the ADR-131–135 round missed and what to improve, by importance. Recorded in [ADR-136](../../decisions.md#adr-136--accepted-round-review-fixes-accent-colour-space-realtime-probes-kept-fog-variants-and-a-map-load-smoke); source is on top of `6082bc1` (ADR-135). The full prioritised backlog is in the ADR-136 row of the [status page](../../next-playable-build.md).

**Found in code review and fixed:**
- Accent paints wrote a linear tint into sRGB `_BaseColor`; now converted.
- Realtime reflection probes were off on every tier although all map probes are realtime ViaScripting probes; now on.
- Fog stripping was Automatic with a fog-less build scene; now Custom, keeping Linear only.
- `Smoke.ps1` never loaded a product map; `-MapCacheRoot` now loads all three, and `Deliver.ps1` passes the native cache.

**Generator runs:** `ShooterBuild.InitializeFoundation`, twice, PASS (final: `m0-foundation/6082bc1…/initialize-foundation-20261202T120902868Z-1194afcf`). Kept: `GraphicsSettings.asset` (fog stripping), `QualitySettings.asset` (`realtimeReflectionProbes` on three tiers), `Balanced.asset`/`High.asset` (see below) and `provenance.json`. The editor's unrelated `QualitySettings.asset` churn (current tier, High MSAA mirror) was not kept.

**Also found: stale URP prefilter data.** The first client build rewrote `m_PrefilterReflectionProbeBlending` and `m_PrefilterReflectionProbeBoxProjection` from 1 (strip) to 0 (keep) in `Balanced.asset` and `High.asset`. ADR-134 turned probe blending and box projection on, but URP recomputes these prefilter fields only during a player build, so the committed assets still said strip, and every build would dirty provenance-tracked settings. The build itself used the recomputed values. The generator was rerun on the built state and provenance refreshed; a second client build then left the tree unchanged.

**Checks on this source (dev machine; diagnostic, not reference hardware):**
- Pure lanes: Contracts, Simulation and Game PASS in `Test-All`. Generation failed there on the timing test `ContentStoreTests.WaiterAndInflightBoundsReturnBusyWithoutDroppingPeer` (5 s thread-start wait, while the Unity editor ran in parallel), then PASS alone, 679/679 (`m1-procedural-feasibility/6082bc1…/test-generation-20261202T115633678Z-6a59a5d6`).
- Unity EditMode 130/130 (`tests-editmode-20261202T115111952Z-6eacc0c8`), including `EnvironmentArtTests.AccentPaintsRenderTheirLinearTargetsOverLicensedSets` and `FoundationEditorTests.PlayerKeepsTheLinearFogVariantsTheScriptedSkyUses`.
- Unity PlayMode 39/39 (`tests-playmode-20261202T115857594Z-c59de057`).
- `Test-SourceProvenance.ps1` PASS; `test_smoke.ps1` PASS, 35 cases (11 new map-stage cases).
- IL2CPP client build PASS, twice; the final build (`build-client-20261202T120929087Z-bf89ca1f`) changed no tracked file. The first build's log showed the fog shaders after stripping: CombatParticle 8 → 2 variants, ProceduralDecal projector 32 → 4. The log does not name the kept keywords, and no earlier build log remains for comparison.
- Smoke with `-MapCacheRoot Artifacts/map-packages-native` PASS on both builds (final: `smoke-client-20261202T120957881Z-6bc0b734`, 209.4 / 208.8 / 209.5 ms). First build, Low, diagnostic TDM-5v5 per map:

| Map | NavMesh install | Environment line |
|---|---|---|
| training-compound | prebuilt, 215.7 ms | sky=licensed surfaces=licensed probes=1 realtimeProbes=on fog=Linear |
| depot-yard | prebuilt, 207.6 ms | same |
| oil-depot | prebuilt, 208.2 ms | same |

**Pending / NotClaimed:**
- whether players before this change rendered the map probes or the linear fog (not measured);
- an owner visual review at Low and High: accent paint colours, probe reflections, fog on decals and particles;
- a delivery and installer of this source;
- the reference-laptop Old Town 10v10 play log at Low and High, which ranks the remaining performance items.

## ADR-135 licensed CC0 environment art — 2026-12-02

Owner decision, last part of the round: add CC0 environment art now, plus approval to download the CC0 files. Recorded in [ADR-135](../../decisions.md#adr-135--accepted-licensed-cc0-environment-surfaces-and-hdri-skies); source is on top of `ec5571a` (ADR-134).

**Downloads, 2026-12-02:**
- **ambientCG**, 1K-JPG zips with byte counts equal to the ambientCG API: Concrete042A, Plaster007, Ground109, Asphalt031, PaintedMetal012.
  - PaintedMetal013 was downloaded and tried first. Its heavy chipping made the tinted roofs and tanks read as camouflage in the captures, so it was replaced and not committed.
- **Poly Haven**, 2K `.hdr` with MD5 equal to the Poly Haven API: kloofendal_48d_partly_cloudy_puresky, overcast_soil_puresky, belfast_sunset_puresky.
- Only Color, NormalGL, AmbientOcclusion, Roughness and (metal) Metalness were kept, unchanged. That is 37 pinned files in the `ambientcg` and `polyhaven` packs of `Tools/art-sources.json`, about 38 MB.

**Measured when pinning** (offline):
- **Mean linear albedo of each colour map:**

| Set | Mean linear albedo (RGB) |
|---|---|
| Concrete042A | 0.120 / 0.110 / 0.101 |
| Plaster007 | 0.522 / 0.516 / 0.472 |
| PaintedMetal012 | 0.683 / 0.673 / 0.666 |
| Ground109 | 0.210 / 0.159 / 0.091 |
| Asphalt031 | 0.189 / 0.189 / 0.189 |

- **HDRI sun position** (brightest texel): U 0.595 at 47.7° (Kloofendal), 0.467 at 34.7° (overcast, diffuse), 0.605 at 2.0° (Belfast).
- **Sky exposures** to the preset brightness: 0.48, 0.165 and 0.14.

**Sun-layout calibration:** `ShooterMapCapture.SunProbe` rendered 16 headings with the sky dimmed to its sun disc. The Old Town sun crossed the view centre at a 33.6° heading. The first convention (image centre = world +X) predicted 124.2°; the corrected one (centre = +Z, U toward +X) predicts 34.2°. The map captures then show the sun disc and the Oil Depot sunset glow at the centre of the sun views.

**Checks on this source:**
- Unity EditMode, including `EnvironmentArtTests`, and PlayMode: results in the commit message.
- `test_source_provenance.ps1` PASS, 44 cases.
- `Capture-Maps.ps1` PASS, 24 captures, kept with the run.
- An earlier EditMode run failed on four tests, all fixed:
  - the procedural-surface tests now pin `UseLicensedSurfaces = false`;
  - the pinned-art audit accepts `.jpg` and `.hdr`.

**Pending / NotClaimed:**
- an owner visual review at Low and High: the photographic surfaces and their palette tints, the three skies, Old Town's 47.7° sun (shorter shadows), and accent paint on PaintedMetal012;
- GPU memory and frame cost on the reference laptop;
- a client build and installer, which must confirm that the player-build art audit admits the new pinned files.

## ADR-134 procedural visual uplift — 2026-12-02

Owner request, third part: increase visual art. Recorded in [ADR-134](../../decisions.md#adr-134--accepted-procedural-visual-uplift-lit-fogged-decals-and-particles-hdr-sun-disc-sky-ambient-and-quadrant-reflection-probes); source is on top of `845b333` (ADR-133).

**Changed:**
- lit, fogged decals;
- fogged particles;
- an HDR sun disc in the analytic sky;
- sky-derived SH ambient at the Trilight level;
- four box-projected quadrant reflection probes on Balanced/High, with probe blending and box projection enabled in those pipeline assets (`InitializeFoundation`: only `Balanced.asset`, `High.asset` and `provenance.json` changed; the editor's unrelated `QualitySettings.asset` churn was not kept);
- the new `Tools/Capture-Maps.ps1` review tool.

**Checks on this source:**
- Pure lanes PASS.
- Unity EditMode 123/123, including `VisualUpliftTests`: the sky ambient keeps the Trilight mean within 5 %, is brighter above and on the sun's side, and the four edited shaders compile without errors.
- PlayMode 39/39.
- `Capture-Maps.ps1` PASS: 24 captures (3 maps × 4 views × Low/High), kept with the run under `Artifacts/m0-foundation/845b333…/capture-maps-…/captures/`.
  - The first run failed: `ProductPostProcessing` called `DontDestroyOnLoad` in edit mode, now guarded.
  - The first viewpoint set faced walls and was replaced by spawn-slot views.

**Pending / NotClaimed:**
- an owner visual review at Low and High (decal brightness in sun and shade, the sun disc and bloom, ambient direction, probe seams);
- the reference-laptop GPU cost;
- a client build and installer;
- Harbour water.

## ADR-133 pre-built content — 2026-12-02

Owner request, second part: pre-build what the player builds at runtime. Recorded in [ADR-133](../../decisions.md#adr-133--accepted-pre-built-content-prebuilt-navmesh-install-data-block-compressed-map-surfaces-and-a-presentation-features-sidecar); source is on top of `f504732` (ADR-132).

**Measured (locked editor, dev machine; diagnostic, not reference hardware):**
- **Runtime NVB1 NavMesh install, from the ADR-132 `SHOOTER_LOAD_PHASE` line in the PlayMode run:** 5,681 ms (Old Town), 5,729–5,919 ms (Harbour), 6,429 ms (Oil Depot), all on the main thread.
- **Install-build probe** (temporary editor method, deleted):
  - 0.02 m voxel with 256 or 1024 tiles: about 4.0–4.2 s;
  - 0.03 m: about 1.8 s;
  - 0.04 m: about 1.0 s.
  - Every variant changed reachability or path length on 8–11 of 40 sampled routes.
  - The walkable polygons span the full ±127.68 m map, so the bounds cannot shrink.
  - A runtime-only shortcut would therefore change bot behaviour; shipping the exact data does not.

**Native content stage** (`Compile-GameContent -Native -Force`, three runs; the first two failed compiling the new editor code, as recorded below):
- PASS: non-navigation byte-identity guard for 12 native packages, and `nativeUnityNavBake` PASS.
- `nav-install.bundle` is 5,860,202 bytes, SHA-256 `a2019510…2953c5`. Per map:

| Map | Triangles | Build |
|---|---|---|
| training-compound | 80,606 | 5,779 ms |
| depot-yard | 80,220 | 5,676 ms |
| oil-depot | 80,416 | 5,773 ms |

- The repeat-build triangulation identity held for every map.
- First run: the Asset Bundle engine module was disabled, so `com.unity.modules.assetbundle` was added.
- Second run: `BuildAssetBundleOptions.DeterministicAssetBundle` is obsolete (always on), so the flag was removed.

**Checks on this source:**
- `BlockCompressionTests` (round-trip error bounds, flat blocks, Lit mask, codec sizes, three pinned goldens), `MapPresentationFeaturesTests` (all three maps), `CollisionSoldierGroundTests` (grid equals the full scan) and the updated `MapPackageSurfaceTests`.
- `verify_content_schemas.py` PASS with the new `visual-features` cases; all nine published `visual-features.json` files validate.
- `test_package_release.ps1` PASS, 8 cases.
- Lock refreezes `content-format-lock.json` and `feature-content-lock.json` under ADR-133; both verifiers PASS.
- Pure lanes, EditMode and PlayMode (including `ProductNavMeshInstallTests.PrebuiltInstallDataMatchesARuntimeBuild`, prebuilt and runtime triangulations hash-equal): results in the commit message.
- **NavMesh install in the PlayMode run, prebuilt cache:** `source=prebuilt` 247 ms (Old Town), 345 ms (Harbour), 307 ms (Oil Depot), against 5.7–6.1 s for the runtime build of the same bakes. The first PlayMode run caught the player reading the manifest with the strict canonical parser (`manifest-invalid:FormatException`, runtime fallback). It now uses the map JSON reader.

**Pending / NotClaimed:**
- a client build, package and installer of this source;
- the player NavMesh load line on the reference laptop (`source=prebuilt`) and the map load time before and after;
- an owner visual review of the BC-compressed map surfaces at Low and High;
- shader warm-up (`GraphicsStateCollection`);
- packaging the sky, grade and icon atlas;
- the raw-vertex-buffer mesh upload.

## ADR-132 frame cost round two — 2026-12-02

Owner request: find more performance, increase visual art at the same time, and pre-build what the player builds at runtime. This entry covers the first part, the runtime frame cost, recorded in [ADR-132](../../decisions.md#adr-132--accepted-frame-cost-round-two-frustum-pose-culling-batched-soldiers-avatar-pool-one-quad-minimap-and-play-log-attribution). Source is on top of `0ec53d5`. Pre-built content (ADR-133), the procedural visual uplift (ADR-134) and CC0 environment art (ADR-135) follow as separate changes.

**Found in code review (not measured):**
- The ADR-131 cull used `Renderer.isVisible`, which shadow cascades also set, so it rarely fired.
- Authored skins used `updateWhenOffscreen`, so they were never skinning-culled.
- Soldier property blocks kept soldiers off the SRP Batcher.
- Every respawn rebuilt the avatar.
- The minimap issued two SDF draws per gameplay box.
- About nine snapshot builds per frame.
- High shadows extended past the map.

**Changed:** see the ADR decision list. In short:
- frustum and sun-shadow pose relevance;
- fixed skin bounds;
- actor ambient in the renderer user value;
- avatar pool;
- impact decals built at load;
- a one-quad minimap distance field;
- no IMGUI layout pass;
- cached immutable match snapshots;
- fewer per-tick copies;
- High shadows at 100 m over 3 cascades;
- new `SHOOTER_FRAME_SUMMARY`, `SHOOTER_AI_SUMMARY` and `SHOOTER_LOAD_PHASE` fields.

**Checks on this source:**
- Pure lanes: `Tools/Test-All.ps1` PASS (Contracts, Generation, Simulation, Game).
- Unity EditMode and PlayMode: results in the commit message.
- Settings regenerated by `ShooterBuild.InitializeFoundation`: only `High.asset` and `provenance.json` changed. Its closing `VerifyToolchain` report step needs `-shooterReport` and was not part of the regeneration. The editor's unrelated `QualitySettings.asset` churn (current tier and MSAA mirror) was not kept.

**Pending / NotClaimed:**
- a client build and installer;
- a played Old Town 10v10 on the reference laptop, at Low and High, with the new summary fields (`ticksPerFrame`, `simMs`, `allocBytesPerTick`, `gc0`, `poses`, `navPathMs`) and load phases;
- the TDM-10v10/15v15 Low benchmarks;
- an owner check of soldiers at the screen edges and their off-screen shadows, respawns and the minimap;
- per-tick allocation still above 0 B (C0 snapshot and event objects), so T070 stays FAIL.

## ADR-131 fight frame cost — 2026-12-02

Owner report: below 60 FPS in big fights. Source changes are on top of `7f8ee03`, recorded in [ADR-131](../../decisions.md#adr-131--accepted-fight-frame-cost-native-floor-path-goals-and-culled-hidden-presentation).

**Diagnosis from existing evidence:**
- **0.3.27 owner logs** (`Artifacts/playtest-logs/0.3.27/`): main-thread p50 climbs about 34 → 45 ms with the bot path rate. The last AI summaries show `navGoalMiss` ≈ `navFallbackUsed`, so most combat paths ran the C# packaged search in the tick.
- **Benchmark abort:** `TDM-10v10-v1` (`m0-foundation/e939e3b…/benchmark-1-20261127T141053949Z-78a7909a`) aborted with `Offline tick overload … elapsed=0.072 serviced=4`.

**Measured on this source:**
- **New PlayMode probe** `ChestHeightGoalsSnapToTheNativeFloor`, chest-height goals over every 7th bake polygon:

  | Map | Probes | Plain sample hits | Floor probe hits |
  |---|---|---|---|
  | training-compound | 550 | 0 | 550 |
  | depot-yard | 556 | 0 | 556 |
  | oil-depot | 583 | 0 | 583 |

- **Packaged search:** old (HEAD) against new on a 36,037-polygon synthetic clean bake, 40 routes, .NET 10 Release, dev machine. Diagnostic only, not reference-hardware evidence.
  - 34.9 → 1.4 ms per path (×25);
  - 447,223 → 0 B allocated per path;
  - reachability and endpoints identical on 40/40 routes.

**Tests:**
- Pure `Test-All.ps1` PASS (`m0-foundation/7f8ee03…/test-all-20261202T090424746Z-fff9551c`).
- Unity EditMode 114/114 (`tests-editmode-20261202T090726123Z-d150ca59`).
- Unity PlayMode 38/38 (`tests-playmode-20261202T091237761Z-df16c3d8`).

**Pending / NotClaimed:**
- a client build and installer of this source;
- the TDM-10v10 and 15v15 Low benchmarks on the reference laptop (sim ms per tick, `navFallbackUsed`, `SHOOTER_FRAME_SUMMARY` main/render/GPU);
- an owner fight playtest: bot movement, soldiers entering view at screen edges, effects behind the camera.

Not done in this change: the AI ray budgets, the catch-up cap, SRP Batcher compatibility for soldiers and avatar pooling.

## Delivery 0.3.30 — 2026-11-28

`Tools/Deliver.ps1 -ForceContent -ReleaseVersion 0.3.30` on clean `19dd462` PASS (`m11-playable-release/19dd462…/deliver-20261127T232928896Z-1197bf63`). It carries, on top of 0.3.29, the three ADR-129 follow-ups below: real-client arm placement and reloads, the sidearm hip view, and hands on the measured handguard and grip.

**Steps:**
- Native content and IL2CPP Client: `m8-runtime-composition/19dd462…/compile-gamecontent-20261127T232929145Z-7fcc987c`, `m0-foundation/19dd462…/build-client-20261127T233006891Z-e8bdfd6c`.
- Smoke PASS (`smoke-client-20261127T233255057Z-c82dcabb`).
- Package PASS with native nav required (`package-20261127T233302544Z-24943028`).
- Installer `Shooter-Setup-0.3.30.exe`: 98,117,540 bytes, SHA-256 `9d01daac298df7f632c6e5000fc9bc2ee6f6ff8a222b632dfe34e75d94e21759`, workspace clean (`installer-20261127T233310726Z-5907eb7c`). It is copied with its report to `Artifacts/deliveries/`.

**Published:** GitHub pre-release `v0.3.30` (tag on `19dd462`) with the installer and its `.sha256`; the site and README point at it.

**Tests on the delivered source:** Unity EditMode 114/114 and PlayMode 35/35, pure `Test-All.ps1` PASS (record below).

**Pending / NotClaimed:** an install and upgrade over 0.3.29; a playtest (first-person hands on every weapon, sidearm balance, and the 0.3.28 items); the TDM-5v5 Low benchmark; REL01–REL06.

## ADR-129 follow-up: rifle hands on the real handguard and grip — 2026-11-28

Owner screenshot from the reworked recording: on the AK the support hand hung open under the handguard, and the trigger hand did not show on the grip.

**Cause.** On the loadout long guns the `left-hand-grip` socket sits about 4 cm under the handguard, whose low-poly box has no vertices near it. `MeasureHandguard` therefore fell back to a 25 mm cylinder round the socket, so every rifle's support hand wrapped empty air under the gun. `MeasurePistolGrip` similarly fell back to a vertical axis. The editor captures had used only the test rifle, so this never showed there.

**Fix.**
- Both measures slice the gun's triangles. For the handguard they also slice its moving part, which on the M870 is the forend.
- The loadout guns now measure 28–34 mm. In first person the support palm sits 3–5 mm into the handguard surface and the fingertips are within 13–15 mm of it on the AK-47, M4A1, Mk14 and M870.
- The editor capture adds these guns with wrist and grip metrics (`SHOOTER_FP_ARMS`).
- `AuthoredSoldierBody.SetFirstPersonSupportGrip` lets the first-person arms report the same grip metrics as the bots.

**Tests.**
- New EditMode `LicensedSupportHandWrapsEveryLoadoutHandguard`: on every loadout long gun, the support wrist and fingertips are on the measured handguard, the palm is within 1 cm of it, and the radius is not the fallback.
- Bots' `SupportHandWrapsEveryHandguard` fingertip bound is now 2 cm (was 1.5 cm against the phantom radius).
- EditMode **114/114** (`tests-editmode-20261127T231509095Z-ed0cce95`), PlayMode **35/35** (`tests-playmode-20261127T232338036Z-102da24c`), pure `Test-All.ps1` PASS (`test-all-20261127T232345312Z-578a3676`).

**Recordings.** Real client `Artifacts/visual-design/adr-129-fp-hands/rifle5/` (build `f21d69b…/build-client-20261127T231942996Z-c2bf05d4`). Side by side with 0.3.29: `…/compare-rifles.mp4`.

**Pending:** the owner's in-game review; not in an installer.

## ADR-129 follow-up: sidearm hip view — 2026-11-27

Owner choice after the real-client recording: rework the pistol view. Changes:
- `g17.weapon.json` and `golden-eagle.weapon.json`: hip bias (0.05, −0.04, 0.11), was (0.08, −0.085, 0.11); hip rotation (−3, −6, −4)°, was (0, −3, −2). `WeaponVisualProfiles.g.cs` regenerated, with only those two rows changed. Their combat values are unchanged.
- Pistol reload lift reduced to (−2, +8, +1) cm.
- The support hand takes an overhand frame when its reach goes over the gun. The first try turned an open palm at the camera during the empty-reload slide rack.
- Editor handling captures now include the loadout sidearms (`g17-*`, `golden-eagle-*`), with reload beats and the slide rack.

**Rejected:** a 0.13 m forward distance. Facing a wall at spawn, the slide reached into it and only the hammer and magazine base showed.

**Recordings:**
- final: `Artifacts/visual-design/adr-129-fp-hands/pistol4/` (build `b634e09…/build-client-20261127T222559557Z-3ed7b928`, packages recompiled with `Compile-GameContent.ps1`);
- side by side with 0.3.29: `…/compare-pistol.mp4`.

Rifle, knife and grenade framing are unchanged by this step.

**Checks:**
- pure `Test-All.ps1` PASS (`test-all-20261127T222938343Z-8ba2b003`);
- `generate_weapon_catalog.py --check` PASS;
- Unity EditMode **113/113** (`tests-editmode-20261127T223655953Z-243c8970`; `LicensedArmsHoldTheGunThroughSprintAndReload` now uses the G17, the sidearm players carry) and PlayMode **35/35** (`tests-playmode-20261127T223420136Z-58d564dd`).

**Pending:** the owner's in-game review; not in an installer.

## ADR-129 follow-up: first-person arms in the real client — 2026-11-27

Owner report after 0.3.29: the hands were still not fixed, the gun hand especially. The owner asked for a run of the real client with a recording, and a check of sprint and reload.

**Recording.** New `Tools/Record-ViewModel.ps1` drives the built IL2CPP player with real input and records it (runbook). Baseline on the 0.3.29 code (`83b381b` build): `Artifacts/visual-design/adr-129-fp-hands/run1/before/`.
- Pistol: both forearms rose from below straight at the camera, so the Golden Eagle's slide floated over two dark sleeves that hid the grip and hands.
- Rifle: the trigger hand sat mostly behind the grip.
- Reloads: the gun dropped, so the support hand and magazines worked below the screen edge.
- Sprint: both hands stayed on the gun.

The editor captures had hidden all this: they used a 65° FOV and a 5 mm near plane, against the game's 80° and 5 cm. They now use the game's values.

**Changes** (ADR-129 amended):
- shoulder anchors moved behind and outward;
- the support hand turns to a magazine grab during the reload reach;
- the reload choreography lifts the gun into view: long guns (−3, +6, +3) cm, pistols (−2, +12, +1) cm.

A larger long-gun lift (+9 to +11 cm, with or without pitch) was recorded and rejected, because it swings the AK stock across the screen.

Final recording, on uncommitted source over `0821b63` (build `build-client-20261127T215047568Z-d52ee307`): `…/run1/final/`. Side by side with the baseline: `…/run1/compare.mp4`.

**Checks:**
- Pure `Test-All.ps1` PASS (`test-all-20261127T215831979Z-2f501d3a`).
- Unity EditMode **113/113** (`tests-editmode-20261127T215832700Z-107e1a26`) and PlayMode **35/35** (`tests-playmode-20261127T220318644Z-5ae10457`).
- New EditMode test `LicensedArmsHoldTheGunThroughSprintAndReload`: wrists within 1.5 cm through the sprint carry and every reload beat; the support hand is on screen at the seat beat for rifle and pistol (product camera, 80°, 16:9).

**Still visible in the final recording:**
- At the hip the Golden Eagle is seen from behind, low and right, with the hands mostly round its grip.
- Mid-reload the AK stock still crosses the right of the screen, as in 0.3.29.
- Improving either needs the hip view-model placement itself changed (owner decision).

**Pending:** the owner's in-game review; not in an installer.

## Delivery 0.3.29 — 2026-11-27

`Tools/Deliver.ps1 -ForceContent -ReleaseVersion 0.3.29` on clean `83b381b` PASS (`m11-playable-release/83b381b…/deliver-20261127T201124441Z-c6182422`). It carries, on top of 0.3.28:
- the first-person trigger-hand follow-up to ADR-129 (record below);
- ADR-130, the sidearm lethality change from a parallel session.

**Steps:**
- Native content (12 packages) and IL2CPP Client: `m8-runtime-composition/83b381b…/compile-gamecontent-20261127T201124657Z-0ea35bb0`, `m0-foundation/83b381b…/build-client-20261127T201204631Z-c117ca53`.
- Smoke PASS (`smoke-client-20261127T201604632Z-04443ed9`).
- Package PASS with native nav required, 1,245 inventory files, extract and corrupt-content rehearsals PASS. The rollback rehearsal was skipped because the 0.3.28 package run had been pruned (`package-20261127T201612985Z-d5cad608`).
- Installer `Shooter-Setup-0.3.29.exe`: 98,120,296 bytes, SHA-256 `6fb08b1f3a18d73375d14da7eea245380832fb252ce65b6f788dd4a0395189dd`, workspace clean (`installer-20261127T201619670Z-57bac2b2`). It is copied with its report to `Artifacts/deliveries/`.

**Published:** GitHub pre-release `v0.3.29` (tag on `83b381b`) with the installer and its `.sha256`; the site and README point at it.

**Not run on the combined source:** Unity EditMode and PlayMode passed on the trigger-hand change before ADR-130 was committed; ADR-130 recorded its Unity lanes as Pending.

**Pending / NotClaimed:** an install and upgrade over 0.3.28; a playtest (first-person hands on every weapon, sidearm balance, and the 0.3.28 items); the TDM-5v5 Low benchmark; REL01–REL06.

## ADR-130 sidearm lethality — 2026-11-27

Owner report after 0.3.28: pistols are useless, and it is almost impossible to kill with one. Owner choice: five G17 and three Golden Eagle torso hits up close. Implemented [ADR-130](../../decisions.md#adr-130--accepted-sidearms-kill-in-five-g17-and-three-golden-eagle-torso-hits):
- **Cause.** Damage, not hit resolution. ADR-110 armor halves every torso hit, so a fresh soldier took 9 G17 torso hits up close and 15 past 30 m (17-round magazine), and 4 from the Golden Eagle.
- **Damage.** `g17.weapon.json` 40 (was 24), min scale 0.75 (was 0.6); `golden-eagle.weapon.json` 80 (was 55), min scale 0.8 (was 0.7). `WeaponCatalog.g.cs` is regenerated, and only those two rows changed. G17: 5 torso hits to 10 m, 6 at 20 m, 7 from 30 m. Golden Eagle: 3 to about 35 m, 4 from 40 m.
- **Tests.** New `SidearmLethalityTests` (20): falloff damage per range, hits-to-kill through `SplitArmor` for torso and limbs, aimed ADS torso shots in `CombatHarnessSimulation` at 6 m (G17 kills on hit 5, Golden Eagle on hit 3, every hit region 2), and only these two sidearms are drawn.

**Checks** (uncommitted source on `fad87b0`):
- `Test-All.ps1` PASS: Contracts 84/84, Game 168/168, Generation 664/664, Simulation **771/771** (`m0-foundation/fad87b0…/test-all-20261127T200014872Z-04752b22`).
- `generate_weapon_catalog.py --check`, `test_generate_weapon_catalog.py` 29/29, contract, game-contract and fixture checks, asmdef graph, feature registry and content format PASS. No lock or fixture changed.
- Unity EditMode and PlayMode lanes were not run for this change (content values only): Pending.

**Pending:** not in an installer; owner in-game balance check (players and bots).

## ADR-129 follow-up: first-person trigger hand — 2026-11-27

The owner reviewed 0.3.28: the first-person hands, especially the one on the gun, held it incorrectly. Captures showed three problems with the trigger hand:
- an oversized palm (the licensed hand is about 14 cm from wrist to knuckles) laid over the receiver above the grip;
- a generic tilted frame;
- thumbs (in both views) curling toward the back of the hand, a sign error.

**Changes** ([ADR-129](../../decisions.md#adr-129--accepted-licensed-first-person-arms-wrapped-support-grips-strafe-clip-facing-and-grenade-start-contact), amended):
- `AuthoredHandGrip.MeasurePistolGrip` fits each gun's grip from its vertices under `right-hand-grip`: a raked axis (rifle about 9°) and a half width.
- The knuckles stack up that axis with the index knuckle under the receiver, and the fingers wrap the grip. The index lies along the trigger guard and curls with the trigger.
- First-person hands are drawn at 0.8 of the body's size.
- Thumbs now curl toward the palm: around the pistol grip, and opened along the handguard on the support hand.
- New metric `SupportPalmGap`: the support hand's skin to the handguard surface, measured from the baked mesh. It reads 0 to −1 mm on every variant and long gun, and is now asserted in `SupportHandWrapsEveryHandguard`.

**Checks** (uncommitted source on `642f259`):
- Unity EditMode **112/112** (`tests-editmode-20261127T195958640Z-017f5c2e`) and PlayMode **35/35** (`tests-playmode-20261127T200453585Z-18ff8dce`).
- Renders, including new `rifle-grip` and `pistol-grip` close-ups: `capture-handling-20261127T200716736Z-0e454ee6` and `capture-soldier-skins-20261127T200747244Z-b81b77e0`.
- The pure lanes are unaffected: this change touches only `Presentation/Rig` and tests.

**Pending:** owner review in game (in 0.3.29).

## Delivery 0.3.28 — 2026-11-27

`Tools/Deliver.ps1 -ForceContent -ReleaseVersion 0.3.28` on clean `ca663ae` PASS (`m11-playable-release/ca663ae…/deliver-20261127T190746399Z-a41ca296`). It carries, on top of 0.3.27:
- ADR-128, the bot replan cooldown after arrival;
- ADR-129, the owner's 0.3.27 playtest fixes: licensed first-person arms, wrapped support grips, strafe clip facing, and grenade start contact.

**Steps:**
- Native content (12 packages, non-navigation byte-identity guard PASS) and IL2CPP Client: `m8-runtime-composition/ca663ae…/compile-gamecontent-20261127T190747033Z-f71484c5`, `m0-foundation/ca663ae…/build-client-20261127T190828728Z-7efec12a`.
- Smoke PASS (`smoke-client-20261127T191347451Z-a3642093`).
- Package PASS with native nav required, 1,245 inventory files, extract and corrupt-content rehearsals PASS. The rollback rehearsal was skipped because the 0.3.27 package run had been pruned (`package-20261127T191355699Z-15e8ff12`).
- Installer `Shooter-Setup-0.3.28.exe`: 98,101,691 bytes, SHA-256 `7845aebe94beb0f431334ae22205d790ab8eef1cdf2a5c8fbae28cb6bbcd4810`, workspace clean (`installer-20261127T191403584Z-dc3b6d35`). It is copied with its report to `Artifacts/deliveries/`.

**Published:** GitHub pre-release `v0.3.28` (tag on `ca663ae`) with the installer and its `.sha256`; the site and README point at it.

**Pending / NotClaimed:** an install and upgrade over 0.3.27; a playtest of this build (owner review of the first-person arms on every weapon, bot strafes and grips, grenades near walls, and Old Town frame summaries with ADR-128); the TDM-5v5 Low benchmark; REL01–REL06.

## ADR-129 first-person arms, grips, strafes and grenades — 2026-11-27

The owner's 0.3.27 playtest reported four defects: puppet hands in first person, wrong bot legs when strafing, bot support fingers long and not gripping, and grenades vanishing near walls with no explosion. Changes: [ADR-129](../../decisions.md#adr-129--accepted-licensed-first-person-arms-wrapped-support-grips-strafe-clip-facing-and-grenade-start-contact).

**Root causes found.**
- **Grenade.** A bounce left the sphere 6 cm inside the surface. The next PhysX sweep started in contact and reported point (0,0,0), so the authority grenade jumped to the map origin and exploded there. The cosmetic grenade flew on and vanished at 2.5 s.
  - With the old `GrenadeSimulator` restored, the new real-physics `GrenadePhysXTests` fail. A floor landing jumps 40 m to (0, −0.006, −0.019) on tick 33; a wall bounce jumps 30 m to (0, 0, 0.02) on tick 8; a throw against a wall starts inside it.
  - The pure `GrenadeSimulatorTests` (exact sphere fake with PhysX start contact) fail the same way on the old code.
- **Strafe.** The drawn body faces the solver pelvis (aim + 35°), but the clip direction was measured from the aim. The run-sideways clips also kept full run cadence at strafe speeds.
- **Bot support hand.** The Quaternius wrist was put where the procedural glove's wrist went, on the handguard axis, and every primary used the classic rifle's socket. The T-pose hand roll came from the thumb, which tilted every finger curl.
- **First-person hands.** ADR-124 never replaced the `fp.hand.v2` gloves.

**Tests.**
- New pure tests: `GrenadeSimulatorTests` (floor, start contact, wall with and without start contact, throw against a wall), blast-only cosmetic despawn and lifetime past the fuse (`FeedbackTests`), and strafe cadence and reversal crossfade (`AuthoredSoldierBlendTests`).
- New EditMode tests:
  - `StrafeClipsFollowTheWorldTravelFromTheDrawnFacing`: ±90°, 180°, 45°.
  - `SupportHandWrapsEveryHandguard`: 6 variants × 11 long guns, wrist 0 mm off target, fingertips ≤ 14 mm from the handguard surface.
  - `LicensedArmsReplaceTheGlovesAndReachEveryGrip`.
- New PlayMode test: `GrenadePhysXTests`.

**Checks** (uncommitted source on `d42530f`):
- `Test-All.ps1` **PASS**: Contracts 84, Game 168, Generation 664, Simulation 751 (`m0-foundation/d42530f…/test-all-20261127T185350664Z-695ec7e0`). An earlier run, with Unity saturating the CPU, failed the timing test `ContentStoreTests.AbandonedLoadRetiresAndCanBeRequestedAgain` once. It passed alone and in this run.
- Unity EditMode **112/112 PASS** (`tests-editmode-20261127T184938223Z-c3757545`); PlayMode **35/35 PASS** (`tests-playmode-20261127T185634821Z-48296d59`).
- Review renders (editor diagnostics, not acceptance): `capture-soldier-skins-20261127T185853944Z-08999d7c` (adds strafe-left/right and support-hand close-ups) and `capture-handling-20261127T185912713Z-af940a94` (`ShooterFeatureBuild.CaptureHandling` from the editor, now with side views; 27 files).

**Known limits.**
- In third person, the support palm still sits about 2 cm under the handguard; the fingers close on its side.
- The first-person shoulders are fixed camera-space anchors pulled toward the wrist, so the forearms come in from the lower screen corners.
- The packs have no walk-sideways or crouch-sideways clips; those strafes play the run clips at reduced cadence or use the leg turn.

**Pending:** owner in-game review on 0.3.28 of the first-person arms on every weapon (VD3), of bot strafes and grips, and of grenades thrown against and near walls; the TDM-5v5 Low benchmark with the second authored body under the camera.

## ADR-127 M870 close-range lethality and pellet tracers — 2026-11-27

Owner request: shotguns are weak. A shotgun should throw a bunch of pellets per shot, and up close one or two pellets on the body should kill. Owner choices: full damage to 10 m, and a visible tracer per pellet. Implemented [ADR-127](../../decisions.md#adr-127--accepted-m870-lethal-up-close-and-per-pellet-tracers):
- **Cause.** The M870 already fired 8 pellets, but each did 25 with full damage to 8 m. ADR-110 armor halves every torso hit, so a fresh soldier died only when all 8 pellets hit the torso inside 8 m.
- **Damage.** `Content/Weapons/m870.weapon.json` is now 100 per pellet, full to 10 m, and 10 at 30 m (min scale 0.1); `WeaponCatalog.g.cs` is regenerated, and only the M870 row changed. Inside 10 m, two torso pellets kill an armored soldier (or one torso plus two limb pellets, or one head pellet). At 15 m it takes three torso pellets (77 each), at 20 m four (55 each).
- **Armory.** `ProductShellHost.Armory` clamps damage per shot at 200 for the damage bar, so the 8 × 100 M870 fills it and the other bars keep their length.
- **Pellet tracers.** `PelletTracerTracker` (Presentation.Model) picks out the further pellet impacts of a shot. `ProductSessionView.ObserveCombatFx` draws each one with `AnalyticFxPool.SpawnPelletTracer` from the visible muzzle, and hides them under reduced flash. Pellets that hit nothing draw no tracer. `MaxTracers` went from 16 to 24 and `MaxInstances` from 96 to 104.

**Checks** (uncommitted source on `e939e3b`):
- `Test-All.ps1`: Contracts 79/79, Game 168/168, Simulation **742/742** PASS. Generation 663/664 FAIL (`m0-foundation/e939e3b…/test-all-20261127T141048437Z-0f8311a6`).
  - The one failure is `ContentStoreTests.ConsumerCancellationDoesNotCancelCoalescedPeer`, a 5 s thread-start wait. It failed while a `Shooter` player process and the Unity editor were running on the same machine.
  - The class then passed 12/12 alone. The full suite passed **664/664** run directly (`dotnet test --no-build`, 3 min 25 s).
  - Two standalone `Test-Generation.ps1` retries hit the wrapper's 180 s timeout under the same load before any test result (`m1-procedural-feasibility/e939e3b…/test-generation-20261127T141753627Z-3e9335f3`, `…T142133168Z-06be7ff0`). No clean wrapper PASS exists for Generation on this source.
- New tests:
  - `ShotgunAndPerkTests`: one blast at 4 m and at 8 m kills, plus a falloff and armor pin.
  - `PelletTracerTrackerTests`: seven extra tracers for an 8-impact blast; none for a rifle, another shooter or tick, a knife or a grenade blast; the tracer direction.
- `test_generate_weapon_catalog.py` 29/29, asmdef graph, contract lock, fixtures and `Test-SourceProvenance.ps1` PASS.
- Unity EditMode **105/105 PASS** (`tests-editmode-20261127T141159483Z-7567741f`); PlayMode **32/32 PASS** (`tests-playmode-20261127T142826888Z-7e12a00c`).

**Pending:** not in an installer; owner in-game check of shotgun balance (players and bots) and the tracer look; the TDM-5v5 Low benchmark with the larger tracer cap.

## ADR-128 bot replan cooldown after arrival — 2026-11-27

The fix for the bot repath load found below. [ADR-128](../../decisions.md#adr-128--accepted-bot-replan-cooldown-also-after-arrival): `CombatAiDirector.EnsurePath` now holds the 30-tick replan cooldown whenever the bot has planned before, including after arrival cleared `PathGoal`. A goal at the bot's feet no longer gives a new synchronous path solve every tick.

**Tests.**
- New `CombatAiTests.Immediate_arrival_does_not_bypass_the_replan_cooldown`: one bot whose routes end at its feet. With the old condition restored, it fails with 240 path requests in 240 ticks; with the fix, it passes at no more than one per 30 ticks.
- All existing AI behaviour tests pass unchanged.

**Checks** (uncommitted source on `c7353a2`):
- `Test-All.ps1` PASS: Contracts 84, Game 168, Generation 664, Simulation 743 (`m0-foundation/c7353a2…/test-all-20261127T164239161Z-08f2ee11`).
- Unity EditMode **105/105 PASS** (`tests-editmode-20261127T164553540Z-ebbeb461`); PlayMode **32/32 PASS** (`tests-playmode-20261127T164950929Z-ef600b2e`).

**Pending:** a client build with this change; an owner Old Town match whose `SHOOTER_FRAME_SUMMARY` and AI path counters show the main thread staying near its start-of-match level; owner review of bot movement. Not in an installer yet.

## Old Town stutter: bot repath rate on the main thread — 2026-11-27

**Two matches in one 0.3.27 launch** (Old Town 10v10 both, High; `Artifacts/playtest-logs/0.3.27/session3-two-matches.log`): each match got a single career award (+5,582 and +4,762), and there were no errors.

| Match | Start: main / GPU p50 | Middle / end: main p50 | Hitches | Slow frames |
|---|---|---|---|---|
| 1 (session 1001) | 36.2 / 37.2 ms | 42.5 / 47.8 ms | 4 | 25 |
| 2 (session 1003) | 36.8 / 25.6 ms | 45.0 / 43.1 ms | 54 | 283 |

GPU p50 stayed between 25 and 37 ms throughout.
- **Not per-launch.** Match 2 started exactly like match 1. This supersedes the "per-launch" reading below.
- **Within each match, only the CPU main thread climbs, by about 10 ms.**
- **It tracks bot pathfinding.** `pathsCompleted` per 300 ticks rises from about 30–160 early to about 600 (about 2 per tick) mid-match, in both matches. Across 86 windows, main-thread p50 correlates with the bot path rate at r = 0.72 (about 0.13 ms per path/s). Main-thread p50 is 34.0 ms at under 20 paths/s and 45.3 ms at 60 or more.
- Shots and AI state changes grow at a steady rate, so the path rate is the variable that ramps.

**Mechanism (code).** `CombatAiDirector.EnsurePath` replans urgent goals (advance on a visible enemy, last heard, search, flank) whenever the goal moves more than `RetargetDistance` = 2 m. It is limited only by `ReplanCooldownTicks` = 30 per bot and `MaxNewPathsPerTick` = 2 per planner. Each request is a synchronous `NavMesh.CalculatePath` (`UnityNavMeshBakeInstaller`) inside the fixed tick on the main thread. Once combat starts, the bots run at the path budget, and the main thread crosses the 66.7 ms catch-up limit more often, producing `SHOOTER_HITCH`.

The 0.3.26 Harbour `pathsPartial` surge (session 1) is the same path load. The earlier "dense map / High tier" reading explains the roughly 36 ms baseline, not the in-match growth.

**Fix directions (not implemented):**
- Fewer replans for moving targets: a larger retarget distance or a longer cooldown for "advance on visible enemy"; reuse the current path while the target stays within its end corridor.
- A path budget in milliseconds per tick instead of a count.
- Measuring native path time per AI summary to confirm the per-path cost before tuning.

Bot behaviour changes need the AI tests and owner review.

## 0.3.27 owner upgrade and first frame summaries — 2026-11-27

**Upgrade over 0.3.26** (owner PC, interactive installer, file-level INS02 evidence):
- One uninstall entry `{B01E0F69-…}_is1` at 0.3.27 in the original `%LOCALAPPDATA%\Programs\Shooter\`; the Start menu shortcut targets it.
- `installer-identity.json` names binary commit `8ac3042` and 1,245 inventory files. All 1,245 payload files are present, with no stale files.
- `shooter-user-settings.json` is untouched since 2026-11-19.

**First play** (Old Town 10v10, High, 1920×1080; log `Artifacts/playtest-logs/0.3.27/session1.log`):
- **Career award recorded once:** `+4190`, 120,936 → 125,126 CP, a single `SHOOTER_CAREER award` line.
- **Menu fix:** no exception or error lines, so the menu re-entrant render fix holds.
- **Frame summaries:** `SHOOTER_FRAME_SUMMARY_READY frameTiming=1`, then 44 summaries. Medians over the 10 s windows, excluding the match-start window:
  - frame 39.4 ms p50 / 44.7 ms p95 (about 25 fps);
  - CPU main thread 35.8 / 40.6 ms;
  - CPU render thread 6.4 / 8.9 ms;
  - GPU 30.5 / 33.1 ms;
  - 5 slow frames (over 66.7 ms) in the whole match.
- **Bottleneck:** the main thread runs about 5 ms above the GPU in every window, so at this tier on this laptop the frame is bound by the CPU main thread first, with the GPU close behind.

**The Old Town stutter is most likely per-launch, not per-map. This revises the "Old Town stutter profile" reading below.** `SHOOTER_HITCH` count per match:
- 0.3.26 13:36, Harbour as match 1: 9.
- 0.3.26 14:36, Oil Depot as match 1: 12; Old Town as match 2: **383**.
- 0.3.27, Old Town as match 1: 5.

Old Town runs at a steady 25 fps as the first match of a launch. The 383 came from the second match of that launch, and its stalls began in the opening seconds. The leading hypothesis is that state or load accumulates from one match to the next (presentation, effects, menu stage or GC), not Old Town's density. The PresentMon run below was also a first match, but it ran under a focus-forcing script and PresentMon itself.
- **Next:** play two or more matches in one launch on 0.3.27 and compare the `SHOOTER_FRAME_SUMMARY` lines per match. Main-thread or GPU growth in match 2 would confirm it and show which side.
- **Second 0.3.27 launch** (`Artifacts/playtest-logs/0.3.27/session2.log`): again Old Town as match 1 only. Frame 40.2/46.7 ms, main 35.7/41.2 ms, GPU 32.7/35.3 ms, 4 hitches, one award (+5,172).
- **Code review for per-match leftovers (2026-11-27): none found.** Checked:
  - `ProductActorPresentation.ClearAll`: authored bodies disposed; owned meshes and materials freed on the next bind.
  - `ProductMapView.ClearVisuals`: solids, decals, probe, sky and owned assets destroyed.
  - `CompoundMapRuntime`: unloads collision and removes the navmesh instance on reload and stop.
  - `TeamBotPlanner`: synchronous, cancelled on release.
  - `AnalyticFxPresenter`: fixed pool; fires removed on rebind.
  - The menu stage is inactive during play, and there is one `ProductSessionView` per shell.

  Remaining hypotheses:
  - managed-heap growth with incremental GC (the 0.3.26 match 2 ran about 90 MB higher);
  - match-to-match variance (smoke and fire load in that one match).

  The two-match test decides between them.

## Delivery 0.3.27 — 2026-11-27

`Tools/Deliver.ps1 -ForceContent -ReleaseVersion 0.3.27` on clean `8ac3042` PASS (`m11-playable-release/8ac3042…/deliver-20261127T145113282Z-fc5f9c80`). It carries, on top of 0.3.26:
- the menu vista re-entrant render fix and the per-map fog and ambient fix;
- the career award recorded once per match;
- ADR-127 (M870, from a parallel session);
- the `SHOOTER_FRAME_SUMMARY` player-log lines.

**Steps:**
- Native content (12 packages, non-navigation byte-identity guard PASS) and IL2CPP Client: `m8-runtime-composition/8ac3042…/compile-gamecontent-20261127T145113519Z-238b07e5`, `m0-foundation/8ac3042…/build-client-20261127T145148722Z-9b8897f8`.
- Smoke PASS (`smoke-client-20261127T145551399Z-2d7d448b`).
- Package PASS with native nav required, 1,245 inventory files, extract and corrupt-content rehearsals PASS. The rollback rehearsal was skipped because the 0.3.26 package run had been pruned (`package-20261127T145559369Z-27af5b4c`).
- Installer `Shooter-Setup-0.3.27.exe`: 98,099,344 bytes, SHA-256 `86a9e6da2abe35e8e8fd65f13b6881caf626f7ac642339c0cc8aab71c2900994`, workspace clean (`installer-20261127T145605905Z-f56786dc`). It is copied with its report to `Artifacts/deliveries/`.
- The wrapper pruned the 0.3.26 run folders; the 0.3.26 installer remains in `Artifacts/deliveries/` and on the `v0.3.26` release.

**Published** as the GitHub pre-release `v0.3.27` (tag on `8ac3042`, installer and `.sha256` attached; the downloaded `.sha256` matches). Site and README point at v0.3.27 (`6dee753`; Pages deploy PASS); the gallery still shows the v0.3.26 captures. Publication is not acceptance.

**Pending / NotClaimed:** an install and upgrade over 0.3.26; a playtest with `SHOOTER_FRAME_SUMMARY` on Old Town; the TDM-5v5 Low benchmark; REL01–REL06.

## Frame-time summaries in the product player log — 2026-11-27

First step from the Old Town profile below. While a match is playing and not paused, the product player now logs one line every 10 s of play, for example:

`SHOOTER_FRAME_SUMMARY tick=… session=… seconds=10.0 frames=212 fps=21.2 frameMs=p50/p95/max mainMs=… renderMs=… gpuMs=… slowFrames=…`

- **CPU and GPU times:** CPU main-thread, CPU render-thread and GPU times come from `FrameTimingManager` (`enableFrameTimingStats` is already on).
- **Slow frames:** `slowFrames` counts frames over 66.7 ms, the `SHOOTER_HITCH` condition. The session id matches the `SHOOTER_SHELL screen=Playing` line, which names the map.
- **Startup line:** `SHOOTER_FRAME_SUMMARY_READY frameTiming=0|1` states at startup whether native timings are available.
- **Code:** the pure `FrameTimingWindow` (`Bootstrap/Core`) does not allocate per frame. The client component is `FrameTimingSummary`, attached in `InstallProductShell`. It is diagnostic only and never changes simulation or rendering; benchmark mode keeps its own recorder.
- **Tests:** `FrameTimingWindowTests` covers percentiles, slow-frame count, unavailable timings, overflow and zero allocation.

**Checks** (uncommitted source on `a0b9597`):
- `Test-All.ps1` PASS (Contracts 84, Game 168, Generation 664, Simulation 742).
- Unity EditMode **105/105 PASS** (`tests-editmode-20261127T144113652Z-18191313`); PlayMode **32/32 PASS** (`tests-playmode-20261127T144445143Z-c65e5618`).
- `Test-SourceProvenance.ps1` PASS; asmdef graph PASS.

**Not yet observed in a real player log:** it needs a client build and a played match; not in an installer yet.

## Old Town stutter profile — 2026-11-27 (diagnostic, not acceptance)

**Question.** Why did the owner's 0.3.26 Old Town 10v10 match log 383 `SHOOTER_HITCH` events (about 36 s of dropped simulation time in about 6.6 min), when Oil Depot logged 12 at the same settings?

**Owner settings.** `qualityTier` 2 (High: MSAA 4×, 150 m shadows with 4 cascades on a 4096 atlas, soft shadows High, HDR, bloom, SSAO, four burning wrecks), 1920×1080 full-screen, no vsync or fps cap. Hardware: Ryzen 5 4600H with integrated Vega.

**Measurement.**
- PresentMon 2.6.0 on the `fbee447` IL2CPP client (gameplay identical to 0.3.26), Old Town 10v10, windowed 1920×1080, High: 1,800 frames over about 90 s (`Artifacts/playtest-logs/0.3.26/profile-oldtown-high/`).
  - Frame interval p50 47 ms (about 21 fps), p95 81 ms, p99 107 ms.
  - GPU busy p50 38 ms, p95 66 ms, p99 89 ms; GPU wait p50 0 ms.
  - CPU busy p50 45 ms, p95 68 ms.
  - The player logged 91 hitches in the first 75 s of that match, then quit for an unidentified reason.
- `Benchmark.ps1 -Workload TDM-10v10-v1` (Old Town, Low, no player input) aborted at tick 2016 (about 34 s) on the gate's `Offline tick overload` (one frame over the 4-tick catch-up), before its capture window, so no frame CSVs were written. Two earlier attempts on each map aborted on window focus (the benchmark needs the game to be the foreground window).
- The Oil Depot and 720p comparison runs did not complete. The owner stopped further client runs; the attribution below is therefore partly inference.

**Reading.**
1. **The stutter is the High tier running far below 60 fps, not a spike bug.** The GPU is never idle. Each frame already uses about 3 of the 4 simulation ticks the clock catches up per frame. Every frame slower than about 67 ms (the slowest 5–10% at High here) drops simulation time and logs `SHOOTER_HITCH`. 219 of the 383 match hitches came within 8 ticks of the previous one, which matches sustained slow stretches rather than isolated spikes.
2. **Old Town is the heaviest map for this tier (inference).** It is the densest map (308 solids against 294 on Oil Depot, but tighter streets). With 4 shadow cascades out to 150 m and MSAA 4×, more of the town is drawn and shadowed per frame. Same settings, same session: Oil Depot 12 hitches, Old Town 383.
3. **The ADR-124 soldiers likely raised the per-actor cost (inference, not measured).** Each authored body draws 4 skinned renderers (Swat Body, Feet, Head, Legs) plus its generated gear, against 1 skinned renderer for the generated body. All of them use `updateWhenOffscreen = true` and `AnimatorCullingMode.AlwaysAnimate`, so all 20 actors are skinned and posed every frame even behind walls, and every renderer is drawn again into each shadow cascade. CPU busy (45 ms) is about as high as GPU busy, which is consistent with draw-call and skinning load on top of GPU fill.
4. Low is not clean on Old Town either: the benchmark gate saw at least one frame over 67 ms within 34 s.

**Recommended next steps** (none implemented here):
- Make ordinary play logs attribute stalls: a periodic `SHOOTER_FRAME_SUMMARY` with main-thread, render-thread and GPU p50/p95 from `FrameTimingManager`, as the benchmark already records. Benchmarks cannot run on this desktop without a manual focus click and abort on the first overload.
- Cut the authored-soldier cost: skin and pose off-screen actors only when visible (`updateWhenOffscreen = false` with padded bounds, culled animation), and check gear and body renderer counts in shadow casting.
- Re-check the High tier budget on the reference iGPU (shadow distance and cascades, MSAA 4×, SSAO at 1080p). Until then, Balanced or Low is the realistic setting on this laptop.
- TDM-10v10 Old Town Low benchmark and named owner review remain Pending.

## Career double award fix and owner playtest logs — 2026-11-27

**Owner playtest of the installed 0.3.26** (two sessions, logs copied to `Artifacts/playtest-logs/0.3.26/`):
- Session 1 (13:36): Harbour 10v10.
- Session 2 (14:36): Oil Depot 10v10, then Old Town 10v10.

No crash and no new exception. The only exception was the known menu re-entrant render (fixed below). Findings:
- **Career award recorded twice per match** (also in the 0.3.25 log of 2026-11-26). Every finished match logged `SHOOTER_CAREER award=` twice: once on the finish frame, and again after leaving the results screen.
  - Oil Depot: +1,631 twice. Old Town: +5,474 twice, and that duplicate crossed the rank-11 threshold.
  - Cause: `OfflineGameSession.Stop()` advances the session epoch but keeps `phase = Finished`, and `TryAcquireResults()` keeps returning the same results. `ProductShellHost.Update` recorded them again under the new epoch, which passes `CareerRecorder.TryRecord`'s `(epoch, sessionId)` guard.
  - The owner's `shooter-career.json` already holds the duplicated matches; the fix does not rewrite it.
- **Old Town stutter (open).** 383 `SHOOTER_HITCH` events over about 6.6 min of play, about 36 s of stall in total, max 0.29 s, often several consecutive frames of 67–160 ms. Oil Depot had 12 (max 0.74 s, on the first tick). AI path counters were moderate, and memory went up and back down (0.88–1.08 GB), so neither is the obvious cause. Needs a profile on the reference laptop. Pending.
- **Load-time overruns.** About 12 `SHOOTER_PRESENTATION_BIND_INDIVISIBLE_OVERRUN` lines (34–178 ms) per match load, and a 0.7 s hitch on the first match tick. Informational.
- **Harbour bot paths (session 1).** `pathsPartial` rose from 1 to 16,058 between ticks 9,900 and 27,900. It did not recur on Oil Depot or Old Town. Open.

**Fix.** `ShellSessionCoordinator.TryFinishMatch` accepts a finished match only while a started match is active (`MatchActive`), then marks it finished. `ProductShellHost` records the career award only when it returns true. Leaving to the menu, and replay setup, can no longer re-accept the stopped session's results.
- Pure tests `ShellSessionCoordinatorTests.Finished_match_is_accepted_once_even_after_leaving_to_the_menu` and `Replay_from_results_accepts_the_replayed_match_once` replay the per-frame polling. They test the coordinator contract; the host wiring is covered by compile and the Unity lanes, not by a host-level test.

**Checks** (uncommitted source on `157c6d5`):
- `Test-All.ps1` PASS: Contracts 79, Game 168, Generation 664, Simulation 734 (`m0-foundation/157c6d5…/test-all-20261127T135652451Z-b3f82052`).
- Unity EditMode **105/105 PASS** (`tests-editmode-20261127T135653332Z-518039dc`); PlayMode **32/32 PASS** (`tests-playmode-20261127T140144461Z-3ef9a661`).

Not in an installer yet.

## Menu vista re-entrant render fix — 2026-11-27

**Defect.** The owner's first 0.3.26 launch (2026-11-27 13:36) logged two URP exceptions: `InvalidOperationException: Type UnityEngine.Rendering.Universal.UniversalCameraData has already been created`. The 0.3.25 log has five, so this is not a 0.3.26 regression. The same launch shows the upgrade preserved career, armory and settings: rank 9, 96,640 CP, 20 matches, loadout `ak102 + scope2 / golden-eagle`, and `SHOOTER_MENU_SCENE_READY actors=3 cards=3 vistas=3`.

**Cause.** `ProductShellHost.OnGUI` calls `ProductMenuScene.SetFocusedMap`, which went through `StageVista` to `RenderStage` and `stageCamera.Render()`. In the player, URP invokes `OnGUI` inside its own camera render, so this was a nested render on the same renderer's frame data. It throws, and the vista frame for that focus change was not rendered.

**Fix.** `StageVista` still stages synchronously (vista placement, sky, fog band), but it now only requests the render, which happens in the next `LateUpdate`. The cross-fade covers the one-frame wait.

**Regression test.** `MenuStagingLifetimeTests.FocusChangeInsideACameraRenderDefersTheVistaRender` changes focus from `OnRenderObject` during a probe camera render, inside the same URP window as the player's `OnGUI`.
- With the old immediate render, the test fails with the player's exception: PlayMode 30/31, summary `Artifacts/reports/tests-playmode/039e2da…/tests-playmode-20261127T125004921Z-ae564568`.
- A first variant using `endCameraRendering` did not reproduce the exception and was replaced.

**Checks** (uncommitted source on `039e2da`): Unity PlayMode **31/31 PASS** (`m0-foundation/039e2da…/tests-playmode-20261127T125220641Z-26e96c28`); EditMode **105/105 PASS** (`tests-editmode-20261127T125426145Z-d7e13b56`). The run folders cited below for `e3404c9` were pruned by the wrapper; their summaries remain under `Artifacts/reports/`.

**Not in an installer yet.** 0.3.26 still has this exception and the missing per-map fog and ambient below.

**Per-map fog and ambient now reach the vista (owner-approved fix, `fbee447`).** In `RenderStage`, the locals that saved `RenderSettings.fogColor`, `ambientSkyColor`, `ambientEquatorColor` and `ambientGroundColor` shadowed the per-map fields of the same names that `ApplyAtmosphere` sets. The stage therefore wrote the saved globals back, and since ADR-123 only the fog distances and the sky had reached the vista. The saved locals are renamed.
- `MenuStagingLifetimeTests.StageRendersUnderTheFocusedMapsFogAndAmbient` records `RenderSettings` as the stage camera starts rendering. It checks each map against its `GeneratedSkyMath` palette (fog = horizon, sky = zenith, equator = 0.8 × horizon, ground = ground), and checks that the globals are restored.
- The test was not run on the old code; by construction it sees the saved globals there.
- Checks: PlayMode **32/32 PASS** (`m0-foundation/07f9f92…/tests-playmode-20261127T130953797Z-a8aaa3d8`); EditMode **105/105 PASS** (`tests-editmode-20261127T130556859Z-93a3d64c`). The first PlayMode run of the new test failed 31/32 on a test timing flaw, not on the fix: the first map was rendered before the test found the stage camera. The test now focuses a changed map each time and waits in real time.
- Look: IL2CPP Client of `fbee447` (`m0-foundation/fbee447…/build-client-20261127T131233525Z-52cf2721`), captured on the Harbour main menu against the installed 0.3.26 (`Artifacts/site-captures/atmosphere/`, side by side in `harbour-compare.jpg`). Distant buildings and the quay now fade into the warm horizon tint; the soldiers and UI are unchanged.
- Old Town and Oil Depot were not captured, because the scripted key path stayed on Harbour. Owner review of all three vistas is Pending.
- That build pruned the 0.3.26 build-run folder. The 0.3.26 package and installer folders remain.

## Delivery 0.3.26 — 2026-11-27

`Tools/Deliver.ps1 -ForceContent -ReleaseVersion 0.3.26` on clean `232c645` PASS (`m11-playable-release/232c645…/deliver-20261127T115756252Z-83b980a5`). It carries ADR-124–126 and the ownership fix below on top of 0.3.25 (`f9c3611`).
- Native content and IL2CPP Client: `m8-runtime-composition/232c645…/compile-gamecontent-20261127T115756499Z-a48f8812`, `m0-foundation/232c645…/build-client-20261127T115838929Z-d1508d88`.
- Smoke PASS (`smoke-client-20261127T120428904Z-255a848e`); package PASS with native nav required, 1,245 inventory files (`package-20261127T120436876Z-8f7f92ef`).
- Installer `Shooter-Setup-0.3.26.exe`: 98,074,711 bytes, SHA-256 `a4a2c9c250c9bcc79061dbcbcbf684529bfcba5d14953ed3e516694afcf2ca86`, workspace clean (`installer-20261127T120443455Z-2812944f`). It is copied with its report to `Artifacts/deliveries/`. The wrapper pruned the 0.3.25 installer run folder; that installer remains on the `v0.3.25` GitHub release.
- Published as the GitHub pre-release `v0.3.26`. The site and README screenshots were recaptured from this player with `Tools/Capture-UiReview.ps1` on Harbour at 10v10 (`Artifacts/site-captures/0.3.26/`). They are publicity images, not review or acceptance evidence.

**Owner upgrade over 0.3.25 (2026-11-27, owner PC, interactive installer).** Checked from disk after the owner ran the installer:
- One uninstall entry `{B01E0F69-…}_is1` at DisplayVersion 0.3.26, at the original path `%LOCALAPPDATA%\Programs\Shooter\`.
- The Start menu shortcut targets that `Shooter.exe`.
- `installer-identity.json` names binary commit `232c645` and 1,245 inventory files. All 1,245 `payload-files.txt` entries are present, and nothing else is on disk except the installer's own files (no stale content).
- Settings, career and armory files in `LocalLow/Procedural Shooter/Shooter` keep their pre-install timestamps, so the installer did not touch them.

This is file-level INS02 evidence only. The first launch of 0.3.26 and its preserved bindings in play are not yet observed.

**Pending / NotClaimed:** the first launch of the upgraded install, the T071 playtest of this build, the TDM-5v5 Low benchmark on the reference laptop, named owner review of the soldiers, effects and sniper balance, and REL01–REL06.

## ADR-124 authored soldier asset ownership fix — 2026-11-27

The PlayMode 29/30 failure recorded under ADR-126 below is fixed. `MenuStagingLifetimeTests.DestroyingSuspendedStageReleasesMaterialsMeshesTexturesAndTargets` found imported FBX assets still referenced by the destroyed menu stage. These assets cannot be destroyed:
- the `Swat_Black`, `Swat` and `Visor` materials stayed on the disabled `Swat_Head` renderer that the `rifleman-*` variants hide;
- the `Swat_Body`, `Swat_Feet`, `Swat_Head` and `Swat_Legs` meshes were drawn directly by each actor.

`AuthoredSoldierBody` now clears the mesh and materials of hidden renderers. `Prepare` gives every other visible authored mesh an owned copy (`Prototype.Copies`), which the owner destroys. The test is unchanged.

Checks on uncommitted source on `e3404c9`: Unity PlayMode **30/30 PASS** (`m0-foundation/e3404c9…/tests-playmode-20261127T115023314Z-e8e375cb`); Unity EditMode **105/105 PASS** (`tests-editmode-20261127T115223577Z-8963d093`). The wrapper pruned the superseded `48c343f` PlayMode runs cited below.

## ADR-126 licensed fire and smoke flipbooks — 2026-11-27

Owner request (T233): better fire and smoke, using assets like the soldiers. Implemented [ADR-126](../../decisions.md#adr-126--accepted-licensed-fire-and-smoke-flipbooks-and-burning-wrecks):
- six CC0 Unity Labs flipbooks pinned in `Tools/art-sources.json` (pack `unity-labs-vfx`), imported by `FxArtPostprocessor`, listed in `fx-art.json` and loaded by `FxArtCatalog`;
- `FxArtRoles`, `AmbientFireAnchors` and `FxKind.MuzzleFire` in the pure pool;
- frame blending, smoke lighting and fire glow in `CombatParticle`;
- burning wrecks in `AnalyticFxPresenter.BindAmbientFires`, bound from `ProductSessionView`.

**Presenter fix found by the capture.** Pooled systems were stopped and then given `Emit`. Outside play mode a stopped system ignores `Emit`, so the editor capture drew nothing. Each pooled system is now put into the paused state before it emits. A paused system never advances by itself, so only the manual pool-age `Simulate` moves it, as the presenter summary already stated. The in-game playback rate of pooled effects may differ from the previous build and is part of the owner review.

**Checks** (uncommitted source on `48c343f`):
- `Test-All.ps1` PASS: Contracts, Generation, Simulation and Game (`m0-foundation/48c343f…/test-all-20261127T111636783Z-0a033cb4`). After the final presenter tuning, `Test-Simulation.ps1` 732/732 PASS (`m2-combat-harness/48c343f…/test-simulation-20261127T113525148Z-41eee2a4`), including `FxArtRolesTests`: sheet roles, catalog file pinned CC0, playback maths, burning-wreck determinism, spacing and the Low prefix.
- Unity EditMode 105/105 PASS (`tests-editmode-20261127T113159328Z-e4061702`), including `FxArtTests`: catalog loads every sheet, import settings, broken catalog throws, shader compiles.
- `Test-SourceProvenance.ps1` PASS and `test_source_provenance.ps1` 44/44 PASS. Fixtures, contract lock and asmdef graph PASS.
- **Unity PlayMode 29/30 FAIL.** `MenuStagingLifetimeTests.DestroyingSuspendedStageReleasesMaterialsMeshesTexturesAndTargets` leaks the authored `Swat_*` soldier materials. The same failure reproduces on clean `48c343f` with this work stashed (`tests-playmode-20261127T112332392Z-5161d2b3`), so it comes from T232 (ADR-124), not this change.
- **Review captures:** `Tools/Capture-Fx.ps1` (`capture-fx-20261127T113119348Z-44c1d151`). These are editor diagnostics of the grenade blast at 0.1–3.5 s, a rifle shot, concrete, dirt and metal impacts, and a burning truck, at Low and High, with a stand-in floor, sky and truck. They are not the packaged-player look.

**Pending / NotClaimed:**
- client build and installer;
- in-game captures on the product maps;
- the TDM-5v5 Low benchmark on the reference laptop (fill cost of the larger soft puffs, RSK03);
- named owner review of the effects.

## ADR-125 bolt-action snipers kill on any hit — 2026-11-27

Owner request: bolt sniper rifles one-shot on any part of the body at any distance. Implemented [ADR-125](../../decisions.md#adr-125--accepted-bolt-action-snipers-kill-on-any-hit): the `lethalOnHit` combat flag on the M24 SWS and M-TAC 338, generated into `WeaponCatalog.g.cs`, carried through `WeaponModifiers.Apply`, and applied in `CombatHarnessSimulation.ApplyDirectDamage`.

Checks: `Test-All.ps1` (uncommitted source on `72765c1`, `m0-foundation/72765c1…/test-all-20261127T100720800Z-f113d38f`): Simulation 711/711 PASS (including `LethalOnHitTests`: one hit kills a full health and armor target on the torso and limbs at 4 m and 200 m), Game 168/168 PASS, Contracts 79/79 PASS. Generation failed 663/664 in that parallel run on `SoldierMotionTests.ReusedPoseEvaluationDoesNotAllocateAfterWarmup` (7752 bytes allocated), a test of soldier pose code this change does not touch. It passed 3/3 in isolation, and `Test-Generation.ps1` alone passed 664/664 (`m1-procedural-feasibility/72765c1…/test-generation-20261127T101028630Z-54c107e5`). The allocation check is flaky under parallel load. Weapon catalog generator `--check` and its 29 tests PASS.

**Pending / NotClaimed:** Unity EditMode/PlayMode, client build and installer; the owner's in-game balance check.

## Public repository, CI line-ending fix — 2026-11-22

- **Publication.** The repository is public at `github.com/Maks417/shooter`. The 0.3.25 installer (binary commit `f9c3611`, SHA-256 `3e326441…c4c0`) is published as the GitHub pre-release `v0.3.25`. Publication is not acceptance, and REL01–REL06 stay NotClaimed.
- **Line endings (ADR-040 addendum).** The first hosted CI run on a clean clone failed on the CRLF-derived `tdm-workloads.json` hash. That Game-v1 lock entry and the docs manifest were refrozen to the LF bytes, and the CRLF working copies were normalized. No blob, fixture or contract changed.

## T195 phase 3 decoupling (part 2) — 2026-11-19

- **Class splits.** `CombatAiDirector` (2,182 lines), `ProductSessionView` (1,970) and `ProductShellHost` (1,599) are split by concern into partial files with `Tools/split_partial.py`. Whole members were moved verbatim. A line-multiset check showed every original line accounted for; the only additions are file headers and the `partial` modifier.
- **Client modes.** `FoundationClientComposition` chooses client modes from an ordered table with the former precedence. The content-recovery retry destroys its own host instead of calling `GameObject.Find`.

Checks:
- Unity compile: PASS.
- `Test-All`: 4/4 suites PASS. Simulation is 645/645.
- EditMode 94/94 and PlayMode 30/30: PASS.

**Not run:** a client build, smoke, delivery or playtest of this source.

## T195 phase 3 decoupling (part 1) — 2026-11-19

Commits on `main`: `d806a9a` session ports, `0fdf375` actor view state, `3251e27` generated weapon tables, `aa45fed` tick phases, `a7980c2` lock policy (ADR-121), `7c0aa69` mode rules (ADR-122).

- **Session port.** Presentation references `Shooter.Game.SessionPorts` instead of `Game.Session`, and `verify_asmdef_graph.py` enforces it.
- **Generated weapon tables.** Kill-feed icon names, silhouettes and gallery, plus gun-report voices and derivations, are generated from `Content/Weapons`. Values are unchanged.
- **Tick phases.** The tick runs as eight named phases. `TickPhaseOrderTests` pins them to `docs/simulation-protocol.md`.
- **Feature lock (ADR-121).** It now hashes generator C# by code tokens. It was migrated only after verifying an exact match with the old raw lock. Every lock has `--refreeze ADR-NNN`.
- **Mode rules (ADR-122).** `ModeRules` and team-indexed kills were added as a Game-v1 additive amendment, with `game-contract-lock.json` refrozen. Team Deathmatch limits and behaviour are unchanged.

Checks after the last commit:
- `Test-All`: 4/4 suites PASS, including the TDM, replay and determinism goldens.
- Unity compile and EditMode: PASS.
- `Test-SourceProvenance`: PASS.
- New tests: `ModeRulesTests` (5), `TickPhaseOrderTests` (2), `GeneratedWeaponTablesTests` (3), the `ArmoryTests` actor-view case, 4 generator cases, `test_verify_feature_registry.py` (7), and the contract-lock refreeze case.

**Not run:** PlayMode, a client build or delivery of this source, and a playtest. The refactors are behaviour-preserving by test, not by play.

## T195 phase 2 build-once lanes and Networking isolation — 2026-11-19

Implemented [ADR-120](../../decisions.md#adr-120--accepted-parked-networking-behind-a-define-and-build-once-pure-lanes). Measured on the dev laptop:

- **`Test-All.ps1`** (source `f1e9da1` + phase 2 working tree): PASS in 168.7 s, all four suites in parallel after one restore and build. Counts: Contracts 79, Generation 650, Simulation 642, Game 160.
- **`Test-Networking.ps1`**: 21/21. Simulation 642 plus Networking 21 equals the earlier Simulation total of 663, so no test was lost.
- **`Deliver.ps1 -ForceContent`** on clean `5458edd`: PASS.
  - Content plus client build in one editor session: 356 s. Phase 1 ran them as separate launches, 200 s + 221 s = 421 s.
  - Smoke: 9 s.
  - Package: 7 s, with 1,400 files hard-linked and 0 copied.
  - The IL2CPP backup (1,149 MB) was removed after the build.
- **Networking out of the player:** the player's `global-metadata.dat` no longer contains `Shooter.Networking`, and `Library/ScriptAssemblies` has no Networking DLL.
- **Settings provenance:** regenerated through `ShooterBuild.WriteSettingsProvenance` (only the `ShooterBuild.cs` source hash changed). `Test-SourceProvenance` PASS.

**Not run:** Unity EditMode/PlayMode, `Build-Installer`, the CI workflow.

## T195 phase 1 pipeline and disk — 2026-11-19

Owner request: faster builds and release creation with less disk use. Phase 1 changes only tooling: no frozen surfaces, no game code. See the [runbook](../../bootstrap-runbook.md#content-build-package-and-installer).

Measured on the dev laptop, source `fa9b24f` (clean):

| Step | Before | After |
|---|---|---|
| Client build run folder | 1.28 GB (1.15 GB IL2CPP backup) | 133 MB; the backup (1,154 MB) is deleted after the build |
| `Package-Release` | stage copy, ZIP and full extract rehearsal; about 0.5 GB on disk | 8.8 s, 1,400/1,400 files hard-linked, 0 copied; ZIP only with `-Zip` |
| Pure and native map caches | 2 × 250 MB | 257 MB of identical payloads shared through hard links |
| Core RP curation check per Unity wrapper | 11.2 s | 0.6 s when unchanged (stamp) |

Run results:
- `Compile-GameContent -Native -Force`: PASS in 200 s. The non-navigation guard passed for 12 packages, and the trailing map-test subset (35/35) took 86 s of that.
- Client build: PASS in 221 s.
- `Package-Release -RequireNativeNav`: PASS.
- `test_package_release.ps1`: 8/8. `test_prepare_unity_packages.py`: 11/11. `Test-Contracts`: 79/79.

**Not run:** `Build-Installer`, because it would prune the 0.3.24 installer run. Smoke, Unity EditMode/PlayMode, and the CI workflow changes are unverified until the next manual Unity run.

## ADR-117 collimator dot and zoom — 2026-11-19

Owner request: the collimator should show only one small red point (no red area around it) and should magnify 1.2x, not 1x. Implemented [ADR-117](../../decisions.md#adr-117--accepted-single-point-collimator-dot-and-12x-collimator-zoom): `TacticalUi.CollimatorDot` draws a single solid red circle of about 3 px at 1080p (the bloom disc and pale centre are gone), and the collimator ADS field of view is 80/1.2 ≈ 66.7° (was 56°, about 1.43x).

Checks on the working tree over `e5d976b`: Simulation 648/648 PASS (`m2-combat-harness/e5d976b…/20261119T073153702Z-7eb37c23`), including the updated `ArmorySelectionTests` field-of-view and dot-size assertions.

**Pending / NotClaimed:** (Unity compile now covered by the ADR-119 EditMode run) client build and installer, and the owner's in-game look at the dot and the 1.2x zoom.

## ADR-118 new weapons — 2026-11-19

Owner request: add a bolt sniper, a shotgun and two famous rifles (picked: M24 SWS, Remington 870 as "M870", M4A1, FN SCAR-L as "Mk 16"). Implemented [ADR-118](../../decisions.md#adr-118--accepted-m4a1-mk-16-m24-sws-and-m870-pellets-shell-reloads-and-geometryweapon-150) in steps: simulation pellets and shell reloads; geometry.weapon 1.5.0 (`scar`, `pump`, collapsible stock) with the owner-approved feature-content-lock refreeze; then content, presentation, audio and bots.

Checks so far: Simulation 652/652 PASS (`m2-combat-harness/2925ad3…/20261119T073545640Z-28e1c76c`), Generation 650/650 PASS (`m1-procedural-feasibility/f16407f…/20261119T074848515Z-2813eb4c`), feature registry and feature schemas PASS, weapon catalog generator tests PASS. An offline flat-shaded side/top render of the four new LOD0 bodies with their magazine and cycle parts confirmed the M4 carbine handguard and stock, the Mk 16 upper and folding stock, the M870 receiver, rib, tube and forend, and the M24 body.

**Pending / NotClaimed:** weapon package republish, Unity EditMode/PlayMode, client build and installer; the owner's in-game review of the four guns (look in first and third person, pump and shell-insert choreography, sounds) and of shotgun balance.

## ADR-119 30-rank career — 2026-11-19

Owner request: extend the progress bar with new ranks, the new weapons and new perks. The owner accepted a progress reset/re-lock with no migration. Implemented [ADR-119](../../decisions.md#adr-119--accepted-30-rank-career-ladder-and-four-new-perks):
- 30 US Army grades (Private to General of the Armies) on the same CP scale.
- The four ADR-118 guns placed on the ladder.
- New perks: Hip Shooter I/II, Choke, Slick Action I/II and Light Load.
- Procedural insignia for every grade, plus perk glyphs; the icon-library golden is updated.
- One rank-count source of truth, pinned by a cross-assembly test.

Combined ADR-118/119 checks on the working tree over `4ab7ab4`, all PASS:
- Contracts 79/79 (`m0-foundation/4ab7ab4…/20261119T082529352Z-a947fbe6`).
- Generation 650/650 (`m1-procedural-feasibility/4ab7ab4…/20261119T082546502Z-b774e409`), including the new icon-library golden.
- Simulation 663/663 (`m2-combat-harness/4ab7ab4…/20261119T082817474Z-c86eb323`).
- Game (`m8-runtime-composition/4ab7ab4…/20261119T083158263Z-e0301bf3`).
- Maps (`test-maps-20261119T083257123Z-4d701bc5`).
- Source provenance (549 GUIDs, no errors).
- Feature registry, feature schemas, contract lock, asmdef graph, docs fixtures.
- Weapon catalog `--check` and its 24 generator tests.
- Audio bank `check`; bank v9 builds with every v8 clip byte-identical.

New tests:
- An M870 blast in the harness is one `ShotAccepted` with an impact and damage event per pellet.
- Shell-by-shell reload takes 3 × 28 ticks for 3 shells, and a trigger press interrupts it.
- The new perks scale only their fields and respect the caps; identity modifiers leave every gun bit-identical.
- Every rank-count mirror agrees.

Unity on commit `9c2e1bd`: EditMode PASS, including the icon golden mirror and the first compile of the changed `TacticalUi`, `ProductSessionView` and `ProductShellHost` (`m0-foundation/9c2e1bd…/tests-editmode-20261119T083614512Z-eb4bb0e1`); PlayMode PASS (`tests-playmode-20261119T084022712Z-f9cb02a7`).

**Pending / NotClaimed:** native weapon-package republish (`Compile-GameContent.ps1 -Native`), client build and installer; the owner's look at the 30 insignia and the Career page at 720p–1080p, and perk balance.

## Delivery 0.3.24

Owner requested a release and installer after the map realism change (2026-11-18). Clean binary/content source **`53cce2682e3b5f0b3bf1bbfea11b0c95a14cc116`** adds to 0.3.23 [ADR-115](../../decisions.md#adr-115--accepted-open-reflex-collimator-with-a-clear-glass-pane) (open reflex collimator with a clear glass pane) and [ADR-116](../../decisions.md#adr-116--accepted-realistic-map-colour-texture-and-shadows-materialnoise-120) (realistic map colour, texture and shadows: material.noise 1.2.0, corrected accent paint, warmer light, later fog, +10 saturation, soft Low shadows).

Windows installer **0.3.24**, **91,233,343 bytes**, SHA256 **`ad6f69d639a0ea29dcb50880299c98aafcf279bfed1c1356abf9e9d4427ea270`**. Delivery copy: `Artifacts/deliveries/Shooter-Setup-0.3.24.exe`, with hash sidecar and `installer-report-0.3.24.json`. Stable AppId `B01E0F69-2123-4D91-AB59-88864A944E39` is unchanged, and the build ran with the 0.3.23 report as the previous release. Unity 6000.3.28f1 / 8f082d2fe476, IL2CPP.

All paths below are beneath `Artifacts/`; commit roots use the full source hash above.

| Check | Actual result / retained run |
|---|---|
| Pure lanes and Unity EditMode/PlayMode | PASS on the working tree immediately before commit `53cce26` (same content); see the ADR-116 entry above. EditMode 94/94, PlayMode 30/30. Not rerun on the commit itself. |
| Clean Client | PASS, clean tree, `m0-foundation/53cce26…/build-client-20261118T221603958Z-1c575f56/`. |
| Native packages | **12**, `nativeUnityNavBake=PASS`, `-Native -Force`. `m8-runtime-composition/53cce26…/compile-gamecontent-20261118T221810359Z-ff931e21/`. |
| Release smoke | PASS, `m0-foundation/53cce26…/smoke-client-20261118T222112445Z-4e88bf89/`; boot/shutdown only. |
| Package | PASS, native navigation (`-MapCacheRoot Artifacts/map-packages-native -RequireNativeNav`), **1175 inventory files**, extraction and corrupt-content rehearsal PASS; previous-pair rehearsal SkippedNoPrevious. `m11-playable-release/53cce26…/package-20261118T222120583Z-9d2b7258/`. |
| Installer | PASS, `workspaceDirty=false`, package validation PASS; `m11-playable-release/53cce26…/installer-20261118T222153148Z-e9db3772/`. |

Source hash `e85d0fb36b76418188fd0a08e9a3e38d3f74212210b575893e756203c49cc165`; toolchain hash `a8331fe2bc5b4293773762d829dc293c8aa5185024bd1a771543ac4eda840500`.

**Pending / NotClaimed:**
- actual 0.3.24 installation and upgrade;
- owner play checks: map colour, accents and shadows on all three maps at Low and High; the collimator glass in ADS and third person;
- the Low benchmark on the 4600H with the new soft Low shadows (GPU p95 ≤ 27 ms);
- everything still pending from 0.3.23.

Building the installer does not close these gates.

## Delivery 0.3.23

Owner requested an installer once the navigation fix was done (2026-11-18). Clean binary/content source **`1d6c2cc5f424fb9f8e3fe6b827c320289839505d`** adds to 0.3.22 [ADR-114](../../decisions.md#adr-114--accepted-corner-bob-motor-fix-nav-bake-that-respects-walls-and-a-tabbed-career-page):
- bots no longer walk into walls: a wall-respecting native bake, the `NavCollisionAudit` publishing gate, a NavMesh that installs whole, and a wall-safe fallback and corner bend;
- the corner up-and-down motor fix;
- the tabbed Career page.

Windows installer **0.3.23**, **87,215,681 bytes**, SHA256 **`57ee07f12c11205f1b19781c39ace6c53f352cd9cd39f75c9b539d2bcc6c6c94`**. Delivery copy: `Artifacts/deliveries/Shooter-Setup-0.3.23.exe`, with hash sidecar and `installer-report-0.3.23.json`. Stable AppId `B01E0F69-2123-4D91-AB59-88864A944E39` is unchanged, and the build ran with the 0.3.22 report as the previous release. Unity 6000.3.28f1 / 8f082d2fe476, IL2CPP, Inno Setup 6.7.3.

All paths below are beneath `Artifacts/`; commit roots use the full source hash above.

| Check | Actual result / retained run |
|---|---|
| Pure lanes and Unity EditMode/PlayMode | PASS on the working tree immediately before commit `1d6c2cc` (same content); see the ADR-114 entry above. EditMode `tests-editmode-20261118T185832087Z-b2b2642b`, PlayMode 30/30 `tests-playmode-20261118T184758167Z-a62ede08`. Not rerun on the commit itself. |
| Clean Client | PASS, `sourceDirty=false`, `m0-foundation/1d6c2cc…/build-client-20261118T191120329Z-407bc55a/`. |
| Native packages | **12** Verified, `nativeUnityNavBake=PASS`, `-Native -Force`, nav collision audit clean; focused package tests **35/35**. `m8-runtime-composition/1d6c2cc…/compile-gamecontent-20261118T191754965Z-1a285f12/`. |
| Release smoke | PASS, `m0-foundation/1d6c2cc…/smoke-client-20261118T192121826Z-dcab7048/`; boot/shutdown only. |
| Package | PASS, native navigation (`-MapCacheRoot Artifacts/map-packages-native`), **1175 inventory files**, extraction and corrupt-content rehearsal PASS; previous-pair rehearsal SkippedNoPrevious. `m11-playable-release/1d6c2cc…/package-20261118T192130508Z-2bf0cc89/`. |
| Installer | PASS, `workspaceDirty=false`; `m11-playable-release/1d6c2cc…/installer-20261118T192200285Z-3ec405bd/`. |

Source hash `f3e18a86fa6fc9db8d191e98fb8e5cd16502972efb875a69dd9ac107e352cdc6`; toolchain hash `a8331fe2bc5b4293773762d829dc293c8aa5185024bd1a771543ac4eda840500`; build-content manifest `41150af53c6d7f518dd71bf59282fc28232610eb04ba1d3e9a8513ef2c34d56e`; native content closure `b177b5eed8ac349b84d27a4b4ec550605cdd2dec25aaf83df42d504626b5e380`; index `548b28e6ac5df55e7265e1355f47e372f692397e5e2a29dcfaecaa0a66494a24`; internal ZIP `a6365d84d55dc76b895de98588fef77a3dde7f067ff466a79e3f2945d32f6c6e`.

Wrapper retention pruned the 0.3.22 `23008f7` installer run folder. Its JSON report and the 0.3.22 delivery copy remain in `Artifacts/deliveries/`.

**Pending / NotClaimed:**
- actual 0.3.23 installation and upgrade;
- owner play checks: bots on all three maps (no wall-walking, no stuck bots), corners for players and bots, both Career tabs at 720p and 1080p;
- everything still pending from 0.3.22.

Building the installer does not close these gates.

## Delivery 0.3.22

Owner requested a new release/installer (2026-11-18). Clean binary/content source **`23008f7dd7c576412ced89457e305c790a615087`** adds to 0.3.21 the ADR-105 dropped weapons with G pickup, ADR-106 graphics uplift v2, ADR-107 Armory and rail-mounted sights, ADR-108 career ranks with the ADR-113 progress line and emblems, ADR-109 site-planned maps (Old Town, Harbour, rebuilt Oil Depot), ADR-110 body armor, the ADR-111 knife and grenade overhaul with audio bank v8, ADR-112 crosshair-true hits and smarter bots, and the minimap circle-mask fix. Windows installer **0.3.22**, **87,111,644 bytes**, SHA256 **`7e80a351644d8bd07a1526497441451c40bb9f45b7fca54e237d7594d6f84ada`**. Delivery copy: `Artifacts/deliveries/Shooter-Setup-0.3.22.exe`, with hash sidecar and `installer-report-0.3.22.json`. Stable AppId `B01E0F69-2123-4D91-AB59-88864A944E39` is unchanged; monotonic check against the 0.3.21 report PASS. Unity 6000.3.28f1 / 8f082d2fe476, IL2CPP, Inno Setup 6.7.3; C0-v1 and Game-v1 identities verified by the wrappers.

All paths below are beneath `Artifacts/`; commit roots use the full source hash above.

| Check | Actual result / retained run |
|---|---|
| Pure lanes and Unity EditMode/PlayMode | **Not rerun at `23008f7` for this delivery.** The last recorded runs are the per-feature working-tree checks in the ADR sections above; a full lane pass on this exact source is Pending. |
| Clean Client | PASS, `sourceDirty=false`, `m0-foundation/23008f7…/build-client-20261118T172409900Z-97e0c6ac/`. |
| Native packages | **12 PASS**, `nativeUnityNavBake=PASS`, `-Native -Force`; focused package tests **35/35**. `m8-runtime-composition/23008f7…/compile-gamecontent-20261118T173019537Z-4c499255/`. |
| Release smoke | PASS, `m0-foundation/23008f7…/smoke-client-20261118T173329604Z-5f721914/`; boot/shutdown only. |
| Package | PASS, native navigation required (`-MapCacheRoot Artifacts/map-packages-native`), **1175 inventory files**, extraction and corrupt-content rehearsal PASS; previous-pair rehearsal SkippedNoPrevious. `m11-playable-release/23008f7…/package-20261118T173345792Z-b59e4d50/`. |
| Installer | PASS, `workspaceDirty=false`; `m11-playable-release/23008f7…/installer-20261118T173425145Z-844fc80f/`. |

Source hash `39c3735a033cd024dc15991b08b9104b87172b17ded3ffa7ef51ff22a71877f1`; toolchain hash `a8331fe2bc5b4293773762d829dc293c8aa5185024bd1a771543ac4eda840500`; build-content manifest `9f8b6c643e8a16f40ede775caf29d5090387081c7dec1ae5c0ee057e99d9af98`; native content closure `56be862a964a68b1868dc36d6f1843198f9c0368ad17bbee92aa16c5291a3e27`; index `7f81d7991cb659e11d9a5773265c04599a71d9f281732f754098122e6420e304`; internal ZIP `a9f6616bbad278a04c18e340fe55a145d26fbe2cdbe7e3e7a26e3a6206f6c056`.

Wrapper retention pruned the 0.3.21 `01677bc` build, smoke, package and installer run folders; their JSON reports remain under `Artifacts/reports/`, and the 0.3.21 delivery copy and report in `Artifacts/deliveries/` are preserved.

**Post-installer cleanup:** dry run reviewed, then `Tools/Clean-Artifacts.ps1 -Apply -IncludeBuildCaches` freed about 0.09 GB, zero failures, preserving cited/recent evidence; report `workspace-cleanup/20261118T173617247Z/cleanup-report.json`. With owner approval, after confirming no Unity editor was running and that the exact target was ignored and within this repository, removed regenerable `UnityProject/Library` (**5,068,517,811 bytes**); report `deliveries/cleanup-0.3.22-library.json`. Source, `.local` pinned tools, content caches, current evidence and delivery installers are preserved. Next Unity launch will regenerate Library; no post-cleanup Unity import is claimed.

**Pending / NotClaimed:** full pure and Unity lanes on `23008f7`, actual 0.3.22 installation/upgrade/settings and career/armory file preservation, in-game check of ADR-105–113 (pickup, new guns/gloves/soldiers/surfaces, Armory sights, Career page and ranks, the three rebuilt maps, armor, knife and grenade, hit registration and bot behaviour), the ADR-103/104 and earlier items still unchecked, formal T071 gameplay, named audio/visual/device reviews, provisional ADR-096 cue replacements, reference benchmarks/soaks and REL/VD acceptance. P05 named visual acceptance remains FAIL pending review. Networking and Dedicated Server build are Parked (offline scope). Building the installer does not close these gates.

## Delivery 0.3.21

Owner requested a new release/installer (2026-11-18). Clean binary/content source **`01677bc8f74508b7121d7ed5c2b90b179cbdb39c`** adds to 0.3.20 the ADR-103 graphics quality uplift (optical scope lens camera, per-tier MSAA/FXAA, Balanced/High shadow, anisotropy and fog budgets, wall-trim/cover flicker fixes, damage feedback v2), the 0.3.20 playtest fixes (translucent live Tab scoreboard, scrolling 15v15 debrief, no in-game squad list, pink-weapon material rebind and foot-IK fallback, scoped muzzle flash and FX pool eviction, reload lowers ADS) and the ADR-104 circular heading-up minimap with ring compass. Windows installer **0.3.21**, **66,435,477 bytes**, SHA256 **`b650b10dd0bc0e49cd37b6988ae09dde0dd3091c1b96772fa71b84a9c7adde6f`**. Delivery copy: `Artifacts/deliveries/Shooter-Setup-0.3.21.exe`, with hash sidecar and `installer-report-0.3.21.json`. Stable AppId `B01E0F69-2123-4D91-AB59-88864A944E39` is unchanged; monotonic check against the 0.3.20 report PASS. Unity 6000.3.28f1 / 8f082d2fe476, IL2CPP, Inno Setup 6.7.3; C0-v1 and Game-v1 unchanged.

All paths below are beneath `Artifacts/`; commit roots use the full source hash above.

| Check | Actual result / retained run |
|---|---|
| Contracts | **79/79 PASS**, `m0-foundation/01677bc…/20261117T225703138Z-b110fa6b/`. |
| Generation | **544/544 PASS**, `m1-procedural-feasibility/01677bc…/20261117T225716656Z-734406a0/`. |
| Game / Simulation | **106/106** and **500/500 PASS**, `m8-runtime-composition/01677bc…/20261117T225919461Z-256068ab/` and `m2-combat-harness/01677bc…/20261117T225958990Z-743ad79a/`. |
| Maps and verifiers | Maps **57/57 PASS**, `m8-runtime-composition/01677bc…/test-maps-20261117T230016996Z-6af890e8/`; source provenance, fixtures, docs and contract-lock verifiers PASS. |
| Unity | EditMode **91/91**, `m0-foundation/01677bc…/tests-editmode-20261117T230221127Z-1d7abb95/`; PlayMode **21/21**, `tests-playmode-20261117T230450031Z-8c7e866c/` in the same root. |
| Clean Client | PASS, `sourceDirty=false`, `m0-foundation/01677bc…/build-client-20261117T230554871Z-225e3e6e/`. |
| Native packages | **12 PASS**, `nativeUnityNavBake=PASS`; focused package tests **54/54**. `m8-runtime-composition/01677bc…/compile-gamecontent-20261117T230735686Z-5ebd71dd/`. |
| Release smoke | PASS, `m0-foundation/01677bc…/smoke-client-20261117T231009937Z-d4e70085/`; boot/shutdown only. |
| Package | PASS, native navigation required (`-MapCacheRoot Artifacts/map-packages-native`), **1042 inventory files**, extraction and corrupt-content rehearsal PASS; previous-pair rehearsal SkippedNoPrevious. `m11-playable-release/01677bc…/package-20261117T231018380Z-e232d4ad/`. |
| Installer | PASS, `workspaceDirty=false`; `m11-playable-release/01677bc…/installer-20261117T231048664Z-ddb3840f/`. |

Source hash `a2b72a7de293f871da52b57cacb36a29d7e8a5d2932539f7e60071346e092992`; toolchain hash `a8331fe2bc5b4293773762d829dc293c8aa5185024bd1a771543ac4eda840500`; build-content manifest `73d2c88fd069c2b0ba4273832c5da907e3c314cd24269506513373a2f9d160f4`; native content closure `23d55520e1838cd3598114899637bd5d388b0bff8e1bd3a5c4e1094d6dd5904a`; index `b5e945985ba4bd0c83ecbd34bc792e93d1ad54b57e63b8779f9e78b9bcf76cb6`; internal ZIP `5686318cc80a7b345d41e6adfa641c1bccb7d4a627a930cbad9227ad876fdb0e`.

Wrapper retention pruned the 0.3.20 `ab83755` package and installer run folders; their JSON reports remain under `Artifacts/reports/`, and the 0.3.20 delivery copy and report in `Artifacts/deliveries/` are preserved.

**Post-installer cleanup:** dry run reviewed, then `Tools/Clean-Artifacts.ps1 -Apply -IncludeBuildCaches` freed about 0.06 GB, zero failures, preserving cited/recent evidence; report `workspace-cleanup/20261117T231214682Z/cleanup-report.json`. After confirming no Unity editor was running and that the exact target was ignored, untracked and within this repository, removed regenerable `UnityProject/Library` (**5,017,951,230 bytes**); report `deliveries/cleanup-0.3.21-library.json`. Source, `.local` pinned tools, content caches, current evidence and delivery installers are preserved. Next Unity launch will regenerate Library; no post-cleanup Unity import is claimed.

**Pending / NotClaimed:** actual 0.3.21 installation/upgrade/settings preservation, in-game check of ADR-103/104, the 0.3.20 playtest fixes, the ADR-102 named guns and ADR-098–101, formal T071 gameplay, named audio/visual/device reviews, provisional ADR-096 cue replacements, reference benchmarks/soaks and REL/VD acceptance. P05 named visual acceptance remains FAIL pending review. Networking and Dedicated Server build are Parked (offline scope). Building the installer does not close these gates.

## ADR-114 — Corner bobbing, bot walls on the new maps, Career tabs — 2026-11-18

Owner: on the new maps bots run into walls and get stuck; players and bots pushing into an object's corner rise and fall for a few seconds; split career progress and statistics onto tabs and keep the progress line clear. [ADR-114](../../decisions.md#adr-114--accepted-corner-bob-motor-fix-nav-bake-that-respects-walls-and-a-tabbed-career-page)

**Implemented:** motor start-contact resolution (inset re-sweep), measured step tops, ground probe that looks past wall faces, no position lift off non-walkable contacts; PhysX start-contact test world plus corner, ledge and step tests; real-PhysX PlayMode corner test. Career page PROGRESS / STATISTICS tabs on the pure `CareerLayout` / `CareerLineLayout`, shared `TacticalUi.TabStrip`, one-line fitted labels, `-shooterUiGallery career`. Bot navigation:
- walls now cut the native bake;
- `NavCollisionAudit` blocks leaky bakes from publishing;
- the runtime NavMesh installs whole, where it used to install about 1% and leave every bot path to the wall-cutting fallback;
- the fallback snaps at most 1.5 m and only shortcuts a corner when the NavMesh says the line is clear;
- the ADR-112 corner bend is probed first;
- native packages are republished: 0 leaks, and stuck bots per 30 s of 5v5 dropped from 55/37/20 to 0/1/0.

**Checks (working tree on `32390a6`):** `Test-Simulation` 646 PASS (with `CareerLayoutTests` and the new motor tests); the new corner/ledge tests fail on the old motor (6) and pass on the new one; Unity PlayMode 25/25 PASS (`tests-playmode-20261118T181053673Z-1ca2736d`, includes the real-PhysX corner test and compiles the Career page).

**Full working tree (motor + Career + navigation, on `32390a6`):** Unity EditMode PASS (`tests-editmode-20261118T185832087Z-b2b2642b`); PlayMode 30/30 PASS (`tests-playmode-20261118T184758167Z-a62ede08`, includes the real-PhysX corner, NavMesh install and per-map bot navigation tests); `Test-Contracts` 79, `Test-Generation` 607, `Test-Game` 158, `Test-Maps` 91, `Test-Simulation` 648, `Test-SourceProvenance`, fixtures, contract lock, asmdef graph and docs PASS.

**Pending:** owner bot playtest on all three maps; owner feel check at corners in play; owner visual review of both Career tabs at 720p and 1080p; the next installer.

## ADR-113 — Career progress line, layered rank emblems and reward art — 2026-11-18

Owner: revise the career progress line, rewards and interface; icons and the whole design should look solid, like an AAA game. [ADR-113](../../decisions.md#adr-113--accepted-career-progress-line-layered-rank-emblems-and-reward-art)

**Implemented:** layered metal rank emblems (enamel plate per band, metal rim, embossed insignia, wreath for generals; embossed insignia only below 34 px); recessed segmented CP bars with a lit gain segment; `CareerRewardCatalog` icon/title/tier/detail per rank; 18 new procedural glyphs (emblem plates, wreath, five side-view sights, five perks, dog tags, crown, lock, check); reward cards colour-coded by kind with locked / next / unlocked chips; Career page rebuilt as hero band, horizontal progress line with reward cards (wheel and arrow scrolling) and perk chips plus service-record tiles; main menu and Armory badges, Armory lock tags and the debrief strip restyled. Icon atlas library golden regenerated for the appended glyphs.

**Checks (working tree on `22a91e1`):** `Test-Generation` 594 PASS, `Test-Game` 158 PASS, `Test-Simulation` 596 PASS, `Test-SourceProvenance` PASS; contract lock, fixtures, asmdef graph and docs PASS; Unity EditMode PASS (`tests-editmode-20261118T171517184Z-09984649`, compiles the presentation changes and checks the atlas golden on Mono). PlayMode, a client build and in-game screenshots were not run.

**Pending:** owner visual review of the Career page, progress line, emblems at Tab-board size and the debrief promotion strip at 1080p and 720p; the next installer.

## ADR-112 — Crosshair-true hits, rig-aligned hit volumes, smarter and smoother bots — 2026-11-18

Owner: head shots sometimes did nothing; bots stacked in one place, did not use the map, and moved and acted jerkily. Owner choices: the crosshair is the truth for hits; cover and lanes now without a content-format change; the hip crosshair shows the real spread. [ADR-112](../../decisions.md#adr-112--accepted-crosshair-true-hits-rig-aligned-hit-volumes-and-bots-that-use-map-cover-flank-and-move-smoothly)

**Root causes found:** the bullet flew from the muzzle toward whatever was behind the target (about 0.22 m off at range against open sky); the head sphere sat 0.22 m below a crouched soldier's drawn head and 0.16 m above a moving one's; drawn bodies trailed their hit volumes by up to 0.3 m; teammates silently absorbed shots. Bots: every budget-starved vision tick dropped the engagement (aim jump, strafe stop, burst cut); destinations, stimuli and searches all pulled to the same point; authored map cover was in every package but never reached the bots.

**Implemented:** eye-ray hitscan, teammates pass-through, `GameplayPoseEvaluator` v2 measured from the rig, velocity-led drawn root, spread-sized hip crosshair, F8 hitbox overlay in development builds; bot target hold through starved ticks, gliding aim error, eased direction changes, corner look-ahead, stuck fix for still shooters, authored cover with threat-relative hiding spots and low-cover peeking, engage-then-cover cycle, flank goals instead of pile-ons, team-aware destinations.

**Checks (working tree on `9f8a22c`):** `Test-Simulation` 596 PASS, `Test-Generation` 593 PASS, `Test-Game` 157 PASS, `Test-Maps` PASS, `Test-Contracts` 79 PASS, `Test-SourceProvenance` PASS; contract lock, fixtures, asmdef graph and docs PASS; Unity EditMode PASS (`tests-editmode-20261118T165241232Z-d8643cc8`, compiles the presentation changes). PlayMode, a client build and in-game checks were not run.

**Pending:** owner playtest (head shots on still, moving and crouched bots; bots spreading over lanes, using cover and flanking; smoothness) and the next installer.

## ADR-111 — Knife and grenade overhaul — 2026-11-18

Owner: knife and grenade sounds, animations, throw range, explosion and models looked and sounded cheap; hold both with one hand. Owner choices: keep the 2 s fuse, reach about half a small map, re-mix audio from sources already downloaded. [ADR-111](../../decisions.md#adr-111--accepted-knife-and-grenade-overhaul-one-handed-hold-cut-and-throw-half-map-grenade-range-sound-explosion-models)

**Implemented:**
- Grenade 28 m/s, +8° loft, gravity −24, fuse 120 ticks (about 34 m at 45°); bots solve the lob pitch and throw out to 32 m. C0 fixture `throwMmPerSecond` 28000 and its `contract-lock.json` hash refreshed (owner-approved).
- One-handed knife and grenade, no sights on either; big diagonal knife cut with blade trail and a stab hit-stop; grenade cook trajectory arc and landing ring; thrown grenade is the real prop, tumbles and bounces; third-person cut and overhand throw.
- Epic blast: flash, colour-ramped fireball, fire puffs, sparks, embers, dust ring, brighter shockwave, 5.5 s smoke column, stronger flickering light, distance-scaled shake, 3 m scorch.
- Audio bank v7 knife/grenade re-mix; layered fallback synth.
- `geometry.loadout-prop` 1.1.0 knife and grenade on ShapeKit with new blade-steel, edge-grind and grenade-paint finishes.

- Bank v8 level fix: every kind normalised on the true float peak; 66 older clips that shipped up to 5.4 dB above target (4 at full scale) are re-levelled; no clip reaches full scale now.

**Evidence:** pure lanes listed in the ADR; editor `CaptureHandling` renders under `Artifacts/adr111-preview/`. **Pending:** owner playtest (feel, range, sound, explosion) and the next installer.

## ADR-110 — Body armor — 2026-11-18

Owner: add armor, 100 points like health, that covers the body. Owner choices: torso and limbs (not the head), 50/50 split, full armor every spawn with no pickups, grenade blasts absorbed. [ADR-110](../../decisions.md#adr-110--accepted-body-armor-100-points-torso-and-limbs)

**Implemented:**
- `DamageMath.MaxArmor`, `ArmorCovers` (regions 2–6) and `SplitArmor` (armor `floor(d/2)` capped by what is left, health the rest).
- `CombatHarnessSimulation`: `Actor.Armor` set at spawn, restored by `ResetActor` and kept by `RelocateActor`. `AbsorbWithArmor` runs on direct hits and grenade blasts, and `TryGetArmor` is passed through `HarnessActorLifecycle` and `OfflineGameSession`.
- HUD: "AR" number and a five-segment bar to the right of HP (`CombatHudVisual.ArmorBlockOffset`).
- C0-v1 and Game-v1 are unchanged.
- `GameContractTests.RealHarness_Replaces_OneHundred_Lives_With_Bounded_Authority` now has a 360-tick kill window instead of 120, because armor lengthens body time-to-kill.

**Checks (working tree on `e32496d`):**
- Pure lanes:
  - `Test-Simulation`: 553 PASS (14 new armor cases).
  - `Test-Game`: 157 PASS.
  - `Test-Contracts`: 79 PASS.
- Contract lock, Game-v1 lock, asmdef graph and fixtures: PASS.
- Unity EditMode (locked editor, compiles the HUD change): 93 PASS, `tests-editmode-20261118T143742112Z-474ac754`.

**Pending:** an in-game check of the AR bar, body versus head hits and the respawn refill, and the owner's judgement of the longer body time-to-kill (torso about 6 rifle hits, limbs about 10).

## ADR-109 — Site-planned maps: Old Town, Harbour, rebuilt Oil Depot — 2026-11-18

Owner: Oil Depot is more or less good but not good enough as map design; the other two maps are garbage (random objects, enemies visible right after the respawn, a long empty space). Re-think map generation so each map is unique and imitates a real place with no random pillars or walls. Owner choices: a small town centre and a port, Oil Depot rebuilt on the new system, a few two-storey buildings. [ADR-109](../../decisions.md#adr-109--accepted-site-planned-maps-old-town-harbour-rebuilt-oil-depot); layouts in [tdm-map-layouts.md](../../features/tdm-map-layouts.md).

**Implemented (source `b4a556d`):**
- `Generation/Core/Environment/Site/`: `SiteLayout`, `SiteBuilder`, `SiteRules` (+ `SiteGrid`), `SiteDressing`, `SiteMapSvg` and the planners `environment.town.site`, `environment.harbour.site`, `environment.oil.site` 1.0.0. `CompoundPlan.Site` carries the semantic site; `ProductMapPlanner.ValidateOrThrow` adds `SiteRules` (passed identities are cached).
- `training-compound` → Old Town, `depot-yard` → Harbour (display names and loading copy); ids, seeds, recipes and the package format are unchanged. `ArenaRules` path bounds 26–52 m / 60–110 m.
- Retired: the three ADR-074 arena planners, the compound layout document and the compound/depot layout tests.
- Fixed in passing: team-2 spawn rows were quantised from the staging rectangle's south edge, giving team 2 fewer back-row candidates than team 1 for staging depths that are not a multiple of 2 m; rows now start at each team's own back wall.
- Bots: site maps' route corners are a patrol circuit through every lane point.

**Measured (pure rules, approved seeds):** Old Town path to centre 50 m / enemy 96 m, sightline 32.5 m, first contact 22.3 m, built 58 %; Harbour 50 / 100 / 35.5 / 23.9 / 54 %; Oil Depot 49 / 96 / 36.75 / 27.2 / 47 %. Zero spawn LOS, zero exposed spawn-exit apron points, zero orphan boxes on all three. Top-down review renders: `Artifacts/maps/<id>-site.svg|png`.

**Checks (source `b4a556d` working tree before commit, then clean):**
- `Test-Generation` 586 PASS, `Test-Maps` PASS, `Test-Simulation` 539 PASS, `Test-Game` PASS, `Test-Contracts` 79 PASS, `Test-SourceProvenance` PASS; registry `--check`, asmdef graph, contract lock, fixtures and docs checks PASS.
- Goldens re-frozen: `MapRegistryTests` collision/nav/gameplay roots and the AO volume hashes (tools lane and the EditMode twin).
- **Native content (clean `b4a556d`, locked editor):** `Compile-GameContent.ps1 -Native -Force` PASS, `sourceDirty=false`, all 12 packages `unity-ai-navigation-2.0.0;pinned-physx-collision-bake`. Gameplay package roots: Old Town `4be971e6…`, Harbour `2521db15…`, Oil Depot `7439686b…` (previously compound `d15c01d7…`, depot `50229906…`, oil `5a77763e…` at ADR-074). Evidence: `Artifacts/m8-runtime-composition/b4a556d…/compile-gamecontent-20261118T140653184Z-82da3e23/`.

- **Unity EditMode (locked editor, clean `b4a556d`):** PASS, including the AO volume EditMode twin. Evidence: `Artifacts/m0-foundation/b4a556d…/tests-editmode-20261118T141128891Z-b33a0d6e/`.

**Pending:** Unity PlayMode, client build and the next installer; owner playtest of all three maps at 5v5–15v15 (first contact, spawn pressure, bot routing on the new topologies, upper floors and the pipe bridge) and the look review of the new dressing. Rules prove geometry only. Does not close FIX/SET/REL/P05/VD exits.

## ADR-106 graphics uplift v2 — 2026-11-18

Owner report at 1080p High (low GPU load, 60+ FPS): over-sharpened map textures, puppet-like hands and bots, weapons that look like boxes. Implemented [ADR-106](../../decisions.md#adr-106--accepted-kernel-built-weapons-gloves-soldiers-and-structured-map-surfaces): `ShapeKit` modelling kernel; geometry.weapon 1.3.0 profile-built guns; one-piece gloves with blended knuckles; soldier.loft 1.1.0 kit with distance LOD; material.noise 1.1.0 map surfaces (4 m tile, 256/512 px, Toksvig mips) with softer shader detail and bump; HDR grading, 200 m decals, 256 px probe and flash lights. Settings regenerated with `ShooterPostProcessingBuild.Configure` and `ShooterBuild.WriteSettingsProvenance`; feature-content-lock refrozen.

Checks on the working tree over `e994a70` (all PASS): Contracts 79/79 (`m0-foundation/e994a70…/20261118T095951991Z-67dc5dfd`), Generation 557/557 (`m1-procedural-feasibility/e994a70…/20261118T100012761Z-d524d38e`), Simulation 507/507 (`m2-combat-harness/e994a70…/20261118T100253000Z-b542d8d7`), Game 113/113, Maps 16+57, source provenance, feature schemas, fixtures, docs and lock verifiers; Unity EditMode (`tests-editmode-20261118T100702637Z-8eeb247a`) and PlayMode (`tests-playmode-20261118T101011650Z-8ce2ef74`). Offline renders (old vs new guns, gloves, soldier) under `Artifacts/adr106-preview/`.

**Pending / NotClaimed:** native content republish, client build and installer (owner deferred: more features before the next release), in-game look review at 1080p High, High benchmark and Low 720p re-benchmark.

## ADR-107 Armory and reusable sights (T099) — 2026-11-18

Owner request: add a collimator sight, make the M16 sight reusable, and add an Armory main-menu page where the player picks a gun per slot and a sight per gun; bots stay random. Implemented [ADR-107](../../decisions.md#adr-107--accepted-armory-loadouts-and-reusable-rail-mounted-sights): geometry.weapon 1.4.0 bare-rail primaries, rail-mounted sight meshes (irons, new collimator, the M16 2x prism, 4x, 8x) on every primary per the owner's matrix, collimator ADS with a lit dot, an Armory page saved to `shooter-armory.json`, the human's loadout pinned to every life, and random sights for bots. Feature-content-lock refrozen; no C0 or Game-v1 change.

Checks on the working tree over `cb3b819` (all PASS): Contracts 79/79 (`m0-foundation/cb3b819…/20261118T113820172Z-0040b17f`), Simulation 524/524 (`m2-combat-harness/cb3b819…/20261118T113837811Z-734dc067`), Game 125/125 (`m8-runtime-composition/cb3b819…/20261118T113856496Z-7b088d7d`), Maps 17+57 (`test-maps-20261118T113951457Z-fb05e8c0`), Generation 601/601 (`m1-procedural-feasibility/cb3b819…/20261118T114212434Z-8e0a4690`), source provenance, feature schemas, weapon-catalog generator and its tests, fixtures, docs and lock verifiers; Unity EditMode (`tests-editmode-20261118T113245762Z-3153e505`) and PlayMode (`tests-playmode-20261118T113710909Z-e98d33a1`).

**Pending / NotClaimed:** weapon package republish, client build and installer; in-game review of each sight on each primary (placement, collimator dot, ADS framing) and of the Armory page.

## ADR-108 career ranks and service record (T100) — 2026-11-18

Owner request: a lightweight local statistic and career progress through military ranks earned from match score, where each rank opens a gun, a sight or a gun buff; the player starts on the default gun without extra sights; every rank has a unique icon shown in all scoreboards and on the Armory page. Owner choices: seeded cosmetic bot ranks, global small buffs (human only), a new Career page. Implemented [ADR-108](../../decisions.md#adr-108--accepted-career-ranks-unlocks-buffs-and-local-service-record): 20-rank ladder on `1000·(n²−1)` CP, `shooter-career.json` service record, Armory locks (M16 on irons + G17 to start), `WeaponModifiers` buffs pinned to the human, 20 procedural rank insignia (icon atlas golden updated), insignia on the Tab board and debrief tables, Career page, main-menu and Armory rank badge, debrief CP strip with promotions. No C0, Game-v1, content-format or feature-content change.

Checks on the working tree over `bc3bd29` (all PASS): Contracts 79/79 (`m0-foundation/bc3bd29…/20261118T121351960Z-7fe4276f`), Generation 601/601 (`m1-procedural-feasibility/bc3bd29…/20261118T121409599Z-bc11ee82`), Simulation 539/539 (`m2-combat-harness/bc3bd29…/20261118T121646881Z-22859f49`), Game 157/157 (`m8-runtime-composition/bc3bd29…/20261118T121706475Z-7a9a2e56`), Maps 18+57, source provenance, fixtures, docs, asmdef graph, C0 and Game-v1 lock verifiers; Unity EditMode (`tests-editmode-20261118T120630656Z-d41c1ede`) and PlayMode (`tests-playmode-20261118T121357698Z-46ec9ff3`).

**Pending / NotClaimed:** client build and installer; in-game review of the Career page layout, insignia legibility at 1080p in the Tab board and debrief, the debrief CP strip and promotion line, Armory lock rows, and buff feel (reload, recoil, ADS spread, equip, spare magazines). Balance of the CP scale needs real match scores.

## ADR-115 open reflex collimator — 2026-11-18

Owner report: the collimator showed a black disc around the dot instead of a see-through lens; the owner asked for an open reflex shape (low base, rounded-rectangle window). Implemented [ADR-115](../../decisions.md#adr-115--accepted-open-reflex-collimator-with-a-clear-glass-pane): new collimator geometry (`geometry.weapon-sight` 1.1.0), weapon material slot 11 with the transparent `Shooter/SightGlass` shader, and a test that the eye line crosses only glass.

Checks on the working tree over `27406b8`: Generation 611/611 PASS (`m1-procedural-feasibility/27406b8…/20261118T212028424Z-448669ba`, after the owner-approved feature-content-lock refreeze of the three changed sources), Simulation 648/648 PASS (`m2-combat-harness/27406b8…/20261118T210424924Z-62cb6da4`), source provenance PASS after `ShooterBuild.WriteSettingsProvenance` (the shader imports and the project compiles in the locked editor), Unity EditMode PASS (`m0-foundation/27406b8…/tests-editmode-20261118T210637855Z-5e3126eb`). An offline flat-shaded render of the AR collimator LOD0 confirmed the shape and the open window.

**Pending / NotClaimed:** weapon package republish, client build and installer; in-game review of the glass look (tint, rim, sheen) and the frame in ADS and in third person on all four rails.

## ADR-116 map realism — 2026-11-18

Owner report: every map reads almost grey. Implemented [ADR-116](../../decisions.md#adr-116--accepted-realistic-map-colour-texture-and-shadows-materialnoise-120): material.noise 1.2.0 realistic per-role albedo (warm concrete with panel variation, ochre plaster with brick spalls, chipped painted steel, galvanized and rusted sheet, aggregate asphalt, mixed gravel); presentation tints near 1; accent tints relative to the plane's mean albedo (tank white and safety yellow now read correctly); hue drift and rain streaks in `MapSurface.shader`; brighter warm sun, later fog, +10 saturation on every tier; soft 50 m / 2048 px Low shadows and stronger Balanced/High SSAO.

Checks on the working tree over `6787ff1`: Generation 618/618 PASS (`m1-procedural-feasibility/6787ff1…/20261118T213911684Z-915b3107`, after the owner-approved feature-content-lock refreeze adding material.noise 1.2.0), Simulation 648/648 PASS, Game PASS, Maps 91/91 PASS, source provenance PASS, feature registry, asmdef graph and fixtures PASS. Settings regenerated in the locked editor through `ShooterBuild.InitializeFoundation` and `ShooterPostProcessingBuild.Configure` (only the Low shadow fields, the Balanced/High SSAO intensity and provenance changed). Unity EditMode 94/94 PASS (`m0-foundation/6787ff1…/tests-editmode-20261118T214841424Z-3b0b2753`), PlayMode 30/30 PASS (`tests-playmode-20261118T215148475Z-c751df49`). Native map content republished (`m8-runtime-composition/6787ff1…/compile-gamecontent-20261118T215340924Z-16cfa4f1`).

**Pending / NotClaimed:** client build and installer, the owner's in-game review on all three maps at Low and High, and the Low benchmark on the 4600H (GPU p95 ≤ 27 ms with the new Low shadows).

## Delivery 0.3.20

Owner requested a new release/installer (2026-11-17). Clean binary/content source **`ab83755347325057ba804b7021d739832a7a1e54`** adds to 0.3.19 the ADR-102 named arsenal (seven named guns, `geometry.weapon` 1.2.0, burst fire, range falloff, weapon move speed, random spawn loadouts, per-gun handling/flash/report, combat bank v6), the muzzle-flash flipbook/anchor fix and ADR-101 5/8/10/15 team sizes. Windows installer **0.3.20**, **66,395,468 bytes**, SHA256 **`53177431f5dae92cabbdb20507ad56cfba7b0ea0c06775332125ab4e12b9270f`**. Delivery copy: `Artifacts/deliveries/Shooter-Setup-0.3.20.exe`, with hash sidecar and `installer-report-0.3.20.json`. Stable AppId `B01E0F69-2123-4D91-AB59-88864A944E39` is unchanged; monotonic check against the 0.3.19 report PASS. Unity 6000.3.28f1 / 8f082d2fe476, IL2CPP, Inno Setup 6.7.3; C0-v1 and Game-v1 unchanged.

All paths below are beneath `Artifacts/`; commit roots use the full source hash above.

| Check | Actual result / retained run |
|---|---|
| Contracts | **79/79 PASS**, `m0-foundation/ab83755…/20261117T182857084Z-f00f67de/`. |
| Generation | **544/544 PASS**, `m1-procedural-feasibility/ab83755…/20261117T182913051Z-c92efdcd/`. |
| Game / Simulation | **106/106** and **468/468 PASS**, `m8-runtime-composition/ab83755…/20261117T183114199Z-47c91eeb/` and `m2-combat-harness/ab83755…/20261117T183155363Z-c867a5fc/`. |
| Unity | EditMode **88/88**, `m0-foundation/ab83755…/tests-editmode-20261117T183234392Z-84afc340/`; PlayMode **21/21**, `tests-playmode-20261117T183455108Z-513fb680/` in the same root. |
| Clean Client | PASS, `sourceDirty=false`, `m0-foundation/ab83755…/build-client-20261117T183554090Z-9f3302e8/`. |
| Native packages | **12 PASS**, `nativeUnityNavBake=PASS`; focused package tests **54/54**. `m8-runtime-composition/ab83755…/compile-gamecontent-20261117T183620382Z-82d92091/`. |
| Release smoke | PASS, `m0-foundation/ab83755…/smoke-client-20261117T183858328Z-85317d81/`; boot/shutdown only. |
| Package | PASS, native navigation required, **1042 inventory files**, extraction and corrupt-content rehearsal PASS; previous-pair rehearsal SkippedNoPrevious (no previous package directory supplied). `m11-playable-release/ab83755…/package-20261117T183910934Z-50ffd632/`. |
| Installer | PASS, `workspaceDirty=false`; `m11-playable-release/ab83755…/installer-20261117T183941428Z-298c39fd/`. |

Source hash `4bdfec2c74503559a8cef3b40330ad07d915028e4aba18ba339ea1f7cde9d33a`; toolchain hash `a8331fe2bc5b4293773762d829dc293c8aa5185024bd1a771543ac4eda840500`; build-content manifest `7862f5efb3bd7b5836c48b5cf1efce223fa6ba774b94683280b94197f4abd3c6`; native content closure `a82fc0b1533e1c9823e7e5011ef5978c9be1e81bfd4ba3ca2840d3a41f7e240f`; index `ee3c0b0af644b8d953e5abd9c3b7b27d6a4bee6f812548c6bf1729e9be3c154e`; internal ZIP `a2ba7f069c1ba40a71915e358e34a153413a839206a618a743b57730f5cf9b99`.

Wrapper retention pruned the 0.3.19 `3c29b39` package and installer run folders; their JSON reports remain under `Artifacts/reports/`, and the 0.3.19 delivery copy and report in `Artifacts/deliveries/` are preserved.

**Post-installer cleanup:** dry run reviewed, then `Tools/Clean-Artifacts.ps1 -Apply -IncludeBuildCaches` freed about 0.07 GB, zero failures, preserving cited/recent evidence; report `workspace-cleanup/20261117T184202476Z/cleanup-report.json`. After confirming no Unity editor was running and that the exact target was ignored, untracked and within this repository, removed regenerable `UnityProject/Library` (**5,034,982,144 bytes**); report `deliveries/cleanup-0.3.20-library.json`. Source, `.local` pinned tools, content caches, current evidence and delivery installers are preserved. Next Unity launch will regenerate Library; no post-cleanup Unity import is claimed.

**Pending / NotClaimed:** actual 0.3.20 installation/upgrade/settings preservation, in-game check of the ADR-102 named guns and ADR-098–101, formal T071 gameplay, named audio/visual/device reviews, provisional ADR-096 cue replacements, reference benchmarks/soaks and REL/VD acceptance. P05 named visual acceptance remains FAIL pending review. Networking and Dedicated Server build are Parked (offline scope). Building the installer does not close these gates.

## Delivery 0.3.19

Owner requested a new version/installer containing the changes committed since 0.3.18 (2026-11-17). Clean binary/content source **`3c29b39d0b4a068064a4f44a4441bf3dc513fea1`** includes the six 0.3.18 playtest fixes with ADR-097, ADR-098 recoil presentation, ADR-099 hand/weapon choreography and ADR-100 bot motion. Windows installer **0.3.19**, **62,128,142 bytes**, SHA256 **`f2d6f272718297df3afc5e3d9ed9f9b021fe6bc2121e414ce10e640e668e83cb`**. Delivery copy: `Artifacts/deliveries/Shooter-Setup-0.3.19.exe`, with hash sidecar and `installer-report-0.3.19.json`. Stable AppId `B01E0F69-2123-4D91-AB59-88864A944E39` is unchanged; monotonic check against the 0.3.18 report PASS. Unity 6000.3.28f1 / 8f082d2fe476, IL2CPP, Inno Setup 6.7.3; C0-v1 and Game-v1 unchanged.

**Test fix before delivery:** the first PlayMode run on `21bee40` failed 20/21. `MenuStagingLifetimeTests.DestroyingPresentationReleasesCameraOwnedHandsAndWeaponRoot` expected 5 first-person meshes but found 6. ADR-099 intentionally adds a hidden "FP fresh magazine" child that reuses the packaged magazine mesh, and ADR-099 was committed with EditMode only. Commit `3c29b39` updates the expectation to 6 with an ADR-099 comment; no product code changed.

All paths below are beneath `Artifacts/`; commit roots use the full source hash above.

| Check | Actual result / retained run |
|---|---|
| Contracts | **79/79 PASS**, `m0-foundation/3c29b39…/20261117T140656966Z-d4e8bb1c/`. |
| Generation | **526/526 PASS**, `m1-procedural-feasibility/3c29b39…/20261117T140710008Z-b4359f2b/`. |
| Game / Simulation | **103/103** and **443/443 PASS**, `m8-runtime-composition/3c29b39…/20261117T140857569Z-1c74a6ab/` and `m2-combat-harness/3c29b39…/20261117T140935212Z-03720df0/`. |
| Unity | EditMode **88/88**, `m0-foundation/3c29b39…/tests-editmode-20261117T140955133Z-91082daa/`; PlayMode **21/21**, `tests-playmode-20261117T141152111Z-24dbb2d1/` in the same root. |
| Clean Client | PASS, `sourceDirty=false`, `m0-foundation/3c29b39…/build-client-20261117T141250765Z-9f80229e/`. |
| Native packages | **12 PASS**, `nativeUnityNavBake=PASS`; focused package tests **54/54**. `m8-runtime-composition/3c29b39…/compile-gamecontent-20261117T141503862Z-7011e2f1/`. |
| Release smoke | PASS, `m0-foundation/3c29b39…/smoke-client-20261117T141722691Z-46113000/`; boot/shutdown only. |
| Package | PASS, native navigation required, **966 inventory files**, extraction and corrupt-content rehearsal PASS; previous-pair rehearsal SkippedNoPrevious (no previous package directory supplied). `m11-playable-release/3c29b39…/package-20261117T141749852Z-eac99c43/`. |
| Installer | PASS, `workspaceDirty=false`; `m11-playable-release/3c29b39…/installer-20261117T141814501Z-20ff3215/`. |

Source hash `54ae9c6dc905751bbff547d9201f9a1c7292fb9b5c00e31897660ef1536ca9a4`; toolchain hash `a8331fe2bc5b4293773762d829dc293c8aa5185024bd1a771543ac4eda840500`; build-content manifest `c97c470544a923aed96f84e30c2a475d63765808c237fd84cd7c8cf498961247`; native content closure `d296ce45194461345719de76055b09c5c9de065fca58c54ca9a17428cc40d4b6`; index `ce7105ca6a61a7a135e0fbebf5c2452a64e7a0154fe0e906d61d358bf669bb1c`; internal ZIP `8cfc69fd5cf05d8df17c8f137dbf14be914a5419267334edf6510699e7c76696`.

The first packaging attempt failed `RequireNativeNav` because it read the default pure cache; rerun with `-MapCacheRoot Artifacts/map-packages-native` PASS. Wrapper retention pruned the 0.3.18 `cbf12e5` PlayMode, package and installer run folders; their JSON reports remain under `Artifacts/reports/`, and the 0.3.18 delivery copy and report in `Artifacts/deliveries/` are preserved.

**Pending / NotClaimed:** actual 0.3.19 installation/upgrade/settings preservation, in-game feel check of ADR-098–100, formal T071 gameplay, named audio/visual/device reviews, provisional ADR-096 cue replacements, reference benchmarks/soaks and REL/VD acceptance. P05 named visual acceptance remains FAIL pending review. Networking and Dedicated Server build are Parked (offline scope). Building the installer does not close these gates.

## Delivery 0.3.18

Owner requested a new version/installer containing the committed changes, followed by project disk cleanup (2026-11-17). Clean binary/content source **`cbf12e5f8cdc3263c0d38ddc595c9c7d0fc7136b`** includes ADR-087–095 visual integration and ADR-096 audio/music/UI sound. Windows installer **0.3.18**, **62,149,268 bytes**, SHA256 **`941670d575ae0aa7178fd0825fc7db24e0b3705a0ca10cd59d971f866c42489f`**. Delivery copy: `Artifacts/deliveries/Shooter-Setup-0.3.18.exe`, with hash sidecar and `installer-report-0.3.18.json`. The delivery copy was independently rehashed before and after cleanup. Stable AppId `B01E0F69-2123-4D91-AB59-88864A944E39` is unchanged; monotonic check against the preserved 0.3.17 report PASS. Unity 6000.3.28f1 / 8f082d2fe476, IL2CPP, Inno Setup 6.7.3; C0-v1 and Game-v1 unchanged.

All paths below are beneath `Artifacts/`; commit roots use the full source hash above.

| Check | Actual result / retained run |
|---|---|
| Contracts | **79/79 PASS**, `m0-foundation/cbf12e5…/20261117T093944374Z-73e49754/`. |
| Generation | **517/517 PASS**, `m1-procedural-feasibility/cbf12e5…/20261117T094009415Z-7e5ca203/`. |
| Game / Simulation | **100/100** and **390/390 PASS**, `m8-runtime-composition/cbf12e5…/20261117T094235264Z-df9af860/` and `m2-combat-harness/cbf12e5…/20261117T094330925Z-630f7e48/`. Offline advisory lookup remains PendingNetwork. |
| Unity | EditMode **87/87**, `m0-foundation/cbf12e5…/tests-editmode-20261117T094010157Z-9523bd33/`; PlayMode **21/21**, `tests-playmode-20261117T094257166Z-8ab38a37/` in the same root. |
| Clean Client | PASS, `sourceDirty=false`, `m0-foundation/cbf12e5…/build-client-20261117T094423319Z-aa2d49a6/`. |
| Native packages | **12 PASS**, `sourceDirty=false`, `nativeUnityNavBake=PASS`; non-navigation byte-identity guard PASS; focused package tests **54/54**. `m8-runtime-composition/cbf12e5…/compile-gamecontent-20261117T094529495Z-a36a864a/`. |
| Release smoke | PASS, `m0-foundation/cbf12e5…/smoke-client-20261117T094804779Z-696c87db/`; boot/shutdown only. |
| Package | PASS, native navigation required, **966 inventory files**, extraction/corrupt-content/previous-pair rehearsal PASS; `m11-playable-release/cbf12e5…/package-20261117T094837573Z-090ef37b/`. Previous-pair identity/artifact rehearsal is not an installed rollback test. |
| Installer | PASS, `workspaceDirty=false`; `m11-playable-release/cbf12e5…/installer-20261117T094908942Z-c244dc72/`. |
| Provenance / specification | Source provenance **972 entries / 486 GUIDs**, fixture **35 assertions**, documentation verification PASS. These are separate from game acceptance. |

Source hash `a6be203ef00fe1351458850be7e82d74a7eb37a7d00c790b67e7b393b5ddb556`; toolchain hash `a8331fe2bc5b4293773762d829dc293c8aa5185024bd1a771543ac4eda840500`; build-content manifest `563d0cdae816c9d9a21cabd464d0f373031c6e3fcc1120b96fb88b5a9e620933`; native content closure `d296ce45194461345719de76055b09c5c9de065fca58c54ca9a17428cc40d4b6`; index `ce7105ca6a61a7a135e0fbebf5c2452a64e7a0154fe0e906d61d358bf669bb1c`; internal ZIP `f79d33e659e68bb606494218ca7bd2ee8c31b3a5b494f35dad17624c75db1c2e`.

Initial sandbox attempts failed: Contracts restore exited 1 without a diagnostic error; Unity exited -536870911. The single-node restore diagnostic succeeded; the standard wrappers then passed outside the sandbox. Initial Contracts evidence remains at `m0-foundation/cbf12e5…/20261117T093810346Z-c06e401a/`; failed Unity summary is retained by the existing ADR-076 policy under `reports/tests-editmode/cbf12e5…/tests-editmode-20261117T093831441Z-cfaf97ad/`. `restore-diagnostic.log` retains the single-node experiment. No test assertion or generated golden was changed.

**Post-installer cleanup:** dry run reviewed, then `Tools/Clean-Artifacts.ps1 -Apply -IncludeBuildCaches` freed **106,807,395 bytes**, zero failures, preserving cited/recent evidence; report `workspace-cleanup/20261117T095112342Z/cleanup-report.json`. After confirming no Unity editor was running and verifying the exact absolute target was ignored, untracked and within this repository, removed regenerable `UnityProject/Library` (**5,493,198,243 bytes**). Report `deliveries/cleanup-0.3.18-library.json`. Total explicit cleanup **5,600,005,638 bytes (5.22 GiB)**, additional to automatic wrapper retention. Source, `.local` pinned tools, content caches, current evidence and delivery installers are preserved. Next Unity launch will regenerate Library; no post-cleanup Unity import is claimed.

**Pending / NotClaimed:** actual 0.3.18 installation/upgrade/settings preservation, formal T071 gameplay, named audio/visual/device reviews, provisional ADR-096 cue replacements, reference benchmarks/soaks and REL/VD acceptance. P05 named visual acceptance remains FAIL pending review. Networking and Dedicated Server build are Parked (offline scope). Building the installer does not close these gates.

## Full visual roadmap integration — ADR-087 through ADR-094 — 2026-11-17

Owner assigned all remaining work in visual-roadmap. Sole integrator extended the HUD/insertion/keycaps, added `material.noise` 1.0.0, architectural weathering, visual-only layout decals, numeric map sky/LUTs, actor AO/contact shadows, `fx.flipbook` 1.0.0 and bounded particle combat presentation, plus `soldier.loft` 1.0.3 kit/camo/insignia and collision-backed cosmetic ground / weapon grip inputs. See the roadmap implementation ledger and ADR-088–094. Verified visual binding now yields between individual upload phases with cancellation/epoch checks; individual >33 ms uploads are diagnosed. Gameplay collision, navigation, spawns, weapon mechanics and C0/Game-v1 identities are preserved. Built-in ParticleSystem 1.0.0 is enabled at the existing pinned editor; no external art or new package/toolchain version.

P05 is **FAIL**. ADR-094 bounded the reopened search to three candidates / 90 minutes. Baseline clearance -0.001944 m; candidates 1/2/3 -0.055602 / -0.057712 / -0.011462 m. Eye residual falls below 0.000001 m, but D01/D03 penetration remains. The product retains the baseline pose solver; failed correction is opt-in diagnostics only with `-shooterP05Candidate`. All candidate source snapshots/residuals remain in `Artifacts/visual-design/adr-094/`; no fourth correction search or waiver is authorized.

Verification before clean source commit (parent `08eb4de`, `sourceDirty=true`): Generation **516/516** (`Artifacts/m1-procedural-feasibility/08eb4de61077097017e6968a1ff45d7777d4b8f4/20261116T230501006Z-9f42cf19`); Simulation **358/358** (`Artifacts/m2-combat-harness/08eb4de61077097017e6968a1ff45d7777d4b8f4/20261116T230741792Z-f897148c`); Game **99/99** (`Artifacts/m8-runtime-composition/08eb4de61077097017e6968a1ff45d7777d4b8f4/20261116T230803320Z-477c82b2`); EditMode **87/87** (`Artifacts/m0-foundation/08eb4de61077097017e6968a1ff45d7777d4b8f4/tests-editmode-20261116T230522038Z-32241b6f`); PlayMode **21/21** (`tests-playmode-20261116T230816587Z-ce6eebd3`, same root). Source provenance **962 entries / 481 GUIDs**, asmdef graph, frozen locks, source map generator **7**, weapon generator **22**, fixtures **35 assertions**, feature schemas **26 cases** and content schemas **9 cases** PASS. Offline SDK restore disables network advisory lookup (PendingNetwork).

Cross-runtime byte goldens cover all eight noise roles at both sizes, decal atlas, all registered sky/grade presets, all five FX at both sizes and the new soldier/insignia bundle. Soldier 1.0.3 initially exposed float differences in normals/UV/tangents; explicit radius/output canonicalisation and double frame arithmetic resolve them. Final paired aggregate SHA256 `a87c5bfba331b2a0213fbe820b4787457561f9700772a8cb468d4079694cb7a8`; raw focused experiments and matching payloads retained in `Artifacts/visual-roadmap-work/`. Legacy 1.0.2 path/goldens remain intact. Initial generation failures (incomplete mips / High resolution validation) are retained there; earlier Unity failure summaries are in `Artifacts/reports/tests-editmode/` after the existing ADR-076 wrapper retention policy pruned superseded run payloads. No raw screenshot evidence is claimed from those runs.

Clean Client/native-content/package/installer identities and release-player diagnostics are recorded in the following delivery entry when available. Installed upgrade, 100%/150% UI and reduced-motion/flash review, named visual review, reference 720p/thermal/GPU/eight-soldier costs, manual gameplay and REL/VD acceptance remain Pending. Missing evidence is never PASS.


Final pre-build wrappers: Maps **72/72** (`Artifacts/m8-runtime-composition/08eb4de61077097017e6968a1ff45d7777d4b8f4/test-maps-20261116T230853024Z-3fffac84`, 15 Game + 57 generation cases); Contracts **79/79** (`Artifacts/m0-foundation/08eb4de61077097017e6968a1ff45d7777d4b8f4/20261116T231056623Z-e12750ea`). Documentation verification PASS: 129 Markdown pages / 1,413 local links / 192 integrity files. These are dirty-parent integration results; the following clean build is identified separately.

## ADR-093 addendum — surface impacts — 2026-11-17

Bullet impacts now distinguish concrete (grey dust and chips), metal (sparks) and dirt (brown kick-up and clods) through pure `ImpactSurfaceFx`, resolved read-only from the verified packaged collision boxes and the map's registry ground surface. Simulation **364/364** (`Artifacts/m2-combat-harness/ff105841f92da3e717339607cbca30509a6e43ab/20261117T071440472Z-257ce52b`), EditMode **87/87** (`Artifacts/m0-foundation/ff105841f92da3e717339607cbca30509a6e43ab/tests-editmode-20261117T071546961Z-1bcef835`), source provenance PASS. No Client build, player capture or owner review was run for this change; those remain Pending.


## ADR-095 structural shooting posture — 2026-11-17

The owner reopened P05 for one structural revision after reviewing the ADR-094 root cause (head-only correction toward a chest-anchored weapon). Sole integrator changed `SoldierMotion` (opt-in `ShootingPosture`, now the product default), `ProductActorPresentation` (retired `-shooterP05Candidate`), the product defect catalog/inventory identities, `SoldierClearanceTests` and the feature-content lock.

| Gate (unchanged envelope and proxy, rifle) | v5 baseline | v6 shooting posture |
|---|---|---|
| Minimum arm/body clearance | -1.944 mm | **+3.000 mm** |
| Max eye/sight-line residual | 127.0 mm | **0.000 mm** |
| Max grip error | 7.5e-8 m | 6.8e-8 m |
| Max stock error | 1.2e-7 m | 1.2e-7 m |

Search: first full-envelope measurement 07:28:42Z, stopped at 07:47Z on gate pass (bound 180 minutes). All 4,190 measured parameter sets, the harness, a source snapshot and the disposition are under `Artifacts/visual-design/adr-095/`. A dense diagnostic (33,330 poses: crouch 0/0.5/1, yaw step 22.5 degrees, pitch step 5 degrees, phase step 0.005) found 0 negative samples. During the search a harness mode briefly parsed only 7 of 11 parameters; those runs are logged with their 7-parameter strings and the final values were re-measured with the fixed harness and the pure test.

Verification (parent `c87a20f`, sourceDirty): Generation 517/517 (`Artifacts/m1-procedural-feasibility/c87a20f19d1548fd0b4550338806243712961ba9/20261117T074703654Z-62d1ec75`, sourceDirty), Simulation 364/364 (`Artifacts/m2-combat-harness/c87a20f19d1548fd0b4550338806243712961ba9/20261117T074907727Z-80572b62`), source provenance PASS (964 entries / 482 GUIDs), feature registry PASS, Unity EditMode **87/87** with the locked editor (`Artifacts/m0-foundation/c87a20f19d1548fd0b4550338806243712961ba9/tests-editmode-20261117T074936291Z-5cb53d7b`), fixtures/docs/contract lock PASS. The second Generation run on the final lock is `20261117T075059331Z-40b6a935` (517/517).

Remaining: P05 visual acceptance stays **FAIL** pending a named visual review (front/side/back/three-quarter, live near/far, both teams); the historical FAIL record is retained. Pistol sockets leave a -4.3 mm left-arm residual at reload phase 0.91 (baseline v5 with pistol sockets: -60.3 mm). Slide and death poses are outside the gate. Eight-soldier CPU on the reference laptop, client build and installer are not rerun for this change.

## ADR-096 audio overhaul (bank v5, music, UI sound) — 2026-11-17

Code landed. Presentation only, plus an additive `musicVolume` settings key:
- bank v5 cue slots and routing: weapon-family reload fitted to the reload window, knife hits, grenade pin/bounce/far blast, flybys, hit/kill confirm, dry fire, weapon switch, distant-battle bed
- `MusicDirector` + `UnityMusicOutput`: menu theme, calm/tension bed, outcome stinger, results loop, ducking
- menu hover/click/back sounds on a session-independent mixer
- Music slider

Engine modules `unitywebrequest`/`unitywebrequestaudio` were added (lock-exempt). Game-v1 lock refrozen for `GameData.cs` and the settings schema fixture.

Evidence:
- `Test-Game` 100/100 PASS
- `Test-Simulation` 389/389 PASS (15 new ADR-096 cases)
- `Test-SourceProvenance` PASS
- Unity EditMode PASS
- docs/fixtures PASS

Recordings and music landed (same day). `python Tools/build_audio_bank.py build` rendered:
- `combat-audio-bank-v5-stereo`: 116 clips. Kept from v4: rifle/pistol shots, near grenade blasts, ambience and two knife swings. Everything else is new: OpenGameArt CC0 reload recordings, Free Firearm Sound Library mid-distance bursts (distant battle, far blast layer, flyby transients) and Kenney Impact/Interface/RPG Audio (CC0).
- `music-bank-v1`: 7 tracks.
  - menu: War Theme ver 2
  - calm bed: Tensions
  - tension bed: peastman Battle, looping 4.6–88.45 s
  - victory: Tread of War ending
  - defeat: War Theme ending, low-passed
  - draw: Battle final chord
  - results: The Precipice of Victory

`build_audio_bank.py check` passes, and `Shipped_repo_banks_load_every_cue_from_recordings_and_all_music_tracks` proves the C# loaders accept both banks. The audition page is `Artifacts/audio-review/index.html`.

Not done / Pending:
- Picks were made from waveform analysis without listening, so the owner listening review decides the takes.
- Provisional: flyby (built from gunshot transients plus a whoosh, no real whiz recording), defeat stinger (no dedicated somber track yet) and ambience (still the v4 render; no outdoor recording downloaded).
- Client build, package and named listening review (FIX10/SET02) are Pending.

## Playtest fixes after 0.3.18 — 2026-11-17

Owner playtest of 0.3.18 reported six problems. Root causes and fixes (uncommitted working tree on `2686510`):

| Report | Root cause | Fix |
|---|---|---|
| Reload animation sometimes missing | A frame runs up to 4 simulation ticks, but `OfflineGameSession.TryLeaseCombatEvents` returned only the last tick's events. `ReloadStarted` (and any other event, including reload Foley and kill feed) from earlier ticks never reached presentation. Also: a weapon-switch cancel emits no `ReloadCompleted`, and scoped ADS hides the rifle mesh during a reload. | The session accumulates every tick's events and drains them once per lease. `ProductAuthorityActionView` clears a reload on a slot change and, after the reload window, when authority is no longer Reloading. The local viewmodel lowers ADS while reloading (presentation only). |
| Dark rectangle while scoped | The `TacticalUi.AdsScope` mask was a square, sized from the screen height and opaque out to its edges, so on 16:9 it dimmed x≈12–88 % with vertical seams. | The mask is now a housing ring that fades to transparent before the texture edge. |
| Headshot should be worth extra | ADR-059/073 fixed kill Score at 100 and gave the headshot badge 0 points. | [ADR-097](../../decisions.md#adr-097--accepted-headshot-kill-score-bonus): +20 personal Score for an enemy kill with a fatal head hit (bots too). The feed shows `+20 HEADSHOT` and the ribbon/ammo popup show 120. Team kills are unchanged. |
| Settings shows last scoreboard after a match | `Stop()` keeps phase Finished, and `ShellNavigation.SyncFromAuthority` forced any Settings screen to Results every frame. | Only in-match Settings (opened from Pause) moves to Results. |
| Default Unity icon | No player icon was ever set. | Analytic `Generation/Icons/AppIcon` reticle, baked by the new `ShooterBuild.ConfigureAppIcon` (also called from `InitializeFoundation`) into `Assets/Shooter/Settings/AppIcon.asset` and set as the default and Standalone icon. |
| No music | Every track load logged "Audio compression is not valid as streamAudio is set to true", because `compressed` was set before streaming was turned off. The load request was then disposed right after `GetContent`, and the code-built scene has no `AudioListener`. | Streaming is turned off first. The request lives as long as its clip. A cue starts only when its audio data is loaded, and each start logs `SHOOTER_MUSIC_PLAY`. An `AudioListener` is added when none exists. |

Verification (all on dirty tree `2686510`; evidence under `Artifacts/`):

- Game **102/102**, Simulation **395/395** and Generation **520/520** PASS (offline advisory PendingNetwork).
- Unity EditMode **87/87** PASS.
- Source provenance **976 entries / 488 GUIDs** PASS.
- asmdef graph PASS.

- Client build PASS (dirty, `build-client-20261117T121740830Z-5ed2a0ee`). The built `Shooter.exe` carries the reticle icon, checked by extracting it.
- The new player was run for 30 s over a scratch copy of the installed 0.3.18 content. The log shows `SHOOTER_AUDIO_LISTENER host=Music output`, which confirms the game had no listener before. It also shows `SHOOTER_MUSIC_PLAY cue=MenuTheme loadType=DecompressOnLoad length=283.8 state=Loaded playing=1 gain=0.85`, with no compression error.
- Package-Release correctly rejects the dirty candidate, so it is not run until commit.

New tests cover: multi-tick event lease, switch-cancel/stale reload, finished-match menu Settings, headshot 120 and AppIcon determinism.

Pending / NotClaimed: owner in-game confirmation of all six fixes (music audible on menu/match/results, reload visible in every case, scope look, icon on the installed exe/shortcuts) and a new installer.

## ADR-100 bot strafe, jump and slide motion — 2026-11-17

Owner playtest: strafing bots' legs floated instead of stepping, jumps had no pose, and bot jumps and slides were rarely or never seen. [ADR-100](../../decisions.md#adr-100--accepted-third-person-directional-gait-airborne-pose-and-bot-hopsslides) adds `soldier.motion.v7.locomotion` (travel-heading strides, reversal phase mirroring, airborne tuck, landing dip, travel-aligned slide), the presentation filter `ThirdPersonLocomotionBlend`, `LocalMovementView` velocity, and bot traversal hops, combat hops and more frequent slides. The owner approved the `feature-content-lock.json` refreeze.

Verification (dirty tree on `31ba0c7`; evidence under `Artifacts/`):

- Generation **526/526** (`m1-procedural-feasibility/.../20261117T134608427Z-45763d51`), Simulation **443/443** (`m2-combat-harness/.../20261117T134801508Z-d3ec939d`) and Game **103/103** (`m8-runtime-composition/.../20261117T134819514Z-eee649e4`) PASS (offline; advisory PendingNetwork).
- Unity EditMode **88/88** PASS (`m0-foundation/.../tests-editmode-20261117T134909020Z-2d073277`).
- Source provenance (988 entries / 494 GUIDs), feature registry, docs, fixtures, contract lock and asmdef graph PASS.

Pending / NotClaimed: client build and the owner's in-game look at bot strafes, hops and slides; P05 visual acceptance stays FAIL.

## ADR-103 graphics uplift and damage feedback — 2026-11-17

Owner report: map flicker, poor distant/scoped image at 1080p High, weak damage feedback. Implemented on branch `graphics-quality-uplift` (see ADR-103): optical scope lens camera, MSAA fix and tier AA, Balanced/High shadow/aniso/fog/decal uplift, coplanar wall-trim/cover/apron fixes, damage flinch, damage-scaled flash, URP low-health grade and synthesised heartbeat/thud/muffle. Settings regenerated by `ShooterBuild.InitializeFoundation`; map packages recompiled with `Compile-GameContent.ps1 -Native` (PASS). Visual acceptance in a packaged build and a High benchmark are Pending owner review; Low budget expected unchanged except FXAA, not yet re-benchmarked.

## ADR-104 circular minimap and ring compass — 2026-11-17

Owner report: minimap missed the player and teammates and looked weak; wanted a round, view-rotating minimap with the compass around it. Root cause: rotated map glyphs inside `GUI.BeginGroup` (group offset applied before `GUI.matrix`). Replaced with a group-free heading-up disc masked by a new UiSdf circle clip and a rotating compass ring (see ADR-104). Lanes on the working tree (base fa0b34d): `Test-Simulation.ps1` PASS 500/500 (incl. 5 new minimap/compass tests), `Test-SourceProvenance.ps1` PASS, `verify_docs.py` PASS, `Test-Unity.ps1 -Mode EditMode` PASS 91/91 (incl. the new circle-clip shader test). Client build and interactive review (rotation, markers, clipping, 150% UI scale) Pending owner playtest.

## ADR-075 third-party libraries: T091 allowlist and T092 noise — 2026-11-16

- **T091.** The allowlist now has categories for vendored third-party code and Win64 native binaries. `Tools/test_source_provenance.ps1` passed 36/36 (8 new cases), and the real `Test-SourceProvenance.ps1` passed.
- **T092.** FastNoiseLite v1.1.1 is vendored as a scripted double-precision port (`Tools/port_fastnoiselite_double.py`), behind `Generation/Core/Noise/NoiseField.cs`.
  - The first EditMode run caught float drift between Mono and .NET on three bases (`Artifacts/m0-foundation/6d2e5728…/tests-editmode-20261116T082234001Z-77cf10c9`). After the double port, all goldens matched in both lanes.
  - `Test-Generation` passed 458/458 (`Artifacts/m1-procedural-feasibility/6d2e5728…/20261116T083250771Z-02afa35a`). EditMode noise passed 4/4 (`…/tests-editmode-20261116T083249872Z-16442189`). Feature registry and C0/format locks pass, and no content identity changed.
- **5 EditMode `NullReferenceException` failures fixed (root cause: ADR-072).** `334812b` replaced the slot-based weapon object names (`Local FP rifle` / `pistol` / `knife` / `grenade`, `Held …`) with `"Local FP " + DisplayLabel` (`Rifle`, `Sidearm`, …). `FirstPersonHandlingTests` (3) and `ProductViewBindingTests` (2) look weapons up with `Transform.Find` by the old names, got null and threw. No production code looks these names up. Fix: `ProductActorPresentation.WeaponDisplayName` now uses the stable `WeaponVisualProfile.MeshAssetKey` instead of the `DisplayLabel` UI text. This restores the exact pre-ADR-072 names for the four default weapons and gives the carbine its own `rifle-carbine`. Test assertions are unchanged. Evidence: EditMode **64/64** (`Artifacts/m0-foundation/6d2e5728…/tests-editmode-20261116T083637089Z-939f2475`), `Test-Simulation` 322/322.
- **Pending.** The proof material generator, T093, T094 and every runtime, build and hardware gate.

## T093 Animation Rigging spike — 2026-11-16 (branch `spike/t093-animation-rigging`)

- **Scope.** The owner made the game local-only for now; multiplayer and dedicated-server work is postponed, so server gates are deferred.
- **Spike.** Animation Rigging 1.4.1 was resolved by the locked editor. A code-built support-hand TwoBoneIK on remote soldiers solves from the live `SoldierMotion` pose: hand error 0.00000 m, 0 m drift on all other bones across a 1 m move and turn. `RigTransform` markers break it (0.716 m), and the tests guard against them.
- **Evidence.** EditMode 67/67 (`Artifacts/m0-foundation/d8cbeb43…/tests-editmode-20261116T085736972Z-1f3b41ad`). IL2CPP Client build PASS (`…/build-client-20261116T085921756Z-fbcd6c2e`) with the package's DocCodeExamples kept out of the player by `ShooterBuildAssemblyFilter`. Editor cost for 10 actors is about 0.28 ms/frame (diagnostic only).
- **Decision (2026-11-16).** The owner declined the toolchain-lock refreeze, so Animation Rigging is Rejected (ADR-075 addendum). The package, the spike assembly, its tests and `ShooterBuildAssemblyFilter` were removed unmerged. Packages and toolchain lock are back to `d8cbeb4`.
- **Pending.** Production correction through pure `SoldierMotion`/`TwoBoneIk`: collision-backed cosmetic ground for remote soldiers, per-profile support grip and head look-at. Then EditMode, the Client build, reference-laptop CPU and a named visual review.


## ADR-087 — Combat HUD craft, first tranche — 2026-11-16

Owner requested continuation from the visual-roadmap commit `1676ff8`; work continues over the owner's focus and delivery commits `edbefa7` / `f3a6946`. Sole integrator changed only the HUD model, ProductSessionView, TacticalUi, relevant pure tests and shared docs. Damage arcs, vignette pulse, ammo/reload indicators, shaped minimap markers, team-plated kill-feed motion and gold headshot pop are implemented with existing numeric recipes and authority observations. No gameplay, sensing, content, settings or contract identities change. See [ADR-087](../../decisions.md#adr-087--accepted-tactical-hud-craft-first-tranche) and the remaining roadmap.

Simulation 356 / Generation 508 / Game 99 / Contracts 79 / EditMode 82, source provenance (932 entries / 466 GUIDs), fixtures/docs, IL2CPP Client build and smoke PASS. Short Low TDM diagnostic: p95 5.1296 ms, 1,532 frames / 300 ticks; PendingHardware remains. Exact paths, source hash, retained initial restore/editor/build failures and dirty-source limitations are recorded once in [ADR-087](../../decisions.md#adr-087--accepted-tactical-hud-craft-first-tranche). The player reached readiness, but computer-use approval timed out before screenshot inspection; no appearance review is claimed.

This is a partial Wave 1b source delivery, not a clean installer candidate. Compass objective bearing, loading/insertion, menu/keycaps and Wave 1 evidence debt remain. Live event/reduced-motion/flash/720p 150%/named review, reference/P05/VD/REL acceptance and a future clean installer stay Pending. Installer 0.3.17 remains the current shipped preview.


## ADR-074 — Compact 64 × 80 m maps with distinct layouts — 2026-11-15

Owner: the maps were too big (all fights happened in the middle) and looked alike (a box building in the middle surrounded by odd free-standing walls). Shrink all three maps, keep Oil Depot's best parts, and give Compound and Depot Yard new layouts. [ADR-074](../../decisions.md#adr-074--accepted-compact-64--80-m-arenas-with-distinct-per-map-layouts); layouts in [tdm-map-layouts.md](../../features/tdm-map-layouts.md).

**Implemented (software):**
- `ArenaRules` compact thresholds: 56–72 × 72–88 m, anchors 60–76 m, spawn→centre 26–44 m, spawn→enemy 60–100 m, sightline ≤ 48 m.
- `ArenaSymmetry` (`MirrorZ` / `Rotate180`) in `ArenaLayout`, `ArenaBoxBuilder` and the mirror rule.
- `ArenaFeature` / `CompoundPlan.Features` plus the mesh-only `ArenaFeatureDressing` (trucks, tankers, trailers, boxcars, flatcar, tarped load, sandbags, booths, flag, pipe racks).
- Planners: `environment.compound.arena` 3.0.0 (garrison square, `Rotate180`), `environment.depot.arena` 3.0.0 (rail crossing), `environment.oil.arena` 2.0.0 (compacted).
- `ArenaVisualDetail` and `OilDepotDressing` re-placed for the new layouts. The ADR-071 loading gantry was removed with its containers.
- Map ids, seeds, recipes, package/metadata schemas, nav settings and the 256 m frame are unchanged. The legacy W01 compound (B02/B03 freeze) is untouched.

**Measured (pure `ArenaRules`):**

| Map | Path to centre | Path to enemy | Sightline |
|---|---|---|---|
| Compound | 40 m | 84 m | 46.5 m |
| Depot | 42 m | 80 m | 47.25 m |
| Oil | 40 m | 88 m | 46 m |

- All three maps: 64 × 80 m, zero spawn LOS, worst cover gap ≤ 5.7 m.
- Spawn visibility from outside staging is ≤ 4 own slots on Compound and Depot (gate chutes and offset staging openings).
- ArenaVisualDetail gameplay fingerprints refrozen for the new planners: compound 113 boxes `3157c05b…`, depot 81 boxes `83b8251d…`.

**Checks (clean source `d7adc84`):**
- **Wrapper lanes:** `Test-Generation` 437 PASS, `Test-Maps` 15+53 PASS, `Test-Simulation` 321 PASS, `Test-Contracts` 76 PASS, `Test-SourceProvenance` PASS.
- **Game-v1 tests:** 88/88 PASS via `dotnet test`.
- **`Test-Game.ps1` wrapper:** FAILs its Game-v1 lock pre-check on any clean LF checkout. This is pre-existing at `334812b`: the lock hash for `docs/game-fixtures/user-settings-last-weapon.valid.json` was frozen from a CRLF working copy. It is not caused by ADR-074.
- **Content:** software `Compile-GameContent.ps1 -Force` PASS, 12 packages; gameplay package roots compound `0653de52…`, depot `5da3d4af…`, oil `d5f1e3e4…` (software-walkable-grid NVB1). Evidence: `Artifacts/m8-runtime-composition/d7adc84…/compile-gamecontent-20261115T220041193Z-bda40418/`.
- **Native content (merged `48373d1`, locked editor):** `Compile-GameContent.ps1 -Native -Force` PASS. All 12 packages are native (`unity-ai-navigation-2.0.0;pinned-physx-collision-bake`) and the non-navigation byte-identity guard PASSes. Gameplay package roots: compound `d15c01d7…`, depot `50229906…`, oil `5a77763e…`. Evidence: `Artifacts/m8-runtime-composition/48373d1…/compile-gamecontent-20261115T221531760Z-36b2c426/`.

**Pending:**
- Unity EditMode/PlayMode and Server build.
- The named 5v5/6v6 playtest of all three maps: time to first contact, spawn pressure, bot routing on the new topologies.

Client/native/package/installer for the compact maps shipped as [Delivery 0.3.16](#delivery-0316). This does not close FIX/SET/REL/P05/VD exits.

## Kill-streak and headshot score badges — 2026-11-15

Owner: different score badges for 2 / 3 / 4+ kills in a row until local death, plus an extra headshot badge.

**Implemented (software):**
- [ADR-073](../../decisions.md#adr-073--accepted-life-scoped-multi-kill-and-headshot-hud-badges): life-scoped local-human streak on `OfflineGameSession`; `LocalScoreAward` carries `KillStreak` + optional `Headshot` kind (0 points); Score still kill=100 / assist=HP.
- `ScoreBadgeVisual` labels: `ENEMY KILLED` / `DOUBLE KILL` / `TRIPLE KILL` / `MULTI KILL` / `HEADSHOT` / `ASSIST`; ribbon uses streak kill label; headshot is feed-only.
- Fatal head correlated from same-batch `DamageApplied.RegionId` (no C0 DeathPayload change).
- Pure tests: `ScoreBadgeVisualTests`, `LocalKillBadgeLogicTests`.
- Checks (software): Simulation **322/322** PASS (`Artifacts/m2-combat-harness/129a0ad8…/20261115T215354942Z-a74cf281/`); Game **96/96** PASS (`Artifacts/m8-runtime-composition/129a0ad8…/20261115T215253560Z-6af3d5d0/`); provenance PASS (826 entries / 413 GUIDs); docs/fixtures PASS after manifest refresh.

**Pending:** named 720p player/installer badge readability. No Game-v1 / contract-lock change.

## Kill-feed weapon and headshot icons — 2026-11-15

Owner: replace the elimination-row arrow with the kill weapon icon and a headshot mark (AAA FPS layout).

**Implemented (software):**
- `KillFeedEntry` / `KillFeedWeapon` plus `KillFeedCause.Resolve` correlate same-batch `ShotAccepted.WeaponId` and fatal `DamageApplied.RegionId` (head = 1); grenade kills use Damage-without-Shot; environment deaths stay icon-less.
- `ProductSessionView.DrawKillFeed` draws procedural Fill silhouettes (`TacticalUi.KillFeedWeaponIcon` / `KillFeedHeadshotIcon`) between names; no sprites; C0 `DeathPayload` unchanged.
- Pure tests: `KillFeedCauseTests`, extended `KillFeedTextTests`.

**Pending:** named 720p player/installer readability review. No contract-lock change.

## Bot short first-name display names — 2026-11-15

Owner: replace synthetic `BotN` roster labels with readable short first names.

**Implemented (software):**
- `BotDisplayNames` fixed ASCII pool (≥24) with seed-deterministic unique assignment per match (`Resolve(botIndex, botCount, seed)`).
- `OfflineGameSession.BuildRoster` keeps human as `Player` and assigns bot `ParticipantState.DisplayName` from the helper (scoreboard / kill feed / shell already consume DisplayName).
- Pure coverage in `BotDisplayNamesTests` (determinism, uniqueness, offline 5v5 roster smoke).

**Checks (software):** Game **88/88** PASS (`Artifacts/m8-runtime-composition/8f70a4af…/20261115T211434277Z-db90755b/`). Docs/fixtures PASS after manifest refresh.

**Pending:** named player/installer review of scoreboard and kill-feed readability. No Game-v1 / contract-lock change.

## ADR-072 — weapon profiles

2026-11-15. Owner: make adding a new rifle a catalog/recipe row instead of slot-0 forks. [ADR-072](../../decisions.md#adr-072--accepted-definitionid-weapon-profiles-catalog--visual-bind).

**Implemented (software):**
- Simulation `WeaponCatalog` + `WeaponLoadoutPolicy` (default primary still `weapons/rifle`; proof primary `weapons/rifle-carbine`).
- Presentation `WeaponVisualProfiles` drive optic/handling/audio/mesh keys by DefinitionId; `ActorLifecycleState.ActiveWeaponDefinition` mirrors authority.
- `geometry.weapon` **1.0.5** required `silhouette`; map packages publish carbine LOD/mag/cycle paths; presentation binds by profile asset key.
- AI fire interval / magazine thresholds read equipped catalog definitions.

**Checks (software):** Simulation **314/314** PASS; Generation **431/431** PASS; Game **88/88** PASS; feature-content-lock / Game-v1 lock / docs verify PASS.

**Pending:** content republish with 1.0.5 packages (carbine meshes in map visual closure), named player/installer review. C0 PredictionSchema unchanged.

## Combat feel — auto-reload, empty grenade, M67 grenade mesh, bot stuck rescue — 2026-11-15

Owner playtest fixes (no C0 / Game-v1 wire freeze).

**Implemented (software):**
- `WeaponSimulator` auto-starts reload when magazine is empty and reserve remains (manual `R` still works for partial mags); reload cues use existing `ReloadStarted`/`ReloadCompleted` WAV bank with slightly hotter soft-cue attenuation.
- Empty grenade slot cannot be selected; after the one-per-life throw/cook boom the authority equips rifle so hands are not empty. `LocalPlayerInput` blocks Digit4 for the rest of the life after a local spend.
- `LoadoutPropGeometry.BuildGrenade` rebuilt as an M67-style frag (shorter egg, tall fuse well, thicker spoon, pin/ring, seam rings). `feature-content-lock.json` hash refreshed.
- AI `NeedsRelocation` after repeated stuck failures (and stuck accumulation with move intent even when path tickets are gone); `OfflineGameSession.RescueEmbeddedActors` relocates those bots via the same spawn-safety path as overlap rescue (no death/score/life change).

**Checks (software):** Simulation **308/308** PASS (`Artifacts/m2-combat-harness/e89eb9ee…/20261115T204558703Z-8ecfef13/`); Generation **430/430** PASS (`Artifacts/m1-procedural-feasibility/e89eb9ee…/20261115T204626247Z-ef9d9f24/`). Software `Compile-GameContent.ps1 -Force` **PASS** 12 packages (`…/compile-gamecontent-20261115T204831933Z-bfe73c5a/`); native `-Force -Native` **PASS** (`…/compile-gamecontent-20261115T204955153Z-919b1ab1/`, `nativeUnityNavBake=PASS`, non-nav byte-identity guard PASS). Client/installer and named player review remain Pending.

## ADR-071 — Oil Depot third map + elevated routes — 2026-11-15

Owner: Warface Oil Depot–inspired third catalog map with walkable stairs/catwalk. [ADR-071](../../decisions.md#adr-071--accepted-oil-depot-third-map-and-limited-elevated-routes); layouts in [tdm-map-layouts.md](../../features/tdm-map-layouts.md); catalog in [playable-maps.md](../../features/tdm-map-layouts.md).

**Implemented (software):**
- Y-aware `CompoundConnectivity` (pass-under thin decks; layered climb ≤0.25 m steps); `ArenaGeometry` stair/ramp/catwalk helpers; software/native nav bake walkable slabs.
- `OilArenaPlanner` / `map.oil` / seed `460072032` / gameplay ids `30000+`; ArenaRules + elevated unit tests.
- Release catalog/UI/shell/workloads unlock three MapIds (`training-compound`, `depot-yard`, `oil-depot`); packages scale to 12 (3×4); content-format + game-contract locks refreshed.

**Checks (software):** ArenaRulesTests **27/27** PASS (incl. oil + elevated climb); MapPackageTests+NavBakeStage **16/16** PASS; Game catalog/workload filter **10/10** PASS; docs/fixtures/manifest PASS; content-format + game-contract locks PASS. Software `Compile-GameContent.ps1 -Force` **PASS** — **12 packages** (3 maps × 4 profiles), oil gameplay root `8e36c567…`, software-grid NVB1, `sourceDirty=true` working tree, evidence `Artifacts/m8-runtime-composition/b7cc5aba…/compile-gamecontent-20261115T194305487Z-1a59462b/`. Full wrapper lanes (`Test-Generation`/`Test-Maps`/`Test-Game`), Unity EditMode/PlayMode, Client/Server, native `-Native` publication and named Oil Depot playtest remain Pending. Does not close FIX/SET/REL/P05/VD exits. Compound and Depot Yard gameplay layouts are unchanged.

## Audio spatial and mix refinement — 2026-11-15

Owner assigned the reviewed first audio improvement pass as a T089 / ADR-062 follow-up. Base `077b77f`; sole audio integrator worked in an isolated checkout after unrelated active geometry work was observed in the shared checkout. Scope: `Presentation/Audio/Runtime`, the audio pump/acoustic probes in `ProductSessionView`, pure audio tests, a real-collision Unity integration test and affected docs. Existing CC0 bank and all authority/contracts/settings/content identities are preserved.

Implemented camera-relative equal-power panning with live direction updates, local cue centering, rate-correct interpolated PCM, distance width/body and boundary fade, bounded map-only occlusion/enclosure probes, quiet recorded-PCM early reflections, priority-based replacement within 24 voices and a linked stereo limiter. Unity audio configuration is cached outside the callback. Horizontal footsteps reject teleport bursts. [Detailed behavior and limitations](../../features/audio.md#mixer-and-spatialization).

Final audio runtime source **`e7798c5251915e8deecc773087668c4a1348f3a3`** (initial pass `e8ace07`, then ambience recovery after voice saturation). Locked Unity **6000.3.28f1 / 8f082d2fe476**, unchanged toolchain hash `9ac31fe82117043e2bba3bfb843dd1ca32834b15425188e96d6f3369e2c627a8`. Durable evidence is relocated to **`Artifacts/audio-refinement/isolated-evidence/`**; raw reports keep original absolute worktree paths, with a relocation/inventory proof beside them. The 12-second matched before/after PCM examples and provenance are in **`Artifacts/audio-refinement/audition/`**: local rifle, enclosure, distant rifle, right-side rifle, wall-muffled rifle and pistol. These explicit acoustic parameters are an offline illustration, not a captured device/player test.

| Check | Actual result / run relative to durable evidence root |
|---|---|
| Contracts / Generation | **76 / 405 PASS**, dirty implementation runs on base `077b77f`: `m0-foundation/077b77f…/20261115T190003492Z-cc57bacd/`, `m1-procedural-feasibility/077b77f…/20261115T190101169Z-4d17e0a3/`. No contract/generation source changes in this task. |
| Final Simulation | **297/297 PASS**, including **30 audio cases**, clean source `e7798c5`: `m2-combat-harness/e7798c5…/20261115T191756925Z-9a888d49/`. Prior 292/294/296 runs retained. |
| Final Unity EditMode | **58/58 PASS**, including actual map-only occlusion/query-budget integration: `m0-foundation/e7798c5…/tests-editmode-20261115T191823674Z-fb000b6b/`. |
| Final Unity PlayMode | **21/21 PASS**, zero skipped/inconclusive: `m0-foundation/e7798c5…/tests-playmode-20261115T192039305Z-37610895/`. Initial run had two Inconclusive cases because this fresh checkout lacked map fixtures; no passing status was inferred. Matching pure diagnostic map fixtures were then generated (eight packages / 39 publication regressions PASS at `m8-runtime-composition/e8ace07…/compile-gamecontent-20261115T190717947Z-c46cf47a/`) before the successful rerun. This is not new native publication or navigation acceptance. |
| Clean IL2CPP Client | **PASS**, `sourceDirty=false`, non-development source `e7798c5`: `m0-foundation/e7798c5…/build-client-20261115T192259171Z-07ec32a2/`. Initial `e8ace07` clean build retained separately. This is an internal compile artifact, not a new installed game or final candidate. |
| Client smoke | **PASS**, `m0-foundation/e7798c5…/smoke-client-20261115T192519824Z-0284e624/`; startup/shutdown only, not a listening or manual gameplay review. |
| Provenance / fixtures / docs | PASS: **802 entries / 401 GUIDs**, **35 specification assertions / 17 JSON**, docs links/hash inventory and whitespace. Documentation verification is not gameplay evidence. |

Owner explicitly requested **no installer now**, because other agents are working. No package/installer/native republish was produced; no fresh Server build was needed for this presentation-only task. Other agents' committed changes are preserved on integration and their uncommitted work is excluded from this audio build identity. Combined final-player/release validation belongs to the later integrator. Named headset/speaker listening, output-device-change proof, 6v6 reference CPU/GPU/thermal measurements and Battlefield V equivalence remain Pending. FIX10/SET02, P05 FAIL and other open release/hardware gates remain unchanged.

Rollback: revert the bounded T089 follow-up source/docs together; the bank/manifest and settings need no migration. Preserve test/build evidence outside the temporary checkout before removing it.

## T090 — Bot tactics (cover peek, wall hearing, ledge strafe, route spread) — 2026-11-15

Owner: approved Phase 1 bot-AI improvement plan. [ADR-070](../../decisions.md#adr-070--accepted-bot-tactics-tranche-cover-peek-wall-hearing-ledge-strafe-route-spread-t090); task; [ai.md](../../features/ai.md#behaviour).

**Implemented (software):**
- `CoverFinder`: prefer peekable cover (side peek ray) over first-hidden; blind fallback when candidates exhaust.
- `CombatAiDirector`: gunfire/footstep wall occlusion; strafe footing probes; route-corridor spread penalties; `AiRaysUsedThisTick`.
- Tuning/counters in `AiTuning` / `AiCounters`; pure `BotTacticsT090Tests` (5).

**Checks:** `Test-Simulation.ps1` **290/290** PASS (includes new `BotTacticsT090Tests`); docs/fixtures/manifest PASS. Owner feel review, `SHOOTER_AI_SUMMARY` on product maps, AI CPU 1.5 ms, Unity EditMode/PlayMode, Client/Server/package/installer remain Pending. Does not close FIX/SET/REL/P05/VD exits. T085 lethality envelope unchanged.

## ADR-067 — Soldier pose + motor corner launch fixes — 2026-11-15

Owner: player/bot models flicky; sprint feet poor; slide animation missing; sprint near wall/floor seam launches into the sky. [ADR-067](../../decisions.md#adr-067--accepted-soldier-motionv5-slide-pose-gait-stability-and-motor-corner-anti-launch).

**Implemented (software):**
- `KinematicMotor`: airborne/non-jump upward velocity clamped after contact projection; non-walkable projection cannot raise `velocity.Y`; `TryStep` requires real rise.
- `soldier.motion.spike.v5`: `SoldierMotionInput.Slide` dive pose; walk/run hysteresis; clearer run duty/clearance.
- `LocalMovementView` + `ProductActorPresentation`: authoritative speed/distance for gait; slide wired; cosmetic root blend.

**Checks:** Simulation **285/285** PASS; Generation **401/401** PASS (feature-content-lock `motionVersion` v5); Game **79/79** PASS; docs/fixtures/manifest PASS. Incidental: `content-format-lock.json` hash for already-committed `release-catalog.valid.json` synced so P02 verify matches HEAD (no schema/format change). Named player/bot pose review, Unity EditMode/PlayMode, Client/Server/package/installer remain Pending. Does not close FIX/SET/REL/P05/VD exits.

## ADR-066 — UI copy + Barlow Condensed typeface bank — 2026-11-15

Owner: shell/HUD text felt technical; want BFV-like condensed fonts (non-commercial). [ADR-066](../../decisions.md#adr-066--accepted-non-commercial-ui-typeface-bank-barlow-condensed).

**Implemented (software):**
- OFL Barlow Condensed Regular/SemiBold/Bold under `Presentation/Fonts/Resources`; `UiFonts` + `TacticalUi` assign display/body/button faces; engine IMGUI fallback retained.
- Provenance `namedFontSources` + `Test-SourceProvenance.ps1`; map closure token `ui-typeface-bank-v1`; Package-Release ships `Content/Fonts/OFL-BarlowCondensed.txt` and license prose.
- Player-facing rewrite via `ShellUiCopy` / `InsertionScreenCopy` (e.g. Standing by, Linking the battlefield…, LOCAL MATCH, ON HOLD, Finding a safe drop…); catalog map flavor lines updated.

**Checks:** provenance + Simulation shell/HUD copy tests + Generation font-closure assertion + docs/manifest in this change set. Named 720p readability, Unity EditMode/PlayMode, Client/Server/package/installer remain Pending. Does not close FIX08/SET/REL/P05/VD exits.

## ADR-065 — PiP rifle scope (blurred periphery) — 2026-11-15

Owner: rifle ADS covered the whole screen; want sharp zoomed circle with live blurred world outside (reference PiP look). [ADR-065](../../decisions.md#adr-065--accepted-screen-space-pip-rifle-scope-blurred-periphery).

**Implemented (software):**
- AdsOpticVisual PiP helpers (PipStrength, LensUvZoom, KeepsHipCameraFov); rifle keeps hip camera FOV.
- AdsScopePipPresenter + Shooter/AdsScopePip shader: separable blur + circular composite (sharp zoomed lens, blurred periphery, soft rim). Preloaded in Client build beside ProceduralSurface.
- TacticalUi.AdsScope drops opaque corner fills; housing ring + mil-dot only.
- Pistol irons / vignette / camera FOV blend unchanged. ReducedCameraMotion skips blur/digital zoom.

**Checks:** Simulation pure optic tests + docs/manifest in this change set. Named player optic review, Unity EditMode/PlayMode, Client/Server/package/installer remain Pending. Does not close FIX/SET/REL/P05/VD exits.

## ADR-063 — Hit-region damage coefficients — 2026-11-15

Owner: headshot should kill; chest 3–4 rifle shots; limbs (arms/legs; no separate hand/foot volumes) 6–7. [ADR-063](../../decisions.md#adr-063--accepted-hit-region-damage-coefficients-one-shot-head).

**Implemented (software):** `DamageMath.RegionMultiplier` → head×4 / torso×1 / limbs×0.5. Rifle: 120 / 30 / 15. C0 region IDs, base weapon damage, fire rate and T085 bot-aim envelope unchanged; effective player TTK by hit region changes.

**Checks:** pure combat rounding tests + docs/manifest in this change set. Named player feel and installer identity remain Pending. Does not close FIX/SET/REL/P05/VD exits.

## Visible insertion loading screens — 2026-11-15

Owner feedback: match/boot felt like a blank hitch with no loading UI. Software already had `DrawLoading`, but synchronous package/nav/visual bind finished (or froze) before IMGUI could paint.

**Implemented (software):**
- Shared `TacticalUi.DrawInsertionScreen` briefing layout (contour backdrop, accent-rail plate, map name, rules, phase strip, optional packaged map-card media, bracketed indeterminate activity bar; reduced-motion freezes the segment).
- `ProductShellHost.StartSelectedMatch` awaits paint frames before `BeginLoadAsync` and before `BindVerifiedMap`; Cancel remains usable between phases.
- `BootLoadingHost` paints the same insertion screen for at least two frames before Main; recovery still replaces it immediately when content is missing/corrupt.
- Pure `InsertionScreenCopy` helpers + Simulation shell tests.

**Checks:** Simulation shell tests and docs/fixtures refresh in this change set. Named player visual review of boot/match insertion, Unity EditMode/PlayMode, Client/Server/package/installer remain Pending. Does not close FIX08/SET/REL/P05/VD exits.

## T088 — Weapon visual overhaul (ADR-061)

2026-11-15. Owner: improve weapon models, animations and fire feedback (full VD3 slice). [ADR-061](../../decisions.md#adr-061--accepted-geometryweapon-102-mechanical-parts-and-denser-fire-fx-t088).

**Implemented (software):**
- `geometry.weapon` **1.0.2**: richer body LODs; detachable magazine + cycle (bolt/slide) meshes packaged beside LOD meshes; sockets/collision mechanical dims preserved; 1.0.0/1.0.1 reject.
- FP/world bind of body/mag/cycle; mag remove/seat from reload phase; cycle open on `ShotAccepted` (~90 ms close); reduced-motion scales.
- Analytic FX: denser muzzle (dual lobe), `ShellCasing`, `Tracer`; `ReducedFlash` hides muzzle+tracer.

**Checks (software):** Generation 398/398, Simulation 263/263, Maps 56/56, feature-content-lock / docs / fixtures PASS on the working tree. Incidental `SoldierMotion` death-collapse local `right` shadowing rename (compile fix) included so Generation rebuilds cleanly.

**Native content:** `Compile-GameContent.ps1 -Native` PASS — eight packages; training-compound / depot-yard roots updated with magazine/cycle meshes; nativeUnityNavBake PASS. Evidence under `Artifacts/m8-runtime-composition/.../compile-gamecontent-...`.

**Builds:** Client PASS `Artifacts/m0-foundation/be6293b5c82041bdd397b6533c28af7b04a02493/build-client-20261115T162134243Z-c53f2c95`; Server PASS `.../build-server-20261115T162539462Z-5db920b3`. Package-Release with `-RequireNativeNav` **rejected dirty workspace** (`sourceDirty=true`) — needs a clean committed HEAD before ZIP/installer. Unity EditMode/PlayMode and named player visual review remain Pending. Does not close FIX/SET/REL/P05/VD exits.

### T088 follow-up — rifle POV fire presentation

2026-11-15. Owner playtest: gunfire read as spherical “bubbles” instead of rifle POV muzzle flame / recoil / bolt cycle. Completes ADR-061 product-path wiring (presentation only; no C0/Game-v1/`geometry.weapon` bump).

**Implemented (software):**
- `AnalyticFxPresenter` muzzle uses thin emissive capsules (crossed dual lobes), not spheres; hotter white/orange emission.
- `AnalyticFxPool.SpawnGunshotFeedback` spawns primary + cross-lobe muzzle, tracer, and ejected casing; `ReducedFlash` suppresses muzzle+tracer only (casings remain). Product `ObserveCombatFx` calls this helper (fixes prior single-sphere spawn and early `reducedFlash` return that dropped casings).
- Stronger rifle shot spring (~4.0 pitch), ~1.4× hip equipment kick, mechanical roll/pitch oscillation from recoil energy; rifle bolt travel 0.070 m; soft lower-center local overlay (not full-screen wash). Knife/grenade paths unchanged. ADS-safe kick rules preserved.

**Checks (software):** `Test-Simulation.ps1 -Offline` **283/283 PASS** (`Artifacts/m2-combat-harness/.../20261115T174854597Z-689efe26`). Docs/fixtures integrity refreshed. Named player fire review and installer remain Pending. Does not close FIX/SET/REL/P05/VD exits.

### T088 follow-up — weapon switch holster/draw

Cosmetic FP switch is two-phase: holster the visible mesh (~0.14 s), swap at the tuck, draw the incoming weapon (~0.20 s). Mid-switch keeps the outgoing gun on screen with an outward hip arc (position + pitch/yaw/roll); `AdvanceEquip` consumes leftover dt across holster→draw in one Step so hitch/test frames finish ready. ADS presentation blend gates with equip so the tucked gun cannot snap onto the sight ray. Reduced-motion shortens both phases and scales the arc. Pure `FirstPersonHandling` tests cover holster→draw, mid-draw re-switch, and ADS gating.

### T088 follow-up — ADS optic presentation

Rifle ADS now raises a procedural circular scope mask (soft housing + mil-dot reticle) with tighter blended FOV; the near-field rifle mesh hides at full optic so the lens stays clean. Pistol ADS keeps iron sights with a soft edge vignette and milder zoom. Hip reticle yields once optic strength passes the hide threshold. `AdsOpticVisual` pure tests cover mask/FOV/slot gating. Sight-socket alignment and combat aim rules unchanged. Named player optic review remains Pending.

## ADR-060 — Local tightness (stamina)

2026-11-15. Owner: held Shift sprinted forever; need tightness gating run/slide/jump with 5 s walk restore. [ADR-060](../../decisions.md#adr-060--accepted-local-authoritative-tightness-stamina).

**Implemented (software):**
- `MotorBodyState.Tightness` + `MotorConfig` recipe (8 s sprint drain, 5 s walk regen, jump 0.25, slide 0.40) gated in `KinematicMotor.Step`.
- `LocalMovementView.Tightness01` → compact STA bar above HP in combat HUD; C0/Game-v1 unchanged.
- Pure motor drain/regen/cost/exhaust tests.

**Pending:** interactive feel on a matching player/installer identity. Does not close FIX/SET/REL/P05.

## T087 — Knife (slot 3) and grenade (slot 4) (ADR-057)

2026-11-15. Owner asked for knife on Digit3 and grenade on Digit4 so players (and bots) can fight when guns are dry; one grenade per life until respawn; full cook/throw arc.

**Implemented (software):**
- [ADR-057](../../decisions.md#adr-057--accepted-knife-and-grenade-loadout-slots-t087): C0 `PredictionSchema` 2, `Require.Slot` 0..3, `WeaponAction.Cooking`, four `WeaponState` records; fixtures + `contract-lock.json` refreshed.
- Knife melee (1.8 m / 55 / interval 24 / sprint fire) and cook/throw grenade (fuse 120, blast 5 m, self-damage yes, friendly 0) in `WeaponSimulator` / `GrenadeSimulator` / combat harness.
- Game-v1 additive `Slot3`/`Slot4`; local input + HUD; AI empty-ammo knife / single grenade; procedural `LoadoutPropGeometry` packaged in map visuals.

**T087 follow-up (ADR-064, 2026-11-15):** owner playtest — knife/grenade reused gun animations and throws had no visible projectile.
- Rising-edge cook/melee after equip; `ActorLifecycleState.WeaponAction` + Game-v1 lock refresh.
- FP slash vs close-range stab; grenade cook/throw poses; hide held grenade when empty/thrown; `CosmeticGrenadeFlight` + presenter.
- Knife skips muzzle/overlay/rifle audio/gunfire reveal.

**Checks (follow-up software):** Simulation 277/277, Game 79/79, docs/fixtures + Game-v1 lock PASS on the working tree.

**Pending:** clean Client/Server/installer identity, Unity EditMode/PlayMode on the locked editor, interactive two-map playtest of knife stab-in-range and grenade throw/blast. Does not close FIX/SET/REL/P05.

## ADR-058 — Minimap self marker and temporary gunfire reveal

2026-11-15. Owner playtest: minimap did not show the local player; enemies who are shooting should appear briefly. [ADR-058](../../decisions.md#adr-058--accepted-minimap-self-marker-and-temporary-gunfire-reveal).

**Implemented (software):**
- Fill-based self pip + Fill facing tick at map center (replaces Line chevron clipped inside `GUI.BeginGroup`).
- Enemy-team `ShotAccepted` → 8-slot presentation ring (2.5 s / 0.5 s fade) plotted as coral plus markers from shot origin XZ; allies/local ignored; silent enemies never plotted.
- Pure `CombatHudVisual` filter/TTL/ring tests; brandbook / visual brief / VD7 wording updated.

**Pending:** interactive player confirmation on both maps; package/installer identity for a build that includes this change. Does not close FIX/SET/REL/P05.

## Analytic death collapse (soldier.motion.spike.v4)

2026-11-15. Owner playtest: dead bots held a confusing crouch-idle frame until respawn. Software path:

- `SoldierMotionInput.DeathPhase` (`-1` living, `0..1` collapse) and `EvaluateDeathCollapse` in `Generation/Core/SoldierMotion/SoldierMotion.cs` (version `soldier.motion.spike.v4`).
- `ProductActorPresentation` advances phase over 0.75 s on corpse / `!Alive`, holds a side-lying pose, hides weapons; removes the prior crouch=1 + always-reset corpse hack.
- Feature registry `motionVersion` + SoldierMotion/TwoBoneIk source hashes refreshed; visual-defect motion identity updated.
- Pure `SoldierMotionTests` cover collapse lowering, phase=1 determinism, living `-1` baseline and rejected phases.

**Pending:** interactive player confirmation; package/installer identity for a build that includes this change. Physics ragdoll remains optional/unimplemented. Does not close FIX/SET/REL/P05.

## T086 — Sample-bank combat audio (ADR-055)

2026-11-15. Owner asked for Battlefield V–class combat sound on the non-commercial build and authorized generated/found PCM (not commercial-game extraction). Software path:

- [ADR-055](../../decisions.md#adr-055--accepted-generated-pcm-combat-sample-banks-t086) and [features/audio.md](../../features/audio.md).
- `CombatAudioBankBaker` / `CombatAudioBank`: deterministic layered mono PCM (rifle/pistol shot, impact, damage-taken, footstep, reload start/complete, death, UI, ambient loop) with content hash.
- `SynthAudioMixer` plays bank samples with distance atten, stereo pan, HF rolloff, ≤24 voices, peak limiter, schema-2 gains.
- `ProductAudioEventRouter` maps reload/death/damage and rifle vs pistol; starts ambient on session attach.
- Pure `ProductAudioTests` extended (bank stability, reload/death/pistol mapping, stereo pan).

**Pending (not PASS):** named FIX10 / SET02 device hearing of distinct cues and mute/gains; installer/player package identity for this change. Analytic beep path is superseded; rollback is revert T086. **Superseded for product path by T089** (stereo WAV bank + per-kind distance); T086 remains historical.

## T089 — Stereo combat WAV bank and footstep distance (ADR-062)

2026-11-15. Owner: weapon sound still bad; bot footsteps audible across the map. Software path:

- [ADR-062](../../decisions.md#adr-062--accepted-stereo-foundauthored-combat-wav-bank-and-per-kind-distance-t089), [features/audio.md](../../features/audio.md), task card.
- `Content/Audio/combat/` stereo 48 kHz WAVs + `manifest.json` (sha256/source/license); bank id `combat-audio-bank-v3-stereo`.
- Mixer plays interleaved L/R with mild azimuth balance; per-kind distance (footsteps 18 m steep, soft cues 35 m, gunfire 80 m).
- Client build and `Package-Release` copy the bank beside the player; generated stereo Foley is fallback only.
- Pure Simulation audio tests PASS (cull, found-bank load, hash-mismatch fallback).

**Pending (not PASS):** FIX10 / SET02 named device hearing; package/installer identity that includes this bank. Does not close REL/P05.

**Shot sample refresh (same task):** rifle/pistol cues replaced with OpenGameArt CC0 real target-shooting recordings (Tabasco SKS/Mosin + CZ-52; kurt 22 Pistol/Magnum), sliced to 48 kHz stereo one-shots via `Tools/import_real_gunshots.py`. Manifest source notes updated. Named hearing still Pending.

**Knife/grenade cues (bank v4):** KnifeSwing on knife ShotAccepted; GrenadeThrow on ProjectileSpawned; GrenadeExplode on blast Impact heuristic. Samples via Tools/import_knife_grenade_audio.py (OGA swing + explosion/shotgun layers). Pure ProductAudio mapping tests PASS.

## ADR-056 — Last weapon (Q) and local-only muzzle overlay

2026-11-15. Owner playtest: screen flicks while bots fire nearby, and request for Q last-weapon quick switch. [ADR-056](../../decisions.md#adr-056--accepted-last-weapon-quick-switch-q-and-local-only-muzzle-overlay).

**Implemented (software):**
- Full-screen muzzle overlay / “Shot” subtitle gated to local human `ShotAccepted` via `FirstPersonHitFeedback.IsLocalShot`; world muzzle proxies and shot audio unchanged for bots.
- Additive schema-2 `LastWeapon` binding (default Key.Q), client previous-slot toggle in `LocalPlayerInput`, settings label “Last weapon”, legacy normalize (Q free → Key.Q, else Unbound; multiple Unbound allowed).
- Fixtures/tests: `user-settings-last-weapon.valid.json`, Game.Contracts UserSettings migration/conflict cases, EditMode last-weapon edge/life/device and local-shot unit tests. Game-v1 lock refrozen for Contracts sources + game-fixtures.

**Checks:** Game.Contracts 74/74 PASS; Unity EditMode PASS (`Artifacts/m0-foundation/d6ac76c9cfafe2ef3b775c7c2bf6d859df1be475/tests-editmode-20261115T152955036Z-b87e6536/`); docs + Game-v1 lock PASS on the working tree. Interactive two-map confirmation, package/installer identity for a build that includes this change, and FIX/SET/REL/P05 remain Pending.

## Arsenal visual improvement — 2026-11-15 (ADR-068)

Owner requested improvement of all weapon visuals using Battlefield V as the quality reference. Bounded scope covers rifle/pistol geometry and moving meshes, knife/grenade props, five spatial PBR finishes, near-field/world slot mapping, diagnostic consumers/capture tooling, migration/schema/registry and tests. See [feature details](../../features/geometry-weapons.md). No imported assets, gameplay tuning, soldier clearance search or acceptance waiver. Source comparison and numeric tests preserve sockets/collision dimensions.

Work is isolated from concurrent uncommitted movement/soldier changes in `Artifacts/worktrees/weapon-visuals`; this candidate does not claim to contain those changes. Baseline `724d722` contained a stale hash for `docs/content-schemas/release-catalog.valid.json`; the existing committed LF bytes hash to `7abce498…255d74`. Only its source-lock identity was repaired, without editing fixture bytes or format. Failed sandbox attempts (SDK-cache restore and Unity local-socket initialization) and early generator/test failures are retained. Minimum slot thickness, all special-slot null moving meshes, diagnostic rifle version and spatial-mask rendering were corrected before final verification. The old holster assertion exposed a reduced-motion tuck of 96.25 mm; increasing the cosmetic tuck by 10 mm preserves the existing >100 mm test rather than weakening it.

Final verification/build identities and durable evidence relocation are recorded below when available. Battlefield V equivalence, named first-person/world review, manual gameplay and reference performance remain Pending. P05 FAIL / M8–M11 acceptance are unchanged.

Pre-build source verification (isolated worktree, dirty implementation over `724d722`): Contracts 76/76 PASS (`20261115T182522202Z-8496f66d`); Generation 402/402 PASS before the final recess albedo encoding adjustment (`20261115T182401605Z-0cc6a0d9`, final rerun recorded below); Unity EditMode 57/57 PASS (`tests-editmode-20261115T182801521Z-45542c75`); provenance PASS 802 entries / 401 GUIDs; feature schema/migration 19 cases PASS; specification 35 assertions / 17 JSON PASS; docs verifier and diff whitespace PASS. These checks do not establish player visual acceptance. The initial eight source renders at `capture-arsenal-20261115T182213686Z-f461385e` are superseded by the final smoothed-profile/PBR render set below.

Final pure source suite: **Generation 402/402 PASS** at `20261115T182938006Z-dea6b604`. Assembled LOD0 rifle **13,196 triangles**, pistol **6,452**, including detachable parts (ceilings 18,000 / 8,000). EditMode 57/57 as above. First PlayMode attempt: 18 pass, 1 fail (stale pre-detachable-part lifetime inventory expected 3 meshes, actual correct inventory 5), 2 inconclusive because the isolated checkout had no native map cache. The inventory check now explicitly includes body, magazine, cycle and both hands; native publication and the final rerun follow below. No inconclusive attempt is counted as PASS.

### Arsenal delivery 0.3.14

Clean binary/content source **`b8235a38f157108af9af7a90a6144961fab69be6`**. Windows installer **0.3.14**, **33,600,396 bytes**, SHA256 **`39eb7ad9781842cc376a6e8d5aa97eda33b0a9bcfeb156124417c44b005bd680`**. Convenient delivery: `Artifacts/deliveries/Shooter-Setup-0.3.14.exe`. Stable per-user AppId `B01E0F69-2123-4D91-AB59-88864A944E39` is unchanged; version checked against retained 0.3.13. Actual install/upgrade/settings preservation remains Pending.

Durable evidence root: **`Artifacts/weapon-visuals-evidence/b8235a3/`**, containing the isolated checkout's original Artifacts subtree. Raw reports retain original absolute worktree paths; `relocation.json` records the move. `previews/` contains final side/three-quarter source renders for all four weapons. The temporary worktree and task branch are removed after verification; concurrent movement changes on main are preserved, with backup/preservation proof at `Artifacts/weapon-visual-integration/`.

| Check | Actual result / retained run relative to durable evidence root |
|---|---|
| Contracts / Generation | 76/76 / 402/402 PASS; baseline `724d722` dirty implementation runs listed above. Final generation `20261115T182938006Z-dea6b604`. |
| Unity EditMode | 57/57 PASS, zero skipped; `m0-foundation/724d722…/tests-editmode-20261115T182801521Z-45542c75/`. |
| Unity PlayMode | **21/21 PASS**, zero skipped/inconclusive; `m0-foundation/b8235a3…/tests-playmode-20261115T183845486Z-2e00d975/`. |
| Native packages | **8 PASS**, 39 filtered publication regressions PASS; `m8-runtime-composition/b8235a3…/compile-gamecontent-20261115T183138397Z-c56a04bd/`. All non-navigation payloads equal the pure publisher; gameplay roots are unchanged by these visual changes. |
| Clean IL2CPP Client | PASS, `sourceDirty=false`; `m0-foundation/b8235a3…/build-client-20261115T184138827Z-1d7c16eb/`. |
| Release smoke | PASS; `m0-foundation/b8235a3…/smoke-client-20261115T184348602Z-cae902f1/`. Boot/shutdown only, not manual gameplay. |
| Package / installer | PASS, native navigation required; `m11-playable-release/b8235a3…/package-20261115T184240651Z-ec158f97/` and `installer-20261115T184423619Z-a8b753df/`. Extraction and corrupt-content rehearsals PASS; rollback `SkippedNoPrevious`. |
| Final source renders | Eight PNGs, reviewed for gross geometry/material defects; `m0-foundation/b8235a3…/capture-arsenal-20261115T184052474Z-832f46f4/`. Dirty flag is the test-created empty Resources metadata, no runtime code change; this is source diagnostic lighting, not a gameplay capture or named VD review. |
| Provenance / schema / docs | PASS: 802 entries / 401 GUIDs; 19 migration/schema cases; 35 specification assertions / 17 JSON; docs links/hash inventory and diff whitespace. |
| Server / hardware / manual | Fresh Server build not run for this offline presentation change. Named four-slot first-person/world gameplay, installer upgrade, reference captures, P05 and acceptance remain Pending / NotClaimed. |

Failure history retained: first native build exhausted disk while copying `GameAssembly.pdb`; incremental retry compiled successfully but had the test-created empty Resources metadata (`sourceDirty=true`). Removing only this task's failed player output and empty test folder allowed the final clean build above. The task's generated Unity Library cache was removed after builds/captures to recover disk space; no installed package, curated source or generated payload was edited to bypass provenance. All failure reports remain. The preview contains the weapon assignment; concurrent uncommitted soldier/motor work is not relabelled as part of this binary.

Package ZIP SHA256 `923d2614f6820e42fa85eea4130ac27f638f64846b3602a4ae10a7cc740cd0b5`; source hash `0de06fdd6f6a802aed8a12a28169aaa59bc49595c859b8497109a5db50456893`; content closure `6e24f0c55221a1ece738544777bf57cf5b275ef50ed876bd223c66e96dcb774d`; index `b92af46fa08e0b6767765f774b9c54e0269e615ef410ddac0d400c3fd07929ba`. No Battlefield V parity or release/visual/performance acceptance is claimed.

### Delivery 0.3.15 (2026-11-15)

Clean binary/content source **`d51e377d4d68c2dde305d6c7935f3c99c788316f`**. It adds everything merged since 0.3.14: articulated first-person hands and procedural reflections, spatial combat audio, T090 bot tactics, motor corner-launch fix and slide pose, rifle shoulder framing, and the Oil Depot third map (ADR-071). It also includes the owner-approved B02 `routeHash` refreeze (ADR-071 addendum, `ea09345`) and a bounded retry for atomic cache-file replacement (`d51e377`). Windows installer **0.3.15**, **36,927,184 bytes**, SHA256 **`3ed1e4476cd13a05829cafbcbd2dcfe09111d7a868ee10e3920ae2c3c3834a6f`**. Convenient delivery: `Artifacts/deliveries/Shooter-Setup-0.3.15.exe`. Stable per-user AppId `B01E0F69-2123-4D91-AB59-88864A944E39` is unchanged; predecessor is 0.3.14. Locked Unity 6000.3.28f1 / 8f082d2fe476; Inno Setup 6.7.3.

Before the build, the repository was consolidated: the merged `codex/audio-pass` branch and its worktree, two superseded stashes and two empty worktree folders were removed; the worktree's ignored evidence was copied without overwrite into the main `Artifacts/`.

| Check | Actual result / retained run |
|---|---|
| Pure lanes | Contracts, Game, Maps, Simulation, SourceProvenance, docs, fixtures and contract lock PASS at `e2b8b69`. Generation 424/425 there (B02 route freeze); after the refreeze 425/425 PASS at `ea09345` and `d51e377`; Maps and provenance re-run PASS at `d51e377`. |
| Native packages | **12 PASS** (3 maps × 4 profiles), `nativeUnityNavBake=PASS`, `sourceDirty=false`; `m8-runtime-composition/d51e377…/compile-gamecontent-20261115T200602339Z-e1e693e4/`. |
| Clean IL2CPP Client | PASS, `sourceDirty=false`; `m0-foundation/d51e377…/build-client-20261115T200801637Z-cd6db336/`. |
| Release smoke | PASS; `m0-foundation/d51e377…/smoke-client-20261115T201353735Z-2a3da4f6/`. Boot/shutdown only, not manual gameplay. |
| Package / installer | PASS, native navigation required, 902 inventory files; `m11-playable-release/d51e377…/package-20261115T201219186Z-23ff7a9b/` and `installer-20261115T201246187Z-744c9199/`. Extraction and corrupt-content rehearsals PASS; rollback `SkippedNoPrevious`. |
| Not run | Unity EditMode/PlayMode, Server build, benchmarks/reference captures, actual install/upgrade/settings preservation, named Oil Depot playtest. All remain Pending / NotClaimed. |

Failure history retained: three native compiles at `ea09345` failed in the final .NET republish with `Unable to remove the file to be replaced` (`nav-provenance.json` twice, `catalog.json` once), each leaving an orphan stage `.tmp`. The cause is an external transient sharing lock; it was not reproduced outside the publisher and no lingering editor/dotnet process held the files. `d51e377` routes the three staged writes through `MapPackagePublisher.CommitStagedFile` (bounded IOException retry, stage cleanup). The failed runs remain under `m8-runtime-composition/ea09345…/`.

Package ZIP SHA256 `815977a8b8f094925949cb9008864f2e503674896adc957cfd577b47b1551f24`; source hash `6fbddf5f2cf6f90a62f4c530e207c944e96365e519bf5c038035fff1f74485a8`; content closure `5c32c37f8287d2b6deb9b3e2fd4cd7c41a82c71ffba09c05158ba90926a7396c`; index `aba6dbbc5ee4ce9dc20b814884548ceb5b194169ae092dc5c3ef997f5ca9c9f0`. No release, visual or performance acceptance is claimed.

### Delivery 0.3.16

Clean binary/content source **`7e54be9ae8ff720baccf5aab221bf5cabfb6bc9b`**. It adds everything merged since 0.3.15: Oil Depot petroleum dressing, combat-feel auto-reload/empty-grenade/bot stuck rescue, unique bot first names, ADR-072 DefinitionId weapon profiles, kill-feed weapon/headshot icons, life-scoped multi-kill/headshot HUD badges, ADR-074 compact 64 × 80 m arenas with distinct layouts, and the ADR-040 last-weapon fixture LF lock refreeze. Windows installer **0.3.16**, **37,380,820 bytes**, SHA256 **`03e50de130978f98e7fb524e583e3e73e7cb1b03c24ed4c7b6518bf1ae5841cb`**. Convenient delivery: `Artifacts/deliveries/Shooter-Setup-0.3.16.exe`. Stable per-user AppId `B01E0F69-2123-4D91-AB59-88864A944E39` is unchanged; predecessor is 0.3.15. Locked Unity 6000.3.28f1 / 8f082d2fe476; Inno Setup 6.7.3.

| Check | Actual result / retained run |
|---|---|
| Pure lanes | Game **96/96**, Maps **68**, Generation **437**, SourceProvenance **828/414** PASS at clean `7e54be9` (`m8-runtime-composition/7e54be9…/20261115T222351628Z-3d80aa99`, `test-maps-20261115T222429628Z-8abef4d6`; `m1-procedural-feasibility/7e54be9…/20261115T222544155Z-b028c807`). |
| Native packages | **12 PASS** (3 maps × 4 profiles), `nativeUnityNavBake=PASS`, `sourceDirty=false`; `m8-runtime-composition/7e54be9…/compile-gamecontent-20261115T222717623Z-4c1f5810/`. |
| Clean IL2CPP Client | PASS, `sourceDirty=false`; `m0-foundation/7e54be9…/build-client-20261115T222905078Z-266f7d6b/`. |
| Release smoke | PASS; `m0-foundation/7e54be9…/smoke-client-20261115T223246495Z-a1412ca6/`. Boot/shutdown only, not manual gameplay. |
| Package / installer | PASS, native navigation required, 956 inventory files; `m11-playable-release/7e54be9…/package-20261115T223254515Z-edab47ab/` and `installer-20261115T223324333Z-7960e785/`. Extraction and corrupt-content rehearsals PASS; rollback `SkippedNoPrevious`. |
| Not run | Unity EditMode/PlayMode, Server build, benchmarks/reference captures, actual install/upgrade/settings preservation, named compact-map playtest. All remain Pending / NotClaimed. |

Package ZIP SHA256 `4d9326ae4e43ab9e348c567ecffca59dc245c5ec1826101395fdddba686f2ec1`; source hash `e27dcaf30098f88b2c3a9ec7154a687db12e10e971e56b7d32a85eabd1b49032`; content closure `10162c185d48bbd1491df5c5f9370e323b2d21dbf5057bd1282a5cdac1a4e6f4`; index `89fc582497d8d2c70b0f2db09d3aa6d823cc06a23c0589b6dfbfc0b220980e8b`. No release, visual or performance acceptance is claimed.

### Delivery 0.3.17

Clean binary/content source **`1676ff88a0a0dffeabbb7859d441f5fd66293751`**. It adds everything merged since 0.3.16: ADR-075 third-party provenance and FastNoiseLite surfaces, ADR-076 offline-only scope, code-built InputActionMap, Shooter.VectorMath, ADR-077/078 weapon definition files and the shared weapon package, ADR-079 engine toolchain lock, ADR-080 code-built post-processing/HDR/SSAO tiers, ADR-081 baked AO volumes, ADR-082 parametric rifle parts, ADR-083 map registry and `map.arena` layouts, ADR-084 SDF UI primitives and HUD fixes, rifle hip framing, ADR-085 SDF icon atlas and ADR-086 animated debrief/front-end motion. Windows installer **0.3.17**, **36,541,803 bytes**, SHA256 **`7701fdd83cb387ec0a8cbb8f4c28108afb224c081980284fb2d06363e7df166b`**. Convenient delivery: `Artifacts/deliveries/Shooter-Setup-0.3.17.exe`. Stable per-user AppId `B01E0F69-2123-4D91-AB59-88864A944E39` is unchanged; predecessor is 0.3.16 (monotonic check against its installer report PASS). Locked Unity 6000.3.28f1 / 8f082d2fe476; Inno Setup 6.7.3.

| Check | Actual result / retained run |
|---|---|
| Pure lanes | Game **99/99**, Maps **72**, Generation **508**, SourceProvenance **932/466** PASS at clean `91dfaef` (`m8-runtime-composition/91dfaef…/20261116T202847191Z-2f697849`, `test-maps-20261116T202926393Z-dcbf318d`; `m1-procedural-feasibility/91dfaef…/20261116T203043273Z-942d3993`). `1676ff8` only adds docs and `Tools/Capture-UiReview.ps1`; no linked source changed. |
| Native packages | **12 PASS** (3 maps × 4 profiles), `nativeUnityNavBake=PASS`, `sourceDirty=false`; `m8-runtime-composition/1676ff8…/compile-gamecontent-20261116T203423312Z-180f9090/`. An earlier identical compile at `91dfaef` recorded `sourceDirty=true` because commit `1676ff8` was being made in the checkout when it started; it is not used. |
| Clean IL2CPP Client | PASS, `sourceDirty=false`; `m0-foundation/1676ff8…/build-client-20261116T203628981Z-02287b71/`. |
| Release smoke | PASS; `m0-foundation/1676ff8…/smoke-client-20261116T203705716Z-640b7b3d/`. Boot/shutdown only, not manual gameplay. |
| Package / installer | PASS, native navigation required, 760 inventory files; `m11-playable-release/1676ff8…/package-20261116T203714090Z-20f733d9/` and `installer-20261116T203731483Z-0cee3ad7/`. Extraction and corrupt-content rehearsals PASS; rollback `SkippedNoPrevious`. |
| Not run | Unity EditMode/PlayMode, Server build (postponed, ADR-076), benchmarks/reference captures, actual install/upgrade/settings preservation, playtest of this build. All remain Pending / NotClaimed. |

Package ZIP SHA256 `8988cc140bccc374f53d64c80a86d6051fb2570cffd7774893837b58a3e51090`; source hash `aaa2fdc7e370c5906a9dd156b701e86a0b6c80c40046cb16c20d1a41bf56bc41`; content closure `222d46cdd928e086c5b41e082a88ed2bd9194840a0975aae6d133068f18c4cab`; index `d84e129d6ef00bc4511338dba084070bef745e6518b1f60b51db556452e63483`. No release, visual or performance acceptance is claimed.

## Workspace cleanup evidence loss — 2026-11-15

A manual disk cleanup deleted 40 ignored per-commit run folders under `Artifacts/m0-foundation/` and `Artifacts/m11-playable-release/` (≈5.5 GB). Its reference check matched only full 40-character hashes, so runs cited in docs by 7-character short hash were deleted too. The deletion bypassed the Recycle Bin; the raw files are **unrecoverable** and can only be rebuilt from their source commits. The recorded results, hashes and run IDs in the handoffs stand as written, but their raw files no longer exist:

| Short hash | Deleted roots | Cited for |
|---|---|---|
| `7d0f9e6` | m0-foundation, m11-playable-release | Retained intermediate 0.3.3 installer/package and its build runs (this handoff). `Artifacts/visual-design/7d0f9e6/player-review/` is intact. |
| `075c548` | m0-foundation, m11-playable-release | Package/installer whose native identity check aborted all captures (ADR-043 context). `Artifacts/map-packages-native-mono-defect-075c548/` is intact. |
| `0aa57aa`, `3d67279` | m0-foundation | Game/Simulation pure runs and scene compile evidence "under 9f2219f / 0aa57aa / 3d67279 artifact roots"; the `9f2219f` root is intact. |
| `a190fc5`, `cbd359b`, `4e71bea` | m0-foundation | Generation/Game/Maps, Simulation and base-commit pure-test reports. |
| `585dbcd` | m0-foundation | T068 presentation test runs (product-state audit). |
| `eb81151` | m0-foundation | Test/build runs at the T078 merge commit. |
| `28df022`, `9f73624` | m0-foundation | Rejected prescribed attempt and failed sandbox restore (see M0 handoff). |
| `2cbed1a` | m0-foundation | Runs at the B01-materials collection commit (see M1 handoff); the summary in `Artifacts/m1-continuation/` is intact. |

No PASS/FAIL/Pending status changes because of this loss; any claim that depended on re-inspecting these raw files must be re-produced, not assumed. Future cleanup must use `Tools/Clean-Artifacts.ps1` ([runbook](../../bootstrap-runbook.md#disk-policy)), which keeps runs cited by full or short hash. Its first dry run after the loss reported only empty leftover folders and kept 24 GB of cited/recent evidence.

## Oil Depot visual identity pass — 2026-11-15

Owner report: Oil Depot looked the same as the existing maps. Cause: it reused depot-yard materials, lamps, fences and curbs, and its "octagon" tanks were square boxes. This pass is visual only. `OilDepotDressing.cs` is appended by `MapSolidsMesh.Build(plan, mapId)` (`MapPackageBuilder` now passes `mapId`). It adds round 32-sided tank shells (the square drum boxes are no longer drawn; their collision still applies), wall pipe racks, overhead pipe bridges, pump-house roof plant, a loading gantry and an out-of-bounds tank skyline with a flare stack. Two new accent roles, `TankWhite`/`SafetyYellow`, are added to `MapSolidsMaterialRole` and `ProductSurfaceMaterial.ArchitecturalAccents`. The design is original and does not reproduce any commercial map. Gameplay collision boxes, collision/nav hashes, routes, spawns, seeds and the Compound/Depot Yard meshes are unchanged.

**Checks (software, dirty tree on e89eb9e):** `Test-Generation.ps1` **430/430** PASS (`Artifacts/m1-procedural-feasibility/e89eb9ee…/20261115T204214795Z-36c68289`), `Test-Maps.ps1` **51/51** PASS, `Test-SourceProvenance.ps1` PASS. New `OilDepotDressingTests` cover identical collision/nav, round shells enclosing the drum collision, determinism and the vertex budget. `Compile-GameContent.ps1 -Map oil -Force` **PASS**: 4 packages, software-grid NVB1 (`Artifacts/m8-runtime-composition/e89eb9ee…/compile-gamecontent-20261115T204511761Z-57628ef9`). Offline three.js preview renders of the packaged mesh were reviewed. **Pending:** in-engine look under URP lighting, Unity EditMode/PlayMode, Client build/installer, native nav publication and the named Oil Depot playtest. Known limitation: at the tank cardinal faces the round shell sits up to ≈0.85 m outside the box collision, so a player hugging the tank can clip slightly into the visual shell.

## Game-v1 lock LF refreeze — 2026-11-15 (ADR-040 addendum)

`Tools/Test-Game.ps1` failed its identity pre-check on every clean LF checkout (CI, worktrees) with "Game-v1 fixtures differ from frozen baseline"; the Game tests themselves passed. Cause: `42ae931` froze `docs/game-fixtures/user-settings-last-weapon.valid.json` in `game-contract-lock.json` from CRLF bytes (`b8976f3f…`); the committed LF blob hashes to `966b8455…`. All 19 lock entries were compared with their committed LF blobs and only this one differed. It was refrozen with the ADR-040 guard (replace only when the old hash equals the LF→CRLF hash of the committed blob). No fixture, source or contract version changed.

**Checks (clean worktree):** `verify_game_contract_lock.py` PASS (12 sources / 7 fixtures); `Tools/Test-Game.ps1` **88/88** PASS including the lock pre-check (`Artifacts/m8-runtime-composition/129a0ad8…/20261115T220654143Z-f1a8472f`, dirty tree on `129a0ad` with only this change); `docs/fixtures/verify_fixtures.py` and `docs/verify_docs.py` PASS after the manifest refresh. Retained binaries and evidence keep their identities.
