# Fields, games and scoring

Notes for whoever works on the code: the Override, Pinnacle and High Stakes fields, setup, scoring, replays, path planner, game pieces. Moved word for word out of `CLAUDE.md` on 2026-12-21.
Add new entries at the end. Newer entries win over older ones.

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

- Score reveal (`Game/ScoreReveal`, from `SkillsGame.Finish` instead of the old results dialog): the HUD goes, the
  camera circles the field (aimed above its middle so the field sits under the card), each `SkillsScore.items` entry
  (a scored pin half's middle, its points, kind, goal; the Midfield robot) lights up in turn with a blue glow (UI halo
  + the pin's outline) and its "+N" rises, then flies on a curve into the total at the top middle, which counts up as
  they land (a tick per point, its pitch climbing; slow at first, faster and faster: items light up 0.55 s apart,
  shrinking by 0.8 each; the count 0.16 s per tick down to 0.012 s); the camera sits about 61" out and 55" up, as if
  on the walls; then the breakdown by kind (count × value) and by goal ("Where"), the best line and Exit / Change start /
  Run again. Any key or click skips to the end. `OverrideScoring` fills `items`.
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
- Build 88 also: Loaders (`GameField`): the whole tube assembly but the black bracket (276-9250-032) slides `LoaderLift`
  8.6" (Appendix A's Loader drawing: top 14.37" -> 22.97"; `MovesWithTube`), its colliders use a slick material;
  `DressLoaders` draws the tube in "Field Clear" with Alliance-colored collars cut from the light model's readable tube
  (below 4.5" / above 12.45"). Keybind "RaiseLoader" (L) in the HUD's Update; refused in autonomous (SG11); online
  `Msg.Loader` (host relays). Cups (`ElementShapes.CupHalf`): 16 x 4 wedges per half; outer faces surround the drawn
  surface, inner faces never inside the hollow (pins nest at the model's height: `cs/t_cupfit.cs`, `t_pinsim.cs`).
  Sandbox: loose game elements in the build (`SkillsGame.IsGameElement`) collide with parts they start near
  (`elementColliders`; only one buried > 0.25" is ignored) and are FlexGrip elements (`cs/t_cupsim.cs`).
  Tests: `cs/t_loadershot.cs` (raise/look/shot), `t_mlrun.cs`.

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

- Build 190 (#32, a flap conveyor for the Toggles): `Toggle.touching` also takes `FlapLayer` colliders (flaps and band
  rollers held a Toggle "untouched", so it scored while held) and `TouchedByRobot` drops destroyed/switched-off colliders
  (no exit is sent). A roller of 8 flaps (3", 200 rpm, tips 1" into the bar's corner circle, turning upward into it) rolls
  a Toggle over to red; 1/2" reach or turning downward only knocks it ~10-17°. Test `cs/_flaptoggle.cs` (game running:
  make RPM DEPTH [N] / read / clear), with `t_openfile.cs` (demo robot), `_game.cs` open skills, `t_tflip.cs` start.
  Also from #general (no fix, no file): a low-strength 60T (`GEAR-Normal-60T`) has bolt holes only at +-0.5" (VEX-CAD's
  model too): wheels bolted at 1" (the HS pattern) go through solid plastic and spin free (`cs/_gearholes.cs`,
  `_gearopen.cs` (open grid by rays), `_boltin.cs`, `_wheelspin.cs`; bolted through its holes the 6-motor drive's
  screw-joint wheels drive).
- Build 206 (#34), stacks on Goals in Build: View > "Stacks on goals…" (or a placed Goal's right-click menu) opens
  `GoalStacks`: a row per Goal with -/+ and the height of the top above the floor, "All goals", labels on the field.
  - Field: `BuildField.SetStack` -> `GameField.SetStack` (GameField.Stacks.cs) copies the field's own Pins/Cups under
    `display`; kept per game in PlayerPrefs `V2.FieldStacks.<title>`. Only BuildField calls it, so games start by the rules.
    Depths measured in VEX's field model: a Pin 3.17" into a Goal, 3.14" per joint, so 3.35" more per piece. Max 12 (over
    40"; no limit found in the notes on either manual).
  - Placed Goals get real parts at the same depths (`StackPlaceDisplacement.For(depth)`), an undo step per click. Stacks
    placed by hand sit at the same depths since build 207 (next entry). A placed Goal
    stands on its base plate, 0.69" higher than on the field's tiles.
  - Simulate: `HeldStack` keeps a stack still until something else touches it (a Pin's hull is fatter than the Pin, and
    towers leaned and fell by themselves); `SettleStacks` gives the field's Goals a seat the hull fits.
  - Tests: `gs.sh "cmd;cmd" [shot]` + `cs/_gs.cs`, `simt.sh`, `cs/_bod.cs` (bodies while simulating: parts only move on
    Stop), `cs/_skl.cs` (Skills Goals).
- Build 207: pins and cups stacked by hand sit at VEX's depths too (`StackPlaceDisplacement.Depth`: 3.17" in a Goal, 3.14"
  a joint, so 3.34" a piece; it was 3.8", see build 112). Other pairs (pin on pin, cup on cup) still go to where the models
  touch. A build's pin collides slimmer to match (`ElementShapes.Socket`, `Turned`): its ends clear the cup's walls and its
  collar is a flat disc the cup's rim rests on. 12 high stands and settles under 0.1"; towers saved at the old spacing drop
  to the real height in Simulate and stand. Tests: `cs/_tow.cs` (towers), `_towr.cs` (how far each piece moved),
  `_stkpl.cs` (the real placing path with a virtual mouse). Not tested: the Move tool path.
