# Unity research notes - checked 2026-12-07

## The actual project shown

The supplied screenshot shows Unity 6.6 (6000.6.12f1), a scene called SampleScene in the project First Game, a Main Camera and Global Light 2D, and compilation of Unity.AI.Assistant.UI.Editor. It does not establish the installed Assistant package version, active subscription/credits, or precise renderer/input configuration. Inspect those inside the project.

## Verified Editor capabilities

Unity's package manual distinguishes Ask (guidance/read-only) from Agent (Editor actions). Agent can act on scene objects and assets. The UI/permissions differ between package revisions; the screenshot alone does not prove which actions are enabled. The handoff does not assume the separate browser-based Unity Spark interface is the user's Editor UI.

Source: Unity 6.6 package manual, Assistant.
https://docs.unity.com/en-us/engine/6000.6/manual/packages-list/packages-all/pack-safe/com-unity-ai-assistant

Unity's image-support documentation allows reference images/screenshots in Assistant. Use the image attachment/drag-and-drop workflow available in the installed version. An image communicates appearance; it does not by itself define gameplay physics or create editable assets.

Sources: Assistant image support and attachment reference.
https://docs.unity.cn/Packages/com.unity.ai.assistant@2.3/manual/automate/image-support.html
https://docs.unity.cn/Packages/com.unity.ai.assistant@2.3/manual/automate/attach-image.html
https://docs.unity.cn/Packages/com.unity.ai.assistant@2.3/manual/reference/assistant-interface.html

Generators can create visual/audio assets, including sprites, and can accept references. Unity's April 28, 2026 sprite-generator article describes a prototyping-oriented workflow. Keep the distinction between an attractive test asset and a fully reviewed shipping asset. The supplied PNGs are external image-generated starter art; they are not claimed to have been produced by Unity's generators.

Sources:
https://docs.unity.cn/Packages/com.unity.ai.assistant@2.3/manual/about/integration.html
https://unity.com/blog/unity-ai-sprite-generator

## Costs, availability and shipping

Unity's current feature FAQ states that its in-editor assistant uses credits; Personal has a trial/subscription path. AI assistant access is separate from simply having the free Unity Editor. Check the actual Dashboard/account before generating extra assets. This pack requires no fresh paid generation to begin.

Unity's AI tools remain described as beta. Applicable click-through/provider terms and rights for generated or imported content still matter before commercial distribution. This is a practical handoff for testing, not an audit of the user's account terms or clearance of a release name. No store-name/trademark availability check for Octo Hook is included.

Sources:
https://unity.com/features/ai
https://unity.com/legal/unityai-guiding-principles

## Technical basis for the proposed design

DistanceJoint2D documents fixed-distance and maximum-distance behavior. This makes it a reasonable starting point for a bounded rope constraint; exact feel and reachability must be tuned and tested in the user's scene. The long tentacle should be rendered separately from the collision/joint system.
https://docs.unity3d.com/6000.0/Documentation/ScriptReference/DistanceJoint2D.html

Input System supports touch. Inspect the installed version and UI input integration rather than switching settings blindly.
https://docs.unity3d.com/Packages/com.unity.inputsystem@1.14/manual/Touch.html

Safe-area-aware UI uses the device's safe screen area.
https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Screen-safeArea.html

## What is a design choice, not a Unity promise

The three-level scope, timing targets, spoon behavior, input selection rules, palette, component structure and acceptance checklist are our project specifications. They are not guarantees that one prompt automatically produces a finished game or a measured performance level. The receiving Agent must implement, inspect and iterate in the actual Editor.
