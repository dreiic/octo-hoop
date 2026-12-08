# Project Overview
- Game Title: Octo Hook.
- High-Level Concept: An orange octopus swings through an oversized kitchen, releases into readable flight arcs, uses reacting household props, and lands in water. Replace arbitrary level layouts with an organic, route-first generator whose output is physically tested and progressively challenging.
- Players: Single player, offline.
- Inspiration / Reference Games: User supplied Stickman Hoop reference: https://www.youtube.com/watch?v=FjyN689e-Eg. Page fetch yielded no usable video/transcript; exact motion characteristics are NOT yet verified. During implementation review viewable footage or request a short uploaded clip before claiming a close match. Preserve Octo Hook's character, setting, water objective, and one-action controls.
- Tone / Art Direction: Existing warm, illustrated kitchen sprites, expressive octopus, orange tentacle, turquoise water. Reuse existing artwork; no new art generation required.
- Target Platform: Existing design targets iOS/Android with mouse testing; current build target is StandaloneOSX. Deliver and verify Editor/macOS functionality; phone measurements remain device-dependent.
- Screen Orientation / Resolution: Portrait, existing default 450×800. Verify 9:16, 9:19.5, 9:20 and 3:4; preserve safe-area HUD and readable upcoming hooks.
- Render Pipeline: Existing Universal RP 17.6.0, Unity 6000.6.12f1. Input System 1.20.1 active exclusively; Test Framework 1.8.0 installed.

## Agreed scope and approach
User selected route-first hybrid generation and generator plus one 20-level chapter. Prioritize proving the generator and physics before campaign expansion. Chapter definitions support later 20-level chapters, but do not produce or advertise additional chapters now.
- Selected: Compose parameterized skill motifs, vary their geometry, validate complete routes in real physics, bake accepted definitions. This balances variety and readable skill mastery.
- Alternative considered: Unconstrained procedural layout plus search offers more variety but expensive validation and frequent incoherent layouts.
- Alternative considered: Template remix is fast and reliable but visibly repetitive.
- No modifications have been made to gameplay assets in planning. No existing Assets/Plans directory was found.

# Game Mechanics
## Core Gameplay Loop
1. Read the highlighted reachable hook and upcoming destination.
2. Hold to swing, release with preserved momentum, then press again to catch the next hook or land on a reactive prop.
3. Choose a safe finish route or a more demanding optional collectible route.
4. Splash into water, improve the best of three drops, unlock the next stage; retry the identical layout immediately after failure.

### Route-first generation pipeline
Generate a challenge graph BEFORE placing obstacles or decoration. Each transition stores entry position/velocity ranges, hook and landing targets, expected interaction, exit state ranges, reserved body-clearance corridor, and timing tolerance.
- Motifs: single swing to wide water, swing-release-catch, controlled descent beneath a tray, spoon landing and launch, rebound recovery, gently moving ladle transfer, switch-before-gate passage, updraft flight, optional upper drop route.
- Use all existing gameplay object TYPES through a registered catalog across the chapter; do not force every object into every level. Decoration is classified separately and never made hookable by accident.
- Connect exit state envelopes to compatible entries, respecting gravity, reach, velocity limits, moving-anchor velocity and camera visibility. Avoid repeated identical motif sequences, regular equal-spaced hook grids, and accidental immediate goal shortcuts.
- Place obstacles around the validated travel corridor with clearance based on actual player collider dimensions; no unannounced collisions or goal hidden behind decoration.
- Place three optional drops on sampled viable trajectories. At least one finish route must not require all drops. Validate an all-three-drop route as well as the base route.
- Validate required gates as stateful prerequisites: switches must be reachable before barriers they open, and a complete route must finish with prerequisites satisfied.
- Candidate generation has a deterministic seed, generator version and physics-profile hash. Retry and published levels use saved definitions, not new randomness.
- Cheap geometry/ballistic checks only prune candidates. They do NOT prove a route; acceptance requires full-route simulation with actual controller decisions, collisions, triggers, assistance, and moving objects.
- Use bounded generation attempts and search budgets, informative rejection reasons, and a last validated fallback for the requested difficulty. Never publish an unvalidated candidate or hang indefinitely.
- Bake generation/validation in the Editor. Runtime loads accepted data and instantiates catalog prefabs in one gameplay scene; no expensive search during Play/Retry. Optional seed preview remains an Editor authoring feature in this scope.

