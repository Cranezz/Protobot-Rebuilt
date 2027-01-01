# Motion and Simulate

Notes for whoever works on the code: motors, gears, chains, string, bands, zip ties, pneumatics, wiring, linkages, the physics sandbox, lifts, sample robots. Moved word for word out of `CLAUDE.md` on 2026-12-21.
Add new entries at the end. Newer entries win over older ones.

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
- `Sample Builds/6 Motor Drive (3.25 omni, 360 rpm).pbb` (`MotionTestRig.SixMotorDrive` + `FinishSixMotorDrive`): the
  VEX Forum catalogue's flat 6m 360 3.25 layout, per side inner and outer C-channel 2.05" apart, 60T-36T-60T-36T-60T-36T
  in one line, wheels with 60T bolted on spinning on 2.5" screws, motors 600 rpm on normal shafts; ~60 in/s, 4.67 lb.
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
- `MotorControls.WatchClicks` ignores clicks while selection is blocked (a cable plugged into a motor took control of it).
  `InputEvent.Claimed` keeps C (color picker) and F (focus) from firing over a hole/screw; `Placement.PlaceNow`.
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
- Air (Build 79, `Motion/AirSupply`): each robot's tanks (TANK- parts: V5 200 mL, legacy ~90 mL; V5RC R25: 2 tanks,
  100 psi) are one supply for its cylinders. A move (key, `SetAir`) fills the end it moves toward from 0 psi: tanks and
  chamber equalize (Boyle, gauge), or with a legacy Pressure Regulator ("reg:" on it) the chamber fills to its setting;
  single acting retracts free. `Slide.psi` scales force (12 lbf at 100) and speed (sqrt). Fill pressure "psi:" on the
  tanks. No tank = unlimited at 100 psi. Devices window: Air tile + card (`DevicesPanel.Air.cs`: pressure live, Charged
  to / Regulator steppers, moves to half force). Test `cs/t_air.cs` (setup/sim/fire N/read): 1 tank 97.8 psi after one
  50 mm move, ~35 moves to half; 2 tanks + 60 psi regulator steady ~65 moves.
- Band previews (`Motion/BandPreview`): the placing tool and the band editor draw the real band mesh
  (`ElasticBand.BuildMesh`), not lines. Cables: V5 Smart Cable is flat modular cable 0.17" x 0.09" with round edges
  (`Wire.Flat`), and the routing tool previews the real cable and plugs (`Wire.BuildMesh`).
- `Sample Builds/6 Motor Drive with intake.pbb`: the 6-motor drive plus a 12" shaft across the front (upper hole row, z = 6) from a
  blue motor bolted outside the right outer channel, four 3" flex wheels (keys I/K). Game findings: the drive's 1.4" ground clearance
  stops lying pins going under it (a real intake needs a ramp/hopper), and the Toggles are ~13" up the wall (they need an arm).
- `Sample Builds/V2 Features.pbb` (made by `Editor/MotionTestRig` stations): chains of every kind (Normal 10T/48T/15T
  loop and 24T/40T, HS with an idler, 6P, tank tread, traction tread), three geared motors, a named drivetrain (sides
  set), a cylinder whose rod plate is grounded (its body moves), jointed plates and a grounded one, and
  `MotionTestRig.SprocketPlate` at z = 18: 20 sprockets on 14 shafts at three heights, 7 chains (HS, Normal, 6P with an
  inside idler) all driven by the "Sprocket plate" motor, and a C-channel arm on shaft collars. Rebuild it when features change.

