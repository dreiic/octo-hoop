# Physics-aware generation

## Baseline measured in Unity 6000.6.12f1
FirstSplash, original Octo prefab, hold approximately 0.65 seconds then release:
- Maximum observed speed: 6.309336 world units/s.
- Maximum positive rope-length error: 0.0000004768372 world units.
- Release velocity: (5.50, 0.47).
- Immediate velocity change on release: zero.

The existing maximum-distance joint is already stable and release already preserves momentum. The requested improvement should therefore focus on predictable assistance, target selection, reach-aware geometry and fair timing windows, not replace the joint or add an artificial release impulse.

Reload Domain was enabled with the user's explicit approval to allow automated Play Mode tests. Other Play Mode options were preserved.

Neither supplied YouTube URL exposed usable video frames or transcript through the available reader. Exact Stickman Hoop motion matching remains unverified; an uploaded clip is needed for that comparison.

## Delivery checkpoint
The approved plan intentionally gates chapter expansion on a physically validated static generator proof and player feedback. Existing ten-stage campaign and its save records are retained until the new generator has passed that checkpoint.

## Implemented proof
- All ten gameplay object types are registered in `Settings/Generation/KitchenCatalog.asset`. Existing scene assemblies were copied into independent prefabs; legacy objects were not replaced.
- `Scripts/Generation/LevelGenerator.cs` produces seeded route-first static candidates for stages 1–4. These are proof stages, NOT a completed chapter. Spoon, moving-ladle, gate, air and recovery motifs are catalogued but not enabled in generation until the next milestone.
- Real `PhysicsScene2D` validation uses the actual player motor, highlighted target selection, maximum-distance joint, collisions, water and pickup callbacks. No teleporting, privileged hook targeting or approximate ballistic-only acceptance.
- Validation searches bounded fixed-tick hold/release sequences, measures each action's contiguous timing window and rejects routes that fail simultaneous small release/catch perturbations. Three drops are placed on a physically completed witness trajectory and replayed.
- Only accepted definitions are saved. Physics/profile or layout edits invalidate acceptance. Generator version currently 1. Candidate geometry and motion are varied with a local `System.Random`, not Unity's shared RNG.
- Generated courses use a shared physics profile: gravity scale 1.05, reach 4.75, tangent start impulse 3.2, assistance 2.2, assisted-speed target 6.4, emergency speed cap 13, input buffer 0.22 s. These values are provisional pending player feedback.
- Physical rope length is constant while attached on generated courses. Assistance is bounded by radial geometry and relative tangential speed, rather than world-X thresholds. Released-hook penalty expires and selection has hysteresis.
- Mouse input uses InputAction callbacks and touch uses finger lifecycle events. Actions are applied on fixed ticks; UI presses, pause and focus loss cancel safely.
- Legacy scene physics retains its old assistance tuning until the new campaign is approved. The input implementation is shared; only the new preview currently has the new physics profile.

## How to play/reproduce
1. Open `Assets/OctoHook/Scenes/GeneratedKitchen.unity` and press Play.
2. Hold left mouse button (or one touch) outside UI to grab the highlighted ring; release to fly. For a transfer, press again to catch the next ring. Drops are optional; the finish is the water.
3. On `Game`, change `GeneratedLevelLoader.Definition` to `Assets/OctoHook/Levels/Prototype/Preview01.asset` through `Preview04.asset` in Edit Mode to try another proof. The loader rebuilds saved preview geometry when the definition's layout hash differs. Retry reloads the same preview, never a different seed. Home returns to the retained original menu. Preview wins do not write old course scores or unlocks.
4. `Octo Hook > Generator > Validate static proof` runs a bounded batch and saves only physically accepted prototypes, automatically entering and exiting Play Mode.
5. `Octo Hook > Generator > Verify saved prototypes` runs deterministic-seed checks and complete aspect/timing replays without regenerating levels. `Show last validation report` displays the latest result for the Editor session.
6. Public candidate API accepts a seed and proof stage. Expanding beyond stage 4 is explicitly rejected until prop-pattern generation is implemented and validated.

## Verification evidence
Latest batch accepted all four proof stages. Stage 4's first candidate was rejected for compounded timing fragility; the next seed passed. This is intentional rejection, not a hidden layout workaround.
- Preview 1: seed 1931; measured minimum single-action window 0.46 s.
- Preview 2: seed 3862; 0.46 s.
- Preview 3: seed 5793; 0.46 s; two-hook full route.
- Preview 4: seed 8091; 0.30 s; two-hook full route.
- Each accepted route also passed the corners of a ±0.04 s multi-action release/catch jitter box. These samples do not establish every continuous combination in a larger timing region.
- Final verification passed **400 deterministic seed pairs** (100 seeds in each proof stage) and **24 complete real-physics replays**: four saved levels at 9:16, 9:19.5, 9:20 and 3:4, plus combined timing variations. All aspect witness replays finished with all three drops. Seed tests verify geometry determinism, not physical acceptance for all 400 seeds.
- Normal Game View mouse-input test passed UI-origin blocking, pause cancellation, fresh-press resume, hooking and water completion with **two** drops, confirming a finish does not require all three.
- World layout was visually checked: octopus at the forward platform lip, readable hook above, drops along travel and open water goal below/right.
- Game View capture retained at `Documentation/PreviewRuntime.png` (946×2048). The available image viewer could not resolve Unity 6000.6's new entity identifier, so actual runtime UI pixels were not visually reviewed here. The runtime layout remains a player-review item.
- All source edits were compiled successfully. Temporary test runner removed; Editor left outside Play Mode.

## Issues found and fixed
- A centered spawn platform trapped the initial tangential swing against the counter. Generation now places spawn at the forward lip; it does not hide this with extra acceleration.
- Single-axis release windows hid a two-hook chain whose timing errors compounded. Acceptance now includes simultaneous hold/catch perturbations and rejects fragile witnesses.
- Preview catalog/profile bindings were found null after a scene reload. Both references were reacquired from the saved assets, explicitly rebound and saved before the final passing verification.

## Pending user feedback / next milestone
Please play the one-hook and two-hook proofs and describe swing speed, release responsiveness, target clarity, landing fairness and whether the catch timing feels enjoyable. An uploaded reference clip is still needed to compare actual Stickman Hoop motion; both YouTube links yielded no viewable footage here.

After that checkpoint: implement deterministic fixed-tick prop motion, parameterized prop motifs and recovery/optional-route patterns; curate and validate one 20-level chapter; integrate its selector/progress. These steps have **not** been delivered yet. Phone touch feel, device performance/haptics, 30/60/120 render-rate equivalence and a macOS standalone smoke build also remain unverified.
