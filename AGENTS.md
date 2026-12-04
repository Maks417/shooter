# Shooter implementation rules

Repository: C:\Job\shooter. This is a Unity 6 URP military FPS under UnityProject: offline Team Deathmatch against bots, drawn with licensed authored art over code-generated maps (ADR-160).

**Read before editing:**
1. docs/next-playable-build.md, the only page that tracks current status, open tasks and the order of remaining work.
2. docs/vision.md and docs/architecture.md.
3. The feature page for your task; docs/adding-content.md when adding art, weapons, props or sound.
4. docs/acceptance.md, for gates and scenario IDs, when the task touches a gate.

History lives in git, not in the docs tree.

**Scope:** offline Team Deathmatch, with one human and local allied and enemy bots in one client process. It ships as a Windows installer that upgrades an existing install in place and keeps settings and controls (ADR-041); ZIPs are internal artifacts. There is no networking and no server build (ADR-076, ADR-160); do not add transport hooks or `UNITY_SERVER` guards.

Simulation stays the single authority and Presentation stays read-only.

## Working rules

**One owner.** The owner decides scope and reviews results in play. Work on a branch, merge to `main` when the checks pass, and delete the branch. Parallel sessions share one checkout: before starting, check for other sessions, the next free ADR number and the Unity lock.

**Frozen contracts.** C0 and Game-v1 are frozen (`contract-lock.json`, `game-contract-lock.json`). Changes to units, seeds, hit poses, schemas or contract layout need an ADR plus migrated fixtures before any consumer depends on them.

**ADRs.** Write one for a design decision that changes behaviour, a format, a contract or the art rules. Adding a licensed asset, tuning data or fixing a bug needs no ADR. Never rename an ADR heading.

**Fresh checkout.** Use Tools/Configure-Unity.ps1 with the locked editor first. It prepares the hash-pinned Core RP curation (ADR-013). Never edit installed packages, Library payloads or the curated package to bypass provenance checks.

## Hard requirements

**Art:**
- Models, textures and animation clips are licensed authored art: CC0, CC-BY 4.0 or CC-BY 3.0 only, redistributable, only under `UnityProject/Assets/Shooter/Art/`, each file hash-pinned with author, source URL and license in `Tools/art-sources.json` (ADR-124). Nothing paid, nothing with unclear authorship (the repo is public).
- No AI image textures.
- Import settings are code (postprocessors). `CREDITS.md` is generated from the manifest.
- Map layouts, collision, navigation, upper-body motion, UI icons and decals are generated from code and must stay deterministic.
- Fonts and the audio bank are named, provenance-recorded exceptions (ADR-066, ADR-062/096).
- Nothing unpinned ships: the player build rejects art missing from the manifest.

**Performance:** Unity URP, C# and HLSL. Native 720p Low at 30 FPS on the reference machine is the gate, and 60 FPS is a separate stretch. The reference machine is a Ryzen 5 4600H with integrated Radeon, 16 GB DDR4-3200 and NVMe.

**Gameplay:** collision, navigation, hit volumes and weapon behavior are identical across quality tiers, on a fixed 60 Hz simulation. Make no performance or realism claim without actual evidence. Use the exact editor and packages pinned in toolchain-lock.json and build-lock.json, and never upgrade the toolchain during feature work.

## Verification and completion

**Checks:**
- **Docs:** run `python docs/verify_docs.py` (links and index coverage) and, for fixture changes, `python docs/fixtures/verify_fixtures.py`.
- **Pure lanes:** run Tools/Test-All.ps1.
- **Art:** run Tools/Test-SourceProvenance.ps1 and `python Tools/generate_credits.py --check`.
- **Unity, build and benchmark:** run the relevant wrappers described in docs/bootstrap-runbook.md. Each covers only its documented scope.
- **Delivery:** Tools/Deliver.ps1.

**Evidence:**
- Builder, smoke and package PASS are not gameplay evidence.
- Missing tools, hardware or counters mean Pending, never PASS.
- Never edit generated payloads, goldens or locks by hand just to pass tests.
- Measure reference-machine performance in the release player, not the editor.

**Before finishing:** required checks pass, no out-of-scope files changed, and the work is merged to `main`. Update the affected docs with real code paths, and status only in docs/next-playable-build.md. State actual failures and pending checks. Do not relax requirements to close a milestone.
