# CAD import

Notes for whoever works on the code: importing robots from other CAD programs, and build 140's drive check and fasteners. Moved word for word out of `CLAUDE.md` on 2026-12-21.
Add new entries at the end. Newer entries win over older ones.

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
