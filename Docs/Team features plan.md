# Team features plan (2026-11-28)

What teams would use next, from the owner's list: a layout rework, robot inspection, an advanced view (centre of
gravity, live forces, real tipping), a notebook menu (pictures, exploded views, drawings, parts list, step-by-step
instructions from the build's timeline), mechanism calculators, multiplayer building with safe saving, CAD import that
turns a team's Inventor/Onshape/Fusion robot into real Protobot parts, a reference competition robot (then practice
opponents), and player stats on Discord. Dropped for now: zip ties, AprilTags for the AI Vision Sensor, the Mac build,
PCVR.

## 0. Answers first

**How much the timeline adds to a save file.** Measured on real files: the owner's Test Drivetrain is 31 KB for 348
parts (about 90 bytes a part once zipped: hand-placed positions don't compress well; script-built samples are 3-4 KB).
A timeline entry (which part, when, what happened, its pose, any edit like a cut) is about the same size as a part.

| What's kept | Entries for a 350-part robot | Adds to the file | File becomes |
| --- | --- | --- | --- |
| Net timeline: parts still on the robot, their place and each move | ~700 (about 2 a part) | ~30-60 KB | ~70-90 KB |
| Full history: also deleted parts, undone steps (for versions) | ~2,000-7,000 | ~0.2-0.6 MB | under 1 MB |

Rounding poses to 0.001" cuts that by about 40%. Plan: the .pbb carries the net timeline and named versions; the full
history lives in the journal and backups (section 6), so builds stay small to share.

**"Dragging parts while building" (the string gap).** In the build (not Simulate), when two parts are tied by a tight
string, you can still drag one away with the Move or Transform tool; the string just says "stretched too far". A real
string would stop the drag. Small; it can wait.

**"AI Vision Sensor".** The real sensor can also read AprilTags (printed square codes). Override's field has none, so
it doesn't matter now. Dropped with zip ties, Mac and PCVR.

## 1. Layout rework (first: the other features need room)

The screen today: top bar (File/Edit/Plastic/Help, undo/redo, view toggles, build name, plastic used, Picture, Play
game, Code, Simulate, weight, full screen, settings), the tool rail on the left with its options bar, the parts list
on the right, the view cube. New features can't just add buttons.

Proposal: workspaces, like Fusion's and Onshape's, each showing only its own tools:

- **Build** (tool rail, parts list), **Simulate** (run controls, devices, advanced view), **Code** (the code window),
  **Play** (games, multiplayer), **Notebook** (exports, timeline, instructions).
- The top bar: app menu, workspace switcher, build name, and status chips (weight, size, **inspection: legal / 2
  problems**) that open their panels. Picture, Plastic and similar move into the workspace they belong to.
- The right side panel gets tabs (Parts / Inspect / Timeline) instead of new floating windows.
- Keep the original's look and every keyboard shortcut.

How: HTML mockups of each workspace for the owner to choose from before any code; then move one area at a time, each a
build, nothing lost (every current button gets a home, listed).

## 2. Robot inspection (V5RC Override, manual v2.1, Section 4)

One panel (Inspect tab + the top bar's chip) that checks the build and lists each rule: pass, problem (click to
highlight the parts), or "check by hand". What can be checked from the build:

| Rule | Check |
| --- | --- |
| R3 size | fits 18" x 18" x 18" (the robot's bounds in its starting pose; the sizing box drawn) |
| R10 motors | 11W + 5.5W motors total 88W or less (unplugged ones count) |
| R11 drive motors | drive (subsystem 2) motors 55W or less |
| R6 / R12 | exactly one V5 Brain, one V5 Battery |
| R15 | radio present (controllers can't be checked) |
| R4 license plates | on two opposing sides, 2-2.5" x 4-4.5" |
| R24 plastic | already in the app (SheetUsage): 12 pieces, each 4" x 8" x 0.070" |
| R25 / R26 pneumatics | two air tanks at most, 100 psi; a pressure gauge on any robot with pneumatics |
| R19 | rubber bands 7.5" x 0.25" at most; rope 1/4" thick at most |
| R22 | screws 2.5" long at most, standoffs 6", spacers 2.5" |
| R16 / R18 | only VEX parts: imported custom parts flagged (3D-printed parts are illegal) |
| by hand | VEXos version (R8), power button reachable (R7), decorations (R23), modifications (R27/R28) |

Rules are kept in one table per game so a new season or manual update is a data change.

## 3. Advanced view and real tipping

A switch in Settings > Preferences ("Advanced view") and a small panel in Simulate:

- **Centre of gravity**: a marker (build and Simulate, live as arms and lifts move), with the support area (where the
  wheels touch) drawn under the robot.
- **Tipping margin**: how hard it can speed up, stop or turn before it tips (forward, back, sideways), in g and in/s²:
  the margin is the horizontal distance from the centre of gravity to the edge of the support area over its height.
- **Live forces** in Simulate: wheel pushes on the floor, motor torque and current, string and chain pulls (already
  labelled), contact pushes.

**Tipping that really happens.** Checked 2026-11-28 (`Tools/AgentTesting/cs/t_wheelie.cs`): the drivetrain already
pushes back on the chassis (each step the motors' spin change is applied to the frame as the opposite torque), so a
robot tips when the advanced view says it should. The demo robot (speeding up tips past 2.17 g, braking past 0.44 g):
a full-power launch doesn't lift it, a stop at up to 0.91 g dips the nose 1.3°. With 4 kg put 16" up near the rear axle
(speeding up tips past 0.38 g) the same launch flips it (56° nose up since build 96; 10.7° before), and with 3 kg 12" up (0.68 g) it only lifts 1°. Braking was soft (wheels chattering between locked and spinning, ~0.5 g):
fixed in build 96 by handing the floor's twist on a driven wheel to its gear train; a stop is now ~0.9 g.

## 4. Mechanism check (rough version first)

A panel for a selected motor or mechanism, from the gear train the app already works out:

- **Lift / arm**: the load it holds (mass of what it moves x gravity x lever or drum radius), the motor's stall
  torque through the ratio, the margin left ("holds with 40% to spare"), time to raise, and a suggested ratio when it
  can't.
- **Drivetrain**: top speed (wheel size x motor rpm x ratio), pushing force, how fast it speeds up, and its tipping
  margin (section 3).
- **Rough version**: one panel with those numbers for the cascade lift and the demo robot, so the owner can see how
  it's used before it's polished.

## 5. Notebook workspace

Judges score notebooks with the RECF rubric (16 rows); its design rows give credit for sketches, images or CAD that
show built mechanisms. The Notebook workspace makes those pages:

- **Pictures**: any view, transparent background, chosen size (extends the Picture button).
- **Exploded views**: the robot pulled apart along its fastener groups (subsystems, then parts), a slider for how far.
- **Dimensioned drawings**: front/side/top views with overall size and chosen dimensions (from the Measure tool).
- **Parts list and cost**: already in the app (Parts list window), as a page and CSV.
- **Build instructions** (section 6).
- Export as images (one per page) or one PDF.

## 6. Timeline, build instructions, history and saving

**Timeline.** Every action is recorded as it happens: place, move, edit (cut, drill, bend, colour), delete, with the
part's stable id (parts need one: today they're only their place in the list). The **net timeline** shows, for each
part still on the robot, when it was placed and each time it was moved (a part placed then deleted isn't there).

**Build instructions** (a "Build step-by-step instructions" button in Notebook):

- The timeline as a strip: trim it (start and end), drop moves, or show them as steps.
- **Select parts** (or a fastened group, or a saved group) to show only their timeline: a lift that was built while
  the drivetrain changed comes out on its own.
- **Steps**: a step is a part with its screws and nuts, then steps are merged to a chosen count ("about 40 pages") by
  how close in time and how connected they are; the user can merge and split. As BrickLink Studio's instruction
  maker does: submodels (a subassembly built first, then added), several steps per page.
- **Each step's picture**: the new parts highlighted, earlier parts plain, the parts list for that step.
- **Export**: pictures (one per step or per page), a PDF, or a **video** of the build: a still camera, or one that
  zooms to the parts being added. (The app already records frames for trailers: FrameRecorder; making the video file
  needs an encoder shipped with the app, such as FFmpeg.)

**History and versions (idea 6).** Named versions on the same timeline ("before the new lift"), compare two versions
(what was added, removed, moved), go back to any.

**Saving rework.** Every action is written at once to a journal file next to the build (append only, so nothing is
lost if the app crashes), and a full backup is made every 5 minutes (a few kept). Opening a build replays its journal.
This is also what multiplayer building sends between computers.

## 7. Multiplayer building

The host opens a build to others (code or invite), using the online play that already works (Lobby/Relay):

- **Roles**: owner, editors, viewers. The owner changes roles, removes and bans people; editors can be limited
  (for example: can't delete more than N parts at once without the owner).
- **Safety**: everyone's actions are on the timeline with who did them; undo is per person; the owner can roll back
  anyone's changes or the whole build to a backup (every 5 minutes, kept on the host).
- The same rules as online matches: names filtered, under-13 players get no chat or voice.
- Each action is a timeline entry sent to the host, which orders them and sends them on.

## 8. Importing a team's CAD robot as real Protobot parts

Teams use Onshape (VEX's V5 library inside it, configurable parts: a C-channel is one part with a length setting),
Inventor and Fusion (Autodesk's VEX kit of parts), and SolidWorks; most leave screws out.

1. **Read the file**: STEP from any of them (needs a converter shipped with the app: Open CASCADE, the same library the
   field and AI Vision pipelines use), or glTF from Onshape (keeps part names).
2. **Recognise each part**: by name or VEX part number (276-xxxx) first; else by shape against the app's library
   (size, volume, hole pattern); structure by its cross-section, length and holes, so a cut C-channel becomes a
   Protobot C-channel cut the same way (the saw's cuts, holes counted from the end); wheels, gears and sprockets by
   size and teeth; motors and their cartridge (asked when the colour doesn't say).
3. **Add what CAD leaves out**: screws and nuts where holes line up through touching parts (the C key's logic), shafts
   held by collars; every added fastener highlighted for the team to check.
4. **What can't be matched** (heavily modified or custom parts) comes in as a custom part, listed, so the robot still
   drives; then drive sides and keys are set (as the demo robot's), and it can be driven at once.
5. Tested on real teams' files (the owner's team, or ones shared on the Discord with permission).

## 9. A reference competition robot, then practice opponents

Practice opponents need a robot that scores every way (pins, cups, Goals, Toggles, Loaders). Best path: a real
team's CAD shared with permission, imported with section 8 (it tests the importer too) and checked against the
original; otherwise one built in Protobot from the demo robot. Then opponents: driven by the robot code engine
(paths, intake and scoring routines), with easy/medium/hard.

## 10. Player stats on Discord

What team stats apps show (Robot Stats, VRC Data Analysis): rankings, win rate, OPR (points a team adds to its
alliance), DPR, CCWM (OPR minus DPR), TrueSkill ratings, match history.

- **Accounts only** (not guests): hours played (from the presence data already collected), matches, wins, losses,
  ties, win rate, average and best score, skills bests.
- **Ratings**: OPR/DPR/CCWM and a TrueSkill-style rating from online 2v2 matches (needs each match's alliances and
  scores stored: RecordMatch.js keeps totals today).
- In #skills-leaderboard's style: one message per board, edited (top 10 by hours, by rating, by win rate with a
  minimum number of matches). Names filtered; under-13 players under their made-up names.

## 11. Order

| Phase | What | Why then |
| --- | --- | --- |
| A | Layout mockups, then the rework | everything else needs room |
| B | Inspection; advanced view; drivetrain tipping | uses what exists; teams want it now |
| C | Journal saving; stable part ids; timeline; versions | the base for D and E |
| D | Notebook workspace; build instructions; video | needs C |
| E | Multiplayer building | needs C |
| F | Mechanism check (rough version early, polished later) | small; can go alongside B |
| G | Discord stats | small, separate; any time |
| H | CAD import; reference robot; practice opponents | biggest; needs real team CAD files |

## Sources

- V5RC Override game manual v2.1, Section 4 The Robot (R1-R28): https://manuals.vex.com/v5/override/v2.1/robot/
- RECF Engineering Notebook Rubric (v2.0): https://content.vexrobotics.com/kb/global-robotics/engineering-notebook-rubric-letter-v2.0.pdf
- RECF, Judging engineering notebooks: https://kb.roboticseducation.org/hc/en-us/articles/4969763478167
- Onshape VEX V5 parts libraries (configurable parts): https://www.onshape.com/en/blog/vex-iq-vex-v5-parts-libraries
- Autodesk VEX recommended software (VEX kit of parts for Inventor/Fusion): https://www.autodesk.com/education/competitions-and-events/vex/recommended-software
- BrickLink Studio Instruction Maker (steps, submodels, page design, export): https://studiohelp.bricklink.com/hc/en-us/sections/5626351271703-Designing-building-instructions-and-their-pages
- Tipping under acceleration (Team 5951, elevator acceleration limits): https://www.chiefdelphi.com/uploads/short-url/za1QPryRfGGFariXxBQGHApI6mO.pdf
- Robot Stats app (TrueSkill, rankings, match predictor): https://apps.apple.com/us/app/robot-stats/id6446502976
- VRC Data Analysis TrueSkill rankings: https://www.vexforum.com/t/spin-up-final-trueskill-rankings-and-a-note-to-515r/114005
- OPR / DPR / CCWM explained: https://ascendrobotics.gitbook.io/ascend/vex-robotics/tournaments/ranking-and-stats
