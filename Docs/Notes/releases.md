# Releases, Mac, Discord, bug inbox

Notes for whoever works on the code: installer and updates, Mac build, releasing, the watcher, model file sizes. Moved word for word out of `CLAUDE.md` on 2026-12-21.
Add new entries at the end. Newer entries win over older ones.

- v2.0 Beta 2 (build 122, 2026-11-29): `BuildInfo.Beta` = 2 (package 2.0.0-beta.2.N, tag v2.0.0-beta.2.N, notes
  `Release/Release v2.0 Beta 2 (build N).md`; `tidy_release.py N` defaults to beta 2, `--beta=1` for older). Release
  polish: the Play page's `Start(mode)` renamed `SetUp` (Unity logged "Start() can not take parameters" at every launch);
  standing still (`Sandbox`): every omni wheel (drive wheels too) gets `RoundWheels` vertical floor contacts, and `Omnis`
  skips its grip impulses while `HeldStill` (they were applied by the step after HoldStill zeroed the speeds): the demo
  robot standing still 2.2"/2.7° in 12 s -> 0.004"; DriveTrain 24" -> 23.5", turn 90 -> 84-86° (as before). Tried and
  dropped: teleporting/pulling a held robot back to an anchor (set off a gear-train runaway: a coasting train at 22%).
  Smoke test `cs/t_smoke.cs` (load SAMPLE without tying it to its file / go KIND / mark / sim), `t_gameflow.cs`.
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
- Discord server (2026-11-22): the official Protobot server is built and edited by `Tools/Discord` (README there):
  `server_content.py` (roles, channels, permissions, all text), `setup_server.py` (steps), through the bot Proto Bot
  (token + state in `C:/Dev/ProtobotRebuiltV2/Discord`, outside the repo). The bot normally holds only post/edit
  permissions; re-authorize with Administrator for structural steps. Reports from the app: `SendReport.js` routes by
  kind to webhook_bug / webhook_report / webhook_appeal (Cloud Save private "secrets"); `BugReport.Post(..., kind, ...)`.

- Build 73 (bug fixes, the first from the bug inbox: issues #2, #3): V5 Smart Cables taken out of the parts list and QuickPlace's
  E (the owner: cosmetic, and placing them lagged; builds that have some keep them and their ports; 3-wire cables stay;
  there's no other way to choose a port yet: devices take the next free one and keep it). `PartsManager.
  DestroyLoadedObjects` stops the sandbox first (a build opened while simulating left it stepping destroyed motors:
  NullReferenceException in `Sandbox.Turn` every step). Test `cs/t_simopen.cs` (count errors in Editor.log).
- Build 76 (bug fixes #4, #5 by the watcher's fix runs): the app runs in the invariant culture on every thread (`Core/InvariantNumbers`; a comma-decimal Windows language read the original's camera speed "0.0033" as 33: pan/zoom ~10,000x too fast, shaft ids like 2.5 as 25; `Setting.RealValue` also reads an old "0,0033"; test `cs/t_culture.cs`). `release_build.sh` cds to its own folder (the watcher's release run started it from the project folder: lib.sh didn't load and it waited for nothing); `watch.py` keeps a failed release in Bug Reports/pending_release.json and retries it every 30 min (3 tries).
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

- Build 88 released 2026-11-27 (v2.0.0-beta.1.88 on GitHub, with build 87's changes: 87 was never released on its own;
  #releases post with ping). Release builds keep the number with EditorPrefs `V2.Build.KeepNumber` AND need
  PlayerSettings.bundleVersion = "2.0 Beta 1 build N" (a built app reads its build number from it: it was "build 91"
  from test builds) and runInBackground off (test scripts turn it on).
- Build 130 (2026-12-02, released with builds 127-129; build 129 was packed but its upload was cut off by a power cut:
  its packages are in Releases/"unpublished 2.0.0-beta.2.129", left out of the feed, so 130's delta is from 126):
  Build together's window threw at `warn.transform.GetChild(0)` (a plain `Ui.Image` has no child) and showed only an
  empty yellow box (issue #10); the saw's typed angle goes -180..180 (90 = a lengthwise cut; it stopped at 89, #8);
  Transform Global mode snaps the gizmo's point onto the world grid (`TransformGizmo.SnapToGrid`, `PositionTool.global`;
  Local keeps steps from the start, #9). Test `cs/t_fix130.cs` (saw DEG / bt / snap). Release lesson: new sample builds
  must be copied into the build folder's Sample Builds by hand before `vpk pack` (130 was repacked for them).
- Build 208 (2026-12-23): builds 203-207 (#34, #40, #43, #44, stacks at VEX's depth) released for Windows and Mac (the Mac
  app before it was build 195), with an Update Pings post. After the PC slept the MCP bridge said "Instance not found" for
  a minute, then reconnected by itself: run the step again. `post_release.py` takes the notes' first line only as the
  summary: keep it on one line.
- Mac updates (build 218, `Builds/MacUpdate.cs`): no Velopack (it packages Mac apps only on a Mac). Asks GitHub's `releases/latest`, downloads
  `ProtobotRebuiltV2-mac.zip`, checks GitHub's SHA-256 `digest` and the build number in Info.plist, unpacks with `ditto` into ".Protobot update"
  beside the app, then after Protobot quits `swap.sh` moves the old app out and the new one in (and back if that fails), then opens it.
  A copy run from Downloads (App Translocation) or a folder it can't write to says so and links the releases page. A release without its Mac zip
  offers Macs nothing: upload it right after `vpk upload`. The zip must keep its name, and hold one .app whose Info.plist says "build N".
  Tests: `-update-from <folder with release.json>`, `-update-now`, `-update-live`, `-after-update <arguments for the updated app>`.
  `Updater.Package` is what both kinds of update give the shared windows.
  Not checked with `codesign`: until 218 every Mac app shipped with a broken signature inside (Git's CRLF in StandaloneFileBrowser.bundle; now
  `-text` in .gitattributes), so a strict check would have refused every update. Tested on GitHub's Mac machines (macos-15, a temporary branch and a
  draft release, both deleted after): `Tools/Release/mac_update_test/`.
- Build 218 (2026-12-27): builds 209-218 (#47, #48, #49, #50, #51, #54, #57) released for Windows and Mac, with a ping. Macs update themselves from this
  build on; older Mac copies need it by hand once. 216 was packed but never released (`Releases/unpublished 2.0.0-beta.3.216`).
- Build 220 (2026-12-31): #45, #46, #52, #53, #55, #56, #58-#69 and daily quests, released for Windows and Mac with a ping. 219 was built but never
  released.
- Bump and build from a freshly started editor that isn't in Play: a bump made in Play is undone when Play ends (build.txt says the new
  number, `bundleVersion` the old one), and after a long test session URP's build step can't read its asset ("errors 1": shaders may be left out).
