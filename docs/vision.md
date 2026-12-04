# Vision, scope and requirements

This page holds scope and requirements. Current state and remaining work are in [next playable build](next-playable-build.md). The visual quality target is in [visual direction](visual-direction.md).

## Product

A grounded, modern-world military FPS. Models, textures and animation clips are licensed authored art; map layouts, collision, navigation and upper-body motion are generated from code ([ADR-160](decisions.md#adr-160--accepted-licensed-art-first-retired-character-and-weapon-generators-networking-removed-lighter-process)).

Realism means believable scale, silhouettes, material response, motion, lighting and feedback. The owner's quality target is Battlefield V, Bodycam and Warface ([VD0–VD9](visual-direction.md)). Parity is an aspiration that needs named review, not a claim. If the target conflicts with the art rules or the Low budget, the owner decides. Nothing is reduced automatically.

## First release

The first release is **one human with local allied and enemy bots, entirely offline on the player's PC**. Online play, LAN, an external server, hosting and online services are deferred. Under [ADR-076](decisions.md#adr-076--accepted-offline-only-scope-and-bounded-local-evidence) (2026-11-16):
- **Networking is removed.** The `Networking` code and the Dedicated Server target were deleted under [ADR-160](decisions.md#adr-160--accepted-licensed-art-first-retired-character-and-weapon-generators-networking-removed-lighter-process); git history keeps them.
- **Server gates are Parked, not Pending.**

Simulation stays the single authority and Presentation stays read-only.

In the game, the main menu selects:
- a map: Old Town, Harbour or Oil Depot ([maps](features/tdm-map-layouts.md));
- Team Deathmatch;
- a team size: 5v5, 8v8, 10v10 or 15v15;
- settings.

The other systems:
- [Team Deathmatch rules](features/team-deathmatch.md) (150 enemy kills or 15 active minutes, then results);
- the [shell and Armory](features/game-shell.md);
- a local [career](features/career.md).

Delivery is a **Windows installer**. Running a newer installer updates the installed game in place and keeps settings, controls and the installation identity ([installer](features/windows-installer.md), ADR-041). ZIPs are internal artifacts only.

## Requirements

| ID | Requirement | Accepted by |
|---|---|---|
| R01 | Unity 6, URP, C# gameplay and generation, HLSL shading on the locked toolchain | Clean Client build |
| R02 | Licensed authored art by default: CC0 or CC-BY models, textures and clips, each file pinned in `Tools/art-sources.json` ([ADR-124](decisions.md#adr-124--accepted-licensed-authored-art-track-characters-first), [ADR-160](decisions.md#adr-160--accepted-licensed-art-first-retired-character-and-weapon-generators-networking-removed-lighter-process)); never AI image textures, paid or non-redistributable files | Provenance scan and art-source manifest |
| R03 | Generated map meshes, collision, navigation, decals, icons and motion caches are allowed | Cache manifests name generator and inputs |
| R04 | Reference: Ryzen 5 4600H integrated Radeon, 16 GB DDR4-3200 (two slots), NVMe | Hardware report records adapter, driver, channel mode and power |
| R05 | Native 1280×720 Low at 30 FPS; 60 FPS is a stretch | [Performance](performance.md) gates on reference hardware |
| R06 | Quality profiles and repeatable benchmarks | Profiles and workload fixtures |
| R07 | Collision, cover, hit volumes, AI visibility and weapon rules are identical across graphics profiles | Cross-profile simulation tests |
| R08 | Reproducible, versioned generation, done outside gameplay | [Generation](generation.md) and cache tests |
| R10 | Modern weapons, soldiers (licensed authored bodies and clips), environments, AI and FPS combat | Feature acceptance tests |
| R11 | Offline TDM at every catalog size, with safe respawn and immutable results | [TDM01–TDM08](acceptance.md#m9--team-deathmatch), REL02 |
| R12 | Distinct packaged maps, each supporting every catalog size | [MAP01–MAP03](acceptance.md#m10--maps-shell-and-settings), REL01 |
| R13 | Real menus, pause, settings, scoreboard and results; persistent settings that actually apply | UI01–UI02, SET01–SET02 |
| R14 | Source-matched installer with offline install and in-place upgrade | [REL01–REL06](acceptance.md#m11--release), INS01–INS06 |
| R15 | Reference-comparable visuals against the approved comparison set | VD0–VD9 named owner review |

Two occupied memory slots do not prove dual-channel operation.

## Art boundary

Licensed authored art is the default ([ADR-160](decisions.md#adr-160--accepted-licensed-art-first-retired-character-and-weapon-generators-networking-removed-lighter-process)). How to add a file is in [adding content](adding-content.md).

**Licensed art rules** ([ADR-124](decisions.md#adr-124--accepted-licensed-authored-art-track-characters-first)):
- CC0, CC-BY 4.0 or CC-BY 3.0 only, and redistributable (the repo is public). Nothing paid, nothing with unclear authorship (for example Fuse or Mixamo characters re-uploaded under a CC label).
- Files live only under `UnityProject/Assets/Shooter/Art/`.
- Every file is hash-pinned with author, source URL and licence in `Tools/art-sources.json`; CC-BY packs carry an attribution line, and `CREDITS.md` is generated from the manifest.
- Import settings are owned by code (postprocessors), not by hand-edited `.meta` values.
- No AI image textures.

**Still generated from code:**
- map layouts, building shells, collision and navigation;
- upper-body soldier motion and IK over the authored body (`SoldierMotion`);
- UI icons, emblems and installer art;
- decals, ambient-occlusion volumes and atmosphere.

Generated output must be deterministic and carry provenance. Low detail uses simplified meshes, not billboards.

**Fonts and sound.** UI uses allowlisted fonts ([ADR-066](decisions.md#adr-066--accepted-non-commercial-ui-typeface-bank-barlow-condensed)). Combat audio is a provenance-recorded stereo PCM bank for non-commercial builds ([ADR-062](decisions.md#adr-062--accepted-stereo-foundauthored-combat-wav-bank-and-per-kind-distance-t089), [audio](features/audio.md)). Audio extracted from commercial games is out of scope.

## Non-goals

The first release excludes:
- open world, vehicles, aircraft, structural destruction or deformable terrain;
- cinematic faces, lip sync or full cloth simulation;
- licensed brands or ranked matchmaking;
- online or account-bound progression (the local career of [ADR-108](decisions.md#adr-108--accepted-career-ranks-unlocks-buffs-and-local-service-record) is the one exception);
- console, mobile or VR;
- photoreal skin or ray tracing;
- PhysX lockstep, whole-world ray marching or a custom engine.

Factions and kit are fictional. Weapons use real-world names but no brand assets. Player capsule defaults are 1.8 m standing and 0.32 m radius, with walk at 3.5 m/s and sprint at 5.5 m/s. All tuning lives in versioned data.