### Fair challenge and progression
Apply MDA: physical mechanics produce timing/route-choice dynamics and satisfying mastery, rather than random punishment. Apply Flow and SDT competence: introduce a skill, let players practice, then combine it, with short recovery beats.
- Increasing overall challenge comes from action count, useful release-window width, landing precision, motion timing, and combinations. Do not change gravity or reach per level to manufacture difficulty.
- Use a rising envelope with short relief levels, not strict numerical escalation on every adjacent stage.
- Starting timing targets to calibrate against actual measurements: early stages contiguous successful release windows around 0.35–0.60 s; middle around 0.25–0.45 s; late around 0.18–0.35 s. Reject frame-perfect main routes. Validate catches and downstream landing robustness, not just first-release tolerance.
- Vary pacing, vertical offsets, object roles and route shapes within validated bounds. Complexity caps prevent small-screen clutter.
- Chapter 1 proposed sequence:
  - 1–4: Hold/release, clear water entry, then a second hook; wide recovery margins.
  - 5–8: Spoon and rebound introduction and practice; gentler consolidation stage at 8.
  - 9–12: Moving ladle introduction; fixed-to-moving transfers and precision landing.
  - 13–16: Switch/gate and updraft, introduced separately before mixing; optional upper route.
  - 17–19: Two-to-four meaningful transfers using already learned interactions.
  - 20: Readable kitchen finale combining proven motifs with a recovery opportunity, not an arbitrary gauntlet.
- The schedule may be tuned using player feedback without reducing required physical validity. Solver completion establishes feasibility, not fun; human playtesting is an acceptance requirement.

## Controls and Input Methods
Preserve hold-to-grab / release-to-fly and explicit fresh press for subsequent hooks, with the existing bounded buffer. Touch position does not aim. Mouse reproduces the same intent.
- Use only the verified New Input System. Refactor mouse press/release to InputAction callbacks; retain EnhancedTouch lifecycle events for finger tracking, rather than adding legacy Input.
- Queue physical attachment/release at fixed-step boundaries; ensure cancellation is immediate and safe when paused, disabled or losing focus.
- UI-originated presses cannot attach now or later through buffering. One finger owns the action; other fingers cannot steal it. Resume requires a fresh press.
- Highlight selection uses stable tie-breaking and hysteresis; attach to the displayed target and freeze that target until release. Released-anchor bias should expire or reset predictably.

### Physics improvement scope
The prefab already has a dynamic Rigidbody2D, continuous collision detection, interpolation, frozen rotation, CircleCollider2D and a maximum-distance DistanceJoint2D. Preserve this architecture instead of replacing it with transform-based motion.
- Centralize gravity scale, reach, start impulse, assist, maximum speed, rope tolerances and input buffer in a shared physics profile; runtime and validation consume the same configuration.
- Capture attach distance without an abrupt positional snap. Keep physical rope length steady while attached unless explicitly designed otherwise; visual elasticity remains in Tentacle.
- Preserve release momentum, including moving-pivot effects naturally supplied by the solver. Do not add an unexplained release launch boost.
- Replace world-X-based arc assistance with bounded tangential assistance based on radial geometry, desired travel direction and actual tangential velocity. Prevent energy pumping on backward swings and avoid abrupt speed clipping in normal play.
- Reset first-swing state, released-anchor history, joint connections and transient reactions on every attempt.
- Replace level-specific invisible activeAfterX/activeAboveY tuning with physically meaningful eligibility and explicit visible state for intentional locks. Preserve legacy behavior where necessary in retained old scenes.
- Inspect visual collider fit without resizing the animated silhouette every frame. Check spoon visual/collider agreement, one valid downward launch per contact cycle, pad cooldown/entry eligibility, kinematic ladle motion, and consistent air-force application per fixed step.
- Do not transform-move collision-bearing KitchenMotion objects. Leave decorative motion alone; use Rigidbody2D movement for any physical objects.
- Replace fixed left/right death bounds and overly eager 0.7 s stranded detection with definition-driven playable bounds and meaningful recoverability/grace checks.
- Tune actual motion in a small physics sandbox before expanding generation. Numeric values remain provisional until measured.

