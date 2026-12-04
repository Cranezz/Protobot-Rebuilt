# CAD import: bringing a robot over from another CAD program

The goal (the owner's ask, 2026-12-03): let a team move a robot they started in Fusion, Onshape, Inventor or
SolidWorks into Protobot partway through a build. The draw is Protobot's driving simulation. The robot should come in
as real Protobot parts (so it has holes, weights, motors and gear trains), keep the team's own changes (a channel cut
at an angle, a drilled plate), and move the way the team designed it.

## 1. The approach: recognize shapes, don't map part files

The first idea was to download every CAD program's VEX parts library and map each library file to a Protobot part.
That doesn't work well for three reasons:

- **Exports lose file names.** STEP, glTF, 3MF and OBJ files carry each body's name, but the name is whatever the team
  or the library gave it. It's often "Body12", "C-Channel 1x2x1x25 (3)", or a part number in one of several schemes.
- **Libraries differ.** Fusion's VEX library, Onshape's, VEX-CAD (Inventor) and the SolidWorks library model the same
  part with different detail. One example is a collar with or without its set screw.
- **Team changes break any mapping.** A cut channel is not a library part any more.

So the importer recognizes **shapes**:

1. Each body in the file gets a `ShapeSignature`: volume, area, box along its principal axes, and radii of gyration.
2. These are compared against the baked signatures of every Protobot part (`Resources/Parts/Signatures.json`, 702
   entries, made by Tools > Protobot > Bake Part Shapes). Sized families (channels by hole count, shafts by length) are
   sized from the body's length.
3. The best few candidates are made live and fitted onto the body. The fit is a coarse search over turns, then
   point-to-surface refinement (`Recognizer`).
4. The fit says what kind of part the body is:
   - **Exact match:** the plain part.
   - **Fits, but part of the model is missing:** the part cut with the saw's own code. Each cut is a plane found from
     where the body ends. A channel cut square or at an angle comes in as a cut Protobot channel.
   - **No good match:** a custom part made from the file's own mesh (it keeps its shape, gets holes from `HoleScanner`).
5. Names help only as hints: "motor" or "11W" in a body's name lets a motor modelled differently be placed by its box
   (`AimSocket` and `SettleOnHoles` then line it up with the shafts and holes it sits on).

Result on the team file (Fusion DR4B, 75 bodies): 67 VEX parts recognized, about 37 s, with live progress
("N of M pieces · name").

## 2. Formats

| Format | Read in the app | How to export |
| --- | --- | --- |
| glTF / GLB | yes (y up) | Onshape: right-click the assembly > Export > glTF. Blender, many others. |
| 3MF | yes (z up) | Fusion: File > Export > 3MF (keeps bodies apart). |
| OBJ | yes (one group per body) | Fusion, Inventor, SolidWorks. |
| STEP | not yet | Every CAD program. `Tools/CAD/step_to_bodies.py` (OpenCascade, outside the app) converts it to GLB. |

The window has an **Up axis** button for files whose up axis isn't the format's usual one.

**Onshape note:** a zip of per-part STEP files (one file per part, each at its own origin) can't be assembled. Export
the **assembly** as one file instead.

**STEP in the app (later):** STEP is what every team can export. Reading it needs a B-rep kernel. The options are
OpenCascade (LGPL; Protobot is GPLv3, so it can be bundled as a separate library) or a small STEP reader for the
faceted subset. This is the next phase.

## 3. Mates: what they do, not what they're called

The owner asked: "check mates based on what they do, like a concentric mate places a screw but lets it rotate, or if a
C-channel has multiple mates to join it together it places enough screws to keep it from moving, but just the minimum."

### Layer 1 (built): mates worked out from geometry (`CAD Import/Fastening.cs`)

The file formats above carry no mates, so the importer infers them from the parts:

- **Hole lines.** Holes that line up (coaxial within 0.04") with faces touching (within 0.03") make a line. Only
  screw-size holes (0.15" to 0.27") count. A line a shaft or screw from the file already goes through is left alone.
