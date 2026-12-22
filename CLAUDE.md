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

## Where the rest of the notes are
This file is read in full by every chat, so it stays short. Everything about how a feature works, what was tried and
which test scripts cover it is in `Docs/Notes/`. **Before changing a feature, search there for its class, file or tool
name (`grep -rn "Name" Docs/Notes`) and read the entries that match, not the whole file.**

- `Docs/Notes/game.md`: the Override, Pinnacle and High Stakes fields, setup, scoring, replays, path planner, game pieces.
- `Docs/Notes/robot-code.md`: Python/C++/Blocks interpreter, VEX, PROS, LemLib and EZ-Template APIs, the code window, vision, GPS, odometry.
- `Docs/Notes/online.md`: matches, rooms, friends, events, Build together, voice, accounts, Cloud Code, usage, age and privacy rules.
- `Docs/Notes/cosmetics.md`: the Shop, Inventory, Locker.js, skins, charms, earning Gears.
- `Docs/Notes/interface.md`: home menu, top bar, parts list panel, settings, themes, Notebook, timeline, saving, graphics and performance, bug reports.
- `Docs/Notes/cad-import.md`: importing robots from other CAD programs, and build 140's drive check and fasteners.
- `Docs/Notes/releases.md`: installer and updates, Mac build, releasing, the watcher, model file sizes.
- `Docs/Notes/motion.md`: motors, gears, chains, string, bands, zip ties, pneumatics, wiring, linkages, the physics sandbox, lifts, sample robots.
- `Docs/Notes/building.md`: parts and their models, placing, saw, drill, bend, mirror, move, measure, polycarbonate, custom parts, inserts.

New notes: add a short entry to the matching file there, not here. Only change this file for a rule every chat needs.
Plans are in `Docs/*.md`; how to release is in `Docs/Notes/releases.md` ("Installer and updates") and `AGENT_HANDOFF.md`.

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
- Build number rule (the user's): after every group of changes, bump the build number by one (Tools > Protobot > Next
  Build Number; from scripts `Tools/AgentTesting/cs/t_bump.cs`), so each number marks an exact version.
- Version: v2.0 Beta 3 (build N) since build 182 (Beta 2: builds 122-181, Beta 1: builds 70-121; `BuildInfo.Beta`, package 2.0.0-beta.3.N, notes `Release/Release v2.0 Beta 3 (build N).md`, `tidy_release.py N` defaults to beta 3) (`BuildInfo`: Display "v2.0 Beta 1 · Build N", bundleVersion "2.0 Beta 1
  build N", Velopack package "2.0.0-beta.1.N" = `Updater.ReleaseVersion`, git tag v2.0.0-beta.1.N, release notes
  `Release/Release v2.0 Beta 1 (build N).md`; 1.9.N before). Keep productName "ProtobotRebuiltV2": it names
  persistentDataPath. Company Name "Protobot" since v2.0 Beta 1 (was "Cranez"): the launcher moves
  AppData/LocalLow/Cranez/ProtobotRebuiltV2 and HKCU/Software/Cranez/ProtobotRebuiltV2 on first start (`MoveData`). Release notes and the
  laptop playtest prompt are in `Release/`; Windows builds go to `C:/Dev/ProtobotRebuiltV2/Build/Protobot Beta 1.9`.
- `Main.unity` has a stray "Sandbox" GameObject saved in it (not the live one): Sandbox's Update/FixedUpdate/LateUpdate
  return unless `instance == this` (it ran the robot program twice a step).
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
