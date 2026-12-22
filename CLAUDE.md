# Protobot Rebuilt V2

A VEX robotics CAD/builder app: the original Protobot Rebuilt 1.3.7 (https://github.com/BreadSoup/Protobot-Rebuilt),
brought into Unity 6/URP and kept looking and behaving the same, with V2 features added in its style. Next phases:
gears and pneumatics that move, and a physics mode.

Taking over from another agent? Read `AGENT_HANDOFF.md` first (the user, testing setup in `Tools/AgentTesting`, open tasks).

## Stack
- Unity 6.3 LTS (6000.3.21f1), URP, new Input System only.
- Desktop first; PCVR mode later. Keep input/interaction behind abstractions so XR can plug in.
- Must run on low-end PCs: graphics presets from Very Low to Extreme.

## Rules
- The user asked to build on the original Protobot Rebuilt (GPLv3), so its code is in the project. Keep its
  look, menus and behaviour; mark V2 changes in its files with a `// V2:` comment.
- VEX part models in `Assets/Protobot/Parts/Models` are made by someone else: never edit, rescale or re-export them.
- The user is new to Unity/Blender: explain manual steps with exact menu paths.
- Units: inches everywhere in the UI (`Core/Units` formats fractions like 1/8"); American spelling "color".
- Feedback: refusals and problems get a message (`Interface.Say(msg, false)`); ordinary successes are NOT shown
  (the user asked for few notifications: `FeedbackDisplay.important` gates them). `Interface.Announce` only for outcomes
  the user can't see otherwise (saved/exported/opened a file, a score). Use sounds/overlays for the rest.

## Layout
- `Assets/ProtobotRebuilt`: the original app (scripts, scenes, UI, sprites, fonts, materials, models, part prefabs)
  plus V2 additions. Main scene `Assets/ProtobotRebuilt/Scenes/Main.unity` (the only scene in Build Settings).
  Its code compiles into Assembly-CSharp; its editor code (and V2 builders that need its types) in
  `Assets/ProtobotRebuilt/Editor` (Assembly-CSharp-Editor).
- `Assets/Protobot/Scripts/Runtime` (asmdef `Protobot.Runtime`, auto-referenced so the original's code can use it):
  Graphics, Geometry (MeshSlicer, HoleDrilling, HoleScanner, ConvexPieces, Earcut), Rendering (OutlineFeature),
  Core/Units, Audio/Sounds, Parts/PartRoles.
- `Assets/Protobot/Scripts/Editor` (asmdef `Protobot.Editor`, not auto-referenced: Assembly-CSharp-Editor reaches it
  by reflection): ClassicSceneSetup, PartModelImportGuard, PartNaming, Playtest.
- `Assets/Protobot/Parts/Models`: the VEX-CAD source models (FBX, metres) + `parts_manifest.json`.
- `Assets/Protobot/Settings/Rendering`: URP asset and renderers; `Assets/Protobot/Shaders`: outline shaders.
- `Assets/ThirdParty`: DOTween, RestClient, StandaloneFileBrowser (the original's plugins; its Easy Performant Outline was removed in Build 70).
- The original's clean source: `C:\Dev\OriginalProtobot\Protobot-Rebuilt` (outside the project).

## The original, in Unity 6 (`Assets/ProtobotRebuilt`)
- Copied with every `.meta`, so GUID references hold. Don't give new types the same full name as one in
  `Protobot.Runtime` (both use namespaces `Protobot.*`).
- World scale: inches (1 unit = 1", hole spacing 0.5). Decided to keep it: shadow distances and SSAO radius are set
  for it; VR will scale the XR rig (1 unit = 0.0254 m) and the physics mode will use gravity in inches
  (-386.1 in/s²) instead of converting the whole app.
- Layers are the original's (8 Orbit UI, 9 Plane, 10 WorldSpaceUI, 11 HoleCollisions, 12 Deleted, 13 Parts,
  14 Placement); 15-17 are free (were the old workshop's). Tags are the original's.
- URP port: materials converted from Standard to URP Lit (same colors, transparency, reflection/highlight flags);
  Gamma color space like the original; the main camera has HDR off (HDR in Gamma turned the grid plane teal).
  `Tools > Protobot > Setup Classic Scene` (`Editor/ClassicSceneSetup`): removes the old post-processing and
  EPO components, stacks `UICamera` as an overlay on `Main Camera`, adds `OutlineFeature` to the renderers.
- Outlines: `Outliner.EnableOutline/DisableOutline` (original API, `OutlineSettings` colors) draw through
  `Rendering/OutlineFeature` with a per-renderer color (`OutlineFeature.SetOutline`). Objects with their own EPO
  `Outlinable` (hover/selected hole faces) are switched through it and drawn by `OutlinableBridge`.
- Undo/redo is the original's `StateSystem` (states of `IElement`s; `ObjectElement` = exists + pose).
  Saving is the original's `BuildsManager`/`SceneBuild`, written by `Builds/BuildFile` (V2): a `.pbb` is now a zip
  (`build.json` = BuildData, `parts/<key>.json` = the custom parts it uses, `manifest.json`); old BinaryFormatter
  files still open and `UpgradePrompt` asks to upgrade them now or later; saving an old file always upgrades it
  (backup "<name> (old format).pbb"). The old format is no longer written (parts are cut from full-length stock).
  `ObjectData.colors` (OptionalField) holds every color of a multi-material part. `Builds/AutoSave`: File >
  Autosave every minute (PlayerPrefs), a save-it notice for a new build after 2 min, a reminder after 20 min.
  `ObjectData.states` = `SavedObject.state` holds V2 part
  edits (`drill:index,diameter;`, `cut:px,py,pz,nx,ny,nz;`), replayed in order on load (`PartDrilling.ApplySaved`).
- How parts join (original): hole colliders (children of the part on layer 11, tag "HoleCollider", CubeF/CylinderF
  mesh scaled (size, size, depth), forward = hole axis) typed Normal / Threaded / Clamp. A screw's `HoleDetector`
  connects every hole it passes once it reaches a Threaded hole (a nut, a standoff, a tapped hole). Tag "Motion"
  lets shafts go through a part; `PartData.primaryHole` is where inserts/shafts go.
  V2: a hole collider can be turned in its face (square holes at 45°) and rectangular (slots: scale (w, h, depth),
  `CustomHole.size2`/`up`) or any exact shape (`CustomHole.outline` -> `HoleData.outline`, in the hole's right/up);
  a screw placed in a hole with room around it follows the mouse inside it, snaps to the middle near it, and the
  hole is outlined with a centre dot (`ScrewPlaceDisplacement.SlideOffset`, 8-32 shank 0.164"). A collider resized
  after Instantiate must call `HoleCollider.Refresh()` (Awake read the template's size: holes showed off the face).
- `HoleScanner` (V2): six axis views plus one per big slanted flat face (the part turned to look at it), and each
  hole's smallest box at any turn, so turned square holes and holes on angled legs (bent gussets) are found.

## Competition field and the game mode
- `Assets/Protobot/Field/Override/`: VEX's official V5RC Override (2026-27) field, two FBX + prefabs: "Override Field"
  (full detail, 31M triangles drawn, 2.4M stored) and "Override Field (light)" (6.2M drawn, for low-end PCs; its
  meshes are readable: they're the game's collision shapes). 1 unit = 1 inch, tiles' top at y = 0, field middle at
  the origin (237" wide with the driver-station walls). The model's +X is the red side. Like the part models, made
  from VEX's file: rebuild rather than edit. `Resources/Games/<game>.asset` (`Game/GameDefinition`, made by
  `Tools > Protobot > Build Game Definitions`) points at both prefabs so a built app can load them.
- Game mode (`Scripts/Game`, namespace `Protobot.Game`; File > Play game…, the top bar's Play game, the launch
  window's Play game): Robot Skills on the field, or Match practice (`SkillsGame.Mode`, chosen in the Play dialog):
  a match starts in one Quadrant on its Alliance's side of the Autonomous Line (SG1: red Left/Bottom, blue
  Right/Top; `ToLeft/FromLeft` turn the Left Quadrant's checks and default start into any Quadrant), its Alliance's
  preload (SG5; `PreloadSpot` Front/Back/Left/Right/On top), the Goals as the model shows them (`GameField.Create(...,
  skills: false)` hides only the pieces off the field), 0:15 autonomous (no driving yet: robot code comes later;
  "Skip autonomous" on by default) then 1:45 driver; best scores kept apart. Default start (both modes): back to the wall just beside the Toggle in the wall's middle (`ToggleHalf` 14"), as the
  manual's Figure SG-1 shows (Left Quadrant: toward +Y; the others turned round). A match's Match Loads (Figure FO-2):
  12 alliance/yellow Pins, 1 yellow/yellow Pin, 10 Cups, through its own Loaders (`GameField.blueLoaders`,
  `LoaderDrop(i, red)`). The manual's figures are images at content.vexrobotics.com/docs/2026-2027/override/
  online-manual/assets/image/ (SkillsTopView, SG1, FO-2, SG7-3: the Autonomous Line is the double white line, top-left
  to bottom-right). Setup draws the start zone (its
  Quadrant: both wall corners to the field's middle, along the tape diagonals, as the checks use; filled in the
  Alliance's color, labelled; the panel shows the footprint's gap to each wall end, `CornerGaps`), the dashed Autonomous Line (corner to corner, confirmed by
  Figure SG7-3) and the preload band (a Pin wide round the footprint, dashed yellow). `GameUi.OpenPlay` (game, mode, robot, field detail) ->
  `SkillsGame.Open`: the build never moves; the field (`GameField`) is placed round it so the robot stands at its
  start (X, Y inches from the field's middle, +X toward blue, +Y away from the audience; heading clockwise from +Y;
  the robot's front: a build axis, guessed from the L/R drive motors, saved per build). The camera moves with the field
  (`Apply` keeps its pose in field space) so on screen the robot moves, and the build's grid planes are hidden while
  the game is open. Setup panel: X/Y/heading (the wheel over a row steps it: 1/4", Shift 1/16", Ctrl 1"; 5°, Shift
  0.5°, Ctrl 15°), nudges (arrows 1/4", Shift 1/16", Q/E 5°), Back up to contact (box cast on the field-collider layer), saved starts
  (PlayerPrefs), preload, alignment tool (a .pbb copied as visuals + hull colliders, removed when the run starts),
  the SG1/RSC2 checklist, and the robot's control layout top right (`Motion/ControlsCard`, read-only; Edit opens
  `ControlsPanel.Open(true)` beside it; also shown during the run). Run: `Sandbox` hosted (`Hosted`, `FloorHeight`, `BuildEnvironment`, `DriveEnabled`), 3 s
  countdown, 60 s, then the score once everything is still (SC1). Layers: 16 robot, 17 ground, 18 game pieces, 19
  fixed field colliders (`Sandbox.Touches`); visuals always on Default (the camera doesn't draw 16-19).
- Setup panel (Build 80, `GameUi.SetupPanel`): Alliance pills (match), a clickable field map (`GameUi.StartMap`: start zones,
  tile seams on your wall, the robot; click a Quadrant of your Alliance, click/drag along its wall, let go somewhere
  illegal -> `KeepLegal`), Spot (< picker > of `SkillsGame.Spots()`: legal team-style spots = an edge on a tile seam or
  centred on a tile, tiles counted from the robot's left; `SnapSlide` within 1.5", also when dragging the robot, Shift
  free), Facing chips (`Face`: Straight / 45° left / 45° right / Backwards, then `KeepLegal`) and Aim at a Goal
  (`SetupTools.Mode.Aim`, `AimAt`), a one-line legal status (tip: every rule), Preload, Autonomous switch; the rest
  (front axis, exact numbers, Line up/Measure, saved starts, alignment tool, checklist) under More options
  (PlayerPrefs `V2.Setup.More`). Tests `cs/t_spots.cs`, `t_mapclick.cs` (pointer events on the map).
- Placing in setup (`Game/SkillsGame.Placement.cs`, `Game/SetupTools.cs`): the robot is always seated on its
  Quadrant's wall (SG1/RSC2): `SnapToWall` after every change (footprint's nearest corner/side on the wall, kept in the
  Quadrant), so only `Slide` (inches from the wall's middle) and `Turn` (0 = square to the wall) are free; `SetPose`
  snaps too. The alignment tool (a build file or a saved group, `LoadToolParts`; its copies get an exact Default-layer
  MeshCollider + `Interface.PickablePart` so FeaturePicker picks them) spawns beside the robot on its wall
  (`ToolBesideRobot`), moves anywhere and sits flat on a wall within 1" (`PlaceTool`); the robot and tool are solid to
  each other (`HitsTool`, separating axes; a slide stops against the tool, sweeping in 1/4" steps). `SetupTools`
  (run from `DrawSetup`): Move (drag the robot to slide, drag the blue ring to turn: 5°, Shift 1°, Ctrl 15°; drag the
  tool, its ring when selected), Line up (a robot face turns to face a target's upright face and slides against it; a
  point, a top or the tiles lines up along the wall: `LineUp`), Measure (two points on robot/tool/field faces/tiles,
  legs named X/Y/Up in the field's frame); Esc leaves a mode, Ctrl+Z undoes (`PushUndo`/`Undo`); arrows slide the
  robot (or move a selected tool) the way they point on screen, Q/E turn. The setup panel rebuilds at most 10x/s.
- Rules used (manual Section 3 RSC1-5, Section 2 SC2-SC6): skills start in the Left Quadrant (by the red Alliance
  Station), 1 red/yellow Preload, Match Loads 3 red/yellow + 4 blue/yellow Pins + 7 Cups through red Loaders only,
  Goals start empty. Scoring (`OverrideScoring`): stacks Goal -> Pin -> Cup -> Pin...; visible halves score (not in a
  Goal or a Cup's opaque half); red 5 in red Quadrants (Left, Bottom) or the Midfield, blue 5 in blue (Right, Top) or
  the Midfield, yellow 10 when the Quadrant's Toggle shows its color or (Midfield Goal) the robot ends in the
  Midfield; robot in the Midfield (34.05" diamond) 8. Toggles: hinged bars with a 3-way detent; the color on top,
  at rest and untouched, is the color set (yellow at the start).
- Pieces: pins = two convex hulls of the light pin-half mesh; cups = 2 x 16 thin convex wedges per half (hollow:
  pins nest); goals, loaders and toggle mounts = the light meshes as fixed concave colliders; perimeter = 4 boxes.
  Prototype meshes come from the light model by name prefix (276-9250-001 pin half, -002 cup half, -023 toggle bar):
  the full and light models' name suffixes differ. Pieces sleep below ~3 in/s (`sleepThreshold` 4 in inch units).
- Flex wheels ("FWHL-", `Motion/FlexGrip`): their contacts with game pieces are soft (PhysX contact modification:
  push back capped at 70 N/inch of squeeze, friction 1.3/1.1), so an intake that's tighter than a piece grips it.
- Speed: the sandbox pauses the screws' hole-detector triggers while it runs (their OnTriggerStay ran every step;
  switching a collider off sends no exit, screws keep their holes) and caps a frame at 12 steps
  (`Time.maximumDeltaTime` 0.05). The toggle bars ignore the fixed field colliders (pressed into their mounts they
  cost 100 ms a frame). Testing: use `MotionTestRig.Drive` (a simple 4-wheel drive; set its motors' sides L/R),
  load builds only after their screws have connected (a build loaded the same frame gives one body per part).
- Source: the game page's "Field CAD (ZIP)" (https://link.vex.com/docs/26-27/v5rc/field-cad, behind Cloudflare: open
  it in a browser) = one SolidWorks STEP, in `C:\Dev\PartSources\Field CAD\<game>`. Pipeline in
  `C:\Dev\PartSources\Field CAD\tools`: `step_to_glb.py` (OpenCascade `cadquery-ocp` in its venv; the STEP has no
  real colors, so parts are colored by name rules, per placement; `<out>.names.txt` lists what each got; mesh
  settings 0.25 mm / 0.25 rad full, 1.5 mm / 0.6 rad light), then `glb_to_fbx.py` in headless Blender
  (`C:\Program Files\Blender Foundation\Blender 5.2\blender.exe`; names each material "Field <kind>" by the part,
  its assembly and its glTF color (`classify`: tiles in two shades by position, 276-7596-014/015 clear wall panels,
  -35x/-31x aluminium rails, other -7596 black fittings, goals by their "840_Red/Blue/Neutral Goal" assembly...);
  identical copies share one mesh), then `Tools > Protobot > Import Field` (`Editor/FieldImporter`: maps those names
  onto `Assets/Protobot/Field/Materials/Field <kind>.mat`, set from its `Palette`, which is where the colors are
  tuned). `heavy_parts.py` lists parts by triangles. The perimeter's clamps and feet (276-7596-005/006/008/009)
  are most of the triangles; the tiles are 276-6904-001.
- Colors (field and parts): the app lights with a flat ambient of 1.63 plus a sun (Gamma), so a color shows about
  twice its value: whites ~0.42, matte (smoothness 0.05-0.25); clear plastics use plain alpha blending (URP's
  "preserve specular" showed clear panels as white sheets at a glancing angle). References: VEX's renders and
  drawings in the game manual's Appendix A (https://manuals.vex.com/v5/override/v2.1/appendix-a/). The original's
  Override game objects (`Materials/Override/Override 00-13`) use the same values; White Plastic, Vex Red and Vex
  Blue were toned down for the same reason.

## Parts
- Part types live in `Resources/Part Prefabs` (`PartsManager` loads them all): a `PartType` (id, group, icon) +
  a `PartGenerator`. Ids are `TYPE-param1-param2` (split on '-', so params never contain '-').
- The original's generated parts stay (old builds load): C/U-channels, angles, rails by hole count
  (`AluminumPartGenerator`), plates (`PlatePartGenerator`), shafts by length (`ShaftPartGenerator`), screws, nuts...
- VEX-CAD parts: `Tools > Protobot > Import VEX Parts` (`Editor/VexPartImporter`, ~2 min, progress in
  `Temp/VexImport.txt`) makes one `ChildPartGenerator` type per family in `Resources/Part Prefabs/VEX` (ids `VX...`,
  one child per part, named by `PartNaming`): mesh baked in inches from the full-detail model (LOD0 always: the user doesn't want parts reduced; meshes ~730 MB)
  (sub-assets of `VEX Parts/Meshes/<id>.asset`, stored in Git LFS), the original's flat material palette (aluminium
  and steel structure = its paintable "Metal Color"), weight from volume x density, holes from `HoleScanner`.
  - Left out: pre-cut/pre-modified parts (half-cut channels, drilled or shaved parts: the saw and drill make them),
    `Structure/Reference Files` (cross-section references), Game Objects, the sizing tool, and VEX screws/nuts (the
    original's carry the Screw/Nut behaviour).
  - Threaded holes, what the community uses: shaft collars' set screw hole (found by rays from the bore, since the
    scanner only sees flat faces; screw a collar onto a channel as a bracket or stop), standoffs and couplers
    (threaded end to end), 8-32 inserts in electronics and pneumatics. Collar bores are Clamp. Everything else Normal.
- Source pipeline (Inventor -> FBX), only to add or update models:
  1. `C:\Dev\PartSources\Fusion Upload` .ipt files (full-length metals only); Fusion + the `ProtobotBridge` add-in
     runs `C:\Dev\PartSources\FusionBridge\batch_export.py` -> OBJ in `C:\Dev\PartSources\FusionExport`.
  2. `Tools/Blender/convert_parts.py` (headless Blender) -> FBX in metres with `_LOD0/1/2` children, into
     `C:\Dev\PartSources\PartsFBX` + `convert_report.json`.
  3. `Tools/Parts/make_parts_manifest.py` -> `parts_manifest.json`; copy FBX into `Assets/Protobot/Parts/Models`;
     then Import VEX Parts. Models are read/write and keep their own materials (`PartModelImportGuard`).
  - VEX-CAD library clone: `C:\Dev\PartSources\VEX-CAD-Inventor-1.4.2`.

## V2 features (in the original's style)
- Graphics window (`Scripts/Graphics/GraphicsWindow`, Edit > Graphics…; Preferences > Graphics opens it too through
  `UI/GraphicsPrefsMenu`): laid out like a game's settings: tabs Display / Quality / Advanced / Benchmark, rows with
  ‹ value › arrows and a dot per choice (click the value or turn the wheel to step), preset tiles with the one "for
  this PC", an info panel (what the setting under the mouse does, its cost, what it affects), live FPS in the footer,
  Use recommended / Revert / Done; changes apply at once; window mode/resolution changes ask to be kept (builds).
  `FrameRateCounter` (setting) in the corner; `GraphicsHooks` registers what keeps the full frame rate while idle.
- Graphics settings: `Scripts/Runtime/Graphics` (namespace `Protobot.GraphicsQuality`). `GraphicsSettingsManager`
  self-starts, clones `Protobot_URP` at runtime (never edit the project asset from code), saves JSON to
  persistentDataPath (version 3: old saves take their preset's new values). URP renderer order must match the
  `AmbientOcclusion` enum: 0 `Renderer_AO_Off`, 1 `Renderer_AO_Medium`, 2 `Renderer_AO_High`.
  `GraphicsHardwareDetector` picks the first preset by GPU family name (old Quadros, Intel HD/UHD, Iris Xe, APUs,
  GT/MX...), then memory. `IdleFrameRate`: 30 FPS after 3 s without input, 10 in the background (`Busy` checks).
  `RenderScaleMultiplier` draws the 3D view at another resolution (the benchmark).
- Performance (measured with `Scripts/Graphics/GraphicsBenchmark`: the camera circles the build per preset and
  resolution, FrameTimingManager CPU/GPU times; in the app's Benchmark tab, or `Protobot.exe -benchmark
  [-benchmark-build <pbb>] [-benchmark-heights 720,1080] [-benchmark-seconds 5] [-benchmark-out <csv>]`):
  builds are millions of triangles (full-detail parts), so the GPU cost is geometry: drawing it once is most of it;
  anything that draws it again is what costs. SSAO uses the depth from the opaque pass (`Source: Depth`,
  `AfterOpaque`) instead of a depth-normals pre-pass (that doubled the geometry: +4 ms on the field); shadows have at
  most 3 cascades; the outline passes are skipped when nothing is outlined; offscreen cameras (the view cube) draw no
  shadows/AO/post; the camera's opaque/depth copies are off. CPU: `HoleCollider` had an Update on every hole (8 ms
  a frame with 5,000 holes): `HoleData` now reads its transform when asked and only holes holding a screw are
  checked. Windows builds use Direct3D 11 first (10-20% faster here than 12, and old workstation GPUs run it best).
  `Scripts/Graphics/SmallPartCulling` ("Hide tiny far-away parts", Quality > Detail, opt-in, not in presets:
  `smallPartCulling` 0 off / 2 / 5 / 10 px; a first launch that gets Very Low starts with 5 px): parts smaller than that on screen get `Renderer.forceRenderingOff` (only
  it uses that flag; outlined parts always draw; models are never simplified; layers 0/13/16/17, list refreshed on
  `Dynamics.Version` or every 2 s). Field overview at 1080p: 5.6 ms -> 5.0 (5 px) / 4.6 (10 px). The full field's
  perimeter clamps and feet are big enough to stay: for weak PCs the light field is the bigger saving.
- New interface (`Scripts/V2 Interface`, namespace `Protobot.Interface`; `Tools > Protobot > Build V2 Interface`
  adds the "V2 Interface" object with its fonts/icons): its own overlay canvas (sort 5; the original's pop-up canvases
  are moved above it at runtime), built in code with `Theme` (colours, rounded 9-sliced sprite) and `Ui` (widgets).
  Use `GetOrAdd<T>()`, never `GetComponent() ?? AddComponent()` (Unity's fake null). Size texts/buttons through layout
  (TMP is a layout element); a rounded Image reports its sprite's 66 px as a minimum width.
  - `ToolRail`: the tool buttons (groups, key on each, tooltips). It drives the original sidebar's hidden toggles, so
    tools switch as before; `ToolRail.Select(name)`, `ToolRail.Current`. `ToolOptions`: the bar beside it with the
    active tool's settings (`ToolRail.RegisterOptions(tool, build)`, `ToolOptions.Rebuild()`).
  - `TopBar` replaces the original top bar (hidden; its buttons/toggles still do the work): File/Edit/Plastic/Help
    menus, undo/redo, view toggles, build name, plastic used, weight. `Layout.TopBarBottom` = its height.
  - `PartsBrowser` replaces the add-parts list: search on top (every part), categories as pills (Recent, Hardware,
    Structure, Motion, Electronics, Pneumatics, Field, Custom; `V2.PartsCategory3`), then each family of the chosen one
    as a row (picture, name, count) that opens in place (2026-11-15: the two-panel version was taken out, the user wanted
    it nested), its kinds as smaller indented rows that open in place too (`Contents`/`Kind`; open keys in `V2.PartsOpen3`), with its parts as tiles three to a row (kinds
    as sub-headings, names shortened by `Short`); search and Recent show tiles directly; no messages for opening/folding.
    `PartsCatalog` sorts every part type into sections in order of use; sizes of the chosen part at the bottom; starts
    `Placement` like the old `AddPropertiesUI`. A new part type not in the catalog still shows at the end of its section
    unless in `PartsCatalog.Hidden`. Catalog rule (audited): each part once; a VEX model the original already has (with
    its screw/nut behaviour) is left out, as are template models, "threads shown" copies, VEX IQ parts and full-length
    stock. VEX parts show a rendered picture of themselves (`Thumbnails.ForVexPart`). Metal starts full length (35
    holes); Ctrl+wheel while placing changes the hole count (`MousePivotCameraInput.ScrollClaimed`).
  - `Overlay`: screen-space lines/arrows/rings/labels for tools (redraw each frame after `Overlay.Begin()`; shapes
    marked as handles take the mouse). `FeaturePicker`: what the mouse snaps to, like CAD: hole rim/centre, corner,
    edge midpoint, point on edge (sharp mesh edges found once per mesh), face point. `Dialog`: modal windows.
    `ShapeGraphic.Create`: 2D drawing in a rect (add a CanvasRenderer before any custom Graphic). `PartLabels.Short`:
    friendly part names for messages ("C-Channel").
  - The feedback line is a toast at the bottom now. `TextInput.IsTyping`: keyboard shortcuts (`InputEvent`) are off
    while a text box is focused and for the frame after it ends; `TextInput.ShortcutsPaused` while a `Dialog` or the
    sheet editor is open.
- Saw (key 4, `Tools/Saw Tool/PartSaw`): click a part, a cut plane appears through its middle with a dimension from
  the part's end along the part (`measureAxis`, kept when tilting) to the plane's centre, the angle from square beside
  it (click/options to type, `SetTilt`), an "All parts" switch (every part the endless plane goes through by its mesh points, connected or not, is
  outlined and the drawn plane grows to cover them (`UpdateCrossed`, `drawCenter/drawHalfU/V`); cut in one undo step;
  parts held in a moving `Pivot` are left alone), plus legs along the part's axes to the plane's centre (each typeable,
  `Dimension.Legs`); drag the arrow (1/16" snapping, Shift free), R for tilt rings (5°), click the value to type a
  distance, drag the colored dot onto a hole/corner/edge/face to measure from there, drag the white centre dot (or
  "Cut at a point") to put the cut on a point; Enter cuts, Esc steps back then switches to Select.
  Square cuts of generated channels/angles/plates on a gap between holes give generated parts, square shaft cuts give
  exact shafts, anything else is a mesh cut (`PartCutting`, both pieces kept). Undo swaps the part back.
- Chamfer gear teeth (saw, a gear or sprocket picked > Chamfer teeth; `Tools/Saw Tool/GearChamfer`): 45° bevel of
  1/32" to 1/4" round the rim on the near face, far face or both (as teams do so a 48T fits inside a 2.75" wheel or
  slides into mesh): 32 plane cuts round the rim (PartCutting, within 0.005" of a cone), rings preview it, one undo
  step (`ChamferElement`), saved as "chamfer:face centre, inward, rim radius, size;" and replayed by
  `PartDrilling.ApplySaved`.
- Drill (key 5, `Tools/Drill Tool/PartDrill`, `PartDrilling`): bits 1/16" to 1/2" by 64ths, then to 1" by 16ths
  (`PartDrill.Diameter`, one dropdown; the wheel over it steps sizes); a round hole can be drilled bigger. The cut
  goes through the wall the hole is in, to its next face (`PartDrilling.Wall`: line crossings just outside the
  hole), and each side of the new round wall is only as tall as the material right there (`Wall.Spans`; a flange
  beside the hole doesn't make a ring stand out). `DrillElement` for undo. A drilled hole's faces (hover/selected
  outline) take its new shape (`PartDrilling.RefreshFaces`). Standoffs/HS shafts: the side = a hole across (snaps to
  the middle within 1/4"), the end = a blind hole into its middle (`EndSpot`/`EndDrill`, 1/2" deep, closed bottom:
  `HoleDrilling.Drill(..., closed)`, Threaded when the bit is 9/64" or less: tapped 8-32; state "edrill:"). Shafts are
  their 1" model scaled: holes are cut at real size (`DrillInInches`, `HoleScale`; cross holes were 6x long slots).
- Copy/paste (`Tools/PartClipboard`, Ctrl+C / Ctrl+V, keybinds CopyPart/PastePart): copies the selected part (id,
  turn, colors, state); paste starts placing it like the parts list (`Placement.StartPlacing(data, turn)`,
  `Placement.Placed` applies the state/colors; `PartsManager.SetParams`). QuickPlace claims Ctrl+C/V from the color picker.
- Placing: `MouseCast`'s "a hole near the mouse wins" only takes real holes and never over a screw/shaft (a gear's body
  was taken for a hole: a wheel over a screw beside a gear fell back to the grid, unturned).
- Measure (key 6, `Tools/MeasureTool`): two clicks on holes/corners/edges/faces; distance and X/Y/Z apart, each leg
  labelled on its line (`V2 Interface/Dimension`: the part's own axes when both ends are on one part, else the
  world's); drag an end to move it. Build 86 (issue #6): mesh edge keys (a long of two vertex indices) need
  `Geometry/EdgeKeys.Comparer`: long.GetHashCode is lo ^ hi, so on the Override goal (116k vertices) FeaturePicker's
  edge finder took ~4 minutes and the app froze ("crashed") on the Measure tool's first hover; now ~0.1 s
  (`cs/t_goal4.cs`, `t_goalmeasure2.cs`). A freeze leaves the session log up to 1 s short (it flushes in LateUpdate).
- Move tool (original + V2): clicking a hole grabs the part by it at once (`MoveToolManager.GrabClickedHole`, no
  Move button click); the next hole clicked is where it goes. R's rotate ring sits on the point the part turns about.
- The Join tool was removed (the user didn't want it). Select (key V, `Tools/SelectTool`, cursor icon) is the
  default tool: Esc in any tool with nothing under way comes back to it (`ToolRail.RegisterBusy` lets a tool keep
  Esc); switching tools stops placing a part. A selected plastic piece or imported part gets Edit in the options;
  right-click (no drag) on one in any tool opens Edit sketch / Edit holes (`V2 Interface/PartMenu`).
- Custom parts (`Scripts/Custom Parts`, namespace `Protobot.Custom`): imported models ("CUST-<key>") and
  polycarbonate pieces ("POLY-<key>") as `CustomPartData` (mesh in inches, deflated + base64; holes), kept in
  persistentDataPath/Custom Parts and carried in build files. `CustomPartGenerator` makes their two part types at
  start-up (`PartsManager.LoadPartTypes` appends them). `ImportDialog`: STL/OBJ/3MF/GLB/glTF/PLY/OFF (`ModelImport`,
  units guessed by format and size (STL mm, OBJ cm, glTF m), Z-up files turned, winding fixed by volume sign), full
  detail (a warning over 60k triangles), material/weight, "Part has holes" (`HoleScanner`) drawn as blue outlines
  with a see-through fill over the preview (a `ShapeGraphic`); clicking any outline in a flat face (`Facets`) makes
  a hole of that exact shape (`CustomHole.outline`; only true circles, 24+ sides, are round), clicking a hole selects it (Delete). The preview
  turns with the scene's orbit/pan buttons or a left drag, and the scene behind holds still (the main camera input
  stops while `TextInput.ShortcutsPaused`). `ImportDialog.Edit(part)` reopens a library part to change its holes
  (every copy updates). `Thumbnails` renders tile icons on layer 15. FBX/STEP can't be read at runtime.
  - `LibraryDialog` (File > Custom parts library…, the Custom section's "Library" tile, right-click a custom part >
    Manage library): every library part with picture, source, holes, weight, file size, date, "In this build";
    filters, search, Edit/Place/Delete per row, tick several + Delete selected, Select unused, Open folder.
    `CustomParts.Remove` moves the file to `Custom Parts/Deleted` (Recently deleted: Restore / Delete for good =
    `Restore`/`Purge`); a deleted part stays findable by id (`Find`), so copies in the open build keep working and
    are saved in it, and `BuildFile.Read` uses `AddFromBuild` so opening a build doesn't put a deleted part back.
- Polycarbonate (`Scripts/Polycarbonate`, namespace `Protobot.Polycarb`): `SheetEditor` (partial: `.Tools` tool table,
  mouse handling and operations, `.Dimension` Smart Dimension, `.Draw`, `.Side` the PropertyManager panel, `.Place`
  sketching on a part) is a full-screen sketcher made to work like SolidWorks (grid snapping off unless switched on or
  Ctrl held; points always catch):
  - Toolbar (`SketchIcons`, drawn shapes; buttons as wide as their labels): families with variants under ▾ (`ToolGroups`,
    `Popup`): line/centerline, corner/center/3-point rectangle, slot, center/perimeter circle, center/3-point/tangent
    arc, polygon, point; trim, extend, fillet, chamfer, offset (chain, side by mouse; an arc that would shrink to
    nothing is dropped for a sharp corner; copies concentric/parallel), mirror (Symmetric relations), linear/circular
    pattern, move, copy, rotate, scale; construction (Q), delete; Smart Dimension (D); Convert entities; Relations;
    show marks; fit; Normal to. Keys on the tools (`Tools` table). Ctrl+A/C/V, Enter applies the tool's operation or
    makes the piece, Esc steps back.
  - `SketchData` (`Sketch.cs`, `SketchOps.cs`): a fixed origin point (`origin`), Point entities, relations (horizontal,
    vertical, parallel, perpendicular, equal, coincident, tangent, concentric, midpoint, fix, collinear, symmetric,
    coradial), dimensions (length, width/height, distance, horizontal/vertical, point-line, angle, line-line,
    diameter, radius; `entity2`). Snaps make relations as they're drawn (`PointFor`: endpoint, midpoint, centre,
    quadrant, intersection, on curve; inference lines in line with points). Box select: left-to-right window,
    right-to-left crossing. The panel lists the relations the selection can take and its existing ones.
  - Smart Dimension: click a line/circle/arc and the dimension follows the mouse (click a second item instead to
    measure between them; a point waits for a second item); horizontal/vertical/aligned by where it's put; a value box
    opens to type the size.
  - `SketchSolver` (Gauss-Newton, smallest change, pinned/fixed points, numeric Jacobian) keeps relations, driving
    dimensions (`SketchDimension.value`) and built-in rules true while dragging and typing; a relation that can't hold
    is refused. `SketchSolver.Analyze` finds free points/radii: blue = under defined, white = fully defined (as
    SolidWorks), purple = converted. Rectangles are four lines with horizontal/vertical relations (`Explode`; old
    sketches are converted by `Upgrade`); open ends are found by place, not point id. Undo/redo; the wheel zooms anywhere.
  - Sketch on a part (`.Place`; top-bar "Sketch on a part", or right-click a piece > "Edit sketch on the robot" =
    `EditInPlace`): the editor's panels hide and the build shows with only an Exit button and a banner; click a flat
    face (Default layer raycast, its outline drawn) and the sketch lies on it (`SketchPlane`: origin = the part's middle
    on the face, u = the part axis lying flattest on it); the interface (`HideChrome`: siblings under
    `Interface.Root` except overlays/toasts) stays hidden, the camera goes orthographic and looks at the face (Normal
    to); the scene's orbit/pan buttons and the wheel turn the camera and the sketch is drawn through it
    (`PlaneToCanvas`/`CanvasToPlane`, zoom recomputed per frame). Convert entities (`SketchProject`): an edge or hole,
    a face, a whole part, "the face I'm sketching on", or every edge/hole within a distance; edges come in as purple
    fixed reference (construction) lines unless switched to cut lines, holes as cut lines so a piece drawn over them
    gets them (a hole counts while its depth reaches the face). Make piece puts the piece on the face
    (`PlaceOnFace`, one undo step) or moves the piece being edited; leaving or closing restores the camera and
    interface (`RestoreScene`).
  - Make piece tilts the view into 3D (a projection in `ToCanvas`/`ToSketch`): click `Regions` areas to pick the piece, shown extruded;
  holes found live (`PolyPart.FindHoles`: every cut-out up to 1 1/4" across, exact shape; click one to leave it out:
  `SketchData.notHoles`; "Hole on a curve" puts one on any circle/arc: `manualHoles`, drawn as that curve in blue);
  open ends are red with a
  warning. `PolyPart` extrudes the joined outline (sketch X/Y = part X/Z, thickness along Y, 1/32" to 0.070"); the
  sketch is kept in the part to edit it again (right-click its tile or the piece). `PlasticMaterials`: what a piece is cut from (`CustomPartData.finish`): clear/smoke/tinted
  polycarbonate, velvet matte, RoboSource black ABS haircell, acetal, Delrin, special-order tints; color, shine,
  density, and a grain texture made at runtime (piece meshes have uv = x, z in inches). `SheetUsage`: rules (V5RC 2025-26/2026-27
  R25/R24: 12 pieces, each within 4" x 8" x 0.070"; or older: one 12" x 24" sheet), pieces in the build, MaxRects
  layout on stock sheets; `SheetsDialog` shows it (top bar > Plastic; wheel zoom, drag pan, F fit).
  `KeepTranslucent` keeps pieces see-through.
- Paint (`Tools/Color Tool/PaintTool`): the picker opens with the tool as a floating panel
  (`ColorPickerPanel.OpenFloating`: drag its title, "-" folds it into a bar showing the color; position saved).
  Paint mode: click any part and the material under the mouse takes the color (sub-mesh from the hit triangle);
  Alt+click picks up. Part colors mode: click a part, its colors are listed, pick one and change it in the picker:
  all of that color changes (one undo step). Selecting/highlighting is off while painting
  (`SelectionManager.Blocked`). It replaces the original's paint-on-select (`colorToolActive` is held false).
- Transform tool: the gizmo sits at the middle of the part, or of a screwed-together group (`Tools/TransformGizmo`,
  kept in the part's space); a selected hole keeps it on the hole. Snap steps are presets in the options (the wheel
  over one steps it, `V2 Interface/WheelStep`; `TransformGizmo.MoveStep`/`TurnStep`, PlayerPrefs).
- Placing: T sets the part's turn back to where placing began; a hole turns a part to fit only while it's over it
  (`Placement.freeRotation`), so moving off gives the part its own turn back.
- C-channels, angles and the U-channel are cut from the full-length VEX-CAD model (`AluminumSubParts.VexStock`:
  the "C-Channel Stock"/"Angle Stock" child, turned and moved onto the original's frame by matching hole positions and
  axes) with the saw's `PartCutting.Slice` (cached per length); the original's hole colliders and ids stay, so old
  builds load as the new model. Rails keep the segments (`Seamless`); the notches every 5 holes are VEX's own.
- Moving parts (`Scripts/Motion`, namespace `Protobot.Motion`; `Dynamics.Attach` from `PartGenerator.SetId`):
  - `PneumaticCylinder` on "PNMT" parts: VEX's separate body and rod (`MeshAlign` onto the original's model), rod
    slides its stroke (right-click Extend/Retract, 0.3 s ease, one undo step, "piston:1" in the saved state; the
    catalog lists one per stroke, placed retracted). `RodThread` (a `Screw` on the rod's 8-32 end, tag "Screw"): nuts
    snap onto it; what it fastens moves with the rod; refused when that's also fastened to the cylinder's frame.
    `SelectAs` makes clicks on the rod/thread select the cylinder. Move tool: click the thread to hold the cylinder by
    it (`Placement/ThreadPlaceDisplacement`: the hole under the mouse, or the nearest one on the part under it).
    When what the rod fastens is grounded, the cylinder body side moves instead (by -stroke); both grounded refuses.
  - `MotorDrive` on "MOTR" parts: 100/200/600 rpm (11W, red/green/blue cartridge, 2.1/1.05/0.35 N·m stall,
    "cartridge:600") or 200 rpm 0.5 N·m (5.5W); the cartridge window is colored (faces lying on the VEX model's green
    cartridge become a second sub-mesh). Synthesized loop `Sounds.MotorLoop`.
  - `GearTrain`: a `Rotor` is a shaft + what's locked on it (square hole it fits, a clamp, or any wheel/gear/sprocket:
    an insert holds it) + what's screwed to those; `bearings` are holes it turns in; spur gears mesh on parallel
    axles in one plane with pitch radii T/48" apart; a `DriveSystem` is rotors joined by meshes with ratios (jammed:
    a loop that can't turn, locked to its frame, a part on two rotors); chains couple their sprockets too (one link per
    tooth: the ratio is the teeth's, a sprocket wrapped from inside turns the other way; `DriveSystem.chains`).
    `GearTrain.Current()` keeps the rotors until the build changes (`Dynamics.Version`: undo steps + `SavedObject.Changes`,
    parts made/shown/hidden); `Rotors()` looks now (reads each hole's transform once). Use `Current()` unless parts moved
    without an undo step.
  - Chains (`Chains.cs`): `ChainFamily` Normal (VEX-CAD's 10T-48T sprockets, 0.145" pitch; VEX-CAD has no standard chain
    model, so its link is VEX's own "IQ Chain" link scaled to 0.145/0.25),
    high strength (6T-30T and the 9P tank tread drive wheel, 0.385", VEX's "High Strength Chain Link"; styles Tank
    tread / Traction tread use its "Tread Link" models, faces out of the loop) and 6P (0.25", VEX's "IQ Chain" link);
    pitch radius p / (2 sin(180°/T)). `ChainPath`: tangent spans between sprockets in the order given, arcs in each
    wrap's way (+1 round the loop, -1 pressed from inside; an inside wrap that wouldn't touch the chain is refused; two
    sprockets wrapped opposite ways (crossed), a span through another sprocket and spans crossing each other are
    refused: a real chain can't), tight: a whole number of links (round(loop / pitch)) spread evenly over the loop, no
    sag; the tool tells how far a sprocket is from a perfect fit. `ChainLoop` (part "CHAN-<family>", a `ConnectingPart` joining its sprockets in
    GroupManager so the build moves with it; `Linkage.Fastens` never crosses it): links are children with renderers
    only; one MeshCollider band round the loop (`Band`, made on `Rebuild`) is what clicks hit, saved as "chain:family|phase|x,y,r,way,teeth/...|style" in its own frame (x/y the
    plane, z the axle), re-routed when a sprocket moves (`Follow` on state changes), started with a pin in a tooth gap
    (`SeatOn`), `Advance` runs it (MotorRunner, with undo via `PhaseElement`). `SprocketTeeth`: the sprocket's middle
    in the plane of its teeth and a tooth tip. `ChainLoop.AllSprockets()`: every sprocket with its family, teeth and
    frame, kept until `Dynamics.Version` changes (finding a chain's sprockets doesn't search the build).
    `ChainPath.wrapAngles` / `TeethIn`: teeth of each sprocket in the chain. `ChainPartGenerator` makes the type at
    start-up (PartsManager).
  - Chain tensioners (`ChainTensioner.cs`, Build 79): spacers (SPCR/PSPC/VXSPACERS, `ChainFamily.IsIdler`) can be
    smooth idlers in a chain (wrap teeth 0, radius = surface + 0.3 pitch; `ChainLoop.AllIdlers/IdlerFrame`; the Chain tool
    takes them after a sprocket). A tensioner = an idler (spacer or sprocket) on an arm turning on one joint screw (the arm's
    Linkage body plus leaf bodies spinning on it) that a band pulls (`Find`: post on and off it, torque sign = `pull`).
    Its chain keeps its own links (`ChainLoop.fixedLinks`, token's 5th field, set by `ChainTensioner.Begin` from the
    Chain tool) and `Settle` turns the arm until loop = links x pitch (`SolveAngle`: toward the pull while slack, against
    it while too tight, nearest valid else closest; `ChainPath.Tight` = loop length without points, NaN where Build would
    refuse). Follows live (`ChainLoop.LateUpdate` every 2nd frame, not while the arm is in a Pivot) and on state changes.
    Sandbox: `MakeTensioners`/`Tension` put a ConfigurableJoint distance limit from a carried wrap's middle to a frame
    point 150° back round the pivot from where it is when tight (moved every step; Newton on the slack), so the band
    swings the arm into the chain and PhysX stops it there; links re-routed round the sim's sprockets once a frame
    (`SimTension.path`). `Linkage.Analyze`: a chain goes with the body most of its sprockets are on (it glued a swinging
    sprocket's arm and the tensioner to the frame). `ChainPath`'s loop way = the way most wraps go (`LoopWay`; by the
    middles an idler pressed past the line between the other two turned the loop round). `MotorRunner` carries shafts
    whose bearings are all on a turning rotor (`riders`: a sprocket shaft on a swinging arm). Shafts join parts only
    between two collars (`Shaft.CanFormConnection`): a hanging idler shaft needs them. Sample: `MotionTestRig.
    TensionerRig` + `FinishTensioners` (`cs/t_tens.cs`: build/finish/info/swing DEG/sim/simstat/save), Sample Builds/
    Chain Tensioners.pbb: station 1 spacer idler with the driven 24T on a C-channel a 100 rpm motor swings (U/J), station
    2 a 10T sprocket idler; tensioner arms along the chain, bands over it to a post on its far side (an arm across the
    chain slid the idler along it), chains a link or two longer than the bare loop so the arm sits mid-travel.
  - Chain stops (Build 79, `Sandbox.MakeChainStops`/`ChainStop`): a chain can't stretch in the sandbox. A wrap whose
    middle moves relative to the chain's frame (`OnHingeAxis`: not on the line of a hinge to the frame) gets a
    ConfigurableJoint to the frame: a 40" distance limit whose centre is moved every step so its edge is a wall where the
    loop (`ChainPath.Tight`, its length = links x pitch, or the build's loop if longer) would be exactly the chain's
    length (finite-difference gradient per moving wrap, slack shared), projection 0.01", 40/12 solver iterations; NaN
    keeps the last walls. Links re-routed once a frame (`SimStop.path`). Tensioned chains keep their own. Test:
    `cs/t_tens.cs` build/finish/nofix/twochain/sim/run Swing_arm 1: a 100 rpm motor swinging the driven sprocket's arm
    stops with the chain 0.03" over. `Sandbox.ChainStops()`/`ChainStopDetail(i)` for tests.
  - Normal sprockets: the original's SPKT 10T/15T/24T/40T/48T and VEX-CAD's (its "Normal 12T" model has 15 teeth:
    `GearTrain.Teeth` says 15).
  - `ChainTool` (parts list > Sprockets & chain > Chain, Edit > Make a chain, right-click a sprocket or chain): click
    sprockets in order (a click on its shaft or hub counts), again to flip one inside; window with step pills (Pick
    sprockets / Choose sides / Make it), a hint for the next step, a foldable "How chains work" guide (PlayerPrefs
    `V2.ChainHelpOpen`; it folds itself after the first chain is made), a row per sprocket (number, teeth, speed next
    to sprocket 1 and "backward", teeth in the chain with a warning under 3, Outside/Inside, ×), Order round the loop
    (tries every order up to 8 sprockets, first kept: the shortest loop that works; past 8 by angle), Start over, a
    summary card (links, length, weight, fit). Hovering the next sprocket draws the chain it would make, faint, with
    "add as N" (or "takes <chain>" in red). Make chain greyed out until the loop is valid. Enter makes it, Backspace drops the last, Esc stops. The catalog's 6P group is
    "6P (low strength) sprockets".
  - `MotorRunner` (build mode): a motor runs while it's controlled and one of its keys is held, or from the part menu;
    its whole system turns (motors in it are turned along; several running ones are averaged); one undo step per
    run; grounded parts on it refuse; parts on a joint screw to a turning part are carried round (`Linkage.Trail`).
    Runs give no messages (the user didn't want them); only refusals speak.
  - `MotorControls` window (V2 layout: headed sections Keys (two cards) / Gearbox (three buttons) / Speed / Motors / Geared
    system (callout boxes)): clicking a motor (Select/Transform tool; Ctrl+click adds) controls it and opens its window:
    forward/reverse keys (`MotionUi.KeyChip`: click, press a key; app shortcuts refused), gearbox, speed slider,
    reversed, name; "This motor"/"Controlled together" rows (name, Rev, × to unpair) for each controlled motor; other
    motors in its system are outlined red (`Highlights`, strong) and listed with Pair; a warning (once per system)
    when controlled motors would turn the system opposite ways. Hovering it labels motors with keys and turn arrows.
  - `Controls`: per-part settings in the saved state (`fkey`, `rkey`, `key` (cylinder), `rev`, `speed`, `name`,
    `side` L/R); drive mode Tank/Arcade/Split arcade saved in the build (`BuildData.drive`, `Controls.BuildDrive`;
    a build that never chose one uses the last one picked, PlayerPrefs). `ControlsPanel` (V2 layout: Drivetrain / Drive motors / Other motors / Cylinders, a card per motor: cartridge swatch (click: Popup
    red/green/blue), name, Keys/Left/Right, keys, Normal/Reversed): every motor and cylinder (Edit >
    Controls in the build, the sandbox's own window).
  - Devices (`Scripts/Devices`, namespace `Protobot.Devices`, 2026-11-14; replaced the old `MotorControls` window and
  `ControlsPanel`): `V5Brain` lists every motor, sensor and solenoid with its port (wired: the cable's brain port; else
  the next free one, motors first; smart 1-21, 3-wire A-H = 1-8, encoders/range finders take 2, the accelerometer 3),
  samples readings (`Loop`: FixedUpdate while simulating for shaft/IMU sensors, else Update; raycast sensors only while
  `Wanted`) and is the API for robot code (`V5Brain.Get<T>(port)`). `V5Device`: `MotorDevice` (velocity, degrees,
  torque = stall x (command - level), power, current), `SolenoidDevice` (the cylinders its tubing reaches through
  fittings; a cylinder with no valve acts as its own; High = extend, `Sandbox.SetAir`), sensors in `Sensors.cs`:
  Distance (20-2000 mm, size, m/s), Ultrasonic, Optical (hue/brightness/proximity, LED `led:`), Light, Line Tracker,
  `ShaftSensor` (Rotation with `zero:` kept, Encoder, Potentiometer V2 333°; the shaft from `GearTrain` rotors whose
  bearings include it: `GearTrain.Fill` makes shaft sensors bearings), Inertial (heading clockwise from calibration,
  accel), Accelerometer, Yaw gyro, Bumper/Limit (OverlapBox on the red button / silver lever). `SensorFrame.Look`: a
  sensor looks away from its mounting holes along their axis (the V5 "Black Screen" piece is the port's inside). `Pose`:
  sim-aware points; rays see Default + layers 18/19 in the build plus a floor at y = 0, layers 16-19 while simulating.
  `DevicesPanel` (Edit > Devices…, clicking a motor, right-click Device info, sim start): tabs Devices (7 x 3 port grid,
  cards: folded = port, color, reading, a motor's < ■ > (`MotorDrive.Manual`, 25% a click, cleared when closed); open =
  the Brain's dashboard: gears, revolutions, degrees, velocity bar, current, power/torque graphs; name, Keys/Left/Right,
  keys, key speed, reversed, Zero), 3-Wire (A-D / E-H cells: mode, value; a solenoid's toggles), Controller (drive mode,
  camera in the sim), battery (drains with motor current while simulating). Card backgrounds use `Box` (a rounded Image
  reports 66 px). `MotorControls` keeps only which motors the keys run (click/Ctrl+click). Tests: `cs/t_dev1-11.cs`.
  Resizable (edges and bottom corners: `Grip`/`Resizer`, PlayerPrefs `V2.DevicesPanelSize`; height = what the cards need
  up to the size given); each section's cards flow into `Columns` (window width / 310, up to 4), each card into the
  shortest column (`Estimate`), at least two (min width 640). Pictures: `DevicePictures.For` = the parts list's own
  picture (`Thumbnails.ForVexPart`/`ForPart`, in color on a light backdrop: the user wanted color, not grayscale), else
  the flat square-on `IconFor` outline, else `DeviceIcons.Draw` line art; a folded card shows only a name the user gave
  (the picture says what it is; hovering it names the device, its kind and port). Motors: `DevicePictures.Motor` renders
  the motor's own (windowed) mesh from its front (the shaft face the cartridge window is on) with the window in its
  cartridge's color, one picture per mesh and rpm (`Thumbnails.RenderView`); the card shows it zoomed (uvRect).
- Cables remade (build 116, from the user's photos of VEX's cables; `Motion/Wire.cs` rewritten): `WireKind` Smart / ThreeWire
  / Power (battery cable, part "WIRE-PW"). `Wire.Plug(kind, inBrain)` sizes: smart = clear 6P4C RJ plug 0.38" x 0.26" x 0.6"
  (0.33" wide in the brain: its ports are 0.35" apart on the model), 0.44" in its socket, latch tab on one face, 4 gold
  contacts in the tip, the 4 conductors (black/red/green/yellow) showing through; flat cable 0.16" x 0.06" (`Flat`, ends
  capped). 3-wire: the housing all the way into a brain slot (only the black/red/white ribbon comes out, as the photo),
  no plug at a sensor (its own lead: a small boot). Power: four black 0.045" wires side by side, black 4-pin latching
  housings 0.98" x 0.3" (`RoundBox`); ports: brain "Battery port" at (-2.71, 0, 0.865) out -x up z (its 4 pin cavities,
  `HoleScanner`), battery (`WirePorts.IsBattery`, BTRY) at (3.14, 0.24, 0.43) out +x up y. Lengths (`Wire.Stock`): smart
  200/300/600/900/1200/1500 mm or custom crimped (`lengthMm` -1, token "wirelen"; the tool's Length row), battery
  180/300/500 mm (`LengthFor` 0 = too long: the tool refuses a battery cable past 500 mm, a smart one past 1500 mm unless
  custom); needed = route + 2 x 0.3" of plug. Extra over `FoldFrom` 1.25" is folded (`Fold`: a flat hank on the longest
  straight run, folds ~2" stacked on the flat side, an S-curve back onto the route) with a 4" zip tie round its middle.
  PartName "V5 Smart Cable (300 mm)" / "(custom)" / "V5 Battery Cable (180 mm)" -> VEX Prices.txt name: rules (short/long
  assortment, cable stock by inches via `PartPrices.Share`, power assortment); weight = cable length (`WeightNow`).
  Parts list Electronics > Wiring: V5 Smart Cable, Battery cable, 3-wire cable; QuickPlace E over any free port again.
  Zip tie head (`ZipTie.HeadMesh`): rounded corners, filleted top edge, the strap slot open on top (`SlotOffset`); a cut
  tail is the strap's end flush in the slot; a flap's tail leaves the slot. `Inspection` counted batteries as "BATT":
  the battery is BTRY (every build said "no V5 Battery"). Tests `cs/t_cable.cs` (rig / ports / make KIND FROM TO VIA LEN /
  list / look; Temp/cablerig.txt = the rig's parts only), `t_cablecheck.cs`, `t_cablesave.cs`, `t_cablewin.cs`.
  Build 117 (the user's review): no stock lengths and no folding: every cable is as long as its route (smart cables
  crimped from stock, priced by inches of 276-5774); a battery cable past `Wire.BatteryMaxMm` 500 mm (`MaxRoute`) is drawn
  normally up to it and see-through red past it (`SplitAt`, sub-mesh `Over`, far plug red too); the tool won't finish it.
  Brain smart sockets measured by rays (`cs/t_brainmap.cs`: Temp/brainrange.txt "x0 x1 y0 y1 step", brainface.txt z|x):
  openings 0.22" x 0.11" at y 0.33-0.44, latch notch above to 0.50, mouth z +-1.6: ports at y 0.385, brain plugs 0.215 x
  0.105 (`Plug(kind, inBrain)`, PlugMesh scaled by k), latch +y; older cables' brain ends snap onto the ports
  (`Wire.Loaded` over `PneumaticTube.Loaded`). Battery plug 1.0" long, 0.28" in. Clear plug alpha 0.62. No boot at sensors.
  Build 118 (battery cable): no CAD exists (VEX's page and VEX-CAD have none); remade from VEX's KB photo: a 1x4 receptacle
  housing (`Plug(Power)` 0.94 x 0.3, 0.2" of square pegs into the header's cavities, front flush on its face, 0.55" out),
  a latch arm with its hook over the header's ramp (battery: -z side; brain: above the row, so its port's up = back), four
  separate wires fanning from the cavities' 0.223" pitch to a loose bundle over `FanLength` 0.7" (`Densify`, `Round`).
  `cs/t_facemap.cs` (Temp/facemap.txt "PART_NAME origin dir u range step", part-local rays) maps a face's depth.
  Build 119 (smart plugs in the brain go in at an angle, like VEX's brain): the model's port recess has a 45 degree floor
  (y 0.50 at |z| 1.55 to 0.27 at 1.80) and each socket opens square to it (`cs/t_portangle.cs` prints the profiles):
  ports at (x, 0.395, +-1.67), out = (0, 0.707, +-0.707), brain plugs 0.25 x 0.17, 0.3" in.
  Build 120: plugs fill their sockets: the brain openings mapped along the 45 degree axis (`t_facemap.cs` from mouth +
  out x 0.2, dir -out) are 0.31" x 0.28" (lip to latch notch): mouth (x, 0.367, +-1.698), brain plug 0.30 x 0.25, 0.32" in;
  motor/V5 sensor plug 0.43 x 0.30 (their 0.441" x 0.315" socket). Clear plug color (0.4, 0.43, 0.46, alpha 0.84).
  Build 121: the flat cable is 0.28" x 0.08" (`FlatWidth/FlatThick`, nearly the plug's width, as VEX's) and twists
  smoothly along its length so its width meets the far plug's long side too (`TwistTo`, the smaller of the two turns;
  `Densify` puts a point every 0.25" so the twist is smooth).
- v2.0 Beta 2 (build 122, 2026-11-29): `BuildInfo.Beta` = 2 (package 2.0.0-beta.2.N, tag v2.0.0-beta.2.N, notes
  `Release/Release v2.0 Beta 2 (build N).md`; `tidy_release.py N` defaults to beta 2, `--beta=1` for older). Release
  polish: the Play page's `Start(mode)` renamed `SetUp` (Unity logged "Start() can not take parameters" at every launch);
  standing still (`Sandbox`): every omni wheel (drive wheels too) gets `RoundWheels` vertical floor contacts, and `Omnis`
  skips its grip impulses while `HeldStill` (they were applied by the step after HoldStill zeroed the speeds): the demo
  robot standing still 2.2"/2.7° in 12 s -> 0.004"; DriveTrain 24" -> 23.5", turn 90 -> 84-86° (as before). Tried and
  dropped: teleporting/pulling a held robot back to an anchor (set off a gear-train runaway: a coasting train at 22%).
  Smoke test `cs/t_smoke.cs` (load SAMPLE without tying it to its file / go KIND / mark / sim), `t_gameflow.cs`.
- Build 123 (bug fix, a player's report on Discord): Build together refused to join or share with "A session for type:
  build is already registered" (Multiplayer Services keeps one session per type; a joiner whose connection to the host
  dropped stopped BuildTogether but never left, and the service's own Leave throws when the lobby is gone and keeps it).
  `MatchSessions.ClearStale(type)` (leave/delete, else drop it from the SessionManager's dictionary by reflection) runs
  before every share/join/host and after BuildTogether.OnRemoved. Test `bt_stale.sh` (two copies: the host's connection
  drops with its lobby left, then a new share is joined; fails with that exact message when ClearStale is off).
- Screw joints without a setting (`Linkage.SpinsOn`): a screw through a wheel's, gear's or sprocket's middle hole
    is its axle (the round insert spins on it); `Fastens` is false across that pair everywhere (bodies, motor runs,
    the sandbox's hinges), the screw stays tight with the rest (channels, nuts, spacers). `GearTrain` makes such a part
    a rotor of its own (`MeasureScrew`/`FillScrew`: it and what's screwed to it, e.g. a gear bolted to the wheel; the
    `shaft` is that part, the line the screw's), so gears on screw axles mesh and drive.
  - `Linkage` (build mode, like SolidWorks mates): a screw made a joint ("joint:1", right-click) only holds its nut
    (a nut-only joint screw stays with the part under its head, `HeadPart`); tight screws make bodies, joints make
    pins (two non-collinear pins = tight). `MovementManager` (V2) carries the moved body in the pivot and trails the
    pinned bodies (each turns about its pin as little as it can); a grounded part ("ground:1", faint red outline)
    refuses to move; a body pinned to ground only turns about its joint (moves become that turn: CCD over the chain;
    rotations must be about the joint). `NextKind` tells it a move from a rotation. Its Transform gizmo sits on that
    joint (`Linkage.GroundPin` -> `TransformGizmo.MeasureCenter`); `RotateRing` measures the drag from where it began. `Dynamics.Fastened` doesn't cross
    joints.
  - `Sandbox.SimPoint/SimDirection(part, …)`: where a build part's point is now in the simulation (labels use it).
  `MotorDrive.SetCartridge` colors the renderer's current material 1 (loading swaps materials for copies); the cartridge
  window takes a triangle only when its corners and middle all lie on VEX's cartridge.
- `Sandbox` (top bar Simulate; Esc/Stop puts the build back): copies of the parts' renderers on one rigid body per
    tight group (masses from `PartName` grams, kg units, gravity -386.1 in/s², 240 Hz), convex hulls of 120 support
    points (wheels: 48-sided cylinders), layers 16 (robot, collides with itself except pairs that start within 0.1" (`NearGap`); a part held by
    nothing but one shaft, like a spacer, rides on that shaft's body; a lone screw/nut gets a collider) and
    17 (ground at the lowest point or the grid). ConfigurableJoint hinges for bearings and joint screws; each gear
    train is solved in `Turn` (implicit DC motor curve A - B·speed, stall-torque limit, all rotors set to their
    ratio, brake when not driven); cylinders: a limited slide with a damped drive (12 lbf out, a bit less in, 18 in/s,
    equal and opposite so the lighter side moves); omni wheels frictionless with tire grip along their roll
    (`Omnis`) and roller resistance across it (`RollerResistance` 0.25 of the load, Build 53: rubber rollers sinking into
    foam tiles; at 0.05 an all-omni robot glided 80" after a full-speed arc; now it drifts ~25° in a hard arc and stops in
    ~3"; `cs/t_slide.cs` measures arc/spin/swing slide). Chains aren't bodies: copies of their links ride on the frame their sprockets turn in and run at their
    rotor's speed (`SimChain`); treads drive only through the drive wheels' own shapes. `Sandbox.TestSticks` drives it from scripts. `Editor/MotionTestRig`: test builds (gears, drivetrain).
- Sketch open ends: an end lying on another curve (a T after trimming) isn't open. Import: holes the scanner finds
  that aren't round or a plain box get their exact outline (`ImportDialog.ExactShape`).
- File windows (open/save/import/parts list): `TextInput.AfterFileWindow()` keeps what was typed in them from
  reaching shortcuts.
- Camera buttons (`V2 Interface/CameraButtons`): the drag-zoom and drag-pan buttons are hidden; ortho and focus sit
  under the view cube.
- Hover highlights: nothing is hovered over the interface (`HoverSelector`), and a hover manager switched off lets go
  of its outline; `HoverTint` puts a tile's own color back when the mouse leaves. The original's pop-ups
  (Preferences, unsaved changes) are recolored at start (`ClassicRestyle`: only its palette colors are swapped, tint
  strengths kept).
- Outlines: the mask only draws renderers given a colour (alpha 0 = none), so copies that kept the outline bit
  (Instantiate copies the bit, not the property block) don't show up yellow.
- Every part must have a readable mesh for the saw/drill (the original's models and the baked VEX meshes are).
- Builders: `Tools > Protobot > Build Saw and Drill Tools` (`Editor/ClassicToolsBuilder`: saw, drill, measure,
  select toggles (removes the old Join objects), keys and Preferences > Tools), then `Build V2 Interface` (icons in
  `Sprites/V2 Icons`, the custom part materials, `Materials/V2 Polycarbonate.mat`).

- `Sample Builds/6 Motor Drive (3.25 omni, 360 rpm).pbb` (`MotionTestRig.SixMotorDrive` + `FinishSixMotorDrive`): the
  VEX Forum catalogue's flat 6m 360 3.25 layout, per side inner and outer C-channel 2.05" apart, 60T-36T-60T-36T-60T-36T
  in one line, wheels with 60T bolted on spinning on 2.5" screws, motors 600 rpm on normal shafts; ~60 in/s, 4.67 lb.
- Placing on a screw (`Screw.FreeSpot` / `Placement/AxleLine`, used by `HolePlaceDisplacement` and
  `StandoffPlaceDisplacement`): the free stretch of the screw nearest the mouse the part fits in (parts on it measured
  by their mesh near the line), against the nearer neighbour; past the last part still counts.
- What's on a line (`AxleLine.Used`): per part its holes on the line (exact), or its mesh within 0.2" when it has
  none; pieces closer than 0.12" merge (a channel crossed at both flanges is two pieces); nothing past the line's end.
  Moving a wheel by its hole (`HolePlaceDisplacement`) measures it by that hole too (hub flush).
- C (`QuickPlace.Fasten`): through every hole touching the one before (a stacked bracket, spacer, flange), nut after the
  first gap (refuses a gap smaller than the nut).
- Sliding on a line (`AxleLine.Free`): the part follows the mouse along a free stretch, goes against the neighbour
  within 0.15" (`EdgeSnap`; Ctrl: free), over parts jumps to the nearest stretch it fits.
- `Placement/AxlePlaceDisplacement` (first in the list after the thread one): round parts (and nuts onto screws) (middle hole through the
  thin way: wheels, gears, sprockets, spacers, washers, collars, bearings; not nuts/screws/standoffs/shafts) from the
  parts list or the Move tool go onto a screw (free stretch), a shaft (free stretch, following the mouse) or a hole
  (on the face, axle on its line), keeping their turn about the axle. `ConnectingPart` re-forms its connection on any
  hole added or removed (a part slid onto a screw that already has its nut joins it).
- Quick placing (`Tools/QuickPlace`, any tool, nothing being placed): C over a hole = screw through it and the hole
  touching it (hole against hole, 0.03"; refuses a gap or no room for the nut) + keps nut; Shift+C through every
  hole in line (3" look-ahead). Shortest screw whose tip reaches the nut's far end; a threaded hole on the way
  takes it instead of a nut (3/8" reach). Hold F over a hole: a screw ghost (Placement), wheel = length, release
  places; hold F over a screw: a nut sliding on it, wheel = kind; hold E over a screw or hole: a 5/16" OD nylon
  spacer (VXSPACERS), wheel = length. Off the target the ghost goes (back on return); sizes kept for the session.
  Over a free push-in port of a fitting/valve (`HoverPort`: a hole, or the mouse on a VXPNEUMATICS/fitting part
  within 0.3" of one): `V2 Interface/KeyHint` by the mouse ("E  Place tubing"; `KeyHint.Show(key, words)` each frame,
  for wiring too), keybind "PlaceTubing" (E) starts `TubeTool` there instead of the spacer; over a free brain/motor/
  sensor port (`HoverWirePort`) "E  Place wiring (port 11)" starts a cable (`TubeTool.BeginWire`).
- Wiring (`Motion/Wire`, `Motion/WirePorts`): `Wire : PneumaticTube` (same route/points/bend/editor/tokens/undo; parts
  "WIRE-V5" V5 Smart Cable: flat black 0.16" x 0.045" with a clear RJ-style plug + latch + gold contacts at each end;
  "WIRE-3W": black/red/white wires with black 3-pin housings), ends are `TubeNode.Port` nodes at a socket mouth (`depth
  = Wire.PortDepth`, so the cable leaves straight out of the plug). `TubeTool` has a wire mode (`BeginWire(kind, port)`,
  `Pick(..., wire)` ends on `WirePorts.Under`); parts list Electronics > Wiring (actions "wire:V5"/"wire:3W").
  `WirePorts`: the original Brain's ports measured off its model (smart 1-10 on +z, 11-20 on -z, on the back wall of
  the side recesses at y 0.47, z ±1.5, 0.35" apart; 21 on the -x (battery) end; 3-wire A-H on the +x end, 0.2" apart); a device's smart
  socket = HoleScanner's blind 0.315" x 0.441" square (motor, V5 sensors); 3-wire devices / unmodelled sockets: the spot
  clicked. `DeviceKind` by part id. `BrainPortOf(device)` -> `MotorDrive.Number`/`Label`: a motor wired to brain port 11
  is "Motor 11" (unwired ones take the numbers left). `Under` picks the socket nearest the ray (what the mouse is
  over on screen), not the hit point; device sockets are labelled "Smart port", spots "". Port hints draw a ring on the
  port and are off while a motor is controlled (E is its default key). Testing: `cs/t_wire.cs`, `t_wunder.cs`, `t_wsave.cs`.
- Tool hints by the mouse: `Overlay.MouseText` (below-right of the pointer, kept on screen); overlay labels grow to their
  lines (they were 24 px: a second line was cut to "...").
- `PartsManager.DestroyLoadedObjects` switches parts off before destroying them (a build opened over one with parts in
  the same places had its screws find the dying holes: MissingReferenceException spam); `HoleDetector` drops null holes.
- `MotorControls.WatchClicks` ignores clicks while selection is blocked (a cable plugged into a motor took control of it).
  `InputEvent.Claimed` keeps C (color picker) and F (focus) from firing over a hole/screw; `Placement.PlaceNow`.
- VEX-CAD parts that aren't structure lose the hole scanner's odd holes at creation (`Dynamics.CleanVexHoles`: only
  round/square up to 0.3" stay; the middle hole always), and wheels/gears/sprockets get a `HoleInsert` there.
- 2026-11-11 batch: holes from the model's through-openings (`VexHoleFixes.ThroughHoles`: sensors' slots, switches,
  angle/pivot gussets incl. the curved slot as an exact outline; also `GSET-Pack-*`, `SWCH-*`); pneumatic ports
  (`VexHoleFixes.Ports`: cylinders' M5 side ports, reservoirs' 1/8" NPT side ports, valves' ports threaded); fittings,
  couplers and the rubber link are `Screw`s (`ChildPartGenerator.IsFitting/IsStud`, `Screw.Lengths/Studs/Shoulders`);
  `Placement/MountPlaceDisplacement` (cylinder mount on the rod end, rod pivot on the rear clevis); cylinder rod set
  anywhere in its stroke and "loose" (`CylinderDialog`, `PneumaticCylinder.BeginManual/ManualTo`, token `air:0`,
  release key `lkey` in the sandbox); `Tools/Saw Tool/PartBend` (HS shafts and standoffs: Saw > Bend here, smooth
  radius, `bend:` state); `Motion/HingePart` (one hinge part, `hinge:` angle), `Motion/UniversalJoint` (`uj:`),
  `Motion/SlideTruck` (+ `SlidePlaceDisplacement`, `GroupManager.Link`), `Motion/PartColors`, `Builds/SavedGroups`
  (persistentDataPath/Saved Groups), `Thumbnails.ForPart/IconFor` (every tile a render; generated Protobot-style
  icons for VEX families). The Select (cursor) tool is gone: Transform is the home tool; Mirror and Save group are
  in the right-click menu; placing a part switches to Transform; the Paint tool's right-click lists a part's colors.
  Sandbox extras: bogie wheels (`MakeBogieWheels`), rubber link flex (`MakeFlexes`), U-joints, slide trucks, hinges.
- 2026-11-11 second batch: `Tools/BendTool` (key 7, its own rail tool; built by `Tools > Protobot > Add Bend Tool`):
  pick a spot on an HS shaft/standoff (or the rubber link: bends in its rubber), blue ring = angle, green = direction,
  yellow = slide along; `PartBend.ChangeBends` moves what's on the lighter end (never a grounded side; the link's far
  stud). `PartDrilling.CrossDrill` ("xdrill:" in the straight frame, `DrilledHole`, carried by bends): the Drill on the
  side of a standoff/HS shaft. `HoleDetector.Along`: a hole only counts when its axis lies along a detector line.
  `Motion/RubberLinkPart` (stud marks, `Seat` for standoffs, far-stud trigger when bent). Cylinders: `RodSlider`
  (drag the arrow at a selected cylinder's rod), `PneumaticCylinder.Ports` ("ports:back/front"; one key: both = out/in,
  one end = that way then loose). Transform drags: no drag threshold (`ClickDragTool`), grab offset kept
  (`PositionAxis`/`PositionPlane`), continuous moves instant (`MovementManager`), placing tween 0.05 s; Ctrl on a
  rotate ring = 45° (Ctrl+Shift 15°); `Tools/ArrowNudge` (arrows move one snap step, Shift+Up/Down in/out, Ctrl+arrows
  turn; Alt is the original's copy-while-moving). V5 pneumatics: straight/elbow/flow fittings and the plug are
  fittings (`ChildPartGenerator.IsFitting`, holes turned with the fixed mesh), red collars are 0.157" sockets
  (`VexHoleFixes.Sockets`), M5 0.197" ports on cylinders, the V5 solenoid and the V5 tank; fittings' detector line runs
  0.35" past the tip (a trigger wholly inside a hole's mesh isn't reported); colors per VEX's kit guide
  (`PartColors.Pneumatic`). `GearTeeth` (saw > Gear teeth > Take off teeth, "tooth:"). Low Profile Nylock in the NUT
  family. `Builds/ModelExport` (OBJ+MTL / STL, mm or in), `PictureSaver` (top bar Picture), `PartsListWindow`,
  `CrashGuard` (Logs/bugs.log, Recovery copy, crash offer, Help > Report a bug / Request a part; `IssuesUrl` empty
  until the GitHub page exists), `Motion/ElasticBand` (now loops round posts: see the fourth batch).
  Spacers all gray; no black/white spacer copies; any part's colors can be changed.
- 2026-11-11 third batch: opening builds was broken by `CrashGuard.OfferForOpen` (GetFullPath("") on a never-saved
  build's crash copy). `MouseCast`: while placing, a hole near the mouse beats the part body around it (recessed
  valve/cylinder ports). `AxleLine.Used` casts from 3" behind the line (a ray starting inside a hole collider never hits it:
  a standoff went on top of the one a coupler sat in). Fittings screwed into a port move alone (plus what's pushed into
  them) and the gizmo sits on their thread (turn them in the port). Notifications: successes are dropped
  (`FeedbackDisplay.important`), `Interface.Announce` for saved/exported/opened/score. `AirPicker` (cylinder picture,
  click a fitting to give that port air) in the rod dialog and Controls; the sandbox shows "Air: out / in / Loose" on
  a cylinder for 1.5 s after its key; `Sandbox.SetPorts`. `RodSlider`: gizmo-style arrow, stroke track, the Transform
  tool's snap (`RodSlider.Step`). Bend tool: `PartBend.Plan` (`MakePlan/Pose/Pause/Restore/EndRay`): the moving side (and
  what's fastened to it) moves with the preview, drawn orange and outlined; sides found by each neighbour's middle too;
  radius slider (0.5-8 x thickness, log); "Aim at a point" (search over way/angle, tightens the radius if needed); 180°
  (link 120°). Saw > Gear teeth: the mouse anywhere on a tooth picks it (whole tooth drawn). PNMT "Legacy Double/Single
  Acting" (2" stroke, from VEX-CAD's legacy pistons; single acting: back port only, spring return). NUT "Low Profile
  Nylock" (hidden) now uses the original's 1/4" hex Low Profile model, which is VEX's low profile nylock. File >
  Export parts list moved into the Parts list window ("Export text…"). `Editor/FieldPartsBuilder` (Tools > Protobot >
  Build Field Parts): the Override pins, cup, goals, loaders and toggle remade from the official full field
  (`Assets/Protobot/Field/Override/Parts`, LFS), lined up with the old models by `MeshAlign` (its boxes now use every point).
- 2026-11-11 fourth batch: rubber bands and latex tubing are loops round 2+ posts (`Motion/ElasticBand`: `ElasticKind`
  = VEX's synthetic/silicone/EPDM #32/#64 and RoboSource's Soft Stretch/Sterling/Black Platinum #32/#64/#117B by their
  store sizes, VEX latex tubing 1/8" OD x 1/16" ID; pull = bands x wraps x E/3 (λ − 1/λ²) x section, λ = loop x wraps /
  natural loop; neither seller gives forces, E is the rubber's), `BandPost` (a post line: `ElasticTool.PostLine`, its
  radius from a mesh cross-section `Strands.RadiusAt`; a hole: through it; else a point on an edge), `BandShape` (plane
  fit square to the posts, wraps by `ChainPath`), token "loop:kind|bands|wraps|rest|normal|posts" (old "band:" tokens
  convert). `Motion/ElasticTool` (redone like a geoboard app: no window): the band rides
  the mouse, click a post to hook it, it stretches to the mouse (`BandUi.Finger`: on the plane square to the post) with
  "Stretched 1.6x · pulls 1.4 lbf" by the mouse (green/yellow/red by `maxStretch`), click (or drag to) the next post
  and it's on; Shift+click more posts, Enter; a small bar (`BandUi.Bar`: kind, Bands −/+, Wraps −/+, Done; counts kept
  for the next band). `Motion/BandEditor` (a selected band, Transform tool; right-click > Edit band selects it): a dot
  per post: drag onto another post moves it, off into the open unhooks it (3+), click flips its side (3+); a gray dot
  on the band: drag a strand onto a post (`BandShape.spans`/`ChainPath.spanFrom/To` tell which strand): outside the
  loop it goes round it, inside the loop it hooks round its inner side (a V), onto a post the band is already on both
  strands go round it (one each side); the bar is its panel (+ tubing cut length, readout). `ElasticBand.UseKind`.
  Tests: queued mouse presses don't count as "pressed this frame" while Unity isn't focused (and positions are
  dropped): call `ElasticTool.PostAt(ray)`, `Press`, `BandEditor.Dragging` by reflection (`cs/t_bandflow.cs`). Sandbox: a
  SpringJoint per span, spring = tension / span set every step (`PullBands`; an added force exploded on light parts).
  Pneumatic tubing (`Motion/PneumaticTube`, part "PTUB-4mm", V5 4 x 2.5 mm black PU, token "tube:"): `TubeNode`s
  (port = a 4 mm push-in hole on a VXPNEUMATICS part, `IsPort`/`PortFrame`; hole = straight through; point; edge =
  a corner/edge snapped to: `BuildLine` moves that corner of the line out so the bend's middle is a tube radius off
  it, the tube's side on the edge), drawn
  through `Strands.Rounded` with its own bend radius (`bendRadius`, token "tubebend:r", 0.4" to 6", the Bend tool's
  Tight-Gentle log slider `PneumaticTube.BendSlider` in the tool's window and a selected tube's panel), follows its parts; `Motion/TubeTool` (right-click a fitting > Run
  tubing from here, or Pneumatics > Tubing: click/Enter places points, snaps to holes/corners/edges/faces, clicking a
  port finishes) and `TubeEditor` (selected tube: blue dots drag, gray dot on the line adds, right-click removes).
  Visual only (air still follows the cylinders' settings); zip ties not done. No tubing physics (the user tried a
  rope and didn't want it): in the sandbox it's `BuildLine` through its nodes' `SimPoint`s; a port pulled farther from
  its next node than in the build puts that gained length into the straight bit out of the port (`BuildLine`'s
  `stretched`, never past the next node along the port's axis), so the bend stays as gentle as in the build.
  `Strands.Tube` faces outward (it was wound inward: tubes showed their inside). `Motion/StrandIcons` draws their tiles;
  `Motion/ToolBlock` counts the tools that block selection (restarting a tool used to leave selection off). Move/turn
  tools skip bands and tubes (`TagToolRequirement`). V5 cylinders keep the original's labelled body (red VEX wrap):
  `PneumaticCylinder.WithoutRod` cuts the rod out of it; VEX's own STEPs (`C:\Dev\PartSources\VEX V5 Pneumatics CAD`)
  are plain gray. Testing input: `InputSystem.QueueStateEvent` for presses (InputState.Change doesn't make
  wasPressedThisFrame), one step per call while unpaused (Frames inside long scripts hit "PlayerLoop called recursively").
- Build number rule (the user's): after every group of changes, bump the build number by one (Tools > Protobot > Next
  Build Number; from scripts `Tools/AgentTesting/cs/t_bump.cs`), so each number marks an exact version.
- Score reveal (`Game/ScoreReveal`, from `SkillsGame.Finish` instead of the old results dialog): the HUD goes, the
  camera circles the field (aimed above its middle so the field sits under the card), each `SkillsScore.items` entry
  (a scored pin half's middle, its points, kind, goal; the Midfield robot) lights up in turn with a blue glow (UI halo
  + the pin's outline) and its "+N" rises, then flies on a curve into the total at the top middle, which counts up as
  they land (a tick per point, its pitch climbing; slow at first, faster and faster: items light up 0.55 s apart,
  shrinking by 0.8 each; the count 0.16 s per tick down to 0.012 s); the camera sits about 61" out and 55" up, as if
  on the walls; then the breakdown by kind (count × value) and by goal ("Where"), the best line and Exit / Change start /
  Run again. Any key or click skips to the end. `OverrideScoring` fills `items`.
- Lighter models (2026-11-13): `Editor/HiddenGeometry` (Tools > Protobot > Remove Hidden Insides; also run by
  `VexPartImporter` on every baked mesh, after holes and weights are measured) drops pieces (triangles joined by
  shared vertices) that no ray from 64 directions reaches: VEX meshes 13.2M -> 9.9M triangles (wheels 6.2M -> 4.5M,
  V5 electronics file 78 -> 23 MB). `Editor/ModelCleanup` (Tools > Protobot > Clean Up Original Models): copies in
  `Models/Optimized` that the prefabs point at: the motor without its insides (43k -> 12.9k) and the 2.25"/2.5"
  screws as the plain 2" model lengthened (were threaded, 19k). Field pipeline (`glb_to_fbx.py` + `boxes.py`): the
  perimeter's connectors/feet/caps/plungers (276-7596-003/005/006/008/009/010, only under 276-7596 assemblies) are a
  few boxes each fitted to their filled shape (0.1" grid, gaps under ~0.3" closed: a T connector is 3 boxes, 36
  triangles, size within ~0.02"); the clamps' springs (-004) and perimeter screws (SPTM3-TC) are gone; the playing
  area is untouched. Full field 29M -> 8.5M drawn, light 5.5M -> ~3M; the sample robot 979k -> 665k.
- Triangle survey (2026-11-13, `cs/t_planar.cs`, `t_top.cs`, `t_hidden.cs`): flat-face cleanup would save ~0.2% (the
  CAD tessellation is already minimal); the full field's 29M drawn triangles are ~76% perimeter hardware
  (276-7596-003/004/005/006/008/009/010) and ~7.7% fasteners (SPTM3-TC, SBT0832, NNY, THF0832, 94629A270); the V5
  motor is 43k triangles of which ~75% can't be seen from outside (internal parts); screws, channels, gears ~0%.
- Version: `Builds/BuildInfo` (V2 · Beta 1.9 · Build N; the build number in `Resources/Version/build.txt`, bumped by
  `Editor/BuildNumberStep` on every player build or Tools > Protobot > Next Build Number, which also sets
  PlayerSettings.bundleVersion = "Beta 1.9 build N" = `Application.version`, written into saved builds). The home menu
  shows `BuildInfo.Display`.
- Home menu (`V2 Interface/LaunchRestyle`): the original launch window in the Multiplayer screen's glass look (the
  blurred field picture behind, drifting (`Online.BackgroundDrift`), the window smoky see-through with a light edge,
  rows lit white on hover; the 3D view isn't drawn while it's open: `Online.ViewHider`), its version text, a play icon for Play game, recent builds by name (path in a tip), "Report a bug" opens
  the bug report.
- Action log (`Builds/ActionLog`): persistentDataPath/Logs/Sessions/<start>.log, one line per event ("+secs kind text"):
  start (version/computer), step (each undo step's parts: id#instance, place, turn, saved state), undo/redo, tool,
  select, place, build, window, sim, game, click (with what's under it), key, camera, say (Interface.Say/Announce),
  log/warn/error (with stack). Hooks: `StateSystem.OnStateAdded/OnUndo/OnRedo`, `Placement.PlacingId`.
- Bug reports (`Builds/BugReport`; Help > Report a bug, the home menu, the crash offer): a screenshot first, then a
  window (what happened, include build/picture); a zip in Logs/Reports with report.md, session.log, previous.log,
  bugs.log, player.log, build.pbb (now), saved.pbb (its file), screenshot.jpg. Sent to the developer's Discord channel
  through Cloud Code `SendReport` (see Privacy below; the webhook is on the server, never in the app). Developer side: Tools > Protobot > Open Bug Report…
  (`Editor/BugReportOpener`: unpacks to Temp/Bug Reports, opens report.md/session.log, loads build.pbb in Play mode).
- Online play (`Scripts/Online`, namespace `Protobot.Online`; plan and phases in `Docs/Multiplayer concept.md`):
  packages Netcode for GameObjects 2.14 + Multiplayer Services 2.4 (sessions = Lobby + Relay). `OnlineServices`
  (UGS start, anonymous sign-in, `-profile <name>` for a second copy, the name in PlayerPrefs `V2.Online.Name`),
  `MatchSessions` (host/join by code or id, server list, session properties game/mode/hostname (String1-3) and
  build (Number1: other versions are refused), player properties name/team/ready/robot, NetworkManager made at
  runtime), `OnlineWindow`/`OnlineScreen` (home menu > Multiplayer (`GameUi.AddToLaunchWindow`, icon in `LaunchRestyle`), Play
  game > Multiplayer…, File > Multiplayer…): a full-screen page over a blurred picture (`Backgrounds`: a random
  `Resources/Online/Backgrounds` image, made 400 px wide and Gaussian-blurred on the CPU once, slow drift, `Shade`
  darker on the left) with glass panels (`OnlineWindow.Glass*`, `GlassDialog`); pages Server list / Skills
  leaderboard / Host a match / Match lobby (Copy invite); Back to menu presses the hidden "Splash Screen Button"; while
  open the main camera's culling mask is 0 (disabling the camera blacks out the interface too) and shortcuts pause
  (`TextInput.ShortcutsPaused`); the feedback toast gets its own canvas (order 60) so messages show over it. The
  background "Override field.jpg" is the sample intake robot on the full field (`cs/t_bg1-4.cs` re-render it). Linked (2026-11-14) to the Unity Cloud project "ProtobotRebuiltV2" (org LoganLampshade); Relay and Lobby
  work without any dashboard setup (`Application.cloudProjectId`; without it the window says so). `OnlineLaunch`:
  `-join CODE` on the command line joins that match at start (logs "[Online] -join ..." to Player.log; two-copy test:
  the editor hosts by `cs/t_host.cs`/`t_hostres.cs`, the built app runs with `-profile p2 -join CODE`, `t_hostsee.cs`
  lists the host's view). Connection approval carries each client's player id, so the host removes a player whose
  connection drops (closed/crashed app) from the session at once (`MatchSessions.Disconnected`).
- Online matches (`Online/OnlineMatch`, plan in `Docs/Multiplayer concept.md` §3): lobby Start match -> `HostStart`
  (seats: red Left/Bottom, blue Right/Top) -> every computer `SkillsGame.Open` (Match, `online`, setup hidden, no own
  preload) round its own robot, tags its parts `NetPart{robot, index}` and sends a `RobotPacket` (build, custom parts,
  front/center/footprint/start) -> all load the others' robots (`LoadRobots`, field frame, `BuildToField`) -> Loaded ->
  Go: `Sandbox.RobotOf/InputOf/LocalRobot`. Ownership (distributed authority, 2026-11-14): every keyed body has one
  owner seat; each computer simulates its own robot (instant driving, the host too) and the pieces it owns; the rest
  are kinematic on it, following the owner's `State` (30/s: key part pose + speeds as halves, field frame, carried on
  by speed up to 0.1 s, `FixedUpdate` MovePosition). Pieces go to whoever's robot (or owned piece) touches them
  (`Claims`/`Touching`, optimistic, `HostClaim` refuses while the owner's robot holds it; `Release` after 1 s untouched
  and slow; host owns the rest). Robot vs robot: the other robot is kinematic here, its owner gets the push. The host
  relays players' States, takes over a robot whose player stops answering for 2.5 s (switched off, pushable:
  `TakeOverDeparted`), checks robot moves (`Check`: >180 in/s or 18" jumps, logged and recorded). End: every computer
  `onlineClient`; host `HostEnding` waits still/5 s, `Collect` -> players send `Final` -> `Freeze` -> FinishNow ->
  `Everything` (all final poses) + Finish. `Sandbox` skips kinematic robots in `Turn`/`Omnis`/bogies. Ping label top
  left (`UnityTransport.GetCurrentRtt`). Match record `OnlineMatch.LastRecording` (5/s robot middles, checks, leaves).
  Named messages on "protobot.match" (reliable ones over 1 KB chunked). A body is keyed by its lowest-key part
  (`NodeKey`: robot:index:child path) and its pose sent as that part's (`Keyed` offset: body origins differ between
  a live build and a loaded copy). Pieces: "pin:i"/"cup:i"/"toggle:i", spawned ones announced (`Spawn`).
  `SkillsGame.online/onlineClient/onlineMayStart/onlineDrop`, `SpawnMatchLoad(kind, red, loader)`. `Sandbox.Toggle`
  refuses while a game hosts it. Reports (`Online/PlayerReports`: lobby rows and the HUD's Players… window; zip of
  report.md + match.csv + session.log to the Discord webhook through `BugReport.Post`, one per player per session).
  Vote kick (`MatchSessions.VoteKick`, player property "kick"; 3+ players, more than half of the others and 2 at
  least, never the host; kicked and removed players are banned from that session and removed again on rejoin).
  Testing (two copies): `OnlineLaunch` options `-open BUILD -join CODE -team red|blue`, `-host NAME -autostart`,
  `-testdrive POWER`, `-vote NAME|any`, `-logFile` per copy; editor scripts `cs/t_host.cs`, `t_hostready.cs`,
  `t_mstart.cs`, `t_join.cs`, `t_mstate.cs`, `t_rpos.cs`, `t_endrun.cs`, `t_gexit.cs`, `t_drop.cs`, `t_votep2.cs`,
  `t_players.cs`, `t_preport.cs` (makes a player report zip without sending); logs "[Match] following N of M", "robot r ends
  at", "pieces taken by touch". `umcp.py` pins every call to this project's editor (another Unity project may be open:
  never touch it). Build prompts ("check models"): bring this editor forward by its process id (WScript.Shell
  AppActivate) and check the window title before clicking Skip.
  Online setup (2026-11-14): every player places their own robot with the Match practice setup (alliance and Quadrant
  fixed by the lobby: `SkillsGame.online` rows), Ready (`onlineReady`, refused unless `Legal`; `TestAllowIllegal` for
  tests, set by `-autoready`) sends the packet; the host loads once all are in. Match scoring (`OverrideScoring.Evaluate(
  ..., match, redInMidfield, blueInMidfield, mineRed)`, SC3-SC6): red/blue halves for their Alliance anywhere, yellow by
  the Quadrant's Toggle or (Midfield Goal) the Alliance with more Robots in the Midfield, 8 per Robot in the Midfield;
  `SkillsScore.match/red/blue`, HUD "red – blue", reveal says who won. Holding (GG17, host `CheckHolding`): a robot
  touching an opponent that is trying to drive (State header byte) but stuck (frame speed < 3 in/s) against the field
  or another robot: red outline (`Highlights` "holding") and a count on every screen, warned past 3 s, disabled past 5
  (`Msg.Disable`: its owner's drive off for the match). Rejoin: the lobby isn't locked during a match (strangers turned
  away: `MatchSessions` OnJoined + `OnlineMatch.HasSeat`); a seated player's network connecting again gets `Msg.Rejoin`
  (plan, packets, spawned pieces, time) -> `BeginRejoin`/`GoRejoin` -> `RejoinReady` -> host gives their robot back,
  sends owners and `Sync` (exact poses). `MatchSessions.Join` retries on SessionConflict (the lobby drops a crashed
  player a few seconds late). The message handler registers per `CustomMessagingManager` (a new one each network start).
  Tested: 2v2 with four copies (all agree to 0.01"), holding -> disabled, rejoin mid-match, hosting twice in one run.
  The built app's screen can't be captured (computer use refuses it): swap roles to see the joining player's view. The match itself (robots over the network) is next; the user's rule for it: a player who leaves mid-match leaves
  their robot on the field switched off (no drive, can be pushed), the match goes on, Rejoin gives it back.
- Air (Build 79, `Motion/AirSupply`): each robot's tanks (TANK- parts: V5 200 mL, legacy ~90 mL; V5RC R25: 2 tanks,
  100 psi) are one supply for its cylinders. A move (key, `SetAir`) fills the end it moves toward from 0 psi: tanks and
  chamber equalize (Boyle, gauge), or with a legacy Pressure Regulator ("reg:" on it) the chamber fills to its setting;
  single acting retracts free. `Slide.psi` scales force (12 lbf at 100) and speed (sqrt). Fill pressure "psi:" on the
  tanks. No tank = unlimited at 100 psi. Devices window: Air tile + card (`DevicesPanel.Air.cs`: pressure live, Charged
  to / Regulator steppers, moves to half force). Test `cs/t_air.cs` (setup/sim/fire N/read): 1 tank 97.8 psi after one
  50 mm move, ~35 moves to half; 2 tanks + 60 psi regulator steady ~65 moves.
- Parts cost (Build 79, `Builds/PartPrices.cs` + PartsListWindow's Weight/Cost switch and "What to order…"):
  `Resources/Parts/VEX Prices.txt` = rules (regex on the part id, or name:..., fields split on " | ") -> SKU, pack price,
  parts per pack, stock (each / holes 35 / inches 12 / area W L / variety N) and VEX's product name; prices read from
  vexrobotics.com product pages 2026-11-25 (USD). A cut part costs its share of the stock piece; the order packs cut
  lengths into whole sticks (first fit decreasing) and variety packs by the kind most needed. Typed prices and the team's
  inventory (owned counts, by part name, for every build) in persistentDataPath/Parts/Prices.json, Inventory.json. Test
  `cs/t_cost.cs` (demo robot: $1,024 in parts, $1,207 in packs; flex wheels unpriced: VEX's store doesn't list them).
- Mac (Build 79): `Updater.OnWindows` (no Velopack on a Mac; Help > Check for updates says to download), CodeStore opens
  `open -t` without VS Code, Cmd works as Ctrl everywhere. `Tools/AgentTesting/cs/build_mac.cs` builds a universal Mono
  .app (Mac Build Support (Mono) installed 2026-11-25; restart Unity after installing a module). It leaves the UGS packages'
  PrivacyInfo.xcprivacy files out (`PluginImporter.SetIncludeInBuildDelegate`: they collide in a Mac build), sets x64 +
  ARM64 by reflection, restores the backend; the active target is left on Mac: switch back (`cs/t_towin.cs`). Output
  C:/Dev/ProtobotRebuiltV2/Build/Protobot Mac (779 MB .app, ad-hoc signed by Unity; zip it with `python -I Tools/Release/zip_mac.py APP OUT.zip`: entries made
  on Unix with real modes. A zip made on Windows (create_system 0) loses the executable flags on a Mac: "can't be opened",
  a player's report on build 124, fixed 2026-12-01 by re-zipping its release asset). Untested on a real Mac; not notarized (first open: right-click > Open, or `xattr -cr`). Released with build 84 as
  `ProtobotRebuiltV2-mac.zip` on the GitHub release (uploaded by the API after `vpk upload`; Macs don't auto-update).
  A Mac build after the Windows one: PlayerPrefs "t_mac_keep" = 1 makes build_mac.cs set EditorPrefs `V2.Build.KeepNumber`
  (`BuildNumberStep` skips one bump: both platforms carry the same number; multiplayer only joins the same build).
  Announcements: `Tools/Discord/announce.py NAME` posts `announcements/NAME.md` in #announcements ({ping}, {#channel}).
- Band previews (`Motion/BandPreview`): the placing tool and the band editor draw the real band mesh
  (`ElasticBand.BuildMesh`), not lines. Cables: V5 Smart Cable is flat modular cable 0.17" x 0.09" with round edges
  (`Wire.Flat`), and the routing tool previews the real cable and plugs (`Wire.BuildMesh`).
- Installer and updates (2026-11-14, Velopack 1.2.161: `Assets/Plugins/Velopack` netstandard2.0 DLLs, `Builds/Updater`):
  releases are 2.0.0-beta.1.<build> (1.9.<build> before build 70) on GitHub Releases (Setup.exe, portable zip, full + delta nupkg). The app checks 6 s after
  start (and Help > Check for updates), offers Update now / Later, downloads (deltas) and restarts. Velopack's own hook
  handler hung in Unity's player, and Unity's crash handler left running by a hook held files so applying failed (stuck
  at 100%): since 1.9.40 the main exe is `Tools/Launcher` (ProtobotLauncher.exe, net48 + Velopack: runs the hooks in
  ~0.1 s, then starts ProtobotRebuiltV2.exe); the app applies with `WaitExitThenApplyUpdates` and quits (kill after 3 s),
  never auto-applies at start. Update UI: "Update available" (what's new, download size), then the updating screen
  (progress bar, MB, Installing). Test options: `-update-from <folder>` (SimpleFileSource) and `-update-now`.
  Intro (`V2 Interface/Intro`, ~4 s, skippable): sharp field photo (`Backgrounds.Sharp`) pulls back, gear spins in
  (`Resources/Intro/Gear.png`, `Wordmark.png`), blurs into the home menu. Releasing: build (cs/build.cs, Skip the EPO
  prompt), `dotnet publish -c Release -o out` in Tools/Launcher once, copy out/ProtobotLauncher.exe(.config),
  Velopack.dll, Newtonsoft.Json.dll into the build folder, `vpk pack --packId ProtobotRebuiltV2 --packVersion 2.0.0-beta.1.N
  --packDir "Build/Protobot Beta 1.9" --mainExe ProtobotLauncher.exe --packTitle "Protobot Rebuilt V2" --releaseNotes
  "Release/Release v2.0 Beta 1 (build N).md" --outputDir
  C:/Dev/ProtobotRebuiltV2/Releases` (keep that folder: deltas come from the previous full package), then `vpk upload
  github --repoUrl https://github.com/Cranezz/Protobot-Rebuilt --token <git credential fill> --publish --tag v2.0.0-beta.1.N --releaseName "v2.0 Beta 1 (build N)"`, then `python -I Tools/Release/tidy_release.py N` (after any Mac upload: a
  Download table at the top of the notes, the portable zip deleted). Big releases (new features, a new beta) are announced with `python -I Tools/Discord/post_release.py N` (a short post in the Discord server's #releases: the headlines, an Update Pings mention, published to following
  servers; rerunning edits it). Bug-fix builds: `post_release.py N --short` = one line, no ping, the notes on GitHub (the user's rule since 2026-11-22).
  Unsigned (Windows SmartScreen asks once). Installs to %LocalAppData%/ProtobotRebuiltV2.
- Accounts, stats, skills leaderboard (2026-11-14, `Online/Accounts`; packages cloudsave 3.4.2, leaderboards 2.3.5,
  cloudcode 2.10.4, deployment 1.7.2): guests are anonymous players; Account page (Multiplayer > Account) adds a username
  and password to the same player (`AddUsernamePasswordAsync`) or signs in elsewhere; stats (matches, wins, losses, ties,
  points, skills runs/best) are Cloud Save protected data written only by Cloud Code scripts in `Assets/Protobot/Cloud`
  (`SubmitSkillsRun.js` checks size <= 18", 55-75 s, item points and counts add up, then posts to the `skills-override`
  leaderboard (`skills-override.lb`, keep best); `RecordMatch.js` (1 a minute); `GetStats.js`). `SkillsGame.Post` sends a
  legal skills run / an online match result at Finish. Cloud side (done 2026-11-14): scripts and leaderboard deployed
  from Services > Deployment (environment production; script parameters are set in each .js file's .meta `Parameters`
  because in-script params need the Cloud Code JS project initialised; scripts call Cloud Save/Leaderboards with
  `context.serviceToken`); Username & Password sign-in added in Project Settings > Services > Authentication; access
  policy "deny-player-leaderboard-writes" PATCHed to the environment's resource-policy (`cs/t_access.cs`) but NOT
  enforced yet (a direct player post still returns 200: open problem). Tests: `cs/t_cloudtest.cs`, `t_accounttest.cs`
  (throwaway account, deleted), `t_direct.cs`, `t_cleanup.cs` (removes a test player's score and stats).
- Voice (`Online/Voice`, Vivox 16.13): alliance channels in online matches (`OnlineMatch.Go` joins, `Cleanup` leaves),
  push to talk (keybind "VoiceTalk", T) / open mic / off (`V2.Voice.Mode`), a panel top left with a talking light and a
  local mute per player. Vivox was already provisioned for the project; tested with two copies (both on red's channel).
- Version: v2.0 Beta 3 (build N) since build 182 (Beta 2: builds 122-181, Beta 1: builds 70-121; `BuildInfo.Beta`, package 2.0.0-beta.3.N, notes `Release/Release v2.0 Beta 3 (build N).md`, `tidy_release.py N` defaults to beta 3) (`BuildInfo`: Display "v2.0 Beta 1 · Build N", bundleVersion "2.0 Beta 1
  build N", Velopack package "2.0.0-beta.1.N" = `Updater.ReleaseVersion`, git tag v2.0.0-beta.1.N, release notes
  `Release/Release v2.0 Beta 1 (build N).md`; 1.9.N before). Keep productName "ProtobotRebuiltV2": it names
  persistentDataPath. Company Name "Protobot" since v2.0 Beta 1 (was "Cranez"): the launcher moves
  AppData/LocalLow/Cranez/ProtobotRebuiltV2 and HKCU/Software/Cranez/ProtobotRebuiltV2 on first start (`MoveData`). Release notes and the
  laptop playtest prompt are in `Release/`; Windows builds go to `C:/Dev/ProtobotRebuiltV2/Build/Protobot Beta 1.9`.
- `HoleInsert` (HS middle holes): silver square insert on a normal shaft; on a screw VEX's sintered-bronze #8 round
  bore adapter (276-8034, built in code: 1/4" square, bore 0.165", as long as the hole, at most 1/2"); none on an HS
  shaft; flush (no 0.05" lip or placement gap; plastic inserts gone). A screw or shaft leaving the hole hides the insert (`HoleCollider.RemoveDetector` raises `OnSetDetector(null)`). Inserts take their part's layer (hidden while it's
  dragged or deleted) and are in a moved part's preview (`MeshCombiner`).
- `GetConnectedObjects`: a part spinning on a screw (`Linkage.SpinsOn`) moves on its own with what's fastened to it,
  not the whole group, so a wheel can be slid along or off its screw; moving the frame still carries it.
- Sliding: wheels, gears, sprockets and pulleys measure by their middle hole (`AxlePlaceDisplacement.ByHub`: the hub
  goes flush against the neighbour), other parts by their mesh; a nut turns its face to the part it snaps against
  (`AxleLine.Free(..., out edge)`).
- Keys (`Tools/Keybinds`, `Tools/KeybindsWindow`; Edit > Keyboard shortcuts…, or Preferences' footer button):
  every V2 key is a `Keybinds.Add(id, group, label, default, loose)` entry ("Shift+C", Key enum names, PlayerPrefs
  `V2.Key.<id>`); read keys with `Keybinds.Pressed/Held/Released/MainKey(id)`, never a hard-coded `xKey`. Sketch tools
  register as "Sketch.<Tool>". The window also rebinds the original's InputEvents through their `RebindAction`
  (`InputEvent.ShortcutKey`/`CurrentKeysText`); `InputEvent.Claimed` (QuickPlace) claims whatever key the quick keys use.
- Rotate dial (`V2 Interface/RingDial`): while a rotate ring (Transform tool) or the placing R ring is dragged, ticks per
  snap step, the swept wedge and the angle, drawn in the plane of the turn (round its axis, through the drag start).
- Mirror (`Tools/MirrorTool`; key M, Edit > Mirror, Select tool's Mirror button, with a part selected): a mirror icon
  on each side of the part along its own axes (red/green/blue, overlay handles). Click: the part's group (what moving
  it moves; Shift: the part alone) is copied to that side, mirrored through the plane of the group's outside face (the
  copy touches it); hold and drag outward for a gap (snaps to `TransformGizmo.MoveStep`, Shift free), with the plane and
  the copy's box drawn. `MirrorTool.Mirror(targets, normal, point)`: copies are proper turns, each part flipped through
  its own symmetry plane (`SymmetryAxis` from mesh vertices), so symmetric parts are exact mirror images; chiral ones get
  the nearest turn (said in the message). An identical part landing within 0.3" of one already there is skipped; drive
  motors swap L/R and keep turning as their mirror image would (`rev`); chains are left for the Chain tool. One undo step.
  The group includes shafts through it and what's on them (`WithShafts`: shafts aren't screwed into groups); near the
  build's centre line (world plane through the origin) the mirror plane snaps onto it ("on the centre line"), so a
  drive side mirrors exactly onto the other side (tested: 95 of 95 parts on their twins).
- Bend tool on plates (`PartBend.IsPlate`: PLTE, BSPT): across the plate's length about its thin side (`PlateToward`;
  the green ring only flips it), radius from the thickness (`Thickness` = thin side for plates, `Width` for the rings),
  every hole carried round with the metal (`PlacePlateHoles`).
- Sketch editor: clicks don't reach the drawing while a Dialog or Popup is open (choosing a plastic picked/dropped the
  area under the swatch).
- Preferences (`V2 Interface/PreferencesWindow`, Edit > Preferences; the original pop-up opens it instead): laid out
  like the Graphics window (tabs General / Camera / Parts list, ‹ value › rows, info panel), no keys (those are in
  Keyboard shortcuts; footer buttons open it and Graphics). It drives the original's `Setting` objects by name
  ("Light Mode", "Orbit Sensitivity", "Pan Sensitivity", "Zoom Sensitivitiy", "Invert Orbit", "Invert Zoom"),
  `GameElementPreferences.Set`, `AutoSave.Enabled` and the transform snap steps.
- Sliding on a line: when a stretch is so short that both neighbours are within the edge snap, the part goes against
  the one on the mouse's side (`AxleLine.Free`).
- Recent parts list only what was placed (`Placement.Place`). Moving a part by a hole onto a screw
  (`HolePlaceDisplacement.OntoScrew`) takes the smallest turn lining the hole up, except that when it snaps against a
  neighbour the grabbed hole face is the one that goes against it (turned round if needed); it slides the whole
  moving group by the span of its holes on that line into the nearest free stretch.
- Accuracy fixes (2026-11-10): `AluminumSubParts.MeasureHoles` puts every C-channel/angle/U-channel hole collider on
  the VEX model's real opening with the wall's real thickness (flange holes were 0.008" off); `HoleFaceSelectionResponse`
  snaps a clicked hole face to the hole's axis (round colliders gave sideways faces); `ConnectedObjExtensions.Owners`
  maps pieces inside a part (a cylinder's rod thread) to the part; `Sandbox.View` Free/Robot/Part camera with
  `PivotCamera.ShiftFocus`; `Motion/VexHoleFixes` (long slots on structure, GPS lens, standoff retainer pockets,
  click-on spacer holes); new parts on the grid spawn with the model's middle under the cursor;
  `Placement/CappedShaftPlaceDisplacement`. Shoulder screws are `Screw`s (`ChildPartGenerator.Fixed` turns VEX's model to the app's screw convention; `ScrewPlaceDisplacement.ShoulderRise`: the shoulder stops on a thread). Bogie wheels: mounting holes (`VexHoleFixes.BogieMounts`), wheels hinged bodies in the sandbox (`Sandbox.MakeBogieWheels`, pin friction). License plates: `Motion/LicensePlate` (team number on both faces; right-click > Team number…). The catalog follows the user's family list (see AGENT_HANDOFF.md).
- `Sample Builds/6 Motor Drive with intake.pbb`: the 6-motor drive plus a 12" shaft across the front (upper hole row, z = 6) from a
  blue motor bolted outside the right outer channel, four 3" flex wheels (keys I/K). Game findings: the drive's 1.4" ground clearance
  stops lying pins going under it (a real intake needs a ramp/hopper), and the Toggles are ~13" up the wall (they need an arm).
- `Sample Builds/V2 Features.pbb` (made by `Editor/MotionTestRig` stations): chains of every kind (Normal 10T/48T/15T
  loop and 24T/40T, HS with an idler, 6P, tank tread, traction tread), three geared motors, a named drivetrain (sides
  set), a cylinder whose rod plate is grounded (its body moves), jointed plates and a grounded one, and
  `MotionTestRig.SprocketPlate` at z = 18: 20 sprockets on 14 shafts at three heights, 7 chains (HS, Normal, 6P with an
  inside idler) all driven by the "Sprocket plate" motor, and a C-channel arm on shaft collars. Rebuild it when features change.

- 2026-11-15 batch (Build 42):
  - Replays (`Game/Replays.cs`, `Game/ReplayViewer.cs`): `ReplayRecorder` (started by `SkillsGame.StartRun`, not online)
    samples every simulated body (layers 16/18) 10x/s in the field frame; each body's draws are recorded as a build part
    index + child path (`Sandbox.SourceOf(copy)` maps copies to build renderers) or a field mesh/material name; the file
    (.pbr = gzipped JSON, persistentDataPath/Replays, newest 30) carries the robot's ObjectData + custom parts. The viewer
    remakes the parts 20000" below (SceneBuild.GeneratePart), copies their meshes onto bodies, destroys them; on the
    game's field (back to setup after) or a new one; bar: play/pause, timeline, speed, follow/free camera, save. Results:
    Watch replay; File > Open replay…; the leaderboard's Watch (Cloud Save public key "skills-replay", saved only when
    the run is the player's leaderboard best, max 1.5 MB base64: `Accounts.SaveReplay/LoadReplay`).
  - Reports: leaderboard rows' Report (`PlayerReports.OpenRun`, replay attached), Account > Appeal (`OpenAppeal`), both
    to the Discord webhook. Moderation: Tools > Protobot > Skills Leaderboard Moderation (`Editor/LeaderboardModeration`,
    admin API by reflection: removes a score and its replay).
  - Leaderboard writes: the deny rule only works through `https://services.api.unity.com/access/resource-policy/v1/...`
    (the older `/access/v1/...` path saved it but it wasn't enforced); statements "deny-player-leaderboard-writes" and
    "deny-player-leaderboard-any-write" (urn:ugs:leaderboards:/*). Direct and SDK posts now get 403 code 56; Cloud Code
    still posts. Cloud Code deploys from scripts: `cs/t_deploy.cs` (Deployments.Instance providers' DeployCommand).
  - Saw: `PartCutting.IsElectronic` (motors, sensors, brain, battery, radio) can't be cut (they're hollow after
    HiddenGeometry and VEX doesn't allow it). Default start (`SkillsGame.ClearOfPieces`): slides along the wall, then tries
    turned sideways, to the first spot that's legal and clear of the pins/cups by the wall (`GameField.PieceSpots`).
    `Sandbox.Stop` no longer brings the build tools back while a game or replay is open.
  - Motor hold mode (`Controls.Hold`, token "hold:1", Devices card Brake/Hold): the sandbox stops the train when its motors
    aren't driven (`Turn`).
  - `QuickPlace.FastenAt(face, into)`: C's screw and nut along a line, for builders. `MotionTestRig.DemoRobot()` /
    `FinishDemoRobot()` (+ `HoleNear`, `Seat`, `Bolt`): the Override demo robot on the 6-motor drive (deck on standoffs,
    1x5 rails, back wall, front tray on angles + 3" flex-wheel top roller (I/K), Brain on the right rail, 12" arm on a
    collar (U/J, red cartridge, hold)): `Sample Builds/Override Demo Robot.pbb`, 16.9 x 16.8 x 17.2, 9.4 lb. Picks up a
    lying pin (drive into it with the roller on) and holds it; reverse drops it. The arm reaches the Toggles but pressing
    one doesn't flip it (contact goes through its hinge; detent ~1 N·m). Testing physics needs the editor in front
    (AppActivate its PID): in the background it runs ~6 FPS. The default skills start puts deep robots on the cups by the
    wall: that's why ClearOfPieces exists.
  - Controller (Phase 7, `Devices/V5Controller.cs`, `Devices/ControllerScreen.cs`): slots Axis1-4 +/- and L1..A, each a
    key and a gamepad path; defaults: axes on the Keybinds drive keys + gamepad sticks, L1/L2 U/J, R1/R2 I/K, X/B E/Q,
    A Space, gamepad shoulders/triggers/d-pad/face buttons. Saved per build (`BuildData.controller`, OptionalField, JSON),
    else PlayerPrefs "V2.Controller.Default" (Use as my default). `Sandbox.Sticks` reads it; `Controls.Held/Pressed(key)`
    also fire from the gamepad control of the button that key is on; `Controls.DriveLayout` shows the bound keys.
    Edit > Controller…, Devices > Controller tab button.
    The screen (2026-11-15, the user asked for Steam style): VEX's catalog render of the V5 Controller (vexrobotics.com
    276-4820, downloaded with the user's OK, cut out: Resources/Controller/V5 Controller.png, 1200 x 871, credited under
    it) with a column of rows each side and lines to the controls (ControllerScreen.Spots = pixel positions in that picture; cut out with the shadow removed: the grey under the controller, flood-filled from the border below lum 100, 200 along the top so the shoulder tabs stay).

## Robot code (Phase 9, started 2026-11-15, Build 46)
- Interpreter (`Assets/Protobot/Scripts/Runtime/Scripting`, namespace `Protobot.Scripting`, our own: the user chose it
  over IronPython so C++ can compile to the same VM later): `Lexer` (INDENT/DEDENT, f-strings split into `FPart`s) ->
  `Parser` (AST in `Ast.cs`) -> `Compiler` (stack bytecode `CodeObject`s; slots for function locals, `LoadDeref` depth<<16|slot
  for closures, class bodies use a dict, comprehensions are small functions, finally bodies inlined on break/return) ->
  `Interpreter` (one `Fiber` per thread with its own frames, so a built-in returning `Suspend` (a time or a condition)
  pauses it anywhere; `Step()` runs each fiber up to `Budget` 4000 instructions; `CallSync` for key functions/dunders,
  which can't wait). Values are plain C# (long, double, bool, string, `PyNone`) + `PyList/PyTuple/PyDict/PySet/...`;
  `Ops` = operators/printing/format specs, `Builtins` = builtins, exceptions (PyClass tree), str/list/dict/set methods,
  math/random/time. Missing: generators, `with`, async. `SelfTest.Run()` (36 programs with Python's output, from
  execute_code) must stay all-pass; ~7M instructions/s in the editor.
- VEX API (`Scripts/Robot Code`, namespace `Protobot.RobotCode`): `VexModule` = module "vex" laid out like VEXcode V5
  Python (constants as `PyEnum`s compared by type+value; unit args read by name, `UnitName`); `VexDevices` = Brain
  (screen text grid `BrainScreen`, timer, battery, three_wire_port a-h), Controller (axes/buttons from `V5Controller`,
  off while typing or `!Sandbox.DriveEnabled`), Motor/MotorGroup, DriveTrain/SmartDrive (wheel_travel, track_width,
  units, external_gear_ratio = motor turns per wheel turn; SmartDrive turns by the gyro in a poller), Inertial,
  Distance, Optical, Rotation, Bumper/Limit/DigitalIn, DigitalOut/Pneumatics, Encoder/Potentiometer, Line/Light/Sonar/
  Gyro, Timer, Thread, Event, Competition. Devices are looked up by port through `V5Brain.Get<T>`; a missing device
  warns once in the output and does nothing (as hardware). Defaults as VEXcode: velocity 50%, stopping COAST, velocity
  unit RPM when not given.
- `RobotProgram` (static `Current`): runs in `Sandbox.FixedUpdate` before the gear trains turn (`Step`); time = the
  physics' time. Each motor the code touches gets a `MotorControl` (the V5 motor's firmware: Voltage, Velocity (feed
  forward + PI), Position (motion profile then hold/brake/coast), `degrees` integrated from `MotorDrive.Level`);
  `RobotProgram.Owns(motor)` makes `Sandbox.Update` leave it alone (keys don't drive it); `MotorDrive.Coasting` = no
  winding brake in `Turn`. Periods: Program / Autonomous / Driver with a time limit; a `Competition`'s callback starts
  when the main program ends (or after 3 s). An uncaught error stops the program; its line and trace go to the output.
- `CodeStore`: the program is `BuildData.code` (OptionalField, in build.json; `SceneBuild` loads/saves it, CompareData
  sees it); "VS Code" writes persistentDataPath/Robot Code/main.py + vex.pyi (`ApiStub`) and polls the file's time.
- `CodePanel` (top bar Code, Edit > Robot code…): movable/resizable window; the editor is a transparent TMP_InputField
  over a `PythonColors` rich-text copy (tokens wrapped in `<noparse>`), gutter and error bar follow its scroll in
  LateUpdate; font `MonoFont` = the OS's Consolas/Cascadia/Menlo made into a TMP font at runtime; Tab = 4 spaces and
  auto-indent through `onValidateInput` + `pendingInsert` (a paste, i.e. Ctrl+V or several characters in one frame, keeps
  its own indentation and its tabs become 4 spaces), own undo stack (Ctrl+Z/Y), Ctrl+/, Shift+Tab, F5/Shift+F5. Tested
  with real typing (Build 47). Never open the panel from a script in Edit mode: it lands in the scene.
  Run checks syntax first, starts the sandbox if needed. `Examples` (8 programs).
- Game: a Match with autonomous on runs the program's autonomous for 15 s (`SkillsGame.StartCode`), then its driver
  control for 1:45 if it's a competition program (`CompetitionProgram`: `Competition(`, `opcontrol`, `drivercontrol`);
  `EndRun` stops it. Online (Build 54-55): the host's "Autonomous period" switch (Host a match, PlayerPrefs
  `V2.Online.Autonomous`, session property `auton` -> `MatchPlan.skipAutonomous`); every computer runs its own robot's
  program on its own robot (each simulates its own), `ResumeCode` on rejoin; `V5Brain.Mine` keeps other robots'
  devices off this computer's Brain (`Sandbox.RobotOf`/`LocalRobot`). Test: `cs/t_brain2.cs`, the two-copy flow with
  `cs/t_onl_pbb.cs` (joining copy's build, `online_test_program.py`) + `t_onl_code.cs` (host), `t_rpos`/`t_rhead`
  (autonomous ~10.8" both, as offline `t_offmatch`/`t_offm2`; a piece in the way changes the driver spin).
  `ActionLog`/`CrashGuard` read nothing from Unity off the main thread (a threaded log threw: `t_threadlog.cs`).
- Programming Skills (Build 48, `SkillsGame.Mode.Programming`, `SkillsRun` = not a match): the skills start/field/Match
  Loads, 1:00 of the program (Period.Autonomous, so a competition program runs its autonomous), `DriveEnabled` off, no key
  card (`GameUi.ShowControls`), HUD "PROGRAM"; best kept apart (".Programming"); posts only when a program ran
  (`ranCode`). Cloud: `SubmitSkillsRun.js` with run.kind "programming" -> leaderboard `programming-skills-override`
  (`programming-skills-override.lb`) and stats programmingRuns/Best; replay key "programming-replay"; the replay's
  `build.code` holds the program (reports include it). `Accounts.Board(programming)`, the leaderboard page's Driving /
  Programming switch, the moderation window's toolbar. Deploying Cloud Code from scripts: the package can leave every
  script's name empty after a reload ("Cannot deploy cloud code scripts with the same name"): `cs/t_deploy_scripts.cs`
  sets them from the path first. Test data: `cs/t_cleanup.cs` clears both boards for the editor's test player.
- `Main.unity` has a stray "Sandbox" GameObject saved in it (not the live one): Sandbox's Update/FixedUpdate/LateUpdate
  return unless `instance == this` (it ran the robot program twice a step).
- Build 50 (robot code for every team): research said competitive teams use PROS/VEXcode C++ with LemLib / EZ-Template /
  JAR-Template (odometry, PID moves, boomerang, pure pursuit, motion chaining), beginners VEXcode Blocks/Python.
  - Brain screen (`BrainCanvas`, `BrainScreenView`): VEXcode's whole brain.screen API on 480 x 240: pixels (rect, circle,
    line, pixel, pen/fill colors, pen width, origin, clip, render() double buffering) plus text items (grid print in the
    font's cells, print_at with baseline y, opaque backgrounds painted into the pixels; a text over the same spot
    replaces the older one), fonts (`FontType` values = their pixel height), touch (click/drag the view: pressing,
    x/y_position, pressed/released callbacks keep the program alive). `Color(r, g, b)` / `Color(0xRRGGBB)` /
    "#RRGGBB" (`VexColorValue`). Controller screen shown beside it (3 x 19); `controller.rumble(".-")` shakes it and a
    gamepad (`VexController.Buzzing`). The code window's bottom grows to 280 px for the Brain screen and Graph tabs.
  - Insert devices (code window header, `DeviceConfig`): VEXcode-style configuration from the build between marker
    comments (replaced on re-insert): motors (port, cartridge, reversed, names from Controls.GivenName), sensors,
    pneumatics (DigitalOut), MotorGroups + DriveTrain/SmartDrive measured from the gear train (wheel size snapped to
    VEX sizes, track width between the L/R wheels, motor turns per wheel turn). Examples with "# {devices}" ...
    "# {/devices}" get it filled in (`Examples.Fill`, tokens {track} {wheel} {wheel_rpm} {deg_per_inch}).
  - Tuning graph (`TuningGraph.cs`: `TuningData` + `TuningGraphView`, code window Graph tab): printed "name: number"
    pairs and every motor the program drives (speed vs target speed, position vs target), 50 a second, last 60 s;
    legend list on the right (click to show/hide, kept between runs); motors' lines start hidden once the program
    prints values; odometry pose (odom x/y/theta) from the motion module.
  - `motion` module (`MotionModule.cs`, LemLib's names snake_case + camelCase): Drivetrain, TrackingWheel (Rotation,
    Encoder or motors), OdomSensors, ControllerSettings (LemLib's 9 numbers), ExpoDriveCurve, Chassis: calibrate,
    set_pose/get_pose (Pose prints its values), turn_to_heading/point, swing_to_heading/point (DriveSide), move_to_point,
    move_to_pose (boomerang, lead, horizontal drift slip limit), follow (pure pursuit), wait_until/_done, cancel,
    tank/arcade/curvature. Motions queue (each waits for the one before; wait=True blocks); controllers run every 10 ms
    so LemLib constants mean the same; odometry every physics step (inches, heading clockwise from +Y). Tested on the
    6-motor drive: straight odom within ~1" of the truth; without an IMU the heading drifts in turns (as real robots).
  - Fixes found by robot code: a print listener throwing broke the interpreter's stack (listeners isolated; any C#
    exception under a built-in becomes a Python RuntimeError); the motor firmware's speed loop gain 2.5 chattered
    (now 0.5, integral 4/s), position moves settle after 0.08 s within 2 deg; the motion profile's stop is 0.35 s
    (0.12 s out-braked the tires); coasting motors drag (`Sandbox.CoastDrag` 0.1 of the brake); omni wheels grip along
    their roll against the robot's weight on them, shared between a wheel's contact points (they spun in place under
    full power). DriveTrain drive_for 24" -> 24.0", turn_for 90 -> 86-87 (open loop, as real robots).
  - Performance (Build 50, measured in a built app with `-benchmark-game`, `Game/GameBenchmark`: setup 5 s + a 20 s
    driving run, frame times/1% low/CPU/GPU to a text file): RTX 3070 Ti, Ryzen 7 3700X, 2560 x 1440, full field + demo
    robot: setup 304 FPS (1% low 115), run 255 FPS (1% low 107), no frame over 16.7 ms. Fixed: ModelExport.BuildName's
    FindAnyObjectByType every frame (1.7 ms with the field), QuickPlace's InputEvent.Claimed per shortcut per frame
    (1.7 ms: once per key per frame, off in games/sandbox), HoleDetector.Update copying a set every frame, IsDeleted's
    NameToLayer, hole detectors and their triggers switched off while a game is open; replays keep the full frame rate.
- C++ (Build 51; the user's rule: build what team members actually use, see memory "research-what-members-use"):
  research said experts write PROS + LemLib / EZ-Template or VEXcode C++. `Runtime/Scripting/Cpp.cs`: `CppLexer`
  (#define constants, #include/#pragma ignored, raw strings) + `CppTranslator` = C++ -> the Python AST (`Ast.cs`), so the
  same compiler/VM runs it and errors point at C++ lines. Covers functions/prototypes, structs/classes (fields, ctors with
  init lists, overloads by arg count, methods, inheritance, out-of-class `void A::f()`), lambdas (hoisted defs; writes to
  captured/global vars get nonlocal/global from per-function analysis), for/while/do/switch (fall-through, continue
  runs the step), range-for, auto, & * -> nullptr as plain refs, namespaces (own: flattened; pros/vex/lemlib/std:
  modules), `using namespace X` (star import gathered at the top), enums (`__enum`), casts, printf/cout, int division
  and % with C++ rules (`__cdiv`, `__cmod`, `__cint` on int-typed vars), designated init `{.x = 1}` -> keywords
  (names as written). Entry: `main()` if defined, else `initialize()`, `competition_initialize()`, then
  `__competition(opcontrol, autonomous)`. `CppTranslator.LooksLikeCpp` picks the language (#include, pros::/vex::,
  `void f(...) {`). `CppRuntime` (the helpers, `CFormat` printf, std:: + C math globals, M_PI); `Builtins.CppMethod`
  (push_back, size, empty, back, substr... on lists/strings/dicts). `RobotProgram.Start` translates when C++
  (`program.Cpp`: Brain/controller screen print take printf formats).
  `Robot Code/CppApi.cs`: PROS module (Motor/MotorGroup signed ports, move/move_velocity/move_absolute..., Controller
  get_analog/get_digital/_new_press/print/rumble, Imu, Rotation in centidegrees, Distance, Optical, adi DigitalOut/
  Pneumatics/DigitalIn/Encoder, Task(lambda), delay, millis, lcd = Brain screen lines, enums incl. bare ANALOG_*/
  DIGITAL_*), VEXcode C++ "vex" (lowercase classes and units, ports, colors, fonts, competition.autonomous/
  drivercontrol, task/this_thread sleep; `VexObject.TryGetAttr` maps Capitalized and camelCase to the Python names;
  `VexModule.WaitFlag`: spinFor(fwd, 90, deg, false) = wait), lemlib = the motion module (`IMotorSet`, `IAngleSource`,
  `IInertialSource` take PROS devices; options by either spelling; positional async false waits; telemetrySink).
  Editor: C++ highlighting, // for Ctrl+/, indent after {, } outdents, label "C++ · N lines", VS Code file main.cpp.
  Insert devices writes PROS (or VEXcode C++ when vex.h) config (`DeviceConfig.GenerateCpp`). Examples 12/13: PROS +
  LemLib (as LemLib's example main.cpp), VEXcode C++ competition template. Tests: `cs/t_cpp_lang.cs` (language vs real
  C++ output), `t_cpp_pros.cs`, `t_cpp_vex.cs` (write `while (1)` in test strings: the MCP blocks "while (true)").
  Not yet: LemLib path files (ASSET), templates of your own, operator overloading, references to numbers,
  function-like macros, VS Code C++ headers for IntelliSense.
- EZ-Template (Build 52, `Robot Code/EzTemplate.cs`, module "ez" / cpp:ez; globals master, Drive, Auton, fwd/rev when the
  source has "ez::" or "EZ-Template"): `ez::Drive(left ports, right ports, imu, wheel, wheel rpm)` (v2: 6 args =
  cartridge + ratio driven/driving, drive PID/exits in encoder ticks, v2 defaults); its PID every 10 ms (start_i, integral
  reset at zero crossing), exit conditions (small/big error times, not moving = `stuck`); a motion starts at once and
  keeps holding after its exit (drive/turn/swing) until the next one or the sticks; pid_drive_set (heading hold on
  `headingTarget`, slew min speed over distance), pid_turn_set/relative (behaviors raw/shortest/longest/cw/ccw = `Aim`),
  pid_swing_set (opposite speed), pid_odom_set (distance, {{x,y},dir,speed} point, {{x,y,t},...} boomerang, list =
  pure pursuit with look-ahead), pid_wait / _until / _quick / _quick_chain (target pushed on by the chain constant),
  pid_speed_max_set, odom (motors or ez::tracking_wheel + IMU; without an installed IMU the heading comes from the wheels
  and `DeviceConfig.TrackWidth`), opcontrol_tank/arcade_standard/flipped (EZ's curve, threshold, active brake), v2
  names (set_drive_pid, wait_drive, set_pid_constants(&chassis.headingPID...), set_exit_condition(chassis.turn_exit...)).
  Unknown chassis members do nothing (one warning; tuner/curve-button/print ones silently: `EzDrive.TryGetAttr`, so
  `VexObject.TryGetAttr` is virtual). Auton selector `ez::as` on the Brain screen (touch its left/right third to page;
  PlayerPrefs "V2.Code.EzAuton"); selected_auton_call runs it in its own fiber and waits. Unit literals in the lexer
  (24_in, 90_deg, 500_ms, cm/mm/m/ft/tile, rad/rot, s/min: inches, degrees, ms). pros::competition (not connected),
  bare MOTOR_BRAKE_*. Insert devices writes `ez::Drive chassis(...)` for EZ programs; example 14 "C++: PROS +
  EZ-Template" (its template's autons). `VexController` axes read `Sandbox.TestSticks` when set (tests).
  Tests: `cs/t_ez1.cs` (template main.cpp), `t_ez2` (chaining, pure pursuit, boomerang), `t_ez3` (v2), `t_ez4` (the example,
  page 4), `t_ez5` (opcontrol_tank on test sticks), `t_ez_imu.cs` (bolts an IMU on the loaded build: no sample has one),
  `t_eztouch`, `t_units`, `t_marks`/`t_ezpos` (read results). Finding (fixed in Build 53, roller resistance 0.25): the all-omni
  drive slid far sideways (pure pursuit 30" off); now EZ odometry stays within ~2" (with an IMU), pure pursuit with a
  fast corner ~7" (sliding out, as EZ warns for all-omni bases without a sideways tracking wheel).
- Debugging (Build 56, what teams use: VEXcode's Monitor + print; VEXcode/PROS have no breakpoints): the code window's
  Monitor tab (`CodeMonitor`, rebuilt 10x/s): threads (`RobotProgram.Threads`, `Fiber.Snapshot()` = calls, lines, locals
  from `slotNames`), the line each is on (marked in the editor: `runBars`), monitor_variable("x") / monitor_sensor
  ("motor.position") (VEXcode's, names as strings; sensors call only API built-ins) and pinned names first, then the
  program's other globals (not modules/functions/classes/devices/imports or names present before it ran:
  `systemNames`); TMP links: t:N thread, l:N line, v:name pin. Pause (F6, refused in games) and Step (F10, Shift 0.1 s):
  `Sandbox.StepOnce`; a paused sandbox now skips FixedUpdate (the program and motors ran on while paused). Console:
  clear_console(), set_console_text_color(), ANSI escapes ([31m, 38;2;r;g;b, 0m, 2J) in `CodePanel.Console`; octal
  escapes in both lexers. `Frame.last` = the instruction run last (a loop reported the line before it). C++: `Type
  x(name);` with a known function/variable is a variable, not a prototype (`IsKnownValue`: pros::Task t(fn) never ran).
  Tests: `cs/t_mon1.cs` (self-test, octal, snapshot), `t_mon2`/`t_mon3` (Python/PROS in the window), `t_mon5` (Task forms),
  `t_mon6` (wait lines).
- VS Code C++ (Build 57): `CppHeaders.Write` (from `CodeStore.OpenExternally`) puts include/main.h, api.h (PROS), vex.h
  (VEXcode C++ + waitUntil/repeat), lemlib/api.hpp, EZ-Template/api.hpp (v3 + v2 names, unit literals), protobot_sim.h
  (the std headers, or stand-ins when no compiler is installed: `__has_include`), robot-config.h, .vscode
  c_cpp_properties.json/extensions.json/settings.json and compile_flags.txt (clangd) into the robot code folder; the
  headers are `Resources/Robot Code Headers/cpp_*.txt` and declare only what the simulator runs: `cs/t_hdr1.cs` parses
  them and looks every declared member/function up on live objects (569 names, all present). Found and fixed with it:
  `Type x(value);` was taken for a function declaration whenever the argument wasn't a literal (`LooksLikeType`: an
  unnamed parameter must be int/double/.../a pointer, reference, template or a class of the program), so
  `pros::Controller master(pros::E_CONTROLLER_MASTER)`, `motor m(PORT2)` and `pros::Task t(fn)` made nothing;
  `using namespace vex` hid robot-config's Brain (Python's Brain class); EZ `interfered` is a bool; VEXcode names added
  (thread interrupt/join, motor voltage, encoder rotation/resetRotation/setRotation, inertial startCalibration, distance
  objectRawSize, gyro setRotation/isCalibrating); PROS CONTROLLER_MASTER, MOTOR_GEARSET_6, MotorGears, IMU; the
  translator does vex.h's waitUntil(cond) and repeat(n).
  Build 58: compile-checked with libclang (`pip install libclang` from PyPI, user-approved; no other compiler here):
  `Tools/AgentTesting/cpp_hdr_check.py <folder from cs/t_hdr2.cs>` parses each header alone, `cpp/pros_daily.cpp`,
  `cpp/vex_daily.cpp` and the C++ inside t_cpp_pros/t_cpp_vex/t_ez1-3 (total 0 = clean; a typo is flagged). Fixed:
  main.h's PROS_USE_SIMPLE_NAMES redefined (now #ifndef), the std::function stand-in's constructor defined (a lambda
  needs it), EZ `drive_brake_get` (runtime returns the PROS brake enum), `pid_tuner_enable/disable/enabled` declared.
  Only the stand-in std path is checked (no real std headers on this PC). The two daily programs also run in the
  simulator (`cs/t_hdr5.cs` + t_hdr6/7 pick the file, t_hdr8 the driver period; read with t_marks.cs).
- Blocks (Build 59, `Robot Code/Blocks`, namespace `Protobot.RobotCode.Blocks`): VEXcode V5 Blocks' toolbox (Drivetrain,
  Motion, Looks, Events, Control, Sensing, Operators, Variables; block wording from VEX's Blocks reference,
  api.vex.com/v5/home/blocks, whose pages write each block as scratchblocks text). `BlockDefs`: a block = a spec
  ("drive {dir} for (200) {dist} ▶": (n) number, [t] text, <> boolean, {opts} dropdown, {@kind} a robot device,
  {$num}/{$bool}/{$event} variable/message, {=num} name label, ▶ VEXcode's expand option) + its Python ("%dt.drive_for($0,
  $1, $2, wait=$T)"; "#$a($b)" = dropdown value wraps a slot). `BlockModel`: `Block` (fields, inputs, next, mouths, x/y),
  `BlockProgram` (stacks, numbers, booleans, events, config); saved as Python whose first line is "# Protobot blocks:
  <base64 deflated JSON>" (+ a notice line), so Run, saved builds, games, online, VS Code all see plain Python (Newtonsoft,
  MaxDepth 4000, ObjectCreationHandling.Replace). `BlockCode`: the Python as VEXcode makes it (config, variables/
  Events, a def per hat, event hookups, Competition for autonomous/driver hats, when-started threads; loops wait 5 ms;
  a device the robot hasn't got becomes `pass  # ... needs a ...`; `lineBlocks` maps lines to blocks, HeaderLines 2).
  Devices come from the config's `name = Class(` lines (DeviceConfig.Generate, refreshed by Devices). `BlockGraphic`
  (Scratch shapes via Earcut, polygon raycast), `BlockView` (manual layout; laid out again OnEnable: TMP measured while
  hidden reads 0 wide), `BlockEditor` (categories, palette, canvas pan/wheel/Ctrl+wheel zoom, drag by polling the mouse
  (views are remade on drop), snap under/into mouths/over a stack's top/reporters into slots, drop on palette =
  delete, right-click Duplicate/Delete, canvas Clean up, Make a Variable/Boolean/New message dialogs, own undo).
  CodePanel: header Blocks menu (New blocks program, 3 `BlockExamples`, Show the Python (read-only), Convert to a text
  program (Ctrl+Z turns it back), Clean up); running blocks lit, the failing block red and the error names it.
  Tests: `cs/t_blk1.cs` (generator, round trip), `t_blk2` (open a new blocks program), `t_blk4` (reload, Python view,
  convert), `t_blk5`/`t_blk6`/`t_blk7` (error block red), `t_blk8` (examples compile), `t_blk9`/`t_blk10` (tank example
  drives 161" straight on test sticks). Not yet: print precision, ask/answer.
  Build 61 (VEX's Variables reference and the KB's "Using My Blocks in VEXcode V5"):
  - My Blocks (category "My Blocks", `BlockProgram.myBlocks`: `MyBlock` name + parts number/boolean inputs and labels,
    stable input ids): Make a Block dialog (`BlockEditor.MakeBlockDialog`: name, Add an input (number/boolean), Add a
    label, x per part, preview; up to 10 inputs); `BlockDefs.RegisterMyBlock` makes per-program kinds "call:<key>" (a
    stack block, Python `name(a, b)`) and "define:<key>" (a hat on the canvas whose slots hold "arg"/"argbool"
    reporters: dragging one out copies it, `InDefine`); BlockCode writes `def name(args):` (globals minus the args)
    before the event functions. Right-click > Edit My Block… (`BlockProgram.EditMyBlock`: calls keep the values of the
    inputs that stay, renamed inputs' reporters follow); a define hat can't be deleted while the block is used
    (`CanDeleteDefine`, says how many times); new define hats go below the other stacks and the canvas scrolls there.
    Program kinds are registered before Normalize (`BlockProgram.Prepare`: RegisterDefs, Prune unknown kinds, SyncMyBlocks).
  - Lists and 2D lists of numbers (`ListVar`, Make a List: name + 1-100 items; Make a 2D List: rows/columns 1-20; all 0):
    item (1) of, replace item (1) of ... to, set <list> to (0)(0)(0) (made per list, `RegisterSetList`, only when it has
    10 items or fewer: Fill reads $0-$9), length of; 2D item (r)(c), replace, set (rows apart by |), length rows/columns.
    Positions start at 1 (VEX's): `list[int(i) - 1]`.
  - Comments: right-click a block > Add/Remove comment (`Block.comment`, a yellow note right of its stack with a line to
    it; # lines above the block's Python); right-click the canvas > Add comment (`BlockProgram.notes`, drag by its top
    strip, x removes). `BuildComments` runs in Rebuild.
  - Example 4 "a rectangle with a My Block and a list". Tests: `cs/t_blk11.cs` (no Play mode: My Block + lists + comments
    run on a bare interpreter, 44 3 2 3, edit keeps the call's value), `t_blk12` (Play only: opens the example; refuses in
    Edit mode), `t_blk13` (comment/def lines), `t_blk14` (runs the window's program, start pose for t_pose).
  - Found while testing (fixed in Build 62): a robot standing still in the sandbox crept ~0.1"/s; rectangle turns come out
    ~83° (open loop).
  - Testing lesson: `read_console` can miss compile errors (it pages from the oldest); check Editor.log for "error CS"
    after the last "Reloading assemblies" before trusting a test. Opening the code window from a script in Edit mode adds
    a "Code Panel" to the open scene (not saved): remove it with DestroyImmediate without saving.
- Build 62:
  - Still robots stay still (`Sandbox`): a robot standing in the sandbox crept 0.07-0.17"/s and turned (1.5" in 12 s).
    Three causes: the omni rollers' resistance was applied in full at each of a wheel's 4 contact points (4x over-correction,
    the sideways speed flipped every step and the clamp turned it into drift: now shared like the grip); grip and brake only
    took away speed after each step, so a steady push (the 48-sided wheels settling, a slope) moved the robot a little
    every step. Now: undriven motors' gear trains hold their hinges with a joint drive (target speed 0, capped at
    `GearboxFriction` 5% of stall torque; hold mode: stall; `Train.hinges`, `Hold`), solved by PhysX with the contacts;
    and a still omni wheel's grip keeps an integral (`held`, `HoldGain` 0.3, only while the wheel isn't moving or slipping
    over 0.3 in/s: `StaticSpeed`; held through drives it made a 24" move 0.6" short). A still robot: 0.004" in 8.5 s
    (`cs/t_creep3.cs` + `t_creep3r.cs`). DriveTrain 24" -> 23.8-23.9", turn_for 90 -> ~75° (the 0.25 roller resistance's
    scrub, unchanged by this: `cs/t_dtacc.cs`, PlayerPrefs "t_dtacc" = "gain,friction").
  - Vision Sensor simulated (`Devices/Vision.cs`, `VisionSensor : V5Device`): it renders its view (one shared hidden
    camera, `VisionCamera`: VEX's 64.6° x 46° field of view, 316 x 212, the main camera's layers less interface/holes/grid)
    50 times a second while read (`Want`; `AsyncGPUReadback`, the first picture synchronously: `RenderNow`), sorts pixels
    by Pixy's color model (the V5 Vision Sensor is a Pixy: u = (r-g)/(r+g+b), v = (b-g)/(r+g+b), x 2^15; pixels under a tenth
    of full brightness have no color; signature bounds = mean + (min/max - mean) x range, from Pixy's colorlut.cpp), joins
    4-connected pixels of a signature into objects (20 px at least), color codes = their signatures' objects within 4 px
    (angle first -> second, id = signatures as octal digits), largest first. Picture up: the sensor's shorter side across
    the lens, the way that's up as built. Signatures kept on the sensor (part state "vsig:id,NAME,uMin,uMax,uMean,vMin,vMax,
    vMean,range,type|...", brightness "vbright:"); a program's Signature(...)/set_signature replace them while it runs.
    `VisionSensor.Make(pixels, box, id, name)`: a signature from a box (the pixels nearest the median, 10th-90th
    percentiles, at least 250 each side of the mean, range 2.5).
  - APIs: VEXcode Python `Vision(port, brightness, sigs/codes...)`, `take_snapshot(sig|code|id, count)` returns the objects
    (centerX/center_x, originX, width, height, angle, exists, id), `largest_object()` (C++: the field `largestObject`,
    `takeSnapshot` returns the count), `objects`, `object_count`, `Code(...)` (`VexVisionCode`); PROS `pros::Vision`
    (`get_by_sig/size/code`, `get_object_count`, `set_signature`, `signature_from_utility`, `create_color_code`,
    `set_zero_point` center, `set_exposure`; none found: signature 255), `CppApi.ProsVision`. Insert devices writes
    `vision_5__RED = Signature(...)` + `vision_5 = Vision(Ports.PORT5, 50, vision_5__RED)` (VEXcode C++ and PROS forms too:
    `DeviceConfig.VisionLines`). Headers/stub declare them (PROS Vision added to cpp_pros.txt and `t_hdr1`).
  - Devices panel Vision card (live picture with the objects boxed, objects, largest, signatures) and the Vision Utility
    (`Devices/VisionUtility.cs`: the picture at 2x, Freeze/Live, drag a box, Set signature 1-7, name, range -/+, Clear,
    brightness). Example "Vision: drive to a color" (`{vision}` / `{sig}` filled from the robot's sensor).
  - Tests: `cs/t_vis1.cs` (a sensor + red/blue blocks: signatures from boxes, found where they are), `t_vis2.cs` (Python,
    VEXcode C++ and PROS programs stepped without the sandbox).
  - Testing lessons: the Bash tool turns a written `\n` into a newline (python patches: use raw strings); Unity's domain
    reload took ~90 s per Play here (three Unity processes running): enter Play once and test in it.
- Build 63:
  - GPS Sensor simulated (`Devices/Gps.cs`, `GpsSensor`): VEX's coordinates = the game's field frame ((0, 0) the middle,
    +X toward the blue drivers, +Y away from the audience, heading clockwise from the far wall = strip #4's wall; outside a
    game a 12' square round the build's origin, +Y = the build's +Z). Its camera (`SensorFrame.Look`) must be within 30° of
    level; three rays (±15°) to the wall at its height, anything in the way blocks; seeing it: quality 100, noise 0.15";
    under 8" from the wall or blocked: quality 90 (its IMU carries on, drift 1-3% of the distance moved), then 80 -> 0 over
    4 s, 0 = frozen. A jump over 12" in one reading (the field placed round the robot) resets the drift. APIs: VEXcode
    `Gps(port, heading_offset[, dir])` / `Gps(port, ox, oy, units, heading_offset, dir)` (`VexGps`: origin = the sensor
    from the reference point, x right y forward; heading = sensor's - offset; set_location holds only while the strip is
    out of view), C++ `gps`, PROS `pros::Gps` (`ProsGps`, meters, offsets, get_status/get_position structs, the sensor's own
    heading). Insert devices measures the mount (`DeviceConfig.GpsMount`: offset from the middle of the L/R drive motors,
    turn from the front). Devices card: a field map, X/Y/heading/quality. Example "GPS: drive to points"; Blocks: GPS
    position X/Y, heading, rotation, quality, calibrate. Tests `cs/t_gps1.cs` (truth vs reading, game, blocked),
    `t_gps2.cs` (three languages).
  - AI Vision Sensor simulated (`Devices/AiVision.cs`, `AiVisionSensor`, `DeviceKind.AiVision` for parts whose id has
    "AI Vision"; NO MODEL in the parts library yet: VEX-CAD 1.4.2 has none, VEX's CAD needs downloading): 320 x 240, 74°
    across, shares `VisionCamera` (fov/aspect set per render now). Colors (`AiColor`, VEXcode Colordesc(id, r, g, b, hue
    range°, saturation range)): HSV match, 4-connected objects of 20+ px, color merge, codes (2-5 colors within 4 px).
    AI model: the game pieces in view (`GamePieces`: the simulation's `Pin`/`Cup`, else the field model's
    276-9250-80x/81x), seen by rays to their box, box projected, score 99 - 0.3 x distance; classes (this app's for
    Override): 0 Red Pin, 1 Blue Pin, 2 Yellow Pin, 3 Cup. AprilTags: none on the field. Widest first, 24 at most.
    Colors kept on the part ("aicolor:" token). APIs (`Robot Code/AiVisionApi.cs`): VEXcode AiVision/Colordesc/Codedesc,
    take_snapshot(desc | AiVision.ALL_AIOBJS | ALL_TAGS | ALL_COLORS | ALL_CODES), objects (id, centerX/Y, originX/Y,
    width, height, angle, score, exists, classname), C++ aivision / aivision::colordesc; PROS `pros::AIVision`
    (`ProsAiVision`: get_object_count/get_object/get_all_objects -> aivision_object_s_t with object.color/element/tag,
    set_color(AIVision::Color{...}), set_code, enable/disable_detection_types, AivisionModeType / AivisionDetectType,
    is_type, get_class_name). Card (`DevicesPanel.AiVision.cs`): live picture, boxes, click an object to keep its color.
    Insert devices: `AiVisionLines`. Test `cs/t_ai1.cs` (puts the device on a V5 Vision part on port 20 by reflection;
    starting a program refreshes the Brain, so it adds it back after Start).
  - Turn accuracy: the ~75° open-loop turn_for(90) was the test's track width (12.5" given, the 6-motor drive's is
    14.125"); with the real track (as Insert devices writes it) it's 85.9°, drive 24" -> 23.8". A rolling grip hold was
    tried and changed nothing (reverted).
  - C++: `Type{a, b}` brace construction in expressions (`Cpp.Postfix`: a name followed by `{`), e.g.
    `pros::AIVision::Color{1, 200, 30, 30, 10, 0.2}`.
  - `cpp/pros_sensors.cpp`, `cpp/vex_sensors.cpp`: GPS + AI Vision programs for the header checks (libclang isn't
    installed in this PC's Pythons any more: `cpp_hdr_check.py` needs `pip install libclang`, ask first).
- Builds 65-66 (2026-11-20):
  - AI Vision Sensor part from VEX's CAD (vexrobotics.com 276-8659 STEP, downloaded with the user's OK into
    `C:\Dev\PartSources\AI Vision CAD`; `tools/step_to_glb_colors.py` (OCP venv, keeps the STEP's face colors) and
    `tools/glb_to_part_fbx.py` (headless Blender) -> `Models/Electronics/Sensors/V5 AI Vision Sensor.fbx`, manifest entry,
    `VexPartImporter.ImportMatching("Sensors")` (runs on editor update ticks: bring Unity forward). `VexHoleFixes`: only its
    two 8-32 inserts stay; `WirePorts` takes its 0.394" x 0.504" socket. Release 1.9.65 published (GitHub Releases).
  - Odometry robot (`Editor/OdomRig`, `Sample Builds/Odometry Robot (tracking wheels + IMU).pbb`, tests in
    `Tools/AgentTesting/odom/README.md`): pods as teams build them (the user's photos): the Rotation sensor is the arm, a
    2.75" omni on a 2" shaft through it, a joint screw through its mounting hole into a 3x3 angle bracket under the
    cross-members, a VEX #32 band (3 wraps, ~1.4 lbf) from the sensor's end to a screw further along the bracket.
  - Free (unpowered) omni wheels in the sandbox (`Sandbox.Roll`, `FreeRollers`): kinematic rolling, no friction force:
    each step the wheel's spin is set from its frame's velocity at the point under the axle (mid-plane, a radius down),
    with a 1000x spin inertia so floor bumps can't change it mid-step; rolls within 1/32" of the floor too; kept awake; a
    contact with the robot itself is ignored; their side rollers resist at the wheel's own scale with no hold (the
    robot-scale hold shook the pod and nudged a still robot). Grip impulses, a hinge drive and contact-point levers were
    tried first: 3-18% off (see the comment). Tracking wheel vs truth: 99.7-99.9% forward, 99.4% backward.
  - Brake mode actively stops a motor (`Turn`: hold drive up to stall while turning, fading to `GearboxFriction` below
    `BrakeBand` 3% of free speed); coasting motors keep the gearbox hold only. A robot let go of mid-turn kept turning 2 s.
  - Held still (`Sandbox.HoldStill`, Build 67): no motor commanded and every body under 0.15 in/s and 0.3 deg/s of yaw
    (free tracking wheels' spin not counted) for 0.1 s: horizontal speeds and yaw are zeroed each step, and free
    rollers keep the turn they have (`Roll`: servo back to `should`, not re-based to `turned`, which let them count up
    ~1.5 deg/s). Tracking wheels at rest: steady to 0.001 deg over 14 s (`odom/py_restraw.py`). `HoldStillOff` for tests.
    `ShaftSensor.PowerOn` samples at once (the first read gave the last run's angle).
  - Build 69 (2026-11-21): free tracking wheels stay square in their bearing (`Sandbox.Roll`: each step the wheel's
    axle is turned back onto its pod's, as built when the hinge was made (`hingeAxle`), and a light pod (< 0.25 kg) and
    its wheel get 60/20 solver iterations; they leaned 1.2-1.6 deg, now 0.2-0.4; `StraightenOff` for tests; drive wheels
    on the chassis are left alone: straightening them tore a robot apart). `DeviceConfig.DriveFrame`: the turning
    center for tracking wheel/GPS offsets is the middle of the L/R drive wheels (was the motors': 1.5" off on the
    6-motor drive). This all-omni robot really turns about a point ~1" ahead of the build origin (`odom/pivot.sh`), so
    a turn in place shifts it; the example "Odometry: 4 points and back" (`Examples.FourPoints`) lines up 14" short of
    each goal on its heading, aims at the goal (move_to_point stops steering in its last 7.5", as LemLib), drives in,
    retries up to 3 times aiming against the last miss: 0.2-0.25" and 0.2 deg (home 0.65" after 78 s). Motors: volume
    0.07 x 1/sqrt(motors sounding) (`MotorDrive.Loudness`), strain 0.03. Lexer: a line starting inside brackets cleared
    `atLineStart` (closing the bracket at its end lost the newline). Tests: `Tools/AgentTesting/lib.sh` (every Unity
    call time-limited, waits check progress, STALLED/FAILED stop at once, `status.txt`), `odom/points.sh`,
    `odom/lean.sh`, `odom/pivot.sh`, `cs/t_podtilt.cs`, `t_hinge*.cs`, `t_ex_points.cs` (fills the example from the robot).
  - `V5Brain` sampling loop: only one (`Loop.Duplicate`, HideAndDontSave): 5 copies in the editor sampled every device 5x
    a step (Rotation velocity read 1/5, battery drained 5x). Unwired devices keep their port (token "port:", 3-wire =
    expander x 100 + letter): ports went by part order, which changed after reopening a build.
  - 3-Wire Expander: 3-wire devices past A-H go on the build's expanders (`V5Device.expander`, `CodePort`, `V5Brain.On`);
    Python/VEXcode `Triport(Ports.PORTn)` / `triport(PORTn)`, PROS `{{n, 'A'}}` / `{{n, 'A', 'B'}}`. New APIs: Python and
    VEXcode C++ `Accelerometer` (one per axis lead), PROS `adi::AnalogIn/Potentiometer/LineSensor/LightSensor/
    Ultrasonic/Gyro` (+ PROS 3 `ADI...` names). Insert devices writes every 3-wire sensor in all three languages (PROS
    encoders/range finders with both ports) and measures tracking wheels (`DeviceConfig.TrackingWheels`: a shaft sensor
    whose rotor carries an unpowered wheel; size snapped to VEX sizes, offset from the drive's middle, `reversed` from
    the sensor's axis) into the Odometry and PROS + LemLib examples; examples use the Inertial's own name (`LastImu`).
  - `follow` with a list of points ends once the end is behind the robot and slows more into tight curves (it looped
    round the end). `ShaftSensor.AxisWorld`. Tests: `cs/t_sens3w.cs`, `t_odom_*.cs`, `t_adiprog.cs`, `t_loops.cs`.
  - Testing lessons: editing a script while Play runs and then focusing Unity recompiles mid-play (static lists such as
    `MotorDrive.All` empty: the robot stops driving); a cross-member's own `forward` points down (measure headings
    with the build's forward); nuts thread toward the screw's head (`MotionTestRig.Nut(face, sameAsScrewOutward)`).
- Build 67 (2026-11-21, the user's 25-item list):
  - Game robot import (`Game/SkillsGame.Robot.cs`): a game needs a Brain (`IsBrain`); only parts `Connected` to it play
    (GroupManager neighbours, hole detectors, ConnectingPart, band posts, tube nodes, GearTrain rotors); the rest are
    switched off while the game is open (`leftBehind`, saved with the build by `SceneBuild.ToBuildData`). Game elements
    saved in the build touching the robot (`buildElements`): one Pin = the Preload where it is (`customPreload`); more,
    a Cup/Goal, or the wrong colors = `ElementProblem` (StartRun refuses). Setup: Preload mode (`SetupTools` Mode.Preload:
    click a robot face, R stands/lays, Q/E turn), size shows height, saved-start button named, Start/Exit in a pinned
    footer, "Clear of the Toggle" = `TouchesToggle` (robot part boxes vs the Toggle's own box), `HideGrid` hides layer 9
    and the grid's "Red Line"/"Blue Line" LineRenderers (layer 2 under "Perspective Plane").
  - Loaders (`GameField` "V2: the Loaders' columns"): each 276-9250-031 column's collider sits under a kinematic
    "Loader Column" body; `SetLoaderRaised` lifts it `LoaderLift` 3" (4" let pins topple out) with the model's column;
    `LowerLoaders` at StartRun. `SkillsGame.LoaderHasRoom`: the next piece's middle must be inside the column (pins 6.6"
    tall, ~5" a nested step; cups 6.4"/4"): about 3 pins. Match: 10 alliance Pins + 10 Cups + 1 yellow/yellow, none
    during autonomous (`InAutonomous`). HUD "Raise the Loader". Tests `cs/t_mlrun.cs` (Temp/ml.txt: start / drop K /
    raise / column / where), `odom/game_setup.sh` (compile, Play, demo robot, Skills game).
  - Toggles: a "Toggle Carriage" body (no shape, rotation frozen) slides straight up `Toggle.Lift` 1" and the bar turns
    freely on it about the cross-section's middle (`pivotLocal`; one joint doing both turned its slide with the bar: a
    flipped bar rested 0.25" up, never seated). Detent (Build 79) = the bar's weight lifted over its mount: torque
    m·g·R·cos(30° + turn) (R = `cornerRadius`, ~0.1 N·m at rest), a landing loss when it rolls onto a face; it was a
    1500 kg·in²/s²/rad spring (~1 N·m) that robots couldn't turn. 2.5 N at a corner holds, 3 N for 0.2 s rolls one face.
    At rest one face is vertical (alliance color, facing out), yellow up-and-in. `Seated` (< 0.1" up) or SetColor is
    yellow. Tests: `Tools/AgentTesting/tflip.sh` (`cs/t_tflip.cs`, `Toggle.TestPush`), `cs/t_tpush.cs` (a heavy box).
    Replays: `GameField.Library` adds the built-in Cube and the face materials (toggles were gray).
  - `Builds/OpenWith`: a .pbb/.pbr on the command line (not an option's value) opens after 1.5 s, no intro. The launcher
    (`Tools/Launcher/Program.cs`) registers .pbb/.pbr for the user (HKCU\Software\Classes, Velopack stub exe one
    folder up) on install/update hooks and every start, removes them on uninstall: re-publish it for the release.
    Home menu "Watch a replay" (`Replays.OpenFile(chosen)`: the menu closes only when a file is picked).
  - Dialogs over the home menu (`Dialog.OverHomeMenu`: own canvas above the Launch Canvas): Report a bug showed under
    it. `Interface/PatchNotes` (home menu, Help > Patch notes) shows `Resources/Version/PatchNotes.txt`, gathered from
    Release/Release *.md by Next Build Number (or Tools > Protobot > Gather Patch Notes). Credits get a V2 section
    (`LaunchRestyle`; recent builds hide while it shows).
  - Multiplayer: signing in / making an account sets the name to the username (`Accounts`), the bottom-left field and
    the host name follow (`OnlineScreen.ShowName`); `BackgroundDrift` moves in screen pixels (the home menu's and the
    Multiplayer screen's canvases scale differently: the picture jumped ~16 px between them). Player reports: reason
    "Unneeded or oversized custom parts" (`PlayerReports.CustomPartsReason`), the report lists the robot's custom parts
    (size, triangles, weight, uses) and carries their JSON (`OnlineMatch.CustomPartsOf`, kept per player for the
    session in `robotsSeen`).
  - Pneumatics: the cylinder's rod (and thread) take the cylinder's layer (`PneumaticCylinder.Update`; it stayed drawn
    where the cylinder was while placing) and are in the moved preview (`MeshCombiner`). `PneumaticTube.IsPort`: not
    the Cylinder Mount / Rod Pivot / Piston Nut; plain holes up to 0.166", threaded up to 0.19" (`cs/t_pnholes.cs`).
  - Wiring: `WirePorts.Of` socket window 0.27-0.48" x 0.38-0.52" (square: size2 0 = a), else a blind round 0.40-0.47"
    mouth (the Vision Sensor): GPS, Inertial, Vision, 3-Wire Expander and 5.5W motor have ports now; the Radio has
    none modelled (a spot). `cs/t_wiresockets.cs`, `t_wsock2.cs`, `t_wire5.cs` (cables into each, screenshot).
  - Vision cost: cards call `Show()` (shown pictures share `VisionCamera.ShownPerSecond` 24/s, at most 10/s each), a
    program's reads `Want()` (50/s); `VisionCamera.TakeRender` caps 3 renders a frame.
  - Motor sound (`Sounds.MotorLoop` remade: 720 Hz gear mesh + harmonics, raspy mesh noise, 180/360 Hz stages, rotor
    flutter; pitch = speed share; `Sounds.MotorStrain` 2.9 kHz driver whine with the load = command past speed);
    `MotorDrive.Silence()` for pause/stop.
  - Testing: Play runs with Unity covered after `cs/t_playunfocused.cs`; step frames with `cs/t_step.cs`
    (Temp/steps.txt); home menu scripts `cs/t_menu.cs` (Temp/menu.txt: home / click NAME / list / shot NAME),
    `t_clickall.cs` (by label), `t_bgprobe.cs`.
- Path planner (Build 79, `Robot Code/PathPlanner.cs`; code window header "Paths", Project > Edit path NAME): path.jerryio
  style on `Resources/Games/Override Map.png` (152" square top view of the match layout, rendered by `cs/t_fieldmap.cs`;
  field frame: +X blue/right, +Y away from the audience/up). Click adds, drag moves, right-click removes, Shift+click
  inserts, wheel = speed %, Ctrl = no 1/2" snap; Catmull-Rom sampled every 2", speed eased to 0 over the last 8". Writes
  (by the program's language): Python motion `set_pose` + `follow([(x, y, speed 0-127)...])` (Path() now reads a 3rd
  value) or move_to_point per point; LemLib C++ `setPose` + `follow(NAME_txt, lookahead, timeout)` with
  `ASSET(NAME_txt);` after the last #include and the file static/NAME.txt ("x, y, speed" lines, endData, then
  "#PROTOBOT-PATH {json}" = the waypoints, so it opens again); EZ-Template `odom_xyt_set` + `pid_odom_set({...})`.
  `CodePanel.InsertCode(snippet, filePath, fileText, globalLine)`: at the cursor (indented), or with the window closed
  at the end (Python) / top of autonomous() (C++). "Use the robot's start" takes the open game's start. `PathTrail`:
  the game records the robot's real path (Brain part's `SimPoint` of the footprint middle) and the odometry's pose
  (`PathTrail.Odom2`, set by MotionModule/EzTemplate) during runs; the planner draws them (green / orange dashed).
  Test `cs/t_path.cs` (load / plan FORMAT [cpp] / run / trail / shot): demo robot, Programming Skills, a 52" curve:
  Python within 2.6", end 2.5" off; LemLib C++ follow within 3.6".
- Build 59 also: VS Code sync watches the file it opened (`CodeStore.watchedPath`; a program turning Python <-> C++
  kept syncing through main.py instead of switching to a stale main.cpp) and a hidden `Watcher` polls with the code
  window closed (`cs/t_sync1-3.cs`). Python stub (`ApiStub`) checked name by name against the live API by
  `cs/t_pystub.cs` (both ways: 569 names, 0 missing, 0 undeclared): ~110 names added (enum classes, sleep, battery,
  motor extras, sensors' installed/changed, Gyro, Motor55...), MotorGroup no longer inherits Motor's motor-only methods;
  runtime MotorGroup gained temperature/efficiency/direction/installed. Controller: `V5Controller.Device` = a gamepad,
  else a plain USB joystick (generic HID): default gamepad bindings fall back to its stick / z,rz / hat
  (`JoystickFallback`), its buttons and axes bind by pressing them ("<Joystick>/button2", "<Joystick>/rz/-": axes
  against where they rested when binding began); the controller screen shows a connected light with the device's name
  (`cs/t_pad1.cs` runs inside the game's input update with virtual devices: an editor script reads the editor's copy).
- Build 60 (tested with the user's own old team code, Spin Up / Over Under: 11 VEXcode V5 C++ projects and 7 PROS +
  LemLib projects from their Google Drive; how: `Tools/AgentTesting/projects/README.md`):
  - Projects (`Robot Code/CodeProject`): several files kept as one program text, each after a marker line
    ("//// file: src/main.cpp", Python "#### file: "); the code files run (`CodeOnly`: other files' lines blank, so line
    numbers stay the editor's), the rest are files the program reads (`Files`, `Find` by path or name; LemLib path
    files). Errors and warnings name the file ("line 216 (src/main.cpp line 215)", `RobotProgram.InFile`).
    `FromFolder`: a PROS (project.pros) / VEXcode (.v5code) folder: own headers (not pros/okapi/lemlib/display...,
    vex.h/main.h/api.h), src files (robot-config first, main last), static/ usd/ sd/ paths/ .txt/.csv/.json; skips
    bin/build/firmware/vex, nested projects and download copies ("main (1).cpp"). Code window header > Project: Open a
    project folder (SFB folder dialog), Add path files (static/<name>), Go to <file>; subtitle "C++ · 3 files · N
    lines". VS Code: a project's files are written into the robot code folder in their places and a save in any comes
    back (`CodeStore.projectFiles`, `PollProject`).
  - C++: `extern` declarations without a value are skipped (robot-config.h); PROS motors' `motors = power;` is
    `move(power)` (kind "motor" for pros::Motor/MotorGroup variables); PROS 3 constructors `Motor(port, gearset,
    reverse)` / `Motor(port, reverse)` (the 3rd argument was read as encoder units: reversed motors weren't);
    LCD_BTN_LEFT/CENTER/RIGHT. VEXcode: `setVelocity`/`setDriveVelocity`/`setTurnVelocity` on a motor/drive already
    spinning change its speed at once (VEX's forum answers; a team's PI loop drove at 0 before); `vision` (Vision
    Sensor API: signatures, take_snapshot/takeSnapshot, objects, largest_object, object_count; simulated since Build 62, was warned
    once), `using signature = vision::signature;`.
  - LemLib 0.4 (`Drivetrain_t`, `ChassisController_t` 7 numbers, `OdomSensors_t`; turnTo(x, y, timeout, reversed,
    maxSpeed) / moveTo(x, y, timeout, maxSpeed) wait; follow("file.txt", timeout, lookahead, reverse, maxSpeed) reads
    the project's file (was the SD card)) and 0.5's pre-release (ControllerSettings with 7 numbers; turnTo(..., forwards,
    maxSpeed, async), moveTo(x, y, theta, timeout, forwards, chasePower, lead, maxSpeed, async) = boomerang, moveToOld,
    `ASSET(name_txt)` = static/name.txt, follow(asset, lookahead, timeout, forwards, async)): `MotionChassis.legacy`.
    Path files (path.jerryio "x, y, speed" up to endData, `CodeProject.ParsePath`): pure pursuit at each point's speed
    (at least 12), done when the nearest point is the last. A missing file warns once and the follow is skipped.
  - Brain screen: a clear of a screen that's already one color costs nothing (`Layer.uniform`): a `while(true)` clearing
    and printing with no wait ran the simulation at half speed.
  - Code editor: the input field turned wrapping back on (TMP does for multi-line), so below a long line the caret and
    clicks were lines off from the (unwrapped) colored text; `ScrollToLine` now scrolls the view to the line. Popup
    menus are as wide as their longest label (up to 420).
  - Headers/stub: Vision, PROS 3 overloads, MotorGroup operator=, LemLib 0.4/0.5-rc names and `asset`/ASSET, pros/*.h
    and lemlib/*/*.hpp stand-ins; t_pystub 547 names 0 missing, t_hdr1 0 missing, clang clean on the team's code except
    its own mistakes (pros::delay(0.5) = 0 ms, setPose(x, y) without a heading, a missing brace).
- Tests: `Tools/AgentTesting/cs/t_code_*.cs` (run1 drive by time, dt DriveTrain 24" -> 24.2", match autonomous+driver,
  err error display, edit editor logic, save round trip).

## Privacy, safety and compliance (Build 70, 2026-11-22)
- `PRIVACY.md`, `TERMS.md`, `CREDITS.md` at the repo root are the published texts; `Resources/Legal/*.txt` are the
  copies the app shows (`V2 Interface/LegalDocs`: Help menu, Account page, the age question), refreshed by Next Build
  Number / Gather Patch Notes. Changing them in a way players must agree to again: raise `AgeCheck.TermsVersion`.
- `Online/AgeCheck`: the neutral age question (month + year) and the terms, before any online use (`OnlineWindow.Open`,
  `MatchSessions.Host/Join` refuse until `Ready`, skills runs aren't posted until then). Keeps the birth "YYYY-MM"
  (PlayerPrefs `V2.Birth`, `V2.TermsAgreed`; never the day); `Age(birth)` is worked out each time (the birthday month counts
  as not yet), so voice switches on at 13 by itself. Accounts: the birthday is required at Create (`AgeCheck.Picker` on the
  Account page) and kept on the account by Cloud Code `Birth.js` (protected "birth", set once, can't change; `Accounts.Birth`
  loaded on sign-in and at start; old accounts get an "Add your birthday" row). `Under13` = the computer's or the account's
  answer, whichever is younger (unanswered = under 13). Under 13 (COPPA): no voice (`Voice.CanHear`, Vivox never joined),
  a made-up name (`OnlineServices.KidName`/`NewKidName`, the name field locked, "New"; the username is private), robot
  names "Robot" (`OnlineServices.Shared`), no shared replays; accounts are allowed. Usernames can't contain @ (emails).
  Tests: `-age-test adult|kid`; `cs/t_birth1.cs` + `t_birth2.cs` (throwaway profile), `t_priv_ui.cs` (screens).
- Can't-hear icon: player property `MatchSessions.VoiceKey` ("0" = can't hear: under 13 or voice off), `CanHear(player)`,
  `OnlineWindow.CantHearIcon` (`CantHearGraphic`, a crossed-out speaker) before the name in the lobby, the Players window
  and the voice panel (alliance partners who can't hear).
- `Online/NameFilter`: `Allowed` (refuse when typed: names, usernames, match names) / `Shown` (others' names through
  `MatchSessions.Get`, the server list, leaderboard, Vivox names). ROT13 lists; roots anywhere, short words whole only;
  entries with doubled letters match exactly ("Niger", "Bobs" pass). Test `cs/t_namefilter.cs` (43 names).
- Reports never carry the webhook: `BugReport.Send(kind, content, zip, name)` saves the zip as a Cloud Save player file
  and calls Cloud Code `SendReport.js`, which reads the webhook from Cloud Save private custom data "secrets" /
  "discordWebhook", rate-limits (3 per 10 min, 12 a day: protected "reportTimes"), posts with allowed_mentions none and
  deletes the file. Set the webhook: Tools > Protobot > Skills Leaderboard Moderation > Report webhook > Save on server
  (`LeaderboardModeration.SetWebhook`). `BugReport.Scrub` takes the user folder, user name and computer name out of logs.
- Delete my online data (Account page): Cloud Code `DeleteMyData.js` deletes the player's Cloud Save items and files,
  adds them to the public custom list "leaderboard"/"hidden" (the app hides their rows) and the private
  "moderation"/"deletions" queue (Leaderboards has no script delete: the moderation window's Finish deletions removes
  the scores by admin API), then the app calls `DeleteAccountAsync` and starts a new guest. Unity doesn't cascade a
  player deletion to other services. Tests `cs/t_privacy1-4.cs` (a throwaway profile: the editor's Play player is the
  user's own account "cranez": never delete or sign it out).
- Cloud Code deploys: the Deployment window failed to publish new scripts ("status 0"); `cs/t_cc_publish.cs` creates/updates
  and publishes through the admin API and shows the server's answer (PlayerPrefs "t_cc_names"). Admin Cloud Save custom
  paths: `/cloud-save/v1/data/projects/{p}/environments/{e}/custom/{id}/items` and `.../private/items`.
- Easy Performant Outline (a paid Asset Store package) is gone: the hole faces carry `Outlining/FaceOutline` (color,
  targets; `Outliner` switches it). Unity hardware statistics off (`submitAnalytics` 0).
- Firebase client code from the original (`Firebase Client`, `FirestoreBuildHandler`) is unused (placeholder key).

- Badges and the profile card (build 72, v2.0 Beta 1):
  - `Online/Badges`: a player's badges (only "beta" = Beta tester so far) are the protected Cloud Save item "badges"
    written by Cloud Code `Badges.js` (param `award`; only an account claims it: `Claim` sends the award only when `!Accounts.IsGuest`, a guest sees "Make an account to claim" on the award card and the profile card, and `CreateAccount`/sign-in claim it; "beta" earnable while its `BETA_OPEN` is true: set false and
    republish when the beta ends; badges given stay). The app counts focused time while `BuildInfo.Beta > 0`
    (PlayerPrefs `V2.Badges.BetaSeconds`); at `BetaSeconds` 600 it's earned on this computer (`V2.Badges.BetaEarned`,
    award card `ShowAward` with `Sounds.Fanfare`, canvas order 70) and `Claim()` gives it to whichever player is signed in
    (after `AgeCheck.Ready`; also 4 s after start, after every sign-in/sign-out/new guest: `OnlineServices.StartNow`,
    `Accounts`). Shown: player property `MatchSessions.BadgesKey` (lobby rows, the in-match Players window), session
    property `HostBadgesKey` (server list's host column, 260 px), `Badges.Beside(nameText, text)` (chips after a flexible
    name: the name gives its spare width to a spacer). `CachedKey` keeps the last known badges. `DeleteMyData` removes them
    with the other protected items. Publish Cloud Code with `cs/t_cc_publish.cs` (PlayerPrefs "t_cc_names", e.g. via
    `cs/t_cc_names_badges.cs`). Tests: `cs/t_badge1.cs` (Temp/badge.txt earn/read), `t_host.cs` + `t_showlobby.cs`,
    `t_leave.cs`.
  - `Online/ProfileCard`: bottom left of the home menu (own canvas one above the Launch Canvas, shown while its Splash
    Screen is): round initial, name, "Guest · Sign in or make an account" / "Signed in · username" (`V2.Profile.Username`
    kept for before sign-in), badges; click = `OnlineWindow.OpenProfile()` (the Multiplayer screen's Account page, now
    named Profile, with an avatar/name/badges header). Test `cs/t_profileclick.cs`.

- Discord server (2026-11-22): the official Protobot server is built and edited by `Tools/Discord` (README there):
  `server_content.py` (roles, channels, permissions, all text), `setup_server.py` (steps), through the bot Proto Bot
  (token + state in `C:/Dev/ProtobotRebuiltV2/Discord`, outside the repo). The bot normally holds only post/edit
  permissions; re-authorize with Administrator for structural steps. Reports from the app: `SendReport.js` routes by
  kind to webhook_bug / webhook_report / webhook_appeal (Cloud Save private "secrets"); `BugReport.Post(..., kind, ...)`.

- Lobby robots (v2.0 Beta 1): the lobby's "Choose robot…" opens a build (`OnlineScreen.ChooseRobot` -> BuildsManager.OpenBuild);
  `WatchRobot` (0.5 s, on build path/part count change) sets the player's RobotKey to `MatchSessions.RobotName()` (the
  open build's name, "" unless `SkillsGame.RobotProblem()` is null: parts and a Brain) and takes back Ready when it can't
  play. Ready refuses without a robot; Start (button and `OnlineMatch.HostStart`) waits for every player's robot and Ready.
  `Begin` checks the robot before closing the screen (a failure sends a problem packet: everyone back to the lobby, not
  ready). Back to menu leaves the lobby. `MatchSessions.Set` saves one at a time and re-applies changes made meanwhile
  (two saves at once undid one). A dropped connection is removed after 4 s unless the same player has a new connection
  (`RemoveQuietly`: a quick rejoin was removed). "allocation" errors are explained and the stale lobby left.
  Tests: `cs/t_mp1.cs` (host/load/state/ready/back), `t_mpstart.cs`, two copies with the built app `-profile p2 -age-test
  adult [-open BUILD] -join CODE -team blue`.
- Build 73 (bug fixes, the first from the bug inbox: issues #2, #3): V5 Smart Cables taken out of the parts list and QuickPlace's
  E (the owner: cosmetic, and placing them lagged; builds that have some keep them and their ports; 3-wire cables stay;
  there's no other way to choose a port yet: devices take the next free one and keep it). `PartsManager.
  DestroyLoadedObjects` stops the sandbox first (a build opened while simulating left it stepping destroyed motors:
  NullReferenceException in `Sandbox.Turn` every step). Test `cs/t_simopen.cs` (count errors in Editor.log).
- Build 74: port picker: the Devices window's port badge is a button (not on cabled devices or a valve-less cylinder)
  -> `Popup` of `V5Brain.PortChoices(d)` (smart 1-21, 3-wire A-H on the brain and each expander, who's on each) ->
  `V5Brain.SetPort(d, code)`: sets the part's "port:" token, a device on it swaps (same size) or re-fits; refused for
  cables. `V5Brain` skips switched-off motors (a build opened this frame: the old ones took the ports and the new ones'
  kept ports were overwritten). Test `cs/t_ports.cs` (set/reload/show), `t_portpick.cs`.
- Build 75: players online + usage. `Online/Presence` (heartbeat every 60 s once `AgeCheck.Ready`; focused, input in
  the last 5 min or a run/replay going) sends seconds per area (`Presence.Area`: Home menu, Building, Simulating, Game,
  Multiplayer, Code, Sketching, Replay) to Cloud Code `Presence.js` (private custom data "usage"/"presence" keyed by player
  id, the count in "presence-stats"/"count", recounted at most every 45 s, online = seen in 150 s); the answer
  `Presence.Online` shows above the home menu's profile card ("N players online", `ProfileCard.ShowOnline`,
  `ProfileCard.HomeShown`). `AgeCheck.TermsVersion` 2 (the Privacy Policy covers usage time: everyone agrees again).
  `DeleteMyData.js` removes usage/presence. Developer board `Editor/PlayersBoard` (Tools > Protobot > Players): Player
  Management admin API (`/player-identity/v1/projects/{p}/users`, paged by "next"; accounts = usernamePasswordLoginMetadata)
  + the usage/presence lists: players, accounts, guests, online, active today/week, time per area, per player name,
  account, total, today, top areas, last/first seen. Tests `cs/t_presence.cs`, `t_board.cs`, `t_board2.cs`.
  Build 79: the Discord server's "Players online" voice channel (top of the list, `setup_server.py online`) is renamed by
  `Presence.js` (count changed, at most once in 5 min; `leaving` from `Presence.OnApplicationQuit`; hourly UGS schedule +
  trigger "discord-online" running it with no player: presence-stats "scheduled" = the last hourly run). Bot token and
  channel id in Cloud Save private "secrets" (`cs/t_discord_online.cs`). Scheduler's shortest repeat is once an hour.
  Discord #skills-leaderboard (Build 79): Cloud Code `DiscordLeaderboard.js` edits one message with the top 10 of both
  skills boards (name filter ported to JS: `Tools/AgentTesting/lb_filter.py` copies NameFilter.cs's lists; 43/43 agree),
  run by Triggers on every score posted (com.unity.services.leaderboards.score-submitted.v1) and on the hourly schedule
  (`cs/t_discord_lb.cs` sets it up; `cs/t_presence_sched.cs` with t_ps "once" fires the hourly event in 2 minutes).
- Build 76 (bug fixes #4, #5 by the watcher's fix runs): the app runs in the invariant culture on every thread (`Core/InvariantNumbers`; a comma-decimal Windows language read the original's camera speed "0.0033" as 33: pan/zoom ~10,000x too fast, shaft ids like 2.5 as 25; `Setting.RealValue` also reads an old "0,0033"; test `cs/t_culture.cs`). `release_build.sh` cds to its own folder (the watcher's release run started it from the project folder: lib.sh didn't load and it waited for nothing); `watch.py` keeps a failed release in Bug Reports/pending_release.json and retries it every 30 min (3 tries).
- Build 77 (a tester's asks): one Settings window (`V2 Interface/SettingsWindow`; the top bar's gear (the original's
  "settings-gears" sprite), Edit > Settings…): sections Preferences / Graphics / Keyboard shortcuts / Controller as a
  segmented bar in its title; each is the old window built into it (`PreferencesWindow/GraphicsWindow/KeybindsWindow/
  ControllerScreen.Fill(dialog)`, `Dialog.ResetContent` between sections); their `Open()`s open Settings at that section;
  the last section is reopened (PlayerPrefs `V2.Settings.Section`). Sketch on a part: "Show only this part"
  (`SheetEditor.Place` `SetOnlyThisPart`: other parts' renderers off and `FeaturePicker.Hidden` skips them; restored in
  `RestoreScene`; PlayerPrefs `V2.Sketch.OnlyThisPart`). Tests `settings.sh` (`cs/t_settings.cs`), `sketchonly.sh`
  (`cs/t_sketchonly.cs`). The tester's "became unresponsive" was the Save dialog hidden behind the full-screen window
  (its session log ends on Save; fixed in 76).
- Build 78 (2026-11-24): copy/paste groups, plate bending, drilling shafts, Mirror centre snap + shafts (see their notes
  above). Tutorial videos published: GitHub pre-release "tutorials" (never "latest": the updater skips pre-releases),
  Discord #tutorials (one post per video, `video_N` in server_state.json), the #announcements post + a reaction rating
  (Proto Bot can't create polls); all by `Tools/Video/publish_tutorials.py github|discord|announce` (reruns edit).
- Bug inbox (2026-11-22, `Tools/Bugs`, README there): `bugs.py` fetches #app-bug-reports and #bugs forum posts through
  Proto Bot into `C:/Dev/ProtobotRebuiltV2/Bug Reports/Inbox` (private, never committed), files them as GitHub issues
  (labels bug/idea, "priority: P0 blocking" .. "P3 can wait", from app/from Discord; the body is a written summary, never
  the player's words or files), `same`/`skip`/`list`/`fixed ISSUE --build N` (closes it, answers the forum thread). The
  watcher `Tools/Bugs/watch.py` (pythonw, started at Windows logon by "Protobot bug watcher.lnk" in the user's Startup
  folder; log Bug Reports/watch.log, runs in Bug Reports/runs/) polls Discord every minute and runs `claude -p
  fix_prompt.md --permission-mode bypassPermissions` when a report arrives: file, fix P0-P2, release a bug-fix build
  (one-line #releases post), close the issues. Needs the `claude` CLI signed in. The desktop scheduled task
  "protobot-bug-fixes" (daily 16:00) is disabled (the watcher replaced it; re-enable it in Scheduled if the watcher stops).
  Proto Bot needs the Message Content intent to read reports.
- Discord link: `LegalDocs.DiscordUrl`, Help > Join the Protobot Discord, home menu "Join the Discord" (GameUi).
- Trailer (v2.0 Beta 1): `Builds/FrameRecorder` (Record(folder, seconds) at a fixed 30 fps via Time.captureFramerate, Orbit,
  HideInterface) + `cs/t_gameview.cs` (Game view 1920x1080), `cs/t_shot.cs`, `t_gamectl.cs`, `t_motion.cs`,
  `t_codeshot.cs`, `t_outlines.cs`, `t_nofps2.cs`; footage in C:/Dev/ProtobotRebuiltV2/Video/shots; `Tools/Video/make_music.py`
  (original synthesized track), `make_trailer.py` (grade, captions, title cards, crossfades, music, narration slots from
  `narration.md` when Video/voice/vo01..09 exist; 1080p + a <10 MB 720p copy).

- Build 85 (2026-11-26): `Online/Notices` (top right cards, own canvas order 66, one at a time, held during a game run or
  an online match; ids seen in PlayerPrefs `V2.Notices.Seen`): "Update available" (`Updater.Live(build)`: Presence's
  heartbeat returns `latest` = GitHub's newest build, checked by Cloud Code at most once a minute; installed copies check
  Velopack and offer Update now / What's new / Later; others Download; also every 30 min without a heartbeat), and the
  developer's messages from Discord #player-messages (`!ask` with an answer box -> Cloud Code `Feedback.js` posts the
  answer there as a reply; `!notify`; `!test ...` only for "devPlayers"; see Tools/Discord/README.md). `DiscordPresence`
  (Discord Rich Presence through the local IPC pipe, app "Protobot Rebuilt V2" id 1575668358261506061; Settings >
  Preferences > Discord). Test options: `-update-live` (the live card at start). Tests: `cs/t_pid.cs`, `t_notice.cs`,
  `t_answer.cs`, `t_cap.cs`. Updater tested 2026-11-26: installed 1.9.40 -> 84 from GitHub, 84 -> 85 (1.2 MB delta) and
  the live card with a pretend 85.1 from a local folder.

- Build 87 (2026-11-26, a tester's list): `Motion/GearKit` (advanced gear kit, MCMS + VXADVANCEDGEARS: `GearKit.Kind`):
  bevel and worm links in `GearTrain.SystemOf` (bevel ratio by teeth, VEX 12/24/36, the original's 16T/32T are VEX's 12T/36T
  by size; worm: the thread's measured lead `Shape.lead` (VEX lead screw 0.2"/turn, worm 0.126"), a wheel driving its worm
  = `DriveSystem.backdriven`, refused), `Slider`s (rack on a spur gear's pitch line, lead screw nut on a lead screw, cam
  follower riding `CamProfile.Reach`), `DriveSystem.blocked` (ratchet + `Winch Pawl` as a strut). Kit parts turn with their
  shaft; nuts/followers/racks aren't bearings (`GearKit.Rides`). `MotorRunner.Begin/Apply/End` (shared by motors and
  `CrankHandle`: drag the ring round a selected hand crank); Apply sets each part's pose from before the step, parents first
  (a UJ's far yoke was turned twice). Sandbox: racks/nuts on a slide joint driven in `Turn` (`Train.sliders`), followers free
  on a slide joint, `Train.blocked`. `HingeHandle` (drag ring on a selected hinge; only the 5 hole hinge is listed).
  `PartColors.Kit` (kit green 0.09,0.25,0.16 / gray 0.17, metallic 0; MCMS too, via `Dynamics.Attach`). `NutPocket` (hex
  retainers' pocket, from `VexHoleFixes.Retainer`; `AxlePlaceDisplacement.Seat` drops a nut in, corners matched); nuts on a
  hole face sit on it; tubes (spacers longer than wide) snap (`AxleOf` `tube`). `FollowerPlaceDisplacement` (follower through
  the Cam Follower Mounting Bracket's window, kept by CleanVexHoles). `SlideTruck` also seats `LMTK-Inner/Outer Slide Trunk`.
  `RoboSourceSpacers` ("RSSP-<key>", made at start-up: washers W64/W32/W16, 1/4" OD B8..B1, fender F; hidden template per
  kind for placing). `VexHoleFixes.AddMissing` (`MissesHoles`: parts the audit `cs/t_audit.cs` found openings without holes).
  Ctrl+wheel while placing steps the catalog family (`PartsBrowser.FamilyOf`: the group, or the group above when the family
  fills it in sub-groups: flex wheels by size and hardness). One "Rubber band" in the list; `BandUi.BandSizes`, Stretch
  stepper sets `ElasticBand.rest` (bands use it when > 0). Home menu: `Backgrounds.BlurredView` of the build behind it
  (`LaunchRestyle.ChooseBackground`); badge chips sized by layout. Updater's Offer window had no column (texts overlapped).
  Tests: `cs/t_kit1.cs` + `t_kit2.cs` (rigs + ratios), `t_kitcam.cs`, `t_uj.cs`, `t_ratchet.cs`, `t_rackmotor.cs` (sim),
  `t_ret1.cs`, `t_kitslides.cs`, `t_rssp.cs`, `t_audit.cs`, `t_kitmeasure.cs`, `t_lead.cs`; `look.sh X Y Z PITCH YAW DIST NAME`
  (camera + picture). LaunchRestyle removes itself when the Launch Canvas isn't up at its start (scripted Play sessions).

- Events and tournaments (build 88, `Docs/Events concept.md` section 6): Cloud Code `Events` (Events.js: roster, start
  time, build timer, single-elimination bracket, match calls with no-shows/time-outs, results, champions; Cloud Save
  custom "events"), `Online/Events.cs` (`Events` client, `EventsRunner`: polling, "your match is up" cards via
  `Notices.Show`/`Withdraw`, the match flow through `MatchSessions`/`OnlineMatch.HostStart`, build timer bar),
  `Online/EventPages.cs` (OnlineScreen is partial: pages Events / EventHost / Event; `OnlineWindow.OpenEvent(code)`).
  Hooks: `OnlineMatch.Begin` -> `Events.MatchBegan`, `SkillsGame.Post` -> `Events.MatchFinished`. Test: `ev.sh`,
  `cs/t_ev.cs`, second copy `-event CODE -eventauto -autoready`; `cs/t_ev_cleanup.cs` wipes the store.

- Build 88 also: Loaders (`GameField`): the whole tube assembly but the black bracket (276-9250-032) slides `LoaderLift`
  8.6" (Appendix A's Loader drawing: top 14.37" -> 22.97"; `MovesWithTube`), its colliders use a slick material;
  `DressLoaders` draws the tube in "Field Clear" with Alliance-colored collars cut from the light model's readable tube
  (below 4.5" / above 12.45"). Keybind "RaiseLoader" (L) in the HUD's Update; refused in autonomous (SG11); online
  `Msg.Loader` (host relays). Cups (`ElementShapes.CupHalf`): 16 x 4 wedges per half; outer faces surround the drawn
  surface, inner faces never inside the hollow (pins nest at the model's height: `cs/t_cupfit.cs`, `t_pinsim.cs`).
  Sandbox: loose game elements in the build (`SkillsGame.IsGameElement`) collide with parts they start near
  (`elementColliders`; only one buried > 0.25" is ignored) and are FlexGrip elements (`cs/t_cupsim.cs`).
  Tests: `cs/t_loadershot.cs` (raise/look/shot), `t_mlrun.cs`.

- String (build 88, phase 1 of `Docs/String concept.md`, section 6 lists the classes): `Motion/StringLine.cs` (kinds,
  path round posts in 3D, part "STRG-<kind>", token "string:"), `Motion/StringTool.cs` (tool, `StringUi`, editor).
  Tests `cs/t_str1.cs`, `t_str2.cs`. Phase 2 (section 7): `Motion/Sandbox.Strings.cs` (Sandbox is partial): string
  can't stretch (a chain-stop-style moving wall per point that moves relative to its frame, slack shared by the path's
  gradient), pull = joint force / gradient, breaks past its rating (`StringLine.broken`: loose ends), pull label by the
  string. `OnHingeAxis` skips joints free every way (stop joints aren't hinges). Strings aren't sandbox bodies. Rig:
  `MotionTestRig.StringRig` + `FinishStringRig(stop|tackle|both, slack)`, test `cs/t_str3.cs` (rig, step N, finish,
  sim, drive P, weak LBF, read; screws need ~120 stepped frames to connect before `finish`/`sim`), `t_strshot.cs`.
  Phases 3-5 (section 8 of the doc): motors of trains without wheels (`Train.byJoint`: no wheel parts, no sliders, no
  treads) drive through their hinges' PhysX velocity drives (`DriveHinges`: target a/b, damper b, cap stall; sign
  `JointDriveSign` +1), so a stalled winch/arm gets its full stall torque (Turn's step gave a I/(I+b dt), 4% on a light
  arm); their motor shafts carry the V5 rotor's reflected inertia (`AddArmature`, `RotorInertia` 1e-6 kg m², x
  (3600 rpm / free speed)², added on all axes; without it PGS couldn't hold a light drum against a tight string and
  shook the rig). `JointMotorsOff` (tests, `cs/t_jmoff.cs`) = the old model. Drivetrains are unchanged. String and
  chain stop limits have `contactDistance` `StringContact` 0.25 (no projection on strings): full stall stretched them.
  Winches: `SimString.spool` (an end wound on a drum): its joint is on the drum's rim where the string leaves (gradient
  away from the span), `wound` follows the leave point's angle in the drum's frame (+way at the first node, -way at the
  last), target = whole length - wound, `StringLine.simTurns`/`TurnsNow` draws the coils. Build mode: `MotorRunner`
  `Run.winches`, `WindPerDegree` (same signs), winds until tight / unwinds until empty (the run stalls there; what it
  pulls doesn't move in the build). Releases: `FindPins`/`PinOut` (an end tied round a pin through another body's hole
  lets go when the pin's end passes the loop, `StringLine.released`, `LooseEnd`). Price: STRG-VEX = 276-1546 kit, 48".
  Guide: `StringUi.Help` (PlayerPrefs `V2.StringHelpOpen`). Tests: `Tools/AgentTesting/str.sh` (s3), `t_str3` winch/pin/
  lines/lift, `t_tens.cs` (swing arm stops 0.002" over), `t_armcheck.cs` + `t_loaddemo.cs` (demo robot arm).
- Open chain and cascade lifts (build 88, `Docs/String concept.md` section 9): `StringKind` CHAIN/HSCHAIN (links drawn
  by `StringLine.PlaceLinks`, sprocket posts on the pitch circle), split at a motor-driven sprocket into two `sub` runs
  wound on it (`DrivenSprocket`, `SkipTeeth`); string walls: frame by `TurnsOn`, `ahead` prediction, `EvenUp`/`MaxGive`
  even pull, drum/sprocket end gives the pull; `RoundPartAt` reattaches to sprockets/pulleys on reopen; slide trucks
  collide and their limits act 0.1" early. Samples: `Editor/CascadeLiftRig` -> Sample Builds/Cascade Lift (string|chain).pbb,
  tests `Tools/AgentTesting/lift_cycle.sh string|chain`, `cs/t_liftload.cs`. Screws need ~300 stepped frames to connect
  after building from a script (a lift simulated before that was 124 loose bodies).
- Build 88 also: `HoleDetector.Contains` measures along the hole's own axes (a V5 motor's shaft hole is 0 deep: its
  inverse transform collapsed and every hole in line with it counted as inside it, so a shaft in a motor held nothing:
  loose collars/channels/gears). Slides (`Motion/SlideTruck`): each member's channel frame comes from its model
  (`FrameOf`: open side, web faces, widest depth, sampled along it past holes); the acetal truck's widest at the channel's
  widest (its face 0.06" proud of the lips); classic trunks only on `RAIL-` (inner in the channel, outer round it; `RAILS-`
  is a closed box); `LegacySeat` keeps trucks saved the old way linked. Test `cs/t_slideseat.cs`. `Motion/TruckSlider`
  (like RodSlider): a selected linked truck gets a both-ways arrow along its member; the drag moves `Moving(truck, member)`
  (everything reached from the truck without entering the member's body = its group with parallel truck links cut;
  refused when something moving is fastened to that body), one undo step; a truck partly off an end stays linked
  (`Seat(..., inside: false)` + `OnMember`), wholly off it unlinks. Unlinked trucks re-check every ~30 frames; the
  sandbox calls `Check()` before its slide joints (a just-opened build's trucks could be unlinked: the stage fell off).
  Test `cs/t_truckslide.cs`. Anti-static omni and
  traction wheels left out of the catalog (same models).
- Build 88 released 2026-11-27 (v2.0.0-beta.1.88 on GitHub, with build 87's changes: 87 was never released on its own;
  #releases post with ping). Release builds keep the number with EditorPrefs `V2.Build.KeepNumber` AND need
  PlayerSettings.bundleVersion = "2.0 Beta 1 build N" (a built app reads its build number from it: it was "build 91"
  from test builds) and runInBackground off (test scripts turn it on).
- Hole picking while placing (build 88, `MouseCast.TopOfStack`): of holes in line touching the picked one (a bearing over
  a C-channel), the top one wins (a screw went to the channel's face, half sunk in the bearing). Test `cs/t_screwbrng.cs`
  (rig) + `t_screwbrng2.cs` (the pick for every mouse pixel round the hole, old vs new).

- Layout rework (build 89, phase A of `Docs/Team features plan.md`; mockups on the Design canvas
  https://claude.ai/artifact/WKnn7mcJCtMRmGebG8yUz2, the owner chose option A): `TopBar` menus File / Edit / View / Robot /
  Help (Plastic folded into Robot; Devices, chain, string, code in Robot; grid/holes/shadows/full screen/origin in View with
  check boxes: `Item.check`, `Item.note`), the workspace switcher in the middle (`V2 Interface/Workspace`: Build, Simulate,
  Code, Play, Notebook; `Current` read from what's open: game/replay > code window > sandbox > build; `Switch` leaves the
  current one; an online match refuses), right: build name + unsaved dot (`HasUnsavedChanges` 0.75 s after
  `Dynamics.Version` stops changing, cleared on save), chips plastic (only with pieces), weight (-> parts list), size (box
  of every renderer, yellow over 18"), gear. `ViewToggles`: grid/holes/shadows under the view cube's ortho/focus row (in
  Camera Options; hidden in games/replays). Play (build 90):
  `Game/PlayPage` (replaced the "Play a game" dialog; `GameUi.OpenPlay` opens it): placed just before "Tooltip" under
  `Interface.Root` (over the rail/options/parts list, under dialogs and menus), 3D view hidden (`Online.ViewHider`),
  shortcuts paused; the Multiplayer screen's look (blurred `Backgrounds`, `GlassPanel`, its NavButton): Driver/Programming
  Skills, Match Practice (robot picture = the main camera turned onto the build for one render, `RobotPortrait`; time, best
  = the game's PlayerPrefs key, field detail), Replays (names parsed), then Multiplayer/Events/Leaderboard
  (`OnlineWindow.OpenPage`); section in PlayerPrefs `V2.Play.Section`; `Workspace.Current` is Play while it's open.
  Simulate (build 91): `V2 Interface/SimulateBar` (top middle while `Sandbox.Running && !Hosted && !SkillsGame.Active`:
  Stop/Pause/Step/Reset, its own clock per sandbox instance, camera Follow robot/Free/On a part = `Sandbox.SetCamera`,
  `Picking`); `DevicesPanel.docked` (same condition, not `right`): full height on the right (`Dock()`, folded = title bar),
  one column, only the left grip (width PlayerPrefs `V2.DevicesDockWidth`, 420), no Pause/Reset/Stop in its header, the
  view cube's Camera Options pushed left of it.
  Code (build 92): `CodePanel` is docked on the left (`Dock()`: full height, right-edge grip sets `dockWidth`, PlayerPrefs
  `V2.CodeDockWidth`, default 38% of the width; no moving; `DockedWidth`), the Tool Rail / Tool Options / Parts Browser
  hidden by CanvasGroup while it's open (`HideBuildChrome`). `SimulateBar` centres in the view between
  `CodePanel.DockedWidth` and max(`DevicesPanel.DockedWidth`, the view cube's inset), goes compact (no "Camera", short
  names) when narrow, and keeps its sibling above those panels.
  Notebook (build 93): `V2 Interface/NotebookPage` (Pictures: its own camera `RobotPicture` (target, yaw, pitch, distance,
  flat half-size; `Fit(from)` from 6 presets, `Orbit/Pan/Zoom` from the preview's drags and wheel (`PreviewInput`),
  `RayAt`/`UvOf`; `only` = the chosen parts drawn alone (other renderers off for the render), `outlines` while choosing
  with `Highlights` "notebook"); Chosen parts: click in the preview toggles a part (raycast, not layers 2/5/9/11/12),
  Shift+drag box adds parts whose middle is inside; perspective/flat, see-through/white/dark, 1600/3200 wide, saved
  to `PictureSaver.Folder`; Parts list; 3D model). Test `cs/t_nbpic.cs` (orbit/pan/zoom/choose/pick/box/done). `V2 Interface/PageStyle`: the shared page look (Create under the top bar before "Tooltip", Backdrop, Menu,
  Card, NavButton, Heading, Fact, Label, Pills, Soft) and robot pictures (the main camera turned onto the build for one
  render, its own projection matrix: the ProjectionSwitcher fixes the camera's; `ViewHider.MaskOf` gives the real
  culling mask behind a page). PlayPage uses it.
  Inspection (build 94, phase B): `Builds/Inspection` (Rows of rule/name/state Pass|Problem|Hand/text/parts, worked out
  when `Dynamics.Version` changes, not while simulating or in a game; `Override(parts)` = the V5RC Override 2026-27
  manual v2.1 rules, checked against the manual 2026-11-28: R3 18", R10 88 W (MOTR-11W / -5.5W), R11 Subsystem 2 = the
  mobile base 55 W (motors with a Left/Right side), R6/R12/R13 one BRAN, one BATT, an RDIO, R4 exactly two "License
  Plate" parts on opposite horizontal sides, R24 `SheetUsage.Plan()`, R25 TANK- at most 2 and psi <= 100, R26 gauge (no
  part: by hand), R22 SCRW/SPCR <= 2.5", SNDF <= 6" (length from the id's last field), R18 no CUST- parts, R19 bands and
  STRG). `V2 Interface/InspectView` = the parts panel's Inspect tab (`PartsBrowser.SetInspect`, `ShowInspect`,
  PlayerPrefs `V2.PartsInspect`; problems first, click lights the parts: Highlights "inspect"); TopBar chip "Legal" /
  "N to fix". Rows are plain rects with the rounded fill as an ignoreLayout child (a sliced rounded Image's preferred
  height is its sprite's 66 px). Tests `cs/t_inspect.cs`, `t_inslight.cs`, `t_insrow.cs`.
  Advanced view (build 95): `Motion/Balance.Measure()` (centre of gravity: PartName grams at each part's whole-box middle,
  or the simulation's layer-16 bodies' worldCenterOfMass x mass; support = the convex hull of wheels' contact lines
  (box bottom, +/- half the thin horizontal side) within 0.3" of the lowest, else the lowest parts' corners; margins in g
  = distance from the centre's foot to the hull edge (back for speeding up, front for braking, nearer side for turning)
  over its height; front = the build's +Z, turned in the sim by the heaviest part). `V2 Interface/AdvancedView`
  (PlayerPrefs `V2.AdvancedView`, View menu + Preferences): Overlay marker, dashed drop line, outline, bottom-left card
  (live g and lean while simulating). Demo robot: CoG 3.1" up, 1.8" forward; braking tips at 0.41 g (front axle 1.2"
  ahead, the intake overhangs). Tests `cs/t_balance.cs`, `t_balpts.cs`.
  Tipping is real in the sandbox (the drivetrain's Turn applies each rotor's spin change to its frame as the opposite
  torque): `cs/t_wheelie.cs` ("load H Z KG" adds a load to the heaviest body's mass/centre of mass, "run P F" launches
  and stops, pitch and g): demo robot no lift on launch, -1.3° braking; with 4 kg 16" up near the rear axle (margin
  0.38 g) a launch flips it (56° nose up), 3 kg 12" up (0.68 g) only 1°. A build must step ~300 frames (screws connect)
  before Sandbox.Begin; with the editor paused run programs with `cs/t_stepn.cs` (Temp/stepn.txt frames).
  Braking (build 96, `Sandbox.GripThroughMotors`, `gripThrough`, `groundTwist`): a driven omni's grip impulse along its
  roll is applied at the wheel's middle and its twist handed to the gear train (Turn adds it to the train's momentum as
  `floor[i]`; the frame gets only the motor's share), only while the train drives or brakes above BrakeBand; standing
  still keeps the contact-point grip. Before, the light wheel took the grip at its rim and chattered (0 / 78 in/s at a
  robot speed of 43) and a stop ran at ~0.5 g. Now: 58 in/s -> 16.5 in/s in 20 frames (was 25.2); drive_for 24" ->
  23.58" (was 23.75"), turn_for 90 -> 86.0°, still robot 0.035" / 0.28° in 8 s (`t_dtacc`, `t_creep3`, `t_wheelie brake`).
- Timeline (build 97, phase C): `SavedObject.uid` (lasting id, `ObjectData.uid`; GenerateBuild keeps it, saved groups /
  pastes get new ones; whole copies (Mirror's Instantiate) are un-shared by `Timeline.Unshare`/`PrepareIds`).
  `Builds/Timeline` (installs itself): after each `StateSystem.OnStateAdded` (diffed in LateUpdate, not while simulating
  or in a game) the build is compared with the entries in force (`expected`: each uid's last entry) and Place / Move
  (> 0.003") / Edit (state or colors) / Delete entries are added, tagged with the undo step; undo/redo rebuild what's in
  force, a new step after undos drops the undone ones. A build just opened settles 2 s (its last entries take the parts
  as they are: screws seating, cartridge colors; undo steps the opening makes are absorbed). `BuildData.timeline` =
  `Timeline.Serialize()` (net: parts still in the build, tab-separated lines time, kind, uid, partId (Place), pos (0.001"),
  euler (0.01°), state, colors); an old build gets Place entries in file order with time 0. Demo robot: +2.9 KB zipped.
  Test `cs/t_timeline.cs` (state/move/delete/mirror/undo/redo/save/reload/last N).
- Saving (build 98): `CrashGuard` makes its recovery copy 2 s after `Timeline.Version` changes (still every minute and
  after errors; only while unsaved); `AutoSave.Current` Off / EveryMinute / EveryChange (PlayerPrefs `V2.AutoSave` 0/1/2;
  `Enabled` = not Off), after every change = `BuildsManager.SaveQuietly` 2 s (wall clock: frame time stands still when
  stepped) after the timeline changes; File menu's Autosave opens Preferences. `BuildFile` backups every 5 min, 12 kept.
  A save of the demo robot: 8 ms build data + 5 ms writing. Test `cs/t_saving.cs` (mode N / times / step N).
- Timeline tab and versions (build 99): `V2 Interface/TimelineView` = the parts panel's third tab (`PartsBrowser.SetTab(0|1|2)`,
  PlayerPrefs `V2.PartsInspect` now the tab index, `ShowTimeline()`): versions (newest first: Compare / Go back / remove,
  Save a version dialog), then the entries in force newest first (80, Show older), grouped by day, time-0 entries as one
  line; a click lights the part (Highlights "timeline"). `Builds/Versions`: Version {name, time, build = BuildData JSON
  without versions, parts}, `BuildData.versions` (JSON; CompareData sees it), `Save/Remove/Rename` (Timeline.Touch),
  `Compare` (by uid: added/removed/moved/changed), `GoBack` (saves "Before going back to X", resets the undo history,
  GenerateBuild with the version's data and the current camera; the list survives: `restoring`). Test `cs/t_tlview.cs`.
  Build history playback (build 99, the owner's idea: a Blender-like timeline in the build view, view-only):
  `V2 Interface/HistoryView` (Timeline tab "Play the build", View > Build history): steps = the timeline entries in force
  for parts still in the build, grouped by undo step (file entries by time; time-0 ones one each); stand-ins (each part's
  MeshRenderers copied as MeshFilter+MeshRenderer under a root posed per step, no colliders/scripts) while the real
  renderers are off; `Show(n, glide)` (DOTween moves, pop-in, Highlights "history" on the step's parts); bar along the
  bottom (Start/Back/Play/Next/End, track with ticks (<= 400 steps), drag to scrub, speeds 0.5-4x, Close; Space, arrows,
  Home/End, Esc); editing paused (ToolBlock, tool rail/options hidden, InputEvent/PartClipboard/QuickPlace gated,
  PartsBrowser won't start placing); closes on a workspace switch, a build opening, simulating. "Make the build this
  point…": two dialogs, `Versions.Save("Before making it step N")`, then one undo step (parts after it deleted, the rest
  posed). Cuts/holes made since stay. Test `cs/t_history.cs` (open/show N/play/restore/close) + `look.sh`. Test
  `Tools/AgentTesting/layout.sh` (`cs/t_layout.cs`: state / go / click / menu / flip / open / card NAME / shot).
- Build instructions (build 100, phase D): `V2 Interface/StandIns` (stand-in copies of the parts: `LiveParts`, `Steps`
  (timeline entries in force grouped by undo step; `moves` false = placings only), `PosesAfter`, `Pose`, `ShownBounds`;
  HistoryView uses it too), `V2 Interface/Instructions` (`Pages`: steps in from..to, only the chosen parts' entries,
  neighbours merged smallest pair first down to the page count; `PosesAt`, `PartsList` by PartName), `NotebookPage.
  Instructions.cs` (Notebook section: preview framed once on the last page from the Pictures side (`RobotPicture.FitBox`),
  page's parts outlined (Highlights "instructions"), pages/start/end steppers, Moves and Parts pills (Parts = Pictures'
  chosen parts), Save pictures (folder of PNGs) / Save PDF in `PictureSaver.Folder`), `Builds/PdfWriter` (Letter
  landscape, Helvetica, DCTDecode JPEGs, ASCII text). Demo robot: 306 steps -> 30 pages, 3.7 MB PDF (offsets checked by
  script; headless Chrome renders it: `chrome --headless=new --user-data-dir=<scratch> --virtual-time-budget=8000
  --screenshot=out.png file:///...pdf`). Tests `cs/t_instr.cs`, `t_instrchoose.cs` (chosen = parts inside the wheels'/motors'
  box + 4"), `t_instrpages.cs` (each page's parts). Video export not done (needs an encoder).
  `V2 Interface/AssemblyOrder`: time-0 entries (no recorded order: file order was random, screws before channels) are
  ordered as a build: majors grown from the biggest structure through fastener-only links (`Links`: GroupManager,
  hole detectors, GearTrain rotors), rank structure < bearings < motors < shafts < gears/wheels < electronics; each joined
  group of fasteners (screws, nuts, spacers: `IsFastener/IsFastenerId`) goes in the step of the latest major it touches.
  `StandIns.Steps` uses it (history playback too). Pages merge by weight (part 1, fastener 0.25). `RobotPicture.FitBox`
  fits the box's corners (a sphere left a flat robot small). 6-motor drive: 199 parts -> 49 steps -> 30 pages.
- Build videos (build 101, phase D): `NotebookPage.Video.cs` (Build instructions > Save video…: a Dialog with a speed
  slider 0.3-3 s a step, camera Still / Follows the new parts / Orbits (15°/s), Turn to see the new parts, See-through,
  720p/1080p; PlayerPrefs `V2.Notebook.Video*`): each step of `VideoSteps()` (Pages with no merging) drops its new parts
  from above (moved ones glide), outlined (Highlights "instructions", set a frame ahead), one frame rendered per Unity
  frame through a `RobotPicture`, then 4 s of the finished build turning. Turning to see: candidate angles within 60° of
  the Pictures side (`wide`), scored by `Blocked` (rays from the camera to ~48 points on the new stand-ins against the
  REAL parts' colliders, which stay where parts end up; hits on parts not yet built ignored) + costs for straying and
  turning; only when over 10% hidden (40% with see-through on). See-through: the parts those rays hit get transparent
  copies of their materials (`MakeGhost`, URP Lit surface 1) faded in/out. Writers: `Builds/VideoWriter` (Windows Media
  Foundation sink writer, H.264 MP4, COM called through vtable slots, ~6 Mbit/s at 1080p) and `Builds/MovWriter`
  (QuickTime .mov of `EncodeToJPG` frames, written in C#: Macs; ~5.5x the MP4's size), both `IVideoFile`;
  `VideoFile.PathFor/Open` picks (`ForceMov` for tests). Drivetrain, 46 steps at 1 s: 50 s of video made in ~53 s.
  Check videos with python cv2 (installed; headless Chrome can't seek videos). The .mov is unchecked on a real Mac.
  Tests `cs/t_video1.cs` (the encoder alone), `t_video2.cs` (make/dialog/state; in bash don't name a variable S: lib.sh's
  `state` sets it). Unity froze twice ("mdb reader table full", 6 and 13 min) after many compile/Play cycles in one
  session; restarting the editor cleared it.
- Exploded view (build 102, phase D): `NotebookPage.Exploded.cs` (Notebook section Exploded; `Section` enum value 4):
  stand-ins (`StandIns`) of every part, posed at real pose + offset: majors out from the middle of what's shown
  (`ExplodeWay` 0 every way, 1 sideways (no y), 2 upward by height) x amount (slider 0-1 x 1.5); fasteners
  (`AssemblyOrder.IsFastener`, axis = HoleDetector.up or HoleCollider.forward, sign away from the middle of the parts
  they hold via `AssemblyOrder.Links`, now internal) move with their parts' average then slide (length + 0.75") along
  it, with LineRenderer trace lines (URP Unlit). Chosen parts (Pictures) = only those shown and exploded. Shares
  `view` (PreviewInput) with Pictures; `view.only` is emptied while open and restored on leave. `RobotPicture.Tighten`
  (pans/zooms so points fill 90%: 3 passes) after FitBox in `FitExploded`. Saved by `Save("exploded")`. Test
  `cs/t_explode.cs` (open / set A WAY FAST LINES / angle N / save / close; in bash don't name variables P or S: lib.sh's
  `state` sets them).
- Drawings (build 103, phase D): `NotebookPage.Drawing.cs` (Notebook section Drawings, `Section` 5): `Layout` builds a
  `Sheet` in paper inches (US Letter landscape, third-angle: front, top above, right side (seen from -X: front +Z on the
  side nearest the front view) to the right, one scale `k` to fit; the 18" box (`DrawingBox`) widens what each view
  shows), dimension lines/arrows/texts as lists, a title strip (name, overall W x D x H, weight from `TopBar.Weight`,
  scale 1:1/k, date), and an isometric 3D view in the empty top-right (`RenderIso`, FitBox + `RobotPicture.Tighten`).
  Views are the real parts drawn flat (RobotPicture orthographic, target = box middle across, floor at the view's
  bottom). Drawn three ways: UI (`DrawSheet` into a 1100 x 850 'Paper' rect, `PaperFit` scales it), PNG at 300 dpi (the
  same UI on an offscreen ScreenSpaceCamera canvas + its own camera on layer 5: `SheetPng`), PDF (`SavePdf`; PdfWriter
  gained Line (dashes), Triangle, TextUp, TextWidth). The Measure tool keeps no measurements, so only overall sizes.
  Test `cs/t_drawing.cs` (open / box 0|1 / png / pdf / close); check PDFs with headless Chrome (--virtual-time-budget
  12000, a fresh --user-data-dir).

- Building together (build 104, phase E slice 1 of `Docs/Team features plan.md` section 7): `Online/BuildTogether`
  (File > Build together…: the host shares the open build as a private session (type "build", never listed); a joiner
  says hello, gets the whole build file + custom parts and a block of uids (`Timeline.UseIdsFrom`; joiners' parts start at
  2,000,001) and opens it as an unsaved copy; every timeline change (placed/moved/edited/deleted/undone part, by uid) goes
  to the host after 0.3 s (undo slides parts for 0.25 s), which applies others' and sends all on in its order; a computer
  skips its own echo unless someone else changed that part in between; others' changes go in without an undo step
  (`Timeline.Absorb`), so undo is per person; roster + each person's selection outlined in their color (Highlights
  "peerN")). `V2 Interface/BuildTogetherUi`: the window (Copy code, Stop sharing / Leave) and a bar under the top bar
  (code, people) that drops below the tool's options bar when they'd overlap (`ToolOptions.Panel`). Test: two copies,
  `Tools/AgentTesting/bt_test.sh [nobuild]` (`build_test.sh` makes a test app in Build/Test with the number kept,
  `cs/t_bt.cs` share/state/select/delete/leave, the test app's `-buildjoin CODE -buildpoke`, guest.log).
  Slice 2 (build 105): roles (`BuildTogether.Role` Owner = the host / Editor / Viewer; `JoinAs` and `DeleteLimitSetting`
  (5/10/25/50/any) are the owner's PlayerPrefs `V2.BuildTogether.JoinAs`/`DeleteLimit`, sent in the roster). A viewer's
  change is undone on their own computer the next frame (`TakeBack`: `StateSystem.Undo`, `takingBack` drops the undo's
  own LocalChange) and the host refuses it too (`Correct`: the parts as the host has them, a seat -1 set). An editor
  deleting more parts than the limit that aren't in their own uid block (`Mine`) is taken back and asks (`Msg.DeleteAsk`):
  the owner gets a dialog with the parts outlined red; Allow deletes them as the owner's own undo step, closing refuses
  (`Msg.Notice`). The host keeps each seat's parts as they were before its first change (`Remember`/`before`):
  `RollBack(seat)` saves a version, then puts them back for everyone. `SetRole`, `RemovePerson(seat, ban)` (`Msg.Removed`
  then `RemovePlayerAsync`; banned player ids are refused at Hello). Timeline entries from others carry `by` (shown in
  the Timeline tab, not saved). `ObjectElement.Load/ApplyExistence` skip destroyed parts (a part someone else deleted
  is destroyed here; undo hit it and stopped halfway). Window: role choice and a … menu per person (Undo their changes,
  Remove, Ban), the two settings. Test `Tools/AgentTesting/bt2_test.sh [nobuild]` (the test app's `-buildcmd FILE`:
  "N move / deletemany K / count / rejoin CODE"; t_bt.cs role/limit/joinas/rollback/remove/ban/dialogs/allow/refuse),
  `bt_shot.sh` (the owner's window). Not done: an owner's whole-build roll-back to a backup beyond Versions' Go back
  (which reloads everyone already), handing ownership over.

- Mechanism check (build 106, phase F rough version): `Motion/MechanismCheck` (`All()`, `For(motor)`: a `Result` per
  mechanism: kind Drivetrain / Arm / Lift / Free, verdict Good / Tight (held load over `Comfortable` 50% of stall) / Fails,
  a one-sentence summary, label/value/tip lines, the parts it moves). Drivetrain = motors with a Left/Right side:
  `DeviceConfig.Drive` (wheel size, motor turns per wheel turn), top speed, pushing force = min(motors at stall through
  the gearing, `Grip` 0.9 x weight), acceleration, time to 90% of top speed, `Balance.Measure` speedUp/brake ("wheels
  lift at"). Arm: each rotor's parts' weight and center of gravity offset square to its axis (`RotorLoad`), the worst
  gravity torque reflected to the first rotor over a full turn of the slowest shaft (`WorstLoad`, 180 samples) against
  the motors' stall x |MotorRatio|; a quarter turn's time on the straight torque-speed line; `Suggest` extra reduction /
  red cartridge / a second motor. Lift: strings wound on a drum (`MotorRunner.WindPerDegree`) and open chains round a
  motor-driven sprocket (pitch radius): pull at stall and free speed; the stages = every linked truck's
  `TruckSlider.Moving` set; need = |stage weight - rubber bands' pull on them| / the motor-driven strings and chains
  holding them (`HeldBy`). Closed chain loops are gearing, not lifts. `V2 Interface/MechanismPanel` (Robot > Mechanism
  check…, right-click a motor; cards, colored verdict dot, tips on the numbers, click a title to outline its parts).
  Results: demo robot drive 61 in/s, 8.5 lbf (grip), 0.90 g vs the brake margin 0.44 g (Tight: a hard stop lifts its back
  wheels); its arm 3% of stall; Cascade Lift string 23.6 lbf vs 11.7 lbf (50%), chain 39.6 lbf vs 11.7 (29%). Test
  `Tools/AgentTesting/mech.sh "SAMPLE.pbb" [open NAME]` (`cs/t_mech.cs`). Not yet: cascade rigging multipliers, linkage
  arms (four-bar) and pneumatics, the drive's pushing match against another robot.

- Discord player stats (build 107, phase G; the owner chose: no hours played (the privacy policy keeps usage time to the
  developer), every account shown, a Profile switch to leave): `MatchPlan.id` (a Guid from `HostStart`,
  `OnlineMatch.MatchId`) and the player's alliance go with `Accounts.RecordMatch(mine, theirs, red)`; Cloud Code
  `RecordMatch.js` also keeps private custom "matches" items "m<match>_<player>" ({ match, player, at, red, mine, theirs },
  one per player: no write races). `DiscordStats.js` (no player: the hourly "discord-online" schedule's trigger
  "discord-stats-hourly"; `dry: "1"` returns the embed) groups them into matches and works out TrueSkill (two teams,
  ties pull together; shown mu - 3 sigma, 3+ matches), win rate (ties half, 5+) and OPR/DPR/CCWM (least squares with a
  0.1 ridge, 3+); shows accounts only (usage "account"), not `board: false` (Presence's `board` param from
  `Accounts.OnDiscordBoards`, PlayerPrefs `V2.Online.DiscordBoards`, Profile switch) or hidden/deleted players; names
  through the copied filter (`lb_filter.py` now writes every script it lists: it only wrote the last). One message in
  #player-stats (`setup_server.py stats`, secrets discordStatsChannel/Message by `cs/t_discord_stats.cs`).
  `DeleteMyData.js` deletes the player's match items. PRIVACY.md "Stats and leaderboard" says so (TermsVersion not
  raised: the owner's choice). Tests: `node Tools/AgentTesting/stats_test.js` (made-up players: OPR within 1 of their
  strength, ratings in order, guests/opted-out hidden, ties), the test app's `-recordtest MATCHID` (a throwaway
  `-profile`), `cs/t_stats_matches.cs` (PlayerPrefs "t_sm" = list / "delete mtest"), `cs/t_ps_once.cs` +
  `t_presence_sched.cs` (fires the hourly event in 2 minutes). Matches before build 107 have no alliance records.
  Also: badge chips don't stretch in height (`Badges.Chip` flexibleHeight 0: the Profile header was a tall purple bar).

- Build 108 (the owner's list, 2026-11-28): placing a part on a 731-part robot cost ~450 ms: the original's
  `PartListOutput.CalculatePartsList` (on every `StateSystem.OnChangeState` and from Placement) built its text and looked
  each part kind up with FindObjectsOfType again (n², 200 ms, twice a place); now one pass for counts/weight, the text
  only when saved (78 ms a place). `CrashGuard`'s recovery copy back to once a minute (the owner's choice; the build 98
  copy 2 s after each change cost 80 ms). Measure with `cs/t_placecost.cs`, `t_statecost.cs` (each OnChangeState
  listener), `t_prof_place.cs` (Temp/profplace.txt start/read/stop: a placement profiled through ProfilerDriver).
  Replays: bodies are sampled at 10/s, 1/50" each on its own, so parts flickered against each other and fast gears
  played as a rattle; `ReplayViewer.Smooth`: a robot body within 0.2" of one place on the chassis rides on it (that
  place; its turn = a spin about one axle, each frame's twist from the first, unwrapped expecting smooth speed; within
  6° of every sample, else as recorded). Leader's replay: 19 of 20 bodies ride. `cs/t_getreplay.cs` (top 10, or a
  player's replay to Temp/top.pbr), `t_replaysmooth.cs`, `Tools/AgentTesting/replay_jitter.py PBR [scale] [bodies]`.
  Updater: Cancel closes the screen at once and a download that finishes anyway doesn't install (Velopack kept going).
  Testing someone's build: `cs/t_openfile.cs` sets BuildsManager.buildPath to the file opened: open a COPY (autosave
  writes back to it; a profiling placement was saved into a user's download once).

- Railless lifts (build 109, `Motion/Sandbox.Interlocks.cs`, Sandbox is partial): C-channels (CCHL/UCHL/CHNL, 2"+ long)
  on two different bodies, parallel, whose cross-sections cut into each other both ways (> 0.02": only interlocked Cs) and
  overlapping 0.3"+ along their length get a ConfigurableJoint sliding along them (locked otherwise; travel keeps
  min(overlap as built, 1.5") at either end; the pair doesn't collide; drag as the slide trucks). `Sandbox.Interlocks`
  (tests). The floor is now under the build's lowest point (it was the grid unless below: a robot built 6" above it dropped
  and its lift's rope walked it about). `BuildsManager.HasUnsavedChanges` with no saved copy = unsaved (threw every frame).
  A team's file (THE robot, Daniel 2930B: three stages of 15" CCHL-1x2 interlocked face to face, 4 Post Hex Nut Retainers
  as the sliding faces, no rope yet) rigged on a copy by `cs/t_casc_rig.cs` (lower / add: stage 2's bottom standoff, a
  200 rpm winch on the tower's center hole row y 13.29 with a 7" shaft and winch drum / string: three ropes as the cascade
  sample: drum -> base top 159 -> stage 1 bottom 674; base top -> stage 1 top 273 -> stage 2 bottom; stage 1 bottom ->
  stage 2 top 473 -> carriage bottom 685), tested by `cs/t_casc_run.cs` (save / sim / drive P / read / stop) and
  `cs/t_interlock.cs`: stages rise 1:2:3 and hold; it tops out when the carriage's standoff reaches stage 2's top one
  (4.5" of stage 1's travel as rigged). Not right yet: the winch runs at ~10% speed while raising (the drum end's stop
  takes the stretch: a 7-node single rope was worse, 23 lbf at the drum while the stages' stops held nothing), and at
  stall the robot walks across the floor (big internal forces + the scripted omni grip). Opening a test file:
  `cs/t_openfile.cs` = `BuildsManager.LoadRecovered(data, path)`; while a file is open, autosave writes the open build to
  its path: loading samples with t_loadsample.cs after it overwrote the test copy (backups saved it).

- Build 110 (the team's railless cascade "jumping and glitching, parts falling out"):
  - Unpowered omni wheels (tracking wheels, idlers): made 1000x heavy about their axle only on a light pod (`PodMass`
    0.25 kg; rigid ones on the chassis spun up to 11,000°/s and their gyroscopic kick threw the robot about);
    `FreeHinge` takes the hinge to the heaviest body (two wheels on one screw were each other's frame); a wheel whose
    frame is another free omni copies its spin; chassis-mounted ones keep the solver's off-axis turn (`SetSpin`) and
    their rollers resist sideways at the robot's weight on them (were at the wheel's own 0.09 kg: a robot resting half
    on them was turned round); `Motion/RoundWheels` (PhysX contact modification) makes their floor contacts exactly
    vertical (a spun 48-gon pushed the robot along on its flats: ~5°/s standing still). Rotor-on-rotor bearing hinges
    are skipped when both turn in a frame (`BothOnFrames`: the extra hinge 0.6° off bound the wheels).
  - `Sandbox.LooseRide`: a part fastened to nothing (or a group of up to 6 fasteners/retainers fastened only to each
    other) that touches another part (its Default-layer mesh collider within NearGap of ~60 of its mesh points) rides
    on the biggest body it touches (`Sandbox.LooseParts`); never game elements or parts that move (`Moves`: wheels,
    gears, shafts, motors, cylinders, hinges, trucks, chains) or anything a hinge/rotor uses. The team's file had 17.
  - Interlocks: the stages ranked by hops from the main body; an upright lift's upper stage goes no lower than built
    (stages dropped 7-21" through the robot); `RopeStops`: a rope span between posts on two interlocked stages ends
    the slide where the span would be 60° from it (or the posts' radii + 0.02" short of level), so a cascade tops out
    on a clean joint limit instead of the rope folding (100-600 lbf, "broke", robot shaken round).
  - Strings: the winch drum's end gets look-ahead (its rim's winding this step + `SpoolLead` 0.01" while not already
    stretched; drums only, not chain runs): a string starting exactly tight deadlocked (motor stalled on the drum's
    wall, stage never pulled: ~1 run in 3). A string's pull = the least of its points' (a point on a hard stop read the
    stop's push too); breaks need 1/4 s over the rating (`BreakSteps` 60). `RopeStops` ignores `line.broken` (reset by
    MakeStrings after it). `SimPoint` normalizes the body rotation (Internal_TRS warnings).
  - Results (Downloads/THE robot (cascade rigged).pbb, `Tools/AgentTesting/casc_sim.sh`, `liftrepeat.sh`, `lifts8.sh`):
    standing still 0.02" / 0° over 17 s (was 260" in 16 s); lift up 3.9" (1:2:3) and back to its built height, robot
    within ~1° over 3 cycles; ~1 run in 4 still overshoots its rope stop with rope spikes (string solver; open). With
    the team's 10 lb pin/cup stack leaning on the carriage it still lifts. Odometry robot unchanged (tracking wheel
    13.69/49.31/113.29" vs truth 13.69/49.36/113.26"; rest 0.00"); Cascade Lift samples string/chain unchanged.
  - Found, not from build 110: the Override Demo Robot creeps ~2.4" / 18° in 12 s standing in the sandbox (build 109's
    code does the same; documented 0.035" / 0.28° in build 96).
  - Testing lessons: refresh sometimes doesn't see edits: `cs/t_reimport.cs` (ImportAsset ForceUpdate +
    RequestScriptCompilation); entering Play right after a reload can start half-broken (PivotCamera.Main null,
    InputEvent.Update NullReference spam, then Error Pause): wait ~20 s after a reload; open builds and wait ~30 s
    before simulating (screws connect slowly with Unity in the background).

- Build 111 (the rope overshooting at a railless cascade's top): `Sandbox.CascadeStops`: a rope tied on one stage, over
  a post on the next and down to the one after (three stages in rank order) ties those two interlock slides' travel, so
  every slide so tied tops out at the shortest of their limits (each alone: the carriage stopped first, the winch drove
  the others on and the ropes between the stops locked in 100-600 lbf until they "broke"). Strings on interlocked
  bodies (`Sandbox.interlocked`, `SimString.soft`) get springy walls (`RopeStiffness` 1000 lbf/in per stop, critical
  damping on the lighter body: 250 let the stages slip 0.7", 4000 shook), no drum lead (springy walls let a drum start;
  the lead made a stalled lift creep), and a cap: a string no drum winds pulls at most `DriveCap` 2x the pull of the
  wound strings linked to it through shared moving bodies (`DriversOf`, `DrivePullNow`). Other strings (slide-truck
  lifts, winches) are as in build 110 (springy walls made the Cascade Lift samples climb by themselves).
  `DebugStrings` adds each string's last step to `StringDebug()`. Result (`lifts8.sh`, `liftrepeat.sh`): every run
  tops out at 3.95 / 7.92 / 12.0" (1:2:3), no creep while held, ropes 15-35 lbf, nothing breaks; robot 1.0" and 2.2°
  over three cycles; Cascade Lift samples unchanged. With the team's loose pins and cups the robot still turns ~13° in
  16 s (the fallen pieces; cups rolling on the floor seemed to gain speed: not looked at yet).

- Build 112 (pin and cup stacking, a team's ask): `Placement/StackPlaceDisplacement` (first in Placement's list): with an
  Override pin or cup held (parts list, paste, Move tool) and the mouse over another pin or cup, it goes on that piece's
  axis, on top of the whole stack it's in (`Above`: coaxial pieces beyond it), keeping the held piece's way up
  (`Placement.FreeTurn`; a piece lying down stacks out of the end nearer the mouse), as deep as the two models allow:
  `Gap` lowers one model onto the other along the axis by raycasts (each one's vertices against the other's
  MeshCollider on a hidden "Stack probe", layer 2), cached per mesh pair and flip, plus `Clearance` 1/16". Both models
  run along local +Y from 0 to ~6.5". Measured: cup/pin alternating 3.8" a piece (pin 2.7" into a cup's mouth), pin on
  pin and cup on cup end to end (6.5"; neither nests). Build sandbox: a cup placed in a build is hollow
  (`ElementShapes.Hollow`: 16 x 16 wedges, as the game's `CupHalf` along a turned copy of the mesh) and a pin is 16
  convex 16-gon slices of its barrel (`ElementShapes.Turned`): one hull each made a stacked pin overlap its cup 2.7",
  the pair was ignored and the tower fell through itself; 8 bands let it rattle and a 6-high tower fell. Now 12 high
  stands (settling ~0.2" a joint deeper than drawn). Tests `cs/t_stack.cs` (Temp/stack.txt "CPCPc..." builds a tower at
  60,0,60 with the snap's math; "clear"), `t_stackplace.cs` (hold ID / point N / read / place through the real
  Placement with `cs/t_ignorefocus.cs`; aim with `t_aimtower.cs`, never look.sh: its picture lands in Assets and
  reloads scripts mid-Play), `t_stacksim.cs`, `t_stackpen.cs`, `t_stackprof.cs`. Not tested: the Move tool path.

- Build 113 (cups "rolling faster"): not reproducible since builds 110/112: a lone pin or cup pushed across the floor
  stops in ~1.5 s, the team file's 11 pieces settle in ~3 s (`cs/t_roll.cs` make ID / go V W / read / stop,
  `t_elemspeed.cs`); it came from the old solid cup hulls (pins inside them, pairs let pass through) and the shaking
  robot. Found: pins and cups placed in a build have no PartName weight, so `Sandbox.NodeMass`'s box guess made each
  ~425 g (the team's 11-piece stack 10 lb): they now weigh the game's `ElementShapes.PinMass`/`CupMass` (110 g / 65 g;
  VEX's spare pin + cup kit ships at 0.34 lb). The team robot with its pieces: turns ~3° in 16 s (was 13.5°).

- Build 114 (zip ties, the user's ask: every use teams have, real looking, tails always cut, easy placing):
  `Motion/ZipTie.cs` (`ZipTieKind`: VEX's two, vexrobotics.com/zip-ties.html: 4" 276-1032 0.100" x 0.042" 18 lb, 11"
  275-0125 0.1875" x 0.055" 30 lb; legal for any purpose since 2023, only VEX sizes) = part "ZIPT-<4|11>" (made at
  start-up like bands), token "ziptie:kind|slack|normal|posts" (BandPost: center, axis, radius (a hole's: its depth),
  flags), loop by `BandShape` (holes: the strap goes round the metal behind them, away from the other posts; one post
  with an axis: a ring cinched round it, like a collar; slack: the loop moved out by slack/2pi), drawn by `BuildMesh`
  (strap with teeth inside, bevelled head on the outside of the longest straight run, tail stub cut flush on top).
  `Order` sorts picks round the loop and drops ones inside the outline. `Pairs`: neighbours round the loop on different
  parts: tight and `Touching` (mesh points within 0.1") = held together (GroupManager.Link through the tie, so they
  move as one; sandbox `TieRide` unions them), else a distance limit (`MakeTies`: ConfigurableJoint, apart + slack/2;
  `Sandbox.TieLimits`). Cables/tubing posts follow the cable's line (`OnCable`; `PneumaticTube.Line` is world).
  `Motion/ZipTieTool.cs`: parts list Hardware > "Zip tie" (action "ziptie"); click a cable/tubing = tied at once to the
  part under it (`CableTie`: the two empty holes straight across it, the cable point moved level with them; else round
  the member's outline, `Section`); else click things, Enter or click the first; bar `ZipTieUi.Bar` (Auto/4"/11",
  Tight/Loose + slack); `ZipTieEditor` = that bar for a selected tie (undo `TieElement`); `TiePreview`. Hooks: parts list
  icon (`StrandIcons.Tie`), prices (VEX Prices.txt ^ZIPT-4/-11), copy/paste skips ties, move/turn tools skip them, the game
  counts tied parts as the robot's, other tools never attach to a tie. The tube editor's Z key ties (node `tie`) now draw
  with the same model. Also: `StackPlaceDisplacement` checks the id before asking for the model (a bad id threw every
  frame). Tests `cs/t_zip.cs` (rig / tie cable|tube|bundle|standoffs|collar|sensor|loose / list / shot), `t_zipsim.cs`,
  `t_zippush.cs` (the loose tie stops a 30 in/s shove at its limit), `t_zipsave.cs` (save/load/undo/redo), `t_ziptool.cs`.
  Ties never break (the user's choice, build 115: no breaking at the rating).

- Intake flaps (build 115, the user's ask; VEX: zip ties "attach to rollers or tank tread to assist an intake", the KB:
  "a series of zip ties tightened to a shaft side by side can also make an effective intake roller"): `ZipTie.tail`
  (inches of strap left past the head, 0 = cut flush) + `headLocal` (the head's way in the first post's part, so a flap
  turns with its roller); token "kind|slack|normal|posts|tail|hx,hy,hz". `ShapeOf(..., headNear, tail)` refuses a tail
  longer than `ZipTieKind.TailRoom(loop)` (length - loop - head - 0.15"); `Fitting(loop, tail)`; `TailPoints` (out of
  the head's top, square to the loop, leaning and curling back a little) -> `TieShape.tailLine`, drawn as strap boxes
  with teeth. Chains: `ChainLoop.flapSpacing/flapLength/flapKind` (token 6th field "spacing,length,tie|auto"; the 5th,
  fixedLinks, is then written even when 0), a child "Flap" of every `FlapEvery`-th link (= round(spacing / pitch)) with
  one shared mesh from `ZipTie.LinkFlap` (a tie round the link's section `FlapSection` in the link frame: x along, y into
  the loop, z across; treads 0.22 x 0.09), name/weight include them, `SetFlaps`. Tool: `ZipTieUi.Settings` (size, loose,
  slack, flap, flapLength, spacing), bar row "Tail: Cut flush | Intake flap", Flap and "On chains every" steppers (wheel
  steps them); in flap mode a click on a round post makes a flap tie at once, head toward the click (`FlapWay`), a click
  on a chain sets its flaps (again = off; `LoopElement` undo; previewed with Graphics.DrawMesh on its links). Parts list:
  Motion > "Intake flaps" (action "zipflap" = `ZipTieTool.Begin(true)`); "Zip tie" starts in cut mode. The tie editor
  (selected tie) has the tail too. Sandbox: layer 20 `FlapLayer` touches only game elements (18); a roller flap = 1-4
  boxes on its post part's body (`MakeFlaps`, ContinuousSpeculative); chain flaps = kinematic bodies following the link
  copies (`MoveFlaps` after RunChains); `FlexGrip.RegisterFlap` (12 N/in, friction 0.6/0.45). Loose game elements in the
  build go to layer 18 after the near-gap pass (so flaps catch them). Test `cs/t_flap.cs` (roller N LEN [FROM] / chain /
  pin DX DZ [across] / sim / motor P / drive P / read; Temp/flapshaft.txt picks the shaft), `flaprun.sh MOTOR DRIVE
  "PIN ARGS"`, `cs/t_flapcut.cs` (every one-post tie's tail), `t_flapnowheels.cs`, `t_flapchains.cs`, `t_flapchainsim.cs`,
  `t_flapsave.cs`, `t_flaptile.cs`. Demo robot with its flex wheels swapped for 13 flap ties: 2" flaps pull a pin lying 2"
  in front under the roller; driving in at 0.12 power 3" flaps pick it up and hold it (cut tails: bulldozed). A roller
  lower than the piece's top (the 6-motor intake, 2.1" vs a lying pin's 3") only bats at its end.

- Build 140 (2026-12-04, two #help posts and GitHub issue #12):
  - Bug watcher (`Tools/Bugs/watch.py`): a thread whose last message was deleted kept its `last_message_id`, so `pending()`
    saw it as new every hour while `bugs.py fetch` (which reads the messages) found nothing: 6 empty runs a day
    (`MAX_RUNS_PER_DAY`) and the real posts waited. It now compares the newest message there really is with the state.
    The cap then left a feature request ("Zoom with track pad") unanswered: triage (filing + answering) now has its own
    24 a day (`TRIAGE_PER_DAY`), only fix runs count against 6 (`MAX_FIX_RUNS_PER_DAY`, `runs_today(fixing=True)`: logs
    with a fix/release stage), past it a run files and answers only; a limit waits 15 min, not an hour; any new post
    bugs.py hasn't filed after 2 h gets a holding reply (`acknowledge`, `HOLD_TEXT`, `acked.json`), which
    `bugs.py bot_already_answered` ignores (`HOLDING`), so the issue-link answer still follows; an unfiled post counts as
    new even when the bot's message is its last.
  - CAD import Add (issue #13): `CadContacts.Touching` took ~29 s on the 75-part DR4B (every point against the 27 cells
    round it, full-detail meshes): the app stood still and a player called it a crash. Triangles are now filed in every
    0.1" cell within Gap of them (cells their plane doesn't reach skipped) and a point checks its own cell: the same 270
    pairs in ~1.1 s (`CadContacts.OldWay` for tests; `cs/_contacts2.cs` writes each way's pairs). Add is a coroutine
    (`CadImporter.AddSoon`: "Adding N parts…" first, the button off while it works, a failure said and logged with
    each stage's time ("add: touching pairs N ms")).
  - Drive check (issue #14, `Motion/DriveCheck`): the simulation adds up a train's motors, so a motor reversed against
    its side, a geared motor with no side (it brakes), different speeds or cartridges on a side, unequal sides or both
    sides geared together make it drive unevenly (6-motor drive with one left motor reversed: 23" instead of 207"). Simulate
    says the first problem at start; Mechanism check's Drivetrain card lists all (verdict Fails). Test `cs/_drivecheck.cs`.
  - Fasteners (issue #12, `Motion/Fasteners`, part type "FSTN" made at start-up): #8-32 flat head screws (FH25..FH200,
    length overall, 82° head 0.322", 3/32" hex socket: thread = length - 0.091") and nylon pan head screws (NY25..NY100)
    made in code (lathe; wound by RoboSource's rings' volume sign); thin nylock, nylon and aluminum nuts = VEX-CAD's models
    baked by `Editor/FastenerMeshBaker` (Tools > Protobot > Bake Fastener Meshes) into Resources/Parts/Fasteners (hole
    along z, face at 0, nylon ring at -z). Screws register `Screw.Lengths` before AddComponent<Screw>. Catalog: Screws =
    Button head / Flat head / Nylon / Shoulder; nuts added to Nuts. `PartsBrowser.KindRow`: a part whose kind sits in a
    family of kinds gets a Kind row that switches kind and keeps the nearest size (`SizeOf` reads the name's inches).
  - Unity froze with "mdb reader table full" after many compile/Play cycles (as builds 101): restart the editor.
  - Gear joints (the user: the Inventor DR4B's one side worked, the other didn't): in trains without wheels (`byJoint`)
    each step's drift let meshed gears slip. `Sandbox.Couplings.cs` `GearLink`: a ConfigurableJoint per rotor pair
    (rotor 0 with each other rotor body) locked along the mesh tangent at the pitch point, re-anchored every step
    (`MoveGearLinks`, turns integrated, the slip so far fed back into connectedAnchor: `SlipGain` 1), solver iterations
    255/40 on those bodies (`GearIterations`); a pair it can't make falls back to an own "mesh" Coupling. `GearLinksText()`
    for tests. Imported DR4B, base held, full power: U lifts the arms to 50° (16"), sides within 0.6°, 12T:36T exactly
    3:1; at 0.6 power it can't climb off its bottom stop. Under a stall at the top stop a pair can still slip ~8°.
  - Key direction (`CadDrive.Lowers` + `CarriesGround`): when what the shaft moves is all the robot stands on (a DR4B
    whose motor rides the middle stage: the bar carries the base), the first key's way is flipped; an arm whose claw
    rests on the floor beside the wheels doesn't count. Logged per motor ("first key of ...: ... carries the floor").
  - `Fastening.SquareUp` (CadImporter after "axles", Mark "squared"): motors' sockets, turning parts' and AxleHolders'
    (collars, bearings) biggest hole onto the shaft line (axis within 20°); motors turned about it onto the biggest
    structure they're against (<= 5°); a square bore (< 0.285") on an HS shaft turned about it so its mesh corners meet the
    shaft's (`CornerAngle`: 4θ mean of vertices 0.1-0.2" out; `SquareShaftAt` takes the shaft whose span covers the hole:
    two shafts end to end differ). Inventor DR4B: motors 0.3°, every collar/gear bore 0.0-0.1° (collars were 12-18°).
  - Tests: `gears_check.sh` (FILE, HOLD=hold|holdbase, PW; `noimport`), `fusion_lift.sh` now holds the base (`holdbase`,
    power 1: holding the tower let the base hang and read the keys backwards), `cs/_corners.cs` (bore vs shaft corners),
    `cs/_sqturn.cs`, `_poses.cs`, `_simgears.cs`, `_couplings.cs`. Regressions: Clawbot OBJ import (U lifts its arm),
    cascade chain lift, winch with pawl unchanged.
  - Released 2026-12-05 as v2.0.0-beta.2.140 (Windows + Mac, with build 139's changes; delta from 138; #13 #14 #12 closed).
    Release lesson: Playtest remembers run in background from before Play and puts it back when Play ends, so a value
    remembered as on turned it on again before the build: run `cs/_ribfix.cs` (setting and remembered value off, keep
    the build number) after the last Play, then build.

- Build 141 (issues #15, #11):
  - Track pad (#15, `MousePivotCameraInput.TrackPadScroll`): two fingers orbit, Shift pans, pinch (Ctrl+scroll on
    Windows, Cmd on a Mac) zooms; Settings > Preferences > Camera > Track pad gestures Auto/Off/On (PlayerPrefs
    `V2.Camera.TrackPad`; Auto = smooth fractional scroll deltas). Tests `cs/_trackpad.cs`, `_tpdebug.cs` (simulated
    input only; untested on real hardware).
  - High Stakes (V5RC 2024-25, #11): VEX's field CAD in `C:\Dev\PartSources\Field CAD\High Stakes 2024-25`, through the
    same pipeline (`glb_to_fbx.py` rules for 276-8868, palette "Volt") into `Assets/Protobot/Field/High Stakes/`;
    `Resources/Games/High Stakes 2024-25.asset` (`GameDefinitionBuilder.Make(title, season, folder, order)`;
    `GameDefinition.order`, `HighStakes`, `Current` = the first non-High-Stakes game: online matches, events and the
    leaderboard stay Override; `SkillsGame.Post` skips High Stakes). The model is turned -90° (Override 180°): field
    frame as Override's (+X blue, +Y away from the audience), red wall stake at (-69.2, 0), High Stake at (0, -23.7).
    `GameField.HighStakes.cs` (GameField is partial): reads rings (276-8868-001_Red/_Blue; the two of each outside the
    field are the preload stock), mobile goals (276-8868-200: base 201, stake 202, hubs 204, cap 205), stakes
    (302 alliance, 304 neutral, 058 High Stake), ladder (050/060/100); colliders: walls, ladder meshes (`Ladder`), a
    capsule per stake and a "Ledge" box round the wall stakes at the wall's top (rings rest flat there); Skills layout
    from coordinate arrays (`SkillsGoals`, `SkillsRed`, `SkillsStacks`, `SkillsBlueCorners`), a match as the model.
    `HighStakesElements.cs`: `Ring` (16 convex torus segments: hollow, drops over stakes), `MobileGoal`.
    `SkillsGame.HighStakes.cs`: start = touching/crossing the Starting Line (|X| 57.5 edge, `SnapToLine`, `FromWall`
    row/arrows), inside the field, clear of rings/goals/stakes, preload a Ring; `ClimbLevel` (robot off the tiles
    touching a ladder collider; lowest > 18 L2, > 32 L3). `HighStakesScoring.Evaluate`: a ring is on a stake when the
    stake passes through its hole; capacities mobile 6 / alliance 2 (own color, match) / neutral 6 / high 1; 1 a ring,
    Top Ring 3, High Stake 6; match: Positive Corner (Y < 0) doubles a goal, Negative zeroes it and takes the same off
    the alliance; climb 3/6/12 (+2 with the High Stake ring); skills: blue only as a Top Ring once 24 red are scored,
    goals in corners 5 each. A goal is in a corner with its base on the floor, its top over the wall and its base in
    the 12" triangle (deepest one per corner). Not done: autonomous bonus/AWP, the climb's no-other-contact rule.
    Play page: "Game" pills (PlayerPrefs `V2.Play.Game`). Tests `cs/_hs.cs` (Temp/hs.txt: open skills|match|prog
    [red|blue] / state / run / end / setup / exit / pose / read / rings / ringon RING GOAL / ringwall RING
    red|blue|near|far|high / goalcorner GOAL X Y), `_hsshot.cs`, `_hsclimb.cs`, `_hsdbg2.cs`; Override regression
    `_ovopen.cs`/`_ovrun.cs`/`_ovread.cs`.

  - Released 2026-12-05 as v2.0.0-beta.2.141 (Windows + Mac; #15 #11 closed).

- Build 142 (Phase A of `Docs/Arena plan.md`, NOT released: the owner holds it until more of the arena is done):
  - Play online page (`Online/OnlineRooms.cs`, OnlineScreen is partial; nav "Play online" replaced Server list / Host a
    match): room list (`RoomRow`: seat pips from session property "seats", WAITING / IN MATCH, Join or Why? for another
    version), Quick match (`MatchSessions.QuickMatch`: the fullest of 3 open public 2v2 Override rooms of this build, else
    hosts "<name>'s room"), Create room (`CreateRoomDialog`: mode, private, autonomous, password), Join with code.
  - The room (`Room()`; a Skills race keeps the old `Lobby()`): RED / BLUE columns of seat cards (quadrant, name, badges,
    can't-hear icon, robot, READY, "•••" Report / Vote kick / Remove; empty: Sit here), code box + Copy, host Rules popup
    (autonomous, private), bottom bar Your robot + Change robot (own build, or the sample "V5 Clawbot" =
    `Resources/Samples/V5 Clawbot.bytes`, written to persistentDataPath/Sample robots), Ready, Start match.
  - Seats: player property "seat" 0-3 (0-1 red, 2-3 blue; 1v1 0 and 2), `KeepSeat` takes a free one on a clash or a team
    change, the host writes "seats" ("1010"); `OnlineMatch.HostStart` gives seat 0/1/2/3 Quadrant Left/Bottom/Right/Top.
  - Setup online: More options hidden; 60 s timer (`OnlineMatch.SetupSeconds`, `SkillsGame.onlineSetupUntil`, the Ready
    button counts down: `GameUi.SetupCountdown`); at 0 an illegal start goes to the default, then without the Preload if it
    still can't touch, and Ready is pressed (`Ready(seat, timeUp)`). `SkillsGame.FitPreload` tries every Preload spot.
  - Fixed: the Preload never "touched" on the full-detail field (online matches use it): its meshes aren't readable, so
    `PreloadTouching` had no points; it now uses the light model's pin half (`GameField.PinHalfMesh`), else box faces.
    The controls card listed every robot's motors in an online match (`ControlsCard.IsMine`: `Sandbox.RobotOf`).
  - Tests: `Tools/AgentTesting/mp_flow.sh` (editor Quick match + sample + ready; test app `-quickmatch -sample -team blue
    -autoready`; `OnlineLaunch` `-quickmatch`, `-sample`), then `cs/_mpstart.cs` (start / game), `_mpchecks.cs`,
    `_preload.cs` (each spot), `_mproom.cs` (quick/sample/ready/leave/state), `_mpcap.cs`. Test rooms need a build number
    real players don't have (build 142 vs released 141). Not yet tried by hand: Sit here, Create room, Change robot popup.

- Build 143 (Phase B of `Docs/Arena plan.md`, NOT released): private replays. `Game/ReplayPrivacy` (Profile switch "Keep my
  robot private in replays", PlayerPrefs `V2.Replay.Private`; under 13 not shown). `ReplayFile.cloaked` (the whole robot
  kept, drawn cloaked: the leaderboard is never simplified) and `coarse` (no build/custom parts/program; each robot body
  only `ReplayObject.shape`: `ReplayShape` = 1/2" cells in the body's frame (up to 120 a side), enclosed cells filled, bits
  gzipped base64). `ReplayPrivacy.ShapeOf(body)` (from the viewer's body holders), `MeshOf` (shared corners, Taubin
  smoothing, cached by bits), `Coarse(full, bodies)`. A cloaked replay is drawn as those shapes too (the parts' own edges
  outlined every hole through the cloak; ~0.4 s on open). Cloak = `Assets/Protobot/Shaders/Cloak.shader` ("Protobot/Cloak",
  samples `_CameraOpaqueTexture` bent by the view-space normal, rim, ripple) through `Resources/Replays/Cloak.mat`
  (`cs/_cloakmat.cs` makes it); `ReplayPrivacy.CameraCopy(on)` sets the main camera's `requiresColorOption` only while a
  cloaked replay plays. `Accounts.StoreReplay` writes `cloaked` = the switch; `UpdateReplayPrivacy` re-saves the player's
  shared replays when it changes. `ReplayViewer.Open(replay, fromLeaderboard)`: no Save button for leaderboard replays;
  Save replay… writes `Coarse` when private/cloaked. Local Replays/ files stay whole. Tests `Tools/AgentTesting/priv.sh`
  (`cs/_private.cs`: open PATH cloak|full / coarse OUT / check PATH / state / shot / close), `cs/_privtoggle.cs` +
  `_privread.cs` (the switch and the player's shared replay's flag). Build 144: the cloak is lighter (tint 0.97, bend 0.01, edge
  0.3 at power 5, ripple 0.12: the user wanted it more see-through) and a private player's leaderboard replays leave
  out the program (`StoreReplay` clears `build.code` on the copy it uploads; the local one keeps it; `cs/_privcode.cs`).
  Not done: Field view mode.

- Build 145 (Phases C/D of `Docs/Arena plan.md`, NOT released): Gears, cases, Locker. Cloud Code `Locker.js` (action "get"
  -> {gears, owned, cases}; "open" box=gear|hat -> rolls the rarity by `ODDS` 60/25/10/4/1 then an item of it, a duplicate
  gives `DUPLICATE` 15/30/60/120/250 back) and `earnGears` in `RecordMatch.js`/`SubmitSkillsRun.js` (match 25, win +25,
  tie +10, first match of the day +50, skills 15 for the first 10 a day, 500 a day; result `gears: {earned, gears}`), all in
  the protected item "locker" {gears, owned, day, earnedToday, skillsToday, firstMatchDay, opened} (DeleteMyData's
  deleteProtectedItems removes it). `Online/Cosmetics.cs`: Kind Hat/Aura/Trail/Glow, Rarity, `All` (30 items, the same ids
  as Locker.js: `cs/_lockercheck.cs` compares ids, rarities, odds, refunds, case prices), `Cases`, Owned/Gears (cached in
  PlayerPrefs `V2.Cosmetics.Owned`/`Gears`), `Loadout` (one per kind, per player, PlayerPrefs `V2.Cosmetics.Loadout`, not per
  build), `Refresh`, `Open`, `Earned`, `GlowFor` (`Shaders/Glow.shader` "Protobot/Glow": additive, across/radial, pulse,
  rainbow; `Resources/Cosmetics/Glow.mat` by `cs/_glowmat.cs`), `Lit` (URP Lit, metallic capped 0.35: full metal draws
  black with no reflections; `glow` = emission), `MakeHat` (procedural meshes; child "Spin" turns). `Online/CosmeticRig.cs`
  (`Show(robot, parts, loadout)`: plain renderers on its own root following the robot's biggest part (sim-aware via
  `Sandbox.SimPoint`), hat over the top, aura ring, underglow disc, TrailRenderer flat on the floor; the `Driver` shows the
  local loadout on the local robot in games and Simulate, not replays). Online: `RobotPacket.cosmetics`, `LoadRobots` shows
  each other player's. `Online/LockerPage.cs` (OnlineScreen partial, nav "Locker"): Gears chip, preview (RobotPicture
  turntable, rig `PreviewRig` -50), wearing rows, tabs Cases (odds, Open -> `Reveal` strip of 44 tiles eased 5 s onto the
  server's roll, Wear it / Open another / Done) and one per kind (owned bright, unowned dimmed). Earned Gears: Announce
  after a match, appended to the skills message. Tests `Tools/AgentTesting/lock.sh` (`cs/_locker.cs`: page / tab / open /
  wear / state / shot / closedialogs / close), `cs/_trailinfo.cs`, `cs/_simgo.cs` (start/stop Simulate), `t_gamectl.cs`
  sticks. Not tested: two copies seeing each other's cosmetics, Gears from a real match.

- Build 146 (the owner's asks, NOT released): the shop and the case opening redone, three new kinds. `Cosmetics.Kind` adds
  Neon (an additive fresnel overlay of every non-fastener part, `Shaders/Neon.shader` via `NeonFor`), Finish (a patterned
  overlay on POLY pieces, else plates: `Shaders/Finish.shader`, patterns 0-9 in inches, `FinishFor`/`FitFinish`) and Plate
  (`Online/NamePlate.Make`: your name on both faces of each LicensePlate, else a floating banner); overlays re-draw the
  part's mesh with polygon offset and follow it (sim-aware) in `CosmeticRig`. 59 items. Cases (`Case.odds`, `art`, `tier`):
  tiered Bronze/Silver/Gold/Diamond 100/250/600/1500 (odds 60/25/10/4/1, 30/40/20/8/2, 0/30/45/20/5, 0/0/40/45/15) and
  themed hat/neon/finish/plate 150; Locker.js rolls by the case's odds (an empty rarity falls back down, then up), published
  v2. `Online/LockerOpening.cs`: the `Reveal` coroutine (crate drop, charge, burst, a 50-tile strip, landing, result card;
  skippable), `CaseFx` textures, `CaseArt.Crate` (512 px renders of a crate: panels, gold caps/feet/latch, glowing seam,
  emblem; body and lid apart for the burst). `Online/LockerShop.cs`: the Shop tab over the whole page (`GearsChip`, pill
  `TabBar` with owned counts, featured hero = `Cases[DayOfYear % 8]`, card rows, `ShopMotion` rays/bob/sweep, `ShopCard`
  hover). `Thumbnails.RenderView(..., size)`. Sounds `CaseCharge/CaseBurst/CaseJackpot`. Tests: `lock.sh` (`cs/_locker.cs`
  adds tab neon|finish|plate, fake CASE ITEM [dup], record NAME SECS, frame, done, scroll N), `cs/_closelaunch.cs` (the
  home menu covers the Multiplayer screen in screenshots), `cs/_lockercheck.cs` (ids, odds per case), `cs/_cosmats.cs`.
  Preview video and stills: C:/Dev/ProtobotRebuiltV2/Video/out ("Shop and case opening (build 146).mp4").

- Build 147 (the owner's asks, NOT released; first step of skins/charms/crates): selecting a part outlines it in the strong
  blue (OutlineSettings color 0) and what it's grouped with in the lighter blue (color 1) (`GroupOutlineSelectionResponse`;
  the scene's Primary Selection Manager had no outline of its own for the part). `V2 Interface/PartProperties` (self-made,
  bottom right while one part is selected in the Transform tool, not while placing/simulating/in a game/history): name,
  kind, weight, size, its areas (materials, same ones merged: where colors and skins will go), and its actions =
  `PartMenu.OptionsFor(saved, point)` (the right-click menu's list, shared); × hides it until another part is selected;
  `PartProperties.BottomInset` pushes the parts panel's bottom up. The Paint (color) tool is off the rail (its old key lands
  on Transform): the owner wants colors to come from cases (plain colors in bulk, patterns = the finishes) and applied in
  the properties panel per area; not built yet. Test `cs/_selpart.cs` (Temp/selpart.txt: id prefix or "none").

- Build 148 (skins and crates, NOT released): `Online/PartSkins` (self-made): a part's skins are its "skins:" token (area
  index, item id, original material per slot); `Apply/Remove(part, areas, skin)` (one undo step, refused when none are
  left), `Used(id)`/`Left(id)` = `Cosmetics.CountOf` - parts wearing it; `LateUpdate` re-applies on token changes (plain
  colors on a Lit copy, patterns through `Shaders/Finish.shader` with bounds set per material; it now casts shadows).
  Skins = `Kind.Finish` items (`Cosmetics.IsSkin`; plain colors "color.*", `IsPlainColor`); counts in Locker.js's
  locker.counts (`Cosmetics.Counts`, PlayerPrefs `V2.Cosmetics.Counts`), a skin rolled again adds to its count (no refund).
  `PartProperties.SkinTray` (an area's Change: owned skins with counts, This area / All N areas, Take off, Open the Shop).
  Cases add "color" (60, 80/20 common/rare) and crates (`Case.slotKinds/slotOdds`, `IsCrate`): "pit" 350 (color, color,
  skin, any) and "champion" 1100 (6 slots); Locker.js v3 answers `items` (one per slot) and `counts`. `LockerOpening.Reveal`:
  a crate deals face-down cards and turns them over best last (same skin merged into one card), a skin shows "+N";
  `LockerShop` has a Crates row (badge "N ITEMS", odds bar = the best slot's). Finishes no longer draw on the robot from
  the loadout (`CosmeticRig`). Tests `cs/_skin.cs`, `_skinsave.cs`, `_lockercheck.cs`, `lock.sh "fake CRATE ID ID ..."`.
- Build 149 (colorful menus, NOT released): `V2 Interface/Chunky` (`Make`: a face Image over a darker "Lip" that it sinks onto
  while pressed, `ChunkyPress`; `Nav`: a menu row with a colored icon tile, filled when chosen; `StyleOf(label)` = each page's
  color and icon on every screen; white 64 px glyphs from inside distances: Trophy, Calendar, Person, Chest, Back, Robot,
  Picture, Gear, plus LaunchRestyle's now-internal Play/People/Replay/Chat). Used by `OnlineWindow.NavButton`,
  `PageStyle.NavButton`, the shop's `OpenButton` (green, returns its holder), the case opening's buttons, the room's
  Ready/Start and the Play page's Set up the field. `LaunchRestyle.Tile`: the home menu rows' icons on colored tiles.
  Headings 34 bold. `lock.sh "show PAGE"` (OnlineScreen.Page) for screenshots.
- Build 150 (the owner's asks, NOT released): charms (`Online/PartCharms`: token "charms" = "id@x,y,z|..." in the part's
  frame, 3 per build (`MaxPerBuild`), each owned charm once; `BeginPlacing(item)` = a see-through ghost following
  `Under(screen)` (top-face hits move out to the part's nearest side, `HangPoint`), click hangs (one undo step,
  `CharmElement`), Esc/right-click cancels; drawn swinging (verlet pendulum); procedural `Model(item)`; `Cosmetics.Kind.Charm`,
  8 items, case "charm" 150; Locker.js v4). Parts list Hardware > Charms (`PartsCatalog`, action "charm:<id>",
  `StrandIcons.For` = the Locker picture; the family row uses its first charm's). Home menu rows are whole colored
  buttons (`LaunchRestyle.Tile`: "Row Fill" face + lip behind each row, white bold text, the icon on a lighter square).
  `PartProperties` redone: hero card (`Portrait`: a render of the part's current renderers in its own frame, cached by
  materials/meshes; glow of its main color; chips), tabs Style / Actions (PlayerPrefs `V2.Props.Tab`): Style = area
  swatches + palette (Original first, colors, patterns, counts) + charms tiles; Actions = `Chunky.Nav` tiles with
  `Icons.For(label)` glyphs. Tests `cs/_charm.cs` (own / hang / place / stop / catalog / cam), `_charmunder.cs`,
  `_proptab.cs` (Temp/proptab.txt 0|1), `_selpart.cs`, `lock.sh "shot NAME"`.

- Build 151 (the owner's review of 150, NOT released): `PartProperties` palette tiles are renders of the part wearing the
  skin (`Portrait(part, slots, item, original, size)`, `PartSkins.MaterialFor` = the material a skin puts on an area,
  also used by `PartSkins.Show`; made a few a frame in LateUpdate from `pending`, cached by `PortraitKey`); Actions: the
  cartridge options become one button stepping `MotorDrive.Cartridges`, at most 4 big buttons, `Secondary` words fold
  under More. Home rows' icon tiles fit inside the face (`LaunchRestyle.Tile`). `CosmeticRig.Drawable` takes disabled
  renderers while simulating (neon drew nothing in Simulate). Pictures: `cs/_dressup.cs` (skins + 3 charms on the open
  build), `_overlays.cs`, `_notnow.cs`, `_homerow.cs`.

- Build 152 (NOT released): the owner wanted the original home menu back: `LaunchRestyle.Tile`/`TileColors` (builds 149-151's
  colored rows and icon tiles) removed; the rows are the original's again.

- Build 153 (NOT released): the Locker's item tabs show `LockerPage.NoRobotCard` over the empty stand when no build is
  open (Open a robot… = `ChooseRobot`, Use the sample robot = `UseSample`; `WatchLockerRobot` rebuilds the page once a
  part loads). Name plates are 3D (`NamePlate.Make`: one mesh, sub-mesh 0 the face finish, 1 the edge; `ShapeOf(id, w, h)`
  per style: outline, raised rim, bolts, text box; `Depth` 0.03 slab, text `Lift` 0.012; Earcut caps, mitred `Inset`).

- Build 154 (NOT released): on license plates a plate style replaces the plate: `CosmeticRig.PlateOn` makes both panels
  the plate's full size, `depth` = half its thickness + 0.03 (`NamePlate.Make(..., depth)`), and the plate's own renderers
  go ShadowsOnly (still "enabled" for the overlay check; their sim copies via `Sandbox.CopiesOf`), put back by `Restore`
  (run at once in Clear/ClearAll: Destroy waits for the frame's end). Plate text uses `Theme.Bold` and its shared
  material (an outline's material copy kept a stale dynamic atlas: stray glyphs), and plate materials set
  `_OffsetFactor/_OffsetUnits` 0 (Finish.shader's polygon offset, for overlays, pulled the face over the text at an
  angle). Pictures: `cs/_platepics.cs` (Temp/platepics.txt setup SAMPLE / plates / style ID|none / render NAME YAW PITCH
  DIST [W H] [robot]: renders the main camera to Temp/NAME.png, no screen needed).

- Build 155 (NOT released): skins Zebra (Epic) and Tiger (Rare) = Finish.shader pattern 10 (animal stripes); Gears
  farming cap: `RecordMatch.js` (v6) takes `others` (the other players' ids, sent by `Accounts.RecordMatch` from
  `MatchSessions.Current`) and pays a group of the same players `REPEAT_CAP` 3 times a day (locker.met {day, groups});
  the answer's `gears.repeat` makes `Cosmetics.Earned` say so. Events' Gears: `Events.js` (v4) `EventGearsOf` in Finish
  (4+ players: 300 / 150 / 50 to everyone who played a non-bye match, `ev.gears`), paid once by `AddChampion` ->
  `PayEventGears`; `EventPages.YourPart` shows "You earned N Gears". Locker.js v5. Tests: offline with a fake Cloud Save
  (node, see the build 155 notes in Docs/Arena plan.md), live with the test app `-batchmode -nographics -profile NAME
  -age-test adult -recordtest ID` (now sends others "testotherA,testotherB": the 4th run pays 0, repeat true);
  `cs/_skinpics.cs` (a skin on the open build's metal for pictures, no counts used).

- Build 156 (NOT released): playtime Gears (`Presence.js` param `gears` "1" from `Presence.Beat`: 5 per 5 minutes of
  heartbeat time, `PLAY_DAY_CAP` 60 a day, protected "playtime" {day, seconds, paid}; old apps without the param get
  none), bot matches (`Accounts.RecordMatch(..., bots: true)` -> RecordMatch.js `bots` "1": `BOT_SHARE` 0.4 of a match's
  Gears, one a minute, no stats), Gears writes use Cloud Save writeLock and retry on 409/412 (`earnGears` /
  `earnGearsOnce`, Locker.js `read` keeps `lock`; a failed read used to write a blank locker). Ranked, built and hidden
  (`Online/Ranked.cs` `Enabled` false, RecordMatch.js `RANKED_OPEN` false; design in `Docs/Arena plan.md` section 7):
  tiers Iron..Grandmaster x 3 divisions + Champion, `Ranked.Icon` / `Beside` (player property "rank" beside names in the
  room, Players window, lobby, own Profile name), MMR + rank points + placements in protected "rank", `RankStep`
  exported for node tests. Icon sheet: `cs/_rankicons.cs` (Temp/rankicons.png, works in Edit mode).
- Build 157 (NOT released, the owner: builders should get a taste of crates): playtime Gears 10 per 5 minutes, 120 a day
  (Presence.js `PLAY_GEARS`/`PLAY_DAY_CAP`), Workbench crate "workbench" 120 Gears (color, color, skin; Locker.js and
  `Cosmetics.Cases`): an hour a day opens one. `Cosmetics.In(crate)` = the union of its slots' items (counts/previews).
- Build 158 (NOT released): home menu (the owner's layout, `LaunchRestyle.Arrange`): Play (the Create New row relabelled:
  closes the menu into build mode), Open file, Multiplayer, Inventory / Shop (`OnlineWindow.OpenLocker(shop)`,
  `OnlineScreen.SetLockerTab`); Play game hidden, Watch a replay removed (GameUi no longer makes it); Report a bug /
  Patch notes / Credits in "Corner Links" (screen bottom right, shown with the menu); Join the Discord is the window's
  sibling kept under its bottom edge (`PlaceDiscord`: the window masks its children); recent builds come up under the
  last row. Dev badge "dev" (`Badges.Dev`, orange chip): Badges.js gives it to Cloud Save private custom
  "secrets"/"devAccounts" (player ids, commas; set to the owner's account "cranez"); Locker.js tops those players'
  Gears up to `DEV_GEARS` 1,000,000 on every read/open. Find an account's id: `cs/_findacct.cs` (Temp/findacct_q.txt).

- Build 159 (NOT released, the owner's list): tooltips fit their words (`Tooltip`: title no wrap, key chip hidden without
  a shortcut, width up to 420). Custom parts carry `CustomPartData.origin` ("" made here / "build" / "cad" / "others":
  `AddFromBuild(part, origin)`; CadImporter "cad", replays/online/Build together "others" never saved to the library);
  the parts list's Custom tab shows only `CustomParts.Listed` (218 CAD-test parts were moved to Recently deleted).
  Parts list category "Charms" (`PartsCatalog.Charms`: owned charms, a Shop tile (action "shop"), "Not yours yet";
  pills 5 a row, `V2.PartsCategory4`). Cups in games: a solid hull on `Sandbox.CupSolidLayer` 21 (touches only the robot)
  and the hollow wedges on `CupWallLayer` 22 (everything else); `Sandbox.ElementMask` = 18|21|22 for queries (a C-channel
  corner tunnelled through the thin wedges and the cup stayed stuck on the drivetrain). Test `Tools/AgentTesting/pinround.sh`
  (ROUTE env, `cs/_pinfix.cs`, `_pindiag.cs`).

- Build 160 (released 2026-12-06 with builds 142-159, "The Cosmetic update"): playtest fixes: the part panel's skin tiles
  were never made (TMP `outlineWidth` on a text just made threw: avoid it on new texts); `SceneBuild.GenerateBuild` looks
  at the build when the saved camera is far from every part (the demo robot sample's camera was 216" off); recent builds
  keep one spelling per file (`BuildsListUI.Same`); `BuildsManager.PathToFileName` splits on "/" too (the top bar showed
  whole paths, every path on a Mac); the Shop's Gears chip grows with the number. `CosmeticRig` anchors on the biggest part no
  shaft turns (`GearTrain` rotors not fixed to the frame): the Clawbot's hat followed its arm. Playtest helpers: `cs/_recent.cs`
  (click a recent build), `_btn.cs` (click any button by label), `_tile.cs` (parts list tile), `_grid.cs`, `_camstate.cs`,
  `_ptpath.cs` (points autosave at Temp/pt). Thumbnail per big release: `Release/Thumbnails/` (the owner's wish).

- Build 166 (NOT released, the owner's asks): the Color (Paint) tool is back on the rail (key 3; build 147 had taken it
  off): teams paint plain colors for free. The Color case now gives colors no paint can (`Cosmetics.IsColor` = "color."
  ids; `IsPlainColor` = those with pattern 0): metal flake (Finish.shader 11), pearl / chameleon color shift (12), brushed
  metal (13), candy (14), glitter (15); new skins Fire/Mint fade, Wood grain (16), Diamond plate (17), Two-tone (18). The
  old plain colors are `Item.retired` (owned ones still work; `Of` hides them from players with none; Locker.js `RETIRED`,
  v9). Charms are counted like skins (a duplicate adds one, Locker.js `SKIN_KINDS`); a build shows as many of each charm
  as its opener owns (`PartCharms.Allowance`: per part, which charms show, in uid order; other players' robots in an
  online match show theirs; hidden ones stay in the file and are dimmed in the part panel), `PartCharms.Left(id)`;
  the parts list's Charms tab lists only owned charms with "Own N · M left" and the Shop. Tools > Protobot > Players:
  Inventory on a row shows that player's Locker (Gears, items by kind with counts and rarity). Tests `cs/_skingrid.cs`
  (a plate per skin; render with `_r6.cs`), `_charmown.cs` (set/hang/state), `_invtest.cs` (player id / read),
  `_lockercheck.cs` (knows RETIRED).

- Build 167 (a player's six-bar lift, "it's at the end of its travel" on a second hand turn): the original's
  `StateSystem` says a state changed 0.25 s late (`WaitOnChangeState`), so `Dynamics.Version` (and `GearTrain.Current()`)
  kept the gear axles from before the last turn and a turn started right after was refused at every step. `Dynamics`
  now also counts `OnStateAdded/OnUndo/OnRedo` at once. `MotorRunner.Apply` splits a closed linkage's turn into steps of
  at most `MaxLoopStep` 2° (`ApplyStep`; a 30° jump could land the solve on another way to close the loop). Tests
  `cs/_bigstep.cs` (steps in one run on the 6b4b's lift shaft; Temp/bigstep.txt, Temp/bigtag.txt dumps the loops),
  `_rotparts.cs`, `_rotline.cs` (each driven body's pins off its rotor's line).

- Build 168 (a player's ask, GitHub #17, NOT released): Settings > Preferences > Quick screws (C): which screw C/Shift+C uses
  (`QuickPlace.ScrewStyle`: Button head SCRW / Flat head FSTN-FH* / Nylon FSTN-NY*, PlayerPrefs `V2.Quick.ScrewStyle`) and nut
  (`QuickPlace.Nuts`/`NutChoice`: NUT Keps/Lock/Hex/Low Profile/Low Profile Nylock, FSTN TNL/NYN/ALN, `V2.Quick.Nut`); the nut's
  thickness is read once from a made copy (`NutSpan`) and it sits flush on the last part; CAD import (`made`) keeps keps +
  button head. The bug watcher's `claude -p` hit the account's weekly limit 2026-12-07 (triage fails at once): file by hand
  with `bugs.py fetch/issue/skip` until it resets.

- Build 169 (the owner's asks + GitHub #18-#20, NOT released):
  - Round inserts (`Motion/Inserts`, token "insert:round", right-click / part panel Actions "Round insert (spins on the
    shaft)"): a wheel/gear/sprocket with one isn't locked to its shaft in `GearTrain.Fill` (`freeOnShaft`); it's a rotor of
    its own on the shaft's line whose bearing is the shaft (an idler gear); `HoleInsert` shows the round adapter.
    `Linkage.TokenElement` is internal now. 6-motor drive: a motor's 36T made round leaves the motor alone (system 1 rotor)
    and the idler keeps the side's 6-rotor train; undo restores.
  - Imports (`ImportDialog`): a new import scans for holes at once and every hole found is a hole (`scannedOnce`; up to
    150k triangles); a player expected them selected.
  - Shift+click (`Tools/MultiSelect`, `SelectionManager.Intercept`): with a part selected, Shift+click adds/removes parts;
    `Picked(main)` = exactly those parts (not their groups) for the Transform gizmo (`TransformGizmo` centre,
    `MovementManager.GetMovingConnectedObjs`), Ctrl+C (`PartClipboard.Copy`) and Delete (`ObjectDeletor` ->
    `DeleteAll`, one undo step); a plain click clears. The original's `MultiSelector`/`MultiSelection` (pivot) is unused.
  - Rules (`Builds/RuleSet`: V5RC / Free build, PlayerPrefs `V2.Rules`, Settings > Preferences > Rules, Inspect tab):
    free build = no Inspection rows (chip hidden), no plastic limits (`SheetUsage.Layout`), plastic up to 1/4"
    (`PolyPart.Thicknesses`). Nothing was ever refused by the V5RC rules; they only warn.
  - Build on a field (`Game/BuildField`, View > Field: None / each `GameDefinition`; PlayerPrefs `V2.BuildField`): the light
    field round the build (`Place`: the clear spot nearest the field's middle for the build's footprint: field colliders on
    layer 19 by CheckBox, pieces by name; "Move the field to the robot"), grid hidden; Simulate (`Sandbox.Begin` ->
    `BeforeSimulate`: FloorHeight 0, BuildEnvironment = the field's MakePieces / MakeHighStakesPieces; `AfterSimulate` in
    Stop) runs on it with live pieces (6-motor drive on Override: 77 pieces, robot settles). Hidden in games/replays and
    Build together.
  - Testing: Play doesn't tick with Unity in the background here (frame stays 1): step with `Playtest.Frames(30)` (7 x 30
    for a sample's screws to connect). Fake Shift with `InputSystem.QueueStateEvent(kb, new KeyboardState(Key.LeftShift))`
    + `InputSystem.Update()`.

- Build 170 (the owner's list, NOT released):
  - Gears only for accounts: Cloud Code `IsAccount(context)` (player-auth `GET /v1/users/{id}` with the player's own token:
    an account has `usernamepassword` or an external id) in RecordMatch.js, SubmitSkillsRun.js, Presence.js (playtime);
    a guest gets `gears: { earned: 0, guest: true }` (`Cosmetics.Earned` says to make an account); Locker.js refuses
    "open" for guests (not dev accounts); Events.js pays only players whose usage record says account. The Shop for a
    guest (`LockerShop.GuestBanner`): greyed out under a banner, Make an account -> Profile. Live test: an anonymous
    guest made by REST (player-auth `/v1/authentication/anonymous`, then cloud-code `/v1/projects/{p}/scripts/NAME`).
  - `V2 Interface/ContextKeys`: bottom-left list of the keys that work now (placing / over a hole: C with the screw and
    nut chips (Popup), Shift+C, F, E / over a screw / a port / part selected / nothing); holds still while the mouse is
    on it; Settings > Preferences > General > Key hints (`V2.KeyHints`). `QuickPlace.Target()/Holding()`.
  - Preferences: tabs General / Building (rules, quick screws, snapping) / Camera / Parts list / Online (Discord); only
    the value box takes the wheel (rows scroll the list), a scrollbar (`MakeScrollbar`).
  - Shift+hover flicker: `SelectionManager.Intercept` (MultiSelect) only for "Primary Selection Manager" (the hover
    managers call SetCurrent too: parts were added/removed every frame, ticking).
  - Paste (`PartClipboard.Apply`): a skin comes along only while `PartSkins.Left` has a copy (counted per paste),
    else those areas get their original color. Retired plain color skins no longer listed anywhere (`Cosmetics.Of`,
    part panel). Part panel skin tiles zoom by the part's shape (`PartProperties.ZoomFor`: second size / longest x 1.8).
  - Flat head and nylon screws (FSTN-FH/NY) snap into holes (`ScrewPlaceDisplacement`, `FullId`: from the parts list
    objectId is only the type "FSTN"); a flat head sinks until its 82° cone meets the hole (`FlatHeadSink`, 0.009" in a
    0.18" square hole).
  - Undo icon mirrored (the sprite turns clockwise; the original turned its Undo round), Help > "Protobot V2 on GitHub",
    KeyHint card sized from its column (a ContentSizeFitter took the rounded Image's 66 px), view cube moves right when
    the parts panel is hidden (Code, Simulate) and left of the folded tab, which is now at the top right; fold button filled.

- Build 171 (NOT released, the owner's Notebook report): `StandIns.Dispose` deactivates its holder before Destroy (Destroy
  waits for the frame's end: leaving the Exploded view left its copies in for a frame and the drawings rendered them over
  the real parts; the exploded trace lines too). Instructions with moves left out show each part where it ended up (its
  last entry in force), not where it was first dropped (`StandIns.Steps`). Notebook tabs keep their own angle, flat,
  background and whole robot / chosen parts (`NotebookPage.SaveTab/LoadTab`, PlayerPrefs `V2.Notebook.<Section>.Angle|
  Flat|Background|Chosen`; the camera as turned by hand kept while the page is open; the chosen list is shared);
  Exploded view and Build instructions have Angle/Background rows (`ViewOptions`, `AfterViewChange`).

- Build 172 (GitHub #21-#24, released 2026-12-08 as v2.0.0-beta.2.172, Windows + Mac): the saw keeps a hole the cut goes through (`PartCutting.Cut`: only holes wholly
  past the plane go; a lift gear sawn in half through its middle lost its square hole and fell off its shaft, #21; test
  `cutlift.sh "GEAR-High_Strength-84T"`, `cs/_cutlift.cs`, `_cutgear.cs`). OBJ export colors are what the app shows
  (`ModelExport.WriteObj`: the diffuse part of metal materials, doubled, gamma to linear, Pr from smoothness: aluminum
  was 0.9 white in Blender, #22; `cs/_objexp.cs`). Paint tool "This part / Every one alike" (`PaintTool.PaintAlike`,
  PlayerPrefs `V2.PaintAllAlike`: metal = metallic 0.754 materials, polycarbonate = POLY- parts, else that exact color;
  one undo step, #23; `cs/_paintall.cs`). Drawing on plastic pieces (#24): Make piece > Drawing "Draw on it" = the
  editor's `Stage.Draw` (`SheetEditor.Paint.cs`: Marker / Line / Fill / Eraser, 4 sizes, 14 colors + More, Clear;
  Shift = straight marker line); strokes in `SketchData.strokes` (`DrawStroke`), so undo/redo and editing again keep
  them; `PieceDrawing` paints them on a grid of the piece's outline (48 px/in, at most 1024), bakes a PNG into
  `CustomPartData.drawing` over `drawRect` (piece's own x/z) when the piece is made, and every copy shows it through a
  child "Drawing" renderer (`Shaders/Drawing.shader` via `Resources/Polycarbonate/Drawing.mat`, made by
  `cs/_drawmat.cs`; top face, and the bottom on see-through plastic; `DrawingFollow` keeps its layer/mesh); exports skip
  it. Test `cs/_draw.cs` (open / strokes / press|move|release X Y = real mouse / tool / color / undo / create / place /
  info / reload / shot); test pieces land in the user's library: move them out after.

- Build 173 (a player's asks on Discord, NOT released): Hardware > Spacers > Nylon (3/8" OD) is VEX-CAD's 3/8" OD models
  for every length (the original's SPCR nylon spacers are modelled 1/2" across: as wide as the 1/2" OD ones; old builds
  keep SPCR; VEX-CAD's "5/16" OD" models also measure 0.375": `cs/_spacersize.cs`, `_spacersize2.cs`). Drill: a new hole
  anywhere on a part's face (`PartDrill.OnFace`, `PartDrilling.CanFaceDrill/FaceWall/FaceDrill`, state "fdrill:middle,
  axis,diameter;" in the part's space, a `DrilledHole` + HoleCollider; snapped in 1/16" steps from the nearest hole in
  that wall along its own axes, Shift free; refused over a hole; uniform-scale parts only). `Tools/SwingTool` (right-click
  a part > Swing onto a hole): the part turns about the one screw holding it to something else (`FindPivot`, else click
  it) until its hole at the clicked hole's distance from the screw lands on it (`PlanFor`: same-way holes, smallest
  turn); no hole that far: swings the nearest and draws the miss in red for 4 s. One undo step. Tests `cs/_swing.cs`
  (rig R GAP / screw / pivot / plan / apply / begin / mouse / click / gap), `cs/_facedrill.cs`.

- Build 174 (two #ideas posts, NOT released): #25 `Polycarbonate/CutFiles` (Plastic sheets window > Export for cutting…,
  Robot > Export plastic for cutting…): the build's pieces laid out as the sheets window shows them, one file a sheet (a
  piece too big for the sheet in its own), SVG (red 0.001" hairlines, width/height in in or mm) or DXF R12 (closed
  POLYLINEs on layer CUT, $INSUNITS); loops = the top face's edges only one top triangle has (`Loops`). #26 plastic pieces
  bend like plates (`PartBend.IsPlate` takes POLY-; the Bend tool's "Turn bend line" before any bend = state "baxis:N;",
  read by `Frame` and passed to `Bent`); exports and the sheet layout stay flat (CustomPartData's mesh). A bent piece's
  drawing (#24) is mapped by uv (= flat x, z) and drawn on a faces-only mesh (`DrawingFollow.FacesOf`: triangles by the
  winding of their flat x, z; `_Filtered`). Test `cs/_polybend.cs` (bend AT DEG [R] / turn / info / undo / export svg|dxf
  [mm]) after `_draw.cs` open/strokes/create/place.

- Build 175 (the user: the Bend tool was "confusing and messy", make it like professional CAD; NOT released):
  `Tools/BendTool` redone like a sheet-metal bend feature (SolidWorks Sketched Bend / Fusion Flange): hover a part = its
  bend line and "New bend: X from end A"; hovering a bend = "Edit bend N" (a click within 3/16" of a bend's zone edits
  it, nearest wins). Click opens a property panel on the left ("Bend Panel", OK / Cancel): Bend line (Position, From
  End A/B, Runs Across/Lengthwise for an unbent plate), Bend (Angle + 45/90/135/180, Direction on shafts, Flip), Radius
  (Inside + Tight/1x/2x/4x), Keeps still (Auto / End A / End B = `PartBend.MakePlan(part, cut, keep)` /
  `ChangeBends(..., keep)`), the part's bends (Edit / Delete), Aim at a point, Straighten all. In the view: A/B end
  tags (fixed / moves, the moving side orange), a yellow dimension to the bend line (click the value to type, drag the
  line's arrows), the angle as an arc from a dashed straight line with a handle (5° steps, Shift free; click the value
  to type), a green direction ring on shafts. Enter = OK, Esc closes a field / stops aiming / undoes a drag / cancels;
  deleting the bend being edited ends the edit. Selection is blocked while the tool is open (`ToolBlock`).
  `PartBend.Show`: a preview no longer frees the mesh the collider still uses (clicks fell through a part being bent).
  Test `cs/_bendui.cs` (Temp/bendui.txt: rig / cam X Y Z DIST [dx dy dz] / tool / hover PART S [down] / screen X Y
  [down] / button LABEL / nth N LABEL / field LABEL VALUE / key enter|esc / keyup / undo / redo / probe PART S / shot
  NAME / state).

- Build 176 (NOT released, the owner's theme request; mockups on the Design canvas
  https://claude.ai/artifact/8j5rjJXSDvJC4i5bBEVHdf, 34 boards): themes and a new base template. `Theme` colors are
  properties of `Theme.Current` (a `Palette`: window, panel, raised, field, hover, pressed, border, divider, accent,
  accentHover, accentSoft, accentText, onAccent, text, textDim, textFaint, danger, success, warning, light); built-in
  Default (the original greys/blues), Super dark, Light (`Theme.BuiltIn`); `Theme.Use(palette)` saves PlayerPrefs
  `V2.Theme`, repaints every canvas (`ThemeSwap.Repaint`: a color that matches an old token by RGB takes the new one,
  the nearest role by alpha wins, faint roles (< 0.5) only at their own alpha, faded copies keep their share; RawImages
  (part pictures, the view cube) and anything under a `ThemeKeep` are left alone) and raises `Theme.Changed`. Code
  that sets colors each frame reads the tokens itself. Settings > Appearance (`AppearancePage`: theme tiles with a mini
  picture; case themes will list there, owned only). Fonts: Inter (OFL, `Fonts/Inter`, SDF assets by Tools > Protobot >
  Make Theme Fonts, `Editor/ThemeAssets`), `Theme.SemiBold`. Icons: Lucide (ISC, `Resources/Icons/Lucide`, 64 px white
  PNGs, `Theme.Icon(name)`; "bend" is our own path in its style). Grid 4 px; radii 6 chips / 8 controls (`Theme.Radius`)
  / 12 panels / 16 windows. Tool rail: icon + name tiles (the Saw is "Cut", Paint "Color"), `ToolRail.Right` for things
  placed beside it. Top bar 48 px, Lucide undo/redo/settings; menus 32 px rows. Buttons: `colorMultiplier` 1 (was 1.5),
  hover lighter in dark themes and darker in light (`Ui.HoverMultiplier`). `Ui.Searchable(field, hint)`: search glass +
  hint. Preferences' old "Light mode" is "Light 3D view" (the 3D view only). Tests `Tools/AgentTesting/theme.sh`,
  `theme2.sh` (`cs/_theme.cs`: use ID / appearance [Section] / menu NAME / nointro / close; `cs/_shotstep.cs`).
  Still to do: the rest of the screens to the mockups (home menu, multiplayer, polycarbonate editor, simulate, code,
  play, notebook, dialogs), themes and profile pictures in cases (owned items only, no locked items shown).

- Builds 177-178 (the night of 2026-12-10, NOT released; the owner's "do the other screens"): the screens to the
  mockups, and themes / profile pictures / profile backgrounds as case items.
  - Cosmetics kinds Theme (`ThemeCatalog`: 15 case palettes, some animated through `Shaders/ThemeFx.shader`, 7 modes
    (aurora, synthwave, stars, embers, circuit, prism, pulse); `ThemeFx.Background/Edge/Custom`), Avatar (profile pictures,
    `AvatarView`, some animated) and Banner (profile backgrounds, `BannerView`). Settings > Appearance lists the 3 built-in
    themes and the case themes the player owns (never locked ones). Locker.js has theme.*/avatar.*/banner.* ids and the
    cases "theme" (200) and "profile" (120): NOT published (needs the owner's OK); `cs/_lockercheck.cs` passes.
    ThemeFx's word `line` was an HLSL reserved word (animated themes drew magenta): renamed `gridLine`.
  - `Online/LockerScreen.cs` (OnlineScreen partial): Shop and Inventory as sidebar modes of the Multiplayer screen
    (`ShopSection`, `InvSection`): shop hero + case cards (`CaseCard`, `Cell` = equal grid cells), the case window
    (`CaseDetail`: odds, items rarest first, owned ticks), Inventory = owned items only (+ built-in themes) with a detail
    panel (Use this theme / Wear / Put on a part / Hang it). The Profile page has a banner header (avatar, name, badges,
    "Change picture and background"). The case opening draws themes/pictures/backgrounds (`LockerPage.DrawnArt` +
    `ItemArt`), a theme gets "Use it now".
  - `PageStyle.Row` (nav rows with a Lucide icon square, shared by Play, Notebook and the Multiplayer screen),
    `PageStyle` colors from the theme; `Ui.Row/Column` reuse an existing layout group (GetOrAdd).
  - Play page (`PlayPage.ModePage`): robot card with a legal chip and facts, stat tiles, how the run goes, a settings
    card, Set up the field, recent runs. Simulate bar (`SimulateBar`: Stop, Lucide buttons, clock + state, camera
    segments). Devices port badges use Theme.Hover. Code window header (title + subtitle, Blocks/Examples, Insert
    devices, … More) and `CodeSurface` (the editor/output stay dark in every theme). Plastic editor chrome (title bar with
    back arrow and "<plastic> · <thickness>", toolbar in labelled groups, full-height side panel).
  - Game: the match HUD's score card is RED / clock + period chip / BLUE (skills: clock and score), what scores in a
    line under it; the setup panel (caps + "Set up your start", Alliance pills, labelled Spot/Facing rows, a tinted
    legal card, quiet More options link, Exit + Start match); menus have Lucide icons (`TopBar.MenuIcons`).
  - The score reveal's breakdown: two columns (what scored with a dot per kind / where with bars), a winner chip in
    online matches, the best line and the buttons in one row (`ScoreReveal.ShowBreakdown`).
  - Not done: Notebook to its mockup (it has the shared nav), part properties / right-click menu restyle.
  - Tests: `locker2.sh` (`cs/_locker2.cs`), `play.sh` (`cs/_play.cs`), `sim.sh`, `sheet.sh` (`cs/_sheet.cs`),
    `code.sh` (`cs/_code.cs`), `hud.sh` and `reveal.sh` (`cs/_game.cs`: open match|skills|prog / run / finish / reveal /
    exit / state), `themes.sh`; theme ids are "theme.<name>" (`cs/_theme.cs` "use NAME" takes either);
    `cs/_theme.cs` "own all" pretends to own every item in memory only.
  - Build 178: `Theme.Borrow(palette)` (using-block: reads another palette without saving or repainting); the part
    properties card is dark in every theme (built with Default's colors in light themes, rebuilt when the theme changes:
    `builtTheme`); `ThemeSwap` skips the transform/rotate/move gizmo canvases (`ToolCanvases`: they kept red/green/blue);
    `Popup.OpenMenu(anchor, title, subtitle, labels, icon, onSelect)` = a right-click menu (header, Lucide icon per item,
    "Delete…" in red, kept on screen), used by `PartMenu` (`MenuIcon` maps actions to icons). Tests `cs/_ctx.cs`
    (Temp/ctx.txt: id prefix | close), `night10.sh`, `night11.sh` (Settings sections per theme), `opening.sh` (fake theme
    and picture openings), `nbshots.sh SECTIONS THEMES`.
    Notebook > Build instructions shows the page as it prints (Design/mockups/Notebook.png): ‹ Page N of M › on top, a
    white paper (ThemeKeep) with "Step N", the picture, "Parts for this step" rows (×count) and a footer; the options
    column no longer lists the page's parts (build 179).
  - Build 179: the feedback toast is dark in every theme (`Interface` paints the original's FeedbackDisplay and gives it
    ThemeKeep: the repaint made it a light card with white words); test `dlg.sh THEMES` (`cs/_dlg.cs`: save / say TEXT /
    close).
  - Build 180: Save a version dialog as Design/mockups/Dialogs.png (Name label, accent-outlined field, hint under it).
  - Build 181 (no cut-off text): `Ui.Fit(smallest)` = a one-line text shrinks to fit before "…" (Devices tiles and dashboard
    tiles, setting values in Preferences/Graphics, Shop/Inventory/case captions, Play page lines, part panel area names);
    top-bar menus and `Popup.OpenMenu` are as wide as their longest item (up to 520); shorter words where a line didn't fit
    (setup panel, Inspect tab, key clash = "Same key as another" with the other action in its tip). Tests:
    `Tools/AgentTesting/cliptour.sh` opens every screen and lists cut-off text (`cs/_clips.cs`, Temp/clips.txt; single
    glyph buttons and auto-sized texts are not counted), `showall.sh` takes a picture of every screen (Assets/Screenshots
    all_NN_*.png).
  - Build 182 = v2.0 Beta 3 (Locker.js v11 published 2026-12-11):
    more case items: 10 skins (Finish.shader patterns 19-28: checker, snakeskin, topographic, circuit (animated), dots,
    aurora (animated), tie-dye, digital camo, electric (animated), damascus), 7 special colors, 6 charms (donut, battery,
    cup, bulb, rocket, gold star: `PartCharms.Model`), 14 themes (`ThemeCatalog`; ThemeFx.shader modes 7 code rain, 8 city
    lights, 9 snow, 10 plasma, `_Vignette`), 8 profile pictures, 6 profile backgrounds (190 items). Stat trackers (like
    CS2's StatTrak): a charm rolled from a case is a tracker 1 time in 10 (Locker.js `TRACKER_CHANCE`), with one random
    stat (`Cosmetics.TrackerStats`: points, matches, wins, skills runs, inches driven, parts placed); `locker.trackers`
    [{id, charm, stat, n}], `Cosmetics.Trackers`; hung as spot "charm.id~trackerId@x,y,z" (one copy, `PartCharms.Allowance`
    counts plain copies as count - trackers), an orange number tag beside the charm (`PartCharms.Tag`). Counting:
    `Online/StatTrackers` (parts on `Placement.Placed`, inches = the tracker's part `Sandbox.SimPoint` while simulating,
    games from `SkillsGame.Finish` -> `GameFinished`), pending in PlayerPrefs `V2.Cosmetics.TrackPending`, sent every 60 s
    to Locker.js action "track" (`adds`, capped per call `TRACK_CALL` and per day `TRACK_DAY`). Shown in the parts list's
    Charms tab, the part panel, the Inventory's detail rows and the case opening ("STAT TRACKER" badge).
    `V2 Interface/BuildFx`: an animated case theme also moves round the edges of the build view (Settings > Appearance
    switch, PlayerPrefs `V2.Theme.BuildFx`; not in games, replays or hosted sims; `ThemeFx.Frame`). Notebook redone to
    Design/mockups/Notebook.png (`NotebookPage.Studio.cs`): sections down the left, the stage in the middle (dotted, a
    toolbar: zoom/fit or page arrows, a hint under it), settings on the right (title, line, groups with rules, the main
    button wide at the bottom, `Primary`/`Secondary`); rebuilt on `Theme.Changed` (`ClearPanels` keeps the stand-ins).
    Tests `cs/_b182.cs` (skins / charms IDS / tracker STAT N / add STAT N / state / clear), `lock.sh "fake charm ID
    track:STAT"`, `nbshots.sh SECTIONS THEMES`, `cs/_shadercheck.cs`. Pictures: Design/In-app pictures (build 182).

- Build 183 (the user's list after Beta 3, released with build 187):
  - Scrolling: `Ui.Image` takes no clicks by default, so a ScrollRect on one only scrolled over children that did (the patch
    notes, Terms, Privacy and Credits didn't scroll at all). `ScrollRect.CatchScroll()` (Ui) makes the scroll area's own
    graphic take the mouse (or adds a clear Image); added after every `AddComponent<ScrollRect>()` (34). Test `cs/_b183.cs`
    (doc notes|terms|privacy|credits / scroll N: sends a wheel event where the mouse would be, says what took it).
  - Profile backgrounds are made at the shape they're shown at (`ProfileArt.Banner(item, aspect)`, `BannerView.Fit` on
    resize): a 256 x 96 picture was stretched across the wide profile header. Test `cs/_bannertest.cs` (wear ID / restore:
    keeps the player's real loadout in Temp/loadout_keep.txt).
  - The original's pop-ups (`ClassicRestyle`: the unsaved-changes question) stay in the Default theme's colors in every
    theme (`ThemeKeep`, `Theme.Borrow(Default)`): in light themes their white words and icons sat on light panels.
  - Plate and plastic bend lines at any angle (`PartBend` "bline:deg;" = `LineAngle`/`SetLineAngle`/`LineTurn`: the bend
    frame turned about the thin side; `Frame`/`Thickness`/`Width`/`PlateToward` use the turned bounds (`FrameBounds`),
    `Bent(..., turn)` bends a turned copy of the mesh and turns it back, `Carry(..., line)` takes frame points and gives
    part-space results, `DirectionsOn(part, toward)` for the tool). Bend panel: Line angle field + Across/45°/Along/-45°
    (before a plate's first bend; replaces Across/Lengthwise). Tests `cs/_linebend.cs` (make / bend LINE AT DEG N / cam /
    info), `cs/_bendline.cs` (the panel).
  - Friends (`Assets/Protobot/Cloud/Friends.js`, published v1; `Online/Friends.cs`, `Online/OnlineFriends.cs`): private
    custom data "friends" (a record per player: name, picture, background, account, friends, incoming, outgoing, blocked,
    inbox of invites / "wants to play", room code), "waiting" (the waiting list, 120 s after the last refresh),
    "usernames" (u_<lowercase username> -> id, 13+ accounts only). Actions me / request (to or user) / accept / decline /
    cancel / remove / block / unblock / invite (to, code, roomname) / play (tells friends online, once in 5 min) / profile
    (to: name, picture, background, badges, protected stats unless hidden, relation). The player's details go as one JSON
    parameter `me` (Cloud Code takes at most 10). Friends need an account; the waiting list and profiles don't. The app
    asks every 20 s while the Multiplayer screen is open / in a room / waiting, else 60 s; invites and "wants to play" are
    Notices cards (Join = `OnlineWindow.JoinRoom(code)`), a new player on the waiting list gives a card to players waiting,
    with "Tell me" on (`Friends.TellMe`) or their friends (90 s apart). Screens: Multiplayer > Friends (add by username,
    requests, friends with status / Join / Invite / •••, sent, blocked), `Page.Player` (a profile: banner, picture, badges,
    status, Add friend / Accept / Invite / Join / Remove / Block, 10 stat tiles; from a room seat's •••, the friends list,
    leaderboard names, Profile > See my profile as others do), the Play online page's "Looking to play" strip (join/leave
    the list, Tell my friends, Tell me). Profile switch "Show my match stats on my profile" (`Friends.HideStats`).
    DeleteMyData.js (v5) deletes the friends record, waiting entry and username. PRIVACY.md "Friends and profiles".
    Tests: offline `node Tools/AgentTesting/friends/friends_offline_test.js <full path to Friends.js>` (a fake Cloud Save: 24 checks), live with throwaway
    accounts made and deleted by REST (`python -I Tools/AgentTesting/friends/friends_live_test.py`: player-auth sign-up, cloud-code scripts/Friends, DeleteMyData, DELETE /v1/users/id),
    `cs/_friends.cs` (open / page NAME / me / card invite|play / state / close). Not tried with two real copies yet.

- Build 184 (asks from the Discord #general chat, released with build 187; tbuz's spacer size, swing onto a hole and drilling C-channels
  were already in Beta 3, builds 173):
  - Typed rotation (Transform tool options: Rotate [angle] X / Y / Z, PlayerPrefs `V2.Transform.TurnBy`): `ArrowNudge.TurnBy(
    axis, degrees)` turns what the tool holds about the gizmo's axis (its frame) round its point, one undo step; Shift+click
    turns the other way (`ShiftFlip`). Turn snap presets start at 0.5°.
  - Plastic editor Circle tool: Radius / Diameter in the panel (`circleRadius`, 0 = drawn with the mouse); each click puts a
    circle that size with a Diameter dimension holding it (`PlaceSizedCircle`), previewed at the mouse.
  - `Tools/FlushTool` (right-click a part > Put flush against…): click a face of the part, then a face of another part or the
    floor (y = 0 plane); the part's group (or Shift+click picks) turns the least to face it and slides square to it (Shift:
    point on point too), one undo step; grounded parts refuse. `FlushTool.Plan(a, na, b, nb, exact)`.
  - Plastic editor guide: title bar's book icon -> `LegalDocs.OpenGuide(title, name)` = `Resources/Guides/Plastic.txt`
    (PatchNotes.Rich markdown: "# " headings, "- " bullets, **bold**). Keep it in step with the editor's tools.
  - Screw-joint wheels (a player: "don't work"): the 6-motor drive's wheels on screw axles are in their motors' systems with
    and without "joint:1" on the axle screws (`cs/_screwjoint.cs` check / joint / unjoint); their file is needed.
  - Tests `cs/_b184.cs` (rig / select A|B / turn AXIS DEG / flush / floor / undo / circle R / state), `cs/_guide.cs`
    (open / close), `cs/_b183.cs` "scroll N" (N notches down).

- Build 185 (the user's ask, released with build 187): typing a size while drawing in the plastic editor
  (`Polycarbonate/SheetEditor.Typed.cs`, as Fusion/Onshape): with a shape started, a typed digit opens a box by the mouse
  (characters from every keyboard's onTextInput, so a demo's virtual keyboard works); lines Length + Tab Angle (degrees
  from +x; 0/90/180 add horizontal/vertical), rectangles Width/Height, 3-point rectangle and slot length then width,
  circle diameter, arc radius, polygon across corners; an empty field follows the mouse; Enter or a click places it
  (`TypedSnap` = the point the click goes to, `CommitTyped`; lines are made directly), Backspace, Esc back to the mouse;
  each typed size becomes a dimension on the matching new entity (`AddTypedDimensions`). The editor's own keys wait
  while the box is open. `SheetEditor.SketchToScreen`, `TypedState()`; DemoPlayer targets `sketch:x,y` and `do part ID
  X Y Z [RX RY RZ] [NAME]`. Feature videos: `Tools/Video/features/*.demo`, `Tools/AgentTesting/features.sh [compile]
  [NAMES]` -> C:/Dev/ProtobotRebuiltV2/Video/features. Test `cs/_sk185.cs` (open / where X,Y / state / close).

- Build 186 (the user's asks after seeing the build 184 videos, released with build 187): the typed angle is on screen, not in the
  Transform options (the Rotate row is gone): while a rotate ring is held, Tab starts typing (`V2 Interface/TypeIn`: no
  text box, characters from every keyboard's onTextInput, shortcuts wait while `TypeIn.Active`), the part turns as it's
  typed (the way the mouse is turning; a minus the other way), Enter keeps the angle (`RotateRing.locked`) until the mouse
  lets go, Esc goes back to the mouse; the dial's label says so (`RingDial.Draw(..., label)`). Put flush moved into the
  Move tool (the right-click entry is gone): the flat face under the mouse is highlighted (`V2 Interface/FacePatch`: the
  triangles joined to the hit one in its plane, vertices welded, outline + see-through fill, cached per mesh), a click on
  it starts `FlushTool.Begin(part, point, normal, patch)` (the click uses the face found the frame before: the click's own
  frame selects the part first), the next face (or the floor) is where it goes; holes still grab the part
  (`Tools/MoveFaces`, its own object: MoveToolManager sits on the Move handles, switched off while nothing is selected).
  `ToolBlock.Blocked`, and its count resets each run (the editor keeps statics between Play sessions: a leftover count
  blocked things in the next). DemoPlayer targets `ring:X|Y|Z`, `local:ID,x,y,z`; `cs/_b186probe.cs` (PRE= for
  demo_run.sh) makes a demo's `probe` line report what the face picking sees. Videos `Tools/Video/features/186 *.demo`.

- Build 187 (the user's review of 186, released 2026-12-13 as v2.0.0-beta.3.187 with builds 183-186, Windows + Mac): pressing a rotate ring opens an angle box by the mouse at once (no
  Tab; `RingDial.Draw(..., boxed)` = a dark label inside an accent one, `RingDial.IsOn`); letting go stops the turning but
  the box stays (`RotateRing` `editing`/`held`, static `Open`; `ClickDragTool.KeepsMove` keeps the MovementManager's
  continuous move going between presses, so it's one undo step; `MovementManager.FinishNow` ends it, and OnFinishMoving
  records the parts the move started with); a number typed turns the part that far from where it was (sign as the dial
  shows it), pressing the ring again carries on from the angle it's at; Enter or a click anywhere else (not the box, a
  ring press closes another ring's box: `RotateRing.CloseOpen`) keeps it; Esc clears the typing, then puts it back;
  deselecting/switching tools keeps it (OnDisable). While it's open the parts' start pose is drawn as a faint contour
  (`V2 Interface/Ghost`: Capture meshes + matrices, drawn with the Neon overlay shader). Flush in the Move tool is a
  SolidWorks-style mate (`FlushTool`): no arrows, rings, lines or words (MoveFaces' hint gone): the first face blue, the
  face under the mouse green with a ghost of where the part would go; the second click mates it at once and a bar by the
  mouse ("Mate Bar": Keep ✓ = Enter or a click elsewhere, Flip = faces aligned instead of facing, Cancel ✗ = Esc); onto
  a part the clicked spot lands on the clicked spot (Shift: only square to it), onto the floor it only drops (Shift: point
  on point). Fixed: the part panel's skin palette threw "Can't add 'Image' to Grid View" since build 183's CatchScroll
  (`PartProperties` uses GetOrAdd). Videos `Tools/Video/features/187 *.demo`; test `Tools/AgentTesting/undo187.demo`
  (PRE=cs/_b187probe.cs: each probe appends every part's pose to Temp/probe187.txt).

- Build 188 (a Discord player's asks + GitHub #27, released 2026-12-13 without a ping):
  - Chain ties (#27, `Motion/Sandbox.ChainTies.cs`): a zip tie whose post is on a chain (`ZipTie.PostsNow` uses
    `Sandbox.ChainPoint` while running) ties its part to the chain: `TieToChain` gives the tied body a "line" joint to the
    chain's frame (free along the straight run nearest the tie, `ChainTiePlay` 0.1" across) and one coupling per tied
    body on the chain's rotor (GearLink style: locked along the run, re-anchored each step on the pitch line, slip fed
    back, `RunPerRadian` = the chain's travel per shaft radian at its sprocket); the tied body ignores the chain's
    sprockets; non-byJoint trains carry it as a slider. `MoveChainTies` sets the chain's drawn phase from the tie.
    `ChainTiesText()` for tests. The reporter's chain lift: 13.5" up and down with the chain, holds.
    Tests `cs/_b27e.cs` (start/power/stop), `_b27f.cs` (stage dy, ties drawn), `_b27g.cs`, `_trains2.cs`.
  - Strung cascades (`Sandbox.Interlocks.cs`): two parallel C-channels on different bodies that sit side by side
    (one cuts into the other's section, the other within `StrungGap` 0.6") get a slide joint when a string runs straight
    between them (consecutive `StringLine` posts on the two bodies) and nothing else joins them (`Joined`); interlocked
    pairs as before. `StrungOnly` (tests) ignores the interlock rule. THE robot (cascade rigged) 1:2:3 the same both ways;
    rig `cs/_strungrig.cs` (three channels 0.1" apart, screws as posts: build/strings/sim/push/read/stop).
  - RECF Pinnacle (2026-27, `GameDefinition.Pinnacle`, asset `Resources/Games/Pinnacle 2026-27.asset`, program "RECF",
    Override's prefabs; `GameDefinitionBuilder.Make(..., program, model)`; order 1, High Stakes 2; `Current` skips it):
    `GameField.Pinnacle.cs` `ArrangePinnacle` (before Read): Override's Goals moved (red (-23.5,-47.1) -> (-47.1,23.5),
    blue (23.5,47.1) -> (47.1,-23.5), neutral (∓23.5,±47.1) -> (0,±47.1)) in display and collision, neutral (-47.1,23.5)/
    (47.1,-23.5) removed; pieces copied from the model's (`HalvesOf` = each half's mesh middle from the piece's: a Cup
    half's transform points away from its mesh): Cups clear half up at (0,±23.5), (±47.1,0), three at (±68.63, ±35.3 ±3.15)
    with a red/blue Pin nested (6.59) in the middle one (red wall blue up), lying pairs at (±47.1, ±46.8 ±3.35) colored
    ends out (red/yellow outer on the red side), diagonal colored pin (±25.8) + yellow/yellow (±21.2), center Y/Y kept;
    Override tape hidden, white 2" strips on x = ±23.55 and y = ±23.55. `ReadLoaderBoxes` (830 assemblies' boxes) +
    `LoaderZones` (hidden triggers 1/2" bigger: a robot's parts sit ~0.3" inside its box, the drawn Loader 0.6" past its
    colliders). `SkillsGame.Pinnacle.cs`: start touching an own Loader, not inside one, inside the field, clear of pieces
    (`PinnacleChecks`), `PinnacleDefaultStart` (back against the Loader nearer the far wall), `SnapInside`,
    `PinnacleKeepLegal` (slides along at the Loader's front), `OtherLoader`; Match Loads 20 Cups, 10 own/yellow, 2
    other/yellow, 7 yellow/yellow; `RobotTouchesLoader` (ComputePenetration vs the zones) sets `pinnacleLeftLoader` while
    running and parks at the end. `PinnacleScoring` (uses `OverrideScoring.Stacks`, now shared): solo own/neutral color 5,
    yellow by the zone's Roller (= its Quadrant's Toggle), Cups 1, center 10 any half, nothing until the robot left its
    Loader; match own 5 / neutral 7 / center 10, Cups and yellow to the Roller's color (center: more own halves), parked 21.
    UI: Play page names Solo Driving / Solo Coding, a blue "New" banner, setup note, "Other Loader", Loader outlines;
    runs not posted. Tests `cs/_pn.cs` (open/run/end/read/sim/putpin/putcup/touch/left/other/face/slide/pieces/exit),
    `_pnshot.cs` (offscreen picture: "FX FY H PITCH YAW DIST NAME [W H]"), `_pnbf.cs` (View > Field), `_pnclear.cs`
    (clears test best scores). Test runs save replays into the user's Replays folder: move them out after.

- Build 189 (bug reports, GitHub #29-#31): `ConnectedObjExtensions.GetMovingGroup`/`WithShafts`: the group plus every
  shaft that turns in it (seeded only by parts that aren't locked on the shaft, `GearTrain.Current()` rotors' parts, and
  aren't wheels/gears/spacers/collars/bearings: `PartStandards.RoleOf`) with what's on it and their groups; used by
  MovementManager, TransformGizmo, FlushTool, PartClipboard, SavedGroups and the selection outline (a drivetrain dragged
  left its collar-less shafts, wheels and gears behind). The game's alignment tool: `HitsTool` tests the robot's footprint
  against `toolCells` (1/16" cells its triangles cover from above, `MakeToolFootprint`) after the box test, and its
  field-layer colliders are its exact meshes (one convex hull per part made a goal aligner's notch an invisible wall).
  `Sandbox`, `SkillsGame` and `ReplayViewer` block selection with `ToolBlock.Push/Pop` (they saved and put back
  `SelectionManager.Blocked`: String tool open -> Simulate -> Stop put the String tool's block back for good).
  Motors' stopping mode in the right-click menu (`PartMenu.StopModes`) and a "When stopped" step button in the part
  panel. A player's chain + rope railless cascade (#29: two chain loops zip-tied to stage 1, three ropes, three
  interlocks) shook apart in Simulate (bodies 80-550 in/s, the robot thrown across the floor, ropes "breaking"). Three
  causes: a loose standoff (no screw) in stage 2's hole line went with stage 1, the bigger body it touched
  (`LooseRide` now prefers a part whose hole it sits in: `SitsIn`, `LooseHoleOff`), so a rope tied stage 1 to itself;
  the chain tie's coupling was a locked joint of unlimited force (now an xDrive capped at `ChainTieMargin` 1.5x what the
  train's motors push the chain at stall: `CapChainTie`, worked out on the first step, `ChainTieCaps()`,
  `ChainTieCapOff`); and stop walls can't hold a rope whose span lies level (the rope's length barely changes for the
  first inch of travel, then fast). `Sandbox.Cascades.cs`: a three-post rope on three interlocked stages in rank order
  with a span more than 60° from the slides as built (`CascadeAll` for every one) is a velocity constraint on the
  stages' points instead of stop walls (exact length and gradient each step, only pulls, springy as `RopeStiffness`
  with `RopeDamping`; `PostBody` takes a post on an idler's axle as the body the idler turns on; `CascadeRopesText()`,
  `CascadeRopesOff`, `CascadeRigid`); upright ropes keep the build 111 walls (coupled, THE robot's winch deadlocked every
  other run). Result: the player's lift rises 13.5 / 26.5 / 38.8" (1:2:3), ropes within 0.08", robot drift 0.6", comes
  back down; THE robot 8/8 at +3.95"; Cascade Lift string/chain samples unchanged. Tried and dropped: rope points on an
  idler's axle pulling the idler's frame in the string walls, spinning chain idlers with the chain (both broke the
  samples). Tests `cs/_movegroup.cs`, `_aligner.cs`, `_blockflow.cs`, `_gamblift.cs` (sim / drive P / read / stop),
  `_robotpos.cs` (stage heights, fastest body), `_b189flags.cs` (Temp/b189flags.txt "C L T" 0/1 = the three Off
  flags), `_casrope.cs`, `Tools/AgentTesting/lift29.sh` (the player's file from Temp/openfile.txt: up/down/held).

- Build 190 (#32, a flap conveyor for the Toggles): `Toggle.touching` also takes `FlapLayer` colliders (flaps and band
  rollers held a Toggle "untouched", so it scored while held) and `TouchedByRobot` drops destroyed/switched-off colliders
  (no exit is sent). A roller of 8 flaps (3", 200 rpm, tips 1" into the bar's corner circle, turning upward into it) rolls
  a Toggle over to red; 1/2" reach or turning downward only knocks it ~10-17°. Test `cs/_flaptoggle.cs` (game running:
  make RPM DEPTH [N] / read / clear), with `t_openfile.cs` (demo robot), `_game.cs` open skills, `t_tflip.cs` start.
  Also from #general (no fix, no file): a low-strength 60T (`GEAR-Normal-60T`) has bolt holes only at +-0.5" (VEX-CAD's
  model too): wheels bolted at 1" (the HS pattern) go through solid plastic and spin free (`cs/_gearholes.cs`,
  `_gearopen.cs` (open grid by rays), `_boltin.cs`, `_wheelspin.cs`; bolted through its holes the 6-motor drive's
  screw-joint wheels drive).

- Build 191 (the owner: "more skins for everything"): 64 case items (Locker.js v12 published 2026-12-18; 254 items):
  12 skins (Finish.shader patterns 29-38: plaid, leopard, fish scales, low poly, ripples (moving), rusted paint, flames
  (moving), neon grid (moving), cracked ice, chevrons; plus pink camo, red carbon on old patterns), 4 colors, 5 hats
  (`MakeHat`: chef, santa, cowboy, viking, flying saucer (spins); its `Part` takes a turn now), 4 each of auras, trails,
  underglows and neon (Heartbeat = pulse), 5 name plates (new patterns), 4 charms (`PartCharms.Model`: mushroom, wrench,
  ghost, ringed planet), 6 themes (`ThemeCatalog`), 7 profile pictures, 5 backgrounds. Fixed: the Mythic Crystal charm's
  case label was missing (it drew nothing). Pictures: `cs/_newitems.cs` (Play; Temp/newitems.txt hats|charms|skins|plates|
  clear -> Temp/newitems_<what>.png), ids checked by `cs/_lockercheck.cs`.

- Build 192 (the owner's ask): the plastic inserts are back (`HoleInsert`: the original's "Plastic Insert" prefab, its own
  HoleCollider child stripped from the copies; a procedural plastic round one, `PlasticRound`, bore 0.182"). Four kinds
  (`Motion/Inserts.Kind`: PlasticSquare / PlasticRound / MetalSquare (silver) / MetalRound (bronze adapter)): token
  "insert:round" as before plus "insertmat:metal|plastic" (only when it differs from the part's own: plastic unless the
  part's name/id says steel/aluminum/metal); shown with the hole empty, a normal shaft or a screw (a screw shows the round
  one), hidden on any other shaft; `Show` re-runs when `Dynamics.Version` changes (undo/redo). Part panel Actions:
  "Insert: <kind>" opens a `Popup` of the four; the right-click menu lists the other three. Test
  `Tools/AgentTesting/ins192.sh [compile] [load SAMPLE] "list" "set ID@WITH@SPACES N" "cam ID N DIST" undo redo`
  (`cs/_ins192.cs`), `cs/_insbtn.cs` (press the panel's Insert button / "pick N"), `cs/_setbuild.cs` (Temp/setbuild.txt).
- Build 193 (a player's report): the plastic insert's rim (its outer 0.05": the prefab's mesh is a 0.39" disc 0.05" thick
  then the square body) sits on the hub's face (`InstantiateInserts(..., rimOnFace)`, as the original placed it); placed
  flush like the metal insert it was buried in the wheel. The metal insert (same mesh) stays flush (V2's choice).
- Build 197 (growth plan phase 1, slice 1; NOT released): home menu "Drive a robot" and "Sample robots" under Start building
  (`HomeWindow.Half`); File > Sample robots…. `Builds/SampleRobots`: 9 samples inside the app (`Resources/Samples/<name>.bytes`
  = the .pbb, `Samples/Pictures/<name>.png` rendered by the app: `cs/_samplepic.cs` then `cs/_sampleimport.cs`); one opens as
  a copy in persistentDataPath/Sample robots, a changed copy is kept ("V5 Clawbot 2"); `WordsFor` = what a sample's motors do,
  shown by `ControlsCard` ("Arm up / down"). `V2 Interface/SamplesWindow`. `Game/SampleDrive.Begin(name)`: opens the copy,
  waits for the screws to find their holes, `BuildField.Forced` (the season's light field, View > Field untouched; none on
  Very Low), Simulate with the camera behind the robot, its keys instead of the Devices window, "Play a one-minute run" (only
  with a Brain) and "Build your own robot". `Builds/Newcomer` (FirstLaunch / HasBuilds, looked at before the scene loads; the
  editor's Temp/newcomer.txt = as if its folders were empty). Fixed: a claw on an arm turned by a shaft never opened in Simulate
  since build 133 (the arm's rotor took the fingers: `onFingers` in Sandbox.Build); View > Field put a build on top of Pins
  and Cups (`BuildField.Place` looked at the halves' names). Tests: `Tools/AgentTesting/p1.sh` (helpers), `p1drive.sh`,
  `p1samples.sh`, `cs/_hold.cs` (hold keys), `_where.cs`, `_simpin.cs` (a pin between the claw's fingers), `_prefs.cs` (keep
  and restore PlayerPrefs).

## Testing from scripts
- `Protobot.Editor.Playtest`: `Play()` (keeps running in the background; restores Run In Background after),
  `Frames(n)` (steps Play mode when the Unity window isn't on screen; the screen size differs while stepping, so
  overlay drawings look misplaced in those screenshots: bring Unity to the front and unpause for live play), `PointAt(screen or world point)`,
  `Screenshot(name)` (to `Assets/Screenshots`, git-ignored; delete after). Stepped frames don't process queued input
  events, so call tool methods directly (e.g. `PartSaw.TryPlan/Apply` by reflection). Close the launch window with
  its "Close Button". Physics (hole detectors) runs in stepped frames.
- Don't refresh/compile during Play mode. The original's API updater may ask "Script Updating Consent": answer it.
  Call `AssetDatabase.Refresh()` before `Play()`: an edit Unity hasn't imported reloads scripts when its window is
  focused mid-Play, which breaks the session.
- Keep `Frames(n)` small (tens, not hundreds, especially with the sample build loaded): every stepped frame renders
  inside one editor tick, and D3D12 upload buffers piled up to 16 GB and froze the editor twice. Load builds and run
  motors live (unpaused) where possible.
- Meshes made at runtime must be freed or shared: plates share one mesh per size (`PlatePartGenerator`), screws read
  `sharedMesh` (`.mesh` copies it), Placement frees its last preview mesh, chains free their band. Check with
  `Resources.FindObjectsOfTypeAll<Mesh>()` across a few loads of the sample (it stays flat).
- Pieces made while testing the polycarbonate editor are saved to the user's library
  (`%USERPROFILE%/AppData/LocalLow/Protobot/ProtobotRebuiltV2/Custom Parts/<key>.json`): move the test ones out after.
- Clicks sent to the Game view by desktop automation need a press, a short wait and a release (an instant click can
  land between frames); `Mouse.current.position` reads (0, 0) until the mouse really moves over the view. The Game view
  only gets automation input after a click on it, and screenshots make it lose focus: start each batch with a click on
  empty space, or set `InputSystem.settings.backgroundBehavior = IgnoreFocus` and `editorInputBehaviorInPlayMode =
  AllDeviceInputAlwaysGoesToGameView` while testing (`cs/t_ignorefocus.cs`; put them back with `cs/t_inputreset.cs`:
  they last until the editor restarts). Reading the mouse from a script reads the editor's input buffer, not the game's.

- Build 124 (polish before the community announcement, `Release/Release v2.0 Beta 2 (build 124).md`):
  `V2 Interface/SaveIndicator` (bottom-left disk/check on `BuildsManager.OnSaveBuild`), `Online/AccountAsk` (a guest gets a
  Notices card after 3 min, once a week), `V2 Interface/PeerViews` (building together: each other person's camera pose
  and mouse point, sent in `PresenceMessage` 10/s while moving; `BuildTogether.People/MySeat`), `KeyHint.Card(key, title,
  text, screen)` (port and Loader hints above their point). Parts panel tabs are a segmented switch (Parts/Inspect/
  History); `TimelineView.History()` = one scrolling line of moments (undo steps) and versions, click = `HistoryView.OpenAt
  (time)`; folded panel = a handle on the right edge; `PartsBrowser.WarmIcons` renders row/tile pictures a few per frame
  after start (first category switch was 170-1100 ms). `TipSource` hides a tooltip that only repeats its control's label
  (unless it has a shortcut) and never shows descriptions. Hinge (`Motion/HingePart.Measure`): the pin on the bottom
  leaf's knuckle line, the top leaf flipped end over end (`Flip`, VEX models both leaves in one place) then swung about
  the pin toward the knuckle side; `HingePart.Model` = the whole hinge for its pictures; the ring is an Overlay handle.
  Cables: `PneumaticTube.BuildLine` pushes a port's bend point out by the bend's cut-back (no bend inside the plug);
  Smart plugs are standard 4P4C (0.30 x 0.26 x 0.52", latch lever, 4 gold blades between ribs, both ends the same).
  Code header: Blocks / Examples / More; Brain screen idle face. Notebook Pictures: Whole robot / Drivetrain
  (`DrivetrainParts`: drive motors with a side + wheels, their box) / Pick parts. Play page: Bots and Robot library
  (coming soon, Submit my robot = `BugReport.Send("robot", ..., build)`). Home menu rows evenly spaced
  (`LaunchRestyle.LayOutMenu`). Parts catalog: Zip ties family (Hardware), Rubber bands & tubing (Motion), Tubing &
  fittings, Hinges & bumpers. Settings > Controller has a work-in-progress banner. Build together: code hidden until
  Show, a backup warning (and a version saved) before sharing, the delete limit fixed at 10.
  Game pieces (`ElementShapes.Body`, after build 124): `Continuous` collision (not speculative: it gave knocked, spinning
  pieces energy, up to 2x the robot's speed), angular damping 0.6 / linear 0.1 (rolling on foam), depenetration kept 25
  (8 left pins wedged under a chassis sunk 0.85" in it). Measure with `cs/t_physwatch.cs` (`Motion/PhysWatchHolder`,
  editor only: robot top speed/tilt, each piece's top speed, spin, travel and what kicked it), `cs/t_pinstuck.cs`
  (hold KEYS / let / check: pieces sunk into robot colliders), `cs/t_pindrop.cs`, `drive_watch.sh` (`drive_watch_i.sh`
  with the intake). Demo robot at 57 in/s: pieces leave at <= ~70 in/s from the chassis, 0 sunk.

- Build 125 (the V5 Clawbot, for the VEX Forum post `Release/VEX Forum post/`): the V5 Claw part (VEX's 276-6010 STEP,
  downloaded with the user's OK into `C:\Dev\PartSources\Claw CAD`; `claw_to_fbx.py` there colors it and leaves out its 12T
  and motor screws; `Motion/V5 Claw.fbx`, id `VXMOTIONPARTS-V5 Claw`, 254 g by `VexPartImporter.KnownGrams`; catalog
  Motion > "Claw, hinges & bumpers"; one rigid part: it doesn't open yet). `Editor/ClawbotRig` builds VEX's Clawbot
  (276-6009-750 instructions, pages in `C:\Dev\PartSources\Clawbot\pages`): 11.8 x 17.8 x 10.8", 8.1 lb, arm 12T -> 84T on a
  100 rpm motor (hold, U/J), claw I/K, split arcade; `Sample Builds/V5 Clawbot.pbb` (copied into the release folder's
  Sample Builds by hand). Test `cs/t_clawbot.cs` (then ~45 s for screws to connect). Fixes found building it: `GearTrain.Fill`
  makes a rotor's bearing parts that are fastened to its locked parts locked too (the arm screwed to its 84T was a jam);
  VEX traction/omni wheel rubber dark gray (`PartColors`); a game's robot (`SkillsGame.Connected`) also takes parts fastened
  to nothing that rest against it (`Touching`, 2,000 mesh points: the V5 Battery has no holes and was left behind) and a
  Brain fastened to nothing goes with what it rests on; the Loaders hint card stays under the HUD's score card
  (`GameUi.HudBottom`); Code -> Simulate keeps the build tools hidden (`CodePanel.OnDestroy`).
- Build 126 (the user: "does the claw actually work?", battery clips / zip ties):
  - The V5 Claw opens and closes (`Motion/ClawMotion`): `claw_to_fbx.py` names the moving pieces' materials "<color>#<side><piece>"
    (A = the model's -x; sector / link / finger (with its screws, spacers, rubber band) / gear: the 12T stays in the model);
    `VexPartImporter` records them in `Motion/PartPieces` (one name per sub-mesh). ClawMotion splits the mesh once per model
    (the part keeps the rest; each piece a child "Claw <name>" with the part's materials, layer and SelectAs) and solves each
    side's four-bar (sector pin 19.1/0 mm, link pin 44.4/-25.4, finger pinned at 29.0/49.8 and 53.2/-1.6; the sectors mesh;
    12T:35 drives side A). Opening = the sectors' turn from the model's pose (Closed -12.8° pads meet, MostOpen 50° = 4.06"
    apart), state "claw:<deg>", undo per run. Driven by the motor whose shaft is on the 12T's axis (`Driver`; in the build
    the motor has no gear train, so MotorRunner leaves it turning on its own: its Level), right-click Open/Close the claw.
  - Simulation (`Sandbox.Claws.cs`): the fingers are nodes of their own (30 g each: the box guess made them 294 g), touching
    with a box along their rubber-band pad (`ClawMotion.PadBox`: one hull round a finger slanted in and squeezed a pin out
    forward), held to the claw's body by a ConfigurableJoint whose drives pull them to the four-bar's pose at the target
    opening, capped at `ClawSqueeze` 15 N; the target follows the claw motor's Command (Level is the build's and was left
    over) and stays when it stops; sectors/links/12T copies drawn at the opening the fingers are really at. Claw motors with
    no gear train get their keys too (`Command` local function in Update). Test `cs/_claw.cs`, `_clawpin.cs`, `_clawsim.cs`:
    a standing pin is gripped and lifted to 22" and stays.
  - Geared holds (`Sandbox.Hold`): each shaft holds the train's torque through its own ratio (torque / |k|, shared by its own
    hinges); shared by k² over the train, a 12:84 arm's pivot got 1/52 per bearing and the Clawbot's arm sank onto the floor
    (and its claw dragging there stopped the robot). Demo robot / cascade lift standing still unchanged (0.001" / 0).
  - Battery clips (`Motion/BatteryClip`, `BatteryHold` on BTRY, `Placement/BatteryPlaceDisplacement`): a battery held over a
    BTCL goes into it (bottom on the clip's base, `SeatHeight` by a ray between its holes; centred between the clips in line
    it reaches); clipped = GroupManager link (moves with the robot, plays in games) and one sim body with the clips. Zip ties
    already hold a battery (round its edges and a channel's: "Holds the Battery and C-Channel together").
  - Clawbot rig: battery in two clips under the middle cross-members (4 more bolts), claw motor on the 12T's hole (x -0.75),
    arm pivot on the 4th hole, end 2" up: 17.3", drives 55"/s, turns 124°/s, stands still.
- Build 127 (a team's asks on Discord: winches that aren't VEX's drum, ratchets on regular gears):
  - Standoff winch (`Motion/StandoffWinch`): standoffs/screws screwed into a gear's or sprocket's face round its shaft
    (2+, in its rotor, along the axle at about the same distance out; a screw in line with a standoff counts once) are a
    drum: `StringUi.PostAt` turns a click on one into a post on the gear (`Convert`: centre on the axle, radius = the ring's
    outline / 2pi + the post's radius, what "standoff winch"). `StringUi.IsDrum` = a Winch Drum or `StandoffWinch.Winds`
    (any end on a turning shaft's own line: the ring, the shaft itself, a spacer or collar on it), so `MarkSpools` winds
    them, and MotorRunner / the sandbox's spool wind them as drums. Reopened: `RoundPartAt` falls back to `HubAt`, and
    `LateUpdate` re-attaches a spool end once the ring is found. String tool guide row "No drum?".
  - Screw ratchet (`Motion/ScrewPawl`, from `GearKit.Blocked`): a screw or standoff not on the rotor, along its axle, its
    side between a gear's or sprocket's tooth roots and tips (`Teeth`: VEX gears 24 DP: r = T/48, +1/24, -0.05; sprockets by
    pitch) across its face, on a body pinned by a joint along the axle (`Linkage.Analyze` of its group; the pin 0.3"+ off
    the axle) = a pawl: the teeth moving toward the pin jam it (as the kit's pawl). `banded`: a band on its arm (shown
    only). Build: MotorRunner refuses that way and says so once per run ("The ratchet won't let it turn this way").
  - Sandbox ratchets (`Sandbox.Ratchet`): once the train turns the blocked way its hinges hold it (`Hold`, `RatchetTorque`
    20 N·m at the first shaft, damper 1e7), let go while the motors drive it the free way, and every 30 steps for one step
    (re-caught if still pulled the blocked way). The old zeroing of the speed each step is only used with `RatchetOff`
    (it let a held load out 0.7 rad in 0.5 s, and fought a motor winding the free way). A lone shaft with a ratchet makes
    a train. `Train.drive` = the motors' A this step.
  - Ratcheted winch drums (`Sandbox.Strings`, only when a ratchet blocks the drum's unwinding: `DrumWay`): the drum isn't
    pushed back by a stretch (the moving points take it all: `stepMoving`), and while the motors wind it against a load
    under 80% of what they can pull there (`DrumPull`, the far end's pull) it keeps its lead though stretched (held by the
    ratchet the string stretched 0.03" and the winch could never start again). Plain winches unchanged (given to the
    Cascade Lift's, lowering ran the drum free and slammed the stages down: 1,500 lbf). `UnderCapOff` for tests.
  - Rig `MotionTestRig.WinchRig(origin, side, pawl)` + `FinishWinchRig(slack, loadBands)`: a 100 rpm motor under a 12" plate,
    84T with four 1" standoffs at 1/2" round the shaft, a 1x3 pawl arm on a joint screw into a 1" standoff with a 1.25"
    screw down into the teeth and a band on its tail, a 1x9 load arm on a joint the string pulls and a band pulls back.
    Tests: `Tools/AgentTesting/winch.sh` (`cs/t_winch.cs`: rig/step/finish/info/links/wind/sim/drive/read/ratchetoff/
    undercapoff), `winch_hold.sh SIDE pawl|nopawl BANDS` (side -1 holds the winding: with the pawl the load stays and a
    reverse drive does nothing; without it the reverse drive lets it out), `cs/_pawls.cs` (every pawl found).
    Note: the sandbox's string model holds a stopped winch's load by the load's own wall (no drum torque), so a plain
    coasting winch doesn't let its load down either; the ratchet shows when the motor drives the other way.
  - Also: `lift_cycle.sh string` fails about one run in three on build 126's code too (the stages never come down: the
    known drum deadlock); clear the scene first (`cs/_clearall.cs`): a rig left at the origin threw the lift about.

- Build 128 (missing features teams use, from the VEX Forum and VEX's KB):
  - Mecanum wheels strafe (`Motion/Sandbox.Mecanum.cs`): MECN / "Mecanum" parts are `WheelKind.Mecanum`, frictionless and
    in `Omnis()` like omnis with the grip along the roller where it touches (45° to the axle) and roller resistance across
    it (`MecanumRollerResistance` 0.15); `RollerLean(mesh, axle)` reads the rollers' lean from the model (neighbouring rim
    points' round-and-along product; VEX's "(left)" +1, "(right)" -1). `MakeStrafe`: each L/R drive motor whose system has
    mecanum wheels gets +/-1 by the way its wheels push sideways driving forward (right = R wheels' middle - L's, forward =
    right x up); `StrafeInput()` = split arcade A/D (Axis4), arcade the right stick, tank both sticks' left/right; scaled
    with the drive so none passes full power. `Controls.HasMecanum()` adds "strafe left / right" to the controls card.
    Rig `MotionTestRig.MecanumDrive(origin, swap, wheelId)` + `FinishMecanumDrive` (left side reversed: + drives +z),
    `Sample Builds/Mecanum Drive.pbb`, test `cs/t_mec.cs` (`mec.sh`): forward 14", strafe ~10-11" (80%), turns.
  - Slip gears (`Motion/SlipGears.cs`): a gear with teeth taken off (the saw's Gear teeth, "tooth:" state) meshes only while
    both have teeth where they meet (`ToothToward`, `InMesh`). `GearTrain.SystemOf` lists such meshes in
    `DriveSystem.slips` instead of following them. Build: `MotorRunner.Run.coupled` (sub-runs turned by k x the turn of a
    rotor while `engaged`; a side with its own motor isn't taken along). Sim: `Sandbox.Couplings.cs`: a velocity constraint
    sum j_i w_i = 0 solved after the trains turn (`Couple()`), a shaft in a train moved with its whole train (`trainOf`:
    kicked alone, the train's next step flung the slip wheel on re-meshing); coupled bodies count as `driven` (else
    FreeRollers servoed an omni slip wheel as a tracking wheel). 6-motor drive with 20 of the front 60T's teeth off
    (`cs/t_slip6.cs`, `slip6.sh`): in mesh the wheel keeps exact pace with its train, in the gap it coasts.
  - Differential (`Motion/Differentials.cs`): VEX's (a cage with a 36T spur ring on top, side bevels top and bottom): the
    case is a rotor of its own (`Rotor.differentials`, its ring a `Gear`, added in `GearTrain.Rotors`), sides = shafts
    on its axle reaching the side gears (one shaft through both locks it: linked 1:1 in SystemOf); the case is made a
    bearing of both side shafts (its model has no hole at its base). Build: `Differentials.Couple` (case driven: both sides
    1x, one held (motors/jammed/grounded) the other 2x; a side driven: case held -> other side -1x, other held -> case
    0.5x). Sim: coupling 2 s_c w_c - s_A w_A - s_B w_B = 0; `FrameOf` (a shaft's frame is never a case; the case's is its
    sides'). The case isn't hinged on its side shafts (a light case on two shafts spinning opposite ways was dragged round
    and the free side lost its speed): it's hinged to the frame parts its sides turn in (Sandbox's hinge loop skips
    `Differentials.Is` bearings), its line moved onto the sides' line, and the case and its sides don't collide
    (`IgnoreBetween`: no joint between them any more). Rig `MotionTestRig.DiffRig` (`cs/t_couple.cs` diff / run
    casemotor|sidemotor DEG / sim / drive / read): case driven, a side held -> the free side at exactly 2x; a side driven,
    the case held -> the other side -20.93 for +20.94 rad/s.
  - PTO / pneumatic shifting: a cylinder now carries a shaft it holds with what's locked on it (`PneumaticCylinder.Riders`:
    gears on a carried shaft, a shaft turning only in carried parts), and GearTrain re-finds meshes after the move, so a
    gear shifted in or out of mesh joins or leaves the system in the build. Sim: `FindShifts` lists gear pairs whose frames a
    cylinder moves apart (`GearTrain.NotJoined` while the trains are made) and ties them while their sim positions mesh
    (axial < 0.2", centres at pitch +-0.1, teeth there); their shafts don't collide. Rig `MotionTestRig.PtoRig` (the
    cylinder rig with a shaft on its rod plate): in the build and the sim (`c "sim weld back fixed"`: the sandbox ignores
    "ground", so the test welds the cylinder's plate to gear A's plate before the first step): extended, gear B slides 1.98"
    into mesh and turns at exactly -1x; retracted it lets go and coasts.
  - `Sandbox.Begin` refuses outside Play: a script had left a "Simulation" in the open scene (not saved) whose bodies lay
    scattered round the origin and knocked every test rig there over (the PTO rig's "sag", an uneven differential).
    `cs/_strays.cs` lists layer-16 bodies, `cs/_killsim.cs` (Edit mode) removes stray Simulation roots without saving.
  - Interference check (`Builds/Interference.cs`, `V2 Interface/InterferencePanel.cs`, Robot > Check for collisions…):
    pairs whose boxes overlap, both ways: up to 300 vertices of one inside the other (two rays' crossing counts odd, on a
    hidden probe MeshCollider, queriesHitBackfaces on), depth = nearest surface along the axes, > 0.03"; left out:
    GroupManager neighbours, a rotor's parts with each other/its bearings/motors, gears in mesh, screws, nuts, chains,
    bands, tubes/cables, string, zip ties, game elements. Demo robot: 0 pairs in 70 ms; a C-channel planted through it:
    7 pairs. Test `cs/t_interfere.cs` ("open" in Temp/interfere.txt opens the dialog), `cs/_plant.cs`.
  - A coasting winch lets its load down: the far end hangs on its own wall (a joint to the frame), so the string's pull
    never reached the drum. Now, while the drum's motors coast (or it has none), its drum gets the load's pull (the
    moving points' least, smoothed, capped at 1.2 x what its motors hold there) as a torque, the frame the opposite
    (`DrumDriven`, `st.drumLoad`, `DrumTorqueOff` for tests); driven, braked or held as before (applied then it fought
    the walls: a cascade was torn apart). Motors have a Coast stopping mode (`Controls.Coast/Stopping/SetStopping`, token
    "coast:1"; the Devices card's Brake/Hold button steps Brake > Hold > Coast; the sandbox sets `MotorDrive.Coasting`).
    Cascade Lift (string) with its motors coasting: the band raises the lift by back-driving the drum.
  - `Sandbox.Stop` zeroes the motors' Command/Level/Coasting (the next run's first steps drove with the last commands).
  - Testing lessons: Playtest `Frames` leaves Play paused: screws then never connect while waiting (rigs fell apart, the
    demo robot "crept" 15" in a second): unpause (`cs/_paused.cs` with Temp/unpause.txt) and wait ~45 s after building
    before simulating. Plate rigs need their frame grounded (a light frame spins on the floor) and single-piece standoffs
    (two stacked aren't fastened). `lift_cycle.sh string` still blows up about one run in three with or without the new
    drum torque (pre-existing).


- Build 130 (2026-12-02, released with builds 127-129; build 129 was packed but its upload was cut off by a power cut:
  its packages are in Releases/"unpublished 2.0.0-beta.2.129", left out of the feed, so 130's delta is from 126):
  Build together's window threw at `warn.transform.GetChild(0)` (a plain `Ui.Image` has no child) and showed only an
  empty yellow box (issue #10); the saw's typed angle goes -180..180 (90 = a lengthwise cut; it stopped at 89, #8);
  Transform Global mode snaps the gizmo's point onto the world grid (`TransformGizmo.SnapToGrid`, `PositionTool.global`;
  Local keeps steps from the start, #9). Test `cs/t_fix130.cs` (saw DEG / bt / snap). Release lesson: new sample builds
  must be copied into the build folder's Sample Builds by hand before `vpk pack` (130 was repacked for them).
- Build 131 (2026-12-02, the owner's ask: most players were guests): `Online/AccountAsk` is a pop-up (a `Dialog`: "Make a
  free account", Not now / Make an account -> `OnlineLaunch.CloseLaunchWindow` + `OnlineWindow.OpenProfile`) after 10
  minutes of focused use (`After` 600 s), on every launch, once per launch, for guests only; it waits while a game runs,
  an online match, another Dialog/Popup, the sketcher, the Multiplayer screen, placing, typing or a mouse button is down.
  It was a Notices card after 3 min, once a week. The owner asked for the release notes not to mention it ("Bug fixes").
  Test `cs/t_accountask.cs` (state / ask / make / notnow; `After` set by reflection for the automatic path).
- Build 132 (2026-12-02, the owner's asks): voice chat. `Online/Voice` joins a channel per tag: `JoinAlliance` (match,
  "red"/"blue", with the top-left panel) and `JoinBuild` (Build together, "build": everyone in the shared build;
  `BuildTogether.Start` joins, `Stop` leaves); `Voice.UpdateMic` (push to talk / open mic, run every frame by the HUD)
  opens/closes the input device and keeps `Level` (the self participant's Vivox AudioEnergy, smoothed; `TestLevel`
  for tests), `MicOpen`, `Connected`, `Active`, `Toggle` (off <-> last on mode, PlayerPrefs `V2.Voice.LastOn`),
  `TalkingNow`. `Online/VoiceHud`: the mic button (a `ShapeGraphic` microphone: red slash when off, blue fill from the
  bottom by level x 1.6 while sending) + a key chip (push to talk key, click = Keyboard shortcuts) + "X is talking";
  in a match bottom right left of Players/Leave (grows left), in Build together bottom left beside the save
  indicator. `AutoSave` clears its notice when a game starts (it sat over the match's mic). Tested with two copies:
  Build together and a match (both on red) put both players in one Vivox channel; this PC's USB mic records digital
  silence (muted or blocked in Windows: Unity's Microphone peak 0.0000 too), so real speech and the live fill are
  untested here. Tests `cs/t_voice.cs` (state / open / ptt / off / toggle / level X / shot NAME), `_mic.cs` (records
  the default mic with Unity's Microphone: peak/rms).


- Build 133 (2026-12-03, the user's motion list): `Motion/TurnDrag` (Transform tool: the mouse over a part that turns
  shows its axle and a turn cursor; press and drag turns it about the axle like SolidWorks/Onshape/Fusion drag-within-mates,
  with everything geared/chained/screwed to it through `MotorRunner`; hinges' top leaf between its stops, a claw finger
  opens the claw; snaps to the turn step, Shift free; one undo step; replaced `HingeHandle` and `CrankHandle`'s rings).
  `Motion/JointAim` (a selected universal joint: a handle off each yoke, drag to aim that end up to 45°; `UniversalJoint
  .BeginAim/AimTo/EndAim`, `Resync` keeps both ends aimed while it turns; a shaft goes into a yoke only to the hole's inner
  end: `ShaftPlaceDisplacement`). `Motion/ClawHardware` (a V5 Claw from the parts list gets VEX's pad hardware as separate
  parts: per pad post an 8-32 x 1" screw, 1/2" + 1/4" black spacers, a thin washer, a hex nut; a #32 `ElasticBand` round each
  finger's top and bottom spacers; they ride the fingers, `ClawMotion.MoveRiders`); the claw's model no longer carries them
  (`claw_to_fbx.py`). Hinges: stops where the leaf plates touch (`HingePart` hulls seen down the pin, -10..303° on the
  5 hole hinge), what's screwed to either leaf moves with it (`Linkage.IsPivotLink`). Cam follower (`FollowerPlaceDisplacement`
  rewritten: `Seat` puts it through the mounting bracket's slot (`Window`: the deepest hole), roller end on the cam's surface
  (`GearKit.CamSurface`); `Dynamics` drops the bracket's pocket holes). Differential turned by hand (`Differentials.Couple`
  `byHand`: motors don't count as held; refuses impossible turns). `PartBend.Subdivide` cuts each triangle once band by band
  (5 bends: 133 ms / 66k vertices -> 8 ms / 7k). Saw: parts with moving pieces can't be cut (`PartCutting.HasMovingPieces`).
  Tooltips size to their text in LateUpdate. Parts list re-sorted (`PartsCatalog`: Advanced Gear Kit groups, "String,
  winches and pulleys", 3-wire sensors with the potentiometers). `GearTrain`: a square hole smaller than the shaft (an HS
  shaft through a plate) is a bearing, not locked (every HS shaft through a plate was "jammed"); VEX's 6" capped shaft is a
  rotor (`MeasureCapped`, 1/8"). `Sample Builds/Motion Parts Test.pbb` (`Editor/MotionShowcase`, test `cs/t_showcase.cs`
  build / finish (after ~50 s unpaused) / save; `cs/_motioncover.cs` = every Motion-section catalog part present (133/133),
  `cs/_showcheck.cs` and `cs/_showrun.cs` = each named motor's system and a 90° run there and back (46 motors)): chains of
  every family, gear pairs (centres (Ta+Tb)/48" apart), differential, PTO, slip gears, 19 axle stations (every wheel,
  collar, bearing, lock bar, flex wheel), bevels, worm + crank, rack, lead screws, cam, universal joint, claw, hinge,
  every band kind, slides with every truck, winches with ratchets. Copy it into the release folder's Sample Builds by hand.

- Build 134 (2026-12-03, the user's list): part checker and part standards (`Builds/PartStandards`: a `Role` per part
  (`RoleOf`) with what it must do, `LeftOutReason` = why a part isn't in the parts list; `Builds/PartChecker`: Tools >
  Protobot > Check Every Part (Play) makes every part of every type and option at (9000,9000,9000), ~26 s, and checks id
  round trip, model/collider/size/weight/price, lag (> 150 ms to make, > 250k triangles), cutting rules, holes (none,
  no size, `Open`: rays reach into it, `OnPart`: material round it, doubled), and the role's needs (goes on an axle,
  teeth counted, screw length, threaded nut/standoff holes, kit radius/lead, MotorDrive, device and port, cylinder);
  writes `Docs/Part check results.md` (listed problems, unlisted, not supported yet, every part) and `Docs/Part
  standards.md`; test `cs/t_partcheck.cs` (Temp/partcheck.txt "run [FILTER]" / "state"). Result: 710 parts, 0 problems in
  listed parts, every unlisted part has a reason. Run it after adding or changing parts.
  Hole plans ship baked: a full checker run writes `Resources/Parts/HoleFixes.json` (`VexHoleFixes.BakeJson`, entries by
  id + vertex count, `PlanVersion`); a built app uses them (`UseBaked`, off in the editor): the air tanks took ~1 s to
  place the first time, cylinders 0.2 s, now ~5 ms (469 plans compared with worked-out ones: identical). A player build
  warns (BuildNumberStep) when VexHoleFixes.cs is newer than the baked file: rerun the checker before releasing.
  Fixes it found: the battery (BTRY) and radio can't be cut; battery clips and brain mounts are structure; VEX's 2"
  mecanum goes on an axle by its two face hub holes (`AxlePlaceDisplacement.CoaxialHub`); "Spacer Nylon Click On" gets
  its hole; the original's 15-48T normal sprockets weigh VEX-CAD's (were 0 g); the Rack Gearbox Bracket is listed.
  Cam follower: the bracket's slot's narrow way = slot axis x the mounting holes' axis (the scanner's box had its sides
  swapped: the follower stood on edge). Motor menu lag: Devices card texts changing in layout groups rebuilt the whole
  window each frame (`Ui.Steady`: a text in its own box), `AirSupply.InBuild` cached per `Dynamics.Version`, TopBar plastic
  chip only on change: running a motor with the panel open ~50 ms -> median 10.7 ms. Lead screws: `Placement/
  LeadScrewSnap` (from AxlePlaceDisplacement): a segment (or worm) held over another, or over the shaft it's on, snaps
  onto its end turned the same (1.196" apart, thread runs on); `GearKit.Nut` joins any number in a row (test
  `cs/t_leadsnap.cs`: three in a row, the nut travels 3.01"). The kit's "Screw Kit Worm Gear" is VEX's Lead Screw Segment
  (same model, 0.2"/turn): listed once as "Lead screw segment"; the worm (0.126"/turn) meshes with the worm wheel. Parts
  list: opening/closing a family keeps its row where it was (`PartsBrowser.ToggleOpen`). Claw: first one placed 0.42 ->
  0.19 s (`ClawMotion.FingerHoles` skips pieces whose bounds are too far).

- Cloud Code (2026-12-03): its JavaScript has no `URL` class: `new URL(next...)` threw as soon as a private custom list
  passed one page (20 items), which froze the Discord "Players online" channel and #player-stats from 2026-12-01 (the
  21st player). Read a next link's token with `AfterOf` (a regex; Presence.js, DiscordStats.js, DeleteMyData.js).
  Presence keeps a count failure in presence-stats/"error" (Cloud Code's log has no admin API here); `cs/_admget.cs`
  (Temp/admget.txt "GET|POST path[|json]", {p}/{e}) reads/writes admin APIs, `cs/_prespages.cs` pages "presence".
  Released as build 134 (v2.0.0-beta.2.134, Windows + Mac) the same day.
- Build 135 (a team's 6-wheel drive "violently bouncing" in Simulate, Discord; their file: 48T HS gears bolted to 3.25"
  omnis spinning on 2.5" joint screws with Teflon washers and nylon spacers, and their own custom "Round HS insert" parts
  in the 48Ts' square holes):
  - `Sandbox.HingedTo` (a train rotor's frame) takes the heaviest body it's hinged to (`FirstHingeFrame` = the old first
    hinge, for tests): it took a 5 g washer on the axle screw, the motors spun it to 400 rad/s and threw the robot about.
  - Spacers and washers (`PartStandards.Role.Spacer`) held only by joint screws ride on the screw's body (as its nut).
  - `HoleDetector.IsHoleIntersecting`: two coaxial holes of different parts in one place (an insert in a gear) are both
    taken (`NestedHolesOff` = the old rule, for tests): only the first trigger's was, so on two of its wheels the axle
    screw held the insert and left the gear and wheel unfastened (not driven). Samples compared both ways
    (`Tools/AgentTesting/sample_conns.sh`, `cs/_conns.cs`): demo robot, 6-motor drive, Cascade Lift, Odometry identical;
    Clawbot's claw motor screws now also hold their nuts, V2 Features' collar bracket screw its angle and collar.
  - Simulate warns when every drive motor has the same side (that team's: all Right, so steering drove it backward).
  - Their robot (`cs/_merc.cs` sim / stick LX LY / read / stop, `cs/_simtrains.cs` trains and frames, `cs/_lightjoints.cs`,
    `cs/_hubof.cs`, `cs/_midgears.cs`): 37 bodies -> 25, all 6 wheels driven, still 0.00", 73 in/s straight, tilt <= 0.1°,
    turns in place at 10 rad/s with its left motors set to Left. 6-motor drive drive_for 24" -> 23.4" either frame rule
    (the 23.58" on record is older), turn 86-87°; demo robot still 0.001" in 9.6 s.
  - Testing: the guest "Make a free account" pop-up opens after 10 min of Play and blocks Simulate ("Close the open window
    first"): `cs/_dialogs.cs` (Temp/closedialogs.txt closes them).

- CAD import (build 136, `Docs/CAD import concept.md`; the owner's ask: move a robot from Fusion/Onshape/Inventor mid-build):
  File > Import robot from CAD… (`CAD Import/CadImporter`: glTF/GLB, 3MF, OBJ with one group per body (`ModelImport`
  keeps OBJ groups and 3MF objects apart); STEP only through `Tools/CAD/step_to_bodies.py` outside the app). Parts are
  recognized by shape, not name or library (`Recognizer` + `ShapeSignature`: volume, area, principal box, gyration
  against `Resources/Parts/Signatures.json`, baked by Tools > Protobot > Bake Part Shapes in Play; sized families by
  length; coarse turn search then point fit; bodies rewound to positive volume (the axis swap mirrors them)); a body
  the model only partly covers = the part cut by `PartCutting` at the planes found (cuts kept); else a custom part from
  its mesh. Motors by name hint, face-squared, then `Fastening.AimSocket`/`SettleOnHoles`. Up axis button, live
  progress (`Recognizer.Steps`). Mates (`CAD Import/Fastening`, the files carry none): coaxial touching screw holes
  make lines; fewest screws per pair (two lines not in line); one line = a joint screw only with a bearing on it
  (single plain screws are rigid: base pivots made the DR4B explode); a bearing's line reaches across a 1.25" gap
  (spacers left out: `QuickPlace.FastenAt(..., until)`); mechanisms: parts locked on shafts (+ pieces bolted to them,
  the shaft counts as a line) and what they reach without the shafts' frame move; moving structure crossing at an angle
  along a shaft axis = a four-bar corner (one joint screw on the bar's middle line; square crossings line up 5 holes
  and jammed the gears); a moving bar held by nothing pivots where its end meets the frame (`FreeEnds`). Team file
  (Fusion DR4B, 75 bodies): 67 VEX parts in ~37 s, exact parallelograms, the arms swing +55/-56° together in Simulate.
  Tests: `Tools/AgentTesting/cadrun.sh [-c] CMD` (`cs/t_cad.cs` recognize PATH [Y] / place / cuttest / window),
  `cadwin.sh PATH`, `cadlift.sh [-c]` (DR4B import + pivots + sim; `cs/_cadlift.cs`, `_cadpiv.cs`, `_cadrotors.cs`).
  Not yet: STEP in the app, the CAD programs' own mates (Fusion add-in / Onshape API), spacers in pivot gaps, drilled
  parts, four-bars in the mechanism check. An Onshape zip of per-part STEPs can't be assembled: export the assembly.
- CAD mates (build 137, section 3 "Layer 2" of `Docs/CAD import concept.md`; player guide `Docs/Importing a robot from
  CAD.md`): File > Import robot from CAD… = `CAD Import/CadSources` chooser: SOLIDWORKS/Inventor through
  `Tools/CadBridge` (ProtobotCadBridge.exe, COM; copied into Windows builds by `Editor/CadBridgeCopy`; Inventor untested),
  Fusion through a script Protobot copies into Fusion's Scripts folder (`Resources/CAD/ProtobotExport.py.txt`, saves to
  persistentDataPath/CAD Exports, `FusionWatcher` imports it; untested in Fusion), others as files. `.pbcad` =
  `CadAssembly` (assembly.json + mesh.bin); `MateSolver` (pair freedoms), `Fastening.FromMates` (screws / joint screws
  per run of holes / axles / `CadHold` held, kept, "cadpin" pivots without screws, used by Linkage and Sandbox);
  Inspect tab "Held from CAD". Recognizer's same-shape cache keeps the name hint (the second V5 Motor was custom).
  Tests `cadrun.sh "import PATH Z"`, `cs/_cadderive.cs`, `liftheld.sh` (tower held: the DR4B file has no drivetrain).
- CAD import, early beta polish (build 138): the import window (`CAD Import/CadCustomList`) shows an "Early beta" notice,
  then every piece that came in as a custom part as a card (`Thumbnails.RenderView` picture of its mesh, name x copies,
  size; a tick box top-left, the card ticks too; Report on each; Select all; Report selected) and the recognized list
  under them. Report (`AskReport`, optional note) zips report.md (version, OS, file name, source, mates, each part's
  size/triangles/closest parts `CadBody.near`), each part's picture and STL and the import's log, sent as a "bug" report
  (`BugReport.Send`); a failure saves it to Logs/Reports. `CadLog`: every step of an import as "[CadImport] ..." lines
  (file names only), kept for the report. Recognizer: VEX's own multi-body models (bodies named by part number
  276-xxxx-nnn: the V5 motor's case, cap, cartridge, screws; an omni wheel's hub, rollers and pins) are grouped by
  product number and touch (`Recognizer.Together`, copies split by the nearest seed piece), "276-4840" hints MOTR-11W,
  small pieces hidden inside a multi-body match join it; bodies repeated in one place (an export glitch) are kept once
  with a note. `ShapeSignature.Of` is tetrahedra from the surface's middle (the one-axis flux sums measured open meshes,
  i.e. VEX models with hidden insides removed, differently when turned: a part in a file never matched its baked shape;
  Signatures.json re-baked). `Fastening.MissingAxles`: a turning part or motor with nothing in its middle hole gets a
  shaft through what's on that line. `CadDrive` (1.2 s after Add): motors whose train turns floor wheels are the drive
  (front square to the axles, sides by wheel position, `rev` so forward drives forward: wheel spin (ratio / MotorRatio)
  x axis, rolling along spin x up), other motors get key pairs U/J, I/K, O/L... (arms first; motors in one train agree;
  arms/lifts Hold, the first key lifts the arm), only when no motor was set up; a "Ready to drive" window (Swap front and
  back, Drive it now, the import's notes). Checked against the 6-motor drive, intake drive, demo robot and Clawbot
  samples (`cs/_caddrive.cs`: exact). The chooser has an "Early beta · coming soon" banner (`CadSources.ComingSoonText`).
  Tests `cs/_selfrec.cs` (a build's own parts recognized from their meshes), `_volcmp.cs`, `_cadexport.cs` (the open build
  as OBJ), `_cadcopies.cs`, `_cadparents.cs`, `cadwin.sh`.
  End to end (the V5 Clawbot sample exported as OBJ, imported, Add, simulated): shafts are made centred on their origin
  (`AddAxle` placed them as if they started there: each added shaft ran back into its motor), turning parts a fit left a
  little off the line go onto it; as modelled (no mates) a touch between what turns with a shaft and the rest isn't held
  (per shaft: locked parts, then what the file's own screws join to them, frame parts on the shaft joined that way too;
  without screws in the file, lines of holes): an arm resting on the chassis and its claw were glued and the trains
  "jammed". `CadDrive`: the front is the end the other mechanisms' parts reach toward (`plan.frontEnd`, said in plain
  words), "arm / lift" only when a level shaft swings something (`Swing`), else "claw / other" (keys after arms and
  intakes). The chooser scrolls (it squeezed its cards). Imported Clawbot: drives at ~39 in/s claw first once the arm is
  lifted off the floor, U lifts the arm. Inventor tested through the bridge (Inventor Read-only Mode works: VEX-CAD's
  AluM-HexS.iam 3 parts/2 constraints, imported 3 of 3 VEX); the Fusion script only checked to parse. Tests
  `cad_e2e.sh [-c] FILE` (clear, real window, Add once, motor tokens, "Ready to drive" text; GUESS=1 flips the
  remembered joining), `cs/_cadsim.cs`, `_jam.cs` (path from a rotor's locked parts to its frame), `_held.cs`,
  `_cadzip.cs` (the report zip without sending, after t_cad "recognize"), `_lows.cs`, `_lowcols.cs`.
  Released 2026-12-04 as v2.0.0-beta.2.138 (Windows + Mac, delta from 135). Before a release build run `cs/_rib.cs`
  (run in background must be False: test scripts turn it on; `cs/_ribOff.cs` turns it off and saves); `mac_build.sh` =
  t_mackeep + build_mac + t_towin.
- Build 139 (CAD import end to end from Fusion and Inventor; `Release/Release v2.0 Beta 2 (build 139).md`): the DR4B
  (`CAD Exports/DR4B.pbcad` from Fusion's ProtobotExport, and the same robot read by the bridge after Inventor opened
  `Documents/Protobot CAD test/DR4B.step` and saved it as `Inventor DR4B/DR4B.iam`: identical, 75 parts). As modelled:
  `Fastening.GuessPivots` (Run's pivot lines: FreeEnds + four-bar corners) become `CadHold.Pin`s, `AsModelled(...,
  pivots)` holds each shaft's mechanism parts to their neighbours except pivot pairs; `Linkage.Fastens` is false across a
  CAD pin (pins counted as fastening jammed every train). `Fastening.OntoAxle`: a motor socket a little off a shaft's
  line goes onto it. `CadDrive.Moving` walks held pairs, CAD pins and `GuessedLinks` (Fastening.Result.links: what each
  guessed screw joins, pivot = joint screw; the screws connect only frames later) but never the frame (bearing parts and
  what's held/screwed to them), so both sides of a lift share a key pair and the second is reversed; the Clawbot's arm
  and claw stay apart. As modelled also notes parts outside the biggest group joined by touches/pivots ("don't touch the
  rest of the robot": the DR4B file has 9, its top stage has no hardware). The Up button steps Z > Y > X (a Z-up model
  read from Inventor (y) needs two clicks). Tests: `fusion_lift.sh` (FILE=, UP=N, GUESS=1; holds the tower in the same
  call that starts the sim: `_cadlift.cs` "begin hold", else the tower fell 11" first), `cs/_sysmesh.cs` (each motor's
  system), `_simbodies.cs`, `_simmoved.cs`, `_topjoins.cs`, `_lowhigh.cs`. Results: Fusion and Inventor, both modes: one
  key pair, U lifts (link 6.3" -> 13.8-15.8"), J lowers, holds, sides within 1.5 deg. The bridge takes .iam/.sldasm only.
  Also: the note counts parts joined through added shafts (`Fastening.OnShaft`). `CadImporter.PartsUp` turns a robot on
  its side upright from its parts (3+ wheels standing on one level square to an axis, else shafts mostly along the file's
  up axis: another axis with the least long structure along it), run after recognition (the Inventor DR4B: Z by itself).
  `Recognizer.known` (same-shape cache) is cleared per import and keeps each shape's near list: a part that failed in one
  import was skipped in the next (the Clawbot claw's 12T came in custom, its motor without a shaft).
  Coming soon (the owner's call): `CadImporter.MatesReady` / `GuessReady` are false: a .pbcad's mates are read but not
  used (`Extras.HasMates` false, `HasUnusedMates`, logged "N mates in the file not used"), the Joints button is gone
  (always held as modelled); the import window has a blue "Coming soon" banner, the chooser's SOLIDWORKS/Inventor cards
  say "its mates: coming soon", `CadSources.ComingSoonText` lists both, the player guide too. Tests set the flags (or
  call `Place(..., Joining.Guess, ...)` directly: `_cadderive.cs` does). `cs/_cadshot.cs` (window texts + Temp/cadwin.png),
  `_cadsources.cs` (the chooser). Import reports carry the imported file (`CadCustomList.AddOriginal`: original/<name>, an OBJ's
  .mtl and a glTF's buffers beside it; switch "Include the CAD file I imported", on by default; left out past 150 MB or
  when it wouldn't fit the 9.5 MB report; PRIVACY.md says so). A one-mate test file: a copy of a .pbcad with one "fixed" mate added to assembly.json.

- Build 161 (a player's double reverse four-bar tore apart when dragged in build mode, bug report + #help):
  `Linkage.Follow` trailed bodies as a tree, so a closed loop (any four-bar) was left open: dragging the lift opened 7"
  gaps at its joints. `Linkage.Relax` closes the loops after the trail: damped Gauss-Newton (Levenberg-Marquardt) on
  each pin's point and a point 1" along its axis, 6 variables per free body scaled by mass, bodies ordered outward from
  the fixed ones, connector bodies (all pins on one line: joint screws) taken out and trailed after, sparse Cholesky
  (`SolveSymmetric`); ~10 ms a drag frame on the player's lift, worst gap 0.005". `Analyze` also makes shafts axles:
  a GearTrain rotor's shaft pins its bearing parts (or joins them when `fixedToFrame`), so an HS shaft without collars
  is a pivot. `ShaftPinsOff`/`RelaxOff` = the old ways (tests), `LastRelax`, `RelaxInfo`.
  `GroupOutlineSelectionResponse` skips parts deleted while outlined (NullReferenceException on every click) and clears
  before redrawing. `CosmeticRig.Measure` anchors on the biggest non-turning part of the robot's frame body (the biggest
  connected group, `Linkage.Analyze`): a hat followed a lift bar on joint screws or a loose plate. Tests
  `cs/_open6b4b.cs`, `_mech6.cs`, `_body6.cs`, `_turn6.cs`, `_drag6.cs` (a real MovementManager drag, gaps after),
  `_oldway.cs`, `_linkreg.cs` (tensioners/pawls unchanged), `_r6.cs` (offscreen render).

- Band rollers (build 162, the user's ask: rubber bands hooked into sprocket teeth gaps and stretched to another sprocket
  on the same shaft, optionally twisted): `Motion/BandRoller.cs` (part "BNDR-<ElasticKind key>", made at start-up like
  zip ties; token "roller:kind|every|twist|bLocal": the part sits on the first sprocket's middle, bLocal = the second's
  middle in the first's space; sprockets found by place through `ChainLoop.AllSprockets`). `RimOf(sprocket)`: middle,
  axle, tooth tip (`ChainLoop.SprocketTeeth`), teeth, gap-bottom radius (`root`: the lowest of the outline's highest
  points per eighth of a tooth, cached per mesh), rim faces. `PlanOf`: a band in every `every`th gap of the first,
  to the second's gap nearest it plus `twist` teeth (straight bands: the twist makes an hourglass); each band a flat
  strip (two strands) from a hook down the first's outer face, along its gap, across, through the second's gap, a hook
  down its outer face; stretch = strand / `ElasticKind.flat`, refused past `maxStretch`. It follows its sprockets every
  frame (in the sim through `Sandbox.SimPoint`), so it turns with the shaft. `BandRollerTool` (parts list Motion >
  Rubber bands & tubing > Rubber band roller): hover a sprocket = the roller to the one other sprocket on its line
  (`Partners`, up to 14"), click makes it; several: click one then the other; bar: band (‹ ›), A band every N teeth,
  Twist; `BandRollerEditor` = the bar for a selected roller (undo `RollerElement`). Sim (`Sandbox.Rollers.cs`): each
  band's span is a capsule on the first sprocket's body, `FlapLayer`, `FlexGrip.RegisterFlap`. Prices: one band each
  (`PartPrices.Share`). On the demo robot with HS 30T sprockets 6" apart (15 #64, roots at 1.75") it acts as its 3"
  flex wheels did on the same test (one way kicks a lying pin out, the other pulls it against the tray and lifts it);
  normal 24Ts (root 1.38") were too small to reach the pin before the tray. Tests `cs/_roll.cs` (rig / make / change /
  info / undo / redo / save / load), `_rollswap.cs` (the demo robot's flex wheels -> two sprockets, Temp/rollid.txt),
  `_rollpin.cs` (pin vs roller during t_flap.cs runs), `_rollpairs.cs`, `_rollray.cs` (the tool's hover pick),
  `_rolloff.cs`. Also: `VEX Prices.txt` had a backspace character in the 4" zip tie rule (unpriced since build 114).

- Build 163 (players' asks from Discord, NOT released): closed linkages turned by hand: `MotorRunner` finds loops
  (`FindLoops`: the run's group + loose parts touching it, `Linkage.Analyze`; bodies on one rotor driven, still = grounded,
  the lead rotor's bearing bodies, motors) and solves each step with `Linkage.Follow` in the turned shaft's frame, then
  re-bases every body onto the robot's frame (the biggest undriven body); a step that opens a joint over `LoopGap` 0.03"
  (pins of `Linkage.LastConnectors` left out: joint screws are trailed) is refused and put back (a team's 6-bar/4-bar
  lift: ±40° both ways, gaps <= 0.013"; their motor wasn't on any shaft, so Simulate didn't turn it). Quaternions are
  normalized (drift made 0.035" false gaps). `TurnDrag` Kind.Joint: a selected part on a joint shows a ring round its
  pivot (`PivotRing`, `JointOf`: the pin with the fewest hops to the frame); dragging it turns the part about the pin with
  the loop following (`BeginJoint/TurnJoint/EndJoint`, one undo step). `ViewSnap`: the axis gizmo is a view cube (six
  labelled faces, edges, corners: 26 views, hover highlight, `Pick`). `LengthHandles` (Tools/PartLength.cs): a selected
  uncut C-channel/angle/U-channel/rail (Transform tool) has an arrow on each end; dragging snaps a hole at a time, a ghost
  outline (red = cut off) and "N holes (L) +k" show the new length, letting go swaps the part (`PartLength.Change`, other
  end kept, one undo step); Esc/right-click cancels; right-click > Change length selects it. Paste ghost of a part with a
  state (bent, cut, drilled) is its own mesh (`PartClipboard.Copy`). Field parts placed in a build (`SkillsGame.IsFieldPart`)
  are solid in Simulate (`Sandbox.MakeFieldParts`: a collider per mesh on `FieldLayer`). Band colors (`ElasticBand`
  token field 7, `BandColors`), bands whose posts ride on simulated bodies follow them (no more floating away), Build
  together's null reference (a NetworkManager without transport/config is thrown away and made again).
  Tests `cs/_lenhandle.cs` (sel / grab SIDE / move HOLES / let / state / undo), `_fieldsolid.cs`, `_pastebent.cs`,
  `_turngap.cs`, `_pivot.cs`, `_cubepick.cs`, `_length.cs`.

- Build 164 (NOT released): "umbrella" flex wheels (teams cut the tread ring off a flex wheel so its spokes stick out,
  then chamfer it): the saw's Flex wheel button on any flex wheel (FWHL-, VXWHEELS ... Flex) opens Remove outer ring /
  Chamfer (`Tools/Saw Tool/FlexWheelCut.cs`: `RingInner` samples points over the faces by area, the ring = the bands from
  the rim inward covering 85%+ of angles; cut 0.03" inside it by 64 planes (`CutRing`), state "ring:centre,axle,radius;",
  name "(no outer ring)", replayed in `PartDrilling.ApplySaved`; Chamfer = `GearChamfer` on the rim). `GearChamfer.Faces`
  measures from the box's middle when no hole is in the middle (VEX's 3" flex wheel has six holes round it: its rim read
  2.43"). 3" wheel: ring off at 2.46" across, 75 -> 37 g. Tests `cs/_flexring.cs` (make ID / ring / chamfer SIZE one|both /
  reload / undo / info), `_sawflex.cs` (begin / click LABEL / keys).

- Build 165 (NOT released): selection: what the selected part is grouped with gets a half-width outline
  (`OutlineFeature.SetOutline(..., thin)`: mask alpha 0.5, premultiplied; `Outline.shader` lets thin silhouettes reach
  only its near ring; `Outliner.EnableOutline(..., thin)`), and the selected part itself a soft blue hue
  (`V2 Interface/SelectionTint`: its meshes drawn again each frame with the Neon overlay shader, intensity 0.45, wash 0.3;
  set by `GroupOutlineSelectionResponse`). A flex wheel with its outer ring off collides as its hub and spokes in
  Simulate (`Sandbox.Spokes`: corners welded at 1/250", triangles wholly outside a radius joined into pieces; the radius
  swept out from 40% of the rim, the smallest giving the most pieces; the hub a 48-sided cylinder to it, each spoke a
  120-direction hull; cached per mesh; FlexGrip on each): VEX's 3" flex wheel = hub + 12 spokes from 1.8" across
  (`SpokesOff`, `SpokeInfo()`; tests `cs/_spokesim.cs` cut|info, `_spokedbg.cs`, `flaprun.sh`).

- Build 194 (released 2026-12-21 as v2.0.0-beta.3.194, bug fix #33): a slack string's steep run hangs below its lower end instead of bowing out sideways.

- Build 195 (#35, a player's double reverse four-bar "explodes" in Simulate; released 2026-12-21 as v2.0.0-beta.3.195):
  - `Sandbox.PinRide`: a pivot (joint screw + nut/spacers/standoff, `AssemblyOrder.IsFastener` or SNDF, all its hinges on
    one line) rides on the heaviest part it goes through that isn't a rotor; it was a 5 g body between two bars and ~30 in a
    row came 0.3" apart (now < 0.02"). `PinRideOff` for tests.
  - `MakeProfileBoxes`: more than 8 rectangles meant no boxes, and a C-channel's rounded corners always made more: every
    C-channel was one solid hull. Now slivers under 4% of the section are dropped (C-channel = web + 2 flanges, angle = 2).
    UCHL-2x2 pieces shorter than 2.5x their width stay hulls. Test `cs/_profiles.cs`.
  - `Motion/SlickParts`: no friction between one robot's own jointed structure shapes (0.35 material; contact modification);
    loose parts (no joint) keep theirs. `SweepOff`: swinging arms (CCHL/ANGL/... on hinges only, no wheels) are
    ContinuousSpeculative (a 125 in/s arm went through its stop); never bodies on limited slides (a chain lift stayed up).
  - `HoleCollider.HasRoomFor` / `HoleDetector.DoubleOf`: two screws in the same place share their holes (one took the
    motor's, the other the channel's: neither held the motor).
  - `Motion/HeldCheck` (Simulate's message, before DriveCheck's; mechanism check cards): a motor held only by its shaft,
    gears whose axle nothing holds (`Linkage.Analyze` pins on the gear's line), unlike cartridges on one lift, drive motors
    with no side sharing a key. `Interference.Doubles`: the same part 2+ times in one place. `ClickDragTool` ignores presses
    when its part is gone. `AssemblyOrder.IsFastenerId` knows FSTN.
  - Tests: `Tools/AgentTesting/lift35.sh` (open / sim / cs/_b35pin.cs = holds the gears' axle as the missing bearing would /
    "lift P" / "steps N" / stop), `samples195.sh` (every sample: checks + standing still), `reg195.sh 29 33 casc`,
    `drive195.sh`, `field195.sh`, `cs/_heldcheck.cs`, `_b195flags.cs` (old ways: "P S K B"), `_b35touch.cs` (what touches).
    lift_cycle.sh saves its rig over the open file (autosave): open a fresh copy after it.
- Build 196 (#36, released 2026-12-21 as v2.0.0-beta.3.196): bearing flats sit flush against a C-channel on their bumped side (bumps sink into its holes).
