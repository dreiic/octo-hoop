# Sequential implementation stages

The first request authorizes completing A-D in sequence. These are internal milestones for a polished three-level slice. A short greybox is useful during tuning but is not the final delivery.

## A - Inspect, import and create the working scene

1. Inspect Unity version, renderer, installed packages, input mode and Console.
2. Read all handoff documentation and the manifest. Inspect the concept visually.
3. Configure the three supplied runtime textures and slice the nine props.
4. Set up an isolated OctoHook scene under Assets/OctoHook/Scenes using the existing compatible 2D renderer.
5. Create editable configuration, correctly layered sprites, a portrait camera and a minimal native UI.
6. Preserve unrelated scenes/settings. Make helper actions idempotent if you create a rebuild/import menu.

Gate: clean compilation, correct transparent sprites and no entire sprite sheet shown as a prop. In Game view the character and kitchen art are visible with readable scale.

## B - Playable hold/release and first level

1. Implement input intent for touch and Editor mouse with UI exclusion.
2. Implement a compact physical actor, explicit anchor selection and stable hook/release.
3. Render the procedural orange tentacle; detach gracefully.
4. Build First Splash with an actual reachable goal and a gentle launch.
5. Add death bounds, immediate retry, three optional drops and single-fire goal success.

Gate: prove hold attaches, release preserves velocity, a manual route can reach the glass, retries reset state, UI interaction does not attach a hook and no errors appear in the Console. Compile success alone is insufficient evidence of playability.

## C - Spoon, moving anchor and three authored levels

1. Create the spoon prefab with separate art, pivot, collision and launch trigger.
2. Tune a repeatable spoon launch from a valid landing without repeated trigger boosts.
3. Build Spoon Hop and Kitchen Dash around proven reachable arcs.
4. Add one gently moving ladle anchor to level 3 only; use correct moving-body/local anchor handling.
5. Add progression, a clean level selector or equivalent replay access, and local saved best-drop records.

Gate: each level can be started, finished and replayed. Spoon and moving ladle reset reliably. Repeated goal callbacks cannot skip levels or double-count progress.

## D - Visual finish, audio, responsiveness and verification

1. Compare Game view against the art target; improve scale, hierarchy, spacing and cohesion.
2. Complete title, HUD, pause, settings and completion UI with real working controls.
3. Add restrained character lean/squash, pickup feedback, subtle water/splash, gentle transitions and basic sound.
4. Check portrait safe areas, wide/tall framing and correct font characters.
5. Exercise the checklist. Fix actual observed failures, then report evidence and remaining device checks.
6. Save scene/prefabs/assets and describe exactly how the user opens and plays them.

Gate: an attractive small experience that can be put in front of testers, with no missing assets, dead controls or unreported validation gaps.

## Later iterations after the user plays

Work on one observed issue at a time. Preserve a working checkpoint. Do not rewrite the architecture for a minor art or tuning change. Useful priorities: hook prediction, release arc, spoon readability, camera framing, retry speed, then new content. Monetization follows validation of the playable core.

## Reporting template for the receiving assistant

Scene to open:
Controls:
Implementation completed:
Observed checks performed:
Device/build checks not yet performed:
Assets still temporary or missing:
Next three improvements:

Write concise Serbian Latin notes for the user. Do not report 60 fps, mobile compatibility or completed playthroughs unless measured or exercised in the relevant environment.
