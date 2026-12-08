# Octo Hook campaign

Open `Assets/OctoHook/Scenes/OctoHook.unity` and press Play. First Splash starts with one ring, a wide water basin and a low spring pad. Hold to grab the ring, release at the cue, then aim for the water. Later levels ask for a new hold to grab the next ring.

The campaign introduces one decision at a time. Catch and Release adds a second ring. Spoon Spring, Swinging Ladle and Open Sesame each teach one prop. High Road has a direct route to the water and an upper route for all three drops. Updraft and Under the Tray teach distinct release timings. Spoon Relay combines the spoon and moving ladle. Kitchen Finale links several swings and leaves room to recover.

Level completion unlocks the next stage. Drops improve the stage record and are optional. The redesigned course uses new unlock and score keys so returning players start at First Splash. Existing sound, music and haptics preferences carry over.

The six sprite poses are Idle, Grip, Flight, Launch, Land and Cheer. The grip sprite includes the reaching arm, and the procedural extension joins its tip to the moving or fixed hook. The pose art, paper kitchen background and eight repacked kitchen props were created with ImageGen for Octo Hook. The empty glass and original artwork remain in the project. Lilita One is distributed with its OFL license.

Audio uses GWriterStudio's **8Bit Music - 062022** (track 1 on the title, track 9 in stages) and eight effects from Dustyroom’s **FREE Casual Game SFX Pack**. Menu and stage music are separate. Stage music resumes across retries and level changes. Sound and Music mute independently.

All ten stages were completed in scripted Unity 6000.6.12f1 runs. First Splash cleared all eight sampled release timings, including early releases recovered by the pad. The direct High Road route cleared with one drop and the upper route cleared with all three. Android and iOS modules are absent from this installation. Device input feel, performance and haptics still need a phone test.

## Imported assets and polish

The 300Mind 2D Game UI Kit supplies the primary buttons and selected navigation icons in the campaign and Endless. The Endless shop, daily rewards, Lucky Spin, currency and settings use the same art. Oswald SemiBold from the kit is baked into the HUD font asset. Apply the theme again via **Octo Hook → Production → Apply Imported UI Kit** after reauthoring a scene.

PrimeTween drives button presses, panel entrances, Octo's pose crossfades, the Endless wheel and music transitions. Tracks 1 and 9 from the existing 8Bit Music pack play in menus and stages. Dustyroom effects cover action cues and Endless UI clicks.

Crystal's iPhone X preset is used as a notch test. The game's safe-area fitter validates the rectangle against its active canvas in both modes. PurrDiction 1.6.0 compiles against the pinned PurrNet 1.26.1 dependency. It remains available for networking work and has no active network manager in the campaign or Endless scenes.