- **Fewest screws.** For every two parts sharing lines:
  - two lines that aren't in line hold the pair still, so it gets two screws (the farthest apart);
  - lines already chosen for other pairs count first, so a stack of parts shares screws;
  - one screw on a line through several parts holds them all.
- **Pivots (a concentric mate).** A pair that shares only one line is a pivot only if a bearing is on that line: the
  screw becomes a joint screw ("joint:1"), which turns. Without a bearing, one screw holds it rigid. In CAD, a channel
  held by one screw is far more often drawn rigid than meant to turn. Example: a tower held at its foot by one screw
  would fold in the simulation.
- **Gaps.** A bearing's line can reach across a gap of up to 1.25" to the next part's hole. Teams leave pivot spacers
  out of CAD. The joint screw goes through the gap. Spacers are not added yet.
- **Mechanisms.**
  - Moving parts are what's locked on a shaft (gears, wheels, sprockets, collars), plus pieces bolted to them, plus
    what's joined to those without passing through the parts the shafts turn in. A bar on the same shaft as a gear and
    screwed to it once counts as bolted: the shaft is its second line.
  - **Four-bar corners.** Where two moving pieces of structure cross at an angle with lines along a shaft's axis, the
    crossing is a corner of a four-bar. Channels crossing square line up 4 or 5 holes at once, and screwing those solid
    jammed the gears. Each corner gets one joint screw, on the bar's middle line nearest its end.
  - **Free ends.** A moving bar joined to nothing that holds it up pivots where its end hole lines up with the frame
    (across a gap, along a shaft's axis). This covers a four-bar's lower bar whose pivot screw the file left out.
- Screws and nuts are placed by QuickPlace's C code (`QuickPlace.FastenAt`, quiet mode, one undo step with the parts).
  `until` stops a screw across a gap at the far part.
- The import window's **Add screws** switch (on by default) turns all of this off.

**Tested on the team's DR4B (`Tools/AgentTesting/cadlift.sh`).**

- 6 shafts and 26 parts turning with them. The four-bar corners and the free lower bars give exact parallelograms:
  - shaft at (7.23, 12.05), lower pivot (7.22, 9.05);
  - link pivots (-6.78, 12.05) and (-6.78, 9.05), the same on both sides.
- In Simulate the motors swing both arms together (within 0.5°) from +55° to -56° against the tower. The brake holds
  them when stopped.
- Before these rules:
  - plain single-screw pivots at the base made the module explode (bodies thrown at 1,000 in/s);
  - screwing the crossings solid jammed the gear train ("Gear is fastened to two shafts that turn differently").

**Limits.**

- The mechanism check (Robot > Mechanism check) treats a four-bar as free spinning: it doesn't model linkage arms yet.
- Rubber bands, chains and string in the file aren't recognized: they come in as custom parts or are skipped.
- A team's real pivot may differ from the inferred one when the file is ambiguous. The user can change a joint screw
  with right-click > Joint.

### Layer 2 (built, build 137): the CAD program's own mates

Player guide: `Docs/Importing a robot from CAD.md`. File > Import robot from CAD… opens a chooser
(`CAD Import/CadSources.cs`) with one card per program:

- **SOLIDWORKS / Inventor (Windows):** `ProtobotCadBridge.exe` (`Tools/CadBridge`, .NET Framework, COM late binding;
  `dotnet build -c Release -o out`; a Windows player build copies it to `<app>/CadBridge` through
  `Editor/CadBridgeCopy`) reads the open assembly (or opens the chosen file) through the program: every component's
  mesh in world space and every mate/constraint with its entities (SOLIDWORKS `IMateEntity2.ReferenceType` +
  `EntityParams`, MateInPlace = grounded), and writes a `.pbcad`. Protobot runs it and reads PROGRESS / DONE / ERROR
  lines from its output (`CadSources.Bridge`). Inventor is written but untested (needs an Autodesk sign-in).
- **Fusion (Windows/Mac):** a script (`Resources/CAD/ProtobotExport.py.txt` + manifest) Protobot copies, after asking,
  into Fusion's Scripts folder with the export folder filled in. Run from Utilities > Add-ins > Scripts and Add-ins >
  ProtobotExport; it meshes every body (cm -> inches in the importer), reads every joint and as-built joint (type,
  occurrences, origin, axes) and rigid groups, and saves a `.pbcad` in persistentDataPath/CAD Exports, which
  `CadSources.FusionWatcher` picks up (every 1.5 s while set up). Untested in Fusion (needs the user's sign-in).
- **Onshape / anything else:** glTF/GLB, 3MF, OBJ as before (layer 1). Onshape's REST API would need each team's own
  API keys: not done.

`.pbcad` (`CadAssembly`): a zip of `assembly.json` (parts with mesh ranges, mates {type, a, b, origin, directions,
entities}, grounded, rigid groups, notes, up, source) and `mesh.bin`.

`MateSolver` turns the mates between each pair into what they leave free (each mate is rows on the relative turn and
move; the null space is Rigid / Revolute / Slider / Cylindrical / Free). `Fastening.FromMates` (`Fastening.Mates.cs`):

| Mates leave | In Protobot |
| --- | --- |
| Nothing (fastened, lock, rigid joint, or enough mates) | screws through shared holes, the fewest that hold; no shared holes: held as modelled (`CadHold` "held") |
| One turn on holes | a joint screw per run of holes on the line (gaps over 1" are separate pivots; spacers left out) |
| One turn with a gear/wheel/sprocket/motor or 1/4" square (HS) holes on the line | an axle (added if the file has none; "kept" with what it goes through) |
| One turn with no holes on the line | a pivot with no screw (`CadHold` "cadpin": Linkage pins + Sandbox hinges) |
| A slide | interlocked C-channels become Protobot's railless slides; anything else is held |
| Grounded | rigid to other grounded parts it touches |
| No mates, touching | held as modelled, unless both are on one axle |

Rigid groups (Fusion rigid groups, SOLIDWORKS sub-assemblies with no mates of their own) make their pairs rigid.
Held parts are listed in the Inspect tab ("Held from CAD"). Test: `Tools/AgentTesting/cadrun.sh "import PATH Z"`
(`cs/t_cad.cs`), `cs/_cadderive.cs` (a mated `.pbcad` from a guessed build), `liftheld.sh` (the DR4B in Simulate with
its tower held: the file has no drivetrain under it, so it falls over otherwise): mated and guessed both swing both
arms up 56-57° together and back.

## 4. Keeping the team's own changes

- **Cut parts:**
  - square cuts of channels/angles on a gap between holes become generated parts;
  - square shaft cuts become exact shafts;
  - other cuts become the full-length part cut with `PartCutting` at the planes found from the body. They're saved
    as "cut:..." state, so they reopen the same way.
- **Drilled or otherwise changed parts:** not yet. Today they match the plain part when the change is small, or come in
  as custom parts (their own mesh) when it isn't.

## 5. Files

- `CAD Import/CadImporter.cs`: the window (File > Import robot from CAD…), reading and placing.
- `CAD Import/Recognizer.cs`: shape matching and pose fitting.
- `CAD Import/ShapeSignature.cs`, `CAD Import/PartSignatures.cs`: signatures and the baked table.
- `CAD Import/Fastening.cs`: mates (screws, pivots, mechanisms).
- `CAD Import/CadTest.cs`: test hooks.
- `Custom Parts/ModelImport.cs`: file readers (OBJ groups and 3MF objects become separate bodies).
- `Tools/CAD/step_to_bodies.py`: STEP to GLB outside the app (OCP).
- Tests:
  - `Tools/AgentTesting/cadrun.sh [-c] CMD` (`cs/t_cad.cs`: recognize / place / cuttest / window);
  - `cadwin.sh PATH` (the real window);
  - `cadlift.sh [-c]` (import the DR4B, list pivots, simulate: the arms' angle against the tower).
