# Octo Hook Endless

This package is a source and scene update for the existing Octo Hook project. It uses the project's existing Octo player prefab, UI fonts, kitchen art, materials, and imported audio. IAdProvider, IPurchaseProvider and the motor bridge are the plug-in boundaries.

## Run the wired scene

1. Open `Assets/OctoHook/Scenes/OctoHook.unity`, enter Play Mode and choose **Endless**. You can also open `OctoEndless.unity` directly.
2. On a first run, choose whether to allow analytics. Choose **Start Run**, hold on the playfield to latch, and release to send Octo toward the next hook. Use **Back to Campaign** to return to the original title screen. Sections load during play, and the run ends only on a fall or when you leave. A new attempt starts at section 1 and keeps the wallet and best distance.
3. To inspect a specific layout in Edit Mode, select **Endless Game → Level Generator**, set **Test Level Index**, and use **Generate Test Level** in the component context menu. Enable Scene Gizmos to see the green route and its safety envelopes. Use **Clear Level** before committing scene changes. Generation previews support Undo.
4. If the Endless scene is absent from a copy of this project, use **Octo Hook → Production → Create Endless Scene**. The command creates the theme, prefabs, cosmetic assets and scene, registers that scene in the build, and adds the Endless action to the campaign home.

## Scene hierarchy and references

```text
OctoEndless
├── Main Camera [MainCamera, Camera, AudioListener, DynamicCamera2D]
│   └── Kitchen background [SpriteRenderer, ProductionBackdrop]
└── Endless Game [GameManager, SaveManager, ComboManager, RetentionSystem,
    AdManager, AnalyticsManager, ShopManager, AudioManager, JuiceAndHaptics]
    ├── Level Generator [LevelGenerator → CopperKitchen.asset]
    ├── Octo [Player, Rigidbody2D, DistanceJoint2D, OctoPlayer,
    │         OctoControl, PlayerBridge, OctoMotorBridge]
    ├── Event System [EventSystem, InputSystemUIInputModule]
    ├── Interface [UIManager → DM-Sans TMP font]
    │   └── Production Interface [runtime Canvas, GraphicRaycaster, CanvasScaler]
    │       └── Safe Area [SafeAreaFitter, HUD, screens and 320 × 50 banner slot]
    └── Particle emitters [latch, release, bounce, finish]
```

- Set **GameManager → Generator**, **Player**, and **UI Component**. Shared services are resolved on the manager GameObject. The bundled Endless Game is scene-owned. During a run, the generator streams ahead and removes cleared geometry behind the player. When using a replacement scene architecture, enable Persist Across Scenes on the root and pass the replacement player and camera through the new scene bindings.
- On **PlayerBridge**, assign the player's Rigidbody2D and a motor implementing `IPlayerMotor`. Assign the existing avatar's physics profile and procedural generator to **OctoMotorBridge**. **OctoControl** references the game event system.
- On **DynamicCamera2D**, set the Rigidbody2D follow target. On **JuiceAndHaptics**, assign emitters and camera. For another motor, assign a separate visual transform to **PlayerBridge** to opt into squash and stretch. Octo's existing visual rig already supplies that animation.
- `CopperKitchen.asset` is in `Settings/Production`. To make a different theme, use **Assets → Create → Octo Hook → Production → Level Theme** and assign all seven prefabs. The shop uses `CosmeticItemSO` assets created from the adjacent **Cosmetic** menu. IDs referenced by a save or daily reward must remain stable.

## Prefab contract

| Prefab | Required components and setup |
| --- | --- |
| Hook | `SwingHook2D` on the root. For the bundled Octo motor, add `HookAnchor` and assign its cue renderer. A moving hook uses a kinematic Rigidbody2D. |
| Start Platform | Non-trigger BoxCollider2D. Keep the launch edge clear of the first downward swing. The prefab root is placed at (0, 0). |
| Hazard | Trigger collider, usually a unit BoxCollider2D scaled by the generator, plus `DeathZone2D`. |
| Speed Bumper | Trigger collider and `Bumper2D`. The generator sets takeoff velocity and an optional token for a boost-only hook. |
| Coin | Trigger collider and `CoinPickup2D`. Keep collider dimensions consistent with the visible coin. |
| Finish Line | Trigger BoxCollider2D and `FinishLine2D`. Used by the manual generation preview. Live runs have no finish trigger. |
| Death Zone | Trigger BoxCollider2D and `DeathZone2D`. The generator spans the course at the lowest nominal hook minus 12 units. |