- Build 74: port picker: the Devices window's port badge is a button (not on cabled devices or a valve-less cylinder)
  -> `Popup` of `V5Brain.PortChoices(d)` (smart 1-21, 3-wire A-H on the brain and each expander, who's on each) ->
  `V5Brain.SetPort(d, code)`: sets the part's "port:" token, a device on it swaps (same size) or re-fits; refused for
  cables. `V5Brain` skips switched-off motors (a build opened this frame: the old ones took the ports and the new ones'
  kept ports were overwritten). Test `cs/t_ports.cs` (set/reload/show), `t_portpick.cs`.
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

- Build 167 (a player's six-bar lift, "it's at the end of its travel" on a second hand turn): the original's
  `StateSystem` says a state changed 0.25 s late (`WaitOnChangeState`), so `Dynamics.Version` (and `GearTrain.Current()`)
  kept the gear axles from before the last turn and a turn started right after was refused at every step. `Dynamics`
  now also counts `OnStateAdded/OnUndo/OnRedo` at once. `MotorRunner.Apply` splits a closed linkage's turn into steps of
  at most `MaxLoopStep` 2° (`ApplyStep`; a 30° jump could land the solve on another way to close the loop). Tests
  `cs/_bigstep.cs` (steps in one run on the 6b4b's lift shaft; Temp/bigstep.txt, Temp/bigtag.txt dumps the loops),
  `_rotparts.cs`, `_rotline.cs` (each driven body's pins off its rotor's line).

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
- Build 200 (#37): polycarbonate pieces ("POLY-" ids) get boxes that follow their outline in `Sandbox.PlateBoxesOf` (flat sheet under 0.3": a 64-cell grid of the face, small holes close, one box per merged rectangle at the sheet's real thickness; bent: voxel surface in cells ~longest/28, boxes merged in 3D; over 96 boxes or a plain rectangle = the old hull). Test `cs/_plateboxes.cs` (L 2 boxes, cut-out 4, bent 8, flat hull).
- Build 201 (#38, #39): a tight zip tie holding a gear axle in mesh with a pinion acts like a bearing in Simulate; a chain first stage with a continuous rope (any number of posts) is held as a cascade coupling, and a chain tie no longer keeps slip from a hard stop.
- Build 201 (#38, the #35 player's lift with its 60T gears' standoff zip-tied to the pinion's shaft instead of run through the
  towers): a tie round two posts apart was only a strap limit (`MakeTies`), so the standoff dropped round the pinion shaft,
  the gears left the pinion and the lift fell apart. `ZipTie.MeshPairs`: tight ties whose posts sit on the lines of two gears
  in mesh. `Sandbox.TieRide` joins the axle that doesn't turn to what holds the other gear's axle (that axle, or the motor /
  bearing its shaft turns in), so the gears turn on the frame as through a hole; no strap limit for those pairs
  (`MeshTieCount`). A tie round two turning shafts stays a limit. The orbit a real tie allows round the other shaft isn't
  simulated. `HeldCheck` counts such a tie as holding the axle. Reporter's lift: 13.9" to 41" and back, mesh drift < 0.08".
  Tests `Tools/AgentTesting/lift38.sh` (LIFT38 = the build; open / rotors / sim / bodies / "lift P" / "watch N" / stop),
  `cs/_b38.cs`.
- Build 201 (#39, the #29 player's lift re-rigged: chain first stage, then one continuous rope over five posts: tower top
  idler, stage 1's top, stage 2's bottom and top, stage 3's bottom): only three-post ropes were cascade couplings
  (`Sandbox.Cascades.cs`), so this one was left to the stop walls, and its level first span held the chain-driven stage
  1 shaking in place (~0.6" up, bodies 1-12 in/s back and forth). `MakeCascadeRopes` takes any number of posts: each
  post's stage ranked, the stages it visits (consecutive posts on one stage count once) at least three, each a rank
  above the last and slid on it, slides upright, a level span between two stages; `CoupleCascades` sums each post's
  J (its span in's direction minus its span out's) per stage (`CascadeRope.owners`/`of`). `CascadeManyOff` = three posts
  only. Lifting it then showed the chain tie keeping every inch of slip: held up against the top for 10 s it owed 256"
  of chain and J did nothing; `MoveChainTies` now forgets slip past the 0.5" it counts (`ChainSlipKept` = old). Result:
  stage 1 +12.5" (its slide), stage 3 +24.5", back down to the built heights, still at the top and bottom. The rope's
  wraps round its posts aren't in the coupling's length (center to center): at the top it reads "stretched 1/4"".
  Tests `Tools/AgentTesting/lift39.sh` (LIFT39 = the build; open / sim / "hold K" / "hold J" / free / read / ropes /
  "watch N" / old / new), `cs/_b39.cs`, `_b39rope.cs`, `_b39tie.cs`, `_b39flags.cs` (Temp/b39flags.txt "M S").
- Build 202 (#41, #42): `GroupManager.GetGroup` skips destroyed neighbours so Simulate starts after parts are removed/undone in a shared build; View > Field shows in Build together (placed once the shared build has loaded).
- Build 209 (#47): a chain run in Build (Devices panel, a motor's Run, turning by hand) stays on its sprockets. `Linkage.Analyze`
  gave a chain to the body most of its *sprockets* were on: one sprocket at each end is a draw, the driven one won, and
  `MotorRunner` turned the chain round with it; the ends of the zip ties on it went along, too long to draw, so they looked
  gone. Now a chain goes with what its sprockets *turn in* (`Linkage.ChainHolders`: the bearings); `FindCarriedChains` takes
  one along whose sprockets all turn in an arm that is swung (or hang from it); `FindLoops` never keeps it in a driven body
  it only runs over. `ZipTie.Attach`: a point on a chain's links belongs to the chain, a round post never does, and not to a
  sprocket whose box covers the standoff beside it. A tie whose parts weren't in the physics yet when its build opened looks for them again (`Looks`, up to 60 frames later: it held
  nothing in Simulate about every other time). `ZipTie.Mend` (from the second look) puts a chain end lost by
  208 or older back on the chain beside the tie's other end. Tests: `Tools/AgentTesting/chainrun.sh` ("run c0 90": how far
  the wraps come off, what the chain and each sprocket turned), `cs/_armchain.cs` (a chain on `t_tens`'s swinging arm).
  `gate2.sh`, `batch.sh` = numbers to compare before and after a change (they work on copies in `Temp/pt`, taken again from
  `Temp/pt/orig` each time: autosave writes into an opened copy).
- Build 212 (#48): string wound on a pulley piles up in its groove. An end on a pulley that turns with a shaft counts as a drum
  (`StringUi.IsDrum`), and its turns were laid side by side like a winch drum's: 3 turns of VEX rope are 0.39" wide, the pulley
  0.375". `StringUi.GrooveTurns` = where each turn fits between the flanges (read from the pulley's own shape, layer by layer);
  `StringPath.Of` lays the coil there and the string comes and goes at the groove's middle. Radius, wound length and pull are
  counted as before (`WindPerDegree`, the simulator). A new end on a pulley starts with 1 turn, and the Turns stepper stops at
  what fits. The Winch Drum, shafts and standoff winches are unchanged. Test: `Tools/AgentTesting/cs/t_strs.cs`.
  `strs.sh` = 1, 3 and 6 turns of each kind; `cs/_strturns.cs` clicks the stepper.
- #61 (build 218's report): a drum made of stacked gears held together by screws round the shaft, with nylon spacers on the screws
  between the gears, wasn't a winch: an end clicked on a spacer was tied round that one spacer (only screws and standoffs made a
  ring), so it never wound in the build or Simulate. `StandoffWinch.Convert` now takes a spacer (or collar, washer, nut) on a ring
  screw or standoff turning with the same shaft as a click on that screw (`PostUnder`): the drum is the ring, its radius counts
  the spacer's outside. Reopening needs nothing new (`HubAt` finds the ring by its screws). Strings saved before stay tied (drag the
  end onto the spacer again). Tests on the reporter's build (local only): `cs/t_winch61.cs` (the player's clicks, make, sim, drive
  one motor, read), `cs/t_winch61lift.cs` (a string from the spacer drum over the tower's pulley to the middle stage: it rises its
  12.5" travel and comes down again).
  The two winch motors of that build face each other: drive ONE of them (`drive 1 0`), with both at the same power they hold each other still.
- Build 219: pull-down strings checked on the same build (`Tools/AgentTesting/pull219.sh FILE [none|"tie 3"|"drum 1"|"drum -1"]`, `cs/_pull219.cs`):
  a string tied from the tower to the stage stops it when it's tight, and a second string on the same drum wound the other way pays out
  while the first lifts (12.5" up). `Describe`/`Slack` counted neither the turns nor the string the simulation winds (only tests read
  them there: the string panel is hidden in Simulate): `StringLine.windShift`, `Describe` uses `TurnsNow`.
- Build 219: robots that rolled or crept by themselves in Simulate. Two causes. (1) `Turn` set an arm's or shaft's speed about its pivot without giving
  the frame the opposite push when its weight is off the pivot (`Spin` now returns how much its travel changed; `SpinBackOff` = before): the
  demo robot slides 0.05-0.1" while its arm works instead of up to 0.35" (`arm219.sh`, three runs each); about one run in five of `drive195.sh`
  still slides 1-2", before and after: not found yet. (2) The floor's grip sent through a STOPPED drive train (`gripThrough`) overshot its
  light shafts and flipped its speed every step (±0.4 in/s, a cycle that keeps itself going, never still enough for `HoldStill`); a reported 6
  motor robot stood shaking or rolled off at 7 in/s. A stopped train whose turning flips now takes the floor straight at its wheels for 24
  steps (`Train.shaking`, `ShakeStopOff` = before). Driving is the same (`slide219.sh`). Small loose parts (< 0.05 kg, no joint) have
  rolling resistance (angular damping 3). Tests: `roll219.sh FILE "SWITCH=0|1"...`, `who219.sh`, `chatter219.sh` (speed flips frame by
  frame, `cs/_flip219.cs`), `cs/_setany.cs` (any of Sandbox's test switches). The app's "Make a free account" window can open during a long
  test and Simulate then refuses to start: `cs/_notnow.cs`.
- Build 212 (fixed in 215, below): the sample "Cascade Lift (chain)" flies apart in Simulate about one start in four (208's code 12 of
  40, build 212 9 of 40; Simulate builds the same 73 bodies and 30 joints in both). `Tools/AgentTesting/flyapart.sh NAME N` counts it (one
  run proves nothing), `cs/_simdump.cs` writes down everything Simulate built, to compare two versions of the code.
- Build 213 (#39, #47): a lift pulled by a zip tie on its chain sometimes stayed down for a whole Simulate session. In the first build
  opened after the app starts, a tie could look for its chain before the chain was laid out (`ChainLoop.Path` not valid yet), and the
  sprocket beside it took that end; the later looks only tried ends that had nothing. They now also take back an end on a chain's links that
  isn't on the chain (`ZipTie.LateUpdate`, `taken`). Tests: `cs/_tieforce.cs` does it on purpose (hands the ends to the sprockets),
  `stuck39.sh N M` counts stuck lifts over N fresh Play sessions, `cs/_probe39.cs` = what each tie holds and Simulate's chain ties.
- Build 215, the chain lift sample flying apart: an open chain with both ends on one stage was two runs, each held by two walls (at the
  sprocket's rim and at the stage), each moved by half of what the run was out. Nothing made the two pull alike. Driven onto its bottom
  stop, 25 lbf of motor became 2400 lbf of chain in 0.3 s and the slides gave way (5 runs of 5 when driven down first); and 5 lbf of rubber
  bands crept the stage up against motors stalled at 39 lbf, pulling the light sprocket shaft 0.3" off its axle. Capping the walls' pull
  stopped the first, not the second. Now one joint from the sprocket's shaft drives the stage, as a zip tie's does (`Sandbox.ChainRuns.cs`:
  `CoupleRuns`, `MoveRun`), no harder than `ChainRunMargin` (1.5) x the motors' stall pull; the walls stay slack. A joint's `currentForce`
  leaves its drives out, so the pull shown comes from `RunForces`. An open chain whose ends are on two different bodies keeps its walls.
  Tests: `slowdown.sh on|off N` (onto its bottom stop, up, down again; off = the walls), `flyapart.sh`, `cs/_simon.cs` then
  `cs/_runphys.cs` (Temp/runphys.txt up / down: stage and chain speed, shaft off its axle, slack, pull) or `cs/_flytrace.cs` (every
  joint's force before a failure). Run 30 or more: 6 good runs in a row meant nothing. Never run two of these at once: they share one Unity.
- Build 215, #57: a railless lift whose channels stand side by side, edge to edge, with no string: neither `cut` nor `beside`, so nothing
  guided its stages and they fell off sideways. `Guided` (`Sandbox.Interlocks.cs`): each stage's bearings and spacers reach into the
  other's channel at two places 2"+ apart, and no joint ties the two bodies together (`HeldTogether`: an arm folded along its tower has
  hinges). They get the same slide joint, ending where the stages' own spacers, standoffs and bearings meet (`HardStops`). Also spacers and
  standoffs that start out touching side by side keep colliding (`RestOnEachOther`), so an arm built resting on its hard stop stays on it;
  two end to end on one screw don't. Tests: `cs/_sp57.cs`, `cs/_push57.cs` (pushes the stages up), `cs/_rest57a.cs` then `_rest57b.cs`
  (a bar on another's standoffs: drops 0.33" by the old rule, 0.04" now). `GuidedOff`, `StopsOff` for tests. Physics only steps after the
  call that starts Simulate returns: start it in one script, measure in the next.
  Of 16 reported robots the guided stages change only #57's; the resting spacers also touch three others (`cs/_stopson.cs` then
  `cs/_abmove.cs`, rule off and on: the same travel). `eachbuild.sh SCRIPT FILE...` runs a script on a copy of each build under its own name:
  Autosave wrote the open build back over a copy whose name was reused, and every build measured was the first one.
- Build 216: motors stalled against a chain lift's stop counted turns the shaft didn't make (13 rpm backwards, 2 turns after 9 s, in the panel and
  `get_position`): the solver leaves the shaft a speed it doesn't turn by. `RunTurned` (`Sandbox.ChainRuns.cs`) gives those trains' `Level` from the
  shaft's real turn. `cs/_shaftturn.cs` (real turn, by its speed, motor count), `cs/_turns.cs` (count and height). Other joints under a
  stalled motor may do the same a little (0.02 turns a second with the old walls): not looked at.
- #58: a rope tied to a railless lift's tower, up over a pulley on the stage, down round another and back up to the tower (ranks 0,1,1,0)
  jumped about in Simulate when the lift ran: as stop walls (frame the tower, walls on the two pulleys, 0.005 kg bodies) the pulleys spun
  at 400 rad/s, 98 lbf in the rope, the robot walked 1-4". Its length hardly changes as the stage moves until a span lies level near the
  ends of the travel, where it stops the stage, and walls can't hold a level span (build 189). `MakeCascadeRopes` now also couples a
  rope going out and back between two interlocked stages joined by a slide (`loop`, no level span needed, no drum possible), and
  `CoupleCascades` pulls such a rope only along the slide (`CascadeRope.slide`): coupled in 3D its level span pulled the stage sideways
  against the slide and the robot flipped. Result: base within 0.05" over two cycles, stage stops at the same height each run.
  Other ropes are unchanged (samples and 5 reported cascades, `frames58.sh` with `cs/_s58flag.cs` 1/0). Tried and dropped: on a tie,
  taking for the frame the body the pulleys turn on (still 136 lbf spikes). Tests: `loop58.sh FILE [0|1] [N]` (1 = `CascadeLoopsOff`),
  `cs/_s58.cs`, `cs/_s58pos.cs`, `cs/_s58hide.cs` (takes the strings out); `DebugStrings` adds each coupling's step to `CascadeRopesText()`.

## Build 219: lifts in Simulate, and "Can't turn"
All of it is marked `V2 (build 219)` in the code; switches named `…Off` are for tests. Test robots are copies of players' builds, kept out of git.
- An end wound on the shaft that runs the lift's chain runs with that chain; equal sprockets on one chain (and a lift's two sides geared to
  one pinion) are locked to turn alike, or the sides drifted apart. A drum's lead is what its rim really turned (`drumTurned`,
  `DrumLeadOff`): a stalled motor reads as 1700 rad/s on a light shaft.
- `HingeWeights` (`SharesByLoad`): a drive's push is shared by what each shaft turns, not alike: the pinion got 92% of it and geared
  lifts fell out of step. Tests: `drift219.sh`, `sync219.sh`, `long219.sh NAME [UP]`, `links219.sh`.
- Standoffs with no screws set exactly between two parts' holes hold both (`StandoffRide`); a sensor its shaft goes through stays with
  the frame (`SensorsRideOff`); a nut in the next channel guides it like a spacer (#63).
- String tool: a click on the shaft inside a ring of posts goes round the ring (a winch of standoffs); an end on a post something turns winds.
- Turning a lift by a gear that can't: the message names the part and screw holding it and outlines them (`GearSystem.jamParts`, `Rotor.heldBy`).
- `jams219.sh FILE...`: where a double reverse four-bar snags. One reported lift snags at -17 degrees: its pivot spacers wedge on a screw.
- Everything in one run: `sims219.sh OUTDIR` (about an hour, one Unity).
- #66 (reopened after 220): a DR4B whose stages are tied only by two gears meshed on its middle bar drifted out of step more every
  trip. `Sandbox.TwistAbout` (the per-step turn that `GearLink`, the "mesh" couplings and chain ties add up) used `ToAngleAxis`, whose
  acos(w) reads 0 for a step under ~0.05 degrees: slow turns weren't counted, faster ones short and unequally, and the gear joints
  pulled the gears to those counts. Now 2 atan2(vector part along the axis, w) (`TwistOld` = before). Test rig: `dr4b66.sh [OLD]
  [CYCLES]` (`cs/t_dr4b66.cs`: plates, 60T gears, tower motor; steps the physics exactly, `cs/_trains66.cs` lists trains and frames):
  old -1.1, -2.7 ... -7.2 degrees after three trips, new within 0.07 over five and live. Note: in a motorless gear train on a middle
  bar, `HingedTo` gives one gear the tower as its frame and the other the middle bar (fine while the bar stays parallel).
  Stepping with the editor paused: set `MotorDrive.Command` too (Update copies `Manual` into it).
- #53, a picture on the V5 Brain's screen (`Devices/BrainPicture`, on every BRAN part by `Dynamics.Attach`; tested Dec 31 with `cs/_brainpic.cs`, `cs/_brain2.cs`):
  Devices > Brain screen card, last on the page (`DevicesPanel.Brain.cs`, not while simulating) or right-click the Brain. The file is fitted into
  480 x 240 (EXIF turned, black round it, cropped only when nearly 2:1) and kept as token `screen:<base64>` (PNG, or JPG when over
  30 KB), so undo, copies and build files carry it; older apps ignore the token. Drawn as an Unlit quad (480 x 272, the picture in
  its middle) over the model's screen: local x -1.70..2.11, z +-1.09, glass y 0.541, rim 0.556; read with the power button on the
  right, right = -X, up = -Z. Simulate's copy shares the material, so its texture is swapped for the program's screen
  (`ProgramScreen`: pixels + texts through a hidden camera, 10 Hz, only when it changed) while a program has drawn something.
  `BrainPicture.Without` keeps it out of online matches and replays (own photos to strangers); Build together sends it.
  `Dynamics.TokenIn` reads tokens in place now (splitting a 40 KB state on every read was garbage).
- #46, motor card: Stopping = Coast | Brake | Hold in view (was one stepping button whose label didn't follow: the panel's
  `Signature` left it out); Sandbox already ran all three. Key speed is out of 127 (`Controls.KeySpeed`/`SetKeySpeed`), dragged or
  typed. The `speed` token is still a share of full speed (0.75 = 95), so old builds run the same; it's only rewritten when the
  number really changes. A drive motor's card shows it too ("Top speed"). Tested: `cs/_motorcard.cs`, `cs/_armmode.cs` (arm up, let go:
  Hold and Brake stay, Coast sinks).
- Not done: `WirePorts` may have the Brain's two port rows swapped (1-10 should be the top row); changing it moves old builds' wires.
- Build 221: gears on a four-bar's middle bar stay in step in Simulate (#66): each step's turn is read from the quaternion's vector part, not ToAngleAxis.
