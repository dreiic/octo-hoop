# Octo Hook - first playable slice

Owner: Edis Dreic. Prepared 2026-12-07. This is the implementation brief for the receiving Unity assistant, not a claim that a Unity build already exists.

## Product

A tiny orange octopus travels through an oversized household kitchen, swinging by one stretchy tentacle and using reacting household objects to reach water. Ultimately the journey leads to the sea; the first delivery is the kitchen only. The game is an original character/world concept inspired by the accessible hold-and-release control pattern of swinging arcade games.

The player's repeated experience is: see a reachable attachment point, hold to swing, judge the release, fly onto the next object, and finally splash into a glass. A wooden spoon reacts to a landing and launches the octopus. Enjoyment should come from timing, motion and understandable object reactions.

## Scope and ownership of decisions

Deliver three polished small levels in the existing Unity project. Choose routine implementation details yourself using the actual installed packages. Record significant choices in a short project note. Ask only for a missing consequential decision or a paid external purchase. Do not silently replace the game concept, title, perspective or supplied character.

Use the actual project on the user's machine; the screenshot shows Unity 6000.6.12f1 on macOS and a 2D scene containing Main Camera and Global Light 2D. This suggests a 2D setup, but the render pipeline and package versions must be inspected. Reuse a compatible existing renderer. Do not change the Editor version as part of routine implementation.

## Presentation and platforms

- Portrait iOS/Android; mouse support for Editor testing.
- Side-on orthographic 2D gameplay. Softly shaded sprites supply a 2.5D appearance.
- Reference composition is 1024x1536 (2:3); adapt it to phone ratios rather than stretching it.
- Design the initial camera at 9:16, then check 9:19.5 and 9:20 as well as a wider 3:4 preview.
- Maintain playable width and keep essential anchors/goal inside safe visible bounds. Extend/crop the distant background instead of nonuniformly scaling characters.
- Keep level 1 on one readable screen if possible. For a longer level use a restrained camera that shows the upcoming target before the player needs it.
- The title is **Octo Hook**. PLIP visible in the reference is an obsolete label, not a second brand.

## Player and controls

One active touch, one action. A press beginning on UI must not start a hook. A normal press outside UI attaches to the highlighted valid anchor. Holding maintains attachment. Releasing detaches while preserving the physical velocity. The location and pressure of the touch are not gameplay controls in this version.

Use the existing input setup if workable. Prefer the installed Input System for new input work, with correct UI EventSystem integration, but do not break an existing project by changing input settings blindly. A left mouse button must produce the same gameplay intent in the Editor. Track the active pointer/finger so another finger cannot steal or cancel its hook.

Cancel hooks on pause, touch cancellation, focus loss and scene reset. Resume requires a fresh press. Button actions must not leak their release into a new gameplay action. Decide how a held press with no current anchor behaves; a short, visible, bounded buffer is acceptable, but avoid unexplained automatic retargeting.

### Anchor selection

Register explicit HookAnchor components, never arbitrary scenery colliders. Consider only in-range, visible, enabled, unobstructed anchors. Prefer the highlighted intended forward/upward target; use a stable deterministic tie-break. Show the selection before attaching. Freeze the target until release. The player should be able to predict the attachment from the displayed highlight.

### Physical movement

Use Rigidbody2D and suitable 2D colliders/joints. Start with one compact player collider, gravity and a maximum-distance joint. Use the actual actor-to-anchor distance at attachment to avoid an abrupt snap. Configure local/world anchor coordinates deliberately, especially for a moving ladle. Release removes the joint without zeroing velocity. Do not move a dynamic Rigidbody2D by directly writing its Transform every frame.

Keep modest controllable arcade assistance separate from the physical constraint. A small launch impulse at spawn or a bounded tangential assist can prevent a dead first swing. Do not add unlimited acceleration that hides bad level geometry. Expose tuning values in a configuration asset or serialized fields.

Possible starting ranges to tune, not validated constants: player visible diameter 0.7-1.0 world units, hook reach around 3-4.5 units, comfortable swing speed around 5-10 units/sec. The receiving assistant must tune these against real reachable routes. Record the resulting settings after testing.

## The signature spoon

The spoon sits on a cork pivot, handle to the left and bowl to the right. Its art, collision shape and trigger volume must agree. A valid downward landing near the handle depresses it, animates the bowl upward and sends the player in the intended upward-right direction. Use a short predictable animation and a bounded impulse initially; a fully simulated spoon/fulcrum assembly is unnecessary for this slice.

Give the spoon one launch per contact cycle with a cooldown. Sideways brushing must not trigger repeated boosts. Restart returns it to its authored pose. Tune the outgoing arc so the next hook target or goal is reachable. Visual reaction should explain the launch.

## Water goal and collectibles

