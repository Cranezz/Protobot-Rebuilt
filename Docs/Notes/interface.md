# Interface

Notes for whoever works on the code: home menu, top bar, parts list panel, settings, themes, Notebook, timeline, saving, graphics and performance, bug reports. Moved word for word out of `CLAUDE.md` on 2026-12-21.
Add new entries at the end. Newer entries win over older ones.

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
- Builders: `Tools > Protobot > Build Saw and Drill Tools` (`Editor/ClassicToolsBuilder`: saw, drill, measure,
  select toggles (removes the old Join objects), keys and Preferences > Tools), then `Build V2 Interface` (icons in
  `Sprites/V2 Icons`, the custom part materials, `Materials/V2 Polycarbonate.mat`).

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
- Keys (`Tools/Keybinds`, `Tools/KeybindsWindow`; Edit > Keyboard shortcuts…, or Preferences' footer button):
  every V2 key is a `Keybinds.Add(id, group, label, default, loose)` entry ("Shift+C", Key enum names, PlayerPrefs
  `V2.Key.<id>`); read keys with `Keybinds.Pressed/Held/Released/MainKey(id)`, never a hard-coded `xKey`. Sketch tools
  register as "Sketch.<Tool>". The window also rebinds the original's InputEvents through their `RebindAction`
  (`InputEvent.ShortcutKey`/`CurrentKeysText`); `InputEvent.Claimed` (QuickPlace) claims whatever key the quick keys use.
- Preferences (`V2 Interface/PreferencesWindow`, Edit > Preferences; the original pop-up opens it instead): laid out
  like the Graphics window (tabs General / Camera / Parts list, ‹ value › rows, info panel), no keys (those are in
  Keyboard shortcuts; footer buttons open it and Graphics). It drives the original's `Setting` objects by name
  ("Light Mode", "Orbit Sensitivity", "Pan Sensitivity", "Zoom Sensitivitiy", "Invert Orbit", "Invert Zoom"),
  `GameElementPreferences.Set`, `AutoSave.Enabled` and the transform snap steps.
- Easy Performant Outline (a paid Asset Store package) is gone: the hole faces carry `Outlining/FaceOutline` (color,
  targets; `Outliner` switches it). Unity hardware statistics off (`submitAnalytics` 0).
- Firebase client code from the original (`Firebase Client`, `FirestoreBuildHandler`) is unused (placeholder key).

- Build 77 (a tester's asks): one Settings window (`V2 Interface/SettingsWindow`; the top bar's gear (the original's
  "settings-gears" sprite), Edit > Settings…): sections Preferences / Graphics / Keyboard shortcuts / Controller as a
  segmented bar in its title; each is the old window built into it (`PreferencesWindow/GraphicsWindow/KeybindsWindow/
  ControllerScreen.Fill(dialog)`, `Dialog.ResetContent` between sections); their `Open()`s open Settings at that section;
  the last section is reopened (PlayerPrefs `V2.Settings.Section`). Sketch on a part: "Show only this part"
  (`SheetEditor.Place` `SetOnlyThisPart`: other parts' renderers off and `FeaturePicker.Hidden` skips them; restored in
  `RestoreScene`; PlayerPrefs `V2.Sketch.OnlyThisPart`). Tests `settings.sh` (`cs/t_settings.cs`), `sketchonly.sh`
  (`cs/t_sketchonly.cs`). The tester's "became unresponsive" was the Save dialog hidden behind the full-screen window
  (its session log ends on Save; fixed in 76).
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

- Build 198 (growth plan phase 1, slice 2; NOT released): the Play page without a robot (`PlayPage.offered`: nothing built) shows
  the V5 Clawbot and "Play with the V5 Clawbot" (`SampleDrive.Begin(name, then)`: opens the copy, waits for its screws, then
  opens the game instead of driving); a build without a Brain gets the same button under what's wrong with it. Programming
  Skills gives the sample `PlayPage.SampleProgram` when it has none (it backs off before turning: the Preload in front of the
  claw keeps the Clawbot from turning, and `turn_for` 90 only turned it about 15 degrees in the game: a timed turn instead).
  "Play against bots" and "Robot library" are behind `PlayPage.ShowBots` / `ShowLibrary` (false). Only samples with a Brain can
  play a game: V5 Clawbot, Override Demo Robot. Tests: `p1.sh` (`playpage N`, `sample Open|Drive NAME`, `unsaved Save|Discard|
  Cancel`, `n new|say`, `speed 8` = time scale while stepping: a stepped frame is 1/240 s and captureDeltaTime does nothing).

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
- Build 200: Help > Suggest a feature and a home menu link: `CrashGuard.ReportDialog(true, true)` (idea + why, GitHub issue labelled "idea"). The saw's no-selection note says gear options appear once a gear is picked (#idea from a player who couldn't click them). Not done: moving the cut from one Transform-like handle (issue #40).
## Unsaved changes (build 214)
- `BuildsManager.HasUnsavedChanges` (the dot, the save question, `AutoSave`, `CrashGuard`, the Updater, Build together) used to
  compare only which parts there are and where (`ObjectData.Equals`): a change to nothing but a color, hole, insert, string turns
  or anything else in `states` was never seen as unsaved, so it could be lost. `ObjectData.SameLook` compares colors and edits too,
  part by part by `uid` (`BuildData.ByUid`): 344 parts take as long as before (15 ms), 838 parts 16 ms instead of 25.
- What counts as saved comes from the scene, never from the file (`BuildData.fromScene`): older files have no ids, colors or edits
  as they're written now. A build just opened counts as saved until it has settled (`BuildsManager.Settled`): at the first key or
  button pressed (`onAnyButtonPress` comes before any tool acts, so an early edit isn't swallowed), or after 2.5 s and 90 frames.
  A script that edits in that time without a press IS swallowed: tests must wait for "settling False".
- States are compared in any order of kinds (`SetToken` puts the one set last), decimals within 0.002. The color of an area with a
  skin on isn't compared (the skin is in `states`).
- What the app writes by itself after that goes through `Dynamics.SetOwnToken` / `BuildsManager.Rewritten` (ports given
  automatically, `ZipTie.Mend`, old elastics, what a robot program sets in Simulate): not the player's change. New code that rewrites
  a part's state on its own must do the same, or opening a build shows it as unsaved.
- A recovery copy (`LoadRecovered`) is unsaved until it's saved, whatever it's like (`t_openfile.cs` opens builds that way:
  use `t_openreal.cs` for File > Open).
- Test: `Tools/AgentTesting/unsaved.sh calm FILE...` (opened untouched, looked at, simulated: all "saved", the file untouched) and
  `unsaved.sh edits FILE` (each kind of edit alone, undone, redone, saved).
- Build 215: a recovered build shows its own name at once (it said "untitled.pbb" until saved: `BuildNameText` draws on
  `OnGenerateBuild`, which came before `LoadRecovered` set the path).

## Build 219: size box and the look of the view
- `SizeBox` (View > Size box): a box to fit in: sizes, "18 in cube", center on the robot, arrows on its faces, room left on each side;
  parts that stick out are outlined. Its card sits at the bottom left (`CardTop`; `ContextKeys` goes above it). Test: `cs/_view219.cs`.
- `ViewLook`: Even light (Shift+S: extra shadowless lights, as metal ignores ambient light), Hide interface (F10, Esc brings it back),
  Background color (Settings > Appearance > 3D view).
- Messages (`FeedbackDisplay`): a long one wraps beside the parts panel (it ran under it and its end was lost), stays up longer (16 letters a
  second) and a new message gets its whole time. `cs/_toast.cs` prints its size. Other tests: `cs/_screen219.cs` (Shift+S, F10/Esc, a size
  box arrow), `cs/_groupbtn.cs` (the Group button), `cs/_jamdrag.cs` (turning a jammed gear by hand: message and outline).
## Practice field (build 219, #45)
- View > Practice field: `V2 Interface/PracticeField` (card, placing, arrows, the measuring; `RobotReach` = the robot's floor, base and
  nearest point) + `Game/PracticePiece` (one goal, stake or piece copied out of the light field model, layer 2, no colliders, not a
  `SavedObject`: so not selected, saved, weighed, listed, exported or in pictures). Add an element: a line in `PracticePiece.Override`/`HighStakes`.
- The piece stands still in the world; "Gap" is live, from the front of the parts within 3" of the floor to its near side. The
  numbers go from a clicked spot (kept in its part's own space, so turning by hand moves them) or the robot's nearest point to the target.
- Destroyed while Simulate, a game, a replay or another page is up, and back after; off when a build is opened (`OnGenerateBuild`).
  It turns View > Field off while on and puts it back; choosing a field turns it off.
- Tested in Unity (Dec 31): all 24 pieces load with the FBX's heights (goal tops 3.25 / 5.77 / 8.77", rungs 18.2 / 32.2 / 46.2"), four sides, a clicked
  spot, Esc, an arm turning, Simulate, another build, View > Field, mesh count flat. Scripts: `cs/_practice.cs`, `cs/_prpick.cs` (real queued clicks).
- `Overlay.Text` labels are dark in every theme: a dark color (the light theme's `Theme.Text`) is drawn light on them.