# UI
Reuse existing Canvas/uGUI and TMP fonts without unrelated restyling or font changes.

```text
LEVEL SELECT
< Back        Chapter 1: Kitchen
[01  drops] [02  drops] [03  lock] [04  lock]
[05 ...  ] ...                    [20 ... ]
                 (scrollable grid)

GAME HUD
Chapter 1 · 07/20       drops 0/3       Pause
------------------------------------------------
           unobstructed gameplay

WIN
Splash!     drops earned
[Retry] [Next]
After stage 20: Chapter complete! [Replay] [Home]
```
- Keep lock states, saved records, tutorial hints and next-level availability data-driven.
- Editor generator authoring exposes seed, stage, difficulty band, generate/validate/bake commands, candidate rejection reasons and route gizmos. Prefer a focused Inspector/menu workflow rather than a large custom tooling framework.

# Key Asset & Context
## Observed systems
- Assets/OctoHook/Scripts/OctoPlayer.cs: TryAttach, Release, SelectAnchor and IsReachable; assist currently uses body.position.x - anchor.Point.x constants; fixed death edges; per-scene anchor array.
- Assets/OctoHook/Scripts/OctoControl.cs: polling mouse/EnhancedTouch, 0.22 s buffer, UI hit filtering, Cancel releases hook.
- Assets/OctoHook/Scripts/OctoGame.cs: hard-coded Scenes array of menu plus ten stages, PlayerPrefs Course keys, state/pause/win/lose, requiredGates and three-drop records.
- Assets/OctoHook/Scripts/PortraitFrame.cs: safe-area layout, orthographic fit and horizontal look-ahead; generated bounds must configure it.
- HookAnchor.cs, Spoon.cs, MovingLadle.cs, ReboundPad.cs, AirCurrent.cs, PressureGate.cs, GlassWater.cs, WaterDrop.cs: existing interaction components to reuse and reset deterministically.
- Tentacle.cs and OctoPose.cs: visual-only motion; preserve artwork and reaction states.
- Assets/OctoHook/Prefabs/{Octo,Spoon,WaterDrop,WaterGlass}.prefab; additional props presently exist as scene objects and need reusable prefabs.
- Assets/OctoHook/Materials/OctoBody.physicsMaterial2D: friction 0.25, no restitution.
- Prefab baseline: mass 1, gravityScale 0.91, no linear damping, reach 4.75, swingAssist 3.7, initial horizontal impulse 3.2, physics step 0.02 s. These are observations, not approved new tuning.
- Assets/OctoHook/Editor/OctoInterfaceAuthoring.cs: rebuild tool hardcodes stage labels/tips and loops OctoGame.Scenes; must not regenerate the obsolete ten-card campaign accidentally.
- Assets/OctoHook/Scenes/OctoHook.unity: title/selector; ten existing stage scenes retained as legacy reference and regression fixtures.
- Assets/OctoHook/Documentation/GAME_BRIEF.md and PLAYTEST_HANDOFF.md: original controls and design context, older claims of scripted completion not reverified here.
- No console errors returned during inspection. Mobile build modules were previously reported absent; recheck when needed.