The destination is a rounded glass containing turquoise water. Build two side-wall colliders and a bottom collider, with no collider sealing the top. Put the goal trigger inside the water. Layer the water, player and transparent glass rim so the octopus appears inside the glass. A procedural simple water surface and a small splash are enough; no fluid simulation package is required.

Goal success is one-shot per attempt. It releases the hook, stops gameplay input, plays a happy squash/splash and opens the result UI. Falling outside the playable bounds causes a gentle failure transition and a quick retry. There is no drowning timer or injury animation.

Each level has three water-drop pickups on a plausible route. Each pickup counts once; retry restores all pickups and the attempt count to zero. At a successful completion save best collected drops for that level and unlock the next level. Winning does not require collecting every drop.

## Three authored levels

| Level | Purpose | Required experience |
|---|---|---|
| 1 - First Splash | Learn hold/release | One or two fixed hooks, wide safe landing, clear glass; no spoon skill gate |
| 2 - Spoon Hop | Learn the signature reaction | One reachable hook, controlled landing onto spoon handle, launch to glass or next hook |
| 3 - Kitchen Dash | Combine skills | A fixed hook, one gently moving ladle anchor, a spoon and a slightly more demanding release |

Timing goals to test rather than guarantees: level 1 about 10-20 seconds, levels 2-3 about 20-40 seconds once understood. Ensure a successful route exists on each level at the actual physics settings. A narrow frame-perfect input window is not appropriate for this first experience.

## Screens and flow

Title screen: Octo Hook, character illustration, Play and a small Settings button. Play starts the next unlocked level, or level 1 on a fresh save. A compact level selector may show the three authored levels and collected drops.

HUD: current level out of three, 0/3 drops and a pause button. The reference's 1/12 is illustrative; do not imply twelve levels exist. First level tutorial: `Drži da se zakačiš. Pusti da poletiš.` Show a small animated touch/release cue, dismiss after the successful action.

Pause: resume, retry, settings and home. Win: collected drops, replay and next; after level 3 show that the demo is completed and allow replay. Failure: quick restart, with a readable brief reaction instead of a long modal. Aim for retry readiness within about 0.8 seconds.

Settings: working sound/music/haptics toggles with saved state. If music or native haptics is unavailable, expose that honestly or leave the unavailable control disabled; do not add decorative controls that do nothing. Editor testing does not establish that device haptics works.

Use native editable text and buttons; keep HUD inside Screen.safeArea. Do not bake UI text into background artwork. Use a font that supports the shown Serbian Latin characters and whose usage rights are appropriate.

## Game feel

Render the long tentacle in orange with a peach underside, a rounded tip/suction attachment and a subtle elastic visual response. Its visible endpoints must follow the player and selected anchor. Keep visual stretch separate from the physics constraint. Avoid a final presentation consisting of a thin white rope.

Give the player a small idle motion, a directional lean in flight, modest squash on landing and a happy goal reaction. Animate only visual child objects so collision shapes remain stable. Use restrained sparkles and readable pickup feedback. Short suction, release, bounce, pickup and splash sounds should have independent manageable volume. No lengthy dramatic animations interrupt a fast retry.

## Technical structure

Prefer small focused components: input intent, player motion/hook, tentacle visual, anchors, spoon, goal, pickups, game flow, UI and persistence. Level definitions and prefabs should allow routine editing without changing gameplay code. Keep Editor-only helpers under an Editor folder. Save proper scenes and prefabs with references wired; avoid rebuilding the entire game from a giant runtime script on every launch.

Suggested directories under Assets/OctoHook: Art, Audio, Materials, Prefabs, Scenes, Scripts, Settings, Documentation and optional Tests/Editor or Tests/PlayMode. Use English code identifiers and brief Serbian Latin delivery notes. Follow actual installed Unity APIs and do not introduce deprecated APIs merely from memory.

Target responsive 60 fps on a representative phone, but do not claim a measured rate without a device measurement. Avoid per-frame asset creation and unnecessary allocations in tentacle rendering. Limit transparent overdraw, cap particle counts and keep sprites reasonably sized. Retain a list of original PNGs and import choices so later optimization can be deliberate.

## Explicitly deferred

Advertising SDKs, purchases, accounts, cloud saves, multiplayer, leagues, daily content, a large skin shop, extra worlds, realistic rope collisions/wrapping, fully simulated water and procedural level generation. Preserve room for them without implementing empty elaborate frameworks. A testable and attractive core slice is the present delivery.

## Definition of done

All three levels are saved, visibly styled and independently playable. The player can start, swing, release, collect, fail, retry, pause and win. Progress persists. There are no compilation errors, missing materials/scripts or repeated exceptions. Available checks are reported with evidence and remaining device checks are explicit. The receiving assistant identifies the exact scene to open and how to play it.
