# Octo Hook - first testing checklist

Mark each item PASS, FAIL or NOT TESTED, plus the environment used. The starter pack itself has not been executed inside Unity. Editor compilation does not prove phone behavior.

## Controls and hook

- Press outside UI attaches to the highlighted reachable anchor.
- Hold keeps the same anchor even if another becomes closer.
- Release produces continuous motion without an artificial full stop or large snap.
- Press on pause/home/settings never starts a hook.
- The initial mouse click on Play does not unexpectedly hook the player.
- A second touch cannot steal the active touch or leave the tentacle stuck.
- Losing focus, cancelling a touch or pausing detaches and clears input.
- Resume requires a new deliberate press.
- Solid geometry blocks invalid attachment paths.

## Goals and reset

- Level 1 has a completed manual route to the glass.
- Level 2 has a completed route using the spoon.
- Level 3 has a completed route through the moving ladle segment.
- The glass opening does not have an invisible blocking collider.
- Crossing the water trigger once produces exactly one win.
- Each collectible can be counted only once per attempt.
- At least ten consecutive retries leave the actor, spoon, ladle and drops in their correct initial state.
- Falling below or outside the playable area always offers a fast retry.
- A failure or delayed callback from an old attempt cannot affect a new attempt.

## Screens and saved state

- Play, resume, retry, home, next and replay all work.
- Level 3 completion does not attempt to load a nonexistent level 4.
- Best drops and unlocked progress persist after stopping/restarting the application.
- Audio settings persist and actually mute the relevant sources.
- Any haptics control has been verified on a real supported device or is explicitly marked unverified.
- HUD says X/3 for the three-level demo, not 1/12 from the concept image.

## Visual quality

- Octo Hook is the editable game title; PLIP is absent from runtime UI.
- Sprite alpha renders correctly against the light kitchen background.
- Props are individually sliced with sensible scale and aligned colliders.
- The extended arm looks like an orange tentacle and its tip stays at the anchor.
- The player collider stays stable while its visual child squashes/rotates.
- Water appears inside the glass, and the character reads as landing inside it.
- Game view at 9:16 and 9:20 keeps necessary anchors and goal visible.
- Notches/home indicators do not cover buttons; text supports č ć š ž đ.
- Buttons have comfortable touch targets and no overlapping hit areas.

## Build and performance

- Console has no compilation errors or repeated runtime exceptions.
- Scene/prefab references contain no missing scripts or pink materials.
- Build for the selected phone platform succeeds with the installed modules/toolchain.
- On a real phone, play all three levels with touch, background/resume once, and repeat retries.
- Record the test device, OS and measured frame rate; leave unmeasured claims blank.
- Check texture memory and transparent overdraw before broadening content.

## Lightweight feedback from testers

Use a few people who have not seen the design. Ask them to play without an explanation first. Record where they hesitate, whether they predict the hook target, whether the spoon reaction is understandable, and whether they choose another attempt. A small test guides iteration; it does not establish market demand or retention benchmarks.

Feedback entry: device / level / what the player tried / what happened / screenshot or short video / priority. Change one main variable, replay the same segment and compare.