## Proposed new assets
- Scripts/Generation/LevelDefinition.cs, ChapterDefinition.cs, LevelObjectCatalog.cs, LevelPattern.cs: serializable definitions and ScriptableObject catalog/pattern assets.
- Scripts/Generation/LevelGenerator.cs: seeded motif composition, geometry placement and cheap candidate filtering.
- Scripts/Generation/GeneratedLevelLoader.cs: instantiate accepted level data, wire player/game/goal/gates/camera, and perform clean retries.
- Scripts/OctoPhysicsProfile.cs plus Settings/Generation/*.asset: shared tuned physics, catalog, patterns and first chapter.
- Editor/Generation/LevelPhysicsValidator.cs, LevelGenerationAuthoring.cs: isolated real-physics validation, replay reports, bake and debug drawing.
- Prefabs/Generation/: fixed hook, moving ladle, rebound pad, air current, pressure gate, platform/tray extracted from existing scene art/configuration.
- Scenes/GeneratedKitchen.unity: reusable gameplay shell with existing UI/audio/character styling.
- Levels/Chapter01/: twenty accepted definitions and validation metadata; no twenty new hand-built scenes required.
- Tests/Editor and Tests/PlayMode: generation, physics and campaign regression tests with appropriate assembly definitions.

## Dependency and impact analysis
AssetDatabase dependencies and reverse dependents were inspected read-only. Player script, Octo prefab, glass prefab and physics material affect all ten existing gameplay scenes. OctoGame affects title plus all ten stages. Spoon prefab is used in SpoonHop and KitchenDash. Before implementation edits, refresh dependency/dependent analysis for each affected asset, including newly extracted prop sources. Do not edit package source, change Unity version, add compatibility defines, or introduce unrelated packages.

# Implementation Steps
1. **Baseline and reference checkpoint.** Files: Documentation/PHYSICS_AND_GENERATION.md; inspect gameplay scenes and shared-prefab overrides. Record short trajectories, release speeds, rope error and prop behavior in a sandbox; obtain viewable reference footage before claiming reference fidelity. Capture old scene/save behavior. Dependency: approved plan.
2. **Shared physics and deterministic input lifecycle.** Files: OctoPhysicsProfile.cs, Settings/Generation/Physics.asset, OctoPlayer.cs, OctoControl.cs; Octo.prefab only where inspection proves necessary. Implement bounded geometry-based assist, stable anchor targeting, queued actions, momentum-preserving release and complete reset. Do not broadly retune global Physics2D settings without measured need. Test isolated swing/release before proceeding. Dependency: Step 1.
3. **Reusable physical object catalog.** Files: Prefabs/Generation/*, LevelObjectCatalog.cs, affected interaction scripts. Extract existing art/collider assemblies with references intact; identify entry/exit envelopes and placement limits per object. Add deterministic level-local motion phases and reset paths for ladles, air, pads and gates. Add validation context that can use real interaction callbacks without UI/audio/saving side effects. Dependency: Step 2 and source-asset impact analysis.
4. **Data and reusable scene shell.** Files: LevelDefinition.cs, ChapterDefinition.cs, LevelPattern.cs, GeneratedLevelLoader.cs, GeneratedKitchen.unity, OctoGame.cs, PortraitFrame.cs. Separate game state initialization from level construction so input starts only after all references are bound. Use data-driven bounds and camera framing; loading/retry clears old instances, pickups, gate state, buffered actions and motion clocks. Keep legacy scenes loadable for regression. Dependency: Steps 2–3.
5. **First generator proof.** Files: LevelGenerator.cs, initial pattern assets and LevelGenerationAuthoring.cs. Compose static swing and catch motifs with deterministic seeded variation, clearance, three drop placements and rejection diagnostics. Produce a small set of varied candidates before campaign integration. Dependency: Steps 3–4.
6. **Actual physics validator.** Files: LevelPhysicsValidator.cs, validation report/replay data and tests. Build isolated local PhysicsScene2D sandbox using real gameplay prefabs and a side-effect-free validation session. Advance fixed ticks with the same profile/controller/interaction logic; disable only rendering/audio/UI side effects, not movement or collision behavior. Ensure only sandbox state is advanced and world simulation settings/Editor scene setup are restored after success, exception or cancellation. Search bounded sequences of press/release decisions using the actual selection policy, carrying velocity, timer, moving-phase and gate state between segments; validate full routes rather than disconnected successful edges. Measure contiguous success windows with perturbed timings and phase samples. Store reproducible replay traces and reject unsafe/fragile candidates. Dependency: Steps 2–5. Gate: several varied static-route candidates pass replay and human playtests before more motifs.
7. **Organic variety and prop motifs.** Files: generator/pattern/catalog assets and validator. Add spoon, rebound, ladle, tray, gate and air motifs progressively; validate each independently then composed. Add optional routes, recovery opportunities, repetition penalties and stage complexity limits. Revalidate after any physics change using profile/version hashes. Dependency: Step 6.
8. **Bake chapter 1.** Files: Levels/Chapter01/*.asset and Chapter01.asset. Generate twenty stages following the learning schedule, select measured difficulty bands, bake reproducible definitions and replay evidence. Curate readability and variety; regenerate weak candidates instead of padding the campaign. Dependency: Step 7 and human feedback on a representative early/middle/late sample.
9. **Campaign integration.** Files: OctoGame.cs, OctoHook.unity, GeneratedKitchen.unity, OctoInterfaceAuthoring.cs, build settings and chapter assets. Replace scene-index-based primary campaign flow with chapter/level IDs; add twenty-card scrollable selector and correct tutorial/HUD/results. Preserve old Course records untouched; use versioned generated-campaign keys without silently mapping unrelated old stage progress. Existing sound/music/haptics preferences remain. Ensure authoring rebuild respects the catalog. Dependency: Step 8.
10. **Final verification and handoff.** Files: Tests/*, Documentation/PHYSICS_AND_GENERATION.md, TEST_CHECKLIST.md and PLAYTEST_HANDOFF.md. Run complete chapter replays, randomized-seed validation stress checks, scene/save lifecycle tests, aspect-ratio checks and macOS smoke build if available. Report measured physics/difficulty values and human feedback separately; list device and reference-fidelity checks still pending. Dependency: Steps 1–9.

# Verification & Testing
## Automated Edit Mode
- Same seed + generator version + profile hash yields identical level data; generate never mutates Unity's global random state.
- All twenty definitions contain valid prefab references, bounds, safe spawn, reachable first action, one water goal and exactly three uniquely identified drops.
- Gate graph is acyclic where required and switches are not trapped behind their own barriers.
- Collider clearance and object count caps hold; invalid candidate/attempt-budget exhaustion produces diagnostics, not a published layout.
- Difficulty bands and motif repetition limits tested over at least 100 seeds per band; expensive physical validation can be spread across an offline batch with an explicit budget/report.
- Physics changes invalidate previous validation evidence; retry never selects another seed.

## Play Mode / real physics
- Static and moving-hook attachment has bounded rope error and no positional teleport; release preserves velocity within numerical tolerance; normal swings do not repeatedly hit hard speed caps.
- Same input replay at fixed physics tick produces consistent outcomes across 30/60/120 render-fps tests on the same platform; cross-platform bitwise determinism is not promised.
- Full completion replay succeeds for each of 20 baked levels, including gate prerequisites; all-three-drop replay succeeds too.
- Timing-window sweeps perturb multiple action times, not only the initial release; moving motifs include plausible start delays/phases. Base-route windows satisfy the calibrated stage-band threshold.
- Actual highlighted-hook policy used in validation; no privileged attachment to offscreen, obstructed or out-of-range targets.
- Spoon side brushes do not launch; downward landing launches once/contact cycle; pads do not repeatedly boost overlapping contacts; moving-body hooks use correct local coordinates.
- Pause, focus loss, disable and UI touches cancel safely; second finger cannot steal control; resume requires fresh press.
- Retry restores player, gates, motion phases, pickups, camera and input. Win is one-shot; insufficient gate state prevents completion; validator does not alter PlayerPrefs or trigger real scene loads.
- Validation cancellation/error restores scene setup, time scale and simulation configuration and leaves no sandbox objects or Editor dirtiness.

## Human acceptance and presentation
- Play early (1–4), middle (9–12), late (17–20) samples and all new mechanic introductions; log retries, perceived unfairness, unclear target choices and repeated-looking layouts. Adjust generator rules based on findings.
- Verify upcoming hooks and goal remain legible at all target portrait ratios; no HUD blocking action; visible pressure-switch affordances explain gating.
- Ensure difficulty rises overall with deliberate relief beats and optional-drop challenge; do not label solver success as evidence of enjoyment.
- Compare swing speed buildup, rope firmness, flight arc and release responsiveness to viewable user reference footage. If footage cannot be viewed, clearly report that close reference matching is unverified and request a clip for final tuning.
- Test selector locks, Continue, Next, Retry, Home, stage-20 completion, persistence and audio preference carryover on fresh and existing saves.
- No missing scripts/materials or console errors. Mobile input feel/performance/haptics require real-device verification and are not established by an Editor run.
