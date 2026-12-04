# M11 — Playable build and acceptance — handoff

Evidence log for M11, newest first. Each delivery and change records identities, results and what stays Pending. Records before 2026-11-27 (deliveries up to 0.3.25) are in git history. Current status is in [next playable build](../../next-playable-build.md) and gates are in [acceptance](../../acceptance.md).

## Delivery 0.3.34 — 2026-12-04

`Tools/Deliver.ps1 -ForceContent -SkipTests -ReleaseVersion 0.3.34` on clean `f6b10e4` PASS (`m11-playable-release/f6b10e4…/deliver-20261204T180617489Z-e4652850`). It carries ADR-154 to ADR-160 on top of 0.3.33: frame cost round three and the render-scale setting, licensed map props and vehicles, building surfaces, door and window joinery, the licensed textured soldier body, and the removal of the gun, soldier and hand generators, weapon skins, networking and the server target.

**Steps:**
- Native content and IL2CPP Client: `m8-runtime-composition/f6b10e4…/compile-gamecontent-20261204T180617708Z-1bacace9`, `m0-foundation/f6b10e4…/build-client-20261204T180645767Z-d162403e`.
- Smoke PASS (`smoke-client-20261204T180826192Z-e52bde44`), with product map loads.
- Package PASS (`package-20261204T180911339Z-2e63864b`).
- Installer `Shooter-Setup-0.3.34.exe`: 233,780,733 bytes (205,126,533 for 0.3.33), SHA-256 `ae4c6e442a5b808cde9820c5256276226ba111f258620c458b507e686e716189`, workspace clean (`installer-20261204T180917723Z-b3edf445`). It is copied with its report to `Artifacts/deliveries/`.
- A first run on `b5f24ac` built and smoked but its package was rejected as dirty: the player build rewrote the URP SSAO prefilter fields of `Balanced.asset` and `High.asset` (ADR-154 moved SSAO to the depth source after 0.3.33). `f6b10e4` records those fields; nothing else differs between the two commits.

**Diagnostic look (not acceptance):** `Tools/Capture-UiReview.ps1` on the built client started a Harbour match (`Artifacts/visual-design/delivery-0.3.34/check`). The frames show the map with brick surfaces and a truck prop, the licensed first-person arms and AK-47 with the generated collimator, a licensed third-person soldier holding a gun, the HUD and kill-feed weapon icons.

**Published:** GitHub pre-release `v0.3.34` (tag on `f6b10e4`) with the installer and its `.sha256`. The site and README point at it. The site screenshots were not retaken and still show 0.3.33.

**Tests:**
- Pure `Test-All.ps1` PASS on `b5f24ac` (inside the first Deliver run) and on `027fa2b` (`test-all-20261204T174055201Z-e4b3702c`).
- Unity EditMode PASS (`m0-foundation/027fa2b…/tests-editmode-20261204T174254461Z-3c7a1ffa`) and PlayMode PASS on `027fa2b`. `f6b10e4` differs from that tree only by the two prefilter assets and `provenance.json`; the Unity lanes were not rerun on it.
- Docs, provenance and credits checks PASS on `f6b10e4`.

**Pending / NotClaimed:**
- an install and upgrade over 0.3.33;
- owner review in play of every map, the licensed soldier body, props, building surfaces and joinery, and every gun in first and third person after the generator removal;
- a real-client play log at High showing no match-start freeze (ADR-151, ADR-154);
- the upstream credit of the DuqueCD7 gun meshes;
- the TDM-5v5 Low benchmark;
- REL01–REL06.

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
