# Architecture decision records

**Statuses:**
- **Accepted:** an architectural requirement.
- **Provisional:** build as specified until its evidence gate resolves.
- **Parked:** kept in git without new work.

Changes append a dated superseding record, and old rationale stays in its record. Records are kept short: Context, Decision, Consequences. Implementation evidence lives in the milestone handoffs, and the full original text of every record is in git history.

Accepting a decision never certifies a runtime or hardware gate. The headings below are stable link anchors, because schemas, locks and generator output cite some of them, so never rename them.

## Index

| ADR | Status | Title | Superseded or amended |
|---|---|---|---|
| [ADR-001](#adr-001--accepted-unity-6-urp-rasterization) | Accepted | Unity 6 URP rasterization |  |
| [ADR-002](#adr-002--accepted-zero-authored-visual-source-assets) | Accepted | zero authored visual source assets | superseded by ADR-160 (licensed art first); track opened by ADR-124 |
| [ADR-003](#adr-003--accepted-compilerruntime-separation) | Accepted | compiler/runtime separation |  |
| [ADR-004](#adr-004--accepted-gameplay-independent-of-visual-quality) | Accepted | gameplay independent of visual quality |  |
| [ADR-005](#adr-005--accepted-60-hz-authoritative-simulation) | Accepted | 60 Hz authoritative simulation |  |
| [ADR-006](#adr-006--provisional-gameobjects-and-kinematic-motor) | Provisional | GameObjects and kinematic motor |  |
| [ADR-007](#adr-007--provisional-generated-humanoid-plus-analytical-ik) | Provisional | generated humanoid plus analytical IK | generated body superseded by ADR-124/159/160; the analytical IK stays |
| [ADR-008](#adr-008--provisional-transport-behind-pure-codec-port) | Provisional | transport behind pure codec port | parked by ADR-076 |
| [ADR-009](#adr-009--accepted-reproducible-source-not-universal-deterministic-physics) | Accepted | reproducible source, not universal deterministic physics |  |
| [ADR-010](#adr-010--provisional-bounded-compound-and-offline-first-scope) | Provisional | bounded compound and offline-first scope | scope replaced by ADR-033, ADR-076 |
| [ADR-011](#adr-011--provisional-exact-toolchain-resolved-at-m0) | Provisional | exact toolchain resolved at M0 | resolved by ADR-013 |
| [ADR-012](#adr-012--accepted-review-closure-defaults-revision-11) | Accepted | review closure defaults (revision 1.1) |  |
| [ADR-013](#adr-013--accepted-initial-m0-toolchain-and-explicit-engine-resource-curation) | Accepted | initial M0 toolchain and explicit engine resource curation |  |
| [ADR-014](#adr-014--accepted-initial-c0-source-freeze-and-failure-capture-lifecycle) | Accepted | initial C0 source freeze and failure capture lifecycle |  |
| [ADR-015](#adr-015--accepted-calibrated-release-measurement-and-immutable-evidence-review) | Accepted | calibrated release measurement and immutable evidence review | allocation hook replaced by ADR-042 |
| [ADR-016](#adr-016--accepted-conservative-render-budget-proof-and-continuous-thermal-conditioning) | Accepted | conservative render-budget proof and continuous thermal conditioning |  |
| [ADR-017](#adr-017--accepted-m0-owner-waiver-of-remaining-hardware-validation) | Accepted | M0 owner waiver of remaining hardware validation |  |
| [ADR-018](#adr-018--accepted-initial-p02-compiler-format-and-byte-cache-boundary) | Accepted | initial P02 compiler format and byte-cache boundary |  |
| [ADR-019](#adr-019--accepted-additive-m1-feature-recipes-and-reproducible-source-byte-lock) | Accepted | additive M1 feature recipes and reproducible source-byte lock |  |
| [ADR-020](#adr-020--accepted-versioned-first-visual-corrections-for-weapon-and-metal-generators) | Accepted | versioned first visual corrections for weapon and metal generators |  |
| [ADR-021](#adr-021--accepted-initial-material-benchmark-camera-and-central-cube-clarification) | Accepted | initial material benchmark camera and central-cube clarification |  |
| [ADR-022](#adr-022--accepted-versioned-soldier-spike-and-second-numeric-motion-baseline) | Accepted | versioned soldier spike and second numeric motion baseline |  |
| [ADR-023](#adr-023--accepted-owner-authorized-third-bounded-body-clearance-iteration) | Accepted | owner-authorized third bounded body-clearance iteration |  |
| [ADR-024](#adr-024--accepted-p05-soldier-visual-scope-stop-after-exhausted-clearance-iterations) | Accepted | P05 soldier visual scope stop after exhausted clearance iterations | search reopened by ADR-094/095 |
| [ADR-025](#adr-025--accepted-m1-owner-waiver-of-remaining-hardwareresource-validation-and-milestone-close) | Accepted | M1 owner waiver of remaining hardware/resource validation and milestone close |  |
| [ADR-026](#adr-026--accepted-m2-owner-waiver-of-remaining-hardwarereference-validation-and-milestone-close) | Accepted | M2 owner waiver of remaining hardware/reference validation and milestone close |  |
| [ADR-027](#adr-027--accepted-m3-owner-waiver-of-remaining-unity-tooling-and-hardwarereference-validation-and-milestone-close) | Accepted | M3 owner waiver of remaining Unity-tooling and hardwarereference validation and milestone close |  |
| [ADR-028](#adr-028--accepted-m4-owner-waiver-of-remaining-unity-tooling-and-hardwarereference-validation-and-milestone-close) | Accepted | M4 owner waiver of remaining Unity-tooling and hardwarereference validation and milestone close |  |
| [ADR-029](#adr-029--accepted-m5-unity-transport-behind-inetworkchannel-custom-prediction-retained) | Accepted | M5 Unity Transport behind INetworkChannel; custom prediction retained | parked by ADR-076 |
| [ADR-030](#adr-030--accepted-m5-owner-waiver-of-remaining-unity-tooling-and-hardwarereference-validation-and-milestone-close) | Accepted | M5 owner waiver of remaining Unity-tooling and hardwarereference validation and milestone close |  |
| [ADR-031](#adr-031--accepted-m6-owner-waiver-of-remaining-unity-tooling-and-hardwarereference-validation-and-milestone-close) | Accepted | M6 owner waiver of remaining Unity-tooling and hardwarereference validation and milestone close | parked by ADR-076 |
| [ADR-032](#adr-032--accepted-m7-owner-waiver-of-remaining-unity-tooling-and-hardwarereference-validation-and-milestone-close) | Accepted | M7 owner waiver of remaining Unity-tooling and hardwarereference validation and milestone close |  |
| [ADR-033](#adr-033--accepted-next-offline-playable-product-scope-and-staged-delivery) | Accepted | next offline playable product scope and staged delivery |  |
| [ADR-034](#adr-034--accepted-initial-game-v1-freeze-t035) | Accepted | initial Game-v1 freeze (T035) |  |
| [ADR-035](#adr-035--accepted-verified-release-map-packages-t055-boundary) | Accepted | verified release map packages (T055 boundary) |  |
| [ADR-036](#adr-036--accepted-usersettings-schema-2-shell-coverage-t060--fix09) | Accepted | UserSettings schema 2 shell coverage (T060 / FIX09) |  |
| [ADR-037](#adr-037--accepted-product-tdm-measurement-workloads-t063--fix12) | Accepted | product TDM measurement workloads (T063 / FIX12) |  |
| [ADR-038](#adr-038--accepted-persisted-release-catalog-t067--b03) | Accepted | persisted release catalog (T067 / B03) |  |
| [ADR-039](#adr-039--accepted-local-authoritative-sprint-slide-t072) | Accepted | local authoritative sprint slide (T072) |  |
| [ADR-040](#adr-040--accepted-lf-line-ending-identity-for-frozen-locks) | Accepted | LF line-ending identity for frozen locks |  |
| [ADR-041](#adr-041--accepted-inno-setup-per-user-installer-and-in-place-upgrade-t073) | Accepted | Inno Setup per-user installer and in-place upgrade (T073) |  |
| [ADR-042](#adr-042--accepted-native-c-allocation-counter-for-benchmark-runs) | Accepted | native C++ allocation counter for benchmark runs |  |
| [ADR-043](#adr-043--accepted-two-stage-native-navigation-publication) | Accepted | two-stage native navigation publication |  |
| [ADR-044](#adr-044--accepted-versioned-procedural-map-surface-publication) | Accepted | versioned procedural map surface publication | surfaces replaced by ADR-088/106/116 |
| [ADR-045](#adr-045--accepted-compact-tdm-arena-layouts-for-catalog-maps-t076) | Accepted | compact TDM arena layouts for catalog maps (T076) |  |
| [ADR-046](#adr-046--accepted-offline-product-client-recovers-from-frame-hitches) | Accepted | offline product client recovers from frame hitches |  |
| [ADR-047](#adr-047--accepted-relaxed-spawn-fallback-and-recoverable-spawn-failure) | Accepted | relaxed spawn fallback and recoverable spawn failure |  |
| [ADR-048](#adr-048--accepted-session-internal-pre-match-countdown) | Accepted | session-internal pre-match countdown |  |
| [ADR-049](#adr-049--accepted-non-gameplay-visual-architecture-boxes-for-map-solids-t078) | Accepted | non-gameplay visual architecture boxes for map solids (T078) |  |
| [ADR-050](#adr-050--accepted-packaged-architectural-surface-construction-t081) | Accepted | packaged architectural surface construction (T081) |  |
| [ADR-051](#adr-051--accepted-runtime-cover-probes-share-the-ai-ray-budget-t082) | Accepted | runtime cover probes share the AI ray budget (T082) |  |
| [ADR-052](#adr-052--accepted-packaged-first-person-glove-and-sleeve-props-t083) | Accepted | packaged first-person glove and sleeve props (T083) | geometry replaced by ADR-069/106 |
| [ADR-053](#adr-053--accepted-procedural-near-field-finish-triplets-and-hip-composition-t084) | Accepted | procedural near-field finish triplets and hip composition (T084) |  |
| [ADR-054](#adr-054--accepted-bot-footstep-hearing-wider-vision-and-a-readable-lethality-envelope-t085) | Accepted | bot footstep hearing, wider vision and a readable lethality envelope (T085) |  |
| [ADR-055](#adr-055--accepted-generated-pcm-combat-sample-banks-t086) | Accepted | generated PCM combat sample banks (T086) | source policy amended by ADR-096 |
| [ADR-056](#adr-056--accepted-last-weapon-quick-switch-q-and-local-only-muzzle-overlay) | Accepted | last-weapon quick switch (Q) and local-only muzzle overlay |  |
| [ADR-057](#adr-057--accepted-knife-and-grenade-loadout-slots-t087) | Accepted | knife and grenade loadout slots (T087) |  |
| [ADR-058](#adr-058--accepted-minimap-self-marker-and-temporary-gunfire-reveal) | Accepted | minimap self marker and temporary gunfire reveal | north-up map replaced by ADR-104 |
| [ADR-059](#adr-059--accepted-personal-scoreboard-score-and-combat-score-badges) | Accepted | personal scoreboard Score and combat score badges |  |
| [ADR-060](#adr-060--accepted-local-authoritative-tightness-stamina) | Accepted | local authoritative tightness (stamina) |  |
| [ADR-061](#adr-061--accepted-geometryweapon-102-mechanical-parts-and-denser-fire-fx-t088) | Accepted | geometry.weapon 1.0.2 mechanical parts and denser fire FX (T088) |  |
| [ADR-062](#adr-062--accepted-stereo-foundauthored-combat-wav-bank-and-per-kind-distance-t089) | Accepted | stereo found/authored combat WAV bank and per-kind distance (T089) | source policy amended by ADR-096 |
| [ADR-063](#adr-063--accepted-hit-region-damage-coefficients-one-shot-head) | Accepted | hit-region damage coefficients (one-shot head) |  |
| [ADR-064](#adr-064--accepted-knifegrenade-fp-special-actions-and-throw-presentation-t087-follow-up) | Accepted | knife/grenade FP special actions and throw presentation (T087 follow-up) |  |
| [ADR-065](#adr-065--accepted-screen-space-pip-rifle-scope-blurred-periphery) | Accepted | screen-space PiP rifle scope (blurred periphery) | replaced by ADR-103 |
| [ADR-066](#adr-066--accepted-non-commercial-ui-typeface-bank-barlow-condensed) | Accepted | non-commercial UI typeface bank (Barlow Condensed) |  |
| [ADR-067](#adr-067--accepted-soldier-motionv5-slide-pose-gait-stability-and-motor-corner-anti-launch) | Accepted | soldier motion.v5 slide pose, gait stability and motor corner anti-launch |  |
| [ADR-068](#adr-068--accepted-procedural-arsenal-visual-profiles-and-finishes) | Accepted | procedural arsenal visual profiles and finishes |  |
| [ADR-069](#adr-069--accepted-articulated-near-field-hands-and-global-analytic-reflections) | Accepted | articulated near-field hands and global analytic reflections |  |
| [ADR-070](#adr-070--accepted-bot-tactics-tranche-cover-peek-wall-hearing-ledge-strafe-route-spread-t090) | Accepted | bot tactics tranche (cover peek, wall hearing, ledge strafe, route spread) (T090) |  |
| [ADR-071](#adr-071--accepted-oil-depot-third-map-and-limited-elevated-routes) | Accepted | Oil Depot third map and limited elevated routes |  |
| [ADR-072](#adr-072--accepted-definitionid-weapon-profiles-catalog--visual-bind) | Accepted | DefinitionId weapon profiles (catalog + visual bind) | data form in ADR-077, ADR-102 |
| [ADR-073](#adr-073--accepted-life-scoped-multi-kill-and-headshot-hud-badges) | Accepted | life-scoped multi-kill and headshot HUD badges |  |
| [ADR-074](#adr-074--accepted-compact-64--80-m-arenas-with-distinct-per-map-layouts) | Accepted | compact 64 × 80 m arenas with distinct per-map layouts | layouts replaced by ADR-109 |
| [ADR-075](#adr-075--provisional-third-party-code-libraries-for-noise-runtime-rigging-and-spatial-audio) | Provisional | third-party code libraries for noise, runtime rigging and spatial audio |  |
| [ADR-076](#adr-076--accepted-offline-only-scope-and-bounded-local-evidence) | Accepted | offline-only scope and bounded local evidence | Networking build/test isolation amended by ADR-120 |
| [ADR-077](#adr-077--accepted-weapon-definition-files-generate-both-weapon-catalogs) | Accepted | weapon definition files generate both weapon catalogs |  |
| [ADR-078](#adr-078--accepted-shared-weapon-package-separate-from-map-packages) | Accepted | shared weapon package separate from map packages |  |
| [ADR-079](#adr-079--accepted-engine-toolchain-lock-separate-from-the-build-lock) | Accepted | engine toolchain lock separate from the build lock |  |
| [ADR-080](#adr-080--accepted-code-built-post-processing-hdr-and-ssao-per-quality-tier) | Accepted | code-built post-processing, HDR and SSAO per quality tier |  |
| [ADR-081](#adr-081--accepted-baked-ambient-occlusion-volume-per-map) | Accepted | baked ambient-occlusion volume per map |  |
| [ADR-082](#adr-082--accepted-geometryweapon-110-parametric-rifle-parts) | Accepted | geometry.weapon 1.1.0 parametric rifle parts |  |
| [ADR-083](#adr-083--accepted-map-registry-arena-layout-documents-and-the-generic-maparena-recipe) | Accepted | map registry, arena layout documents and the generic map.arena recipe |  |
| [ADR-084](#adr-084--accepted-analytic-sdf-ui-primitives-and-ui-motion-model) | Accepted | analytic SDF UI primitives and UI motion model |  |
| [ADR-085](#adr-085--accepted-generated-sdf-icon-atlas-with-mesh-traced-weapon-silhouettes) | Accepted | generated SDF icon atlas with mesh-traced weapon silhouettes |  |
| [ADR-086](#adr-086--accepted-animated-debrief-and-front-end-motion) | Accepted | animated debrief and front-end motion |  |
| [ADR-087](#adr-087--accepted-tactical-hud-craft-first-tranche) | Accepted | tactical HUD craft, first tranche |  |
| [ADR-088](#adr-088--accepted-seeded-noise-material-family) | Accepted | seeded noise material family |  |
| [ADR-089](#adr-089--accepted-weathered-map-surface-shading) | Accepted | weathered map surface shading |  |
| [ADR-090](#adr-090--accepted-packaged-procedural-decals-and-versioned-visual-layout-operations) | Accepted | packaged procedural decals and versioned visual layout operations |  |
| [ADR-091](#adr-091--accepted-numeric-sky-atmospheres-map-grades-and-actor-grounding-light) | Accepted | numeric sky atmospheres, map grades and actor grounding light |  |
| [ADR-092](#adr-092--accepted-numeric-volume-noise-combat-flipbooks) | Accepted | numeric volume-noise combat flipbooks |  |
| [ADR-093](#adr-093--accepted-bounded-particle-combat-presentation) | Accepted | bounded particle combat presentation |  |
| [ADR-094](#adr-094--accepted-bounded-soldier-presentation-revision-and-p05-reopening) | Accepted | bounded soldier presentation revision and P05 reopening | replaced by ADR-095 |
| [ADR-095](#adr-095--accepted-structural-weapon-from-eye-shooting-posture-p05-reopening) | Accepted | structural weapon-from-eye shooting posture (P05 reopening) |  |
| [ADR-096](#adr-096--accepted-music-channel-combat-sample-bank-v5-and-owner-audio-source-relaxation) | Accepted | music channel, combat sample bank v5 and owner audio-source relaxation |  |
| [ADR-097](#adr-097--accepted-headshot-kill-score-bonus) | Accepted | headshot kill Score bonus |  |
| [ADR-098](#adr-098--accepted-per-weapon-first-person-recoil-presentation-camera-climb--per-shot-kick) | Accepted | per-weapon first-person recoil presentation (camera climb + per-shot kick) |  |
| [ADR-099](#adr-099--accepted-per-weapon-first-person-hand-and-weapon-choreography) | Accepted | per-weapon first-person hand and weapon choreography |  |
| [ADR-100](#adr-100--accepted-third-person-directional-gait-airborne-pose-and-bot-hopsslides) | Accepted | third-person directional gait, airborne pose and bot hops/slides |  |
| [ADR-101](#adr-101--accepted-selectable-team-sizes-5--8--10--15) | Accepted | selectable team sizes 5 / 8 / 10 / 15 |  |
| [ADR-102](#adr-102--accepted-named-real-world-arsenal-random-spawn-loadouts-and-muzzle-flash-fix) | Accepted | named real-world arsenal, random spawn loadouts and muzzle flash fix | human loadout replaced by ADR-107; G17 and Golden Eagle damage retuned by ADR-130 |
| [ADR-103](#adr-103--accepted-optical-scope-lens-camera-balancedhigh-quality-uplift-flicker-geometry-fixes-and-damage-feedback-v2) | Accepted | optical scope lens camera, Balanced/High quality uplift, flicker geometry fixes and damage feedback v2 |  |
| [ADR-104](#adr-104--accepted-circular-heading-up-minimap-with-ring-compass) | Accepted | circular heading-up minimap with ring compass |  |
| [ADR-105](#adr-105--accepted-dropped-primary-weapons-and-g-pickup) | Accepted | dropped primary weapons and G pickup |  |
| [ADR-106](#adr-106--accepted-kernel-built-weapons-gloves-soldiers-and-structured-map-surfaces) | Accepted | kernel-built weapons, gloves, soldiers and structured map surfaces |  |
| [ADR-107](#adr-107--accepted-armory-loadouts-and-reusable-rail-mounted-sights) | Accepted | Armory loadouts and reusable rail-mounted sights |  |
| [ADR-108](#adr-108--accepted-career-ranks-unlocks-buffs-and-local-service-record) | Accepted | career ranks, unlocks, buffs and local service record | ladder extended by ADR-119 |
| [ADR-109](#adr-109--accepted-site-planned-maps-old-town-harbour-rebuilt-oil-depot) | Accepted | site-planned maps (Old Town, Harbour, rebuilt Oil Depot) |  |
| [ADR-110](#adr-110--accepted-body-armor-100-points-torso-and-limbs) | Accepted | body armor (100 points, torso and limbs) |  |
| [ADR-111](#adr-111--accepted-knife-and-grenade-overhaul-one-handed-hold-cut-and-throw-half-map-grenade-range-sound-explosion-models) | Accepted | knife and grenade overhaul (one-handed hold, cut and throw, half-map grenade range, sound, explosion, models) |  |
| [ADR-112](#adr-112--accepted-crosshair-true-hits-rig-aligned-hit-volumes-and-bots-that-use-map-cover-flank-and-move-smoothly) | Accepted | crosshair-true hits, rig-aligned hit volumes, and bots that use map cover, flank and move smoothly |  |
| [ADR-113](#adr-113--accepted-career-progress-line-layered-rank-emblems-and-reward-art) | Accepted | career progress line, layered rank emblems and reward art |  |
| [ADR-114](#adr-114--accepted-corner-bob-motor-fix-nav-bake-that-respects-walls-and-a-tabbed-career-page) | Accepted | corner-bob motor fix, nav bake that respects walls, and a tabbed Career page |  |
| [ADR-115](#adr-115--accepted-open-reflex-collimator-with-a-clear-glass-pane) | Accepted | open reflex collimator with a clear glass pane |  |
| [ADR-116](#adr-116--accepted-realistic-map-colour-texture-and-shadows-materialnoise-120) | Accepted | realistic map colour, texture and shadows (material.noise 1.2.0) |  |
| [ADR-117](#adr-117--accepted-single-point-collimator-dot-and-12x-collimator-zoom) | Accepted | single-point collimator dot and 1.2x collimator zoom |  |
| [ADR-118](#adr-118--accepted-m4a1-mk-16-m24-sws-and-m870-pellets-shell-reloads-and-geometryweapon-150) | Accepted | M4A1, Mk 16, M24 SWS and M870: pellets, shell reloads and geometry.weapon 1.5.0 | M870 damage retuned by ADR-127 |
| [ADR-119](#adr-119--accepted-30-rank-career-ladder-and-four-new-perks) | Accepted | 30-rank career ladder and four new perks |  |
| [ADR-120](#adr-120--accepted-parked-networking-behind-a-define-and-build-once-pure-lanes) | Accepted | parked networking behind a define and build-once pure lanes | amends ADR-076 |
| [ADR-121](#adr-121--accepted-feature-lock-hashes-c-code-tokens-and-every-lock-has-a-refreeze-command) | Accepted | feature lock hashes C# code tokens; every lock has a refreeze command |  |
| [ADR-122](#adr-122--accepted-mode-rules-as-data-and-team-indexed-kills-game-v1-additive) | Accepted | mode rules as data and team-indexed kills (Game-v1 additive) | amends ADR-034 |
| [ADR-123](#adr-123--accepted-unified-front-end-visual-system) | Accepted | unified front-end visual system | amends ADR-084, ADR-086, ADR-087 |
| [ADR-124](#adr-124--accepted-licensed-authored-art-track-characters-first) | Accepted | licensed authored art track (characters first) | amends ADR-002, ADR-007; first-person arms by ADR-129 |
| [ADR-125](#adr-125--accepted-bolt-action-snipers-kill-on-any-hit) | Accepted | bolt-action snipers kill on any hit | amends ADR-063, ADR-110 for flagged guns |
| [ADR-126](#adr-126--accepted-licensed-fire-and-smoke-flipbooks-and-burning-wrecks) | Accepted | licensed fire and smoke flipbooks and burning wrecks | second application of ADR-124; amends ADR-092, ADR-093, ADR-111 |
| [ADR-127](#adr-127--accepted-m870-lethal-up-close-and-per-pellet-tracers) | Accepted | M870 lethal up close and per-pellet tracers | retunes the ADR-118 M870 |
| [ADR-128](#adr-128--accepted-bot-replan-cooldown-also-after-arrival) | Accepted | bot replan cooldown also after arrival | amends the AI path budget (ai.md) |
| [ADR-129](#adr-129--accepted-licensed-first-person-arms-wrapped-support-grips-strafe-clip-facing-and-grenade-start-contact) | Accepted | licensed first-person arms, wrapped support grips, strafe clip facing and grenade start contact | extends ADR-124 to the view model; amends ADR-111 grenade flight |
| [ADR-130](#adr-130--accepted-sidearms-kill-in-five-g17-and-three-golden-eagle-torso-hits) | Accepted | sidearms kill in five (G17) and three (Golden Eagle) torso hits | retunes the ADR-102 sidearms under ADR-110 armor |
| [ADR-131](#adr-131--accepted-fight-frame-cost-native-floor-path-goals-and-culled-hidden-presentation) | Accepted | fight frame cost: native floor path goals and culled hidden presentation | amends ADR-114 runtime path sampling; presentation only otherwise |
| [ADR-132](#adr-132--accepted-frame-cost-round-two-frustum-pose-culling-batched-soldiers-avatar-pool-one-quad-minimap-and-play-log-attribution) | Accepted | frame cost round two: frustum pose culling, batched soldiers, avatar pool, one-quad minimap and play-log attribution | amends ADR-131 culling and ADR-103 High shadows |
| [ADR-133](#adr-133--accepted-pre-built-content-prebuilt-navmesh-install-data-block-compressed-map-surfaces-and-a-presentation-features-sidecar) | Accepted | pre-built content: prebuilt NavMesh install data, block-compressed map surfaces and a presentation-features sidecar | amends ADR-035 (derived NavMesh cache) and the content format (block planes) |
| [ADR-134](#adr-134--accepted-procedural-visual-uplift-lit-fogged-decals-and-particles-hdr-sun-disc-sky-ambient-and-quadrant-reflection-probes) | Accepted | procedural visual uplift: lit fogged decals and particles, HDR sun disc, sky ambient and quadrant reflection probes | presentation only; Balanced/High probe blending |
| [ADR-135](#adr-135--accepted-licensed-cc0-environment-surfaces-and-hdri-skies) | Accepted | licensed CC0 environment surfaces and HDRI skies | third ADR-124 art-track application; amends vision R02 |
| [ADR-136](#adr-136--accepted-round-review-fixes-accent-colour-space-realtime-probes-kept-fog-variants-and-a-map-load-smoke) | Accepted | round review fixes: accent colour space, realtime probes, kept fog variants and a map-load smoke | fixes ADR-134/135 integration; generated settings |
| [ADR-137](#adr-137--accepted-hdri-sky-ambient-and-fog-from-the-photo) | Accepted | HDRI sky ambient and fog from the photo | presentation only; measured sky data in the ADR-135 catalog |
| [ADR-138](#adr-138--accepted-map-solids-split-into-probe-quadrants-on-balancedhigh-and-shadowless-ground) | Accepted | map solids split into probe quadrants on Balanced/High, and shadowless ground | presentation only; Low unchanged |
| [ADR-139](#adr-139--accepted-licensed-surfaces-on-low-packed-lit-mask-tier-anisotropy-and-a-512-px-low-mip-limit) | Accepted | licensed surfaces on Low: packed Lit mask, tier anisotropy and a 512 px Low mip limit | amends ADR-135 import and material; generated settings |
| [ADR-140](#adr-140--accepted-anti-tiling-for-upward-facing-map-surfaces) | Accepted | anti-tiling for upward-facing map surfaces | presentation only (MapSurface) |
| [ADR-141](#adr-141--accepted-harbour-water-its-own-material-slot-a-code-only-water-shader-and-a-visible-slab) | Accepted | Harbour water: its own material slot, a code-only water shader and a visible slab | content change (Harbour visual package); no lock refreeze |
| [ADR-142](#adr-142--accepted-first-person-arms-visible-support-grip-bent-arms-slimmer-sleeves-and-a-view-model-projection) | Accepted | first-person arms: visible support grip, bent arms, slimmer sleeves and a view-model projection | amends ADR-129 first-person composition; presentation only |
| [ADR-143](#adr-143--accepted-authored-first-person-view-poses-a-pose-editor-and-the-first-motion-layers) | Accepted | authored first-person view poses, a pose editor and the first motion layers | amends ADR-142 first-person composition; presentation and weapon content only |
| [ADR-144](#adr-144--accepted-licensed-first-person-arms-glove-and-sleeve-through-a-code-owned-glb-importer) | Accepted | licensed first-person arms (glove and sleeve) through a code-owned GLB importer | extends ADR-124 (`.glb`); first-person arms only |
| [ADR-145](#adr-145--accepted-licensed-first-person-ak-pilot-an-animated-weapon-pack-drives-the-view-model) | Accepted | licensed first-person AK pilot: an animated weapon pack drives the view model | first-person AK only; extends ADR-124 (`Art/Weapons`) and ADR-142 (view-model framing FOV) |
| [ADR-146](#adr-146--accepted-bent-first-person-support-elbows-an-authored-elbow-limit-and-low-forward-support-shoulders) | Accepted | bent first-person support elbows: an authored elbow limit and low, forward support shoulders | amends ADR-129/143 first-person arm IK; presentation and weapon content |
| [ADR-147](#adr-147--accepted-licensed-first-person-m4a1-and-per-pack-view-models) | Accepted | licensed first-person M4A1 and per-pack view models | extends ADR-145 to a second pack; first-person M4A1 only |
| [ADR-148](#adr-148--accepted-licensed-first-person-g17-from-duquecd7s-pistol-pack) | Accepted | licensed first-person G17 from DuqueCD7's pistol pack | extends ADR-147 to the sidearm slot; first-person G17 only |
| [ADR-149](#adr-149--accepted-licensed-first-person-knife-from-djmaesens-animated-knife) | Accepted | licensed first-person knife from DJMaesen's animated knife | extends ADR-147/148 to the knife slot; first-person knife only |
| [ADR-150](#adr-150--accepted-aimed-sight-lines-licensed-weapons-as-data-and-weapon-skins) | Accepted | aimed sight lines, licensed weapons as data and weapon skins | amends ADR-145/147/148 ADS and ADR-102 gold; extends ADR-077 definitions |
| [ADR-151](#adr-151--accepted-0331-play-log-fixes-music-decoded-at-load-shader-warm-up-gpu-attribution-and-stuck-sites) | Accepted | 0.3.31 play-log fixes: music decoded at load, shader warm-up, GPU attribution and stuck sites | presentation, bootstrap diagnostics and AI counters; no authority or content change |
| [ADR-152](#adr-152--accepted-licensed-rgd-5-grenade-prop-from-trips-model) | Accepted | licensed RGD-5 grenade prop from Trip's model | replaces the ADR-111 grenade mesh where it is drawn; extends ADR-144 .glb import and ADR-150 definitions |
| [ADR-153](#adr-153--accepted-licensed-arsenal-static-guns-held-by-donor-packs) | Accepted | licensed arsenal: static guns held by donor packs | replaces procedural guns where drawn; extends ADR-150 licensed views and ADR-152 licensed props |
| [ADR-154](#adr-154--accepted-frame-cost-round-three-pose-rate-by-distance-budgeted-spawns-a-lighter-high-tier-and-depth-priming) | Accepted | frame cost round three: pose rate by distance, budgeted spawns, a lighter High tier and depth priming | extends ADR-131/132 frame cost and ADR-151 play-log fixes; changes the ADR-103/116/132 High tier values |
| [ADR-155](#adr-155--accepted-render-scale-user-setting-game-v1-additive) | Accepted | render-scale user setting (Game-v1 additive) | extends ADR-036 settings as ADR-096 did; complements ADR-154 |
| [ADR-156](#adr-156--accepted-licensed-map-props-and-vehicles-in-place-of-code-drawn-cover-containers-trucks-and-trailers) | Accepted | licensed map props and vehicles in place of code-drawn cover, containers, trucks and trailers (amended: tankers; barrier removed by ADR-158) | fourth application of ADR-124; extends ADR-135 (environment art) and ADR-144 (.glb importer); supersedes the ADR-074 truck and trailer dressing and the ADR-103 cover slab for the boxes it draws |
| [ADR-157](#adr-157--accepted-licensed-brick-plaster-sheet-steel-and-roof-tile-surfaces-on-site-buildings) | Accepted | licensed brick, plaster, sheet-steel and roof-tile surfaces on site buildings | fourth application of ADR-135 surfaces; extends the ADR-109 site dressing; no schema or lock change |
| [ADR-158](#adr-158--accepted-door-and-window-joinery-on-site-buildings-window-sills-drawn-as-wall) | Accepted | door and window joinery on site buildings; window sills drawn as wall | extends ADR-157; removes ADR-156's barrier prop; no schema or lock change |
| [ADR-159](#adr-159--accepted-licensed-textured-soldier-body-rigged-by-script-in-place-of-the-low-poly-bodies) | Accepted | licensed textured soldier body, rigged by script, in place of the low-poly bodies | fifth application of ADR-124; narrows ADR-129/ADR-144 (first-person arms keep the earlier rig); no schema or lock change |
| [ADR-160](#adr-160--accepted-licensed-art-first-retired-character-and-weapon-generators-networking-removed-lighter-process) | Accepted | licensed art first, retired character and weapon generators, networking removed, lighter process | supersedes ADR-002 and the ADR-007 generated body; completes ADR-124; removes the code parked by ADR-076/120; retires the ADR-019 feature lock in steps |

## ADR-001 — Accepted: Unity 6 URP rasterization

Context: realistic procedural art must run on integrated Radeon. Decision: Unity 6 URP, C#, HLSL; conventional meshes and generated PBR caches, Forward baseline D3D11. Reject HDRP baseline and full-scene ray marching for compatibility/cost. Consequence: constrain lighting/overdraw and measure from M0. Revisit renderer only on measured evidence without abandoning iGPU gate. [Architecture](architecture.md), [performance](performance.md).

## ADR-002 — Accepted: zero authored visual source assets

Code/numeric recipes are source of meshes, textures, rigs and movement. Generated caches allowed with provenance, engine font exception explicit. Imported models/photos/painted textures/sprites/mocap/hand-keyed joint clips disallowed. Consequence: soldier feasibility is a milestone gate, not an outsourcing task. [Vision](vision.md).

## ADR-003 — Accepted: compiler/runtime separation

Expensive geometry/material/LOD/nav/weight generation runs in tools; runtime loads immutable versioned artifacts and runs cheap motion. Alternative generate everything on demand rejected for CPU/GPU contention and unpredictable hitches. Consequence: cache schema, migrations and cold-build CI are first-class. [Generation](generation.md).

## ADR-004 — Accepted: gameplay independent of visual quality

Canonical collision/nav/hit profiles and weapon definitions identical across profiles. No render-mesh hit detection or AI visibility derived from absent low-tier foliage. Consequence: maintain separate gameplay artifact hash and fixed gameplay pose evaluator. [Contracts](contract-details.md).

## ADR-005 — Accepted: 60 Hz authoritative simulation

30 FPS display baseline with 60 Hz simulation; command/snapshot architecture from M0, offline first. Reject variable-delta combat and physics lockstep. Consequence: interpolation, replay and bounded catch-up needed; simulation determinism limited to tested envelope. [Combat](features/combat.md).

## ADR-006 — Provisional: GameObjects and kinematic motor

Begin with managed modular simulation and engine adapters, not full ECS. Kinematic motor supports explicit replay; rigidbody movement rejected as first prediction target. Revisit after M0 motor spike/B03 CPU measurements; converting to DOTS is a scoped migration, not a parallel-agent local choice.

## ADR-007 — Provisional: generated humanoid plus analytical IK

Parametric ring meshes, distance-based weights and gait/IK motion; no imported fallback. Reject full muscle/cloth simulation and learned motion datasets for slice complexity/provenance. M1 exits with reviewed poses/perf; failure reduces visual complexity through a recorded scope change. [Soldiers](features/soldiers-animation.md).

## ADR-008 — Provisional: transport behind pure codec port

Unity Transport candidate, evaluate NGO adapter at M5; custom FPS prediction not assumed free from middleware. NFE requires explicit ECS choice. Consequence: codec/authority work stays framework independent; choose exact package only after pinned-version spike. [Networking](decisions.md#adr-076--accepted-offline-only-scope-and-bounded-local-evidence).

## ADR-009 — Accepted: reproducible source, not universal deterministic physics

PCG32 named streams, canonical encoding, semantic versions, content addressing. Reject cross-platform lockstep promise for PhysX/nav/GPU. Server supplies authoritative state and gameplay hashes. Consequence: golden topology tests plus tolerance tests and version handshake. [Generation](generation.md).

## ADR-010 — Provisional: bounded compound and offline-first scope

256 m map, eight bots, rifle/pistol, static cover before four-player network slice. Reject open world/destruction/vehicles at foundation. Entire gameplay collision/nav loads initially; visuals stream. Consequence: later capacity and gameplay streaming need new evidence, not hidden expansion.

## ADR-011 — Provisional: exact toolchain resolved at M0

Use available supported Unity 6 LTS patch with compatible URP, pin all packages before implementation contracts freeze. No invented patch/version. M0 owner records lock and proves client/headless builds; [references](references.md) are guidance to check against that lock, not package compatibility guarantees.

## ADR-012 — Accepted: review closure defaults (revision 1.1)

Separate LogicalAssetId/Unity GUID from versioned request ContentId/payload hashes; exclude build telemetry from deterministic manifests. Explicit result/lease types replace ambiguous integer query returns and direct snapshot reads. Post-movement hit poses, batched same-tick shot intents and delayed AI commands define tick order. Compound Clear/no-respawn cooperative slice and collision matrix are fixed in [gameplay baseline](gameplay-baseline.md). Analytic death collapse is required; physics ragdoll optional. Implementation start links exact specifications and fixtures. These close ambiguity without claiming implementation or empirical feasibility.

## ADR-013 — Accepted: initial M0 toolchain and explicit engine resource curation

Date 2026-11-11. **Context:** M0 had to pin an installed, supported toolchain, and Core RP shipped authored debug UI sprites.

**Decision.** The toolchain is editor 6000.3.28f1 (8f082d2fe476), URP/Core RP 17.3.0, Input System 1.20.1, Test Framework 1.6.0 and AI Navigation 2.0.0, recorded in `toolchain-lock.json`. Input System 1.20.1 replaces the template's 1.12.0, which failed to compile; that was initial resolution, not a later upgrade. This resolves ADR-011.

`Tools/prepare_unity_packages.py` packs the installed Core RP source into an immutable local UPM tarball (`.local/engine-packages/com.unity.render-pipelines.core-17.3.0-shooter.tgz`). The tarball omits `DebugUICanvas.prefab` and `DebugUIPersistentCanvas.prefab`. It has canonical tar ordering and gzip, and it is verified against the pinned upstream and curated inventories and the archive SHA-256 (curation schema 2; a mutable folder dependency was rejected because Unity rewrote importer metadata).

URP dithering slots get code-generated Bayer textures, and the debug-font slot gets a generated one-pixel asset. Splash and Unity-logo are both disabled. Settings, scene, material and lookup outputs are hash-recorded in `Assets/Shooter/Settings/provenance.json`.

**Consequences.** A fresh setup runs `Configure-Unity.ps1` before package resolution. Installed packages and the Library cache are never edited. Any curation change needs a new inventory and a review.

## ADR-014 — Accepted: initial C0 source freeze and failure capture lifecycle

Date 2026-11-12. **Decision.** The reviewed contract candidate is frozen as C0-v1 (`ContractVersion.Current="C0-v1"`). `contract-lock.json` pins:
- the contract sources and metadata;
- the JSON and binary specification fixtures;
- the toolchain.

`Tools/verify_contract_lock.py` runs before the pure and Unity wrappers, and CI tests rejected drift. There is no automatic refresh. Future changes need integrator review, plus an ADR and migration where semantics change.

**Failure capture.** A retained player stalled during native shutdown after a correctly detected offline overload. Now:
- `FoundationEntry.Fail` notifies cleanup observers once.
- `FoundationBenchmark` disposes recorders before shutdown and writes `failure.json`.
- A partial capture never becomes success.
- `Test-FailureShutdown.ps1` injects a diagnostic 200 ms stall and requires exit code 1 within 30 s.

The four-tick cap and debt retention are unchanged.

## ADR-015 — Accepted: calibrated release measurement and immutable evidence review

Date 2026-11-12. **Context.** The locked IL2CPP `GetAllocatedBytesForCurrentThread` is a stub that returns zero. Historical zero-allocation readings therefore prove nothing, and their interpretation is superseded. Native GPU timings are sometimes missing on the reference driver.

**Allocations.** `Bootstrap/Runtime/AllocationMeter.cs` registers one IL2CPP profiler allocation callback, without editing the engine and without a development player. Object, string and array controls on the main and worker threads must be detected before warmup and after sampling. If they are not, the counters are unavailable, never zero. `Test-Measurement.ps1` also requires known injected allocations to be detected.

**Frame timing.** `Bootstrap/Core/FrameTimingLedger.cs` joins delayed native timings to frame brackets by exact QPC timestamp. Ambiguous or missing values stay unavailable and are never filled in.

**External GPU timing.** PresentMon 2.6.0 is pinned by hash in `Tools/presentmon-lock.json` and is an ignored measurement tool. `Benchmark.ps1 -PresentMon` records its own ETW session for the exact Shooter PID. `Tools/external_gpu.py` requires:
- the exact measured frame count;
- one swapchain;
- a finite GPU duration for every present;
- the player's own proof that VSync is off.

PresentMon's SyncInterval column is not treated as application VSync.

**Hardware review.** `Tools/hardware_evidence.py` validates dated reviewer rationale and hash-proven RAM and thermal evidence. `Review-Benchmark.ps1` writes fresh derived results, and raw files stay immutable.

**Migration.** Collector metadata moves to v2. The result schema, workloads, C0 and the toolchain are unchanged.

## ADR-016 — Accepted: conservative render-budget proof and continuous thermal conditioning

Date 2026-11-12. **Context.** The native active-render counter sometimes reports zero. Filling, zeroing or relaxing the budget were all rejected.

**Decision.** Collector v3 keeps both native FrameTiming endpoints: CPU frame start and Present called. Render work for a frame lies inside that interval, so the interval's p95 is a conservative upper bound on render p95. The ≤8 ms limit is unchanged and is applied to that larger value.

`Tools/render_budget.py` requires all of the following:
- clock identity;
- complete monotonic endpoints;
- every positive native render duration contained in its interval.

It writes `render-budget-proof.json`. Raw `frames.csv` keeps the native values. Older collector reports keep their original meaning.

**Thermal.** `Benchmark-Series.ps1` runs the three prescribed captures back to back after a bounded same-player preconditioning phase, recorded in metadata. Each capture still measures 180 s / 10800 ticks. Thermal acceptance stays a dated review of the actual curves, never elapsed time alone.

## ADR-017 — Accepted: M0 owner waiver of remaining hardware validation

Date 2026-11-12. **Decision.** The owner (Max) closed M0 as **CLOSED WITH USER WAIVER**, on the strength of no perf glitches during daily use on the reference PC.

The waiver covers the outstanding render-budget and thermal-stabilization acceptance and further monitored reruns. It is acceptance rationale, not measured evidence. Native render-zero validity, thermal stability and two 93/104 ms preconditioning pauses remain unresolved.

**Consequences.**
- Historical results stay immutable.
- No automatic gate returns PASS because of this waiver.
- No threshold changes.
- Future performance gates keep their full requirements.

## ADR-018 — Accepted: initial P02 compiler format and byte-cache boundary

Date 2026-11-12. **Decision.** P02 introduces:
- SGAF v1 envelopes;
- five bounded field-by-field typed bodies;
- `shooter.content.manifest.v1`;
- `shooter.recipe.box-collision.v1`.

They are specified in [content format](content-format.md) with a [manifest schema](content-schemas/manifest.schema.json), a [recipe schema](content-schemas/box-collision.schema.json) and golden vectors. `content-format-lock.json` pins them, and `Tools/verify_content_format.py` rejects drift.

`Shooter.Content.Runtime` depends on the BCL-only `Shooter.Generation.Core` format and identity helpers, so there is no second codec. Runtime never references the Editor compiler.

**Publication.**
- A per-key OS-exclusive lock.
- Durable staging.
- An atomic same-volume rename, followed by an atomic index switch.
- Corrupt or conflicting caches fail and are preserved.

**Runtime leases** hold complete verified SGAF files with bounded, coalesced residency.

**Consequences.** Incompatible format changes need a version bump, migration and fixtures first.

## ADR-019 — Accepted: additive M1 feature recipes and reproducible source-byte lock

Date 2026-11-12. **Decision.** Feature generators (weapon, material) live outside the frozen P02 folders. `ValidatedRecipe` validates against an explicitly composed schema and checks that the canonical source matches its document before hashing. An additive compiler overload accepts validated feature recipes, and the box constructor is unchanged. Weapon and material schemas and generator versions are registered independently of the disk format (weapon baseline). The P04 mask A channel stays 255.

**LF lock correction.** Eight P02 lock hashes had been computed from CRLF working files. They were corrected to the committed LF bytes after a byte-for-byte check, and no content changed. Locks hash LF repository bytes.

## ADR-020 — Accepted: versioned first visual corrections for weapon and metal generators

Date 2026-11-12. **Context.** The first gallery renders showed a disconnected rifle magazine and heavy painted-metal wear, although the numeric tests had passed.

**Decision.** `geometry.weapon` and `material.surface` move to 1.0.1:
- the magazine and trigger connect numerically;
- collision proxies follow the magazine;
- metal wear becomes sparse fine scuffs.

Sockets, units, seeds and schemas are unchanged.

**Migration.** Fixtures record only the generator-version change (rifle 1.0.0 → 1.0.1, metal 1.0.0 → 1.0.1). Validators reject 1.0.0. Old caches stay immutable.

## ADR-021 — Accepted: initial material benchmark camera and central-cube clarification

Date: 2026-11-13. Owner: M1 integrator under the renewed M1 assignment. B01-materials-v1 has no accepted production captures yet. Its original description left the seven camera views unspecified and placed an added cube exactly over the original B01-minimal cube. Resolve this before the first implementation: retain the original 10×10 m floor and original gameplay cube collider, replace the original cube visual with the central plaster cube, and render seven material cubes total at X−6..6 step2, Y0.5, Z0. This prevents coplanar overlap. The workload renders96 triangles (seven cubes and floor); it adds no weapon or soldier. B01-minimal-v1 remains unchanged.

Each view holds for360 fixed60Hz ticks at camera (familyX,1.65,−6)m, yaw0/pitch0, then cuts to the next family in the documented order. The cycle is2520 ticks/42 seconds with no interpolation. Camera configuration and exact content manifests enter route/content identity. Only verified compiled material caches may be used; the gallery is still not a benchmark substitute. Existing C0 fixtures, old results, SGAF payloads and toolchain remain immutable. Full three-run release/resource/thermal acceptance remains mandatory; implementing this route does not pass it.

## ADR-022 — Accepted: versioned soldier spike and second numeric motion baseline

Date 2026-11-13. **Decision.** The 23 generation-local semantic joints are frozen as `soldier.semantic23.v1` before any dependent motion work. SGAF skeletons are visual artifacts only: the compiler and the soldier generator both reject a gameplay-profile skeleton. C0 and SGAF v1 are unchanged.

**Iteration 1** (`soldier.loft` 1.0.0 / `motion.spike.v1`) failed on foot reach/slide and aimed reload, even though the transforms were finite. Image capture was corrected to bake the real skinned mesh.

**Iteration 2** (`soldier.loft` 1.0.1 / `motion.spike.v2`) changed only versioned procedural parameters:
- walk/run duty 0.50/0.35;
- moving pelvis 0.78/0.76 m;
- reload belt target Y +0.075 m;
- a neutral-down shoulder task frame;
- fuller body transitions.

It was not a weakened threshold. Version 1.0.0 is rejected, and its caches stay immutable.

**Consequences.** Two failed iterations require a scope review (soldier baseline).

## ADR-023 — Accepted: owner-authorized third bounded body-clearance iteration

Date 2026-11-13. **Context.** Iteration 2 failed on persistent trigger-arm/torso penetration, even though the grip target was met exactly.

**Decision.** The owner authorized exactly **one** more focused iteration. It covers:
- weapon placement;
- stock and shoulder;
- eye/sight alignment;
- arm/body clearance.

Joints, sockets, ranges, limits and the art rules stay unchanged. This is not acceptance and not unlimited expansion.

**Outcome.** The candidate (`soldier.loft` 1.0.2 / `motion.spike.v3`) still **FAILED**: about 2.18 mm forearm/strap contact, and eye alignment unresolved. Its parameters and residuals are in the soldier baseline.

## ADR-024 — Accepted: P05 soldier visual scope stop after exhausted clearance iterations

Date 2026-11-13. Scope decision.

**Decision.** After iteration 2 and the authorized third candidate both failed, the owner directed the remaining M1 work to proceed without a fourth iteration. **P05 soldier clearance/parameter search stops.**
- All `soldier.loft` 1.0.0–1.0.2 and `motion.spike.v1`–v3 outputs stay as non-accepted diagnostic evidence.
- P05 visual/clearance acceptance stays **FAIL**. The numeric pose, grip and harness passes do not override it.
- No tolerance is relaxed.

Unlimited iteration, treating numeric passes as visual PASS, and deleting evidence were all rejected.

**Consequences.** Future soldier work needs a new explicit owner authorization and a new versioned candidate (soldier baseline). ADR-094 later reopened the search; it failed. ADR-095 then resolved the numeric gate, and visual review is still Pending.

## ADR-025 — Accepted: M1 owner waiver of remaining hardware/resource validation and milestone close

Date 2026-11-13. **Decision.** The owner closed M1 as **CLOSED WITH USER WAIVER** and asked the integrator to stand in for the outstanding human review.

Dispositions:
- **P01/P02:** PASS.
- **P03 silhouette/ADS:** PASS-with-limits. A greybox prototype, with no realism claim.
- **P03 LOD transition:** PASS on the numeric hysteresis harness.
- **P04 material series:** counters and thermal review were PendingHardware, waived for closure only.
- **P05:** stays FAIL (ADR-024).

`feature-content-lock.json` was corrected only for the committed LF bytes of `soldier-baseline.md`.

**Consequences.** No hardware gate returns PASS because of this waiver, and no threshold changes.

## ADR-026 — Accepted: M2 owner waiver of remaining hardware/reference validation and milestone close

Date 2026-11-13. **Decision.** The owner closed M2 as **CLOSED WITH USER WAIVER**.

What passed:
- the C01–C04 motor/weapon/pose/view adapters;
- the pure and Unity V05/V06/V09 scenarios;
- client/server builds and smoke.

A PresentMon diagnostic stayed PendingHardware. The full three-run capture could not run because no live sensor log was available. Reference measurement is waived for closure only.

**Consequences.** No eight-bot B03, thermal or performance claim follows. P05 stays FAIL.

## ADR-027 — Accepted: M3 owner waiver of remaining Unity-tooling and hardwarereference validation and milestone close

Date 2026-11-13. **Decision.** The owner closed M3 as **CLOSED WITH USER WAIVER**. The pure gates passed:
- W01 planner connectivity, borders, spawn LOS and routes;
- W02 nav/revisioned adapter and profile independence;
- W03 streaming;
- W04 eight-bot AI within the 16-ray / 2-path budget;
- W05 30-minute pure soak;
- the B02/B03 freeze (`Benchmarks/b02-b03-m3-freeze.json`).

The locked editor was missing on that worker. Unity tests and builds stayed Pending, and reference B02/B03 stayed PendingHardware. Both are waived for closure only.

## ADR-028 — Accepted: M4 owner waiver of remaining Unity-tooling and hardwarereference validation and milestone close

Date 2026-11-13. **Decision.** The owner closed M4 as **CLOSED WITH USER WAIVER**. These passed (pure):
- O01: Compound Clear objective and restart.
- O02: HUD 720p at 150%, focus, rebind, contrast and reduced motion.
- O03: analytic FX pool and ≤24-voice synth with limiter.

O04/O05, the native-720p three-run captures, the 30-minute release soak and signed player evidence, stayed PendingHardware. They are waived for closure only, because the locked editor was missing on that worker.

## ADR-029 — Accepted: M5 Unity Transport behind INetworkChannel; custom prediction retained

Date 2026-11-13; recorded by the Cursor M5-M7 integrator (bc-05dea339). Spike compared the existing pure INetworkChannel port surface against Unity Transport (UTP) and NGO-style anticipation.

Decision: pin **Unity Transport behind INetworkChannel** for remote peers. Keep **custom** 256-tick prediction/reconciliation and remote interpolation in Shooter.Networking. **Reject** treating NGO/Netcode anticipation as FPS rollback/replay. Netcode for Entities remains a separate ECS migration ADR if ever pursued.

Measured software evidence (pure): loopback duplex, seeded impairment simulator, codec fuzz/truncation, handshake reject-before-spawn, command ownership/tick/rate validation, prediction p95 ≤0.1 m at 100 ms/1% loss on static plane, bounded snapshot interpolation/resync. Wire protocol **N1-v1**. Shipping composition rejects the impairment fake; LoopbackNetworkChannel is a real local/dedicated adapter.

Exact UTP package version remains **null** in 	oolchain-lock.json until the locked Unity 6000.3.28f1 editor verifies and pins it; no package upgrade is introduced by this ADR. C0-v1 unchanged.

## ADR-030 — Accepted: M5 owner waiver of remaining Unity-tooling and hardwarereference validation and milestone close

Date 2026-11-13. **Decision.** The owner closed M5 (network foundation) as **CLOSED WITH USER WAIVER**. These passed (pure):
- N01: transport selection (ADR-029); the UTP version was not verified.
- N02: session, commands and codec fuzz.
- N03: prediction and reconciliation.
- N04: snapshots and interpolation.
- N05: two-peer impairment.

Unity process-level and hardware evidence was waived for closure only. Networking was later parked by ADR-076.

## ADR-031 — Accepted: M6 owner waiver of remaining Unity-tooling and hardwarereference validation and milestone close

Date 2026-11-13; accepted by Max as project owner, recorded by the Cursor M5-M7 integrator (bc-05dea339). After pure software gates for S01–S05 / T021–T022 PASS, Max’s standing direction (“do all next milestones”; no confirmations; hardware PendingHardware may be waived with an explicit ADR) authorizes administrative M6 closure without waiting for interactive sign-off. It does **not** authorize inventing PASS evidence, editing goldens/caches, upgrading Unity/packages, starting M7 before this close is recorded, reopening P05, or flipping prior PendingHardware reports to PASS.

Tooling/hardware attempt retained (not acceptance):

- Locked Unity 6000.3.28f1 editor binary remained absent; EditMode/PlayMode, IL2CPP four-peer builds, 30-minute B04 PresentMon soak could not run. Status **Pending / PendingHardware**. Evidence: Artifacts/m6-network-slice/owner-closure-20261113/hardware-attempt.json.
- Pure B04 software soak (30s proxy at 150 ms/3% loss, four peers) PASS; full 30-minute separate-host B04 remains PendingHardware.

Close M6 administratively as **CLOSED WITH USER WAIVER**. Seven of eight milestones are closed. Actual dispositions retained:

- S01 historical hit query PASS (pure).
- S02 authoritative fire ordering/trade PASS (pure).
- S03 late join/resync/disconnect/fresh session PASS (pure).
- S04 four-peer B04 software soak PASS; 30-minute hardware soak PendingHardware.
- S05 exposure review PASS (LAN/private; N4 public deferred).
- Unity/hardware remain **Unverified / waived for M6 closure only**.

Historical failed/pending results immutable. ADR-017/024–030 unchanged; P05 FAIL retained. M7 may start after this close.

## ADR-032 — Accepted: M7 owner waiver of remaining Unity-tooling and hardwarereference validation and milestone close

Date 2026-11-13. **Decision.** The owner closed M7 as **CLOSED WITH USER WAIVER**, the last of the original eight milestones. Dispositions:
- **H01** reproducibility locks/provenance: PASS.
- **H02** regression matrix: PASS_WITH_PENDING.
- **H03** rollback ledger: PASS.
- **H04** 60 FPS stretch: PendingHardware, with baselines not relaxed.
- **H05** deferred-scope ledger: recorded.

The clean Unity build and player rehearsal stayed Pending (no editor on that worker). T025 stays out of scope, and P05 stays FAIL.

## ADR-033 — Accepted: next offline playable product scope and staged delivery

Date 2026-11-13. **Context.** The original milestones closed under waivers without an integrated team-match player.

**Decision.** Plan the following:

| Milestone | Delivers |
|---|---|
| M8 | Runtime composition |
| M9 | Team Deathmatch |
| M10 | Maps and shell/settings |
| M11 | Playable release acceptance |

The product:
- one local human plus bots on both teams;
- two generated maps (later three, ADR-071);
- 150 enemy kills or 15 minutes;
- immutable results;
- persistent applied settings.

Team sizes were 5v5/6v6, later 5–15 (ADR-101). The rules are in [Team Deathmatch](features/team-deathmatch.md), [maps](features/tdm-map-layouts.md) and the [shell](features/game-shell.md).

A separate pure Game-v1 boundary holds product, session, results and settings semantics. It was frozen by T035 (ADR-034). C0, content v1 and N1 stay intact.

**Consequences.** Offline play needs no transport, imported art or package upgrade. Old waivers and the P05 FAIL stay. New exits need real player, visual and hardware evidence ([acceptance](acceptance.md)).

## ADR-034 — Accepted: initial Game-v1 freeze (T035)

Date 2026-11-13; accepted by the Cursor M8 integrator (bc-b005c261) under owner Max direction to implement next milestones. Freezes compiling `Shooter.Game.Contracts` (`Game-v1`) separately from C0-v1: session/map/settings ports, participant/life/results DTOs, TDM score/time constants (150 / 54000), and executable fixtures under `docs/game-fixtures/` locked by root `game-contract-lock.json`. C0-v1, SGAF/content-v1 and N1-v1 remain unchanged. New workloads `TDM-5v5-v1` / `TDM-6v6-v1` / `RUN-compound-vertical-v1` do not replace B01–B04.

Also records RUN00 repair: missing Unity `.meta` for M3–M7 sources generated with unique GUIDs; unapproved Assets Markdown relocated to `docs/notes/procedural-viewmodel-editmode.md`. Source provenance audit PASS after repair. This ADR does **not** accept Unity/player/hardware gates, close M8–M11, reopen P05, or authorize package upgrades.

## ADR-035 — Accepted: verified release map packages (T055 boundary)

Date 2026-11-14. **Context:** release players regenerated maps from seeds, SGAF Collision v1 carried no stable collider IDs, navigation had no shipping format, and catalog visual hashes hashed labels.

**Decision.**
- **Stable IDs.** SGAF Collision v1 and C0 stay frozen. Collider and surface identity is carried in canonical JSON `shooter.map-metadata.v1`, which binds every decoded primitive (in body order) to a nonzero `colliderStableId`, a `surfaceId` and a matching `surfaceTag`. Mismatched or duplicate metadata rejects the package.
- **Package root.** `shooter.map-package.v1` is the catalog root. Catalog gameplay and visual roots are SHA-256 of the canonical root JSON, which enumerates exact dependency hashes. Unknown, incomplete or toolchain-mismatched packages are rejected.
- **Navigation.** Shipping nav is adapter format `unity.navmesh.bake.v1`: an explicit little-endian triangulation blob with provenance ([content format](content-format.md)), baked against installed authoritative collision. Release players load it and never re-bake.
- **Recipes.** `map.compound`, `map.depot` and `map.package` are registered in `content-format-lock.json`, with schemas in `docs/content-schemas/`.
- **Depot seed.** The catalog seed is `460072031`. The seed `42` is robustness corpus only.
- **Publication.** ADR-018 atomic rules apply, and cold, warm and forced builds reproduce identical bytes. Corruption never substitutes another map. Collision, nav and metadata are installed before any actor spawns.

**Consequences.** Generator or seed changes need a new version, new roots and reviewed fixtures ([maps](features/tdm-map-layouts.md)).

## ADR-036 — Accepted: UserSettings schema 2 shell coverage (T060 / FIX09)

Date 2026-11-14. **Decision.** `GameContractVersion.SettingsSchema` moves to 2 (`shooter.user-settings.v2`, bounded UTF-8 JSON ≤64 KiB). It covers every [shell](features/game-shell.md) preference:
- **audio:** master, effects and UI;
- **video:** quality, resolution ≥1280×720, display mode, VSync, FPS cap, hip FOV 70–100°;
- **controls:** sensitivity 0.01–1.00, invert Y, and a complete binding map with Escape reserved and duplicates rejected;
- **accessibility:** UI scale 1.0–1.5, reduced motion and flash, contrast 0.8–1.5, subtitles.

Schema-1 files migrate once.

**Storage:**
- missing file: defaults;
- corrupt file: quarantine plus defaults;
- newer schema: in-memory defaults, never overwriting the file;
- writes are atomic with `.last-good`;
- read-only storage: works in memory with a "could not save" message.

`IClientSettingsApplier` applies the full DTO and stages display changes with a 15-second Keep/Revert. `UserSettingsEditor` owns Apply, Cancel and defaults. Fixtures are refrozen in `game-contract-lock.json`.

## ADR-037 — Accepted: product TDM measurement workloads (T063 / FIX12)

Date 2026-11-14. **Decision.** `game-fixtures/tdm-workloads.json` (schema 2) gets reviewed workload identities for every map. Depot is never an alias of the compound IDs. The original rows were `TDM-5v5-v1` / `TDM-6v6-v1` on `training-compound` (seed 460072030) and `-depot-v1` on `depot-yard` (460072031), plus 30-minute soak IDs. Sizes were later extended by ADR-101 and the oil map by ADR-071.

Measurement rows require these counters:
- kills;
- active ticks;
- respawns;
- AI rays;
- path requests;
- shots;
- damage;
- leases;
- queries;
- content bindings;
- render frames.

`ProductTdmWorkloads` mirrors the fixture. Collector v4 captures the product composition, and `Tools/analyze_tdm_benchmark.py` analyses it. Match rules are never changed to improve scores. Reference captures stay PendingHardware without proof.

## ADR-038 — Accepted: persisted release catalog (T067 / B03)

Date 2026-11-14. **Context.** Release startup still rebuilt gameplay through planners and `MapPackageBuilder`.

**Decision.**
- `shooter.release-catalog.v1` is written atomically as `catalog.json` beside `index.json` at publish time. It holds:
  - the toolchain hash;
  - per-map display, mode, size and recipe identity;
  - the package roots;
  - the gameplay sidecar: collision/nav revisions and hashes, bounds, spawns and destinations.

  Schemas are in `docs/content-schemas/release-catalog.*`.
- Release Bootstrap loads verified bytes only and rejects mismatches. It never calls planners.
- Players resolve `Content/map-packages` and `toolchain-lock.json` relative to the install root. Missing or corrupt content enters a recovery screen with Retry and Quit, never a silent substitution.

## ADR-039 — Accepted: local authoritative sprint slide (T072)

Date 2026-11-14. **Decision.** Slide (подкат), on owner request, defaults to Left Shift + F. A local `LocalPlayerCommand` envelope (the C0 `InputCommand` plus SlidePressed) is consumed only alongside a fresh accepted command for the current human life. C0, N1, SGAF and the fixtures stay frozen. Presentation sends intent only.

**Motor:**
- **Entry conditions:** grounded, sprinting forward at ≥4.5 m/s, a fresh press with Sprint held, and no aim, crouch, fire, reload or jump conflict.
- **Motion:** 6.5 m/s entry, 4 m/s² deceleration, at most 45 ticks, a 60-tick cooldown, and the entry direction locked.
- **Shape:** the 1.2 m crouch capsule.
- **Ending:** Jump cancels, and leaving the ground or a wall ends the slide. It stands up only with headroom. Holding F never retriggers. Death or reset clears it.

**Settings:** an additive optional `Slide` binding (F). Legacy files gain it when F is free, and Unbound otherwise. The schema stays 2, and a new fixture is refrozen.

## ADR-040 — Accepted: LF line-ending identity for frozen locks

Date 2026-11-14. **Context.** Thirteen lock entries in `content-format-lock.json` and `game-contract-lock.json` had been frozen from CRLF working copies, so every LF checkout failed.

**Decision.** Lock hashes are computed over canonical repository LF bytes. Only entries whose old hash equalled the SHA-256 of the LF→CRLF file were replaced; no content changed. Working copies must stay LF. A tool that writes CRLF must be fixed, not refrozen.

**Addendum (2026-11-15).** `user-settings-last-weapon.valid.json` was refrozen to its LF hash under the same guarded rule.

**Addendum (2026-11-22).** `7c0aa69` (ADR-122) froze `docs/game-fixtures/tdm-workloads.json` in `game-contract-lock.json` and the docs manifest from a CRLF working copy (`c2a5bc56…9512`). As a result, the first hosted CI run on a clean clone failed `verify_docs.py` and `verify_game_contract_lock.py`. The old hash equalled the LF→CRLF hash of the committed blob, so the entry was refrozen to the LF value `8342cdb7…6908` with `verify_game_contract_lock.py --refreeze ADR-040`. Only that entry changed. The 33 working copies left as CRLF were normalized to LF, and none of their blobs changed.

## ADR-041 — Accepted: Inno Setup per-user installer and in-place upgrade (T073)

Date 2026-11-14. **Decision.** The installer ([contract](features/windows-installer.md)):

- **Toolchain.** Inno Setup 6.7.3, pinned by `ISCC.exe` SHA-256 in `Tools/installer/installer-policy.json`.
- **Identity.** AppId `{B01E0F69-2123-4D91-AB59-88864A944E39}` is frozen forever.
- **Scope.** Per-user, x64, `{localappdata}\Programs\Shooter`, with a Start Menu shortcut and an optional desktop shortcut.
- **Versions.** The integrator supplies a monotonic `-ReleaseVersion`. Identities are installed as `installer-identity.json`. A downgrade is refused unless `/ALLOWDOWNGRADE=1`, which is reserved for rollback.
- **Payload.** The wrapper consumes a validated Package-Release directory with every inventory hash, and never rebuilds the game. Repair means rerunning the same installer. Stale shipped files are removed.
- **User data.** Settings in LocalLow are never touched.
- **Running game.** Interactive runs use the Restart Manager prompt. A silent run exits 1 if the game is running and 7 on locked files, before changing anything.

**Limits.** There is no atomic side-by-side swap, so a mid-copy crash can leave a mixed pair; rerunning the installer recovers it. The installer is unsigned. Evidence is under INS01–INS06.

## ADR-042 — Accepted: native C++ allocation counter for benchmark runs

Date 2026-11-14. Supersedes the ADR-015 managed allocation hook; its positive-control rule is kept.

**Context.** The managed IL2CPP allocation callback recursed when Unity attached the audio thread, which overflowed the stack (APPCRASH about 4 s after start).

**Decision.**
- Normal play installs no allocation hook. Only `-shooterBenchmark` runs do.
- The C++ plugin `Assets/Plugins/x86_64/ShooterAllocationMeter.cpp` is compiled into GameAssembly for Win64 IL2CPP only. Its callback only adds to atomic and thread-local counters, so it cannot recurse.
- C# reads it through `__Internal`. A failure gives -1, never zero.
- It must stay under root `Assets/Plugins/`.
- `Tools/provenance-allowlist.json` `namedNativeSources` pins its path and SHA-256.

**Consequences.** Any editor migration needs the signatures revalidated and the controls rerun. Never restore the managed hook.

## ADR-043 — Accepted: two-stage native navigation publication

Date 2026-11-14. **Context.** Publishing whole map packages from the Editor's Mono changed float rounding in `skeleton-soldier.bin`, so the IL2CPP player rejected every native package.

**Decision.** Mono never generates map content.
1. `Compile-GameContent.ps1 -Native` publishes pure .NET content first.
2. `ShooterBuild.CompileNativeGameContent` reads only the .NET `collision-gameplay.bin`. It bakes the native NavMesh twice and requires byte-identical results.
3. It writes `<map>.nvb1` with a `nav-stage.json` descriptor.
4. MapContent republishes with those bakes through `NavBakeStage`. `NavBakeStage.InputKey` binds each bake to the exact gameplay box bits and nav parameters, and any mismatch fails.

**Guard.** Native packages must equal the pure ones byte-for-byte except for the navigation entries. Release checks start a real match on native content.

## ADR-044 — Accepted: versioned procedural map surface publication

Date 2026-11-15. **Context.** Map packages published flat 1×1 albedos and dropped the normal and mask companions.

**Decision.** Publish four 128 px, two-metre material sets (concrete, metal cover, soil, asphalt) through `MaterialBaker`, with full mips. All companion dependencies are required in visual packages. URP Lit takes metallic from R, occlusion from G and smoothness from 1−B.

`map.compound` and `map.depot` move to 1.0.1, so package and catalog roots change while collision and nav stay the same. Strict readers reject 1.0.0. The old binary and content pair is kept as the rollback. Superseded for surfaces by `material.noise` (ADR-088, ADR-106, ADR-116).

## ADR-045 — Accepted: compact TDM arena layouts for catalog maps (T076)

Date 2026-11-15. Owner assignment: redesign maps for 5v5/6v6.

Context: both catalog maps used the full 256 × 256 m frame (Compound: 12 identical shells and 120 1 m cubes on a grid; Depot: six bays and perimeter fences). Spawn-to-spawn distance exceeded 200 m with no lane structure, which is far too sparse for 10–12 players.

Decision: catalog gameplay comes from new arena planners (`CompoundArenaPlanner`, `DepotArenaPlanner`) through `ProductMapPlanner`. Each map is a mirror-symmetric (z = 0) three-lane arena of 88 × 104 m and 80 × 112 m inside a closed 5 m perimeter, with walled staging, three gates and baffles. `ArenaRules` enforces the numeric rules in [compact TDM map layouts](features/tdm-map-layouts.md); `MapPackageBuilder`, `ReleaseCatalogDocument` and `CompoundCatalogFactory` throw when rules or `MapTopologyValidation` fail. Gameplay collision/nav hashes come from the actual box list. Map ids, display names, seeds, the recipe/package/metadata schemas, `MapRecipe.GeneratorVersion` (1.0.1 after ADR-044), SGAF Collision v1, nav settings, the 256 m world/32 m chunk frame and every lock are unchanged; arena planner hash versions are 2.0.0. The legacy W01 `CompoundPlanner`, `DepotPlanner` and their goldens stay for historical evidence only.

Consequences: all map package identities (collision, navigation, metadata, package roots) change and must be republished with `Compile-GameContent.ps1 -Native`; earlier packaged installers carry the old layouts. Rule validation proves geometry constraints only; route feel, spawn pressure under `SpawnSafetyPolicy` and bot behaviour on the new layouts are Pending manual playtest. Rollback: revert the T076 merge and republish.

## ADR-046 — Accepted: offline product client recovers from frame hitches

Date 2026-11-15. Context: the installed 0.3.5 player quit after Resume with `Offline tick overload; simulation paused` because one frame of about 83 ms or more exceeded the four-tick cap and `FoundationEntry.Fail` exits the player. Resume also gave no rebase frame.

Decision: `FixedTickClock` gains an opt-in `dropHitchDebt` mode, enabled by `FoundationEntry` only for the non-server, non-diagnostic, non-benchmark product client. When a frame leaves whole-tick debt after four ticks, the clock drops that debt, keeps the fractional remainder, never sets `Overloaded`, and `FoundationEntry` logs one `SHOOTER_HITCH` warning (elapsed, dropped debt, serviced, nextTick). Tick numbers stay contiguous and ordered. Diagnostic, smoke, gallery, benchmark and failure-injection runs and the server keep the ADR-prior retained-debt fatal overload, so `Tools/Test-FailureShutdown.ps1` semantics and benchmark validity are unchanged. After a suspend-to-run transition (including `SetSuspended(false)` from Resume) the first `SampleActiveElapsed` returns zero.

Consequences: a long hitch costs simulated time (the game runs slower for that moment) rather than the session. Hitch frequency is recorded only in the player log; the cause of slow frames remains unexplained and benchmark evidence is unaffected. Rollback: construct the clock with `dropHitchDebt` false.

## ADR-047 — Accepted: relaxed spawn fallback and recoverable spawn failure

Date 2026-11-15. **Context.** Stationary bots could keep every spawn slot exposed. The player then sat on "Awaiting a safe spawn", and when the 600-tick deadline expired the match stopped silently while still Playing, which soft-locked the game.

**Decision.** After `SpawnSafetyPolicy.SpawnRelaxAfterTicks` (120 active ticks) of failed safe search, the 40 m enemy line-of-fire rejection is dropped. The policy then picks a navigable, unoccupied slot with 2 m spacing, ranked by:
1. farthest nearest enemy;
2. least recently used;
3. lowest slot ID.

The 30-tick retry and the 600-tick deadline are unchanged. The match aborts only when no navigable, unoccupied slot exists. The abort records `GameErrorCode.SpawnFailure` in the non-frozen `TerminalFault`, and the shell returns to the menu with a message. Game-v1 is unchanged.

**Consequences.** A relaxed spawn may be in enemy line of fire, accepted in exchange for no soft-lock ([Team Deathmatch](features/team-deathmatch.md#death-and-respawn)).

## ADR-048 — Accepted: session-internal pre-match countdown

Date 2026-11-15. Status: accepted for the offline product build; Unity EditMode/PlayMode and real-player confirmation are Pending.

Context: the product shell needs a short readiness window after a match begins, so the player can orient before bots act and the clock runs. Adding a `GameMatchPhase` value would change the frozen Game-v1 surface and every consumer of the phase.

Decision: `SessionDefaults.PreMatchCountdownTicks` = 300 (5 s at 60 Hz), read through `OfflineGameSession.PreMatchTicksRemaining`. The countdown is internal to the session. The phase stays Playing, and no `GameMatchPhase` value or Game-v1 change is added. During the countdown the human's local input gate is closed, bots are not planned and issue no commands, no respawns are scheduled, and `EvaluateEndOfTick` does not run, so `ActiveTicksElapsed`, the match clock and the timeout stay at 0. The harness still steps with no commands, so gravity and settling continue. The HUD shows "MATCH STARTS IN N" with N = ceil(remaining/60), then "FIGHT!" during the first second of the live clock. The `OfflineGameSession` default is 0 ticks. Only `ProductShellHost` sets 300, so tests, benchmarks, `ProductTdmHost` and `ProductTdmBenchmark` are unchanged.

Consequences: the countdown adds 300 ticks to CompletedTick before the 54000-tick match clock starts, so tick numbers for a match are offset by 300 relative to the old start. Consumers that assume CompletedTick equals active time must use ActiveTicksElapsed. Tests: `PreMatchCountdownTests` (4). Rollback: set the product value to 0. Real-player timing and HUD readability are Pending.

## ADR-049 — Accepted: non-gameplay visual architecture boxes for map solids (T078)

Date 2026-11-15. Status: accepted; source merged to main at `ddce776`; package republish and player visual review Pending.

Context: catalog arenas already emit non-gameplay roof slabs, but `MapPackageBuilder.BuildSolidsMesh` skipped `!Gameplay` boxes, so roofs never appeared. Places still read as featureless collision boxes versus the VD5 / Battlefield V environment bar. Expanding gameplay boxes would churn collision/nav identities and ArenaRules ceilings.

Decision: planners may append **non-gameplay** `CollisionBox` architectural details (eaves, door jambs/lintels, window frames, baseboard/caps, curbs, canopy lips, thin industrial trim) with dedicated stable-id ranges that do not collide with gameplay ids. `BuildSolidsMesh` includes every box (gameplay and visual) so roofs and details render. Gameplay boxes (`Gameplay == true`) remain byte-identical in order, center, size, tag and stable id; collision SGAF, nav settings/bake inputs derived from gameplay boxes, spawn/topology rules and ArenaRules ceilings are unchanged. Presentation may strengthen packaged material contrast and cover overlays without importing art. Weapon generator `geometry.weapon` 1.0.1 and soldier loft/P05 stay frozen under ADR-024.

Consequences: packaged map-solids mesh and package/catalog visual identities change and must be rebuilt with `Compile-GameContent -Native` after merge; prior installers remain valid rollback pairs. Visual box count is bounded in tests (<800 extras/map) but is not an ArenaRules ceiling. Rollback: remove visual append + restore gameplay-only `BuildSolidsMesh` filter. Named environment acceptance (VD5) remains Pending.

## ADR-050 — Accepted: packaged architectural surface construction (T081)

Date 2026-11-15. **Decision.** `MapSolidsMesh` adds offline packaged visual detail around the existing gameplay boxes:
- 15 mm edge radii;
- wall footing, coping, end strips and panel joints, at most 20 mm proud;
- cargo corrugation, rails and door hardware, at most 51 mm proud.

Openings are never bridged. The budget is 180,000 vertices per map. Gameplay boxes, collision, nav, seeds, spawns and hit poses stay byte-identical. Map material roles 3–5 (DepotBlue, OxidePaint, Foundation) are added; SGAF already carries ushort slots. Unknown roles fail closed. Visual hashes change, so a native republish is required.

## ADR-051 — Accepted: runtime cover probes share the AI ray budget (T082)

Date 2026-11-15. **Context.** Product map packages carried no cover data, so `SeekCover` never found any. Adding cover data would have changed Game-v1 and every content identity.

**Decision.** `Simulation/AI/CoverFinder.cs` generates cover at runtime:
- **Sampling.** Up to 8 points 4–7 m away, within ±80° of the direction away from the threat.
- **Qualifying.** The first point where a ray from the threat's eye to a crouched chest is blocked wins.
- **Budget.** Probe rays use `PerceptionSystem.TryBudgetedRay`. They share the global 16-ray budget, run after vision, and are capped at 4 per tick.
- **Reachability.** It comes from the normal path request.
- **Claims.** Quantized ids in `CoverReservationBoard`, released on leaving, on path failure, on death and on cancel.

Explicit `CoverSite` lists still take precedence. Authored map cover later arrived with ADR-112.

## ADR-052 — Accepted: packaged first-person glove and sleeve props (T083)

Date 2026-11-15. **Decision.** Each visual closure gets four required SGAF meshes: rifle/pistol × trigger/support glove and sleeve. They are built offline by `FirstPersonHandGeometry` from numeric palms, fingers and cuffs (≤6,000 vertices per hand), and they bind the existing weapon grips. Material slots: 0 sleeve, 1 glove, 2 trim. No soldier joint, hit pose or socket changes. Missing hand dependencies fail closed. Server profiles have no hand assets.

Support-hand reach is an analytic offset that follows the reload phase, with continuous endpoints. Superseded for geometry by the articulated `fp.hand.v2` (ADR-069) and the kernel gloves (ADR-106).

## ADR-053 — Accepted: procedural near-field finish triplets and hip composition (T084)

Date 2026-11-15. **Decision.** `FirstPersonSurfaceBaker` builds four 128 px, 100 mm tiling PBR triplets: coated metal, stippled polymer, woven cloth and glove grain. They use `MaterialBaker.BuildPlane` mips, and `material.surface` is unchanged. They are required visual dependencies, bound through `ProductSurfaceMaterial` at 10 repeats per metre.

The sleeve becomes a continuous ring loft with folds. Hip composition gets a bounded yaw and roll that fades to exactly identity at full ADS, which keeps the sight ray. Gameplay, weapon and soldier identities are unchanged.

## ADR-054 — Accepted: bot footstep hearing, wider vision and a readable lethality envelope (T085)

Date 2026-11-15. **Context.** A playtest found that bots trailed each other, missed enemies behind them and killed too fast to read. Weapon numbers are shared with the player, so lethality has to be tuned in bot aim.

**Decision.**
- **Footstep hearing**, from planner-derived speed: 24 m sprinting, 13 m running, 5 m walking, and always within 2.5 m. It uses no rays.
- **Vision cone:** 120°.
- **Unseen attackers.** Two hits within 1.5 s from an enemy the bot is not fighting, or one hit below 50 health, turn the bot onto that attacker.
- **Accuracy** recovery starts at the end of the reaction delay. A regression test pins the median time-to-kill on a still target: 1.25–2.3 s at 8 m, 1.8–4 s at 20 m, 2.7–7 s at 40 m, and no kill within 0.67 s of the first shot.
- **Spread.** Destinations are chosen by a deterministic spread score. At most 2 allies respond to one noise.

No contract, budget or weapon change ([combat AI](features/ai.md)).

## ADR-055 — Accepted: generated PCM combat sample banks (T086)

Date 2026-11-15. **Context.** Shipping audio was a sine and noise synth that sounded like beeps.

**Decision.** Presentation may ship a deterministic PCM combat sample bank. Found PCM is allowed when the manifest records its source and hash. Commercial licensing is not required for this non-commercial build. Audio extracted from commercial games is forbidden.

`SynthAudioMixer` plays samples with:
- distance attenuation;
- pan;
- HF rolloff;
- a limiter;
- master, effects and UI gains;
- ≤24 voices.

A degraded analytic fallback keeps play going if the bank fails. Extended by ADR-062 and ADR-096 ([audio](features/audio.md)).

## ADR-056 — Accepted: last-weapon quick switch (Q) and local-only muzzle overlay

Date 2026-11-15. **Decision.**
- **Muzzle overlay.** The full-screen muzzle overlay and the "Shot" subtitle apply only to the local human's `ShotAccepted` (`FirstPersonHitFeedback.IsLocalShot`). World muzzle proxies and audio still play for everyone. *Amended by [ADR-150](#adr-150--accepted-aimed-sight-lines-licensed-weapons-as-data-and-weapon-skins): the overlay is removed; the "Shot" subtitle stays local-only.*
- **Last weapon.** An additive optional `LastWeapon` binding (Q) swaps to the previous slot through the existing C0 `SelectedSlot`. On life reset the previous slot starts as the opposite slot. A held absolute slot key wins in the same frame. Legacy settings gain Q when it is free, and Unbound otherwise. The schema stays 2.

## ADR-057 — Accepted: knife and grenade loadout slots (T087)

Date 2026-11-15. **Decision.** C0 stays `C0-v1`, but `PredictionSchema` moves 1→2.
- `Require.Slot` accepts 0..3: rifle, pistol, knife, grenade.
- Prediction holds four `WeaponState` records.
- `WeaponAction.Cooking` = 5 is added.
- The fixtures (`prediction-state.json`, `gameplay-defaults.json`) and `contract-lock.json` are migrated.

**Knife:** 1.8 m hitscan, 55 damage, a 24-tick interval, no ammo, can fire while sprinting.

**Grenade:**
- one per life;
- cook on press, throw on release;
- 120-tick fuse from the cook, and a held cook detonates at the thrower;
- a gravity arc using `ProjectileSpawned`;
- a 5 m falloff blast, up to 100 damage;
- self damage on, friendly damage zero;
- respawn refills it.

**Bindings and bots.** Slot3 and Slot4 (3 and 4) are additive bindings. Bots use the knife when dry at close range and their grenade once at medium range.

**Consequences.** The parked N1 wire format makes no claim of schema-2 compatibility.

## ADR-058 — Accepted: minimap self marker and temporary gunfire reveal

Date 2026-11-15; owner playtest reported the tactical map did not show the local player and asked that enemies who are shooting appear on the minimap. Sole integrator owns the bounded presentation/HUD/docs fix. No contract, sensing, AI, content-format or acceptance waiver.

Context: T074/brandbook required a north-up friendly-only map. The local marker was a `TacticalUi.Line` chevron inside `GUI.BeginGroup`, which commonly clips under IMGUI matrix draws so the self pip vanished while ally `Fill` squares remained. Enemies were never plotted.

Decision:
- Draw the local player with Fill-based center pip and Fill facing tick (no Line inside the map group).
- On enemy-team `ShotAccepted` (not local, not ally), store a short-lived presentation blip from `ShotPayload.Origin` XZ in a fixed 8-slot ring (2.5 s hold, 0.5 s fade). Refresh on repeated shots. Plot coral plus/diamond Fills inside the existing 42 m plate only while the blip is live.
- Silent enemies stay hidden. Do not stream live enemy poses, do not use AI Heard/LKP, and do not change combat authority or sensing.
- Brandbook / visual brief language becomes “friendly + temporary gunfire reveal” rather than absolute friendly-only.

Validation: pure `CombatHudVisual` filter/TTL/ring tests, Simulation suite. Interactive player review remains Pending. Rollback reverts the presentation ring and restores the prior Line chevron / friendly-only wording.

## ADR-059 — Accepted: personal scoreboard Score and combat score badges

Date 2026-11-15. **Decision.** An additive `uint Score` is added to Game-v1 `ParticipantState`, for the scoreboard and results only. Team kills and win rules are unchanged.

| Situation | Score |
|---|---|
| Valid enemy killer | +100 (`PersonalKillPoints`), and no damage sum |
| Other damagers of that life | Their accumulated HP |
| Environmental death | Damagers get HP points only |

Sort order: Score, then kills, then deaths ascending, then ParticipantId. A session-local award ring drives the procedural kill ribbon, centre feed and ammo +N badges. C0 payloads are unchanged, and `game-contract-lock.json` is refrozen.

## ADR-060 — Accepted: local authoritative tightness (stamina)

Date 2026-11-15; owner reported infinite sprint on held Shift and asked for a tightness scale that gates run, slide and jump, restoring fully in 5 s while walking. Sole integrator owns bounded motor / local movement view / HUD / tests / docs. No C0/N1/Game-v1 freeze, online prediction, settings binding or acceptance waiver.

Context: `docs/features/combat.md` deferred stamina until movement was stable. ADR-039 slide already proved the offline pattern: authority state on the motor, readout on `LocalMovementView`, C0 snapshots unchanged. Sprint remained uncapped.

Decision:
- Add authoritative `MotorBodyState.Tightness` in `[0, 1]` (spawn/respawn = 1). Recipe constants on `MotorConfig` (ADR-039 style): continuous sprint empties in **8 s**; walk regen fills in **5 s**; jump costs **0.25**; slide entry costs **0.40**. Slide cooldown from ADR-039 stays independent.
- Gate in `KinematicMotor.Step`: sprint speed/`SprintActive` only while tightness &gt; 0 after this tick’s jump/slide costs; jump and slide entry require their flat costs; empty pool → walk only.
- Regen when grounded, not sliding, and Sprint is not held (walk/idle/crouch-walk). Holding exhausted Shift stays at empty until release. No regen mid-air or during an active slide.
- Expose `LocalMovementView.Tightness01` for a compact combat HUD bar. Do not extend `EntitySnapshot` / `InputCommand` / settings schema.
- Bots share the motor gate automatically; no AI blackboard change required for correctness.

Validation: pure motor drain/regen/cost/exhaust cases in `Tools/Test-Simulation.ps1`; docs/manifest. Interactive feel and installer identity remain Pending. Rollback removes the motor field/gates and HUD bar.

## ADR-061 — Accepted: geometry.weapon 1.0.2 mechanical parts and denser fire FX (T088)

Date 2026-11-15. **Decision.** `geometry.weapon` moves 1.0.1→1.0.2, and 1.0.0 and 1.0.1 are rejected. Body LODs gain silhouette detail. The **magazine** and **cycle** (bolt or slide) become separate packaged meshes (`mesh-*-magazine.bin`, `mesh-*-cycle.bin`). The magazine follows the reload phase, and the cycle opens on `ShotAccepted` and closes in about 90 ms. Sockets, collision dimensions and C0/SGAF are unchanged.

`AnalyticFxPool` adds shell casings and tracers and a denser muzzle. Reduced flash suppresses the muzzle and the tracers.

## ADR-062 — Accepted: stereo found/authored combat WAV bank and per-kind distance (T089)

Date 2026-11-15; owner reported synthetic/beep combat audio and map-wide bot footsteps. Sole integrator owns Presentation/Audio, Content/Audio packaging, pure tests and docs. Extends [ADR-055](#adr-055--accepted-generated-pcm-combat-sample-banks-t086). No C0/Game-v1 freeze, no FMOD/Wwise, no commercial-game extraction, no acceptance waiver.

Context: T086 shipped a mono recipe bank with a soft `1/(1+0.05d)` atten and a single 80 m cull for every cue, so footsteps stayed audible across the map. Owner directed **stereo real-sample quality** (not MIDI/oscillator focus).

Decision:
- **Product path.** Ship interleaved **stereo 48 kHz** WAV clips under `Content/Audio/combat/` with `manifest.json` (kind, variation, file, sha256, source, license). Bank id `combat-audio-bank-v3-stereo`. Client/Package-Release copy the folder beside the player; WAVs stay outside `Assets` so they are not treated as imported art.
- **Mixer.** Play authored L/R with distance gain + HF rolloff and a **mild azimuth balance** (do not mono-collapse then pan). Generated stereo Foley remains emergency fallback when manifest/files/hash fail.
- **Distance.** Per-kind ceilings: footsteps **18 m** with steep atten + 0.45 base gain; reload/death/impact **35 m**; gunfire/headshot **80 m**; UI/ambient listener-local.

Validation: `Tools/Test-Simulation.ps1` audio cases; docs/manifest. FIX10 named device hearing and installer identity remain Pending. Rollback: revert T089 and restore the T086 mono/soft-distance path.

## ADR-063 — Accepted: hit-region damage coefficients (one-shot head)

Date 2026-11-15; owner requested clearer body-part lethality: headshot = death, chest needs several hits, limbs need more. Sole integrator owns `Simulation/Combat/DamageMath`, combat docs/fixtures sync and pure combat tests. No C0 region-ID change, no base rifle/pistol/knife/grenade damage or fire-rate change, no T085 bot-aim retune, no new hand/foot hit volumes.

Context: prior defaults were head×2 / torso×1 / limb×0.75 (rifle head 60 → two shots; limbs ~5). Owner feel target for rifle: **1** head / **3–4** torso / **6–7** limb shots on 100 HP. Region IDs remain Head=1, Torso=2, Arms=3–4, Legs=5–6; hands/feet share limb capsules.

Decision:
- Set `DamageMath.RegionMultiplier` to **head×4**, **torso×1**, **limbs×0.5**. Rounding rule unchanged (`floor(base×mult+0.5)`, min 1).
- Rifle outcomes: head 120 (one-shot), torso 30 (~4 shots), limb 15 (~7 shots). Pistol head also one-shots (100); pistol limbs take more shots — acceptable; primary feel is rifle.
- Sync [gameplay baseline](gameplay-baseline.md) and [combat](features/combat.md). Do not edit frozen C0/Game-v1 locks or `gameplay-defaults.json` weapon base damage.

Validation: `Tools/Test-Simulation.ps1` combat rounding cases; docs/manifest. Named player feel and matching installer remain Pending. Rollback restores ×2 / ×1 / ×0.75.

## ADR-064 — Accepted: knife/grenade FP special actions and throw presentation (T087 follow-up)

Date 2026-11-15; owner reported knife/grenade reused gun animations and grenades could not be thrown visually. Sole integrator owns bounded combat polish + presentation/FX/audio/Game.Contracts lifecycle field. No C0 event-kind change, no SoldierMotion melee choreography, no imported clips.

Context: ADR-057 shipped authority knife melee and cook/throw grenade, but FP still applied gun feedback (muzzle/rifle audio) and never rendered `ProjectileSpawned`, so the held grenade stayed in hand.

Decision:
- Authority: rising-edge cook/melee after equip (`fireHeld && !PreviousFireHeld`); clear `PreviousFireHeld` on equip→Ready so hold-through-draw still cooks/slashes once.
- Game-v1 additive `ActorLifecycleState.WeaponAction` mirrored from `EntitySnapshot.Weapon.Action` (refreeze `game-contract-lock.json`).
- Presentation: `FirstPersonSpecialActions` slash vs close-range stab (same-tick body Impact/Damage); grenade cook raise from `WeaponAction.Cooking`, throw arc + hide held prop on `ProjectileSpawned` / empty magazine; `CosmeticGrenadeFlight` gravity arc until nearby Impact.
- FX/audio: skip knife muzzle/overlay/gunfire reveal; map knife ShotAccepted to impact cue; soft UI cue on ProjectileSpawned.

Validation: Simulation knife/grenade/view/FX tests; Game lock verify; docs/manifest. Interactive player/installer Pending. Rollback restores prior lifecycle DTO/lock and gun-path FX for knife.

## ADR-065 — Accepted: screen-space PiP rifle scope (blurred periphery)

Date 2026-11-15; owner reported rifle ADS covered the whole screen with an opaque black tube. Sole integrator owns Presentation optic math, a lightweight blit presenter/shader, IMGUI housing/reticle and docs. No C0/Game-v1 change, no second optic camera, no URP Volume/DOF stack, no acceptance waiver.

Context: T088 shipped a procedural circular mask that filled outside the lens with near-black while blending the whole gameplay camera FOV tighter. That matched an analytic tube but not the desired picture-in-picture look (sharp zoomed lens, live blurred unzoomed world outside). Brandbook still forbids recursive render-to-texture optics.

Decision:
- **Single-camera screen-space PiP.** Keep hip FOV on the gameplay camera for rifle ADS. Magnification is digital UV zoom inside the lens (`ads/hip` ratio, same 42/80 cosmetic). Outside the circle: separable blur of the hip-FOV frame. Soft analytic housing rim in the composite + thin IMGUI ring/mil-dot. No opaque full-screen black fill.
- **Pistol unchanged.** Iron sights keep real camera FOV blend + edge vignette.
- **Accessibility.** `ReducedCameraMotion` keeps hip FOV and skips blur/digital zoom; housing/reticle may still fade in.
- **Shipping.** `Shooter/AdsScopePip` is preloaded beside `ProceduralSurface`; ADR-013 null `postProcessData` stays. Not a stock URP Volume feature.

Validation: Simulation pure optic tests; provenance for new shader/presenter; docs/manifest. Named player optic review remains Pending. Rollback restores black-tube `AdsScope` fills and whole-camera rifle FOV blend.

## ADR-066 — Accepted: non-commercial UI typeface bank (Barlow Condensed)

Date 2026-11-15. **Context.** ADR-002 allowed only the engine IMGUI font.

**Decision.** The non-commercial build ships Barlow Condensed (OFL) as Unity TrueType fonts in `Presentation/Fonts/Resources/`, loaded by `UiFonts`:

| Use | Weight |
|---|---|
| Display (≥22 px) | Bold |
| Body | Regular |
| Buttons | SemiBold |

The engine font is the fallback. `Tools/provenance-allowlist.json` `namedFontSources` pins the TTF hashes. The OFL text lives at `Content/Fonts/OFL-BarlowCondensed.txt` and in the release `LICENSES.txt`. The map visual closure records `fontException: ui-typeface-bank-v1`. Player-facing copy uses short military FPS language (`ShellUiCopy`, `InsertionScreenCopy`).

## ADR-067 — Accepted: soldier motion.v5 slide pose, gait stability and motor corner anti-launch

Date 2026-11-15. **Context.** Models flickered, sprint feet were bad, slide had no animation, and sprinting into wall/floor corners launched the actor upward.

**Decision.**
- **Motor.** After `SlideMove`, vertical velocity is clamped to ≤0 unless a jump ascent owns the tick. Non-walkable contact never adds upward velocity. `TryStep` requires a real rise.
- **Motion.** Motion moves to `soldier.motion.spike.v5`, which adds a cosmetic `Slide` dive pose and walk/run hysteresis (3.8 / 3.2 m/s).
- **Presentation.** Gait is driven from the authoritative `LocalMovementView` speed and distance, and the displayed feet blend toward the authority feet. Hit capsules stay tick-snapped.

## ADR-068 — Accepted: procedural arsenal visual profiles and finishes

Date 2026-11-15. **Decision.** `geometry.weapon` moves 1.0.2→1.0.3. Rifle and pistol use numeric section lofts, a slotted cage, fasteners, recesses, a muzzle collar and a faceted slide. The knife gets a ground blade, and the grenade an ovoid shell with spoon and ring.

Weapon material slots are:

| Slot | Material |
|---|---|
| 0 | Coated metal |
| 1 | Polymer |
| 2 | Machined steel |
| 3 | Recess/rubber |
| 4 | Olive enamel |

Three new 128² PBR triplets supply them through the visual closure. Sockets, collision, seeds and LOD ceilings are unchanged. Old recipes are rejected.

## ADR-069 — Accepted: articulated near-field hands and global analytic reflections

Date 2026-11-15. **Decision.**
- **Hands.** `fp.hand.v2` gives each of the four slots its own 17-joint, camera-only glove and sleeve rig. These are 8 skinned meshes plus skeletons in the visual closure, using the existing SGAF skin codecs. The fingers release and regrip through reloads, and the trigger finger follows the shot cycle. The magazine moves only after the support hand reaches it.
- **Weapons.** `geometry.weapon` moves 1.0.3→1.0.4 for selective bevels and a rounder barrel.
- **Reflections.** One generated 64² RGBAHalf mip-chained cubemap is the global reflection fallback outside the local probe. It is approximate, not a GGX prefilter.

## ADR-070 — Accepted: bot tactics tranche (cover peek, wall hearing, ledge strafe, route spread) (T090)

Date 2026-11-15. **Decision.** Tactics improve within the same budgets:
- **Cover peek.** Probes prefer a hidden point with a clear left/right peek. A blind but hidden point is the fallback. They share the ≤4 probe / ≤16 total ray budget.
- **Hearing through walls.** Gunfire uses a direct ear→source occlusion ray, outside the vision budget. Footsteps beyond 2.5 m use leftover budgeted rays at most once per bot every 12 ticks, failing open.
- **Ledge strafe.** A downward probe at the look-ahead foot flips or cancels the strafe on a drop of more than about 0.55 m.
- **Route spread.** Destinations within about 9 m of an ally's remaining path corners are penalized.

Budgets, determinism and the planner seam are unchanged ([combat AI](features/ai.md)).

## ADR-071 — Accepted: Oil Depot third map and limited elevated routes

Date 2026-11-15. **Decision.** A third catalog map is added: `oil-depot` (Oil Depot), using generator `map.oil` / `shooter.recipe.map-oil.v1` with seed `460072032`. Game-v1 is unchanged (`MapId` is a string). `WellKnownMaps.OilDepot` and the oil workloads are registered.

**Limited verticality:**
- Thin gameplay slabs (≤0.40 m) are walkable stairs and catwalks.
- `CompoundConnectivity` occupancy is Y-aware, so decks do not seal underpasses.
- Climbing uses layered pathfinding.
- Native and software nav bakes emit those slabs.
- The motor step and slope limits are unchanged.

**Addendum.** Compound roof slabs became walkable under the Y-aware occupancy. Only the B02/B03 `routeHash` in `Benchmarks/b02-b03-m3-freeze.json` was refrozen, with owner approval. The layout was later rebuilt by ADR-109.

## ADR-072 — Accepted: DefinitionId weapon profiles (catalog + visual bind)

Date 2026-11-15. **Decision.** **The slot is not the identity.** Slots 0..3 stay primary, sidearm, melee and throwable. Behavior and look resolve from `DefinitionId`:
- `WeaponCatalog` (Simulation) owns the combat definitions; `WeaponDefinition.FromId` delegates to it.
- `WeaponVisualProfiles` (Presentation) binds meshes and optics.
- `WeaponLoadoutPolicy` builds the four `WeaponState` records.
- Game-v1 `ActorLifecycleState` gains an optional `ActiveWeaponDefinition`.

`geometry.weapon` 1.0.5 requires `parameters.silhouette` (`standard` | `carbine`). There is still no fifth slot. Superseded in data form by ADR-077 (definition files) and ADR-102 (named arsenal).

## ADR-073 — Accepted: life-scoped multi-kill and headshot HUD badges

Date 2026-11-15. **Decision.** The session tracks a kill streak for the local human's current life. It resets on death and has no Score bonus. The internal `LocalScoreAward` ring carries the streak plus an optional `Headshot` award (0 points) when the fatal hit was to the head. The HUD shows:
- `ENEMY KILLED`, `DOUBLE KILL`, `TRIPLE KILL` or `MULTI KILL` (4+);
- an extra headshot feed row.

Score math, team rules, Game-v1 and C0 are unchanged. A +20 headshot Score bonus came later in ADR-097.

## ADR-074 — Accepted: compact 64 × 80 m arenas with distinct per-map layouts

Date 2026-11-15. **Context.** The owner found the maps too big, with every fight in the middle, and too alike.

**Decision.** Every arena is 64 × 80 m with anchors at z = ±34. `ArenaRules` thresholds shrink:
- playable 56–72 × 72–88 m;
- anchor separation 60–76 m;
- spawn→centre path 26–44 m;
- spawn→enemy path 60–100 m;
- sightline ≤48 m.

`ArenaLayout` gains `ArenaSymmetry` (MirrorZ or Rotate180). Free-standing separator walls are retired. Blocking geometry must be readable objects (`ArenaFeature` with `ArenaFeatureDressing`). The planners move to `environment.*.arena` 3.0.0 (oil 2.0.0). Map ids, seeds, schemas, SGAF and nav settings are unchanged, but package identities change.

Superseded for layout by ADR-109 site plans, which keep the 64 × 80 m frame.

## ADR-075 — Provisional: third-party code libraries for noise, runtime rigging and spatial audio

Date 2026-11-16. **Context.** ADR-002 bans imported visual *content*, not third-party *code* that turns numeric recipes into output. Pure folders must stay C# 9 / .NET Standard 2.1 and Unity-free, which rules out .NET 6+ physics and MonoBehaviour character assets.

**Decision.** Three libraries were considered. Each must pass its own pinned-version spike before it is adopted.

| Library | Use | Outcome |
|---|---|---|
| **FastNoiseLite** (MIT) | Noise sampling primitive in `Generation/Core` | **Accepted** |
| **Unity Animation Rigging** | Runtime IK correction | **Rejected** |
| **Steam Audio** (Apache-2.0) | Presentation-only HRTF and occlusion | **Provisional** (T094) |

**FastNoiseLite.** Accepted as a sampling primitive (T091/T092).
- **Precision.** Upstream `float` math differed by about 1 ulp between Mono and .NET. The vendored `Generation/Core/Noise/ThirdParty/FastNoiseLite.cs` is therefore a mechanical double-precision port, generated from the pinned upstream bytes by `Tools/port_fastnoiselite_double.py`. `--check` re-derives it, and hand edits are not allowed.
- **Usage.** Recipes use only `Generation/Core/Noise/NoiseField.cs`, with seeds from `NamedRandomStream` and every setting explicit. Tileable sampling blends lattice-shifted copies.
- **Provenance.** `Tools/provenance-allowlist.json` gains `namedThirdPartyCodeSources` and `namedNativeBinaries`. Any unlisted `ThirdParty/` file fails.
- **Evidence.** Golden values match bit-for-bit across lanes.

**Animation Rigging.** Rejected (T093). The spike worked, but adoption would have refrozen the toolchain hash in every lock. Pose corrections stay in the pure `TwoBoneIk` inside `SoldierMotion`. The follow-up gaps are:
- collision-backed `ISoldierGround` for remote soldiers;
- per-profile support grips;
- a bounded head look-at.

Corrected poses never feed Simulation, hit volumes or AI.

**Steam Audio.** Still Provisional (T094). It needs per-voice spatialization against gameplay collision, native binaries in the allowlist and the stereo mixer as fallback.

**Spike gates for any library:**
- the version is pinned;
- provenance passes;
- the pure suites and cross-lane goldens pass;
- the Client build passes;
- reference-laptop CPU is measured;
- a named review is done.

## ADR-076 — Accepted: offline-only scope and bounded local evidence

Date 2026-11-16. **Context.** The C: drive filled. `Artifacts/` held 37 GB of retained players, servers, packages and installers, and nothing pruned them.

**Decision.**
1. **Offline scope.** The product is offline TDM against bots until the owner decides on multiplayer.
   - `Networking` stays in git but is parked: no new code, and no Unity assembly references it.
   - Neither CI nor the release flow builds the Dedicated Server; `Build.ps1 -Target Server` still works on request.
   - No new `UNITY_SERVER` guards or transport hooks are added.
   - Simulation stays the single authority and Presentation stays read-only.
   - Server gates read as **Parked**, not Pending.
2. **One output per pipeline.** After a non-FAIL run, `Save-ShooterRun` (`Tools/Unity.Common.ps1`), `Package-Release` and `Build-Installer` delete older runs of the same action. `SHOOTER_KEEP_RUNS` raises the count. Small JSON reports are first copied to `Artifacts/reports/<action>/<commit>/<run>/`. A failed run never deletes the last good one.
3. **Scratch deleted.** Package rehearsal trees are deleted after success.
4. **Free-space floor.** Heavy wrappers refuse to start below `SHOOTER_MIN_FREE_GB` (default 5). `Tools/Disk-Report.ps1` reports usage.
5. **One-time cleanup.** About 33 GB was deleted.

**Consequences.** Handoffs cite reports and commits, not stored players. Run heavy wrappers one at a time.

**Architecture review addenda (2026-11-16):**
- **`material.surface` 1.1.0** samples its fields through `NoiseField`. Shipped recipes stay on 1.0.1 until reviewed.
- **IK.** `TwoBoneIk` is the only IK solver.
- **JSON readers.** The four readers (`JsonValue`, `MapJsonValue`, `UserSettingsJson`, `CombatAudioManifest`) stay separate on purpose, because each enforces a different policy.
- **Shared helpers.** Tools share helpers through `Tools/TestResults.ps1` and `Tools/shooterlib.py`.
- **Asmdef mirroring.** Each pure asmdef has its own `Tools/<Assembly>` project. `Tools/verify_asmdef_graph.py` fails on drift.
- **Moved code.** `Presentation/Model` holds the Unity-free presentation code. `World/Navigation` and `World/Streaming` moved under `World/Runtime`.
- **Pruning.** `MapPackagePublisher.PruneSuperseded` deletes package directories the new index no longer references, but only for maps, profiles and weapons included in that publish.
- **Deferred:** splitting the large classes, and moving map packaging out of `Generation/Core/Environment`.

## ADR-077 — Accepted: weapon definition files generate both weapon catalogs

Date 2026-11-16. **Context.** After ADR-072, adding a weapon still meant editing two parallel catalogs plus id switches for the kill feed and audio.

**Decision.** There is one file per weapon: `Content/Weapons/<name>.weapon.json` (`shooter.weapon.v1`). It holds:
- the id and order;
- the label and family;
- `combat`;
- `visual` (mesh key, recipe link, optic, magazine cycle, handling);
- `audio.shot`;
- `hud.killFeedGlyph`.

`Tools/generate_weapon_catalog.py` validates every file and writes `WeaponCatalog.g.cs` and `WeaponVisualProfiles.g.cs`. Numbers keep their exact JSON literal text, so the output is bit-identical. Enum values are read from the C# sources. `--check` runs in CI.

Profiles route the shot voice (`ShotVoice`) and the kill-feed glyph. Unknown ids fall back to the rifle ([weapons](features/geometry-weapons.md#adding-or-tuning-a-weapon-adr-077)).

## ADR-078 — Accepted: shared weapon package separate from map packages

Date 2026-11-16. **Context.** Every map visual package embedded every weapon mesh, so a new weapon touched many files and every map package.

**Decision.**
- The generator also emits `WeaponMeshCatalog.g.cs`, with one source per mesh key: a `geometry.weapon` recipe or a built-in prop.
- `WeaponPackage` builds one `shooter.weapon-package.v1` package, published beside the maps, and `weapons.json` (`shooter.weapon-package-index.v1`) names it. Gun bytes equal the former embedded artifacts. Props use `geometry.loadout-prop`.
- Map visual packages drop weapon meshes, so their roots change once.
- `VerifiedMapPackageStore` verifies the weapon package once and attaches it (`WithWeapons`).
- `Package-Release` ships and closure-hashes it. The native guard requires identical weapon packages.

**Consequences.** A weapon that reuses an existing mesh key needs only its definition file and a content republish.

## ADR-079 — Accepted: engine toolchain lock separate from the build lock

Date 2026-11-16. **Context.** `toolchainHash` (the SHA-256 of `toolchain-lock.json`) is embedded in all content and frozen in three locks, yet it also covered packages that never affect generated bytes.

**Decision.**
- **`toolchain-lock.json` schema 2** keeps only content-shaping inputs: editor and revision, URP/curated Core RP, AI Navigation, graphics API and the .NET SDK.
- **`build-lock.json`** (`shooter.build-lock.v1`) holds the other packages (Input System, Test Framework), backends, targets, modules, the allowlist version and the transport version. Changing it leaves `toolchainHash` unchanged.

**Enforcement.**
- `Assert-ShooterLockedPackages` requires every direct manifest dependency to match one of the two locks.
- `ShooterBuild.CheckToolchain` merges them.
- Build manifests record `buildLockHash`, and `Package-Release` and `Benchmark` check it.

There was a one-time refreeze to `toolchainHash` `a8331fe2…0500`. Only that field changed in the three locks. Settings provenance was regenerated, and all content was republished.

## ADR-080 — Accepted: code-built post-processing, HDR and SSAO per quality tier

Date 2026-11-16. **Context.** URP post data references stock images that the art audit forbids, so the image was untonemapped LDR with no AO.

**Decision.**
- `ShooterPostProcessingBuild.ConfigureAssets` builds `Settings/ProductPostProcessData.asset` with stock post shaders and generated lookups only: a 16 px ordered dither and one-pixel zero lookups. Film grain and SMAA are never enabled.
- Balanced and High get their own renderers with InterleavedGradient SSAO, so URP strips the stock noise images. HDR is on for Balanced and High.
- `ProductPostProcessing` builds one code-created global volume from `PostProcessingTier`. Only the product camera uses it, and a quality change reapplies it.

Per-tier values are in [materials and rendering](features/materials-rendering.md#shaders-and-lighting). Baked AO followed in ADR-081.

## ADR-081 — Accepted: baked ambient-occlusion volume per map

Date 2026-11-16. **Decision.**
- **Bake.** `MapAmbientOcclusionVolume` bakes sky visibility over an 80 × 16 × 96 m box at 0.5 m × 1 m × 0.5 m (160 × 16 × 192 cells). Each cell casts 17 lattice directions up to 6 m against the collision boxes, with upward rays weighted more. Solid cells are dilated from their open neighbours. The math is IEEE double only, with no trigonometry.
- **Packaging.** It ships as `lighting-ambient-occlusion.bin`, an SGAF `rgba8-linear` atlas required in every map visual package.
- **Shading.** `Shooter/MapSurface` keeps URP Lit's forward pass, but multiplies indirect occlusion by the volume sampled 0.35 m along the normal.
- **Strength.** 1.0 on Low and 0.8 on Balanced/High (`PostProcessingTier.AoVolumeStrength`).
- **Determinism.** Golden hashes match in `AmbientOcclusionVolumeTests` (.NET) and `AmbientOcclusionVolumeEditModeTests` (Mono).

## ADR-082 — Accepted: geometry.weapon 1.1.0 parametric rifle parts

Date 2026-11-16. **Decision.** `geometry.weapon` 1.1.0 sits beside the frozen 1.0.5. A rifle states `parameters.parts` in integer millimetres:
- `handguardFrontMm`, `barrelFrontMm`, `topRailTeeth`;
- the gas block, gas tube and front sight positions;
- `stock` (`fixed`/`none`) and `optic` (`compact`/`none`).

`WeaponParts` enforces ranges and order. The 1.0.5 `standard`/`carbine` presets build byte-identical output under 1.1.0. Sockets, collision, magazine and cycle part keep the baseline.

Fingerprints use each recipe's own version. A definition may give `visual.geometryParts` inline instead of a recipe. `feature-content-lock.json` was refrozen.

**Consequences.** A new rifle shape is one file plus a content republish (recipe baseline).

## ADR-083 — Accepted: map registry, arena layout documents and the generic map.arena recipe

Date 2026-11-16. **Context.** A map id was hard-coded in about fifteen places.

**Decision.**
- **Registry.** Each map is one file, `Content/Maps/<id>.map.json` (`shooter.map-definition.v1`), holding:
  - id, order, name, description and seed;
  - the recipe generator and the planner;
  - presentation hints (`sky`, `groundSurface`).

  `Tools/generate_map_registry.py` writes `MapRegistry.g.cs` (`--check` in CI). Recipes, planners, the release catalog, `MapContent`, `Compile-GameContent -Map`, the sky, the yard surface and the menu cards all read it. Release policy lists stay deliberate, and `MapRegistryReleasePolicyTests` fails until they match.
- **Layout documents.** `ArenaLayoutDocument` is a planner written as data: identity, layout and ordered kit operations in integer millimetres.
- **Generic recipe.** `map.arena` / `shooter.recipe.map-arena.v1` is the recipe for every new map. `content-format-lock.json` was refrozen (source hashes only).

Adding a map is described in [maps](features/tdm-map-layouts.md#adding-a-map-adr-083).

## ADR-084 — Accepted: analytic SDF UI primitives and UI motion model

Date 2026-11-16. **Context.** `TacticalUi` drew everything as flat white rectangles. ADR-002 rules out sprite art.

**Decision.**
- **Shader.** `Shaders/UiSdf.shader` (`Shooter/UiSdf`) evaluates analytic signed distances:
  - shapes: rounded rect, circle/ring, arc, triangle, diamond, vignette;
  - styling: fill or stroke, gradients, soft shadow, glow and a glint.
  - Output is premultiplied, it respects the IMGUI clip mask, and it samples no texture.
- **Drawer.** `Presentation/Session/UiSdf.cs` draws one quad per shape during Repaint, with one-pixel AA at any scale. If the shader is unavailable, `TacticalUi` falls back to its flat path.
- **Motion.** The pure `UiMotion` provides easing, a damped follow and stamp, slide, stagger, count-up and pulse envelopes. Reduced motion snaps; reduced flash removes the glint and softens glows.
- **Tokens.** `UiShapeParams` ([UI design system](brandbook.md)).
- **Build.** `ShooterBuild` preloads the shader in client players.

**Addendum (HUD review):**
- The ribbon, ammo plate, tracks and weapon silhouettes were improved, and hip reticle arms are 1.5 px.
- Rifle hip framing was moved so the muzzle sits below and off the reticle (`hipRotationDegrees`, `nearFieldHipBias`), guarded by `FirstPersonHandlingTests.HipMuzzleStaysBelowAndOffTheReticle`.
- A review-only `-shooterUiGallery 1` flag shows the medals and controls.

## ADR-085 — Accepted: generated SDF icon atlas with mesh-traced weapon silhouettes

Date 2026-11-16. **Decision.** The icon generator lives in `Generation/Core/Icons`:
- **`IconShape` / `IconRecipe`.** Analytic SDF shapes in integer units, combined by union and subtraction. Math is IEEE only.
- **`IconLibrary`.** Original glyphs:
  - headshot, elimination, assist, ammo, magazine, health and reload;
  - markers;
  - ranks and stars;
  - two fictional faction emblems that differ in shape;
  - medal and crown;
  - the settings categories.
- **`MeshSilhouette`.** Traces each weapon's side view from its packaged meshes (4× supersampled coverage and an exact distance transform), so the icons match the 3D models.
- **`IconAtlas`.** Packs one R8 SDF atlas: 64 px cells with an 8 px spread.

**Runtime.** `UiIconAtlas` builds the atlas in memory at first use, and again when the weapons register (`RegisterWeapons`). It is never written to disk, so the art audit and the content format are unchanged. `Shooter/UiSdf` gains `UiShapeKind.Glyph`.

**Used by:**
- kill-feed icons;
- the ammo-plate silhouette;
- settings tabs;
- team tables with emblems and the top-scorer crown;
- career insignia (ADR-108).

If the build fails, the ADR-084 shapes are used instead. A cross-lane golden hash matches between .NET and Mono.

## ADR-086 — Accepted: animated debrief and front-end motion

Date 2026-11-16. **Decision.**
- **Debrief model.** The pure `ResultsPresentation` derives up to four awards from the final rows:

  | Award | Winner |
  |---|---|
  | MVP | Highest score |
  | Top Fragger | Most kills |
  | Survivor | Fewest deaths, with at least 1 kill |
  | Sharpest | Best K/D, with at least 2 kills |

  It also owns the reveal timeline: banner sweep, score count-up, staggered award cards, then tables. Reduced motion shows the final state at once.
- **Results screen.** `ProductShellHost.DrawDebrief` draws the team-tinted banner, counting scores with emblems, medal award cards and the tables.
- **Screen entry.** `ShellMotion` makes full-screen pages rise 18 px out of a short veil, or only fade under reduced motion. Gameplay and overlays are never veiled.
- **Menu camera.** `ProductMenuScene.ApplyCameraDrift` adds slow bounded sway, a one-time push-in and pointer parallax, on real elapsed time. Reduced motion holds it still.
- **Review preview.** `-shooterUiGallery results` previews the debrief over sample rows.

## ADR-087 — Accepted: tactical HUD craft, first tranche

Date 2026-11-16. **Decision.** HUD craft, read-only and with no authority change.

**First tranche:**
- SDF damage-direction arcs;
- an authority-tick reload ring;
- up to 30 round glyphs;
- rotated ally/self arrows and enemy gunfire glyphs (ADR-058 rules);
- team-plated elimination rows with smooth placement;
- a hit-marker pop with a gold headshot variant;
- a bounded low-health pulse.

Reduced motion removes pop, slide and row travel. Reduced flash holds the vignette and softens the arcs. Tokens are in the [UI design system](brandbook.md).

**Second tranche:**
- **Compass.** The chevron points to the team-2 spawn from verified map metadata, never live enemy poses.
- **Insertion screen.** Draws collision footprints and spawn markers once verified data exists.
- **Rotating content.** Tips rotate. Media and tips freeze under reduced motion.
- **Branding.** A stencil wordmark, lifting operation cards and outlined keycaps.
- **Binding phases.** Verified binding is split into cancellable phases (map, weapon, soldier, FX, session) with a paint yield after each. Indivisible uploads over 33 ms log an overrun.

## ADR-088 — Accepted: seeded noise material family

Date 2026-11-16. Context: owner assigned the complete visual roadmap after `08eb4de`. Sole integrator; no gameplay or acceptance waiver.

Decision: Add material.noise 1.0.0 / shooter.recipe.material-noise.v1 with concrete, plaster, rust, painted-steel, asphalt, gravel, corrugated-metal and camo-fabric roles. Named NoiseField streams supply periodic cellular cracks, broad staining, warped streaks, chipped coating, aggregate/tar and cloth patterns. Bake physically scaled normals and linear RGBA albedo/mask mip chains offline at 128 pixels (256 on High). Existing material.surface 1.0.1/1.1.0 remains frozen. Extend map presentation metadata with opt-in material roles; retain collision/nav/spawn identities. Refreeze only the new registry inventory and explicitly add the generator row, schema and fixture.

Consequences: procedural numeric sources only, presentation read-only, quality-independent gameplay and the pinned toolchain remain binding. New visual bytes are republished under their stated identities.

Evidence: required pure/cross-lane/provenance/build checks and limitations are recorded in the visual-roadmap handoff before delivery. Missing player, reference and owner evidence remains Pending.

Rollback: revert this ADR implementation and republish matching source/content; retained old packages keep their original identities.

## ADR-089 — Accepted: weathered map surface shading

Date 2026-11-16. Context: owner assigned the complete visual roadmap after `08eb4de`. Sole integrator; no gameplay or acceptance waiver.

Decision: Retain the URP Lit forward/shadow/depth paths and the one normal/mask keyword set. Add AO-linked grime/roughness, low height-band dirt, 20 m macro variation and triplanar detail normal sampling. All additions are visual only; measure Low cost in the release player. The detail uses already packaged numeric normal maps; no new imported textures or geometry.

Consequences: procedural numeric sources only, presentation read-only, quality-independent gameplay and the pinned toolchain remain binding. New visual bytes are republished under their stated identities.

Evidence: required pure/cross-lane/provenance/build checks and limitations are recorded in the visual-roadmap handoff before delivery. Missing player, reference and owner evidence remains Pending.

Rollback: revert this ADR implementation and republish matching source/content; retained old packages keep their original identities.

## ADR-090 — Accepted: packaged procedural decals and versioned visual layout operations

Date 2026-11-16. Context: owner assigned the complete visual roadmap after `08eb4de`. Sole integrator; no gameplay or acceptance waiver.

Decision: Bake an eight-cell numeric decal atlas (stencil letters/numbers, hazard stripe, unit marking, oil, scorch and bullet damage) into SGAF. Arena layout documentVersion 2 adds visual-only decal operations and retains version-1 parsing; ignored visual operations never advance collision stable IDs or change navigation/spawns. Publish static decal placements in the verified map closure. Balanced/High configure the locked URP screen-space Decal renderer feature and projectors; Low uses depth-biased mesh quads. Impact marks use a bounded 64-slot pool and authority Impact events; no new collision queries. New shader passes use only the generated atlas. Refreeze the affected format registry source inventory explicitly without changing SGAF v1.

Consequences: procedural numeric sources only, presentation read-only, quality-independent gameplay and the pinned toolchain remain binding. New visual bytes are republished under their stated identities.

Evidence: required pure/cross-lane/provenance/build checks and limitations are recorded in the visual-roadmap handoff before delivery. Missing player, reference and owner evidence remains Pending.

Rollback: revert this ADR implementation and republish matching source/content; retained old packages keep their original identities.

## ADR-091 — Accepted: numeric sky atmospheres, map grades and actor grounding light

Date 2026-11-16. Context: owner assigned the complete visual roadmap after `08eb4de`. Sole integrator; no gameplay or acceptance waiver.

Decision: Add a code-only cube sky with a once-per-map NoiseField cloud bake, morning haze / overcast / golden-hour presets from registry sky hints, matching reflected environment and height fog. Per-map integer grade parameters generate a 32-cube linear lookup for Balanced/High; Low uses only ColorAdjustments in LDR. Actor root samples of the verified AO volume drive one cosmetic visibility value per actor, plus a code-only contact shadow on Low. New sky/grade bytes have matching .NET and Mono goldens; no gameplay light/visibility changes or runtime geometry generation is introduced.

Consequences: procedural numeric sources only, presentation read-only, quality-independent gameplay and the pinned toolchain remain binding. New visual bytes are republished under their stated identities.

Evidence: required pure/cross-lane/provenance/build checks and limitations are recorded in the visual-roadmap handoff before delivery. Missing player, reference and owner evidence remains Pending.

Rollback: revert this ADR implementation and republish matching source/content; retained old packages keep their original identities.

## ADR-092 — Accepted: numeric volume-noise combat flipbooks

Date 2026-11-16. Context: owner assigned the complete visual roadmap after `08eb4de`. Sole integrator; no gameplay or acceptance waiver.

Decision: Add fx.flipbook 1.0.0: an 8 by 8 frame sequence for smoke puff, dust puff, fireball, muzzle star and spark streak. Integrate three-dimensional FBm and finite-difference curl advection along a volume ray with polynomial density envelopes; use IEEE operations only in hashed output. Store complete linear RGBA atlas mip chains through SGAF, cache immutable offline bakes and verify matching .NET/Mono aggregate goldens. No images or sprites are imported.

Consequences: procedural numeric sources only, presentation read-only, quality-independent gameplay and the pinned toolchain remain binding. New visual bytes are republished under their stated identities.

Evidence: required pure/cross-lane/provenance/build checks and limitations are recorded in the visual-roadmap handoff before delivery. Missing player, reference and owner evidence remains Pending.

Rollback: revert this ADR implementation and republish matching source/content; retained old packages keep their original identities.

## ADR-093 — Accepted: bounded particle combat presentation

Date 2026-11-16. **Decision.** Combat mesh proxies are replaced by code-built, manually advanced ParticleSystems that use the verified SGAF flipbooks (ADR-092). The bounded `AnalyticFxPool` and the event timing stay.
- **Low** emits fewer particles and skips depth softening.
- **Weapon definitions** gain a validated `muzzleFx` profile, plus a smoke wisp and HDR tracers.
- **Grenades** add flash, fire, smoke, a shockwave, debris and a scorch mark, with cosmetic camera shake gated by reduced motion.
- **Movement** produces bounded footstep and slide dust.
- **Reduced flash** suppresses flash, fire and tracers.

No simulation change.

**Addendum (surface impacts).** The pure `ImpactSurfaceFx` resolves the impact type read-only from the verified packaged boxes (`MapSolidsMesh.Classify`) and the registry `groundSurface`:

| Surface | Effect |
|---|---|
| Metal | Sparks |
| Concrete | Dust and chips |
| Dirt | A brown kick-up |

Feature envelopes (vehicles, sandbags) are classified by box alone.

## ADR-094 — Accepted: bounded soldier presentation revision and P05 reopening

Date 2026-11-16. **Decision.** The visual roadmap reopened ADR-024 for at most three measured candidates or 90 minutes of P05 clearance and eye-solver work. The P05 gate stayed unchanged.

The new soldier kit, `soldier.loft` 1.0.3, adds:
- lofted uniform and equipment modules;
- camo and fabric;
- numeric insignia;
- a 10-µm output lattice for Mono/.NET portability.

1.0.2 stays buildable. Cosmetic ground reads the gameplay collision boxes, and each weapon profile supplies its own grip targets.

**Outcome.** All three candidates **FAILED**: arm clearance −55.6, −57.7 and −11.5 mm. The product kept the baseline solver, and the failed correction stayed opt-in (`-shooterP05Candidate`). Superseded by ADR-095.

## ADR-095 — Accepted: structural weapon-from-eye shooting posture (P05 reopening)

Date 2026-11-17. **Context.** All three ADR-094 candidates only pulled the head onto the sight line of a weapon whose stock stayed on an unraised shoulder. The sight line runs just 55 mm above the stock socket, so the head landed on the trigger arm.

**Decision.** The owner reopened P05 once more for one structural revision of the `SoldierMotion` presentation posture (`ShootingPosture`). It may change:
- the right-clavicle shooting posture, which moves the stock socket;
- a head pose that puts the right eye on the sight line by construction, with the neck solved to that target;
- the spine distribution of aim yaw;
- the elbow solve after the head;
- an outward support-hand reload bow.

The skeleton, limbs, recipes, sockets, the `ArmBodyClearance` proxy, gameplay hit volumes and Simulation stay unchanged.

**Gate**, fixed in advance on the unchanged `SoldierClearanceTests` envelope:
- arm clearance ≥0;
- eye/sight residual ≤5 mm;
- grip ≤2 cm;
- stock error ≤1e-5 m.

The bound was 180 minutes.

**Outcome.** PASS. Clearance +3.0 mm and eye residual 0 mm. `soldier.motion.v6.shooting` became the product default (later v7, ADR-100), and `-shooterP05Candidate` was retired. P05-D01–D03 are numerically resolved. P05 visual acceptance stays **FAIL** until a named visual review ([defect inventory](visual-defect-inventory.md)).

## ADR-096 — Accepted: music channel, combat sample bank v5 and owner audio-source relaxation

Date 2026-11-17. **Context.** Reload, knife and grenade cues sounded synthetic, and there was no music.

**Decision.**
- **Source policy.** In this non-commercial build, a source's license no longer gates selection. It is still recorded with the SHA-256. This amends ADR-055/062. Audio extracted from commercial games stays forbidden.
- **Bank v5.** Adds sidearm reload, knife hits, grenade pin/bounce/far blast, dry fire, weapon switch, hit marker, kill confirm, flyby, distant battle and UI hover/click/back. Each cue has 1–8 variations. It is built by `Tools/build_audio_bank.py` from `Tools/audio-sources.json`.
- **Routing.** Presentation only:
  - reload Foley is time-fitted to the reload window;
  - knife hit pairing;
  - local hit and kill ticks;
  - flybys within 2.5 m;
  - analytic grenade bounces;
  - a distant-battle bed.

  No event contract changes.
- **Music.** `MusicDirector` drives `UnityMusicOutput`: menu → silence while loading → calm bed → tension bed → stinger → results loop, with ducking. Tracks are OGG from `Content/Audio/music`, with hashes. The built-in UnityWebRequest audio modules are lock-exempt.
- **Menu sound.** A UI mixer gives the menu sound.
- **Settings.** An additive `musicVolume` (default 0.6). Schema stays 2, and the Game-v1 lock is refrozen.

See [audio](features/audio.md).

## ADR-097 — Accepted: headshot kill Score bonus

Date 2026-11-17. Context: owner playtest of 0.3.18 asked that a headshot kill be worth more than a body kill, for example 100 for the kill plus 20 for the head. ADR-059 fixed the killer's personal Score at exactly 100 and ADR-073 made the headshot badge worth 0 points.

Decision: an enemy kill whose fatal `DamageApplied` from the killer to the victim in the same tick batch has region 1 (head), as decided by `LocalKillBadgeLogic.IsFatalHeadshot`, adds `LocalKillBadgeLogic.HeadshotBonusPoints` = 20 personal Score on top of the ADR-059 kill points. It applies to every participant, bots included. `OfflineGameSession` adds it through `ITeamMatch.AddScore` directly after `ProcessDeath` and before `EvaluateEndOfTick`, so a match-ending headshot keeps its bonus. The local HUD Headshot award carries Points = 20: the feed shows `+20 HEADSHOT`, and the ribbon/ammo popup show the kill total (120). Team kills, the 150-kill limit, assists, environmental deaths and the C0/Game-v1 contracts are unchanged; the constant lives in `Game/Session`, so no lock refreeze is needed. This supersedes "exactly 100" in ADR-059 and "(0 points)" for the headshot badge in ADR-073.

Consequences: personal Score and results ordering can differ from earlier builds for the same play; team outcome cannot.

Rollback: set the bonus to 0 or revert this change.

## ADR-098 — Accepted: per-weapon first-person recoil presentation (camera climb + per-shot kick)

Date 2026-11-17. **Context.** Simulation deflected shots by authoritative recoil, but neither the camera nor a scoped view showed it. The viewmodel spring piled up into drift at 600 RPM.

**Decision.**
- **Recoil is weapon data.** The generator copies `combat.recoilPitchDegrees` and `recoilYawHalfDegrees` into `WeaponVisualProfile`. Presentation has no slot or id switches.
- **Camera** (`FirstPersonCameraRecoil`):
  - The *climb* mirrors the authoritative pitch tick for tick, so the screen centre and the reticle stay where rounds go.
  - A cosmetic *punch* spring kicks every report: about 31 ms to peak, about 85% settled by 100 ms.
  - Reduced motion drops the punch.
  - Authoritative yaw is seeded and not mirrored.
  - These values touch only the camera rotation. Events are leased before the camera is posed.
- **Viewmodel** (`ProceduralViewModel`). Each local shot adds an impulse sized from the profile to a stiff exact `DampedSpring`, so automatic fire pulses once per round.

## ADR-099 — Accepted: per-weapon first-person hand and weapon choreography

Date 2026-11-17. **Context.** One generic reload arc served every weapon, switches took a fixed 0.34 s, and the knife and grenade had poor or cut motion. There was no movement on the viewmodel.

**Decision.** Timing comes from weapon data: the generator copies the equip, fire, reload and fuse ticks into `WeaponVisualProfile`, plus an optional `visual.adsSeconds`. Choreography is numeric `MotionCurve` key tables of equipment-relative waypoints in pure `Presentation/Model/View`, not clips.
- **Reload** (`FirstPersonReloadChoreography`):
  - **Rifle:** tilt, release, strip or drop the magazine, fetch a fresh one from the belt, insert, slap. An empty reload adds a bolt-catch press.
  - **Pistol:** cant, thumb drop, insert, palm seat. An empty reload adds a slide rack.
  - An `FP fresh magazine` child reuses the magazine mesh.
- **Shooting.** The cycle closes within min(90 ms, 0.8 × interval). On empty it stays locked back.
- **Switching** (`FirstPersonEquipChoreography`). A tuck of at most 0.10 s, then a per-weapon draw that fills the authoritative equip window.
- **Knife.** Swings fill the fire interval and alternate direction.
- **Grenade.** A pin pull, a cocked raise and a fuse tremble. The throw survives the authority's same-tick switch back.
- **Movement** (`FirstPersonLocomotionPose`):
  - sprint carry and bob;
  - jump lag and a landing dip;
  - crouch tuck and slide roll;
  - look inertia;
  - idle breathing;
  - eased eye height.

  Rotation layers fade out at ADS.

Contracts, timing, the hand rig and the packages are unchanged.

## ADR-100 — Accepted: third-person directional gait, airborne pose and bot hops/slides

Date 2026-11-17. **Context.** Strafing bots had floating legs because foot targets ran along the aim. There was no airborne pose, and bots rarely jumped or slid.

**Decision.** `soldier.motion.v7.locomotion` (ADR-095 posture plus the following):
- **Directional gait.** `MoveHeadingRadians` sets the stride along the travel heading while the torso and weapon keep the aim. Stance width turns toward the travel perpendicular. Side-step and backpedal use 1.0 / 1.6 m cycles.
- **Reversals.** A turn of more than 120° mirrors the gait phase. A turn of 60–120° re-aims a swing that is less than halfway done. Both stay within the two-ground-query budget.
- **Airborne.** A tuck pose with no ground samples. Feet lift while rising and reach down while falling.
- **Landing.** The pelvis dips up to 7 cm.
- **Slide.** Faces the direction of travel, with the spine twisted back to the aim.
- **Presentation.** `LocalMovementView` gains velocity. `ThirdPersonLocomotionBlend` derives heading hold, airborne hysteresis, landing and slide easing.
- **Bots:**
  - more and sooner slides (300-tick cooldown);
  - a knee-height traversal hop over low obstacles (`TraversalJumps`);
  - a 25% hop on safe strafe reversals (`CombatHops`).

`feature-content-lock.json` was refrozen. Contracts, motor and hit volumes are unchanged.

## ADR-101 — Accepted: selectable team sizes 5 / 8 / 10 / 15

Date 2026-11-17. **Decision.**
- **Allowlist.** Team sizes are {5, 8, 10, 15}, shown as a 2×2 grid in Setup. Unknown or legacy values (6) clamp to 5.
- **Capacity.**
  - `GameContractVersion.MaxParticipants` / `MaxActiveActors` = 30.
  - `CombatAiDirector.MaxBots` = 29.
  - `ruleVersion` stays 1.
- **AI budgets.** The global limits stay at ≤16 rays and ≤2 paths per tick, and every bot is sensed within `MaxBots` ticks. There is no per-size scaling.
- **Spawns.** 15 slots per team (`MapSpawnLayout.SlotsPerTeam`), so packages are republished.
- **Names.** At least 29 bot names.
- **Workloads.** `TDM-5v5/8v8/10v10/15v15-*` and `TDM-soak-15v15-*`. The 6v6 evidence is archival.
- **Locks.** `game-contract-lock.json` and `content-format-lock.json` are refrozen.

## ADR-102 — Accepted: named real-world arsenal, random spawn loadouts and muzzle flash fix

Date 2026-11-17. **Context.** Every gun was generic, and the muzzle flash never showed.

**Decision.**
- **Roster.** Seven named guns, one definition file each:

  | Gun | Fire mode | Damage | Magazine | Optic |
  |---|---|---|---|---|
  | AK-47 | Auto | 36 | 30 | Irons |
  | AK-102 | Auto | 28 | 30 | Irons |
  | M16A4 | 3-round burst | 32 | 30 | 2x |
  | Mk 14 EBR | Semi | 55 | 20 | 4x |
  | M-TAC 338 | Bolt | 120 | 5 | 8x |
  | G17 | Semi | 24 | 17 | Irons |
  | Golden Eagle .50 | Semi | 55 | 7 | Irons |

  Each gun has its own falloff. The generic rifle, carbine and pistol stay with `spawnWeight 0` for tests and fixtures.
- **Simulation.** Optional burst, falloff, `moveSpeedScale` and `spawnWeight` fields. Burst progress is derived from `ShotIndex`, so C0 `WeaponState` is unchanged. Falloff scales damage before the region multiplier.
- **Random loadout.** `WeaponLoadoutPolicy.CreateRandomLoadout(seed, actor, tick)` draws a weighted primary and sidearm, so replays draw the same guns. Bots read their issued guns. The human uses the Armory since ADR-107.
- **Geometry.** `geometry.weapon` 1.2.0, with archetypes `ak`, `ar`, `dmr`, `bolt`, `pistol-striker` and `pistol-eagle`, and parts for barrel, furniture, muzzle, optic and stock. Wood (slot 5) and gold (slot 6) are tints.
- **Handling.** `handlingStyle`, `adsFovDegrees` and muzzle flash scale and side jets.
- **Muzzle flash fix.** Flipbooks played backwards because of the row order. The presenter now flips rows on upload (`AnalyticFxPool.FlipTextureRows`) and places the flash on the visible muzzle.
- **Audio.** Bank v6 adds per-gun shots, `bolt_cycle`, `reload_ak` and `reload_bolt`.

`feature-content-lock.json` is refrozen.

## ADR-103 — Accepted: optical scope lens camera, Balanced/High quality uplift, flicker geometry fixes and damage feedback v2

Date 2026-11-17. **Context.** At 1080p High, maps flickered, scopes looked poor at range and damage gave weak feedback. This supersedes ADR-065 (no second optic camera) and parts of ADR-080 and ADR-087.

**Decision.**
- **Lens camera.** `AdsScopePipPresenter` renders a child lens camera at the lens FOV into a square target sized to the lens (capped at 512 / 768 / 1024 per tier), and samples it 1:1. Targets use D32 depth.
- **Anti-aliasing.** `ProductPostProcessing.Apply` owns AA: Low FXAA, Balanced MSAA 2x, High MSAA 4x.
- **Tier budgets** (`ShooterBuild.Profile*`):
  - shadows 40 / 80 / 150 m with 2 / 3 / 4 cascades, soft above Low;
  - anisotropic filtering 2 / 8 / 16;
  - a mipmapped decal atlas;
  - fog scaled per tier.

  Low is unchanged apart from FXAA.
- **Flicker.** `MapSolidsMesh.AddWallDetails` keeps an 8 mm minimum separation. Coplanar slabs are lifted, and decal quads are offset.
- **Damage feedback.**
  - `FirstPersonDamagePunch` flinches the view.
  - The edge flash scales with damage.
  - A second global volume adds a low-health grade with a heartbeat pulse below 40 HP, and a hit grade.
  - `LowHealthAudioFx` adds a heartbeat, a thud and a muffle below 25 HP.

Reduced motion and reduced flash gate all of it.

## ADR-104 — Accepted: circular heading-up minimap with ring compass

Date 2026-11-17. **Context.** The minimap did not show the player or teammates: rotated glyphs inside a `GUI.BeginGroup` were clipped away. The owner asked for a round, rotating minimap ringed by the compass. This supersedes ADR-058's north-up clause and removes the top compass strip. The gunfire-reveal rules are unchanged.

**Decision.** The minimap is drawn in absolute HUD space through a `_ClipCircle` SDF mask (`UiSdf.BeginCircleClip`). It is a heading-up disc with a 75 px radius covering 50 m, showing:
- the range ring and view cone;
- structures;
- ally arrows, with rim pips when out of range;
- gunfire blips;
- the self arrow.

A 16 px compass bezel rings the disc, with letters placed by `CompassRingAngle`, the objective marker and a heading readout. The pure math lives in `CombatHudVisual`.

## ADR-105 — Accepted: dropped primary weapons and G pickup

Date 2026-11-18. **Decision.** When a soldier dies, their primary drops for 15 s, and the human can take it with G.

**Authority.**
- `Simulation/Combat/DroppedWeaponField` is a bounded list (32 entries) of dropped primaries.
- Expiry counts **active match ticks** (`LifetimeActiveTicks` = 900), so pause and the countdown do not run the clock.
- `OfflineGameSession.Step` captures slot 0 and the dying actor's feet inside the death batch.
- Out-of-world deaths drop nothing.

**Pickup.** `TryFindPickup` finds the nearest drop within 1.75 m horizontally and 1.5 m vertically.
- **A different gun** is a swap through `ReplacePrimary`. The old primary drops in its place.
- **The same gun** tops up the reserve to capacity (`SetPrimaryReserve`), and is offered only if it adds rounds.
- The pickup resolves after the death batch.

**Input.** `LocalPlayerCommand.PickupPressed` travels beside the frozen C0 command. An additive Game-v1 binding `Pickup` (G) uses the ADR-056 legacy rule, and the lock is refrozen.

**Presentation.** `SyncDroppedWeapons` shows each drop, blinking for its last 3 s. `DrawPickupPrompt` shows the prompt using the same query as the authority. Bots do not pick up.

## ADR-106 — Accepted: kernel-built weapons, gloves, soldiers and structured map surfaces

Date 2026-11-18. **Context.** At 1080p High, textures looked over-sharpened, hands and bots looked like puppets, and weapons looked like boxes. The cause was content, not settings. The owner allowed rule bends and chose gloved hands and covered faces.

**Decision.**
- **Kernel.** `Generation/Core/Geometry/ShapeKit.cs` provides `RoundedOutline` + `Extrude`/`Slab`, `Lathe`, superellipse `Loft`, and `Spline` + `Tube`. Every part is validated as a closed outward solid.
- **Weapons.** `geometry.weapon` 1.3.0 (`ProfileArsenalGeometry`) rebuilds the seven named guns from profiles, turned parts, lofts and grip lofts. Sockets, collision and slots reuse 1.2.0. LOD ceilings rise.
- **Gloves.** One swept tube per finger with smoothstep knuckle blending (`ChainWeights`). Rig `fp.hand.v2` is unchanged.
- **Soldiers.** `soldier.loft` 1.1.0 is the full covered-face kit (≈14.7k triangles). `SelectBodyLod` switches at 15 / 40 m.
- **Map surfaces.** `material.noise` 1.1.0: metre-sized features over a 4 m tile, joints, tie holes, cracks and Toksvig mask mips. 256 px on Low, 512 px above.
- **Shader.** Detail at 0.55/m, and bumps lower by about a quarter.
- **Polish.** HDR grading, decals out to 200 m, a 256 px probe and pooled flash lights on Balanced/High.

The owner authorized these rule bends: a feature-lock refreeze, ADR-088's 128/256 limit, and higher LOD ceilings.

## ADR-107 — Accepted: Armory loadouts and reusable rail-mounted sights

Date 2026-11-18. **Decision.** This replaces ADR-102's random loadout for the human only.

- **Bare-rail primaries.** `geometry.weapon` 1.4.0 (`optic: "mount"`) gives long guns without an optic. They keep their integral irons, and the body's `sight-eye` is the iron line. Pistols stay on 1.3.0.
- **Sights** (`WeaponSights.cs`, `BuildSight`). `irons`, `collimator`, `scope2`, `scope4` and `scope8` are built per archetype rail, inside a 0.27 m envelope. `EyeFor(kind, sight)` gives the line of sight. They ship as `sight-<sight>-<kind>` meshes in the weapon package.
- **Definitions.** `visual.sights {default, allowed}`. The generator validates it and writes `SightCatalog.g.cs` and `WeaponSightChoices.g.cs`.
- **Authority.** Sights never change combat. Each actor carries a primary sight. Pickups keep the dropped gun's sight. Bots roll `WeaponLoadoutPolicy.RandomSight` on its own stream.
- **Human loadout.** `PlayerLoadout` is pinned with `HarnessActorLifecycle.PinLoadout` and `OfflineGameSession.UseArmoryLoadout`. Fields fall back to the M16 with prism and the G17.
- **Armory file.** `shooter-armory.json` (`shooter.armory.v1`), stored separately from the frozen settings, with fixtures in `docs/armory-fixtures/`.
- **Shell.** `ShellScreen.Armory` ([game shell](features/game-shell.md#armory-adr-107)).
- **Presentation.** `OpticMode.Collimator` and sight meshes parented to the first-person, held and dropped guns. ADS aligns on the mounted sight.

The feature-content lock is refrozen.

## ADR-108 — Accepted: career ranks, unlocks, buffs and local service record

Date 2026-11-18. **Decision.** A local career. This supersedes the "no progression" lines in the vision, the brandbook, the TDM page and ADR-059/073/085.
- **Career points** per finished match: personal score, +500 for finishing, +1000 for a win (+500 for a draw). Aborted matches earn nothing.
- **Ladder** (`Game/Settings/CareerLadder`). Rank *n* needs `1000·(n²−1)` CP. Each rank above Private unlocks one reward: a gun, a sight, or a small human-only buff for all firearms. Every gun's factory optic unlocks before the gun. The ladder was originally 20 ranks; ADR-119 extended it to 30 ([career](features/career.md)).
- **Locks.** `ArmorySelection` takes a lock rule, and locked saved choices fall back.
- **Buffs.** `Simulation/Combat/WeaponModifiers` uses integer per-mille scales. They never change damage, fire rate or movement. They ride on `PlayerLoadout.Modifiers` and are applied where `WeaponSimulator.Step` reads a definition. `Identity` is bit-identical for bots and replays. Presentation mirrors timing.
- **Service record.** `shooter-career.json` (`shooter.career.v1`) with the same store rules plus "an unreadable file is never overwritten". Fixtures are in `docs/career-fixtures/`. `OfflineGameSession.LocalTally` supplies assists, headshots and streaks. `CareerRecorder` applies each match once.
- **Insignia.** Procedural `rank-NN` glyphs tinted by band.
- **Bots.** `BotRanks.Resolve` gives a cosmetic seeded rank within ±3 of the player's.
- **Shell.** The Career page, the Armory header, the menu badge, insignia before every name, and the debrief CP strip.

No C0, Game-v1 or content change.

## ADR-109 — Accepted: site-planned maps (Old Town, Harbour, rebuilt Oil Depot)

Date 2026-11-18. **Context.** The ADR-074 planners dropped boxes into empty rectangles. The validator rewarded scatter, and spawn safety ignored the exits.

**Decision.**
- **Site-plan layer** (`Generation/Core/Environment/Site/`). `SiteBuilder` describes a real place:
  - a boundary;
  - buildings with doors, windows, partitions, upper floors and stairs;
  - named zones;
  - props that must name a host;
  - a few landmarks.

  It compiles to `ArenaBoxBuilder` boxes, with a `SiteLayout` on `CompoundPlan.Site`. There is no API for an unowned box.
- **`SiteRules`.** They run alongside `ArenaRules` and check:
  - every box has a role;
  - built coverage is 25–60%;
  - no open void;
  - spawn-exit exposure;
  - first contact at ≥18 m;
  - sightlines ≤40 m outside the plaza/quay;
  - upper floors are reachable.

  Path bounds widen to 26–52 / 60–110 m.
- **Maps.** Ids, seeds, recipes and format are unchanged:

  | Map id | Becomes | Planner | Symmetry |
  |---|---|---|---|
  | `training-compound` | Old Town | `environment.town.site` | Rotate180 |
  | `depot-yard` | Harbour | `environment.harbour.site` | MirrorZ |
  | `oil-depot` | Oil Depot (rebuilt) | `environment.oil.site` | MirrorZ |

  Layouts are in [maps](features/tdm-map-layouts.md).
- **Dressing.** `SiteDressing` and `OilDepotDressing` are mesh-only.
- **Bots.** `RouteCorners` is a circuit through every lane.
- **Review aid.** `SiteMapSvg` renders the plans.
- **Retired:** the ADR-074 arena planners.

Gameplay package identities change and native nav is republished.

## ADR-110 — Accepted: body armor (100 points, torso and limbs)

Date 2026-11-18. **Decision.** Every actor has 100 armor (`DamageMath.MaxArmor`). It is set on spawn, restored by `ResetActor` and kept by `RelocateActor`.

**Rules:**
- **Coverage.** Armor covers regions 2–6: torso, arms and legs (`ArmorCovers`). Headshots go straight to health, so the ADR-063 one-shot is unchanged.
- **Split.** After rounding, armor takes `floor(d/2)` of a covered hit, capped by what remains, and health takes the rest (`SplitArmor`). Grenade blasts count as region 2.
- **Events.** `DamagePayload` still means health damage. Health always takes at least 1, so the C0 `amount > 0` rule holds.
- **Read path.** Armor is authority-only, read through `TryGetArmor`. There is no snapshot field.
- **HUD.** An AR number and bar beside HP. AI reads health only.

**Consequences.** Body time-to-kill rises: about 6 rifle torso hits instead of 4. No lock changes.

## ADR-111 — Accepted: knife and grenade overhaul (one-handed hold, cut and throw, half-map grenade range, sound, explosion, models)

Date 2026-11-18. **Context.** The knife and grenade sounded and looked cheap, the knife was held two-handed, and the grenade reached only about 18 m.

**Decision.**
- **Ballistics.**
  - Throw speed rises from 18 to 28 m/s, and gravity from −20 to −24.
  - `GrenadeSimulator.Loft` adds +8° to the launch, giving about 34 m at a 45° launch. The 120-tick fuse is kept.
  - Bots solve a low launch pitch and throw out to 32 m.
  - The C0 fixture `gameplay-defaults.json` (`throwMmPerSecond` 28000) is refrozen, with owner approval.
- **First person.**
  - Knife and grenade are one-handed (`SupportHandVisible` is for guns only), and never pulled to the sights.
  - The knife has a large diagonal cut and a stab with hit-stop, with a `KnifeBladeTrail`.
  - `GrenadeArcPresenter` previews the arc and the landing point.
  - `CosmeticGrenadeFlight` mirrors authority bounce and friction.
  - Third-person cut and throw overlays are added.
- **Explosion.** Presenter-only layers: flash, fireball, sparks, embers, shockwave, dust ring, a smoke column, a light and shake. Reduced flash and reduced motion gate them.
- **Audio.** Bank v7 re-mixes the knife and the explosion. Addendum (v8): peaks are normalized on the true float peak, so no clip reaches full scale.
- **Models.** `geometry.loadout-prop` 1.1.0 on `ShapeKit` (`ClosedTube`), with finish slots 7–10.

## ADR-112 — Accepted: crosshair-true hits, rig-aligned hit volumes, and bots that use map cover, flank and move smoothly

Date 2026-11-18. **Context.** Centred headshots sometimes did nothing, and bots stacked and moved jerkily.

**Decision: hits.**
- **Eye-ray resolution.** `HitscanResolver` resolves along the eye ray against static geometry and hostile capsules, nearest first. Previously the shot flew from the muzzle offset and missed by about 0.22 m. The eye→muzzle wall check stays, and the muzzle is only the tracer origin.
- **Teammates.** Same-team capsules are skipped. This supersedes "friendly bodies block bullets".
- **Hit volumes.** `GameplayPoseEvaluator` v2 follows the drawn ADR-095 posture (head radius 0.13 m), checked by `HitVolumeRigAlignmentTests` to within 5 cm.
- **Presentation.** Drawn bodies advance by velocity and never drift more than 0.25 m from authority. The hip reticle shows the real cone. F8 shows a dev hitbox overlay.
- **Bot aim.** The muzzle-parallax correction is removed. Bots aim at the chest, and recovery takes 66 ticks.

**Decision: bots** (same budgets):
- **Visibility hold.** A target seen within 12 ticks is held through starved ticks.
- **Smoother motion.** Aim error glides, direction changes ease, routes bend into corners, and the leash is ±3 m.
- **Map cover.** Authored package cover reaches the bots through `World.Runtime.IMapCoverSource`. Scoring uses no rays.
- **Fights move.** Bots go to cover after 2–4 s in the open and duck-peek behind low cover.
- **Flanking.** Bots over the crowd limit flank.
- **Destinations** avoid the own spawn and lean toward the enemy side.

No lock changes.

## ADR-113 — Accepted: career progress line, layered rank emblems and reward art

Date 2026-11-18. **Decision.** Presentation only, drawn with UiSdf and no imported art.
- **Rank emblems** (`CareerArt.RankEmblem`). An enamel plate (shield, hexagon, or a general's burst in a laurel wreath), a metal rim, and the embossed insignia in the band metal. Below 34 px only the insignia is drawn.
- **CP bars** (`CareerArt.ProgressBar`). Recessed bars with segment ticks and a lit gain.
- **Rewards.** `Game/Settings/CareerRewardCatalog` gives every rank an icon, title and detail. New plate, sight, perk, dog-tag, crown, lock and check glyphs. `CareerArt.RewardCard` uses kind colours.
- **Career page.** A hero band, a horizontal progress line with one node and card per rank, perk chips and service-record tiles.

The icon-atlas golden changes.

## ADR-114 — Accepted: corner-bob motor fix, nav bake that respects walls, and a tabbed Career page

Date 2026-11-18. **Decision.**
- **Corner bobbing (motor).** A PhysX `CapsuleCast` that starts in contact reports distance 0 with normal −dir. At box corners this lifted actors repeatedly. `KinematicMotor` now:
  - routes every sweep through `Sweep()`, which re-sweeps an inset capsule on a start contact;
  - lets `TryStep` require a measured step top;
  - settles `ProbeGround` from the true distance;
  - never has `SlideMove` lift a ground-following actor.

  `SlopeWorld.PhysxStartContact` and a real-PhysX PlayMode test cover it.
- **Bot navigation.**
  - The bake (`UnityNavMeshBakeEditorBridge`) gives each solid a Not-Walkable volume from one agent height below it up to 0.1 m under its top, padded by the clearance margin.
  - The pure `NavCollisionAudit` rejects nav inside or too close to blocking solids. It runs on every native bake and logs `SHOOTER_NAV_COLLISION_AUDIT`.
  - `UnityNavMeshBakeInstaller` snaps heights to 5 cm, so the whole bake installs. Previously about 1% did.
  - The fallback snaps ≤1.5 m and thins corners only when `NavMesh.Raycast` is clear.
  - The bot corner bend requires clear probes.
- **Career page.** PROGRESS and STATISTICS tabs (`TacticalUi.TabStrip`, Q/E). The pure `CareerLayout` / `CareerLineLayout` remove overlaps at 720p–1080p and 100–150%. `TacticalUi.LabelFit` keeps labels on one line. Opening with `-shooterUiGallery career` is for captures.

Native packages are republished. About half of bot goal points still miss the NavMesh and use the wall-safe fallback.

## ADR-115 — Accepted: open reflex collimator with a clear glass pane

Date 2026-11-18. **Context.** The collimator showed an opaque black disc behind the dot.

**Decision.** `geometry.weapon-sight` 1.1.0 (`ProfileArsenalGeometry.Collimator`) builds an open reflex sight:
- a 28 mm box base on a rail clamp, with an emitter, buttons and a battery cap;
- a rounded-rectangle frame leaning back 8°;
- one 1 mm glass pane.

The eye line stays 32 mm above the rail. Slot 11 is a clear `Shooter/SightGlass` material: transparent, about 7% opacity, a Fresnel rim and sheen, and no textures. `SightGeometryTests.Collimator_eye_line_passes_only_through_clear_glass` checks the eye line. The weapon package and the feature-lock source hashes change.

## ADR-116 — Accepted: realistic map colour, texture and shadows (material.noise 1.2.0)

Date 2026-11-18. **Context.** Maps read as almost grey. Four causes stacked:
- dark, neutral albedo;
- tints that only darkened;
- desaturating grades;
- early grey fog, a cool Harbour sun and hard Low shadows.

**Decision.**
- **`material.noise` 1.2.0** (`NoiseMaterial.cs`). It reuses the 1.1.0 relief and adds colour fields:
  - warm concrete with pour jitter and damp;
  - plaster with ochre wash and brick spalls;
  - steel chipped to red-oxide primer with rust;
  - galvanized corrugated sheet;
  - asphalt with aggregate;
  - mixed gravel.

  Fixture `material-noise-1.2.0.json`.
- **Tints** (`ProductSurfaceResponse`) sit near 1.
- **Accents** (`ArchitecturalAccents`) divide the target paint colour by the plane's mean albedo.
- **Shader.** Warm/cool hue drift, rain streaks, a warmer dirt tint and lighter fog.
- **Light.** Warm suns (1.25–1.35), and fog that starts at about 40 m.
- **Grade.** +10 saturation on every tier.
- **Shadows.** This amends ADR-103's "Low unchanged". Low gets soft 50 m / 2048 px shadows. SSAO is 1.4 / 1.6.

If Low misses its GPU budget, drop the Low atlas back to 1024 first.

## ADR-117 — Accepted: single-point collimator dot and 1.2x collimator zoom

Date 2026-11-19. Context: owner report. The collimator should show one small red point in the middle without the red area around it, and should magnify 1.2x rather than 1x. The ADR-107 dot was three HUD circles: a 3.4× radius bloom disc at 22% alpha (the red area), the core dot and a pale centre. The ADR-107 field of view was 56/80 of the hip FOV, which is about 1.43x, while the Armory text said "1x".

Decision:
- `TacticalUi.CollimatorDot` draws one solid red circle. The bloom disc, the pale centre and the reduced-flash variant are removed. The square fallback stays for when the SDF shader is unavailable.
- `AdsOpticVisual.CollimatorDotRadiusPixels` = max(1.5, 0.0030 × screen height), about 3 px at 1080p (was 0.0042, about 4.5 px).
- The collimator magnifies 1.2x: its ADS field of view is 80/1.2 ≈ 66.7° at the 80° reference, scaled with the hip FOV as before (`AdsOpticVisual.CollimatorAdsFovDegrees`). The sight row's magnification is 1.2 and its text reads "Red dot, 1.2x".
- This supersedes ADR-107's "56/80" and ADR-115's "dot unchanged". Irons, the prism and the scopes are unchanged.

Consequences: Presentation only. No lock, contract, fixture or content change. `ArmorySelectionTests` pins the 1.2x field of view and the dot size.

Rollback: revert the commit.

Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-117-collimator-dot-and-zoom--2026-11-19). The in-game look is Pending owner playtest.

## ADR-118 — Accepted: M4A1, Mk 16, M24 SWS and M870: pellets, shell reloads and geometry.weapon 1.5.0

Date 2026-11-19. **Decision.** Four primaries are added: M4A1, Mk 16 (SCAR-L, under its US designation), M24 SWS and M870.

**Pellets and shell reloads.** `WeaponDefinition` gains `PelletCount`, `PelletSpreadRadians` and `ReloadPerRound`.
- A multi-pellet shot is one `ShotAccepted` and one recoil impulse. Each pellet has its own channels (16 + 2p, 17 + 2p), impact and falloff. Pellet 0 decides whether the muzzle is blocked.
- Single-projectile guns are bit-identical.
- A tube-fed gun loads one round per phase, and a press with a round loaded fires at once.
- C0 `WeaponState` is unchanged, and `WeaponModifiers.Apply` copies the new fields.

**Geometry.** `geometry.weapon` 1.5.0 builds every 1.4.0 recipe byte-identically and adds:
- `scar`;
- `pump` (forend cycle part, shell magazine part, ghost ring);
- the `collapsible` stock.

`Tools/verify_feature_registry.py --refreeze ADR-NNN` is the reviewed refreeze path.

**Content:**

| Gun | Fire | Damage | Magazine |
|---|---|---|---|
| M4A1 | Auto, 720 rpm | 29 | 30 |
| Mk 16 | Auto, 600 rpm | 31 | 30 |
| M24 | Bolt | 100 | 5 |
| M870 | Pump | 8 × 25 in a 2.6° cone, falloff 8–30 m | 7 |

Spawn weights are 3 / 2 / 1 / 2, which changes seeded bot loadouts.

**Presentation and bots.**
- A `Pump` handling style.
- New sounds (bank v9).
- Bots treat shotguns as close range.

## ADR-119 — Accepted: 30-rank career ladder and four new perks

Date 2026-11-19. **Decision.** The ladder grows to 30 ranks on the same scale (`1000·(n²−1)`, rank 30 = 899,000 CP):

| Band | Ranks |
|---|---|
| Enlisted | PVT to SMA (1–13) |
| Warrant | WO1 to CW5 (14–18) |
| Officer | 2LT to COL (19–24) |
| General | BG to General of the Armies (25–30) |

Rewards add the ADR-118 guns, and every factory optic still precedes its gun ([career](features/career.md)).

**New perks.** This amends ADR-108's "fire rate and movement never change".
- Hip Shooter: hip spread −8% / −15%.
- Choke: pellet cone −15%.
- Slick Action: manual-action cycle −8% / −15%.
- Light Load: +3% move speed with a gun out.

They are per-mille fields of `WeaponModifiers`. Identity is unchanged for bots and replays.

**Rank count.** `CareerLadder.RankCount` is the single source. `CareerRankCountAgreementTests` pins the mirrors:
- `IconLibrary.CareerRankCount`;
- `BotRanks.MaxRank`;
- `ScoreboardRow.MaxRankIndex`;
- the reward art.

**Art.** New insignia and perk glyphs; the icon golden is `b5f08aab…`.

Saves keep CP only, so some unlocks re-lock. The owner accepted this, and there is no migration.

## Decision change template

ID/title; date; owner; status; requirement affected; measured problem; alternatives; chosen behavior; contract/schema impact; migration; affected work packages; validation and rollback; supersedes ID. Integrator approves compatibility changes; an agent cannot relax art or performance requirements by silently updating a baseline.

## ADR-120 — Accepted: parked networking behind a define and build-once pure lanes

Date 2026-11-19 (T195 phase 2). **Context.** Parked Networking (ADR-076) was still compiled into every client player, referenced by every pure test project and rebuilt by every pure lane, so motor and session refactors had to keep it compiling. Each pure wrapper also restored and built the shared project graph on its own.

**Decision.**
- `Shooter.Networking.asmdef` declares `defineConstraints: [SHOOTER_NETWORKING]`. No build defines it, so Unity neither compiles nor ships it. Resuming multiplayer means defining the symbol in an ADR.
- Its 21 tests live in `Tools/Networking.Tests` and run only in `Tools/Test-Networking.ps1`. No other test project may reference `Shooter.Networking`; `Tools/verify_asmdef_graph.py` enforces both rules.
- `Tools/Shooter.Pure.slnx` holds every pure project except the parked pair. `Tools/Test-All.ps1` restores it once in locked mode (with the NuGet advisory check), builds it once, and runs Test-Contracts, Test-Generation, Test-Simulation and Test-Game with `-NoBuild` in parallel. Each suite still checks its own locks and writes its own evidence.
- `ShooterBuild.CompileNativeGameContentAndBuildClient` bakes native navigation and builds the client in one editor session (`Compile-GameContent -Native -AndBuildClient`); `Tools/Deliver.ps1` chains content, build, smoke, package and the optional installer.

**Consequences.** ADR-076's "no new Networking code" still holds: the code is unchanged and only moved out of the default lanes. A change that breaks Networking now fails only `Test-Networking.ps1`, which remains the owner's call to run while networking is parked.

## ADR-121 — Accepted: feature lock hashes C# code tokens and every lock has a refreeze command

Date 2026-11-19 (T195 phase 3). **Context.** `feature-content-lock.json` hashed the raw bytes of every generator source, so a comment or formatting edit in weapon, soldier, motion or material code needed an ADR and a refreeze. Three of the four locks had no refreeze command, so they were edited by hand. Fingerprinting generated outputs instead was considered and rejected: soldier motion and several material and geometry paths run in the player, not in packages, so an output fingerprint would silently stop protecting them.

**Decision.**
- The feature lock records `sourceHashPolicy: cs-tokens-v1`. C# generator sources are hashed by code tokens: comments dropped, whitespace runs collapsed, spaces next to `( ) { } [ ] , ;` removed, string/char literals byte-exact. Recipes, schemas, fixtures and baseline docs stay raw-byte hashed.
- The switch was made with `verify_feature_registry.py --migrate-policy ADR-121`, which refuses unless the tree still matched the raw-byte lock exactly.
- `verify_contract_lock.py`, `verify_game_contract_lock.py` and `verify_content_format.py` gain `--refreeze ADR-NNN`. It records the ADR in `refreezeDecisions`, updates `reviewDate`, and rewrites the source, fixture and toolchain hashes from the tree.

**Consequences.** Any change to generator code, numbers or strings still fails until a reviewed refreeze names its ADR. Comment and layout edits no longer need one. No lock is edited by hand any more.

## ADR-122 — Accepted: mode rules as data and team-indexed kills (Game-v1 additive)

Date 2026-11-19 (T195 phase 3). **Context.** Game-v1 baked Team Deathmatch into the contract: limits were constants, snapshots and results had exactly `Team1Kills`/`Team2Kills`, and the session hardwired `TeamDeathmatchMatch` even though the `ITeamMatch` port existed. A second mode would have touched the contract, the session and four Presentation sites.

**Decision.** An additive amendment, with details in [game session contracts](game-session-contracts.md#adr-122--mode-rules-as-data-and-team-indexed-kills):
- `ModeRules` registry. Requests read limits and team count from their mode.
- `TeamKills` on snapshots and results; the two-team members become views.
- `GameContractVersion.MaxTeams = 2`.
- `Simulation.Match.IMatchRules` (the `ITeamMatch` port plus identity, start and abort). The session builds the match from the request's mode through a factory.
- Presentation reads the active mode's limits and name instead of `150`, `GameContractVersion.ScoreLimit` and the `team-deathmatch` literal.

A full version bump to `Game-v2` was rejected. Every change is additive, and the identity string is persisted in settings and installs (ADR-041 in-place upgrades).

**Consequences.**
- `game-contract-lock.json` was refrozen with `verify_game_contract_lock.py --refreeze ADR-122`. Game fixtures are unchanged, since none carries a snapshot or results.
- Team Deathmatch behaviour and limits are identical.
- More than two teams still needs participant/spawn team ids and a team-indexed outcome before `MaxTeams` rises.

## ADR-123 — Accepted: unified front-end visual system

Date 2026-11-19 (T196, owner-assigned). **Context.** Each screen had grown its own look. Only part of the palette was tokenised: about 190 colour literals sat in `TacticalUi`, `CareerArt`, the HUD and the shell pages, and Career art kept a second palette. Type sizes were raw numbers. Most pages used inline magic-number layouts. The main menu backdrop was a diorama of flat tinted boxes. The app icon used olive, sand and red, unrelated to the UI. The installer showed the default Inno Setup art. Subtitles used the engine font in white.

**Decision.** The owner chose to evolve the existing charcoal, amber and Barlow look into one strict system:
- **Tokens.** `Presentation/Model/Style/UiTokens.cs` (pure) holds every colour role, the type scale (`UiType`), spacing and frame anatomy (`UiSpace`, `FrameKind`). `Presentation/Session/UiInk.cs` is the only bridge to Unity colours. `UiTokensTests` fails on any new `new Color(<number>` in the UI files. It also checks WCAG 4.5:1 text contrast on every surface, HUD text over a bright scene, and ally/enemy luminance separation. Enemy coral moved from `#E47B70` to `#E68074` to reach 4.5:1 on raised plates.
- **Frame language.** `TacticalUi.Frame` gives four weights: Plate, Card, Hero and Modal. All are hard-edged (2 px radius) with a tone gradient, 1 px top highlight, hairline rim and soft shadow. Hero and Modal frames carry amber corner brackets. Every page shares `Header` (eyebrow tick, title, rule, emblem) and `KeyHints` (keycap footer). The flat fallback draws the same geometry.
- **Layouts.** Main, Settings and Armory are placed by pure `MainMenuLayout`, `SettingsLayout` and `ArmoryLayout` (`Presentation/Model/Menus/ShellLayouts.cs`). They are tested for overlap at 720p–1080p and 100–150% UI scale, like `CareerLayout`.
- **Menu vista.** `ProductMenuScene` drops the box diorama. The showcase squad stands on a rooftop overlook, and the focused map's packaged solids lie below it under that map's sky gradient, linear fog and trilight ambient, graded by the tier post-processing. These are the same root and mesh the operation card was rendered from. The pure `MenuVistaShot` holds one reviewed shot per registered map. The vista follows the hovered or focused card, else the selected operation, and cross-fades over 0.4 s (snaps under reduced motion). Low renders it at 15 Hz, other tiers at 30 Hz. Loading and Results show its last frame, so the stage never renders during a match.
- **Brand emblem.** `Generation/Core/Icons/BrandEmblem.cs` is one numeric recipe: a reticle ring, four ticks and a chevron. It is used by:
  - `AppIcon`, now a charcoal tile with an amber emblem, rendered natively at 16–256 px with thicker strokes at small sizes;
  - `TacticalUi.Emblem` and `BrandMark`;
  - `InstallerArt`, which writes the multi-size setup `.ico` and the 164×314 and 55×55 wizard BMPs that `Tools/InstallerArt` produces for `Build-Installer.ps1`.
- **Copy and type.** Settings, binding and match-banner strings moved into `ShellUiCopy`. Subtitles draw on a HUD plate in the brand face.

**Consequences.**
- This is presentation only: no C0, Game-v1, content-format or gameplay change. Fonts stay the ADR-066 exception, and there is still no imported art.
- `AppIcon`, `BrandEmblem` and `InstallerArt` are outside the feature lock's source registry, so no lock refreeze was needed. The icon atlas and its golden are unchanged. `AppIconTests` and `InstallerArtTests` pin their behaviour.
- The ADR-041 AppId and install behaviour are unchanged. The setup exe now carries the brand icon and wizard art.
- VD7, REL03 and UI02 owner review stays Pending. AI review of captures does not count.

## ADR-124 — Accepted: licensed authored art track (characters first)

Date 2026-11-27 (T232, owner decision). **Context.** ADR-002 allowed only generated visuals. After many iterations the procedural soldier (`soldier.loft`, `soldier.semantic23.v1`, `SoldierMotion`) still reads as a puppet in third person. The owner chose to step out of the procedural-only rule, starting with player and bot bodies, and to use authored animation clips as well as authored meshes.

**Decision.**
- **Allowed sources.** Models, textures and animation clips under a redistributable license only: CC0-1.0, CC-BY-4.0 or CC-BY-3.0. The repository is public, so paid store assets, Mixamo downloads and any non-redistributable file stay out.
- **Location and pins.** Authored art lives only under `UnityProject/Assets/Shooter/Art/`. Every file is hash-pinned in `Tools/art-sources.json` with its pack, and each pack records author, source URL and license; CC-BY packs also record their attribution line. `Tools/Test-SourceProvenance.ps1` rejects unlisted, drifted, unlicensed or misplaced files, and the player build rejects any art outside that manifest.
- **Import settings are code.** An editor `AssetPostprocessor` owns the model, clip and texture import settings, so the committed `.meta` files are reproducible.
- **First application: soldiers.** The owner reviewed renders and chose the CC0 Quaternius Ultimate Modular Men Swat body, with heads borrowed from the same pack. Clips come from that pack's animation set (four-way run) and the CC0 Universal Animation Library (crouch, jump, death), retargeted through Unity Humanoid. Team colour, helmets, backpacks and other kit stay generated by our own kernels and ride the authored bones. Several variants per team are picked deterministically per actor. A generated clothing layer for bare base bodies exists but is unused, since the Universal Base Characters free tier read as body paint.
- **Presentation only.** Hit volumes stay the analytic capsules of `GameplayPoseEvaluator`; Simulation, C0 and Game-v1 do not change. The procedural soldier stays in the map packages for the gallery and diagnostics. The product uses the authored body and fails loudly if its catalog is missing: there is still no silent fallback in either direction.
- **Credits.** CC-BY attributions ship in the release credits; CC0 packs are credited by courtesy.

**Consequences.**
- AGENTS.md, vision R02/R10 and the art pages now describe generated art plus this named track. Fonts and the audio bank stay their own exceptions (ADR-066, ADR-062/096).
- `build-lock.json` `provenanceAllowlistVersion` moves to 2. The `com.unity.modules.animation` engine module joins the manifest (modules are exempt from the package lock).
- An authored-body hit-volume alignment test replaces the generated-rig one as the visual guard for the head and torso capsules. P05/REL03 soldier sign-off reopens for owner review; AI review of captures does not count.

## ADR-125 — Accepted: bolt-action snipers kill on any hit

Date 2026-11-27. **Context.** Owner request: the bolt-action sniper rifles should kill with one shot to any part of the body at any distance. Under ADR-063 and ADR-110 the M24 did 50 health on an armored torso and 25 on a limb.

**Decision.**
- Weapon definition files gain an optional combat flag `lethalOnHit` (default `false`). `WeaponDefinition.LethalOnHit` carries it, and `WeaponModifiers.Apply` copies it, so perks never drop it.
- A hit from a flagged gun takes the target's remaining health, whatever the region (head, torso or limb), range or armor. Armor is neither consulted nor spent. It is still one `DamageApplied` (amount = remaining health, remaining 0) followed by `Death`.
- The generator accepts the flag only on single-projectile guns (no pellets, no knife or grenade). Unflagged rows in `WeaponCatalog.g.cs` stay byte-identical.
- Flagged: M24 SWS and M-TAC 338. Neither has falloff, and the 300 m hitscan reach (ADR-112) covers every map, so "any distance" needs no range change.

**Consequences.** Simulation and content only. C0, Game-v1, fixtures and locks are unchanged. Base damage, spread, recoil and cadence are unchanged, so the guns still need the shot to land: hip fire stays wide and ADS stays precise. Bot snipers kill faster in random-loadout matches.

Rollback: remove the two flags from `Content/Weapons` and regenerate.

Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-125-bolt-action-snipers-kill-on-any-hit--2026-11-27). The in-game feel is Pending owner playtest.

## ADR-126 — Accepted: licensed fire and smoke flipbooks and burning wrecks

Date 2026-11-27 (T233, owner decision). **Context.** After the authored soldiers (ADR-124) the generated `fx.flipbook` fire and smoke (ADR-092) read as soft blobs next to them. The owner chose realistic, Houdini-rendered flipbooks for grenade explosions, muzzle fire and gun smoke, bullet impacts, and burning fires on the maps.

**Decision.**
- **Second application of the ADR-124 track.** Effect flipbook sheets are licensed textures under the same rules: redistributable license only, files only under `UnityProject/Assets/Shooter/Art/`, every file hash-pinned in `Tools/art-sources.json`. A flipbook sheet is a sprite atlas; inside this track that is allowed, outside it the AGENTS.md ban on sprites stands.
- **Source.** Unity Labs "Free VFX image sequences and flipbooks" (2016), stated CC0 on the post (no license file in the zips). Six sheets: Explosion01 and Explosion02 (5×5), FireBall01 and WispySmoke01 (8×8), Flame02 and DiscSmoke01 (16×4). The TGA flipbooks are re-saved as lossless PNG with identical pixels, under `Art/Fx/unity-labs-vfx/Resources/FxArt/`.
- **Import settings are code.** `FxArtPostprocessor` imports them as sRGB with their own alpha, mip-mapped, clamped and capped at 1024 (the 2048-wide sheets cost the same as the 1024 ones), compressed HQ.
- **Catalog, no fallback.** `Art/Fx/Resources/FxArt/fx-art.json` maps each `FxArtRole` to a sheet (grid, blend, frame rate, brightness, scene light, fire glow). `FxArtCatalog` throws if a role, the catalog or a sheet is missing; there is no silent return to the generated sheets.
- **What changes look.** `FxArtRoles.For` picks the sheet per pool kind:

| Effect | Sheet |
|---|---|
| Grenade fireball (two per blast on Balanced/High) | Explosion01 / Explosion02, played once, fire burning out into dark smoke |
| Grenade fire puffs, new `MuzzleFire` ball under the muzzle star | FireBall01, additive |
| Gun smoke, blast smoke column, blast dust ring, impact and footstep dust | WispySmoke01, tinted per surface (concrete grey, dirt brown, footsteps tan) |
| Burning wrecks | Flame02 on the roof plus a DiscSmoke01 plume |

  The muzzle star, tracers, casings, spark streaks, embers, debris chips, flash core, shockwave ring and decals keep their generated sheets. `FxFlipbook` and its goldens and lock entries are unchanged, and the generated atlases stay in the map packages.
- **Shader.** `CombatParticle` takes the grid from the particle system, blends adjacent frames through the UV2 and AnimBlend vertex streams, lights the non-glowing texels with the sky ambient plus part of the sun colour, and boosts fiery (red over blue) texels in HDR.
- **Pool.** `FxKind.MuzzleFire` (15, 0.1 s) spawns with the primary muzzle lobe, counts as a flash (hidden by reduced flash, may evict ambient proxies like the flash), and the grenade fireball lives 1.6 s instead of 0.9 s so the sheet can burn out. Gun smoke drops to 2/3 particles (Low/other) and impact dust to 3/5; caps are unchanged.
- **Burning wrecks.** `AmbientFireAnchors` picks up to four vehicles (truck, tanker, trailer, tank) of the registered map plan by a stable hash of the map id, at least 18 m apart; Low shows the first two. Each burns a flame column on the roof toward its front and a dark plume starting well above the roof, so the smoke never hides a standing soldier on one side only. One flickering light follows the nearest fire within 40 m on Balanced/High (steady under reduced flash), none on Low.
- **Presentation only.** No damage, collision, navigation, bot sight, Simulation, C0, Game-v1 or map package change.
- **Credits.** CC0, credited by courtesy in the release licenses text (from the manifest) and the README.

**Consequences.** ADR-092's "no images or sprites are imported" and the ADR-093/ADR-111 material choices are amended for the kinds above. vision, materials-rendering and combat pages describe the licensed sheets. The fill cost of larger soft puffs on the integrated GPU (RSK03) needs the Low TDM benchmark on the reference machine; that and owner P05 review of the effects stay Pending until recorded.

Rollback: revert the presenter and pool changes, remove the pack and its files from `Tools/art-sources.json`, and delete `Art/Fx`.

Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-126-licensed-fire-and-smoke-flipbooks--2026-11-27).

## ADR-127 — Accepted: M870 lethal up close and per-pellet tracers

Date 2026-11-27. **Context.** Owner report: the shotgun is weak. A shotgun should throw a bunch of pellets per shot, and up close one or two pellets on the body should kill. The M870 already fired 8 pellets (ADR-118), but each did 25 with full damage only to 8 m. ADR-110 armor takes half of every torso or limb hit, so a torso pellet cost 13 health and a fresh soldier died only when all 8 pellets hit the torso inside 8 m. A blast also drew one tracer (pellet 0), so the spread was hard to read.

**Decision.**
- **Damage (content only).** `Content/Weapons/m870.weapon.json`: 100 per pellet (was 25), full damage to 10 m (was 8), falling linearly to 10 per pellet at 30 m (min scale 0.1, was 0.3). Pellet count, cone, spread, cadence, magazine and range are unchanged, and no Simulation code changes.

  | Range | Per pellet | Kills a fresh soldier (100 health, 100 armor) |
  |---|---|---|
  | to 10 m | 100 | 2 torso pellets, or 1 torso + 2 limb, or 4 limb, or 1 head; 1 torso pellet once the armor is gone |
  | 15 m | 77 | 3 torso pellets |
  | 20 m | 55 | 4 torso pellets |
  | 30 m and beyond | 10 | effectively never |

- **Armory.** The damage bar clamps damage per shot at 200 (full health plus full armor). The M870 (8 × 100) fills it, and every other bar keeps today's length.
- **Pellet tracers (presentation only).** `PelletTracerTracker` (Presentation.Model) finds every further `Impact` from the same shooter in the same tick that is off pellet 0's ray. `ProductSessionView` draws each one as a tracer from the visible muzzle toward that impact (`AnalyticFxPool.SpawnPelletTracer`). Single-projectile guns produce only the pellet-0 impact, so they are unchanged. Reduced flash hides pellet tracers like the primary tracer. A pellet that hits nothing within 60 m has no impact and draws no tracer.
- **FX caps.** `MaxTracers` 16 → 24 (one full blast beside ordinary gunfire), with `MaxInstances` 96 → 104 to keep the ADR-111 shared-cap slack. The presenter allocates 8 more pooled particle systems.

**Consequences.** Content, Presentation and tests only. C0, Game-v1, fixtures and locks are unchanged. Bots carrying the M870 are equally lethal up close; they still never fire it past its 30 m falloff end. Pending: owner in-game balance and tracer-look check, Unity lanes and a client build, and the TDM-5v5 Low benchmark with the larger tracer cap.

Rollback: restore the three combat values in `m870.weapon.json` and regenerate; revert the tracker, tracer helper, caps and Armory clamp.

Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-127-m870-close-range-lethality-and-pellet-tracers--2026-11-27).

## ADR-128 — Accepted: bot replan cooldown also after arrival

Date 2026-11-27. **Context.** Owner playtests of 0.3.26 and 0.3.27 stuttered in Old Town matches. `SHOOTER_FRAME_SUMMARY` logs from two Old Town matches in one launch showed the CPU main thread climbing about 10 ms within each match while GPU time stayed flat. Main-thread time tracked the bot path rate (r = 0.72): about 0.1–0.5 completed paths per tick early, rising to about 2 per tick, the full `MaxNewPathsPerTick` budget, once combat started. Each path is a synchronous native `NavMesh.CalculatePath` inside the fixed tick.

`CombatAiDirector.EnsurePath` applied the 30-tick `ReplanCooldownTicks` only while `PathGoal` was set, and arriving at a route's end clears it. A goal at or next to the bot (a search point by the last-seen enemy, an advance or flank goal it had reached) therefore gave a one-corner path, an immediate arrival, and a new request on the next tick. A unit test reproduces it: one bot with such routes made 240 path requests in 240 ticks.

**Decision.** The replan cooldown holds whenever a bot has planned before (`LastReplanTick != 0`), including after arrival. A bot starts at most one new route per 30 ticks (0.5 s). The per-tick budget of 2 new paths, failure back-off, the retarget distance and the arrival logic are unchanged, so search and heard points are still spent on arrival, at most every 0.5 s. The first route after spawn or a life reset is still immediate.

**Consequences.** Simulation AI and tests only. C0, Game-v1, fixtures and locks are unchanged. Bots that have just reached a nearby goal may wait up to 0.5 s before their next route instead of repathing every tick. Routes that take longer than 0.5 s to walk see no change.

Regression test: `CombatAiTests.Immediate_arrival_does_not_bypass_the_replan_cooldown`. Pending: owner in-game review of bot movement, and frame summaries from a played Old Town match on a build with this change.

Rollback: restore `&& board.PathGoal.HasValue` on the cooldown check in `EnsurePath`.

Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-128-bot-replan-cooldown-after-arrival--2026-11-27).

## ADR-129 — Accepted: licensed first-person arms, wrapped support grips, strafe clip facing and grenade start contact

Date 2026-11-27 (owner playtest of 0.3.27). **Context.** The owner reported four defects:
- **Puppet hands in first person.** ADR-124 replaced only the third-person body. The view model still drew the procedural `fp.hand.v2` gloves and sleeves.
- **Bot legs wrong when strafing.** `AuthoredSoldierBody` draws the body facing the solver's pelvis, which is bladed 35° right of the aim (`SoldierMotion.BodyBladeRadians`). But the clip direction was measured from the aim. A side strafe therefore played `Run_Left` or `Run_Right` 35° off the real travel, and a left strafe read as a moonwalk. The run-sideways clips also kept full run cadence at the bots' 3.5 m/s or slower strafes, so the feet skated.
- **Bot support fingers long and open.** The support wrist went onto the procedural glove's wrist target on the handguard axis. That put the Quaternius knuckles past the gun, with a fixed fist curl around nothing. Every primary also used the classic rifle's socket.
- **Grenades vanishing near walls.** `GrenadeSimulator` placed a bounced grenade at `Hit.Point + n × 0.02`, which left the 0.08 m sphere 6 cm inside the surface. The next sweep then started in contact, and the PhysX multi-hit cast reports such a contact with distance 0 and point (0,0,0). That is the ADR-114 behaviour the motor already handles. The authority grenade jumped to the map origin and exploded there, while the cosmetic grenade flew on and vanished after 2.5 s. A real-PhysX test reproduces it: with the old code, a floor landing jumps 40 m and a wall bounce 30 m, both to the origin. A throw pressed against a wall also started inside the wall.

**Decision.**
- **First-person arms from the licensed body (second use of the ADR-124 track; no new art).** The view model builds the local player's own variant and team, then `ConvertToFirstPersonArms` drops its clips and gear. It cuts each skinned mesh to the forearm, hand and outer 60 % of the upper-arm triangles: one renderer per side, no shadows, cut once per variant.
  - The arms are solved each frame onto the gun's own `right-hand-grip` and `left-hand-grip` sockets.
  - The hidden `fp.hand.v2` bones remain the reach and elbow targets, so the ADR-099 reload and pin choreography carries over. The packaged gloves stay in content, unchanged, and are not drawn.
  - There is no glove fallback: unmeasured hands or missing arm triangles throw.
- **Wrapped grips (`AuthoredHandGrip`, shared by both views).** Each variant's hands are measured once in the T-pose:
  - the hand's real bind frame from its knuckles (the thumb-based T-pose roll left it tilted, which also skewed every finger curl);
  - the knuckle line, the finger segment lengths, and the palm depth (75th percentile of the palm-side skin under the knuckle half).
  - **Handguard.** Treated as a cylinder measured from the gun's own LOD0 vertices around its `left-hand-grip` socket: radius = half width (clamped to 12–50 mm), axis that far above the underside.
  - **Palm.** The palm, not the wrist, lies against the cylinder with the knuckles at its far side.
  - **Curls.** Each finger's three cumulative curls are solved in the curl plane so the fingertips meet that radius, cached per variant and millimetre. Thumbs curl toward the palm (the old sign turned them toward the back of the hand): round a pistol grip, opened along a handguard.
  - **First-person trigger hand** (owner review of 0.3.28: "incorrect holding"). Each gun's pistol grip is fitted from its own vertices under the `right-hand-grip` socket: a raked axis and a half width. The knuckles stack up that axis with the index knuckle just under the receiver, the fingers wrap the grip's front, and the index lies along the trigger guard, curling with the trigger. First-person hands are drawn at 0.8 of the body's (the licensed palm is about 14 cm long).
  - **First-person composition, sprint and reload** (owner review of 0.3.29 in the real client, recorded with `Tools/Record-ViewModel.ps1`). The shoulders were at eye depth, so the bent forearms pointed at the camera and covered the grips.
    - They now sit 16–20 cm behind and 27 cm to each side of the eye, so near-straight forearms reach the gun from the lower screen corners.
    - Through a reload the support hand turns from the handguard to a magazine grab, as far as its choreography reach has travelled (full at 6 cm).
    - The reload choreography lifts the gun toward the screen centre over the whole window (in by 12 %, out from 86 %): a long gun by (−3, +6, +3) cm, which cancels most of its old drop; a pistol by (−2, +12, +1) cm. A larger long-gun lift was tried and rejected, because it swings the stock across the view.
    - The sprint carry needed no change: both hands stay on the gun.
    - **Sidearm hip pose** (owner: "rework pistol view"). The G17 and Golden Eagle sat low and right, seen from directly behind, with the hands mostly below the screen edge. They now sit 4.5 cm higher and 3 cm further in (`nearFieldHipBias` (0.05, −0.04, 0.11), was (0.08, −0.085, 0.11)), turned 6° toward the centre with a −3° pitch and −4° cant (`hipRotationDegrees`, was (0, −3, −2)).
      - The forward distance is kept, so ADS is unchanged and the slide does not reach into a wall the player faces. A 0.13 m distance was recorded and rejected for that reason.
      - The legacy `weapons/pistol` (pinned by the C0 fixture) is unchanged.
      - The pistol reload lift is (−2, +8, +1) cm.
      - A support reach up over the gun (slide rack, charging handle) takes an overhand frame, palm down, instead of the magazine grab.
  - **Measured handguards and grips** (owner review: on the AK the support hand hung open under the handguard, and the gun hand did not show). On the loadout guns the `left-hand-grip` socket sits about 4 cm under the handguard. Their low-poly boxes also have no vertices near it, so the old vertex measure found nothing and every support hand wrapped a 25 mm phantom cylinder round the socket, under the gun. The pistol-grip fit had fallen back the same way, to a vertical axis.
    - Both measures now slice the gun's triangles. Pistol grip: horizontal slices every 1.5 cm give its raked axis and half width.
    - Handguard: slices across the bore every 1.5 cm within ±9 cm of the socket, including the moving part (a pump gun's forend). The underside is the lowest surface from 3 cm below the socket to 12 cm above it, the half width comes from its lower 4 cm, and the widest slice wins.
    - The loadout long guns measure 28–34 mm.
    - Bots use the same measure. Their fingertip bound is 2 cm, since the hand cannot close fully round these real handguards.
  - Off a reload, third-person bots use the held gun's socket and radius; reload and other support tasks keep the solver's target.
- **Strafe clip facing.** `AuthoredSoldierBody.Pose` takes the world travel heading and measures it from the drawn facing.
  - `AuthoredSoldierBlend` eases the four-way split with a 0.12 s time constant.
  - The gait phase runs at speed ÷ the nominal speed of the clips actually playing (walk 1.6, run 4.2, crouch 1.4 m/s), clamped to 0.6–1.4.
- **Grenade start contact (Simulation).**
  - Each bounce places the centre from the sweep distance, then 2 cm off the surface along the normal.
  - A sweep that starts in contact is re-swept with a sphere 3 cm smaller, as `KinematicMotor.Sweep` does.
  - Genuine penetration is pushed out along the measured overlap normal. With no usable normal, the grenade stops; it never moves to a reported point.
  - The throw origin is the muzzle point, pulled back toward the eye when a wall is in between.
  - The cosmetic flight leaves on its thrower's blast, not on any impact within 1.25 m, and its safety lifetime is 3.5 s.

**Consequences.**
- **Scope.** Presentation, Simulation grenade flight, editor captures and tests. C0, Game-v1, content, fixtures and locks are unchanged; no feature-lock generator changed.
- **Grenade outcomes change.** Grenades now explode where they land, so match outcomes that involved grenades differ from earlier builds of the same seed.
- **First-person look.** The arms, shoulders and hand frames in the view are a new look and need the owner's VD3 review.
- **Pending.** Owner in-game review of the arms, bot strafes and grips, and of grenades near walls; a client build and installer.
- **Rollback.** Per part:
  - Arms: re-enable the glove renderers and drop `EnsureFirstPersonArms`.
  - Grip: drop the `SupportSocket` argument.
  - Strafe: measure from the aim again and remove the rate and ease.
  - Grenade: revert `GrenadeSimulator.Step` and the spawn check.

Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-129-first-person-arms-grips-strafes-and-grenades--2026-11-27).

## ADR-130 — Accepted: sidearms kill in five (G17) and three (Golden Eagle) torso hits

Date 2026-11-27. **Context.** Owner report: pistols are useless, and it is almost impossible to kill with one. ADR-110 armor takes half of every torso or limb hit, so a fresh soldier (100 health, 100 armor) needed 9 G17 torso hits up close and 15 past 30 m, nearly the whole 17-round magazine. The Golden Eagle needed 4 up close and 5 past 40 m. A rifle needs about 6. Hit resolution and the semi-automatic press buffer were checked and are not at fault; headshots already killed with both.

**Decision (content only).** The owner chose five G17 and three Golden Eagle torso hits up close.
- `Content/Weapons/g17.weapon.json`: 40 damage (was 24), falloff 10–30 m kept, min scale 0.75 (was 0.6).
- `Content/Weapons/golden-eagle.weapon.json`: 80 damage (was 55), falloff 15–40 m kept, min scale 0.8 (was 0.7).
- Cadence, spread, recoil, magazine and reserve are unchanged. The legacy `weapons/pistol` (spawn weight 0, hidden from the Armory, pinned by the C0 fixture) is unchanged.

  | Gun | Range | Per shot | Torso hits to kill a fresh soldier | Limb hits |
  |---|---|---|---|---|
  | G17 | to 10 m | 40 | 5 (was 9) | 10 |
  | G17 | 20 m | 35 | 6 | |
  | G17 | 30 m and beyond | 30 | 7 (was 15) | |
  | Golden Eagle | to 15 m | 80 | 3 (was 4) | 5 |
  | Golden Eagle | to about 35 m | ≥ 67 | 3 | |
  | Golden Eagle | 40 m and beyond | 64 | 4 (was 5) | |

**Consequences.** Content and tests only. C0, Game-v1, fixtures and locks are unchanged, and only the two rows of `WeaponCatalog.g.cs` change. Both guns stay within the 200 Armory damage-bar clamp. Bots that draw these sidearms are equally more lethal. Pending: owner in-game balance check, a client build and installer.

Rollback: restore the four values in the two weapon files and regenerate.

Regression tests: `SidearmLethalityTests`. Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-130-sidearm-lethality--2026-11-27).

## ADR-131 — Accepted: fight frame cost: native floor path goals and culled hidden presentation

Date 2026-12-02. **Context.** Owner report: FPS drops below 60 in big fights. The 0.3.27 Old Town 10v10 logs show main-thread p50 rising from about 34 ms to 45 ms as bot path requests climb. The last `SHOOTER_AI_SUMMARY` lines show `navGoalMiss` ≈ `navFallbackUsed` (session 1: 6,277 / 6,268 of 7,868 paths). Bot combat goals are chest points (feet + 0.80–1.15 m). `CompoundMapRuntime.SolvePath` sampled them with a 0.74 m sphere, so the native query was skipped and the C# packaged-graph search ran inside the tick. That search scanned its open list linearly, recomputed polygon centres and allocated polygon-sized arrays per call. Up to four catch-up ticks per frame multiplied the cost. On the presentation side, every soldier and corpse was fully posed every frame (gait solve, semantic bones, Playables graph, IK, fingers, gear), and every live particle slot was hand-stepped, whether or not anything drew it.

**Decision.**
- **Path endpoints sample the floor.** `UnityNavMeshBakeInstaller.TrySampleFloor` samples at the point, then half an agent height lower, with the same radius. The horizontal reach does not widen, so goals behind walls still miss. `SolvePath` uses it for both ends.
- **Faster packaged search, same result.** `UnityNavMeshBakeCodec.TryFindPath` keeps its result: same snap rules, the first-containing-polygon rule and the same closest tie-break. The search itself changes:
  - per-bake cached polygon centres and XZ bounds;
  - visit-stamped score arrays;
  - a binary-heap open set with lazy deletion;
  - a bounds-pruned nearest-polygon scan;
  - no allocation per search.
- **Native path buffers reused.** The native query reuses one `NavMeshPath` and a corner buffer.
- **Hidden soldiers skip the full pose (product only).** With `ProductActorPresentation.CullHiddenPoses` on (set by `ProductSessionView`), a living remote soldier that no camera or shadow map drew last frame (`Renderer.isVisible`) skips the full pose and only moves its root to the authoritative feet. Bones, weapon and gear are children of the root and follow it. The next full pose resets gait contacts. A corpse whose collapse and death clip have finished is not posed again.
- **Skin variants prepared during load.** All skin variants are prepared during the visual bind instead of on first use mid-match. Soldier ambient property blocks are rewritten only when the value changes.
- **Hidden effects not stepped (product only).** With `AnalyticFxPresenter.CullHiddenSimulation` on, a live non-tracer slot whose renderer was not drawn is not stepped, and it catches up by its missed age when drawn again. Sheet curves are cached.
- **Allocation trims with unchanged results:**
  - world raycasts convert only hits in the nearest distance bucket;
  - the gunfire-hearing shooter lookup is hoisted out of the per-bot loop;
  - the tick digest reuses one hash and one buffer (same bytes);
  - the step dictionaries are reused;
  - respawn scheduling returns early when nothing is due;
  - combat-event once-only keys are `EventId`s in a 600-tick pruned `RecentEventIdSet` instead of match-long strings;
  - quality tier names are cached.

**Not changed.**
- **Catch-up cap.** The four-tick cap (ADR-046) stays. A two-tick cap would run the game in slow motion at the 25 fps the reference laptop reaches on High.
- **Bot behaviour.** The AI ray budgets, the replan distance and the cooldown are unchanged; changing them needs owner review.
- **SRP Batcher.** Soldier property blocks still keep soldiers off the SRP Batcher.
- **Avatar rebuilds.** Avatars are still rebuilt on respawn.
- **Contracts.** C0, Game-v1, fixtures and locks are unchanged.

**Consequences.**
- **Speed.** On a 36,037-polygon synthetic bake, the packaged search drops from 34.9 to 1.4 ms per path and from 447 KB to 0 B allocated per path, with identical reachability and endpoints on 40 routes.
- **Native paths.** Combat paths now come from the native NavMesh, which ADR-114 already treats as the truthful query.
- **Hidden soldiers.** A soldier entering view shows its last pose, carried to its current feet, for one frame.
- **Pending.** The reference-laptop TDM-10v10 benchmark and an owner fight playtest (bot movement, soldiers at screen edges).

Rollback: in `SolvePath`, call `TrySamplePosition` again; set `CullHiddenPoses` and `CullHiddenSimulation` to false.

Regression tests: `ProductNavMeshInstallTests.ChestHeightGoalsSnapToTheNativeFloor`, `NavFallbackPathTests.Repeated_searches_on_one_bake_reuse_scratch_without_leaking_state`. Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-131-fight-frame-cost--2026-12-02).

## ADR-132 — Accepted: frame cost round two: frustum pose culling, batched soldiers, avatar pool, one-quad minimap and play-log attribution

Date 2026-12-02. **Context.** Owner request: find more performance, and pre-build what the player builds at runtime. Every frame measurement so far is from the owner's High 1080p settings (0.3.27 Old Town 10v10: frame 39 ms p50, main thread 36 ms, GPU 30 ms). The Low 720p gate has never produced a capture. Code review after ADR-131 found:
- The ADR-131 hidden-pose cull keys on `Renderer.isVisible`, which is also true when a shadow cascade draws the soldier. The shadow distance covers most of a 64 × 80 m map, so the cull rarely fires.
- Every authored skinned renderer uses `updateWhenOffscreen`, so its bounds are recomputed from the bones every frame and Unity can never skip skinning it.
- Soldier ambient is written through `MaterialPropertyBlock`s, which keep every soldier, weapon and first-person arm renderer off the SRP Batcher. The shadow mode was re-applied to every renderer on every pose.
- Every respawn rebuilds the whole avatar: an FBX instance, 23 bones, gear, the Playables graph and LINQ restyling. The 64 impact decals are created on the first shots of a match.
- The combat HUD minimap draws two SDF shapes per gameplay box (about 600 immediate draws on a 300-box map). Both IMGUI hosts run a Layout pass they do not use.
- `TeamDeathmatchMatch.AcquireSnapshot` builds a new snapshot with about 30 participant objects on every call, about nine times per frame. The harness copies the hit volumes and the tick events per tick, allocates a closure per lease, and the session copies the merged commands per tick.
- High draws 4 shadow cascades out to 150 m, past the ~102 m map diagonal.
- Play logs cannot attribute a slow frame to the simulation step, the catch-up rate, GC or posing, and load logs do not name the slow bind step or the NavMesh install time.

**Decision.**
- **Play-log attribution.** `SHOOTER_FRAME_SUMMARY` adds:
  - `ticks`, `ticksPerFrame` (the catch-up multiplier), `simMs` p50/p95/max and `allocBytesPerTick`, from `FoundationEntry.StepCompleted`;
  - `gc0`, the gen-0 collections in the window;
  - `poses=full/culled` and `fxSkipped`, as per-frame averages.
  - `SHOOTER_AI_SUMMARY` adds `navPaths`, `navPathMs` and `navPathMaxMs`.
  - New `SHOOTER_LOAD_PHASE` lines report `phase=navmesh-install` and `phase=presentation-bind` (main-thread total and step count). Overrun lines name their step.
- **Frustum pose relevance (product only, `CullHiddenPoses`).** Pose relevance is pure geometry against the player camera frustum, not renderer state:
  - **In view:** the soldier's 2.4 × 2.3 × 2.4 m pose box is in the frustum, or the soldier is within 4 m of the eye. It is fully posed every frame.
  - **Shadow only:** the box swept along its sun shadow (clamped to 14 m) reaches the frustum. It is posed every other frame, alternating by entity.
  - **Hidden:** otherwise it only carries its root, as under ADR-131.
- **Fixed skin bounds.** Authored skinned renderers use a fixed cube of ±1.5 m around their root bone instead of `updateWhenOffscreen`, so Unity skips skinning body parts that no camera or cascade draws. First-person arm copies keep `updateWhenOffscreen`.
- **Soldiers on the SRP Batcher.**
  - Actor ambient travels in the renderer shader user value (`SkinnedMeshRenderer`/`MeshRenderer.SetShaderUserValue`, read as `unity_RendererUserValue` in `Shooter/MapSurface`): bit 31 marks an actor and the low 16 bits hold the visibility.
  - The `_ShooterActorMode`/`_ShooterActorAo` globals and the property blocks are gone.
  - The shadow mode is applied only when it changes, or after a weapon visual change.
- **Avatar pool.** A product avatar removed from play (a corpse evicted for its owner's respawn, or a despawn) is parked under its entity. The next `CreateAvatar` for that entity and team reuses the root, bones, authored body, gear, weapon parts and contact quad.
  - The authored body is reset to its built per-life state with `ResetForRespawn`: clip clocks, death blend, leg turn and gait blend.
  - Every per-life `Avatar` field starts fresh.
  - The local player and first-person arms are never pooled. `ClearAll` destroys the pool.
  - The impact decal pool is created during the load.
- **Minimap as one distance field.** At map bind, the gameplay boxes the minimap shows are baked into an R8 signed-distance texture: `MinimapDistanceField`, 4 texels/m, ADR-085 glyph encoding. The HUD draws it as one rotated fill quad plus one edge quad through `UiSdf.DistanceField`, inside the existing circle clip. Overlapping boxes now share one outline. The per-box path remains the fallback when the shader is missing.
- **No IMGUI Layout pass.** `useGUILayout = false` on `ProductSessionView` and `ProductShellHost`, which use no GUILayout.
- **Shared immutable snapshots.** `TeamDeathmatchMatch` returns the cached snapshot while its state version, the session and the tick are unchanged. Every method that can change a snapshot bumps the version.
- **Fewer per-tick copies, same results.**
  - Shots read the tick's hit-volume list directly; it is not written again in that tick.
  - The tick events go straight into the `FrozenList`, which copies them.
  - Each lease slot caches its release action.
  - The session reuses one command buffer.
  - The two strafe-footing probes share one ground ray under the bot. Results are identical; the flip path casts one ray fewer.
- **High shadows.** 100 m over 3 cascades (splits 12 % / 38 %) on the same 4096 atlas, instead of 150 m over 4. Low and Balanced are unchanged. Regenerated with `ShooterBuild.InitializeFoundation`; provenance refreshed.

**Not changed.**
- C0 and Game-v1 types, fixtures and locks.
- The four-tick catch-up cap.
- AI ray budgets, replan distance, cooldown and path budget. A millisecond path budget changes which paths a tick computes, so it needs owner review.
- `CollisionSoldierGround`'s linear scan. It is hash-locked by `feature-content-lock.json` and moves with the ADR-133 refreeze.
- The Low and Balanced tiers.

**Consequences.**
- **Soldiers.** A soldier behind the player whose shadow cannot reach the screen is no longer posed or skinned. A soldier seen only by its shadow updates at half rate. When a soldier enters view after a fast turn, it can show a pose up to one frame old (as with ADR-131).
- **Respawns.** A respawn no longer instantiates the authored model or builds a Playables graph after the entity's first life.
- **Minimap.** Interior seams between touching boxes are no longer outlined.
- **Allocation.** Per-tick managed allocation drops, but does not reach 0 B: the C0 `SimulationSnapshot`, `EntitySnapshot` and `CombatEvent` objects still allocate per tick. T070 stays FAIL until a contract ADR.
- **Pending.** A client build, a played Old Town 10v10 with the new summary lines on the reference laptop, the TDM-10v10/15v15 Low benchmarks, and an owner check of soldiers at screen edges, shadows of off-screen soldiers, respawns and the minimap.

Rollback:
- Set `CullHiddenPoses` false.
- Restore `updateWhenOffscreen = true` in `AuthoredSoldierBody`.
- Make `CanPark` return false.
- Delete the minimap field branch.
- Restore High 150 m / 4 cascades in `ShooterBuild.Profile*` and regenerate.

Regression tests:
- `FrameCostTests` (pose relevance, shadow reach, ambient encoding, avatar pool reuse)
- `MinimapDistanceFieldTests`
- `FrameTimingWindowTests` (tick fields)
- `FoundationEditorTests` (High 100 m / 3 cascades)

Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-132-frame-cost-round-two--2026-12-02).

## ADR-133 — Accepted: pre-built content: prebuilt NavMesh install data, block-compressed map surfaces and a presentation-features sidecar

Date 2026-12-02. **Context.** Owner request: pre-build what the player builds at runtime. ADR-132's new `SHOOTER_LOAD_PHASE` line measured the runtime NVB1 NavMesh install in the locked editor (PlayMode run on `f504732`): **5.7–6.4 s on the main thread per map load** (Old Town 5,681 ms, Harbour 5,729–5,919 ms, Oil Depot 6,429 ms). That is finding C02.

A probe of cheaper runtime builds showed the install is very sensitive to its build inputs:
- a coarser voxel or larger tiles made it 1.4–5.5× faster;
- but every variant changed reachability or path length on 8–11 of 40 sampled routes;
- the walkable polygons span the whole ±128 m map, so shrinking the build bounds does not help either.

Other runtime work found in code review and the 0.3.27 logs:
- Map surface planes ship as uncompressed RGBA32. The trim and apron materials decode and upload the concrete and asphalt planes a second time (eight 82–107 ms bind overruns).
- The UI icon atlas is re-traced with the weapon silhouettes on the main thread (257 ms).
- Presentation re-runs `ProductMapPlanner.Generate` from the seed twice per load to find dressing-replaced boxes and burning-wreck vehicles. ADR-035 forbids this in the release player.
- Skin prototypes are rebuilt on every bind; their gear meshes were never released.
- `CollisionSoldierGround` scans every box through a boxed enumerator for each foot sample.

**Decision.**
- **Prebuilt NavMesh install data (amends ADR-035).**
  - The native content stage builds each map's install `NavMeshData` with the player's own code (`UnityNavMeshBakeInstaller.BuildInstallData`: same mesh, 0.02 m voxel, 64 tiles, bounds), from the staged NVB1 bytes.
  - It checks that a second build triangulates byte-identically.
  - It packs all maps into one asset bundle (`nav-install/nav-install.bundle`) with a manifest (`shooter.nav-install.v1`). The manifest pins the Unity version, the bundle SHA-256 and each map's NVB1 blob SHA-256.
  - `Compile-GameContent -Native` verifies the manifest against the stage proof and copies the bundle beside the native packages. `Package-Release` ships it, and `-RequireNativeNav` requires it.
  - At load, `PrebuiltNavInstall` uses a map's data only when the bundle hash, Unity version and the package's own NVB1 blob hash all match. Otherwise it builds at runtime as before, and the load line says `source=runtime reason=…`.
  - NVB1 stays the authoritative navigation; the bundle is a hash-pinned derived cache outside the package root hash.
  - The built-in `com.unity.modules.assetbundle` engine module joins `Packages/manifest.json`, as the animation module did under ADR-124; engine modules are exempt from the package lock.
- **Block-compressed map surfaces (content-format change, `content-format-lock` refreeze).**
  - `GeometryCodec` accepts `bc1-srgb`, `bc3-linear` and `bc5-linear` planes: whole 4×4 blocks per level, with the top level a multiple of 4.
  - The integer-only `BlockCompression` encoder (bounding-box endpoints on the covariance diagonal, inset 1/16, nearest palette index; golden hashes in `BlockCompressionTests`) compresses the eight map surface roles at publication: BC1 albedo, BC5 normal, and the mask as BC3 in URP Lit layout (`LitMask`: smoothness = 255 − roughness in alpha).
  - The player uploads them as published (DXT1, DXT5, BC5) with no mask conversion. Each plane is decoded and uploaded once per bind, so trim and apron share the concrete and asphalt textures.
  - First-person surfaces, decals, the AO volume, effects and soldier materials stay rgba8.
- **Presentation-features sidecar.** `visual-features.json` (`shooter.visual-features.v1`, [schema](content-schemas/visual-features.schema.json)) is published in every visual package. It holds the dressing-replaced box ids (the former runtime rule, applied to the plan's boxes) and the plan's vehicles. `ProductMapView` and the burning-wreck sites read it, and the player no longer calls the planner.
- **Runtime-only:**
  - Skin prototypes survive rebinds. Their meshes are owned for the presentation's lifetime and destroyed in `OnDestroy`; only the per-bind first-person arm cuts are dropped.
  - The weapon icon atlas is traced on a worker thread while the previous atlas keeps drawing, then uploaded on the main thread at its next use.
  - `CollisionSoldierGround` buckets the gameplay boxes into a 4 m XZ grid. It returns identical results, checked against the old scan on all three maps (`feature-content-lock` refreeze, code tokens only).

**Not changed / Pending.**
- **Shader warm-up.** `GraphicsStateCollection` tracing needs a development-player run. It remains Pending; the 0.75 s first-tick hitch is unattributed.
- **Not yet packaged:** the sky cube and grade lookup (ADR-134 replaces the sky first), the icon atlas pixels (needs an R8 plane format), weapon grip metadata, and the raw-vertex-buffer mesh upload.
- **Not compressed:** first-person surfaces and soldier materials.
- **Unchanged:** NVB1 bytes, navigation behaviour, gameplay packages and C0/Game-v1.

**Consequences.**
- **Map load.** A native release loads each map's NavMesh without the multi-second build (measurement on the reference laptop Pending). Builds without the native stage still work, with the old cost.
- **Map surfaces.** They use about a quarter (BC1) to half (BC3/BC5) of the RGBA32 bytes, uploads and texture bandwidth. Block compression is lossy: an owner visual review of map surfaces at Low and High is required.
- **Content.** Every visual package root changes, so content must be republished. Old caches fail closed: a missing `visual-features.json` or an unknown plane format is a corrupt package.

Rollback:
- Delete `nav-install/` (the runtime build returns).
- Publish the rgba8 planes again in `AddVisualClosure`.
- Read the planner again in presentation.

Each rollback needs a lock refreeze under a new ADR.

Regression tests:
- `BlockCompressionTests`
- `MapPresentationFeaturesTests`
- `CollisionSoldierGroundTests`
- `MapPackageSurfaceTests` (block planes)
- the schema cases in `verify_content_schemas.py`

Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-133-pre-built-content--2026-12-02).

## ADR-134 — Accepted: procedural visual uplift: lit fogged decals and particles, HDR sun disc, sky ambient and quadrant reflection probes

Date 2026-12-02. **Context.** Owner request: increase the visual art alongside the performance work. Code review found:
- Map decals output their atlas colour unlit on both paths, so painted lines and scorch marks glowed in shade and stayed crisp through the distance fog.
- Combat particles ignored fog.
- The 64 px sky cube cannot hold a sun, so High's bloom never saw one.
- The ambient was three flat Trilight colours.
- Every map surface outside the 48 m centre probe reflected only the sky.

**Decision (presentation only; no gameplay, content or lock change).**
- **Lit, fogged decals.** `Shooter/ProceduralDecal` lights the atlas like the surface under it: sun with its cascade shadow (main-light shadow and soft-shadow keywords) plus sky SH. The paint normal is turned toward the camera, because the decal's Y axis is its projection axis. Distance fog is applied on both the screen-space projector and the Low quad paths.
- **Fogged particles.** `Shooter/CombatParticle` applies distance fog: additive glow (destination One) fades out and blended smoke takes the fog colour. `_DstBlend` joins the per-material CBUFFER, so the SRP Batcher holds.
- **HDR sun disc.** `Shooter/AnalyticSky` draws an analytic sun per pixel: a disc at 14× the sun colour plus a two-lobe glow, hidden below the horizon. `GeneratedSky.SetSun` points it along the map's light after `ProductMapView` sets the light. On Balanced and High the disc is HDR, so bloom picks it up; Low's LDR target clamps it to white.
- **Sky ambient.**
  - `GeneratedSky.SkyAmbient` replaces Trilight with a spherical-harmonics probe of the preset sky: the zenith-horizon gradient above, the ground bounce below and a circumsolar glow toward the sun, projected from 1,024 directions.
  - The probe's mean luminance is scaled to the Trilight mean it replaces, so exposure is unchanged. Surfaces facing the sun's side of the sky get more fill than the shaded side.
  - It uses `RenderSettings.ambientMode = Skybox` with an assigned `ambientProbe`; the colours are linearised first.
- **Quadrant reflection probes (Balanced/High).**
  - Four box-projected 128 px probes, one per quadrant of the 64 × 80 m playable frame (15 % overlap, 3 m blend distance, importance 2), are rendered once at map install.
  - The generator turns on `m_ReflectionProbeBlending` and `m_ReflectionProbeBoxProjection` for Balanced and High (`ShooterBuild.InitializeFoundation`; provenance refreshed). Low keeps the single central probe.
- **Review tool.** `Tools/Capture-Maps.ps1` (`ShooterMapCapture.Capture`) installs each map's visuals through the real `ProductMapView` with the product post-processing. It renders, at Low and High:
  - the first spawn of each team looking at the centre;
  - a view along the sun from above the centre;
  - an overview.

  It is editor review evidence only. `ProductPostProcessing` calls `DontDestroyOnLoad` only in play mode, so edit-mode tools can attach it.

**Not changed.**
- Harbour water remains the DepotBlue box: a water surface needs its own material slot in the map mesh, which is a content change.
- No lens flare, tonemapper change or SSR.
- The sky cube stays 64 px; ADR-135's licensed skies replace it.

**Consequences.**
- **Cost.** Decals and particles cost a little more per pixel (one shadow sample and SH per decal pixel). Balanced/High map loads render four extra 128 px probes once.
- **Shaders.** The decal shader gains main-light-shadow, soft-shadow and fog variants.
- **Look.** Decals in shade darken to match the ground around them; sunlit paint is lit at the surface's own level.
- **Pending.** An owner visual review at Low and High, and the reference-laptop GPU cost.

Rollback:
- Restore the unlit decal and particle shaders.
- Remove `SetSun` (Trilight returns).
- Skip `ApplyQuadrants` and clear the two pipeline flags.

Regression tests: `VisualUpliftTests` (sky ambient level and directionality; the edited shaders compile without errors). Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-134-procedural-visual-uplift--2026-12-02).

## ADR-135 — Accepted: licensed CC0 environment surfaces and HDRI skies

Date 2026-12-02. **Context.** Owner decision (this session): add CC0 environment art now, as the third application of the ADR-124 licensed art track, and approval to download the CC0 files. Four procedural texture sets (256/512 px noise) cover all eight map material roles. The owner has reported maps that read grey and flat (ADR-116) and textures that look over-sharpened (ADR-106). The sky is a 64 px numeric cube.

**Decision.**
- **Policy.** The licensed track (AGENTS.md, vision R02 and the art boundary) now admits CC0 photo-sourced PBR surface sets (ambientCG) and CC0 HDRI skies (Poly Haven):
  - files only under `UnityProject/Assets/Shooter/Art/Environment/<pack>/`;
  - each file hash-pinned in `Tools/art-sources.json` with author, source URL and license;
  - no AI image textures, inside or outside the track.
- **Packs.**
  - **`ambientcg`** (Lennart Demes, CC0-1.0), 1K JPG sets used unchanged (Color, NormalGL, AmbientOcclusion, Roughness, plus Metalness for the metal):
    - Concrete042A: structure concrete;
    - Plaster007: trim plaster;
    - PaintedMetal012: covers, containers and accent paint;
    - Ground109: soil ground;
    - Asphalt031: asphalt and apron.
  - **`polyhaven`** (CC0-1.0), 2K pure-sky HDRIs used unchanged:
    - kloofendal_48d_partly_cloudy: Old Town / compound;
    - overcast_soil: Harbour / dusty-yard;
    - belfast_sunset: Oil Depot / petroleum.
  - Authors per file are in the pack notes. The zips' displacement, DirectX normal and scene files were not imported. The release `LICENSES.txt` lists both packs from `art-sources.json`.
- **Tooling.** `Update-ArtSources.ps1` and `Test-SourceProvenance.ps1` accept `.jpg` and `.hdr` art. The player audit already treats both as art, and `FoundationEditorTests` exempts them only when pinned.
- **Import settings in code** (`EnvironmentArtPostprocessor`):
  - colour: sRGB, high-quality compressed, 1024 px, trilinear, aniso 8;
  - OpenGL normals: normal-map import;
  - occlusion, roughness and metalness: linear;
  - HDRIs: cylindrical cubemaps, 512 px faces, BC6H, specular convolution in the mips.
- **Catalog.** `Art/Environment/Resources/EnvArt/env-art.json` (`EnvironmentArtCatalog`, schema 1) records:
  - for each role: its set, tile size (2–4 m), smoothness scale and mean linear albedo (measured when pinned);
  - for each preset: its sky, the sun's image U and elevation (located in the HDRI), an exposure that brings the sky to the preset's reviewed brightness (0.48 / 0.165 / 0.14), and whether a sun disc is visible.

  A missing entry or file throws: there is no procedural fallback in the product.
- **Surfaces.** `ProductMapView` draws each role from its licensed set (`ProductSurfaceMaterial.CreateLicensed`), with the same Lit keyword set as the packaged triplets, so no new shader variant is needed.
  - The base colour is a tint that maps the set's mean albedo onto the mean of that role's packaged procedural plane times its response colour. Each map keeps its ADR-116 colour balance and gains the photographic detail.
  - Accent paints still derive from the cover and concrete materials.
  - Roughness rides in Lit's unused `_SpecGlossMap` slot, switched by the unused `_ClearCoatMask`. `MapSurface` reads it in a uniform branch, so the Lit per-material CBUFFER and the SRP Batcher are unchanged.
  - Sets without metalness bind a shared non-metal 4×4 map.
  - `ProductMapView.UseLicensedSurfaces` (default on) lets tests and tools pin the procedural path.
- **Skies.**
  - `GeneratedSky.ApplyMap` installs the preset's HDRI as the skybox at its exposure, and as the custom reflection environment (reflection intensity = 2 × exposure, capped at 1). The analytic sun disc is off, because the image has its own sun or none.
  - The map's light takes the image's sun azimuth (`EnvironmentArtCatalog.TowardSun`), so skybox, reflections and shadows agree.
  - A visible disc also sets the elevation: Old Town's light rises from 28° to 47.7°, which shortens its shadows. Harbour (overcast) and Oil Depot (horizon glow) keep their preset elevations.
  - The ADR-134 sky ambient still follows the light.

**Consequences.**
- **Size.** Repository and player grow by about 38 MB of source art. In GPU memory the five surface sets are about 3–4 MB each and the three skies about 2 MB each, compressed.
- **Look.** Map surfaces become photographic at every tier.
- **Old Town shadows** are shorter (47.7° sun). This needs owner review, as does the whole licensed look at Low and High.
- **Gameplay** content, packages and locks are unchanged. The procedural planes still ship, because they drive the palette tint and the tools.

Rollback:
- Set `ProductMapView.UseLicensedSurfaces` to false (procedural planes and the numeric sky).
- Delete the two packs, their catalog and their `art-sources.json` entries.

Regression tests:
- `EnvironmentArtTests`: catalog completeness, code-owned import settings, tint, keyword set and roughness switch, lat-long sun direction.
- `ProductSurfaceMaterialTests`, which pins the procedural path.
- `FoundationEditorTests`: pinned-only art.

Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-135-licensed-cc0-environment-art--2026-12-02).

## ADR-136 — Accepted: round review fixes: accent colour space, realtime probes, kept fog variants and a map-load smoke

Date 2026-12-02. **Context.** Owner request: check what the ADR-131–135 round missed. A code review of the five changes found three defects that the editor evidence could not show, plus a delivery check that could not see a silent fallback:
- `ProductSurfaceMaterial.ArchitecturalAccents` wrote the linear `AccentTint` ratio straight into the sRGB `_BaseColor` property of a Linear-space project. Over ADR-135's PaintedMetal012 (mean 0.68), depot blue rendered roughly 10× too dark; over Concrete042A (mean 0.12), the footing rendered about 3× too bright. `LicensedTint` already converted with `.gamma`.
- `realtimeReflectionProbes` was off on all three tiers, but every map probe (the central one and ADR-134's quadrants) is a realtime probe rendered once by script, which that setting can disable. Whether earlier players rendered them was not measured.
- Fog stripping was Automatic, and the only build scene (the code-owned `Bootstrap.unity`) has fog off; fog is enabled only from script (`GeneratedSky`). Automatic stripping can therefore drop the linear fog variants of MapSurface, the ADR-134 decals and particles from the player while editor captures still show fog.
- `Smoke.ps1` never loaded a product map, so a runtime NavMesh fallback (`source=runtime`, 5.7–6.4 s per load in the editor) or a broken licensed sky or surface passed delivery.

**Decision.**
- **Accent colour space.** `ArchitecturalAccents` writes `AccentTint(...).gamma`, so each accent renders its ADR-116 linear target over whatever set or plane it tints. `AccentTint` itself stays a linear multiplier.
- **Generated settings** (`ShooterBuild.InitializeFoundation`, regenerated; provenance refreshed):
  - `QualitySettings.realtimeReflectionProbes = true` on every tier. The probes still render only once at map install (`ViaScripting`), so there is no per-frame cost.
  - Fog stripping Custom, keeping Linear only (the only fog mode the game sets), not Exp or Exp2.
  - `Balanced.asset` and `High.asset` carry URP's build-time prefilter values for probe blending and box projection (keep). They were stale from ADR-134, so every player build rewrote them.
- **Map environment line.** `ProductMapView` logs `SHOOTER_MAP_ENVIRONMENT map=… sky=… surfaces=… probes=… realtimeProbes=… fog=…` after install.
- **Map-load smoke.** `Smoke.ps1 -MapCacheRoot` also runs a short diagnostic `TDM-5v5` load of each map (Old Town, Harbour, Oil Depot) and fails when:
  - the player reports `SHOOTER_FAILURE` or does not complete the run;
  - the cache ships `nav-install` but a map's `navmesh-install` line is not `source=prebuilt`;
  - the environment line is not `sky=licensed surfaces=licensed realtimeProbes=on fog=Linear` with at least one probe.
  
  `Deliver.ps1` passes the native cache. Without `-MapCacheRoot` the smoke is unchanged.

**Not changed.** C0, Game-v1, content, packages and locks. The rest of the review (HDRI-derived ambient and fog, chunked map mesh for per-region probes and culling, a packed licensed mask and a Low texture tier, AI ray budgets, HUD draws, the match-long event key set, shader warm-up) is recorded as remaining work in [next playable build](next-playable-build.md), to be measured first.

**Consequences.**
- Accent paint changes colour on every map: the owner's visual review must use this source.
- Players keep the linear fog variants (more shader variants, fewer than the Automatic set that kept Exp/Exp2 when a scene had fog).
- A delivery now fails on a NavMesh fallback instead of shipping a multi-second load.

Rollback: write the raw `AccentTint`; set `realtimeReflectionProbes` false and Automatic fog stripping in the generator and regenerate; call `Smoke.ps1` without `-MapCacheRoot`.

Regression tests: `EnvironmentArtTests.AccentPaintsRenderTheirLinearTargetsOverLicensedSets`, `FoundationEditorTests` (realtime probes per tier, `PlayerKeepsTheLinearFogVariantsTheScriptedSkyUses`), `Tools/test_smoke.ps1` (11 map-stage cases). Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-136-round-review-fixes--2026-12-02).

## ADR-137 — Accepted: HDRI sky ambient and fog from the photo

Date 2026-12-02. **Context.** Owner request, first item of the ADR-136 review backlog. Under ADR-135's licensed HDRI skies, two lighting inputs still came from the old analytic preset colours:
- the ADR-134 ambient probe (`GeneratedSky.SkyAmbient`: preset zenith/horizon gradient, ground bounce and a circumsolar glow);
- the distance-fog colour and the height-fog tint (`_ShooterFogTint`), both the preset horizon.

So Harbour's overcast grey sky lit and hazed the map amber, and Old Town's distant walls faded into a pale haze brighter than the visible horizon. The imported HDRI cubemaps are BC6H and not CPU-readable in the player.

**Decision (presentation only; no gameplay, content, package or lock change).**
- **Measured sky data.** `Tools/measure_env_skies.py` decodes each hash-pinned `.hdr` (after checking its `art-sources.json` pin) in the ADR-135 lat-long layout and writes three fields into each sky of `env-art.json`:
  - `skyCells`: the upper hemisphere as 6 elevation bands × 16 azimuth cells of mean raw linear RGB, solid-angle weighted. Texels brighter than 16 × the hemisphere median are clamped first, so a visible sun disc, which the map's light already carries, is not counted twice.
  - `horizonLinear`: the clamped 0–6° band, the colour distant geometry should fade into.
  - `sunFraction`: the share of the unclamped horizontal irradiance from within 8° of the brightest texel (Old Town 0.732, Harbour 0.0165, Oil Depot 0.0073). Recorded for review; not used yet.

  Without `--write` it verifies the catalog against the pinned files; CI runs it. A sky without the fields fails the catalog load (no fallback).
- **Ambient.** With a licensed sky, `SetSun` installs `GeneratedSky.LicensedSkyAmbient`:
  - above the horizon, the measured radiance (bilinear over the cells) at the sky's exposure;
  - below it, the photo horizon blending into the preset ground bounce, as before;
  - no analytic circumsolar term.

  It uses the same 1,024-direction projection as ADR-134 (`ProjectAmbient`), and its mean is scaled to the same reviewed Trilight level, so exposure is unchanged and only colour and direction follow the photo. The numeric sky keeps `SkyAmbient`.
- **Fog.** With a licensed sky, `RenderSettings.fogColor` and `_ShooterFogTint` are `GeneratedSky.LicensedFogColor`: the measured horizon at the sky's exposure, clamped to 0..1 (sRGB). Fog distances and the height-fog shape are unchanged.

**Measured (from the pinned files).** Horizon at exposure, linear RGB: Old Town 0.213 / 0.229 / 0.278 (blue haze; the preset was a brighter 0.30 / 0.37 / 0.45), Harbour 0.132 / 0.123 / 0.114 (grey; the preset was amber 0.48 / 0.34 / 0.21), Oil Depot 0.553 / 0.341 / 0.202 (sunset orange).

**Not changed.**
- **The map light.** Harbour keeps its 1.25 crisp-shadow sun under the overcast photo: ADR-116 raised it at the owner's request for defined shadows, and the owner confirmed keeping it (2026-12-02). Oil Depot's light stays at the preset 12°, above the 2° glow.
- **`AmbientMode.Skybox`.** In Skybox mode Unity reports the stored probe back under one uniform factor of about 0.75. A render test of a white sphere lit only by ambient drew the same result in Skybox and Custom modes (sRGB 0.800 vs 0.808), so the drawn level is the one written and ADR-134 needs no change.
- Reflection probes, the skybox and its exposure, post-processing.

**Consequences.**
- Harbour's shade and haze turn from amber to neutral grey. Old Town's distant geometry fades into a darker, bluer haze that matches its sky. Oil Depot's haze turns warmer.
- Distant contrast rises where the preset fog was brighter than the photo horizon (Old Town and Harbour).
- Owner visual review at Low and High is required.

Rollback: in `SetSun` and `ApplyMap`, use `SkyAmbient` and `Horizon` again. The catalog fields can stay.

Regression tests: `EnvironmentArtTests.SkiesCarryTheirMeasuredHemisphereHorizonAndSunShare`, `LicensedAmbientTakesThePhotoColourAtTheReviewedLevel`, `MapFogFadesIntoThePhotoHorizon` (installs Harbour through `GeneratedSky`), and `python Tools/measure_env_skies.py`. Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-137-hdri-sky-ambient-and-fog--2026-12-02).

## ADR-138 — Accepted: map solids split into probe quadrants on Balanced/High, and shadowless ground

Date 2026-12-02. **Context.** Owner request, second item of the ADR-136 review backlog. The packaged map solids (44–56k triangles per map, about 80 % inside the 64 × 80 m playable frame) drew as one `MeshRenderer`. Forward rendering blends at most two reflection probes per renderer, chosen from its bounds. So on Balanced and High the ADR-134 quadrant probes did not apply per region: the editor capture showed every map's solids blending the same two west-side probes 50/50, whatever wall was lit. The flat ground pad and the 256 m apron also cast shadows, filling every cascade with a map-sized quad while occluding nothing.

**Decision (presentation only; no gameplay, content, package or lock change).**
- **Quadrant split (`Presentation.View.MapSolidsQuadrants`).** On tiers with quadrant probes (`ProductMapView.UsesQuadrantProbes`: Balanced and High), the solids mesh is split at bind time into four renderers along X = 0 and Z = 0, the lines that divide the probes (children `Product map solids SW/SE/NW/NE` of one `Product map solids` root).
  - Triangles that cross a line are clipped at it (long wall faces are single triangles), so each renderer's bounds stay inside its quadrant.
  - Clipped vertices interpolate position, normal, tangent and UV; the cut on a shared edge is computed from a canonical end, so neighbouring triangles get bit-identical vertices and no crack opens.
  - Winding, material slots and submesh order are kept; slivers under 1e-6 m² are dropped.
- **Low unchanged.** Low has one central probe, so it keeps one solids renderer (`Product map solids all`). In the capture views a split adds about 14–18 map draws per view and 6–7 % triangles (clipping) for a culling gain only in views that face away from the map.
- **Shadowless ground.** `Product ground` and `Product apron` use `ShadowCastingMode.Off` on every tier; they still receive shadows.
- **Diagnostics.** `SHOOTER_PRODUCT_MAP_VIEW` adds `solidsRenderers=`. `Capture-Maps.ps1` logs, per view, the map renderers, draws and triangles in the frustum (`SHOOTER_MAP_CAPTURE_DRAWS`) and, per solids renderer, its bounds and probe blend (`SHOOTER_MAP_CAPTURE_PROBES`).

**Measured (editor capture, diagnostic).**
- **Probe blend on High:** each quadrant renderer blends its own quadrant probe at 0.93 and one neighbour at 0.07 on all three maps (before: the single renderer blended two quadrants at 0.50 / 0.50).
- **Map draws in the 12 capture views per tier:** Low 313 → 313 (triangles unchanged); High 313 → 481, triangles 548k → 487k. Spawn views see all four quadrants: for example Old Town team view 29 → 47 draws, 48.2k → 50.9k triangles. Views facing away cull quadrants: Old Town sun view 8 → 2 draws, 47.9k → 24 triangles.
- **Split time** (.NET 10, dev machine): 14–25 ms per map, once per map load on Balanced/High.

**Not changed.**
- Ground and apron are not split; their UVs are metric per box, so tiles would need world-space UVs. They are rough and gain little from per-region probes.
- Probe placement, resolution, box projection and blending.
- The Low tier's renderer count, draws and triangles.
- Changing the quality tier mid-match keeps the layout until the next map install, as for the probes.

**Consequences.**
- Balanced and High reflect each quadrant's own capture.
- Balanced and High pay about 14–18 more map draws in typical views. On Low only the two shadow-casting boxes are removed.
- Pending: owner review on Balanced/High; reference-laptop frame cost on High (the Low gate is unaffected by the split).

Rollback: make `UsesQuadrantProbes` false for the split (Split skipped) and restore shadow casting in `Place`.

Regression tests: `MapSolidsQuadrantsTests` (pure: all three maps keep their area per material and stay inside their quadrants; clipping, attributes, winding, shared cuts), `ProductViewBindingTests.ProductMapView_SplitsSolidsIntoProbeQuadrantsOnlyWhereTheTierHasQuadrantProbes` (Low 1 renderer; High 4 renderers, each blending its own quadrant probe first), and the updated `ProductSurfaceMaterialTests`. Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-138-map-solids-quadrant-split--2026-12-02).

## ADR-139 — Accepted: licensed surfaces on Low: packed Lit mask, tier anisotropy and a 512 px Low mip limit

Date 2026-12-02. **Context.** Owner request, third item of the ADR-136 review backlog. ADR-135's licensed surfaces broke the Low budget in `performance.md` (texture layers 256–512 px, anisotropy 2×):
- each map pixel sampled five distinct 1K textures: colour, normal, occlusion, metalness or a 4 × 4 stand-in, and roughness through the `_SpecGlossMap`/`_ClearCoatMask` switch. The packaged procedural triplets sampled three;
- occlusion, roughness and metalness each imported as a full BC7 texture;
- the import set anisotropy 8×, and Low (per-texture anisotropy) kept it;
- every tier loaded the full 1024 px mips.

**Decision.**
- **Packed Lit mask at import (amends ADR-135).** `EnvironmentArtPostprocessor` (version 2) imports each set's `_Roughness.jpg` as the URP Lit mask:
  - R metallic, G occlusion, B 0, A smoothness = 255 − roughness, in BC7;
  - every mip is the 2 × 2 box average of the packed level above;
  - the packer decodes the set's pinned occlusion and metalness JPGs from disk and declares them import dependencies. The pinned files and `art-sources.json` are unchanged;
  - the occlusion and metalness files now import as 32 px placeholders that the player never loads.

  `ProductSurfaceMaterial.CreateLicensed` binds the mask as both `_OcclusionMap` and `_MetallicGlossMap`. That is the layout and keyword set of the packaged surfaces, so the `MapSurface` roughness branch and the non-metal stand-in are gone. Each pixel now reads three distinct surface textures, with the mask sampled twice.
- **Tier anisotropy.** Surface textures import at 2×. `ProductMapView` sets the tier's `PostProcessingTier.AnisoLevel` (2 / 8 / 16) on the licensed textures at bind and again when the tier changes (`EnvironmentArtCatalog.ApplyAnisotropy`).
- **Low mip limit.** The surface textures join the `EnvironmentArt` texture mipmap limit group. `ShooterBuild.InitializeFoundation` sets it to override with one dropped level on Low (1024 → 512 px) and none on Balanced/High. Skies are not in the group.

**Estimated GPU memory (by format: BC7/BC5 at 1 byte per texel with mips; not measured).** The licensed surface textures drop from about 29 MB (21 textures) to 21 MB on Balanced/High and 5 MB on Low (15 textures).

**Not changed.** Normal maps, the triplanar detail normal, tile sizes, tints and smoothness scales; skies; procedural packaged surfaces; content and locks.

**Consequences.**
- Low reads half-resolution surfaces. In the 720p map captures the change is not visible: the near walls and ground already sample below the top mip.
- Masks are BC7-compressed once, not three times, so occlusion and roughness detail can differ slightly. `PackedMaskCarriesMetalOcclusionAndSmoothnessFromThePinnedFiles` checks the means against the pinned files within 0.02.
- Pending: owner visual review; reference-laptop GPU cost and memory.

Rollback: importer version 1 (separate maps, anisotropy 8), restore the `_SpecGlossMap` branch and the stand-in, and remove the mipmap limit group from the generator.

Regression tests: `EnvironmentArtTests` (packed mask against the pinned files, import settings, mip limit per tier and anisotropy, material keyword set) and `FoundationEditorTests` (generated group settings). Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-139-licensed-surfaces-on-low--2026-12-02).

## ADR-140 — Accepted: anti-tiling for upward-facing map surfaces

Date 2026-12-02. **Context.** Owner request, the ground-tiling half of the ADR-136 review's fourth item. ADR-135's photo surfaces repeat every 2–4 m. On the 200 m yard pad and the apron ring around it, the repetition reads as a regular grid toward the horizon. The ADR-106/116 numeric variation only modulates brightness and hue, so the same stones still repeat. The editor capture views never looked across open ground, so the grid was not in review evidence.

**Decision (presentation only; `Shooter/MapSurface` and the capture tool).**
- **Alternate tiling.** On upward-facing map surfaces (normal Y above 0.75, fully at 1: ground, apron, flat roofs), a smooth ~27 m world-space field (`sin` bands, no texture) blends in the same albedo and normal map at an alternate tiling: the material UV turned 37° and offset (0.37, 0.71).
  - The blend weight is `smoothstep(0.38, 0.62, field)`. About 40 % of the ground keeps the base tiling alone, about 40 % shows the alternate tiling, and the rest blends.
  - Its tangent-space normals are turned back by the same angle, so bump lighting stays consistent.
  - Occlusion and smoothness stay on the base tiling.
- **Cost.** The alternate samples use explicit gradients, taken in uniform flow, inside a real dynamic branch. Walls, actors and the base-only ground take no extra fetch. Elsewhere there are two extra fetches (albedo and normal). No keyword or variant is added.
- **Switch.** A global `_ShooterAntiTiling` (0 unless set) is turned on by `ProductMapView` at install, so other users of the shader are unchanged.
- **Review view.** `Capture-Maps.ps1` adds a `ground` view: 3 m above the apron outside the town, looking along it across the yard edge.

**Not changed.** Textures, tile sizes, tints, the numeric variation and the triplanar detail normal; Low and the other tiers alike.

**Consequences.**
- The far yard no longer shows a regular grid of repeated stones. Near ground is visually unchanged.
- Ground pixels in the alternate or blend regions cost two more texture fetches on every tier. This needs reference-laptop measurement; the global switch is the rollback lever.
- Pending: owner visual review.

Rollback: leave `_ShooterAntiTiling` at 0 (remove the `ProductMapView` line), or remove the shader block.

Regression tests: `VisualUpliftTests.EditedShadersCompileWithoutErrors(Shooter/MapSurface)` and `ProductViewBindingTests` (product maps switch anti-tiling on). Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-140-anti-tiling--2026-12-02).

## ADR-141 — Accepted: Harbour water: its own material slot, a code-only water shader and a visible slab

Date 2026-12-02. **Context.** Owner request, the water half of the ADR-136 review's fourth item. ADR-134 recorded that Harbour's water "remains the DepotBlue box" and needs its own material slot. While building it, the editor capture found a worse defect: the water slab (`SiteDressing`, top at 0.00 m) lay under the presentation yard pad (`ProductMapView` "Product ground", 200 m square, top at +0.03 m). Only a 3 m strip beyond the pad's edge ever showed, so the water was effectively invisible: from above the quay the sea read as the yard's grey ground.

**Decision.**
- **Content (`Generation`; no lock covers these files, so no refreeze).**
  - `MapSolidsMaterialRole.Water = 8`. `SiteDressing` draws the `Water` boundary slab with it instead of `DepotBlue`.
  - The slab's centre rises from −0.05 m to +0.03 m, so its top (+0.08 m) clears the yard pad. It has no collision and nothing else stands in it except the moored freighter.
  - Only Harbour (`depot-yard`) has a water boundary. Its visual package bytes change, so content must be republished: `Compile-GameContent -Native -Force`, as every delivery runs.
- **Shader `Shooter/Water` (code only, no texture):**
  - four directional sine waves with deep-water dispersion give an animated normal;
  - the sky and reflection probe are mirrored with Schlick Fresnel; reflections stay above the horizon;
  - a sun glint and the sun's shadow;
  - a body colour lit by sun and SH ambient;
  - distance fog and the map height haze;
  - opaque, no shadow caster, SRP-Batcher-compatible per-material buffer. `_BaseColor` is the facing colour.
  - The build preloads it.
- **Materials.** `ProductSurfaceMaterial.ArchitecturalAccents` returns the water material (`Water`) as its sixth entry, continuing the solids slots from `DepotBlue`. So `ProductMapView` and the menu map cards map slot 8 without new plumbing. A missing shader throws.
- **Review view.** `Capture-Maps.ps1` adds a `west` view: 16 m above Harbour's quay, looking out over the water; on the other maps, over the western apron.

**Not changed.** Gameplay, collision, navigation (the prebuilt NavMesh bundle still matches, NVB1 unchanged), the other maps, and C0/Game-v1.

**Consequences.**
- Harbour shows dark green-blue moving water beyond the quay, mirroring the overcast sky toward the horizon, with the freighter's shadow on it (High).
- The water draws as one more submesh of the solids. Its pixels are cheaper than a map surface's: no texture fetch.
- Pending: owner visual review at Low and High.

Rollback: draw the slab with `DepotBlue` again (keep it above the pad) and drop the accent entry; republish content.

Regression tests: `HarbourWaterTests` (pure: only Harbour has one water slab, 70 m deep, top above the pad), `MapPackageSurfaceTests` and `ArenaVisualDetailTests` (slot range), `EnvironmentArtTests` (slot 8 is the water shader), `ProductSurfaceMaterialTests` (Harbour solids carry the water material). Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-141-harbour-water--2026-12-02).

## ADR-142 — Accepted: first-person arms: visible support grip, bent arms, slimmer sleeves and a view-model projection

Date 2026-12-02. **Context.** Owner screenshot of the AK in first person: the support arm was a huge, faceted, pale-green sleeve reaching from the lower-left corner, with no visible hand on the handguard; the gun hand showed as a few fingers under the receiver. The ADR-129 recordings show the same, so it was never fixed rather than a regression. The code explains it:
- **The support hand was posed out of sight.** It gripped palm-up under the handguard, with the back of the hand straight down (`HandFrame(..., -up, true)`), under a camera above and behind it.
- **The arm was straight along the view.** The shoulder sat 27 cm left, 32 cm below and 16 cm behind the eye, and the AK support wrist is 55 cm forward. The 80 cm distance exceeded the arm's reach, so the solver pulled the shoulder forward and the arm ran straight along the line of sight, covering its own hand. The drawn piece included most of the upper arm, at the lens.
- **No separate view-model FOV.** The arms and gun used the world camera's FOV (70–100°), so near parts stretched at wide settings.
- **Low-poly at the lens.** The licensed third-person body is broad and flat-shaded; sunlit, the team sleeve reads pale.

**Decision (presentation only).**
- **Support grip.** The ADR-129 palm-up grip is rolled 38° out toward the view: palm on the handguard's lower-left, fingers wrapping under to the far side. The thumb and palm heel show on the near side, with the wrist level with the handguard. A larger roll (tried at 45° and 53°) lifted the wrist above the gun and showed no more.
- **Arm layout.** First-person shoulders sit at camera-local (0.24, −0.33, −0.12) and (−0.22, −0.40, 0.02). Both arms bend, and the elbows bend toward fixed camera-local poles down and out of view, (0.6, −0.55, −0.05) and (−0.55, −0.6, 0.2), instead of the hidden `fp.hand.v2` elbows. Each forearm crosses the view from a lower corner at an angle. Reload, pin and other reach still move the wrists.
- **View-model projection (`ShooterViewModel.hlsl`, `ViewModelProjection`).** First-person renderers carry bit 30 of the renderer user value. For those renderers, MapSurface (forward, depth-only and depth-normals passes) and SightGlass draw a view-space dolly zoom:
  - the view model is pushed 15 cm further away and scaled on screen by k = [tan(world FOV/2) ÷ tan(40°)] × (0.40 + 0.15) ÷ 0.40;
  - parts at 40 cm keep exactly the default-80° framing at any world FOV, and nearer parts (sleeves, stock) draw about 30 % smaller than plain perspective;
  - depth is ndc = (near + dz) ÷ (depth + dz). It is linear in clip space, so the near plane clips exactly where the unmoved geometry crosses it, and the view model tests as if close to the lens, so walls in front of the player no longer cut through the gun;
  - ADS blends k and dz to the identity, so sights and scopes keep their ADS framing.

  `ProductSessionView` applies it each frame after the camera FOV. Effects anchored on the view model are moved with `ViewModelProjection.Apparent` to where it is drawn: the muzzle flash and tracer start (`TryGetMuzzleWorld`) and the knife blade trail. The grenade arc starts at the camera and is unaffected.

  A first attempt that kept each vertex's original depth was rejected: geometry behind the eye was pulled into view (a slab in the sprint pose), and near-plane clipping flared the stock's butt.
- **Sleeves.** The first-person cut keeps the forearm, hand and outer 60 % of the upper arm, as before. In bind space, arm vertices are drawn 0.8 as thick toward the bone axis, returning to full size over the last 30 % into the cuff. Normals of arm vertices that share a position are averaged within 80°, so the facets smooth. Hands are untouched.
- **First-person-only materials.** The arm materials are copied for the arms with 0.82 albedo and 60 % smoothness; the third-person body materials are unchanged.
- **Placement review hook.** `ProductActorPresentation.LongGunHipReviewOffset` (zero in the product) offsets long-gun hip placement for captures. `CaptureHandling` renders options B (5 cm further, 2 cm lower) and C (4 cm further, 3 cm toward the centre) for the owner to choose; the product keeps the current placement until then.
- **Provenance.** `.hlsl` joins the source-extension allowlist (`Tools/provenance-allowlist.json`), matching its stated scope (C#/HLSL sources).

**Measured (editor, `FirstPersonHandVisibilityTests`).** Visible hand area as a share of a 640 × 360 view, through the real render path. Each hand is collapsed in turn; the arm pixels that disappear are what the player sees of it.
- **Long-gun support hand:** ADR-129 pose 0.15–0.25 %; ADR-142 pose 0.28–0.36 % (AK 0.34, M4A1 0.31, Mk14 0.28, M870 0.36).
- **Trigger hands:** 2.5–2.9 % on long guns, 0.7 % on sidearms. Slightly less than before, because the dolly draws near parts smaller.
- **Sidearm support hands:** 0.47–0.50 % (ADR-129: 0.58–0.60 %), for the same reason.

The test fails below 0.26 % (long-gun support), 0.35 % (sidearm support) or 0.5 % (any trigger hand); every ADR-129 long-gun support hand was under that line.

**Not changed.** The gun geometry and sockets, `nearFieldHipBias` content, ADS alignment, third-person bots and the hand measurement (`AuthoredHandGrip`).

**Consequences.**
- The support hand shows on the handguard and the forearms enter at an angle. Sleeves are slimmer and smooth.
- The view model looks the same at hip FOV 70–100. Walls no longer clip the gun.
- Pending: the owner's choice of long-gun placement (A current, B, C); a real-client recording (`Tools/Record-ViewModel.ps1`); owner review in play.

Rollback: restore the ADR-129 shoulders, the `fp.hand.v2` elbow poles and the palm-up frame; set `_ShooterViewModel` to the identity (or drop the user-value bit); set the arm thickness and tone to 1.

Regression tests: `FirstPersonHandVisibilityTests` (hand visibility per loadout weapon; projection framing, ADS identity and `Apparent`). Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-142-first-person-arms--2026-12-02).

## ADR-143 — Accepted: authored first-person view poses, a pose editor and the first motion layers

Date 2026-12-02. **Context.** The owner compared the ADR-142 view model (placement options A, B and C) with a frame from a current AAA shooter and rejected all three: "we are far away from it". The gap, ranked by visual weight:
1. **Asset fidelity (about half).** The reference uses dedicated first-person arms and guns with high-resolution PBR textures. Ours uses the third-person soldier's arms and procedural guns.
2. **Composition and pose (about a quarter).** The reference pose is authored for the screen:
   - the gun is canted;
   - the support glove holds the handguard overhand from its top-left, with its back toward the camera;
   - the forearm is a long diagonal from the lower left.

   Ours was derived physically from one set of shoulders, one support frame and one placement shared by every long gun. There was no per-weapon data and no way to tune it without an edit-compile-capture loop.
3. **Motion (about a tenth).** These layers were missing:
   - strafe lean;
   - lowering the gun at a wall;
   - one shared ADS curve: the gun moved linearly while the FOV eased;
   - the bolt and pump cycle. `ProceduralViewModel.ConsumeEvents`, the product's per-frame path, never advanced it, so the M24, MTAC-338 and M870 never visibly cycled.
4. **Lighting and post.**

Owner decisions:
- a full rework: authored poses and motion first, then licensed first-person arms, then licensed first-person guns, starting with an AK pilot;
- CC0 and CC-BY art is allowed.

This ADR is the first phase, code and content only. Licensed arms and guns follow in their own ADRs.

**Decision (presentation and content; no gameplay change).**
- **Authored view pose (`FirstPersonViewPose`, content `visual.viewPose`).** Each weapon definition may author its first-person pose. The pose sets:
  - the support grip: wrap direction (`Under` or `Over`), roll around the bore, finger lean toward the muzzle, a slide along the bore, and optionally the handguard radius the palm rests on (0 keeps the measured radius);
  - the camera-local shoulders and elbow poles of both arms.

  Absent keys keep the ADR-142 values. `Tools/generate_weapon_catalog.py` validates the block and emits it into `WeaponVisualProfiles.g.cs` only when authored, so other rows stay byte-identical. The weapon's own hip placement and cant stay in `nearFieldHipBias` and `hipRotationDegrees`. `ProductActorPresentation.PoseFirstPersonArms` takes the shoulders, poles and support frame from the pose. IK only reaches these targets, and finger curls still come from `AuthoredHandGrip`.
- **Reference-style poses** (chosen from rendered sweeps, kept under `Artifacts/visual-design/adr-143-sweeps/`):
  - **Every loadout long gun** (AK-47, AK-102, M4A1, M16, Mk16, Mk14, M870, M24, MTAC-338):
    - **Gun:** canted 12° at the hip (`hipRotationDegrees` (0, −12, −12)) at the ADR-142 placement.
    - **Support hand:** overhand from the handguard's top-left. The back of the hand is rolled 145° and faces up-left toward the eye, and the fingers wrap over the top and lean 15° toward the muzzle. The hand slides 4–7 cm toward the receiver where the handguard allows (AK-102 +2 cm, M870 0).
    - **Support shoulder:** at (−0.32, −0.44, −0.01), so the forearm is a long diagonal from the lower-left corner.
    - **Trigger shoulder:** lower and further out, at (0.36, −0.50, −0.05), so its sleeve leaves the lower-right edge.
    - **AK-102:** its handguard measures 56 mm in radius at the grip point (against 32 mm on the AK-47), which floated the overhand palm, so it authors a 30 mm radius.
  - **G17 and Golden Eagle:**
    - **Shoulders and elbow poles:** low, so both forearms rise from the bottom edge.
    - **Gun:** sits 2 cm lower and further right, at (0.07, −0.06, 0.12), with an 8° cant (−3, −6, −8). The change from ADR-142 is small.
- **Pose tooling (Editor).**
  - `ShooterViewPoseStage`: the `CaptureHandling` first-person setup as a reusable stage.
  - `ShooterViewPoseSweep.Capture` (`-shooterPoseSweep <file>`): renders many candidate poses in one Editor session from a line format (`name weapon key=value … views=view,right,under,grip,ads,fov100`) and logs the wrist and grip metrics.
  - **Shooter > View Pose Editor:** a window that applies changes live through `ProductActorPresentation.ViewTuningOverride` (null in the product). It saves through `Tools/set_weapon_view_pose.py`, which edits the definition text in place and regenerates the catalogs.
  - The ADR-142 placement review hook (`LongGunHipReviewOffset`) is removed.
- **Motion (`FirstPersonLocomotionPose`).**
  - **Strafe lean:** camera-relative sideways speed rolls the gun up to 3.5° and shifts it 6 mm. The speed is smoothed and full at 5 m/s, and halved in the air.
  - **Wall lowering:** a ray from the eye against map collision (layer 8, 0.8 m) lowers the gun when geometry is closer than 0.75 m, fully at 0.35 m: muzzle 28° down and 8° in, 5 cm down and 7 cm back.
  - **ADS fade:** both layers fade out in ADS and respect reduced motion. Lowering never blocks ADS or fire; authority is unchanged.
- **One ADS ease.** The gun's travel to the sight, its hip-rotation fade and the view-model projection's blend use the FOV's smoothstep (`AdsOpticVisual.OpticStrength`). The three no longer drift apart mid-transition, and the sight still ends exactly on the ray.
- **Bolt and pump fix.** `ConsumeEvents` advances the bolt cycle every frame, guarded by `FirstPersonChoreographyTests.BoltAndPumpCycleOnTheProductEventPath`.
- **Not done here.** There is no ADS breathing sway: rotating the gun at ADS would move the sight off the camera ray, against the ADS-truth rule. Movement-acceleration lag is not added either; the look and landing springs already exist.

**Measured (editor, `FirstPersonHandVisibilityTests`, 640 × 360, through the real render path).**
- **Long-gun support hand:** 0.43–0.60 % of the view (AK 0.60, M4A1 0.49, Mk14 0.43, M870 0.51); ADR-142 was 0.28–0.36 %.
- **Support-hand back:** faces the eye with a cosine of 0.14–0.19 to the eye direction; ADR-142's palm-up grip faced away.
- **Trigger hands:** 2.6–2.8 % on long guns, 0.73–0.75 % on sidearms.
- **Sidearm support hands:** 0.51–0.53 %.

The test now fails below 0.38 % (long-gun support) or below a facing of 0.1. The pistol and trigger floors are unchanged.

**Tests.**
- `FirstPersonViewPoseTests` covers:
  - frame orthonormality, roll and wrap directions;
  - defaults and range checks;
  - the authored long-gun and pistol rows;
  - strafe lean and wall lowering.
- `test_set_weapon_view_pose.py` covers the definition edit tool.
- `FirstPersonHandVisibilityTests` also fails when a long gun's support hand turns its back away from the eye.

**Consequences.**
- Composition is authored data per weapon, tuned live in the editor instead of by recompiling. Long guns hold the handguard overhand like the reference.
- The change on screen is real but modest: the AAA gap is mostly the art.
- The art gap (flat-shaded third-person arms, procedural gun surfaces) remains. It is the next phases: licensed first-person arms, then a licensed AK pilot (first person only).
- Pending: a real-client recording (`Tools/Record-ViewModel.ps1`); owner review in play; not in an installer.

Rollback: remove the `viewPose` blocks and restore `hipRotationDegrees` (0, −12, −5) on the long guns and the sidearm placement (0.05, −0.04, 0.11) / (−3, −6, −4); revert the strafe and wall terms and the ADS ease.

Regression tests: `FirstPersonViewPoseTests`, `FirstPersonChoreographyTests.BoltAndPumpCycleOnTheProductEventPath`, `FirstPersonHandVisibilityTests` (support back facing), `Tools/test_set_weapon_view_pose.py`. Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-143-authored-first-person-poses--2026-12-02).

## ADR-144 — Accepted: licensed first-person arms (glove and sleeve) through a code-owned GLB importer

Date 2026-12-02. **Context.** ADR-143 closed part of the composition gap to the owner's AAA reference. The larger gap remained the art: the first-person arms were cut from the third-person Quaternius soldier, low-poly and flat-shaded. The owner chose licensed first-person arms, with CC-BY allowed.

Eight Sketchfab candidates were reviewed:
- "FREE [FPS Arms] GameReady – RIGGED" (BAMEN, CC-BY, FBX): bare forearms and fingerless gloves, no sleeves.
- "Hand With Gloves" (JUST, CC-BY 4.0): a tactical sleeve and a full hard-knuckle glove with a rigged arm skeleton, closer to the reference. It is offered only as .blend (the original) or as Sketchfab's converted glTF/GLB.

There is no Blender in the toolchain and no glTF package (pinned toolchain), and ADR-124 accepted only FBX/PNG/JPG/HDR. The owner chose JUST's arms through our own GLB import.

**Decision (presentation and the art track).**
- **Pack.** `just-hand-with-gloves`: the unchanged 2K GLB from Sketchfab (`hand_with_gloves.glb`, sha256 `77042c51…`, 8.6 MB), pinned in `Tools/art-sources.json` with its CC-BY attribution. It sits under `Art/Soldiers/just-hand-with-gloves/Resources/SoldierArt/FirstPersonArms/`. The release `LICENSES.txt` lists it from the manifest.
- **The art track accepts `.glb`.** These now include `.glb`:
  - `Update-ArtSources.ps1`;
  - the `Test-SourceProvenance.ps1` file pattern;
  - the player build's art guard (`ShooterBuild`, which also names `.gltf`);
  - `FoundationEditorTests`.

  Only pinned files pass.
- **`GlbArtImporter` (Editor `ScriptedImporter`, version 2).** It reads the binary glTF as data, only under `Assets/Shooter/Art/`:
  - the node tree becomes GameObjects;
  - skinned meshes become `SkinnedMeshRenderer`s with their joints, inverse bind matrices and normalised weights sorted heaviest first;
  - materials become `Shooter/MapSurface`: base colour and normal maps, metallic and roughness factors (scaled by the mean of the flat metallic-roughness image), double-sided;
  - embedded images become BC7 textures in the `EnvironmentArt` mipmap limit group, so Low streams 512 px.

  glTF is right-handed: X is mirrored (positions, normals, rotations, bind matrices as S·M·S), the winding is reversed, V is flipped and tangents are recomputed. Camera nodes and unskinned meshes (the pack's preview crosshair) are skipped. Sparse accessors, required extensions and external buffers are refused.
- **The licensed skin rides the existing rig (`AuthoredSoldierBody.AdoptFirstPersonSkin`).** The body's first-person rig (ADR-129/142/143) stays the driver, so grips, IK, finger curls, the hand measurement and the review metrics are unchanged.
  - **Matching:** the skin is instanced under the body and scaled to the driver's arm length. Its upper arm, forearm, hand and each digit's joints are matched by name.
  - **Offsets:** both skeletons are put in one semantic T-pose (arms along ±X, palm down by the little-to-index knuckle line, fingers straight, thumb forward and out) to record a rotation offset per bone.
  - **Each pose:** every skin bone takes the driver's position and the driver's rotation times its offset. The skin hand takes the driver's hand scale and the palm-depth offset measured in that T-pose, so the padded glove palm rests where the driver palm was solved.
  - **Mesh cut:** the meshes are cut per side: forearm, hand and the whole upper arm, so the sleeve runs on past the lens. Anything over 10 % weighted to the shoulders or body is dropped.
  - **What it replaces:** the body's own arm cut is hidden but kept for the driver's grip measurement. `ProductActorPresentation` loads the skin from Resources and fails loudly if it is missing (no fallback).
- **Support thumb (`viewPose.supportThumbOpenDegrees`).** The support thumb's opening is authored, default 135, the ADR-129 spread for the palm-up grip. Loadout long guns author 0: in the ADR-143 overhand grip the old spread stood the thumb up, and 0 lays it forward along the handguard.

**Measured (editor, 640 × 360, `FirstPersonHandVisibilityTests`).**
- **Visible support hand:** 1.5–2.3 % of the view on long guns (ADR-143: 0.43–0.60 %) and 1.1 % on sidearms.
- **Trigger hands:** 6.1–6.6 % on long guns, 2.0–2.4 % on sidearms.
- **Test floors:** raised to 1.2 % (long-gun support), 0.8 % (sidearm support) and 1.5 % (trigger).
- **Support-hand back facing the eye:** unchanged (0.14–0.19).
- **Driver palm on the handguard:** within ±1 cm, as before.
- **Drawn glove palm:** sinks up to about 2 cm at the padded palm and cuff (test bound −2.5 to +1 cm).

**Tests.**
- `GlbArtImporterTests`:
  - glove and sleeve imported, preview meshes and camera skipped;
  - 61 joints, normalised weights, `MapSurface` with normal maps, BC7 in the mipmap limit group;
  - bind-pose bone lengths equal the scene-pose lengths;
  - JSON parsing and refusals;
  - the X mirror.
- `FirstPersonHandVisibilityTests` requires the skin.
- `FirstPersonHandlingTests` bounds the glove palm.

**Not changed.** Third-person soldiers, weapons and their sockets, ADS alignment and the view-model projection. The sleeve keeps the pack's charcoal cloth: there is no team tint in first person.

**Consequences.**
- The first-person hands are a detailed hard-knuckle glove with a cloth sleeve, with PBR normals at 2K (glove) and 1K (sleeve).
- About 19.7k triangles for both arms, against roughly 6k for the old cut.
- About 1.4 MB more VRAM on Low, after the 512 px mip limit (four BC7 maps).
- Pending:
  - a GPU-time check on the reference laptop at Low;
  - a real-client recording;
  - owner review in play;
  - the AK pilot (licensed first-person gun), which is the next phase.

Rollback: remove the `AdoptFirstPersonSkin` call. The body's own arm cut draws again.

Regression tests: `GlbArtImporterTests`, `FirstPersonHandVisibilityTests`, `FirstPersonHandlingTests`. Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-144-licensed-first-person-arms--2026-12-02).

## ADR-145 — Accepted: licensed first-person AK pilot: an animated weapon pack drives the view model

Date 2026-12-02. **Context.** With ADR-143 poses and ADR-144 licensed arms, the owner still judged our first-person view "puppet-like". The motion is procedural key tables and IK, and the guns are procedural meshes. The owner pointed out that the support elbow reads too long and unnatural, and downloaded three CC-BY animated first-person packs to reuse for hands and weapons. All three were reviewed as data:
- **"AKM reload animation"** (Vlasov Daniil): only a reload clip, and no credits for its parts.
- **"M4 – FPS Weapon Animations Pack (v.1)"** (BarcodeGames): draw, fire, holster, idle, reload and empty reload, with clean provenance.
- **"FPS Character Animation Pack Ak-47"** (Cristian David Duque Camacho, DuqueCD7): a Blender Rigify first-person character holding an AK-47, with 11 clips (idle, aimed idle, fire, aimed fire, equip, hold, reload, walk, aimed walk, run, neutral pose). The rig is Rigify, not Epic's UE5 mannequin, despite its "RIG_UE5" name.

The owner chose the DuqueCD7 pack for the AK pilot.

**Decision (first person only; presentation and the art track).**
- **Pack.** `duquecd7-fps-ak47`, unchanged files from the source zip inside the Sketchfab download, pinned in `Tools/art-sources.json` with the CC-BY attribution:
  - the rig FBX;
  - the 11 clip FBX files;
  - the gun's two 4K texture sets.

  The pack's body, shirt and glove textures are not imported. **Provenance gap:** the author says the pack uses free Sketchfab elements without naming them, so the gun mesh's upstream credit is unresolved and must be traced before any release.
- **`WeaponArtPostprocessor`** (code-owned import under `Art/Weapons/`):
  - Generic rigs, readable, no cameras or lights;
  - each clip named after its file, held states looping;
  - textures at most 2048 px in the `EnvironmentArt` mipmap limit group;
  - each roughness map becomes the packed Lit mask (metal from the set's metallic map, resampled), as ADR-139 does.
- **`LicensedWeaponRig`** instances the pack and draws only the gun: material slots without a pinned texture set (the pack's body) are stripped from the meshes, and kept slots get `MapSurface` materials.
- **`LicensedViewModel`** plays the pack's clips through a hand-evaluated Playables mixer:
  - idle, walk and run by speed;
  - hip or aimed by the ADS blend;
  - reload and equip time-scaled to the game's own progress (the 150-tick AK reload plays the 4.6 s clip);
  - the fire clip restarted on each local shot.
  - **Camera lock:** the pack's camera bone is locked to the game camera every frame, so authored camera motion becomes gun motion against a steady eye.
  - **Cosmetic layers on top:** look lag, wall lowering, landing and the recoil spring are applied, with the procedural sprint carry removed because the pack has its own run.
  - **Hip framing:** a small hip offset (2 cm right, 5 cm up, 5 cm closer; −3° pitch, −9° yaw, −6° cant).
  - **ADS correction:** the pack's camera bone is not on the sight line. At load, the bore and the front-sight post are measured from the gun mesh in the aimed clip, and a camera-local turn and shift lay the bore along the view with the post on it, applied by the ADS blend.
  - **Muzzle:** measured from the gun mesh too; muzzle effects use it.
- **Arms.** JUST's glove and sleeve (ADR-144) ride the pack's Rigify arm bones through `FirstPersonSkinFollower`, now shared with the IK path. The pack's authored arms replace IK for this gun, so the elbows are the animator's. The skin's upper arm is drawn from halfway out: the pack's shoulders sit beside the eye.
- **View-model framing FOV.** The pack was authored for a narrower first-person view, so while it shows the view-model projection frames it at 62° instead of 80° (`ViewModelProjection.SetModelFieldOfView`). The gun reads larger, the sleeves leave the frame, and the world FOV and ADS are unchanged.
- **Scope.** Only `weapons/ak47` in first person (`ProductActorPresentation.UseLicensedViewModels`, on in the product). The procedural AK and the IK arms keep running underneath, hidden, so sockets, metrics and the third-person, Low-LOD, icon and dropped-weapon paths are unchanged.

**Tests.**
- `LicensedViewModelTests` covers:
  - the pilot drawing with the view-model flag;
  - the IK arms and procedural gun hidden;
  - the framing FOV set and restored;
  - the muzzle ahead of the eye;
  - the aimed muzzle within 6° of the view axis;
  - the reload clip moving the magazine more than 5 cm off the gun;
  - another gun handing back to the IK path;
  - teardown releasing the pilot.
- The IK-path tests (`FirstPersonHandVisibilityTests`, `FirstPersonHandlingTests`) turn the pilot off.

**Not done here.**
- **Brass, bolt and magazine part split:** not needed; the pack animates its own bolt and magazine.
- **Grip measurement:** the support-hand metrics do not apply to the pilot, whose hands are authored.
- **Thumb:** the support thumb stands up over the handguard. That is the pack's pose, not yet adjusted.
- **Other weapons:** the M4 pack and the other guns are the next steps; IK elbow retuning for the remaining guns is pending.

**Consequences.**
- The AK reads like an authored first-person weapon: PBR gun, natural elbows, real reload, draw and run.
- The pack adds about 23 MB of pinned source.
- Pending:
  - the upstream credit of the pack's gun mesh;
  - a real-client recording;
  - owner review in play;
  - GPU time on the reference laptop at Low;
  - not in an installer.

Rollback: `ProductActorPresentation.UseLicensedViewModels = false` (the AK returns to the procedural gun and IK arms).

Regression tests: `LicensedViewModelTests`, `FirstPersonHandVisibilityTests`, `FirstPersonHandlingTests`. Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-145-licensed-ak-pilot--2026-12-02).

## ADR-146 — Accepted: bent first-person support elbows: an authored elbow limit and low, forward support shoulders

Date 2026-12-02. **Context.** The owner: the support elbow "looks incorrect — too long and angle is strange and not natural". A new review metric (inner elbow angle, `AuthoredSoldierBody.ArmElbowDegrees`) found the cause. The support elbow measured **152° on every gun, for every shoulder position tried**. When the grip is beyond the arm's reach from its authored shoulder, `PoseFirstPersonArm` drew the shoulder toward the hand to 97 % of full reach (ADR-129). Every support grip is beyond reach, so every support arm was locked nearly straight, and moving the shoulder only moved where the straight arm came from. Bending the elbow alone, by drawing the shoulder further in, pulled the upper arm's end into view as a stump.

**Decision (presentation and weapon content).**
- **Elbow limit (`viewPose.supportElbowDegrees`, `triggerElbowDegrees`).** The most open each elbow may be. Out of reach, the shoulder is drawn toward the hand only until the elbow bends that much (law of cosines on the two segment lengths). The default stays 152, the old behaviour, for unauthored rows and pistols.
- **Long guns** (AK-47 IK fallback, AK-102, M4A1, M16, Mk16, Mk14, M870, M24, MTAC-338):
  - support elbow at most 122°;
  - support shoulder low and forward at camera-local (−0.14, −0.60, 0.30), below the view;
  - elbow pole (−0.5, −0.8, 0.5).

  The support arm now rises from the bottom edge, bends at an elbow visible low-left, and the forearm angles up to the handguard. No sleeve end is in view. Trigger arms were already bent (117–131°) and are unchanged.
- **Tooling.** The pose sweep logs both elbow angles and the support elbow's camera-local position. The View Pose Editor has elbow sliders, and the sweep takes `sElbow=`/`tElbow=`.

**Measured** (pose sweeps, `Artifacts/visual-design/adr-146-elbows/`):
- support elbows: ADR-145 152° on every long gun; ADR-146 118–122°;
- support elbow position: about 13 cm left, 24 cm below and 50 cm ahead of the eye.

**Tests.**
- `FirstPersonHandVisibilityTests` fails if a long gun's support elbow opens past 130°.
- `FirstPersonViewPoseTests` requires every loadout long gun's support shoulder to sit below the view with the elbow at 130° or less, and checks the elbow range.

**Not changed.** Pistols, where both arms reach forward by design. The licensed AK pilot, whose elbows are authored in its clips (ADR-145).

Rollback: remove `supportElbowDegrees` and restore the ADR-143 support shoulder (−0.32, −0.44, −0.01) and pole (−0.7, −0.55, 0.15) on the long guns.

Regression tests: `FirstPersonHandVisibilityTests`, `FirstPersonViewPoseTests`. Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-146-bent-support-elbows--2026-12-02).

## ADR-147 — Accepted: licensed first-person M4A1 and per-pack view models

Date 2026-12-02. **Context.** After the AK pilot (ADR-145) and the elbow fix (ADR-146), the owner asked for the M4 pack next: BarcodeGames' CC-BY "M4 – FPS Weapon Animations Pack (v.1)". It has clean provenance and no third-party parts. It differs from the AK pack:
- **File layout:** one FBX with six takes (Idle, Fire, Reload, Reload_Empty, Draw, Holster) rather than one file per clip.
- **Rig:** Mixamo-style arm bones and a `FPS_Camera` bone; the gun is rigid parts parented to joints rather than skinned meshes.
- **Textures:** colour and normal maps only.
- **Missing roles:** no walk, run or aimed clips. Its idle is a shouldered aim: gun centred under the eye, trigger forearm under the stock a few centimetres below the eye.

**Decision (first person only; presentation and the art track).**
- **Pack.** `barcodegames-m4-fps`: `M4.fbx` with the M4 and 5.56 cartridge colour and normal maps, unchanged, pinned with the CC-BY attribution. The pack's glove and hand textures are not imported.
- **Per-pack descriptors (`LicensedViewPack`).** The pilot code is no longer AK-specific. Each pack names:
  - its weapon, resource and model;
  - the clip for each role (idle, walk, run, aimed idle and walk, fire, aimed fire, reload, empty reload, equip);
  - its camera, weapon and magazine bones;
  - its arm bone names;
  - its material textures (the AK uses the `_albedo|normal|roughness` convention; the M4 a slot map with metal and smoothness factors);
  - its framing.

  **Missing roles** fall back (walk and run → idle, aimed → hip, aimed fire → fire, empty reload → reload), and a pack without a run keeps the procedural sprint carry.

  `ProductActorPresentation` keeps one licensed view model per weapon, and `LicensedViewModel.Supports` covers `weapons/ak47` and `weapons/m4a1`.
- **Importer.** `WeaponArtPostprocessor` v2 keeps take names for multi-take files and reads `_D`/`_N` colour and normal maps.
- **Measurement.** Muzzle and front-sight measurement includes rigid parts, not only skinned meshes.
- **Empty reload.** An empty magazine plays the pack's empty reload.
- **M4 framing:**
  - **hip offset** 12 cm right, 5 cm down and 2 cm forward, with −2° pitch, −10° yaw and −8° cant (low-right, side-on);
  - **eye relief at ADS** of 6 cm;
  - **upper arms** drawn only near the elbow;
  - **trigger arm** hidden once aiming passes 60 %, because JUST's sleeve, bulkier than the pack's own arm, would reach the lens at the cheek weld.
- **View-model projection at ADS** (both packs, `ViewModelProjection.KeepsDollyAtAds`). While a licensed pack shows, the dolly stays on at ADS instead of blending to the identity. It scales about the view axis, so the sight stays centred, and parts at the lens draw smaller and further instead of being cut by the near plane.

**Tests.** `LicensedViewModelTests` runs for both packs:
- the licensed gun draws with the view-model flag, and the procedural gun and IK arms are hidden;
- the framing FOV and the ADS dolly are set, and are restored when handing back to the Mk14;
- the muzzle sits ahead of the eye;
- the aimed muzzle is within 8° of the view axis;
- the M4's trigger arm hides at the cheek weld;
- the reload moves the magazine bone more than 5 cm.

**Consequences.**
- The two most-used loadout rifles play authored first-person animation on PBR guns.
- Other guns keep the procedural meshes with the ADR-146 IK.
- Pending:
  - the AK pack's gun-mesh credit (ADR-145);
  - a real-client recording;
  - owner review in play;
  - GPU time at Low;
  - not in an installer.

**In-player verification (same day, `Tools/Record-ViewModel.ps1`).** The first real-client recording found three faults the editor renders could not:
1. **ADS off the sight line in the player.** The camera-bone, bore and front-sight measurements posed the rig with `AnimationClip.SampleAnimation`, which does not pose these clips in a player build, so the player measured the bind pose. The measurements now pose the rig through the same hand-evaluated Playables graph that plays the clips. The recording after the fix shows the AK and M4 sights on the crosshair.
2. **Gun lost during reload at a wall.** The game's wall lowering (28° down, 5 cm down, 7 cm back) stacked on the reload clip's own motion. A licensed view model now takes the lowering back out while a reload or equip clip plays. The recording after the fix shows the AK reload in view at the wall.
3. **Gun lost when idle or sprinting at a wall.** The lowering was tuned for the procedural guns. A licensed gun sits lower and magnified, so it keeps only half (`LicensedViewModel.WallLoweringRemoved` 0.5). This last change passed EditMode, the build and the map-load smoke, but is **not yet seen in the player**.

Recordings: `Artifacts/visual-design/adr-147-m4-pilot/client-ak47` (before the fixes), `client-ak47-2` and `client-m4a1` (measurement fix), `client-ak47-3` (wall-during-action fix). The bot run sprints the player into a wall, so later steps face it.

Rollback: remove `LicensedViewPack.M4a1` from `LicensedViewPack.All` (the M4A1 returns to the procedural gun and IK).

Regression tests: `LicensedViewModelTests`. Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-147-licensed-m4a1--2026-12-02).

## ADR-148 — Accepted: licensed first-person G17 from DuqueCD7's pistol pack

Date 2026-12-02. **Context.** The owner judged the first-person pistols and knife "terrible" and downloaded two more packs: DuqueCD7's CC-BY "FPS Character Animation Pack Pistol" and JUST's "Animated Knife". The owner chose the G17 for the pistol pack, and named a Sketchfab "Hitman Golden Desert Eagle" for the Golden Eagle. Intake findings:
- **Pistol pack.** Same author, rig and file layout as the AK pack (ADR-145): `RIG_UE5_Comando.fbx`, 11 clip files (idle, walk, run, aimed idle and walk, fire, aimed fire, reload, equip, holster, hold), and a hammer-fired steel pistol with 2K colour, normal, roughness and metallic maps. No brand markings were seen. As with the AK pack, the author credits unnamed "free elements" from Sketchfab.
- **Knife pack: rejected.** Its arm is ripped from a commercial game: a Devil May Cry 5 mesh name and Capcom texture names. Nothing from it is imported; the knife stays procedural.
- **Golden Desert Eagle: refused.** Its page says the model is from Hitman: Blood Money with textures from Hitman: Contracts, and it is tagged as ripped. It is also a static model with no animation. The Golden Eagle stays procedural until a legitimate pack is found.
- **JUST's arms (ADR-144).** The knife finding raises doubt about the same uploader's glove and sleeve. The owner chose to keep them and accept the risk.

**Decision (first person only; presentation and the art track).**
- **Pack.** `duquecd7-fps-pistol`: the rig, the 11 clips and the pistol maps, unchanged, pinned with the CC-BY attribution. The pack's body, shirt and glove textures are not imported.
- **Importer.** `WeaponArtPostprocessor` v3 strips the `RIG_UE5_Comando_` prefix from clip names and reads the `Color|Normal|Roughness|Metallic.png` map convention.
- **Descriptor `LicensedViewPack.G17`.**
  - The aimed-idle and aimed-walk clips take the ADS role; there is no empty reload, so that role falls back to the reload.
  - **Eye.** The rig has no eye bone. Its `CB-Head` is a control parked about a metre ahead of the gun, facing back, so a camera locked to it looked at the character from the front with the gun pointing at the lens. The Rigify head joint `DEF-spine.006` (at the neck) is the camera bone instead.
  - **Hip.** The rig comes 36 cm back toward the eye and sits low right: (12, 6, −36) cm with (−8, −6, −10)° pitch, yaw and cant, at a 56° framing FOV.
  - **ADS.** The measured sight correction centres the sights; the sights come a further 46 cm closer.
  - **Action offset** (`LicensedViewPack.ActionOffset`, new). While the reload or equip clip plays, the rig steps back out by (−6, −12, +42) cm, blended by the action weight. That clip lifts the gun to the face, which at the closer framing reached the lens.
- `LicensedViewModel.Supports` now covers `weapons/g17`; the Golden Eagle and every other gun keep the procedural meshes and IK.

**Tests.** `LicensedViewModelTests` adds the G17 on the sidearm slot, with the same checks as the rifles:
- licensed gun and arms drawn with the view-model flag; procedural gun and IK arms hidden;
- framing FOV and ADS dolly set, then restored when handing back to the Mk14;
- muzzle ahead of the eye; aimed muzzle within 8° of the view axis;
- the reload moves the magazine bone.

**Consequences.**
- The G17 plays authored first-person animation on a PBR pistol. Its look is a hammer-fired steel pistol rather than a polymer Glock; the HUD and name are unchanged.
- The knife and the Golden Eagle stay procedural.
- Pending:
  - the pistol mesh's upstream credit, before any release;
  - a real-client recording;
  - owner review in play;
  - GPU time at Low;
  - not in an installer.

**In-player verification (same day, `Tools/Record-ViewModel.ps1`, the armory sidearm set to the G17 and restored).**
- Hip, ADS, walk, fire and the empty reload read as in the editor.
- The pack's run clip carried the pistol below the frame while sprinting, even in the open. The G17 now drops that clip and keeps the procedural sprint carry, as the M4 does.

Rollback: remove `LicensedViewPack.G17` from `LicensedViewPack.All` (the G17 returns to the procedural gun and IK).

Regression tests: `LicensedViewModelTests`. Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-148-licensed-g17--2026-12-02).

## ADR-149 — Accepted: licensed first-person knife from DJMaesen's animated knife

Date 2026-12-02. **Context.** JUST's knife pack was rejected as a game rip (ADR-148). The owner then offered `knife-animated.zip`: DJMaesen's CC-BY 4.0 "knife Animated" on Sketchfab.
- **Provenance.** The FBX was authored in Cinema 4D R19 on 2020-01-18, with texture paths in the author's own project. Its bone and material names are generic, its 2K maps are the author's own bakes, and it carries no brand marks. That creation date rules out the author's earlier (May 2019) "knife animated" upload.
- **Content.** Bare-skin arms with fingerless gloves, a wood-handled fixed-blade knife, and one 5.1 s take holding an idle, four cuts and a dip below the view.

**Decision (first person only; presentation and the art track).**
- **Pack.** `djmaesen-knife`: the FBX (renamed `knife-arms.fbx`, content unchanged) and the knife's colour, normal, roughness and metallic maps, pinned with the CC-BY attribution. The pack's arm textures and AO maps are not imported: JUST's arms (ADR-144) ride its arm bones, as on the other packs.
- **Take split at import** (`WeaponArtPostprocessor.Splits`, v4). The frames were measured from a per-frame trace of the knife and wrist bones at 30 fps:
  - Idle 0–42;
  - Slash1 42–66, a diagonal cut;
  - Flick 66–87;
  - Slash2 87–112;
  - Slash3 112–138, a horizontal cut;
  - Draw 143–153, rising from the dip into the hold.
- **Descriptor `LicensedViewPack.Knife`.**
  - The rig's `root` is the eye; the weapon bone is `knife`.
  - Hip fire plays Slash1, and every other swing plays Slash3 (`WithAlternateFire`, new).
  - The draw plays Draw. The knife never reloads, so the reload role names the idle.
  - The pack is marked `WithoutAds` (new): aiming keeps the hold, with no ADS blend or sight correction.
  - **Framing.** The root sits at shoulder depth, so the rig drops 10 cm and turns 6° in, at a 56° framing FOV, with only the elbow end (the last 20 %) of the upper arms drawn.
- **Blade trail.** The ADR-111 blade trail now follows the licensed knife: from its measured tip back a third of the way to the grip bone.
- `ShooterViewPoseStage` shows the knife on its slot (2) and gains swing views (`cut1a|b`, `cut2a|b`). The weapon-art capture steps long takes every 0.25 s and logs bones and a motion trace.

**Tests.** `LicensedViewModelTests.LicensedKnifeKeepsItsHoldWhenAimingAndAlternatesTwoCuts`:
- the licensed knife and arms draw, and the procedural knife and IK arms are hidden;
- aiming leaves the knife within 1 cm of its hold;
- two consecutive swings each move the knife more than 10 cm, and to different places;
- the Mk14 hands back to the IK path.

**Consequences.**
- The knife plays authored first-person cuts on a PBR blade.
- Third person keeps the procedural knife and the ADR-111 overlay.
- Of the owner's weapons, only the Golden Eagle and the IK-driven long guns stay procedural in first person.
- The swing clips run longer than the 0.4 s melee interval, so rapid swings cut each recovery short.
- Pending:
  - a real-client recording;
  - owner review in play;
  - GPU time at Low;
  - not in an installer.

Rollback: remove `LicensedViewPack.Knife` from `LicensedViewPack.All` (the knife returns to the procedural blade and ADR-111 motion).

Regression tests: `LicensedViewModelTests`. Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-149-licensed-knife--2026-12-02).

## ADR-150 — Accepted: aimed sight lines, licensed weapons as data and weapon skins

Date 2026-12-03. **Context.** The owner reviewed 0.3.31 in play. The first-person hands, and the licensed AK-47 and G17 at the hip, were good. Three defects remained:
- **Aiming.** The AK-47 and G17 sights were missing or misaligned, and the M4A1 was badly off at ADS. The ADR-145/147 view guessed the sight line: the bore from the rest pose, and the "front sight" as the highest vertex near the muzzle. On the M4 that missed the front post, so the eye sat on the bore at the buffer tube. On the 18 cm G17 it picked the rear sight. ADR-107 mounted sights were never drawn on a licensed gun, because the sight mesh was a child of the hidden procedural gun.
- **Grenade.** The grenade had no hands. A licensed pack hides both IK arms, and the IK path turned only the support arm back on. After any licensed weapon, the trigger hand stayed hidden on every IK weapon. The grenade's support hand is hidden until the pin pull, so it showed no hands at all.
- **Golden Eagle.** Its "new textures" were never applied. The only offered set came from the Hitman rip that ADR-148 refused, and no licensed Golden Eagle exists. The M4's finish also read off-colour: the pack ships no gloss map, so metallic .55 on a near-black albedo mirrored the sky.

The owner asked for code that keeps the current hands on every weapon, makes weapon textures easy to change, and makes new weapons easy to add.

**Decision (presentation, content data and the art track).**
- **Hands.** The IK path owns both arms' visibility every frame (`PoseFirstPersonArms` shows the trigger arm). JUST's arms (ADR-144) stay the only first-person hands: a licensed pack names only its arm-bone convention (`rigify`, `mixamo`, `c4d-arms`), which the sleeves ride.
- **Authored sight lines.** Each licensed gun carries its iron sight line in the weapon bone's frame: the rear notch or aperture centre and the front post tip, read off a vertex survey of the pack (`ShooterLicensedSightSurvey`). ADS turns rear-to-front onto the view and puts the rear point on the camera ray, at an authored eye relief (AK .30 m, M4 .09 m, G17 .25 m). The muzzle measurement now serves only flash and tracers.
- **Mounted sights on licensed guns.** A licensed rifle names the bone-frame point that takes the procedural rail's centre top. The same packaged ADR-107 collimator and scopes mount there, and ADS aims through the sight's own eye at .14 m. The procedural rail is recovered from the public collimator eye (`ProductActorPresentation.ProceduralRail`); a reflection test pins it to the locked generator's `MountRail`. The M4's rear aperture folds away (its triangles are dropped) while a sight is mounted.
- **Licensed weapons as data.** The pack table leaves C#. A weapon definition's optional `visual.licensedView` block holds:
  - the pack: resource, model, clip folder, arm rig and bones;
  - the clips per role, and any alternate fire clip;
  - the drawn material slots and their pinned textures;
  - the framing;
  - the sight line and eye relief, the rail, and the fold box.

  `Tools/generate_weapon_catalog.py` validates the block and emits `LicensedViewDefinitions.g.cs`, pure data in `Presentation.Model`. It checks that the named folder, model and textures are pinned, that guns have a sight line, and that a rail is present exactly when the gun allows a mounted sight. `LicensedViewPack` is now a Unity adapter over the generated row. Every listed slot must exist and every named texture must load, or loading throws.
  - **Adding a licensed weapon:** pin its files under `Art/Weapons/<pack>/` in `Tools/art-sources.json`, add the block, and run the generator.
  - **Changing a licensed gun's textures:** edit `licensedView.slots`.
- **Tuning tools.** The View Pose Editor gains a "Licensed pack" section with live fields for the framing, the sight points, eye relief and the rail, a view-axis crosshair, and an on-axis readout. Its save calls `Tools/set_weapon_view_pose.py --licensed`, which merges into the block, validates it with the generator, and puts the file back if the change is rejected. Pose sweeps accept `lrear=`, `lfront=`, `lrail=` and `lrelief=`.
- **Weapon skins.** `Content/WeaponSkins/<id>.skin.json` maps named palette slots to pinned texture sets: colour, OpenGL normal, and the roughness file imported as the packed Lit mask with metalness folded in. Each slot has its own tiling in metres, tint, smoothness and bump scale. A weapon's `visual.skin` names its skin. Weapons that share a packaged mesh must share its skin, so first and third person, every LOD and the magazine match. The generator emits `WeaponSkins.g.cs`. `WeaponPalette` replaces the skinned slots on that mesh only. Skinned palettes are built during the content load, and a missing file throws.
- **Golden Eagle (owner choice 2026-12-03).** Its gold plating (slot 6) wears ambientCG's CC0 "Metal048A" (clean smooth gold, 1K). The set is pinned as the art-track pack `ambientcg-weapon-metals` with its colour, OpenGL normal, roughness and metalness maps, tiled every 25 cm. The Hitman files stay unused (ADR-148).
- **M4 finish.** The M4 gun slot drops to metallic .15 and smoothness .35.
- **Aim sway (owner follow-up 2026-12-03).** The aimed clip's breathing sway left the sights 1–4 mm off the axis at rest, because the ADS correction was measured once, at the clip's start. The eye-from-weapon-bone transform is now sampled 64 times over the aimed clip's loop when the pack loads. At ADS the correction is recomputed every frame from the sample at the clip's current time, so the sights stay on the axis through the sway. Walking aimed blends back to the clip's start, so the aimed walk keeps its bob. Fire, reload and equip clips still move the gun, so recoil shows.
- **Screen muzzle overlay removed (owner follow-up 2026-12-03).** Each local shot drew ADR-056's screen overlay: two hard-edged white rectangles at 28% opacity for 0.09 s, over the middle of the screen. In play it read as a strange rectangle over the sights. The world flash, fire ball, smoke and muzzle light already carry the shot, so the overlay is gone. The "Shot" subtitle stays local-only, and Reduced flash still hides the world flash and light.
- **AK support hand (owner follow-up 2026-12-03).** The AK pack's aimed clip wraps the support hand over the handguard. From the eye, its middle knuckle sat 1.6 cm above the sight line at 41.5 cm (2.2°) and covered the front post. The optional `licensedView.framing.supportOffsetAtAds` moves the drawn support arm, shoulder to fingertips, at full ADS. It is given in the view frame (x right, y up, z forward; at most 8 cm per axis), because each pack's weapon bone has its own axes. It is blended in by the ADS weight, and the pack's own bones are untouched. The support arm is the one whose hand sits furthest along the sight line in the aimed clip. The AK takes `[0, -0.03, 0]`, which leaves its hand 2.1° below the line near the post. The M4 (−2.9°) and G17 (−9.8°) need none. The View Pose Editor edits and saves it, and sweeps accept `lsupport=`.
- **Spare magazine (owner follow-up 2026-12-03).** The M4 pack parks a second magazine (`Mag2`, the one its reload brings in) behind the gun, where side views showed it floating. The optional `licensedView.bones.spareMagazine` names that joint. Its renderers draw only while a reload clip plays (`forceRenderingOff` otherwise). It must be its own joint, and loading throws if nothing draws under it.

**Tests.**
- EditMode:
  - `LicensedViewModelTests`: at ADS the rear and front sights lie within 0.5 mm of the view axis at the authored eye relief, checked five times across the aimed clip's sway. No drawn hand's triangles rise within 0.5° of the sight line ahead of the rear sight and within 2° of the axis. The M4's spare magazine is hidden at rest and drawn during the reload; packs without one never draw it. A mounted collimator draws on the rail with the view-model bit, the eye is on its axis, and irons hide it again (the M4 unfolds). Every listed slot is drawn with exactly its textures, every named clip exists, and the recovered rail matches the generator. The IK trigger hand is visible on the Golden Eagle and the grenade after a licensed gun.
  - `WeaponSkinTests`: the Golden Eagle's slot 6 is Metal048A, its mask reads metal with smoothness about .91, other guns keep the factory palette, and every skin texture loads.
- Pure: `LicensedViewDefinitionTests` and `WeaponSkinTests` (xUnit), plus the generator and setter script tests.

**Consequences.**
- A licensed gun aims down its own sights, and the long guns take their mounted optics.
- New licensed weapons and texture changes are data and a generator run, with no C# edit.
- The procedural Golden Eagle keeps its geometry and wears a pinned PBR gold.
- Pending:
  - captures reviewed by the owner in play;
  - a real-client recording;
  - GPU time at Low;
  - not in an installer.

Rollback:
- **Sight lines:** revert `LicensedViewModel` to the measured bore line.
- **Licensed packs:** remove a weapon's `licensedView` block (that weapon returns to the procedural gun with IK arms).
- **Skins:** remove the Golden Eagle's `visual.skin` (back to the numeric gold tint).

Regression tests: `LicensedViewModelTests`, `WeaponSkinTests`, `LicensedViewDefinitionTests`, `Tools/test_generate_weapon_catalog.py`, `Tools/test_set_weapon_view_pose.py`. Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-150-sights-licensed-data-and-skins--2026-12-03).

## ADR-151 — Accepted: 0.3.31 play-log fixes: music decoded at load, shader warm-up, GPU attribution and stuck sites

Date 2026-12-03. **Context.** The owner played three 10v10 matches on the installed 0.3.31 client (Oil Depot, Old Town, Harbour; High, 1920×1080, reference laptop) and asked for every glitch in the log to be fixed. The log has no error or exception. It shows:
- **A 0.72 s freeze at the first match start and 0.19 s when the tension music starts.** Each follows a `SHOOTER_MUSIC_PLAY` line, and both cost the same 2.1 ms per second of music (345 s and 88.6 s tracks): runtime OGG clips come back `DecompressOnLoad` and decode on the main thread on the frame they first play. Only the first match after launch pays (clips stay resident). The 0.3.30 log has the same 0.71 s freeze.
- **First-sight hitches.** Harbour stalled 0.14 s and 0.20 s (a 200 ms GPU frame) 16 s in, as the first fight started; the first match stalled 0.1 s in its first two seconds. Nothing builds shader programs before play, so the first look at the Harbour water (its own shader, ADR-141) and the first muzzle-flash point light (it switches every lit material to its additional-lights variant) compile in a playing frame.
- **GPU-bound stretches the log cannot attribute.** Old Town had 12 s of 80–260 ms frames (GPU p95 143 ms against about 33 ms, main thread normal), and Harbour ran GPU-bound at 21–27 fps for most of the match (GPU p95 about 55 ms against about 30 ms on the other maps). Candidates are a magnified scope (a second scene render with the tier's MSAA, shadows and post), screen-filling grenade smoke, the burning-wreck plumes and the water, but the frame summary records none of them.
- **Stuck bots** (53, 57 and 19 stuck events; 7, 5 and 16 failed paths), with no record of where.

**Decision.**
- **Music decoded behind loading screens.** `UnityMusicOutput.Prepare(cue)` loads and decodes a cue ahead of use, one per frame. The menu theme is prepared when the music output is created (behind the boot loading screen). The match tracks and the three stingers are prepared at the end of the map bind (`ProductSessionView.PrepareMatchMusicAsync`), which waits at most 10 s and logs `SHOOTER_LOAD_PHASE phase=music-prepare ready=0|1 ms=...`.
- **Shader warm-up at load.** After the map bind, `SceneShaderWarmup.Run` renders the bound map offscreen (320×180) with the gameplay camera's settings: one overview and four views from 30 m over the middle (inside the sun's shadow distance), each without and with a temporary point light, with every distinct shader and keyword combination among the session's renderer and effect materials (`AnalyticFxPresenter.CollectWarmupMaterials`) drawn on a quad in front of the lens. The camera, light, quad and target are destroyed afterwards. Logged as `SHOOTER_LOAD_PHASE phase=shader-warmup materials=... ms=...`.
- **GPU attribution in the frame summary.** `SHOOTER_FRAME_SUMMARY` gains `scope=` (percent of frames with the scope lens camera on), `smoke=visible/near` (smoke, dust and fire effects drawn, and those within 6 m of the eye) and `plumes=` (burning-wreck plumes drawn), averaged per frame. A GPU-bound window in the next log names its cause; the fix follows from that evidence rather than a guess.
- **Stuck sites.** `AiCounters.StuckSites` keeps the feet of the first 512 stuck events per match, and at the end of each match `FoundationEntry` logs `SHOOTER_AI_STUCK_SITES session=... events=... recorded=... cells=... top=x,zxN;...`, the eight busiest 4 m cells.

**Not changed.** Scope rendering, effect budgets, the water shader and the navigation data stay as they are until the attribution above names the cost. No authority, timing, content or contract change.

**Tests.** `BotMovementTests.Repeated_stuck_failures_request_spawn_relocation` checks that every stuck event records its site.

**Consequences.**
- Map loading takes longer by the music decode (about 0.8 s on the first match after launch) and the warm-up renders.
- Up to about 130 MB of decoded music stays resident, as before.
- Pending:
  - a client build and a real-client play log showing no freeze at match start, the new load phases and summary fields;
  - the GPU fix for the stretches the new fields attribute;
  - map or navigation fixes at the logged stuck sites;
  - not in an installer.

Rollback: remove the `PrepareMatchMusicAsync` and `WarmUpShaders` calls from `ProductSessionView.BindVerifiedMapAsync` and the `Prepare(MusicCue.MenuTheme)` call from `UnityMusicOutput.Initialize`; the diagnostics are log-only.

Regression tests: `BotMovementTests`. Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-151-0331-play-log-fixes--2026-12-03).

## ADR-152 — Accepted: licensed RGD-5 grenade prop from Trip's model

Date 2026-12-03. **Context.** The grenade was still the procedural M67-style prop (ADR-111). The owner downloaded Trip's "RGD-5 GRENADE" from Sketchfab (CC-BY 4.0; the license, author and source are in the file's glTF asset block).
- **Content.** One static mesh (3,764 triangles), no rig or clips, one material: base colour, normal and a metallic-roughness map. The occlusion slot points at that same image, whose red channel only repeats the roughness.
- **Size.** The first download carried 4K maps (57.8 MB, twice the repo's largest art file in a public repo without LFS). The owner re-downloaded Sketchfab's 1K conversion (4.2 MB), which is the one used.
- **Frame.** Imported, the model is already fuse-up with the spoon on +X, like `LoadoutPropGeometry`'s grenade frame. Its body is 0.55 model units across.

**Decision (presentation, content data and the art track).**
- **Pack.** `trip-rgd5`: `rgd-5_grenade.glb`, unchanged, under `Art/Weapons/trip-rgd5/Resources/WeaponArt/rgd5/`, pinned with the CC-BY attribution in `Tools/art-sources.json`.
- **Import (`GlbArtImporter` v3).**
  - A .glb without skins is a static prop: each mesh node draws its primitives with a `MeshRenderer` in place. A file with skins still imports only its skinned meshes, so the arms pack's preview crosshair stays out.
  - A metallic-roughness map that varies becomes MapSurface's packed Lit mask (R metal from blue, G occlusion 1, A smoothness from green), BC7 in the art mipmap limit group. The RGD-5's painted body and bare fuse and spoon differ per texel. A flat map (within 8 levels) still only scales the factors, so the arms are unchanged. The glTF occlusion slot is not read.
- **Prop as data.** A weapon definition's optional `visual.licensedProp` block names a pinned .glb (resource and model), the model-space point that becomes the prop origin, a uniform scale, and an optional rotation: `prop = R · scale · (model − origin)`. Only a built-in prop mesh key (`knife`, `grenade`) takes one; every weapon drawn with that mesh must name the same model, and a licensed prop takes no skin. `Tools/generate_weapon_catalog.py` validates it and emits `LicensedProps.g.cs` (pure, `Presentation.Model`).
- **Grenade placement.** Origin `[0.001, 0.52, 0.046]`, the body's centre on its axis; scale `0.105`, the RGD-5's 58 mm body; no rotation. The grenade is about 134 mm tall with its fuse and ring.
- **Drawing.** `LicensedPropMesh` bakes the one mesh into prop space when packaged visuals bind. It replaces the grenade's held and local meshes, so the first-person hand, bots' hands, the armory showcase and thrown grenades all draw the RGD-5. It is drawn with its own imported material, kept apart from the packaged palettes. A model that does not load throws: there is no procedural fallback. The HUD and kill-feed icon is traced from the RGD-5 too (amendment below). Hand grips, hip pose and throw choreography are unchanged, since the body centre and axes match the old prop.

**Tests.**
- EditMode `LicensedPropTests`: the import is one readable static mesh with a packed mask (BC7, linear, art mipmap group) and 1K colour; a flat map makes no mask; the baked mesh is centred, 58 mm across, fuse up and spoon on +X; a bound presentation draws the grenade with the RGD-5 material while the knife keeps its packaged mesh. `FirstPersonHandlingTests` now expects the RGD-5 in the grenade slot.
- Pure: `LicensedPropTests` (xUnit) and the generator tests.

**Consequences.**
- The grenade is the licensed RGD-5 everywhere it is drawn, at 3,764 triangles on every LOD (the procedural prop had LODs).
- The HUD and kill-feed icon is the RGD-5's profile (amendment below; the 0.3.32 installer still has the procedural outline).
- New licensed props (a knife world model, say) are a pinned .glb and a definition block.
- Pending:
  - owner review in play;
  - a real-client recording;
  - GPU time at Low;
  - not in an installer.

**Amendment (2026-12-03, after 0.3.32): HUD icon.** The ADR-085 icon atlas traced the grenade's HUD and kill-feed icon from the packaged M67-style LOD0, so the HUD kept a round grenade.
- A licensed prop now gives the icon trace its own baked mesh (`LicensedPropMesh.Silhouette`), in place of the packaged LOD0.
- The trace draws +Z right and +Y up. The copy is turned a quarter around +Y (prop (x, y, z) → (−z, y, x)) so the prop's +X side faces right. Of eight view angles compared, this one reads best as an RGD-5: egg body, fuse, pull ring to the right of the fuse, and the spoon down the side at large sizes.
- The icon keeps its one-cell span. The procedural shape in `TacticalUi` stays as the fallback while the atlas is pending.
- Test: EditMode `LicensedPropTests.TheHudIconTracesTheRgd5InProfile` (fuse up, taller than wide, ring right of the fuse), and the bind test checks that the registered grenade source is the RGD-5.

Rollback: remove the grenade's `visual.licensedProp` block and rerun the generator (the grenade returns to the ADR-111 prop).

Regression tests: `LicensedPropTests` (EditMode and pure), `FirstPersonHandlingTests`, `GlbArtImporterTests`, `Tools/test_generate_weapon_catalog.py`. Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-152-licensed-rgd-5-grenade--2026-12-03).

## ADR-153 — Accepted: licensed arsenal, static guns held by donor packs

Date 2026-12-03. **Context.** Only the AK-47, M4A1, G17 and knife had licensed first-person packs (ADR-144 to ADR-150), and only the grenade was licensed everywhere (ADR-152). The Golden Eagle was procedural with a licensed gold texture (ADR-150 skin). The AK-102, M16A4, Mk 16, Mk 14 EBR, M24, M-TAC 338 and M870 were procedural in first person. Every gun and mounted optic was procedural in third person, dropped and in icons. The owner asked for no procedurally drawn weapon anywhere, with the same JUST hands as the AK.

Owner decisions (2026-12-03):
- guns are replaced everywhere: first and third person, dropped guns, the Armory and icons;
- a gun without its own animated pack is a static licensed model held by an existing pack's rig (a donor);
- Claude shortlists, the owner downloads, Claude imports;
- the M4 pack stays;
- the M-TAC 338, for which no model was found, becomes the Orsis T-5000M (label only; the id stays `weapons/mtac338`);
- the Golden Eagle is a Desert Eagle with a gold finish;
- licensed optics in this round (the owner downloaded the scope, not the red dot);
- an installer of about 250 MB is acceptable.

**Art (CC-BY 4.0, Sketchfab, owner downloads 2026-12-03, files unchanged except the M870 renames):**

| Gun | Pack | Model | Triangles | Donor rig |
|---|---|---|---|---|
| AK-102 | `notcplkerry-ak102` | notcplkerry, "Low-Poly AK-102" (GLB, flat PBR colours) | 10,079 | AK |
| M16A4 | `notcplkerry-m16a4` | notcplkerry, "low-poly M16A4 [remade from scratch]" (GLB) | 14,846 | M4 |
| Mk 16 | `du1701-scar-l` | D_U, "low-poly FN SCAR L" (GLB) | 22,442 | M4 |
| Mk 14 EBR | `majoroff-mk14` | Majoroff, "Mk. 14 EBR Low Poly Model" (GLB, one 256 px texture) | 3,908 | M4 |
| M24 | `wonky-m24` | Wonky, "Sniper Rifle M24" (GLB, 2K PBR) | 36,783 | AK |
| M870 | `abr-ammo-v-m870` | abr-AMMO-v, "Remington M870" (FBX, 4K PBR imported at 2048) | 3,593 | AK |
| Orsis T-5000M (`weapons/mtac338`) | `3dyaroslav2-orsis-t5000` | 3DYAROSLAV2, "ORSIS T-5000" (GLB) | 24,152 | AK |
| Golden Eagle | `elizion-deagle` | ELIZION, "Desert Eagle" (GLB) with a gold `finish` | 13,279 | G17 |
| 2×, 4×, 8× scopes | `3dyaroslav2-leupold-vx6` | 3DYAROSLAV2, "LEUPOLD VX-6 SIGHT & VORTEX CANTIELIVER 30mm" (GLB) | 11,769 | (rail) |

Each pack is pinned with its attribution in `Tools/art-sources.json` under `Art/Weapons/<pack>/Resources/WeaponArt/<gun>/`.

**Decision (presentation and content data only).** Simulation, hit volumes, content packages, `feature-content-lock.json` and the C0 and Game-v1 contracts are unchanged.
- **`visual.licensedProp` (ADR-152) covers guns.**
  - A gun names a .glb, or an .fbx with material `slots`, placed in procedural weapon space: pistol grip at the recipe grip, bore along +Z, metres, `prop = R · scale · (model − origin)`. Models keep their real-world size.
  - It names its `magazine`, optional `cycle` (bolt, carrier or pump) and optional `hide` parts, each by node names, a weapon-space box, or both. Hidden parts (loose rounds, a model's own scope, the Orsis display stand) are not drawn.
  - A drawn part may carry a rigid `move` (`from`, `to`, `rotationDegrees`) for a part modelled out of place: the Orsis file's magazine lies beside the rifle and is moved under the receiver.
  - It names the `support` hand point, the `sightEye` point and the `rail` point (required when the gun takes a mounted sight).
  - An optional per-material `finish` (tint, metallic, smoothness) tames flat-colour metals or, on the Golden Eagle, gilds the slide and frame. It applies only to a .glb without slots. A licensed prop takes no ADR-150 `skin`.
  - **`fromView: true`** (AK-47, M4A1, G17 and knife) bakes the weapon's own first-person pack at rest, so third person, dropped guns and icons draw the pack's gun.
- **Donor views.** `visual.licensedView.rigFrom` names a weapon with its own pack. The view copies that pack's rig, clips and framing, draws none of its gun slots, and attaches the gun's licensed prop to the weapon bone where the donor gun's grip was. Its magazine and cycle parts ride the donor's magazine and bolt bones. Per gun it sets its own iron `sight` line (rear, front and eye relief), `rail` and the fold box for a mounted sight. `resource`, `model`, `clipFolder`, `armRig`, `bones`, `clips`, `slots` and `alternateFire` are rejected next to `rigFrom`. Chains are rejected.
- **Licensed optics.** `Content/Sights/<id>.sight.json` (`shooter.licensed-sight.v1`) names the mounted sights a pinned .glb draws and places it in rail space: the origin is the model point on the rail's top centre, plus the `eye` point the aimed view looks from. Each mounted sight has at most one model. The Leupold VX-6 with its cantilever mount draws the 2×, 4× and 8× scopes. Magnification stays the analytic overlay at full ADS, and the reticle and lens overlay stay code-generated.
- **Generator.** `Tools/generate_weapon_catalog.py` validates every new key and the sight files and emits `LicensedProps.g.cs` (with `LicensedSights`) and `LicensedViewDefinitions.g.cs`. `WeaponMeshCatalog.g.cs` is unchanged.
- **Runtime.**
  - `LicensedPropMesh` bakes a gun into body, magazine and cycle meshes, applies finishes, measures the muzzle and keeps CPU copies for grip measurement and the icon trace.
  - `LicensedWeaponRig` and `LicensedViewModel` attach the baked gun to a donor rig.
  - `ProductActorPresentation` uses the baked gun for the held and local meshes, magazine and cycle parts, sockets (sight eye, muzzle, support, measured support and trigger grips) and the icon trace. Mounted sights move onto the licensed rail (`RailOffset`), held and dropped. A licensed scope replaces the packaged scope mesh in first and third person and in icons, and its eye replaces `WeaponSights.EyeFor`. Dropped guns carry their magazine.
- **Sight lines.** Each donor gun's iron line sits 1–2 cm above its receiver, so the receiver does not fill the aimed view. The AK-102 uses an eye relief of 0.38 m. The Deagle sits 2.5 cm lower than its grip origin so the G17 rig's trigger finger reaches its trigger. The Mk 14's line sits 1.5 cm higher than the others so the M4 rig's support hand stays below it at ADS.
- **Editor tool.** `ShooterLicensedArsenalTools` (Editor) describes a model's nodes, materials and bounds (`-shooterDescribe`). It surveys a static gun into weapon space and writes slice profiles used to place the support, rail and sight points.

**Not done in this decision (Pending):**
- **Red dot.** valterjherson1's "Generic Red Dot" was not downloaded. The collimator is still the packaged ADR-107 mesh, now on the licensed rails.
- **Unused art.** The first downloads (Prabhath077's CC-BY-SA Desert Eagle, a different `orsis-t-5000m` archive) were not imported. The ADR-150 `gold-plate` skin and its Metal048A textures stay pinned but no weapon wears them.
- **AK-102 pack.** The AK-102 keeps the AK-47's donor rig. The AKM reload pack the owner chose has only reload and rest takes, so it needs its own arm-rig mapping.
- **Legacy weapons.** `weapons/rifle`, `rifle-carbine` and `pistol` (weight 0) are still procedural. So are the `MeshSetForProfile` and kill-feed rifle fallbacks. The generator's completeness gate is not on yet.
- **Budget.** The M24 (36,783 triangles) and the Orsis (24,152) are over the planned 15k per gun. The Mk 14's stock ends about 10 cm, and the Orsis stock about 16 cm, ahead of the recipe shoulder (real-world size kept).

**Consequences.**
- Every primary and sidearm draws licensed art in first person, in third person, dropped and in icons, and so do the 2×, 4× and 8× scopes. All of them use JUST's hands in first person. Only the collimator and the weight-0 legacy weapons are still procedural.
- Procedural gun generators, recipes, packaged meshes and goldens stay; recipes still give the trigger grip and `SoldierMotion` sockets.
- Pending:
  - owner review in play;
  - real-client recordings;
  - GPU time at Low with up to 29 bots carrying licensed guns;
  - not in an installer.

Rollback: remove a gun's `visual.licensedProp` and donor `visual.licensedView` blocks and rerun the generator; it returns to its procedural mesh.

Regression tests: pure `LicensedPropTests`, `LicensedViewDefinitionTests` and `WeaponSkinTests`, `Tools/test_generate_weapon_catalog.py`, and EditMode `LicensedPropTests`, `LicensedViewModelTests`, `WeaponSkinTests`, `FirstPersonHandlingTests` and `FirstPersonHandVisibilityTests`. Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-153-licensed-arsenal--2026-12-03).

## ADR-154 — Accepted: frame cost round three: pose rate by distance, budgeted spawns, a lighter High tier and depth priming

Date 2026-12-04. **Context.** The owner asked for the performance gaps to be found and fixed. The two latest play logs of the installed client (10v10, High, 1920×1080, reference laptop; Harbour on 0.3.33 and Old Town on 0.3.32, by file time) show:
- **GPU-bound at about 30 fps.** GPU p50 about 31 ms on Harbour and 26 ms on Old Town; render thread about 2 ms; simulation p95 1.3 ms per tick.
- **Main-thread time follows the posed soldiers.** Over the 10 s windows, main-thread p50 fits 3.3 ms + 1.4 ms per fully posed soldier on Harbour (r = 0.81) and 10.4 ms + 0.9 ms on Old Town (r = 0.58). The procedural solver is not the cost: `SoldierMotion.Evaluate` measures about 3 µs per call outside Unity (.NET 10 Release, dev machine, diagnostic). The cost is the Unity side of each pose: a synchronous humanoid `PlayableGraph.Evaluate`, the semantic bone writes, four limb solves, 30 finger bones and the gear.
- **A 0.97–1.0 s frame at every match start.** It is the first playing frame of both logs (main thread 960–977 ms) and is not logged as a hitch. ADR-151 moved the music decode behind the loading screen (`music-prepare` 948 ms), so this frame is something else: every soldier's body is built on the first `Sync` (20 at 10v10).
- **Path goals still miss the native floor**: 636 of 3,105 paths on Old Town and 225 of 4,103 on Harbour fell back to the packaged search (ADR-131 expected almost none).
- **High is priced for a discrete GPU**: 4× MSAA with HDR, High soft shadows (16 taps) and SSAO from a DepthNormals prepass that draws every opaque a second time.

Low at 1280×720, the acceptance gate, has no play log or benchmark.

**Decision.**
- **Pose rate by distance.** `ProductActorPresentation.PoseRateByDistance` (on in the product view): a living soldier in view is posed every frame up to 25 m, every second frame to 60 m and every third beyond, staggered by entity (`PoseInterval`). A skipped frame still moves the body to its blended feet and steps its reload clock; the skipped time is added to the next pose, so clips keep their speed. Never deferred: the local player, the dying, a soldier that was hidden last frame, a soldier changing weapon slot, and every soldier while the local player aims (a magnified view brings far soldiers close).
- **Fingers only up close.** `AuthoredSoldierBody` curls the fingers only at the near body LOD (15 m); farther hands keep the clip's hand.
- **Budgeted body creation.** New soldier bodies are built for at most `SpawnBudgetMilliseconds` (6 ms in the product view) per frame, the local player first and at least one per frame; pooled respawns are not limited. At a match start the bodies appear over the first frames of the pre-match countdown instead of in one frame.
- **A taller floor probe for path goals.** `UnityNavMeshBakeInstaller.TrySampleFloor` adds a third sample one agent height taller, accepted only when the floor it finds is under the point and within the same horizontal reach.
- **A lighter High tier.** MSAA 4× → 2×, soft shadows High → Medium, and SSAO normals rebuilt from depth (`Source.Depth`) on Balanced and High. The 4096 shadow atlas, three cascades at 100 m, HDR, bloom and full-resolution SSAO stay.
- **Depth priming without MSAA.** `ProductPostProcessing.ApplyDepthPriming` forces URP depth priming on tiers without MSAA (Low). `Shooter/Water` gains the `DepthOnly` pass it needs. `-shooterDepthPriming 0|1` overrides it so one build can be benchmarked both ways; the state is logged as `SHOOTER_DEPTH_PRIMING`.
- **Small allocation trims.** The view's two per-frame reader closures are cached delegates; HUD numbers come from a string table.
- **Diagnostics.** `SHOOTER_FRAME_SUMMARY poses=` is now `full/culled/deferred`.

**Not changed.**
- The simulation, AI budgets, hit volumes and contracts. Per-tick allocation in the C0 snapshot and event objects remains (T070 stays FAIL).
- The map stays one solids renderer on Low: with depth priming the unsorted draw no longer shades hidden pixels, and four quadrants cull little from inside the map.
- The render-scale setting is its own change, [ADR-155](#adr-155--accepted-render-scale-user-setting-game-v1-additive), because it adds a Game-v1 settings key.
- The humanoid graph is still evaluated synchronously per soldier.

**Tests.** EditMode `FrameCostTests.DistantSoldiersInViewArePosedLessOftenUnlessAiming`; `FoundationEditorTests` asserts the new tier values.

**Consequences.**
- A soldier beyond 25 m animates at half the frame rate (a third beyond 60 m) while the player is not aiming.
- High loses two MSAA samples and some shadow-edge softness; SSAO normals are slightly less exact at depth edges.
- Low renders a depth prepass; whether it is a net gain on the reference GPU is decided by the A/B benchmark, and the default follows it.
- Pending: see the [M11 handoff](milestones/m11-playable-release/handoff.md#adr-154-frame-cost-round-three--2026-12-04).

Rollback: set `PoseRateByDistance = false` and `SpawnBudgetMilliseconds = 0` in `ProductSessionView`, `DepthPrimingDefault = false` in `ProductPostProcessing`, restore `ProfileMsaa`, the soft-shadow line and the SSAO `Source` in the Bootstrap editor generators and rerun `ShooterBuild.InitializeFoundation`.

Regression tests: `FrameCostTests`, `FoundationEditorTests`. Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-154-frame-cost-round-three--2026-12-04).

## ADR-155 — Accepted: render-scale user setting (Game-v1 additive)

Date 2026-12-04. **Context.** The reference laptop's integrated GPU bounds the frame rate (ADR-154: GPU p50 26–31 ms at 1080p High). The only way to render fewer pixels was a lower display resolution, which also blurs the interface. [Performance](performance.md) allows an upscaling option as long as it never hides a failed native-720p gate.

**Decision.**
- **One additive settings key.** `UserSettings.RenderScale` (`renderScale` in `shooter.user-settings.v2`), a number in [0.5, 1], default 1. The key is optional, as `musicVolume` was in ADR-096: older files load with 1 and the schema number stays 2. It is not part of the Keep/Revert display surface.
- **Applied to the pipeline.** `ProductPostProcessing.ApplyRenderScale` writes it to every tier's URP asset in memory during play (the generated assets keep 1 on disk) and logs `SHOOTER_RENDER_SCALE`. URP upscales with its default filter; the IMGUI interface draws afterwards at the output resolution.
- **Settings screen.** Display tab, a "Render scale" slider in 5 % steps under Resolution.
- **Acceptance is unchanged.** Gate captures and benchmarks run at scale 1; a run at any other scale is diagnostic.

**Contract.** Game-v1 additive: the `UserSettings` constructor gains an optional trailing `renderScale`, `UserSettingsJson` writes the key and reads it as optional, and `user-settings.schema.json` lists it as an optional property. Existing fixtures are unchanged and still valid. `game-contract-lock.json` is refrozen with `python Tools/verify_game_contract_lock.py --refreeze ADR-155`.

**Tests.** Pure `UserSettingsTests.RenderScale_defaults_for_older_files_roundtrips_and_is_bounded`.

**Consequences.**
- A player on a weak GPU can keep a sharp interface and render the scene at 50–95 %.
- Below 1 the scene is softer; no sharpening pass is added.
- Pending: owner review of the slider and of the image at 75 % on the reference laptop; not in an installer.

Rollback: remove the key from the contract, codec, schema and settings screen, and refreeze the Game lock under a new ADR.

Regression tests: `UserSettingsTests`. Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-154-frame-cost-round-three--2026-12-04).

## ADR-156 — Accepted: licensed map props and vehicles in place of code-drawn cover, containers, trucks and trailers

Date 2026-12-04. **Context.** Owner decision (this session): start on map art, props first, under the unchanged CC0/CC-BY rule, with approval to download the Poly Haven files; the owner downloaded the Sketchfab files. Weapons and first-person arms are licensed models (ADR-144 to ADR-153) and map surfaces are licensed photo sets (ADR-135), but every map object was still drawn from boxes: cover as a painted metal block with a slab (ADR-103), cargo containers as a ribbed box, trucks and trailers as box kits (ADR-074).

**Decision.**
- **What licensed models draw.** Collision, navigation and the gameplay plan are unchanged; only what is drawn changes.
  - Block cover on the ground (0.9–1.4 m high, at least 1 m deep, at most 4 m long): a stack of wooden crates, a stack of cement bags or a cluster of barrels (two barrel models), chosen by a hash of the box id.
  - Thin cover slabs (0.3–0.6 m deep, 1.2–2.4 m long): one concrete barrier.
  - Cargo-container boxes (6 × 2.5 m, 2.6 or 5.2 m high): one shipping container per 2.6 m.
  - Truck, tanker and trailer features: a Ural 4320, a three-axle fuel truck and a box trailer, front at the feature's facing end.
  - Still code-drawn: storage tanks, cargo loads, booths, tarp fences, pipe racks, and cover that is neither a block nor a thin slab.
- **What you see is what stops a bullet.** `CoverPropDressing` (Generation core, pure) lays the props out inside the collision box: crates and bags tile it exactly, barrels stand inside it, a barrier, container or vehicle is scaled to fill it. Models are stretched to fit, by at most a third for crates, bags and barrels (tested). The container's open door leaf is part of the fitted bounds.
- **No package field.** The layout is a pure function of the box, so the packaged solids and the presentation agree without a schema change: `MapSolidsMesh.Build(plan, mapId)` omits the replaced boxes and the truck, tanker and trailer dressing, and `ProductMapProps` draws them. A box that arena or Oil Depot dressing already draws keeps that dressing: the generator checks it first, and presentation reads the package's dressed-box list. Vehicles come from the package's vehicle list (ADR-133). `visual-features.json`, the content schemas and the locks are unchanged. The map-agnostic `Build(plan)` still draws every box.
- **Drawing.** One combined mesh and one renderer per replaced box or vehicle (a submesh per model material), on the map layer, casting shadows; model materials that differ only by name draw as one. Cover slabs (ADR-103) are not placed on replaced boxes. Impact effects treat crates, bags and barriers as non-metal and barrels and containers as metal. The log line `SHOOTER_MAP_PROPS` gives boxes, props and triangles per map.
- **Packs** (pinned in `Tools/art-sources.json`, under `Art/Environment/<pack>/Resources/EnvArt/props/`):
  - `polyhaven-props` (CC0-1.0): Barrel_01 (Jorge Camacho), barrel_03 (Serhii Khromov), wooden_crate_02 (James Ray Cock, Jurita Burger), cement_bag (PierreB3D); the 1K glTF downloads, MD5 checked against the Poly Haven API.
  - `davidbroutian-ural-4320`, `cmitche1-truck-trailer`, `sebastian-webster-container`, `emran-bayati-jersey-barrier`, `zairiqzairiq-fuel-truck` (CC-BY-4.0, Sketchfab, owner downloads): each file's glTF asset block names the author, license and source.
- **Packing and the one change to the art.** The importer reads only `.glb` (ADR-144). `Tools/pack_gltf_glb.py` packs a `.gltf` with its `.bin` and images into one `.glb`. For Poly Haven the buffer and image bytes are unchanged. The Sketchfab downloads carry 2K and 4K textures (up to 40 MB a model, against ADR-152's size concern for a public repo without LFS), so they are packed with `--max-texture 1024`: textures are scaled to 1024 px and re-encoded as JPEG, geometry unchanged (the fuel truck's textures are at most 1024 px and stay byte for byte). CC-BY 4.0 permits this when the change is indicated; the pack notes and the attribution line say so.
- **Not imported.** Evanz's "Sandbags" (no product map has a sandbag feature) and five more Poly Haven models (military crate, tyre, propane tank, jerrycan, road barrier 02 at 42k triangles) stay outside the repo.

**Amendment, same day: tankers.** The first pass left tankers code-drawn: of the two candidates then, one's description says it is not the uploader's model and the other is an 18 m articulated rig. The owner then downloaded zairiqzairiq's "Fuel Truck" (CC-BY 4.0, 30k triangles, a rigid three-axle tanker without company marks), which now draws every tanker feature (five on Oil Depot).

**Amendment by ADR-158: no barriers.** Every thin cover slab on the product maps is the sill under a ground-floor window, so the concrete barrier stood inside window openings. ADR-158 draws sills as wall again and removes the `emran-bayati-jersey-barrier` pack and the barrier rule; the text above is kept as the record of the first pass.

**Tests.** Pure `CoverPropDressingTests` (which boxes are replaced, props inside the box and filling its height, stretch limit, barrier and container layouts, vehicle placement, packaged solids omit the dressing). EditMode `MapPropTests` (every model loads with the map surface material at its measured size; boxes, containers and vehicles fill their bounds). `ProductSurfaceMaterialTests` and `OilDepotDressingTests` were updated for the omitted boxes.

**Consequences.**
- Maps read as places with objects instead of painted boxes; the release notice lists six more packs.
- Triangles added per map (editor count): about 606k on Harbour, 470k on Oil Depot, 417k on Old Town, the same on every tier. Cement-bag and crate stacks are most of it. Not measured in a player build.
- Stretched models: the trailer is squeezed to 61 % length on Old Town's 6 m envelope and the barrier to about half width.
- A container's open door leaf and the gaps between barrels are not collision: the box still is.
- Pending: owner review of every model in play and a play log of the frame cost at Low and High.

Rollback: remove the three `CoverPropDressing` checks in `MapSolidsMesh` and the `ProductMapProps.Build` call, delete the six packs and run `Tools/Update-ArtSources.ps1`. No lock is involved.

Regression tests: `CoverPropDressingTests`, `MapPropTests`. Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-156-licensed-map-props-and-vehicles--2026-12-04).

## ADR-157 — Accepted: licensed brick, plaster, sheet-steel and roof-tile surfaces on site buildings

Date 2026-12-04. **Context.** Owner request ("do building surfaces next") after the ADR-156 props, with approval to download four ambientCG sets. Every building wall on the three maps drew with one concrete surface (ADR-135's Concrete042A), and every pitched roof with the oxide-paint tint of the cover metal, so a cottage, a warehouse and a pump house differed only in shape.

**Decision.**
- **Four more material roles** follow the water slot in `MapSolidsMaterialRole`: `BrickWall` 9, `PlasterWall` 10, `CorrugatedSteel` 11, `RoofTiles` 12. Only the map-aware `MapSolidsMesh.Build(plan, mapId)` uses them; the map-agnostic `Build(plan)` is unchanged.
- **Which building wears what** is `BuildingSurfaces` (Generation core, pure), a function of the site building and the map id:
  - walls: houses, inns, offices and control rooms are plaster; town halls, warehouses, customs and pump houses are brick; shops alternate brick and plaster by a hash of the name; sheds and loading racks are sheet steel, or brick on Old Town; the church and gatehouses stay concrete;
  - pitched roofs: clay tiles, or sheet steel on Oil Depot; flat parapet roofs are unchanged;
  - a mirrored twin wears what its original wears, so both teams see the same street;
  - the out-of-bounds row of town houses alternates plaster and brick under tiled roofs.
- **Which boxes are walls.** A structural box at most 0.61 m thick whose centre lies in a building footprint takes the building's wall role, with its sills and lintels and the stepped gable ends; chimneys are brick. Floors, roof slabs, trim, footings and everything outside a footprint keep their roles. Dressed walls keep the footing band, the top trim and the end protections of ADR-103 but drop the concrete expansion joints.
- **Texture direction.** The box generator lays X-facing sides with U up, which would turn brick courses and steel ribs on their side. `BuildingSurfaces.UprightBox` swaps the UVs of those two faces and rebuilds their tangents, and `RoofSlab` runs U along the ridge and V from eave to ridge on both slopes. Vertex positions are unchanged (tested). `PrimitiveGeometry` itself is locked and untouched.
- **No package field, no lock.** Roles are submesh slots of the solids mesh the package already carries; collision, navigation, the plan, `visual-features.json`, the content schemas and the locks are unchanged. Packages must be recompiled to carry the new slots.
- **Materials.** `ProductSurfaceMaterial.ArchitecturalAccents` returns four more materials after the water. With the map shader they are the licensed sets, tinted onto a fixed linear target (`BuildingTargets`: brick .25/.17/.11, plaster .55/.52/.45, steel .33/.37/.38, tiles .30/.11/.065), because these roles have no packaged plane to take a palette from. Without it (menu map cards, tools and tests on procedural planes) they are tints of the packaged concrete and metal.
- **Catalog.** `env-art.json` gains the roles `brick`, `plaster`, `steel` and `rooftile`, and an optional `tileMetersV` per surface: Bricks097 and PaintedPlaster017 are 1024 × 512 px, so they repeat over 2.1 × 1.05 m and 3.0 × 1.5 m. The sheet steel repeats every 2.0 m and the tiles every 2.9 m (ambientCG's stated size).
- **Import.** `EnvironmentArtPostprocessor` packs full white occlusion for a set without an occlusion file (PaintedPlaster017); sets that have one import as before.
- **Sets** (pack `ambientcg`, CC0-1.0, pinned in `Tools/art-sources.json`, each from its `<Id>_1K-JPG.zip`, bytes unchanged): Bricks097, PaintedPlaster017, CorrugatedSteel007A, RoofingTiles012A. Kept: colour, OpenGL normal, roughness, and occlusion and metalness where the set has them.

**Tests.** Pure `BuildingSurfacesTests` (roles per map, none in the map-agnostic build, vertex positions unchanged, twins match, Old Town mix, wall and roof UV direction and tangents). EditMode `EnvironmentArtTests` (the four slots use their sets at their own tiling and reach their targets; catalog loads every role).

**Consequences.**
- Buildings read as brick, plaster or sheet-steel structures with tiled or sheet roofs; concrete remains on floors, perimeter walls, the church and the gatehouses.
- Four more texture sets load with every map: about 5.5 MB of BC7/BC5 each at 1024 px (half that for the two 1024 × 512 sets), and up to four more materials on the solids. Not measured in a player build.
- Bullet-impact effects still treat all building walls as non-metal, including sheet-steel sheds.
- One tint per set: all brick buildings share a colour, as do all plaster ones.
- Pending: owner review in play; texture memory and frame cost at Low in a player build.

Rollback: pass `null` as the map id to `SiteDressing.Append` and remove the `BuildingSurfaces` block in `MapSolidsMesh.Build`; the slots, catalog roles and sets can stay unused or be removed with `Tools/Update-ArtSources.ps1`. No lock is involved.

Regression tests: `BuildingSurfacesTests`, `EnvironmentArtTests`. Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-157-building-surfaces--2026-12-04).

## ADR-158 — Accepted: door and window joinery on site buildings; window sills drawn as wall

Date 2026-12-04. **Context.** Owner request ("Windows and doors") after ADR-157. Doors and windows were bare rectangular holes. Studying them showed a defect of ADR-156: its rule "a thin cover slab becomes a concrete barrier" matched only the sills under ground-floor windows (20 on the three maps; no free-standing slab exists), so a jersey barrier stood in every ground-floor window. The owner approved fixing that and removing the barrier model, and approved one more ambientCG download.

**Decision.**
- **Sills are wall.** `CoverPropDressing.IsWindowSill` (the old barrier shape test) marks the sill; `Replaces` no longer includes it. In the map-aware solids a sill takes its building's wall surface (ADR-157). Presentation places no cover slab on it and treats it as non-metal for impacts. The shape test and the site plan agree on every box of the three maps (tested), so presentation needs no new package field.
- **Barrier removed.** The `Barrier` prop kind, its layout and the `emran-bayati-jersey-barrier` pack (CC-BY 4.0) are deleted; the release notice loses that attribution.
- **Finding openings.** `BuildingOpenings.Find` (Generation core, pure) reads them from the boxes the plan already has: a building wall box that hangs at 1.5 m or more is a lintel, and the hole runs from the floor, or from the sill box under it, up to the lintel. Mirrored twins come for free. A hole that another box stands in (the pillar of an upper window lapping a door) gets no joinery.
- **What is drawn**, by `BuildingOpenings.Append` in the map-aware solids only:
  - a casing on both faces of the wall: two jambs and a head, and a sill board under windows;
  - outdoors, a pair of leaves folded back flat against the wall beside the opening: shutters on windows of wooden-joinery buildings, door leaves on ground doors;
  - leaves are hung only where both fit: inside the building's own facade, clear of the next opening and of every collision box.
- **Nothing in the hole.** Every piece lies on a wall face around or beside the opening, never inside it, so the drawn opening is exactly what a player or a bullet passes through (tested). No glass and no glazing bars: windows are shot and seen through. Leaves stand 3–8 cm off the wall and have no collision.
- **Materials.** Wooden joinery (new role `Woodwork` 13, catalog role `wood`, target linear albedo .16/.11/.07) on brick, plaster and stone buildings of Old Town and Harbour. Painted steel on sheet-steel buildings and on all of Oil Depot: casings in the cover metal, door leaves in the oxide paint, no shutters. `BuildingSurfaces.PlankBox` turns the UVs of a leaf so its boards run up.
- **Set** (pack `ambientcg`, CC0-1.0, bytes unchanged): Planks023A, colour, OpenGL normal, roughness and occlusion; repeats every 1.0 m.
- **No package field, no lock.** As ADR-157: submesh slots of the solids mesh only. Packages must be recompiled.

**Tests.** Pure `BuildingOpeningsTests` (doors and windows on every map, each hole empty, one window per sill, no woodwork vertex inside a hole, leaves in pairs, none in the map-agnostic build, boards run up) and `CoverPropDressingTests` (sills are never props; the shape test equals the plan's wall cover). EditMode `MapPropTests`, `EnvironmentArtTests`, `ProductSurfaceMaterialTests` updated.

**Consequences.**
- Openings read as doors and windows; ground-floor windows no longer hold a road barrier.
- Openings dressed: 58 on Old Town, 53 on Harbour, 51 on Oil Depot; leaves hung: 60, 78 and 54. Under 12,000 vertices per map.
- Props per map fall by the sills: Harbour 29 boxes and 596k triangles, Oil Depot 21 and 463k, Old Town 20 and 400k (editor counts).
- One more texture set and one more solids material on Old Town and Harbour. Not measured in a player build.
- Doors whose leaves do not fit (a prop, a stair or the facade end in the way) have a casing only. Two overlapped doors on Old Town get nothing.
- A folded-back leaf is not collision: a player can stand 5 cm inside it.
- Pending: owner review in play.

Rollback: remove the `BuildingOpenings.Append` call in `MapSolidsMesh.Build`; restoring the barrier would also need the pack back from git history. No lock is involved.

Regression tests: `BuildingOpeningsTests`, `CoverPropDressingTests`. Evidence: [M11 handoff](milestones/m11-playable-release/handoff.md#adr-158-windows-and-doors--2026-12-04).

## ADR-159 — Accepted: licensed textured soldier body, rigged by script, in place of the low-poly bodies

Date 2026-12-04. **Context.** Owner request ("Soldiers") after the licensed weapons, props and building surfaces. The soldiers were the flat-coloured low-poly Quaternius bodies with generated gear, which no longer matched the rest. The licence rule stays CC0 or CC-BY (ADR-124). A search of Sketchfab found no usable soldier that was both original and rigged:
- the best original model, "SF Operator (CC0)" by britdawgmasterfunk (CC-BY 4.0 in the licence field and in the file), is an unrigged static mesh;
- the rigged "Soldier" by doctortex is an Adobe Fuse character (Mixamo header, Fuse part names), so its CC-BY label is not the uploader's to give; it was rejected.

The owner installed Blender 5.3 so the first model could be rigged.

**Decision.**
- **Model.** SF Operator: 36,408 triangles in four parts (body with face, arms, shirt, trousers, boots and gloves; vest with pouches and radio; helmet with headset; helmet pads). New pack `britdawgmasterfunk-sf-operator`, credited as CC-BY 4.0 with the changes named.
- **Rigged by script, not by hand.** `Tools/blender/rig_sf_operator.py`, run in Blender's background mode by `Tools/Rig-SoldierArt.ps1`, is the whole rig:
  - scales the mesh to 1.84 m with the soles on the ground;
  - builds a 52-bone skeleton with Mixamo-style names from a table of measured joint positions (fractions of body height); the fifteen finger bones per hand are found on the mesh (four separate prongs past the knuckles, and the thumb);
  - skins the body with Blender's automatic (bone heat) weights; the face, helmet and pads follow the head only; the vest takes the weights of the body under it, with arm and leg influence folded into the chest and hips so it stays stiff;
  - limits every vertex to four bones and fails if any vertex is left unweighted or the finger prongs are not found;
  - writes `sf_operator.fbx` and 1024 px PNG colour and normal maps (from the 2048 px originals; roughness maps left out).
- **The source .glb is not committed** (24.8 MB); its hash, size and URL are in the pack notes. The committed FBX and PNGs are hash-pinned like all art. Blender stamps the export time, so a rebuild changes the hashes and needs `Update-ArtSources.ps1` and a look at the captures.
- **Import.** The FBX goes through the existing `SoldierArtPostprocessor` as a Unity humanoid; the existing clips, retargeting, grip solving and hit volumes apply unchanged. The body's own helmet and vest replace the generated gear kit (gear spec all off).
- **Teams.** One body, two kits: team one wears the authored woodland maps; team two wears a desert recolour the script derives from them (green-dominant texels take a tan of the same brightness; skin, boots and gloves are untouched). The catalog gains `baseMaps` (colour map per material name, per variant) and `doubleSided` (the cloth is open shells; a shirt hem lifting off the belt showed the ground through it). Authored normal maps now carry into the restyled MapSurface material.
- **First-person arms keep the earlier rig.** With the new body driving them, hands on four weapons fell under the ADR-142 screen-coverage floors (`FirstPersonHandVisibilityTests`). The catalog therefore names a separate `firstPersonArms` body (the Quaternius Swat rig, no team, never drawn in the world) that drives the ADR-144 glove model exactly as before.
- **Removed.** The Quaternius Adventurer, Casual2, Suit and Beach head models and the six low-poly variants. `Swat.fbx` stays for the first-person arms; the animation packs stay.

**Tests.** EditMode `AuthoredSoldierTests` (one variant per team, the desert maps on team two, four materials, rigged fingers, the separate first-person body; the existing hit-volume, grip, strafe and support-hand tests run on the new body) and `ProductViewBindingTests` (the worn body carries its colour and normal maps untinted). PlayMode `MenuStagingLifetimeTests` now treats the soldier's imported colour and normal maps as shared assets, not owned resources: they are loaded through Resources and outlive the menu stage. No pure code changed.

**Consequences.**
- Soldiers are textured and wear modelled gear; teams read as green against tan.
- Every soldier of a team looks the same: one body, no head or gear variety. The generated gear kit and the region painting stay in code but are unused by the catalog.
- 36k triangles per soldier, far more than the low-poly bodies, on up to 30 soldiers, with no authored LOD. The cost is not measured in a player build.
- In first person the player's sleeves are the earlier rig's, while others see bare forearms.
- Skin weights are automatic: joints deform plausibly in the review poses, with visible stretching at the waist in a deep crouch.
- Art grows by about 12 MB (FBX 2.7 MB, nine PNGs).
- Rebuilding the rig needs Blender 5.3; nothing else in the toolchain does.

## ADR-160 — Accepted: licensed art first, retired character and weapon generators, networking removed, lighter process

Date 2026-12-04. **Context.** Owner decision after ADR-124 to ADR-159: the procedural-first rule (ADR-002) is dropped. Generated soldiers, guns and surfaces did not reach an acceptable look, and no measured performance win justified them. Every gun, the soldiers, the first-person arms, props, vehicles, building surfaces and skies are already licensed art. The repository still carried the old shape:
- rules and public pages called the game procedural and banned imported art;
- the generated soldier, first-person hands and gun meshes were still built, tested, packaged into every map and uploaded, but not drawn;
- a new weapon still needed a procedural recipe and a feature-lock refreeze;
- networking and the server target were dormant but wired into locks, scripts and checks;
- the process assumed many parallel agents (docs hash manifest, `coordination.json`, per-milestone handoffs).

**Decision.**
- **Art.** Licensed authored art is the default for models, textures and clips, under the ADR-124 rules (CC0 or CC-BY, under `Assets/Shooter/Art/`, hash-pinned in `Tools/art-sources.json`, code-owned import). Adding an asset needs no ADR. `CREDITS.md` is generated from the manifest by `Tools/generate_credits.py`.
- **Generated code that stays.** Map layouts, building shells, collision, navigation, `SoldierMotion` and its skeleton, UI icons, decals, AO volumes and atmosphere.
- **Process, done with this record.**
  - `docs/documentation-manifest.json` and the hash check in `docs/verify_docs.py` are removed; the script still checks pages, index coverage, links and anchors.
  - `coordination.json` and `evidence-retention.txt` are removed. Runs they pinned in `Artifacts/` become candidates the next time `Clean-Artifacts.ps1 -Apply` is run by hand.
  - The M8, M9 and M10 handoffs are removed; the M11 handoff stays as the delivery log.
  - `AGENTS.md` describes a single-owner workflow.
  - The C0 and Game-v1 contract locks, the toolchain and build locks, the content-format lock and art provenance stay.
- **Removal, in later steps under this record:**
  1. Networking: the `Networking` assembly, its tests and wrapper, the Dedicated Server build target and the server fields of `build-lock.json`. Git history keeps them.
  2. Unreferenced tooling and the M1 gallery and benchmark paths.
  3. Trigger grip, motion sockets and rail positions move from the feature recipes into the weapon definitions.
  4. Generated soldier, hand and gun meshes leave the map and weapon packages (a content-format change with a lock refreeze).
  5. The weapon, soldier, hand and `material.surface` generators, their tests and fixtures, and `feature-content-lock.json` are deleted, with `docs/weapon-recipe-baseline.md` and `docs/soldier-baseline.md`.

**Consequences.**
- ADR-002 is superseded. ADR-007's generated body is superseded; its analytical IK stays.
- A docs edit no longer needs a manifest refresh.
- Until step 5 lands, the feature lock still guards the generator sources, and a brand-new weapon id still needs a recipe.
- Old evidence runs are no longer pinned by tracked files.
- Restoring multiplayer starts from git history, not from parked code.

**Step 5 as landed (2026-12-04).** Deleted: the gun, prop and soldier mesh generators (`WeaponGeometry`, `ArsenalGeometry`, `ProfileArsenalGeometry`, `LoadoutPropGeometry`, `WeaponRecipe`, `WeaponAssetGenerator`, `SoldierGeometry`, `SoldierAssetGenerator`), the weapon and soldier feature recipes, their tests, `feature-content-lock.json` with its verifiers, `docs/feature-fixtures`, `docs/feature-schemas` and the two baseline pages. `visual.geometryRecipe` and `geometryParts` are gone from the weapon definitions; every weapon needs a `licensedProp`. Links from older records to the deleted pages are plain text now.

Kept, and why:
- **Collimator and back-up iron sights** are still built from code (`Generation/Core/Weapons/WeaponSights.cs`, lifted unchanged out of the gun generator and pinned by hash in `SightGeometryTests`): no licensed model exists for them yet. They are the only meshes in the weapon package.
- **`material.surface` and the noise materials** still bake the map and team materials the map package carries, so they are not dead code. They are covered by ordinary tests, not a lock.
- **`SoldierSkeleton`, `SoldierMotion`, `SoldierInsignia`, the hand skeletons and `SoldierRecipe`'s fingerprint constants** are live.
- **`UseLicensedViewModels` and `UseLicensedSurfaces`** stay: the first-person IK path they switch to is still exercised by tests.
