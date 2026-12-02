# Next playable build — current state and remaining work

This is the only page that tracks current status: the build, open findings, open tasks and the order of remaining work. Other pages link here and do not repeat status. Exact identities and evidence are in the [M11 handoff](milestones/m11-playable-release/handoff.md). Gates and scenario IDs are in [acceptance](acceptance.md).

## Current build

**Latest installer: 0.3.30 (2026-11-28).**
- Installer: `Artifacts/deliveries/Shooter-Setup-0.3.30.exe`, from clean source `19dd462` ([delivery evidence](milestones/m11-playable-release/handoff.md#delivery-0330--2026-11-28)). Published as the GitHub pre-release `v0.3.30`.
- Contents beyond 0.3.29 (`83b381b`), all first-person and grip work under [ADR-129](decisions.md#adr-129--accepted-licensed-first-person-arms-wrapped-support-grips-strafe-clip-facing-and-grenade-start-contact), checked in recordings of the real client:
  - support hands on the real handguard of every long gun, for the player and the bots ([handoff](milestones/m11-playable-release/handoff.md#adr-129-follow-up-rifle-hands-on-the-real-handguard-and-grip--2026-11-28));
  - the gun hand on each gun's measured, raked pistol grip;
  - forearms from the lower screen corners, and reloads lifted into view with a magazine-grab and overhand support hand ([handoff](milestones/m11-playable-release/handoff.md#adr-129-follow-up-first-person-arms-in-the-real-client--2026-11-27));
  - a higher, inward sidearm hip pose ([handoff](milestones/m11-playable-release/handoff.md#adr-129-follow-up-sidearm-hip-view--2026-11-27)).
- Passed: native packages, IL2CPP Client, smoke, package and installer builders. On the delivered source: Unity EditMode 114/114, PlayMode 35/35, pure lanes.
- Still Pending: an actual install and upgrade over 0.3.29, a playtest of this build (owner review of the first-person hands on every weapon, sidearm balance, and the 0.3.28 items), the TDM-5v5 Low benchmark, and all acceptance.

## Product and scope

The deliverable is a source-matched Windows x64 installer with [in-place upgrades](features/windows-installer.md). ZIPs are internal artifacts only.

The installed game launches offline into the main menu. The player picks:
- a map: Old Town, Harbour or Oil Depot ([maps](features/tdm-map-layouts.md));
- Team Deathmatch;
- a team size: 5v5, 8v8, 10v10 or 15v15.

Match rules:
- The human joins Team 1 with 9–29 bots.
- First team to 150 kills wins, or the match ends after 15 active minutes ([rules](features/team-deathmatch.md)).
- Movement, every weapon slot, death/respawn, pause, live and final tables, replay and settings must all work.

Native 1280×720 Low at 30 FPS on the reference machine is an acceptance gate. 60 FPS is a stretch goal.

Networking is parked ([ADR-076](decisions.md#adr-076--accepted-offline-only-scope-and-bounded-local-evidence)). See [vision](vision.md).

A delivered installer is a **test candidate**, not proof of playability. Any observed functional blocker means a build cannot be called proven playable.

## Open findings

| ID | Finding | Status |
|---|---|---|
| C02 | Runtime NavMesh load cost and clearance | Bakes are native and deterministic. The runtime install build measured 5.7–6.4 s per map in the editor ([ADR-133](decisions.md#adr-133--accepted-pre-built-content-prebuilt-navmesh-install-data-block-compressed-map-surfaces-and-a-presentation-features-sidecar)); native content now ships it prebuilt. Player load cost on the reference laptop and clearance on all three maps still need measurement (T067/T070). |
| C04 | No proven gameplay handoff | The formal T071 matrix has not been recorded. |
| C05 | Visual, device and performance acceptance | Named visual review, device reviews, reference captures and soaks are Pending. P05: see the [defect inventory](visual-defect-inventory.md). |

C01 (native NavMesh publication) and C03 (truthful path outcomes) are resolved.

## Open tasks

| Task | Remaining |
|---|---|
| T067 content/navigation | Named route/spawn evidence on all three maps, collected with T071 |
| T068 authority presentation | FIX05 player captures and named visual review |
| T069 preferences | Named UI/control/display/audio review, real Keep/Revert, 20 load/replay cycles |
| T070 measurement | Reference captures and soaks on the final build (PendingHardware). Per-tick managed allocation still fails the zero-allocation gate. |
| T071 owner playtest | The formal matrix on the newest installer |
| T073 installer | Actual installed upgrade, INS01 on a clean machine, INS04 mid-copy interruption, the interactive wizard ([status](features/windows-installer.md#implementation-status)) |
| T062 P05 soldier | Named visual review. P05 visual acceptance stays FAIL until then. |
| T065 final acceptance | REL01–REL06 and FIX01–FIX14 on one stable final build ([sequence](acceptance.md#final-acceptance-sequence-t065)) |
| T093 runtime rig correction | Collision-backed ground for remote soldiers, per-profile support grip, bounded head look-at |
| T094 spatial audio | Not started: Steam Audio spike behind the stereo mixer, with a native-binary allowlist |
| T095 audio placeholders | Replace the bullet flyby, defeat stinger and outdoor ambience ([steps](features/audio.md#follow-up-placeholders)), then an owner listening review |
| T195 architecture and pipelines (owner-assigned 2026-11-19) | **Phase 1 (pipeline and disk) landed**: build debug folders removed, hard-linked staging, opt-in ZIP, shared pure/native map payloads, cached Core RP check, wrapper pruning and CI caches ([runbook](bootstrap-runbook.md#content-build-package-and-installer)). **Phase 2 landed** ([ADR-120](decisions.md#adr-120--accepted-parked-networking-behind-a-define-and-build-once-pure-lanes)): `Test-All.ps1` over `Tools/Shooter.Pure.slnx`, Networking behind `SHOOTER_NETWORKING` with its own `Test-Networking.ps1`, `Compile-GameContent -AndBuildClient` and `Deliver.ps1`. **Phase 3 in progress:** landed the read-only session port (`Game.SessionPorts`), per-actor view state, generated kill-feed/report tables, tick phases, token-hashed feature lock with refreeze commands for every lock ([ADR-121](decisions.md#adr-121--accepted-feature-lock-hashes-c-code-tokens-and-every-lock-has-a-refreeze-command)) and mode rules as data ([ADR-122](decisions.md#adr-122--accepted-mode-rules-as-data-and-team-indexed-kills-game-v1-additive)). Also landed: `CombatAiDirector`, `ProductSessionView` and `ProductShellHost` split by concern into partial files, and table-driven client modes. Not pursued: a diagnostics define, because the gallery and rig tools run from the client build. Pending: a client build, delivery and playtest of this source. |
| T196 unified front-end visual system (owner-assigned 2026-11-19, [ADR-123](decisions.md#adr-123--accepted-unified-front-end-visual-system)) | **Landed in source:**<br>• UI tokens with contrast and literal guards<br>• frame language, shared header and key-hint footer<br>• pure Main, Settings and Armory layouts<br>• real-map rooftop vista behind the menus<br>• restyled Setup, Armory, Settings, Loading, Pause, Confirm, Recovery, Results and the HUD<br>• brand emblem app icon (native per size)<br>• generated installer icon and wizard art<br><br>**Pending:**<br>• a client build and installer of this source<br>• 720p/1080p captures at 100%/150%<br>• the menu frame time on the reference laptop (PendingHardware)<br>• named owner review (VD7, REL03, UI02) |
| T232 licensed authored soldiers (owner-assigned 2026-11-27, [ADR-124](decisions.md#adr-124--accepted-licensed-authored-art-track-characters-first)) | **Landed in source:**<br>• ADR-124 art track: `Tools/art-sources.json` pins, provenance and player-build guards, code-owned import settings<br>• `AuthoredSoldierBody`: clip locomotion and death on a code-built Playables graph, procedural upper body retargeted onto the humanoid, hands solved onto the grips<br>• generated `SoldierGearKit` (helmet, goggles, plate carrier or chest rig, pouches, backpack, belt, knee pads) on the humanoid bones<br>• deterministic variant pick per actor; release credits<br><br>**Landed with art:** CC0 Quaternius Modular Men Swat body in six variants, Modular Men and Universal Animation Library clips; EditMode 102/102 including authored hit-volume alignment (`Tools/Capture-SoldierSkins.ps1` renders the review sheet).<br><br>**Pending:**<br>• in 0.3.26 (client build PASS); in-game review and the TDM-5v5 benchmark on the reference laptop<br>• P05/REL03 named owner review |
| T233 licensed fire and smoke (owner-assigned 2026-11-27, [ADR-126](decisions.md#adr-126--accepted-licensed-fire-and-smoke-flipbooks-and-burning-wrecks)) | **Landed in source:**<br>• six CC0 Unity Labs flipbooks pinned in the art track, code-owned import settings, `FxArtCatalog` with no fallback<br>• licensed grenade fireball, fire puffs, muzzle fire ball, gun smoke, blast smoke and dust, impact and footstep dust<br>• frame blending, smoke lighting and fire glow in `CombatParticle`<br>• burning wrecks on up to four map vehicles (two on Low)<br>• EditMode 105/105; `Tools/Capture-Fx.ps1` renders the review sheet ([record](milestones/m11-playable-release/handoff.md#adr-126-licensed-fire-and-smoke-flipbooks--2026-11-27))<br><br>**Pending:**<br>• in 0.3.26 (client build PASS); in-game review and the TDM-5v5 Low benchmark on the reference laptop (fill cost, RSK03)<br>• named owner review of the effects |
| ADR-125 lethal bolt snipers (owner request 2026-11-27, [ADR-125](decisions.md#adr-125--accepted-bolt-action-snipers-kill-on-any-hit)) | **Landed in source:** M24 SWS and M-TAC 338 kill with any hit at any range (`lethalOnHit`); pure lanes ([record](milestones/m11-playable-release/handoff.md#adr-125-bolt-action-snipers-kill-on-any-hit--2026-11-27)).<br><br>**Pending:** owner in-game balance check on 0.3.26 |
| ADR-127 M870 lethal up close (owner request 2026-11-27, [ADR-127](decisions.md#adr-127--accepted-m870-lethal-up-close-and-per-pellet-tracers)) | **Landed in source:** 8 × 100 pellets with full damage to 10 m (two torso pellets kill an armored soldier), a tracer per pellet, Armory damage bar clamp ([record](milestones/m11-playable-release/handoff.md#adr-127-m870-close-range-lethality-and-pellet-tracers--2026-11-27)).<br><br>Unity EditMode 105/105 and PlayMode 32/32 PASS.<br><br>**Pending:** not in an installer; owner in-game balance and tracer check, TDM-5v5 Low benchmark with the larger tracer cap |
| ADR-129 owner playtest fixes (2026-11-27, [ADR-129](decisions.md#adr-129--accepted-licensed-first-person-arms-wrapped-support-grips-strafe-clip-facing-and-grenade-start-contact)) | **Landed in source:**<br>• licensed first-person arms cut from the player's own authored body, gripping each gun's sockets (packaged gloves no longer drawn)<br>• bot support hands wrap each gun's own handguard; hand frames from the knuckles<br>• strafe clips measured from the drawn facing, with speed-matched cadence and reversal crossfade<br>• grenades no longer jump to the map origin after a bounce, and a throw against a wall starts outside it<br><br>Pure lanes, EditMode 112/112 and PlayMode 35/35 PASS ([record](milestones/m11-playable-release/handoff.md#adr-129-first-person-arms-grips-strafes-and-grenades--2026-11-27)).<br><br>**In 0.3.28;** the trigger-hand follow-up is in 0.3.29. **Pending:** owner in-game review (VD3 arms, bot strafes and grips, grenades near walls); TDM-5v5 Low benchmark |
| ADR-130 sidearm lethality (owner request 2026-11-27, [ADR-130](decisions.md#adr-130--accepted-sidearms-kill-in-five-g17-and-three-golden-eagle-torso-hits)) | **Landed in source:** G17 40 damage (30 past 30 m), Golden Eagle 80 (64 past 40 m): five G17 or three Golden Eagle torso hits kill an armored soldier up close ([record](milestones/m11-playable-release/handoff.md#adr-130-sidearm-lethality--2026-11-27)).<br><br>**In 0.3.29.** **Pending:** owner in-game balance check (players and bots) |
| ADR-131 fight frame cost (owner report 2026-12-02, [ADR-131](decisions.md#adr-131--accepted-fight-frame-cost-native-floor-path-goals-and-culled-hidden-presentation)) | **Landed in source:**<br>• bot path goals sample the native floor (chest-height goals missed it on every map, so the C# fallback ran in the tick)<br>• packaged search ×25 faster with no allocation<br>• hidden soldiers and settled corpses skip the full pose<br>• hidden effects are not stepped<br>• skin variants prepared at load<br>• per-tick and per-event allocation trims<br><br>Pure lanes, EditMode 114/114 and PlayMode 38/38 PASS ([record](milestones/m11-playable-release/handoff.md#adr-131-fight-frame-cost--2026-12-02)).<br><br>**Pending:** not in an installer; TDM-10v10/15v15 Low benchmark on the reference laptop; owner fight playtest |
| ADR-132 frame cost round two (owner request 2026-12-02, [ADR-132](decisions.md#adr-132--accepted-frame-cost-round-two-frustum-pose-culling-batched-soldiers-avatar-pool-one-quad-minimap-and-play-log-attribution)) | **Landed in source:**<br>• soldiers posed by camera frustum and sun shadow, not by shadow-cascade visibility; fixed skin bounds<br>• soldier ambient in the renderer user value (SRP Batcher)<br>• avatar pool for respawns; impact decals built at load<br>• one-quad minimap distance field; no IMGUI layout pass<br>• shared immutable match snapshots and fewer per-tick copies<br>• High shadows 100 m / 3 cascades<br>• frame summaries add sim ms, ticks per frame, allocation, GC, poses and path ms; load phases logged<br><br>([record](milestones/m11-playable-release/handoff.md#adr-132-frame-cost-round-two--2026-12-02))<br><br>**Pending:** not in an installer; reference-laptop Old Town 10v10 play log at Low and High, TDM-10v10/15v15 Low benchmarks, owner check of soldiers at screen edges, respawns and the minimap. Followed by ADR-133 pre-built content, ADR-134 procedural visual uplift and ADR-135 CC0 environment art. |
| ADR-133 pre-built content (owner request 2026-12-02, [ADR-133](decisions.md#adr-133--accepted-pre-built-content-prebuilt-navmesh-install-data-block-compressed-map-surfaces-and-a-presentation-features-sidecar)) | **Landed in source:**<br>• NavMesh install data prebuilt by the native content stage and shipped beside the packages (the runtime build took 5.7–6.4 s per map in the editor)<br>• map surfaces published BC1/BC5/BC3 and uploaded as published; repeated planes uploaded once<br>• presentation-features sidecar replaces the player-side planner run<br>• skin prototypes kept across binds; weapon icon atlas traced on a worker; gridded soldier ground<br>• content-format and feature locks refrozen<br><br>([record](milestones/m11-playable-release/handoff.md#adr-133-pre-built-content--2026-12-02))<br><br>**Pending:** not in an installer; reference-laptop map load time with `source=prebuilt`; owner review of the compressed map surfaces; shader warm-up. |
| ADR-134 procedural visual uplift (owner request 2026-12-02, [ADR-134](decisions.md#adr-134--accepted-procedural-visual-uplift-lit-fogged-decals-and-particles-hdr-sun-disc-sky-ambient-and-quadrant-reflection-probes)) | **Landed in source:**<br>• decals lit by sun, shadow and sky, and fogged; particles fogged<br>• HDR sun disc in the sky; sky-derived directional ambient at the old level<br>• four box-projected quadrant reflection probes on Balanced/High<br>• `Tools/Capture-Maps.ps1` map review sheets<br><br>([record](milestones/m11-playable-release/handoff.md#adr-134-procedural-visual-uplift--2026-12-02))<br><br>**Pending:** not in an installer; owner visual review at Low and High; reference-laptop GPU cost; Harbour water. |
| ADR-135 CC0 environment art (owner decision 2026-12-02, [ADR-135](decisions.md#adr-135--accepted-licensed-cc0-environment-surfaces-and-hdri-skies)) | **Landed in source:**<br>• five ambientCG 1K PBR sets for the map roles (concrete, plaster trim, painted metal, soil, asphalt), tinted to each map's palette<br>• three Poly Haven 2K HDRI skies (Old Town partly cloudy, Harbour overcast, Oil Depot sunset) as skybox and reflections; the light follows the sky's sun<br>• 37 files pinned in two new art-track packs; code-owned import settings; `.jpg`/`.hdr` accepted by the art tooling<br><br>([record](milestones/m11-playable-release/handoff.md#adr-135-licensed-cc0-environment-art--2026-12-02))<br><br>**Pending:** not in an installer; owner visual review at Low and High (including Old Town's higher 47.7° sun); reference-laptop memory and frame cost. |
| ADR-136 round review fixes (owner request 2026-12-02, [ADR-136](decisions.md#adr-136--accepted-round-review-fixes-accent-colour-space-realtime-probes-kept-fog-variants-and-a-map-load-smoke)) | **Landed in source:**<br>• accent paints written in sRGB (they rendered up to ~10× off over the licensed sets)<br>• realtime reflection probes on every tier (they were off, which can stop the install-time map probes rendering)<br>• player keeps the linear fog variants (Custom fog stripping)<br>• `Smoke.ps1 -MapCacheRoot` loads all three maps and fails on a runtime NavMesh fallback, a non-licensed sky/surface, probes off or no fog; `Deliver.ps1` uses it<br><br>Unity EditMode 130/130, PlayMode 39/39, client build and the new map-load smoke PASS ([record](milestones/m11-playable-release/handoff.md#adr-136-round-review-fixes--2026-12-02)).<br><br>**Pending:** not in an installer; owner visual review of the accent paints, probe reflections and fog at Low and High.<br><br>**Remaining from the review, by importance** (measure first with the reference-laptop Old Town 10v10 log at Low and High):<br>1. ~~HDRI-derived ambient SH and fog colour~~ landed as [ADR-137](decisions.md#adr-137--accepted-hdri-sky-ambient-and-fog-from-the-photo); Harbour keeps its sun (owner decision)<br>2. ~~per-region probes for the map solids~~ landed as [ADR-138](decisions.md#adr-138--accepted-map-solids-split-into-probe-quadrants-on-balancedhigh-and-shadowless-ground) (Balanced/High; Low keeps one renderer)<br>3. ~~licensed surfaces on Low~~ landed as [ADR-139](decisions.md#adr-139--accepted-licensed-surfaces-on-low-packed-lit-mask-tier-anisotropy-and-a-512-px-low-mip-limit) (packed mask, tier anisotropy, 512 px on Low)<br>4. ~~ground tiling~~ landed as [ADR-140](decisions.md#adr-140--accepted-anti-tiling-for-upward-facing-map-surfaces); Harbour water slot (content ADR) still open<br>5. per-shot gunfire-hearing rays and other unbudgeted AI rays (owner review for budgets)<br>6. match-long `HashSet<string>` in `ProductAuthorityActionView`, per-frame HUD strings and scoreboard sort, ~150–250 IMGUI draws<br>7. soldier pose rate by distance; scope camera shadows/post on Low; shader warm-up<br>8. packaging check that the nav bundle covers every packaged map; 10v10 in the benchmark matrix |
| ADR-137 HDRI sky ambient and fog (owner request 2026-12-02, [ADR-137](decisions.md#adr-137--accepted-hdri-sky-ambient-and-fog-from-the-photo)) | **Landed in source:**<br>• each licensed sky's upper hemisphere, horizon and sun share measured from the pinned `.hdr` into `env-art.json` (`Tools/measure_env_skies.py`, checked in CI)<br>• the ambient probe takes the photo's colour and direction at the reviewed Trilight level<br>• distance and height fog fade into the photo's visible horizon (Harbour grey instead of amber)<br><br>EditMode 133/133, PlayMode 39/39, client build and map-load smoke PASS ([record](milestones/m11-playable-release/handoff.md#adr-137-hdri-sky-ambient-and-fog--2026-12-02)).<br><br>**Owner decision 2026-12-02:** Harbour keeps its 1.25 sun and defined shadows under the overcast sky.<br><br>**Pending:** not in an installer; owner visual review at Low and High. |
| ADR-138 map solids quadrants (owner request 2026-12-02, [ADR-138](decisions.md#adr-138--accepted-map-solids-split-into-probe-quadrants-on-balancedhigh-and-shadowless-ground)) | **Landed in source:**<br>• Balanced/High draw the map solids as four renderers clipped at the probe lines; each blends its own quadrant probe at 0.93 (was two west-side probes at 0.50 on every wall)<br>• Low keeps one solids renderer (same draws and triangles)<br>• ground pad and apron no longer cast shadows (every tier)<br>• capture tool logs map draws, triangles and probe blends<br><br>Pure lanes, EditMode 134/134, PlayMode 39/39, client build, map-load smoke (Low) and a High map install in the player PASS ([record](milestones/m11-playable-release/handoff.md#adr-138-map-solids-quadrant-split--2026-12-02)).<br><br>**Pending:** not in an installer; owner review on Balanced/High; High frame cost on the reference laptop (about 14–18 more map draws per view). |
| ADR-139 licensed surfaces on Low (owner request 2026-12-02, [ADR-139](decisions.md#adr-139--accepted-licensed-surfaces-on-low-packed-lit-mask-tier-anisotropy-and-a-512-px-low-mip-limit)) | **Landed in source:**<br>• each set's occlusion, roughness and metalness packed at import into one BC7 Lit mask (three surface textures per pixel instead of five)<br>• anisotropy follows the tier (2 / 8 / 16; Low was 8)<br>• licensed surfaces 512 px on Low through the `EnvironmentArt` mipmap limit group<br>• estimated surface texture memory about 29 → 21 MB (Balanced/High) and 5 MB (Low)<br><br>EditMode 136/136, PlayMode 39/39, client build and map-load smoke PASS ([record](milestones/m11-playable-release/handoff.md#adr-139-licensed-surfaces-on-low--2026-12-02)).<br><br>**Pending:** not in an installer; owner visual review; reference-laptop GPU cost and memory. |
| ADR-140 anti-tiling (owner request 2026-12-02, [ADR-140](decisions.md#adr-140--accepted-anti-tiling-for-upward-facing-map-surfaces)) | **Landed in source:**<br>• upward-facing map surfaces blend in a second, rotated tiling of the same albedo and normal across a ~27 m field, so the far yard no longer shows a grid<br>• walls and actors take no extra fetch<br>• `Capture-Maps.ps1` adds a grazing `ground` view<br><br>EditMode 136/136, PlayMode 39/39, client build and map-load smoke PASS ([record](milestones/m11-playable-release/handoff.md#adr-140-anti-tiling--2026-12-02)).<br><br>**Pending:** not in an installer; owner visual review; reference-laptop cost of the two extra ground fetches. |

Every feature from ADR-096 to ADR-130 is in the installer (ADR-131 onward is in source only). Each still needs owner review in play:

| ADR | Feature |
|---|---|
| ADR-102 / ADR-118 | Named arsenal |
| ADR-105 | Dropped weapons |
| ADR-106 / ADR-116 | Graphics |
| ADR-107 / ADR-115 / ADR-117 | Armory and sights |
| ADR-108 / ADR-113 / ADR-119 | Career |
| ADR-109 | Site-planned maps |
| ADR-110 | Body armor |
| ADR-111 | Knife and grenade |
| ADR-112 / ADR-114 | Hits and bots |

## Order of remaining work

1. **Deliver and install a new installer** of the ADR-131–136 source as a real upgrade over 0.3.30, and record a reference-laptop Old Town 10v10 play log at Low and High.
2. **T071 formal playtest on that installer.** Follow the [playtest guide](playtest-guide.md):
   - every map at 5v5, 8v8, 10v10 and 15v15;
   - at least one complete normal match per map;
   - results and replay;
   - recovery from missing or corrupt content;
   - a real prior-version upgrade.

   Record the named reviewer, identities, logs and every blocker. Send each defect to its owning task.
3. **Owner review in play** of every feature in the table above:
   - every gun and sight in ADS;
   - pickup and swap;
   - promotions, unlocks and perks from a fresh career;
   - spawn exits, bot routes and upper floors on every map;
   - armor versus headshots;
   - knife and grenade;
   - map colour and shadows at Low and High.
4. **T093, T094 and the T095 placeholders**, when the owner assigns them.
5. **T070, T062 and T065 on the final stable build:**
   - reference captures and soaks on the idle reference laptop;
   - named visual, UI, audio and display reviews;
   - the full match matrix;
   - the remaining INS checks.

   Missing reviewers, hardware or counters stay Pending/PendingHardware.

One integrator owns Bootstrap, Contracts, settings, locks, workloads and `coordination.json`. Keep Unity 6000.3.28f1 / URP 17.3.0, C0-v1 and Game-v1. A boundary change needs an ADR plus migrated fixtures before any consumer uses it.
