# Protobot Rebuilt V2

**A free robot builder and simulator for VEX V5.** Build your robot from VEX's own parts, hole to hole, watch it move
with real physics, write code for it, and drive it on the competition field, alone or online with other players.
No account needed. Windows and Mac.

<p align="center">
  <a href="https://github.com/Cranezz/Protobot-Rebuilt/releases/latest/download/ProtobotRebuiltV2-win-Setup.exe"><img alt="Download for Windows" src="https://img.shields.io/badge/Download_for-Windows-1f6feb?style=for-the-badge"></a>
  &nbsp;
  <a href="https://github.com/Cranezz/Protobot-Rebuilt/releases/latest"><img alt="Download for Mac" src="https://img.shields.io/badge/Download_for-Mac-444?style=for-the-badge"></a>
  &nbsp;
  <a href="https://discord.gg/Q7dfw9DqXD"><img alt="Join the Discord" src="https://img.shields.io/badge/Join_the-Discord-5865F2?style=for-the-badge"></a>
</p>

<p align="center"><img alt="Building a V5 Clawbot in Protobot" src="Docs/images/build.jpg" width="900"></p>

The Windows installer needs no admin rights and keeps itself up to date. If Windows says it protected your PC (the
app isn't code-signed yet), click **More info**, then **Run anyway**. The Mac version is a test version: unzip it,
move it to Applications, and if macOS blocks it the first time, open System Settings > Privacy & Security >
**Open Anyway**. The [latest release](https://github.com/Cranezz/Protobot-Rebuilt/releases/latest) page has the
Mac download and the exact steps. It's a beta, so things will break: **Help > Report a bug** in the app sends me
the details.

## What you can do with it

### Build
The parts are VEX's own CAD models at full detail, in inches, snapped together hole to hole. Channels and angles come
as full-length sticks that you cut with the saw, drill and bend. There are gears, sprockets and chains, wheels,
motors, sensors, pneumatics, tubing, cables, rubber bands, string and zip ties, a SolidWorks-style polycarbonate
sketcher, and imported parts (STL, OBJ, 3MF, GLB, PLY). An **Inspect** tab checks the robot against the game manual
(18" size limit, motor watts, plastic sheet rules and so on). Friends can join your build with a code and edit it with
you live.

### Simulate
Press Simulate and the robot gets physics: motor torque curves for each cartridge, gear ratios, wheel grip, the weight
of every part, lifts, chains, strings and pneumatic cylinders. The Devices panel lists every port with live speeds,
positions, current and the battery. You can write robot code in **VEXcode Python, VEXcode C++, PROS or Blocks** (LemLib
and EZ-Template work too) and run it on the simulated robot.

<p align="center"><img alt="Simulating" src="Docs/images/simulate.jpg" width="760"></p>

### Play
The 2026-27 V5RC *Override* field, built from VEX's field CAD, with Driving Skills, Programming Skills and Match
Practice. Your robot is put in a legal start, scores are counted with the manual's rules, and there's a skills
leaderboard with replays. Online, you can play 2v2 matches with voice chat, or run small tournaments.

<p align="center"><img alt="Playing on the Override field" src="Docs/images/play.jpg" width="760"></p>

### Notebook
Engineering-notebook material from your build: clean pictures, exploded views, dimensioned drawings, step-by-step
build instructions (pictures, PDF or video), a parts list with costs, and a 3D model export. The robot's whole history
is kept, so you can scroll back through how it was built.

<p align="center"><img alt="Exploded view in the Notebook" src="Docs/images/notebook.jpg" width="760"></p>

## Learn it

- 12 short [tutorial videos](https://github.com/Cranezz/Protobot-Rebuilt/releases/tag/tutorials) (getting started,
  a drivetrain, saw and drill, gears and chains, motors, simulating, playing, robot code, playing online).
- Sample robots (a V5 Clawbot, a 6-motor drive and more) are in the **Sample Builds** folder next to the installed app.
- Questions, bug reports, ideas and people to play with: the **[Protobot Discord](https://discord.gg/Q7dfw9DqXD)**.
  Bugs and ideas can also be filed as [GitHub issues](https://github.com/Cranezz/Protobot-Rebuilt/issues).

## Where it comes from

Protobot was started by [davegersh](https://github.com/davegersh) and carried on as
[Protobot Rebuilt by BreadSoup](https://github.com/BreadSoup/Protobot-Rebuilt). V2 is that app (same look, menus and
behavior) moved to Unity 6 and grown from there: full-detail parts, motion, a simulator, robot code, the field and
online play.

## Building it yourself

1. Install [Git LFS](https://git-lfs.com) before cloning: the part meshes and field models are stored with it.
2. Open the project in **Unity 6.3 LTS (6000.3.21f1)**. The main scene is `Assets/ProtobotRebuilt/Scenes/Main.unity`.
3. Online play needs the project linked to your own Unity Cloud project (Edit > Project Settings > Services); Relay
   and Lobby work on Unity's free tier. Reports, accounts, leaderboards and stats run as Cloud Code scripts in
   `Assets/Protobot/Cloud` (deployed from Services > Deployment); the Discord webhooks live on that server side, never
   in the app or the repository. Without a Cloud project, reports are saved on the computer instead.
4. Release builds, the updater and the helper scripts are described in `Tools/` (see `Tools/Bugs/README.md`).

The plan for what's next is in [Docs/Roadmap.md](Docs/Roadmap.md).

## Credits

- **davegersh:** the original Protobot.
- **BreadSoup:** Protobot Rebuilt (1.3.7), which this version builds on.
- **VEX-CAD and VEX Robotics:** the part models (the VEX-CAD library) and the Override field model (VEX's CAD).
- **Third-party:** DOTween, RestClient and StandaloneFileBrowser (in `Assets/ThirdParty`), Velopack, Newtonsoft.Json.
  Full list: [CREDITS.md](CREDITS.md).

**Protobot is a fan-made tool. It is not an official VEX product and is not affiliated with, sponsored by or endorsed
by VEX Robotics, Innovation First or the REC Foundation.** VEX, VEX Robotics and V5 are trademarks of Innovation
First, Inc. The official game manual and the REC Foundation's rulings always win over this app.

## Privacy and terms

- [Privacy Policy](PRIVACY.md): what the app keeps and sends, players under 13, deleting your data.
- [Terms of Use](TERMS.md): the rules for online play.

## License

[GPLv3](LICENSE), like Protobot Rebuilt. The VEX part and field models stay VEX's and the VEX-CAD community's work
(see [CREDITS.md](CREDITS.md)).
