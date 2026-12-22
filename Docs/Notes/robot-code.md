# Robot code and sensors

Notes for whoever works on the code: Python/C++/Blocks interpreter, VEX, PROS, LemLib and EZ-Template APIs, the code window, vision, GPS, odometry. Moved word for word out of `CLAUDE.md` on 2026-12-21.
Add new entries at the end. Newer entries win over older ones.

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
