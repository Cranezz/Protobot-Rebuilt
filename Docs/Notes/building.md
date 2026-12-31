# Building tools and parts

Notes for whoever works on the code: parts and their models, placing, saw, drill, bend, mirror, move, measure, polycarbonate, custom parts, inserts. Moved word for word out of `CLAUDE.md` on 2026-12-21.
Add new entries at the end. Newer entries win over older ones.

- `HoleScanner` (V2): six axis views plus one per big slanted flat face (the part turned to look at it), and each
  hole's smallest box at any turn, so turned square holes and holes on angled legs (bent gussets) are found.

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

- Saw (key 4, `Tools/Saw Tool/PartSaw`): click a part, a cut plane appears through its middle with a dimension from
  the part's end along the part (`measureAxis`, kept when tilting) to the plane's centre, the angle from square beside
  it (click/options to type, `SetTilt`), an "All parts" switch (every part the endless plane goes through by its mesh points, connected or not, is
  outlined and the drawn plane grows to cover them (`UpdateCrossed`, `drawCenter/drawHalfU/V`); cut in one undo step;
  parts held in a moving `Pivot` are left alone), plus legs along the part's axes to the plane's centre (each typeable,
  `Dimension.Legs`); one handle (build 205, below; 1/16" and 5° snapping, Shift free), click the value to type a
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
    pattern, move, copy, rotate, scale; construction (Q), delete; Smart Dimension (D); Add a part, Convert edges; Relations;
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
    (`PlaneToCanvas`/`CanvasToPlane`, zoom recomputed per frame). Convert edges (was "Convert entities"; `SketchProject`): an edge or hole,
    a face, a whole part, "the face I'm sketching on", or every edge/hole within a distance; edges come in as purple
    fixed reference (construction) lines unless switched to cut lines, holes as cut lines so a piece drawn over them
    gets them (a hole counts while its depth reaches the face). Make piece puts the piece on the face
    (`PlaceOnFace`, one undo step) or moves the piece being edited; leaving or closing restores the camera and
    interface (`RestoreScene`).
  - Build 203 (#44) Add a part (`.Guides`, `.View3D`; `SketchData.guides` = `GuidePart`): whole part models shown with
    the sheet, flat or turned (Right-drag; a stage far away on layer 15 drawn to a texture, `RenderStage`; on the robot the
    scene itself), moved by dragging, arrows, typed X/Y/Height, 90 degree or typed turns. From the build (pick, or the
    parts touching the piece in their real place: `EditInPlace`/`Show(part, piece)`) or the parts list. "Cut where they
    overlap" = `PartOverlap` (every triangle clipped to the plastic's thickness and dropped flat, joined into outlines (`Areas.Outline`) on
    a worker; "Whole outline" = the whole part seen from above; clearance = an offset) then `CurveFit` (runs of short
    lines back to real circles/arcs). Guides are kept with the sketch only so a reopened piece can be cut again; they are
    never exported, counted or built. `GuideModel` caches a part's mesh by id + state.
    Convert edges was slow and ragged because every merge compared all lines with all others and arcs stayed as dozens of
    lines; now hashed, curves fitted, only edges in sight, and a part's rim can be picked from just outside it.
    VEX standoffs are hexagonal, so theirs is a hexagon; "Where it's inside" can be ragged inside a motor or brain (its
    insides are modelled): use Whole outline. Tests: `ge.sh`, `conv.sh`, `pc.sh`, `cs/_hover.cs`, `cs/_simhole.cs`.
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
- Sketch open ends: an end lying on another curve (a T after trimming) isn't open. Import: holes the scanner finds
  that aren't round or a plain box get their exact outline (`ImportDialog.ExactShape`).
- Every part must have a readable mesh for the saw/drill (the original's models and the baked VEX meshes are).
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
- Tool hints by the mouse: `Overlay.MouseText` (below-right of the pointer, kept on screen); overlay labels grow to their
  lines (they were 24 px: a second line was cut to "...").
- `PartsManager.DestroyLoadedObjects` switches parts off before destroying them (a build opened over one with parts in
  the same places had its screws find the dying holes: MissingReferenceException spam); `HoleDetector` drops null holes.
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
- Parts cost (Build 79, `Builds/PartPrices.cs` + PartsListWindow's Weight/Cost switch and "What to order…"):
  `Resources/Parts/VEX Prices.txt` = rules (regex on the part id, or name:..., fields split on " | ") -> SKU, pack price,
  parts per pack, stock (each / holes 35 / inches 12 / area W L / variety N) and VEX's product name; prices read from
  vexrobotics.com product pages 2026-11-25 (USD). A cut part costs its share of the stock piece; the order packs cut
  lengths into whole sticks (first fit decreasing) and variety packs by the kind most needed. Typed prices and the team's
  inventory (owned counts, by part name, for every build) in persistentDataPath/Parts/Prices.json, Inventory.json. Test
  `cs/t_cost.cs` (demo robot: $1,024 in parts, $1,207 in packs; flex wheels unpriced: VEX's store doesn't list them).
- `HoleInsert` (HS middle holes): silver square insert on a normal shaft; on a screw VEX's sintered-bronze #8 round
  bore adapter (276-8034, built in code: 1/4" square, bore 0.165", as long as the hole, at most 1/2"); none on an HS
  shaft; flush (no 0.05" lip or placement gap; plastic inserts gone). A screw or shaft leaving the hole hides the insert (`HoleCollider.RemoveDetector` raises `OnSetDetector(null)`). Inserts take their part's layer (hidden while it's
  dragged or deleted) and are in a moved part's preview (`MeshCombiner`).
- `GetConnectedObjects`: a part spinning on a screw (`Linkage.SpinsOn`) moves on its own with what's fastened to it,
  not the whole group, so a wheel can be slid along or off its screw; moving the frame still carries it.
- Sliding: wheels, gears, sprockets and pulleys measure by their middle hole (`AxlePlaceDisplacement.ByHub`: the hub
  goes flush against the neighbour), other parts by their mesh; a nut turns its face to the part it snaps against
  (`AxleLine.Free(..., out edge)`).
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
- Build 78 (2026-11-24): copy/paste groups, plate bending, drilling shafts, Mirror centre snap + shafts (see their notes
  above). Tutorial videos published: GitHub pre-release "tutorials" (never "latest": the updater skips pre-releases),
  Discord #tutorials (one post per video, `video_N` in server_state.json), the #announcements post + a reaction rating
  (Proto Bot can't create polls); all by `Tools/Video/publish_tutorials.py github|discord|announce` (reruns edit).
- Hole picking while placing (build 88, `MouseCast.TopOfStack`): of holes in line touching the picked one (a bearing over
  a C-channel), the top one wins (a screw went to the channel's face, half sunk in the bearing). Test `cs/t_screwbrng.cs`
  (rig) + `t_screwbrng2.cs` (the pick for every mouse pixel round the hole, old vs new).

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
    Stop) runs on it with live pieces (6-motor drive on Override: 77 pieces, robot settles). Hidden in games/replays only;
    Build together shows it too (GitHub #42: it was hidden there; placed once the shared build has loaded). Test:
    `cs/t_repro42.cs` (Temp/r42.txt: choice N / fake on / fake off).
  - Testing: Play doesn't tick with Unity in the background here (frame stays 1): step with `Playtest.Frames(30)` (7 x 30
    for a sample's screws to connect). Fake Shift with `InputSystem.QueueStateEvent(kb, new KeyboardState(Key.LeftShift))`
    + `InputSystem.Update()`.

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

- Build 165 (NOT released): selection: what the selected part is grouped with gets a half-width outline
  (`OutlineFeature.SetOutline(..., thin)`: mask alpha 0.5, premultiplied; `Outline.shader` lets thin silhouettes reach
  only its near ring; `Outliner.EnableOutline(..., thin)`), and the selected part itself a soft blue hue
  (`V2 Interface/SelectionTint`: its meshes drawn again each frame with the Neon overlay shader, intensity 0.45, wash 0.3;
  set by `GroupOutlineSelectionResponse`). A flex wheel with its outer ring off collides as its hub and spokes in
  Simulate (`Sandbox.Spokes`: corners welded at 1/250", triangles wholly outside a radius joined into pieces; the radius
  swept out from 40% of the rim, the smallest giving the most pieces; the hub a 48-sided cylinder to it, each spoke a
  120-direction hull; cached per mesh; FlexGrip on each): VEX's 3" flex wheel = hub + 12 spokes from 1.8" across
  (`SpokesOff`, `SpokeInfo()`; tests `cs/_spokesim.cs` cut|info, `_spokedbg.cs`, `flaprun.sh`).

- Build 196 (#36, released 2026-12-21 as v2.0.0-beta.3.196): bearing flats sit flush against a C-channel on their bumped side (bumps sink into its holes).

- Build 204 (#43): View > Keep parts above the floor (`Tools/FloorStop`, off at first, PlayerPrefs `V2.KeepAboveFloor`; held
  only while building, not on a sample robot's own field, `BuildField.Forced`). The floor is y = 0. `MovementManager.DisplaceTo`
  stops arrows along their own line (`NextAlongLine`), lifts free drags and turns so the lowest mesh point of all that moves
  rests on it, and on a joint to a grounded part turns only as far as fits (`OnJointAboveFloor`, halving); `TurnDrag` the
  same; `Placement` lifts what's placed or pasted on the grid. Parts lined up with another one (a screw in a hole, Move,
  Flush, Swing, stacks) keep that place even under the floor. Parts already under stay until moved. View > Set the
  robot / the selection on the floor: one undo step. In Simulate the parts' own renderers are off (merged ones drawn), so
  measure heights before it. Tests: `fl.sh` + `cs/_floor.cs`, `cs/_robodrag.cs` (203 parts: no slower than off).
- Build 205 (#40), the Cut tool's one handle (`PartSaw`: `PickHandle/StartDrag/Drag/StartMove/DrawHandles`): looks like the
  Transform tool's (an arrow along each of the part's own axes, a small ring round each; drawn with `Overlay`, dial =
  `RingDial`). An arrow lying in the cut turns the cut square to it first (outlined while hovering), so any straight cut
  is one drag; the distance is then measured that way (`measureAxis`, from the part's low end unless a point was chosen).
  The ring about the cut's own normal is hidden. Across / Along / Flat (`SetStraight`, `StraightAxis`; key R, was the tilt
  rings) = straight cuts through the middle. The plane is drawn only where it goes through the part (`PlaneRect`). Key hints
  moved from the options bar to the corner card (`PartSaw.Keys` -> `ContextKeys`). Handles count as interface in `Overlay`
  (`MouseInput.overUI` is true on them): test a press with `OnTop()`. Test: `Tools/AgentTesting/sawt.sh` + `cs/_saw.cs`
  (a mouse of its own; the editor must already be paused, `cs/_pause.cs`, or frames don't step inside the call).
- Build 210 (#50): license plate numbers in File > Export 3D model. `ModelExport.Gather` skips TextMesh Pro texts (flat squares
  with the letters in a picture); a plate's are now made as real letters by `Motion/PlateLetters`: outlines of the four plate
  fonts from `Resources/Plate Letters.txt` (made by `Tools/PlateLetters/bake.py`; run it again if a plate font or
  `LicensePlate.Clean`'s letters change), triangulated with `Geometry/Earcut`, placed where TMP put each character. OBJ: white,
  0.005" above the face; STL: solid letters 0.02" out of the face and 0.01" into it. The letters' meshes are freed after the
  export (`Free`). Test: `Tools/AgentTesting/cs/t_platex.cs` ("make": 14 plates, every font and size; "export obj mm all FILE").
  `cs/_platelay.cs` lays them flat, `_platemir.cs` mirrors one. `LicensePlate.FaceDepth` puts the number over the highest flat
  step of the face: the plate's back has 0.006" steps that cut the number, in the app too.
- Build 211 (#49, #51): inserts. A cut copies the part with its insert pieces under the hole, and `HoleInsert.Start` made a second
  set: the first was never controlled again (it hovered). `Start` now removes any it finds. `HoleLeft` reads the part's "cut:"
  tokens: a cut through the hole's walls hides the insert (the hole itself stays, #21), a cut across the axle leaves a shorter
  one, its pieces at the ends of what's left. `Inserts.Kind.None` (token "insertnone:1", only the look: how it turns is kept) and
  "insertcolor:RRGGBB" for plastic ones (none = the green; `Inserts.InColor`: one shared material a color, with the green's own metallic
  0.65: the scene's light then shows a color just as its swatch, at 0 red came out pink). The part panel's Actions tab starts with property rows (`PartProperties.Property`: Insert, Insert
  color), for every wheel picked at once in one undo step ("Mixed" when they differ); dragging in the palette is
  one undo step. `Popup.Open` opens upward and stays on the screen. Test: `Tools/AgentTesting/cs/t_ins49.cs`. (`ins.sh "rig ID" "saw 0 0.5 0" list`),
  the rows: `cs/_insui.cs`, `_insdrag.cs` (pause first), `_insmenu.cs`. `cs/_gvsize.cs`: the Game view at another size ("1024 768", "back").
  `Inserts.Shows`: a 1/8" gear has no insert to see (no None, no color); `Offered`: no row for a piece cut off without the hole.

## Text, splitting and the nibbler (for build 219, unreleased)
- Text in the plastic editor (`SketchText`, `SheetEditor.Text`, `Tool.Text`): letters are `EntityKind.Outline` entities, never screw holes. Our fonts are in `Resources/Sketch Letters.txt`, made by `Tools/SketchLetters/bake.py`; fonts installed on the computer are read by `TrueType`. "Bridges" cut A, 0, 4 as a stencil. Tests: `text219.sh` (on screen), `cs/_textdata.cs` (every font, a font of the computer, a missing one, angle, editing, moving, pattern, mirror, saving).
- Split (`SheetEditor.Split`, a plastic piece's menu): a line across it makes each side its own piece, in place, one undo step; the original stays in the library. Tested with undo (`split219.sh`).
- Nibbler (`PartNibble`, Drill tool > Nibble): cells of 1/16" -> rectangles -> `HoleDrilling.CutAway` + `Line`; saved as `nib:` in `SavedObject.state`. Tests: `cs/_nib219.cs` (cut, holes eaten, undo, redo), `cs/_nibmouse.cs` + `cs/_nibsaved.cs` (a drag by mouse on a channel or a plastic piece, pictures, the same after loading).
- Groups with no screws (`PartTogether`): several parts picked > "Group them": they move, copy and undo together; `Renew` gives copies their own group.
- Metal (`PartMetal`): aluminum or steel after placing, one part or all picked ones; changes weight and name. Nut kind (`HardwareSwap`) swaps
  in place. "Select all screws/nuts" in the part panel does a whole robot. Test: `cs/_grpt219.cs`.
- Plastic size: judged by the smallest box at any angle against 4 x 8 (`PolyPart`), not by the way it lies.
