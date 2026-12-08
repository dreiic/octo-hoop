# Art direction and import plan

## Visual target

Original orange baby octopus, creamy kitchen tiles, muted mint cabinets, warm wood and turquoise water. Soft illustrated 2.5D shading over strictly side-on 2D gameplay. Foreground interaction silhouettes are sharp and high contrast; the backdrop is quiet. Use visual hierarchy rather than dense particles or extreme post-processing.

The reference has PLIP in its HUD. The shipped/demo title must be Octo Hook as editable Unity UI text. Do not reproduce the reference by displaying it as a fullscreen screenshot behind invisible colliders. It is a concept drawing with illustrative positions, not a reachable physics level.

## Supplied assets

| Path under Art | Actual size | Role |
|---|---|---|
| Characters/Octo_Hero.png | 1254 x 1254 RGBA | Single compact character sprite; transparent background; no long hook arm |
| Props/Kitchen_Props_Sheet.png | 1254 x 1254 RGBA | Nine objects in equal 418 x 418 cells; slice as Multiple sprites |
| Backgrounds/Kitchen_Background.png | 1024 x 1536 RGB | Distant kitchen background; no physics or UI |
| References/Gameplay_Concept_PLIP.png | 1024 x 1536 RGB | Art direction only; old title retained to document the source concept |
| asset_manifest.json | JSON | File roles, grid cells and pixel coordinates |

The three new images were generated for this test slice with an image-generation tool using the concept screenshot as visual reference. They are visually inspected starter art, not an already rigged character or a native Unity scene. Keep the original PNGs. Review small alpha edges on actual gameplay backgrounds and tune Unity's alpha import options if a fringe appears. A generic transparent sprite sheet still requires slicing, pivots, scaling and collider authoring.

## Sprite import

Inspect the installed 2D Sprite package and Sprite Editor support first. Use Texture Type Sprite (2D and UI). Character: Single. Sheet: Multiple. Use Bilinear filtering for this painted look, not point filtering. Keep mipmaps disabled for the initial 2D sprites. A starting Pixels Per Unit of 256 is reasonable, but set visual scale from the desired world size rather than treating PPU as a physics parameter. Use appropriate alpha/sRGB settings for color sprites, and a shader compatible with the current renderer.

Begin with sufficient texture resolution to preserve edges; adjust platform compression after device inspection. Do not strip the alpha channel or use texture compression that destroys the glass and arm edges. Reference image can remain Default texture; do not include it in runtime resources or reference it from the shipped scene.

### Exact sheet slicing

The source sheet is 1254 x 1254. Each cell is 418 x 418. Coordinates below use Unity's bottom-left origin. Each row in the table is ONE sprite rectangle; do not auto-detect every disconnected leaf or highlight as a new sprite.

| Sprite name | x | y | width | height |
|---|---:|---:|---:|---:|
| Ladle | 0 | 836 | 418 | 418 |
| WoodenSpoon | 418 | 836 | 418 | 418 |
| CorkFulcrum | 836 | 836 | 418 | 418 |
| EmptyGlass | 0 | 418 | 418 | 418 |
| KitchenPlatform | 418 | 418 | 418 | 418 |
| WaterDrop | 836 | 418 | 418 | 418 |
| WallHook | 0 | 0 | 418 | 418 |
| SoapBottle | 418 | 0 | 418 | 418 |
| PottedPlant | 836 | 0 | 418 | 418 |

Use native Sprite Editor grid slicing or a supported Editor import API for the installed Unity version. Preserve stable sprite identifiers when rerunning an importer so prefab references do not break. Inspect the sprites after import. Transparent cell padding means a default whole-rect BoxCollider would not match the visible object; author simple colliders manually.

Use child transforms to place a ladle attachment point in its handle hole and a spoon pivot above the cork. Use separate collision and visual hierarchies where needed. Do not force every object to use the same visible scale simply because its source cell size matches.

## Build in Unity rather than baking into art

- Extended arm: procedural strip/mesh or appropriately shaded renderer, with an orange outer form and peach inner accent. Maintain endpoints and rounded attachment. The character PNG deliberately has no long arm.
- Water: simple turquoise fill inside the glass and a modest animated surface; keep it behind the rim and clip it to the interior.
- Goal: two wall colliders, bottom collider, interior water trigger and success response.
- Platform: simple authored collider matching the wooden top; visual art may extend below it.
- Anchor cue: restrained turquoise highlight with a consistent selected/unselected state.
- UI: editable text, layout, buttons and icons, with correct safe area. Reuse existing suitable project fonts and assets where possible.
- Particle effects: tiny limited droplets/sparkles on pickup and win, with no persistent visual clutter.

## Remaining art/audio work

The supplied compact hero can be animated with slight scale/rotation for the first slice. Further expressive faces, a true skeletal tentacle rig, bespoke music, extra level sets, app-store screenshots and an app icon are later work. For the current slice, use owned project audio or create simple clearly documented temporary UI/arcade sounds. Ask before spending credits on generators. Keep an asset-origin ledger for any subsequently imported artwork/audio/fonts.

Unity offers image/reference-guided generators, but consistency, import configuration and play readability still need review. Its sprite-generator guide describes the workflow as prototyping-oriented. Do not promise production approval or final legal clearance based on an AI image looking finished.
