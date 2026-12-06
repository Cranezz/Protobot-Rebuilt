# Protobot Rebuilt V2, v2.0 Beta 2 (build 160)

The Cosmetic update: make your robot your own with skins, charms, hats, trails, neon and name plates, earn Gears to open cases and crates, and play online in rooms.

## New
- **Cosmetics:** hats, auras, trails, underglows, neon edges and name plates (styled 3D license plates with your team
  name). They show in games and Simulate, and other players see yours online. They're not parts: no weight, no size.
- **Skins:** colors and patterns for your parts (carbon, camo, galaxy, holographic, zebra, tiger and more). Select a part:
  its panel (bottom right) shows each color area; pick a skin from tiles that show the part wearing it. One skin covers
  one part, and skins come several at a time. Everyone in a shared build sees them, and they're saved with it.
- **Charms:** little things that hang and swing from your robot (dice, gold gear, traffic cone, rubber duck, trophy...).
  The new **Charms** tab in the parts list holds yours: pick one and click anywhere on the robot. Up to 3 per robot.
- **Shop** (home menu > Shop): a featured case each day; Bronze, Silver, Gold and Diamond cases (the dearer, the rarer);
  themed cases (Hats, Neon, Skins, Name plates, Charms, Colors); and crates with several items: Workbench (120 Gears,
  an hour of building pays for one), Pit crate and Champion crate. Every case shows its odds. Opening one is a show:
  the crate drops in, bursts open and spins or deals out what you won.
- **Gears:** earned by using Protobot: 10 for every 5 minutes (up to 120 a day), 25 a match, 25 more for a win, 50 for
  your first match of the day, 15 a posted skills run, and Gears for placing in events. They can't be bought or traded.
  Matches against exactly the same players pay 3 times a day.
- **Inventory** (home menu > Inventory): your robot turning on a stand wearing what you chose, and everything you own.
- **Play online:** a new first page in Multiplayer. **Quick match** puts you in an open 2v2 room (or makes one), the room
  list shows each room's seats and whether it's in a match, **Create room** makes a 1v1 or 2v2 room (private, password,
  autonomous on or off), and **Join with code** joins a friend. In a room, the Red and Blue columns have a seat each
  (**Sit here** to move). **Change robot** picks one of your builds or the sample V5 Clawbot, so you can play without
  building anything. Setting up online has a 60 second timer on the Ready button.
- **Private replays:** Multiplayer > Profile > "Keep my robot private in replays" shows your robot cloaked in your
  leaderboard replays (the field shows through it) and leaves out its program; your scores still count.
- **Developer badge** on the developer's account.

## Changed
- **Home menu:** Play (straight into building), Open file, Multiplayer, Inventory and Shop. Report a bug, Patch notes
  and Credits are in the bottom right corner, and Join the Discord is under the menu. Replays open from File > Open replay….
- **Colors come from skins:** the paint tool is gone; a part's colors are changed in its panel.
- **Menus and buttons:** the Multiplayer, Play and Notebook pages have colored menu rows, and the main buttons are chunky.

## Fixed
- **Cups stuck on the drivetrain:** driving into a cup could push a C-channel through its wall and leave it stuck on the
  robot. Pins still nest inside cups as before.
- **Custom tab:** it listed every part ever imported, including ones from CAD robots and other players (hundreds could
  freeze the app). It lists only the parts you made or imported now.
- **Tooltips** were cut off ("Comet t…"): they fit their words.
- A build saved while the camera was far away (round the field) opened looking at nothing: it now opens on the robot.
- The top bar showed a build's whole file path instead of its name after opening it from Recent builds (and on Macs).
- Recent builds could list the same file twice.
- The Gears counter's number ran into its label with big amounts.
- The Preload was never "touching the robot" on the full-detail field, so online players couldn't Ready with it.
- In an online match the controls card listed every robot's motors, not just yours.
- Neon edges didn't show in Simulate. Gears could be lost if the server couldn't read your Locker when paying.