The `Player` tag is useful for external tooling. Triggers identify the player by `PlayerBridge` on the collider's root or parent, so custom tags and layers are optional. The 2D collision matrix must allow player contacts and triggers. Use continuous collision detection on a fast player body.

## Hook up a different swinging controller

Use the following lines in the existing attach and release methods, in the positions indicated.

```csharp
if (!bridge.CanLatch(candidateHook)) return;  // Before creating or enabling the joint.
bridge.NotifyLatch(candidateHook);           // After the joint is successfully attached.
bridge.NotifyRelease();                      // After releasing that joint.
```

Use `bridge.InputAllowed` to gate player input. Expose the four control methods in `IPlayerMotor` for input availability, forced release, checkpoint position and bumper launch. Assign that component to the bridge in the Inspector. The included `OctoMotorBridge` supplies the adapter for Octo's current controller. Its joint, input gestures and swing solver are reused. The porting boundary for another project is the motor adapter, the existing avatar and the project-specific scene authoring script.

## Generation and verification

- Seed key is `baseSeed + levelIndex * 7919`. A fixed build and seed reproduce the same scene geometry. Seven patterns unlock in stages. Every fifth section uses bonus arcs, extra bumpers and no lethal obstacles. Moving hooks and hazards become more frequent as the run continues, with bounded movement and spacing.
- The specification gives both 85% and 87% reach caps. This implementation applies the stricter 85% cap. At the default 8-unit reach the ceiling is 6.8 units. Vertical steps also consume reach. Boost-only steps use a separate requirement.
- The golden path is a sampled trajectory model. Hazard checks include the moving obstacle's excursion. A valid corridor establishes geometric clearance around that modeled route. Controller timing, camera and alternative routes still need playtesting across seeds and devices. Boost-only high routes have a lower bypass. High-launch sections include an optional recovery pad.
- Wallet, records, and unlocks use `Application.persistentDataPath/save.json` for Endless with a last-good `.bak`. The authored campaign has its own progress keys. Daily rewards use UTC dates. The free spin uses a rolling 24-hour interval.

The Edit Mode generation probe crossed 160 consecutive section boundaries without a finish trigger and with at most four sections resident. It also checked deterministic restart, late difficulty growth, and Fever sections without lethal hazards. A Play Mode run reached section 4 and recorded 123 meters using the live swing controller. The menu probe also checked the shared haptics setting, cosmetic tabs, wheel alignment and cooldown, coin banking, and retry.

The shared **Haptics** setting dispatches to native iOS and Android feedback. The macOS build can store the setting. Check actual vibration on each mobile target.

## Mock ads and live services

- The shipped scene uses **Mock Mode**. Verify a cancelled ad grants nothing, a revive is limited to one per attempt, the result multiplier pays only additional coins, and normal section transitions never prompt for an ad.
- To connect a live Unity LevelPlay implementation, configure the appropriate app keys, ad units and readiness in an `IAdProvider` component, then assign it to **AdManager → Mediation Provider** and disable **Mock Mode**. Forward reward, close and failure separately. Reward and close can arrive in either order, so the wrapper waits briefly for reward confirmation after close. Configure platform privacy settings in the provider before SDK initialization. [Unity LevelPlay rewarded ad documentation](https://docs.unity.com/en-us/grow/levelplay/sdk/unity/migrate-rewarded-ad-unit-api)
- For real Remove Ads, implement `IPurchaseProvider`, assign it to **Purchase Provider**, and confirm entitlement only after the store verification path succeeds. The Editor's simulated purchase is marked as a mock in the save. Opt-in analytics is exposed by `AnalyticsManager.Tracked` for a provider subscription.
- The scene requests 60 FPS with a 0.01667 s physics step. Verify frame time, safe area, audio interruptions, haptics, purchasing and consent on target devices before release.
