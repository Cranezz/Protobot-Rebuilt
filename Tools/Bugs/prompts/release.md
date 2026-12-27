YOUR TASK (release, step 3 of 3): release the fixes already committed for these issues as a bug-fix build.

Fixed (issue, line for the notes). Some of these were committed days ago and waited for this release (the owner's
rule since 2026-12-21: a P0/P1 fix is released the same day and takes the waiting P2 fixes along; otherwise at most about
a week): the players have only been told "tracked, you'll hear when it's fixed", so step 6 is where they hear it:
{fixes}

Follow Tools/Bugs/README.md step 4 and AGENT_HANDOFF.md "Build and release routine":
1. Write `Release/Release v2.0 Beta 3 (build N).md` where N is the next build number (Assets/ProtobotRebuilt/Resources/
   Version/build.txt + 1: the player build bumps it): "# Protobot Rebuilt V2, v2.0 Beta 3 (build N)", a "**Bug fixes.**"
   line, then one bullet per line above (no personal details).
2. `cd Tools/AgentTesting && bash release_build.sh` (it leaves Play and builds; the build number becomes N; it prints
   "STALLED:"/"FAILED:" and stops on a problem, and Tools/AgentTesting/status.txt shows its step: check that the time
   there is from this run before reading anything into it). Then in
   C:/Dev/ProtobotRebuiltV2/Build/Protobot Beta 1.9: delete ProtobotRebuiltV2_BurstDebugInformation_DoNotShip, copy the
   notes there as "Release notes.md".
3. From C:/Dev/ProtobotRebuiltV2: `vpk pack --packId ProtobotRebuiltV2 --packVersion 2.0.0-beta.3.N --packDir "Build/Protobot
   Beta 1.9" --mainExe ProtobotLauncher.exe --packTitle "Protobot Rebuilt V2" --releaseNotes "ProtobotRebuiltV2/Release/
   Release v2.0 Beta 3 (build N).md" --outputDir C:/Dev/ProtobotRebuiltV2/Releases`.
4. Revert the font atlases, commit the notes, build.txt and PatchNotes.txt (and anything the build step changed that
   belongs), push `git push origin v2-classic-protobot:main`.
5. `vpk upload github --repoUrl https://github.com/Cranezz/Protobot-Rebuilt --token <git credential fill, never printed>
   --publish --tag v2.0.0-beta.3.N --releaseName "v2.0 Beta 3 (build N)" --outputDir C:/Dev/ProtobotRebuiltV2/Releases`.
   Then the Mac app of the same build (every release has one: online play only joins the same build):
   `cd Tools/AgentTesting && bash mac_build.sh` (keeps the build number), then `python -I Tools/Release/zip_mac.py
   "C:/Dev/ProtobotRebuiltV2/Build/Protobot Mac/Protobot Rebuilt V2.app" C:/Dev/ProtobotRebuiltV2/Releases/ProtobotRebuiltV2-mac.zip`,
   then `python -I Tools/Release/upload_mac.py N`. If only the Mac part fails, finish the steps below and say so in "note".
6. `python -I Tools/Release/tidy_release.py N` (the Download table at the top of the release, drops the portable zip),
   then `python -I Tools/Discord/post_release.py N --short`, then `python -I Tools/Bugs/bugs.py fixed ISSUE --build N` for each
   issue above.
7. Add a short "Build N" line to the matching file in `Docs/Notes/` (never to CLAUDE.md), commit it and push (it is tracked: left uncommitted it counts as the owner's
   work and holds back the next fixes).
If the build or upload fails, don't retry blindly: say what failed (the fixes stay committed; push them if step 4 didn't).

Answer with the JSON the run asks for: "released" (true/false), "build" (N), "note".
