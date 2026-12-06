# Arena plan: simpler matches, cosmetics, private replays

Plan only (2026-12-05). Nothing here is built yet. It comes from a look at VSim 2 (vsim.robostem.org) and the owner's
ideas.

## 0. The owner's decisions (2026-12-05)

- Phase A first, as written: Quick match and a VSim-like room list. No ranked yet.
- Replays sent to people may use the coarse shape. The skills leaderboard is never simplified: a private robot is
  the full robot drawn cloaked, and leaderboard replays can't be downloaded.
- Online play offers the sample Clawbot and the player's own builds. Later: players upload their robot as a preset,
  and rooms get a "custom robots only" switch.
- Currency: earned only, never real money. Name: **Gears**.
- Everyone (every age) earns Gears and opens cases. For now cases are the only way to get cosmetics; an item shop
  comes later, which means a start menu with more room for buttons.
- Ranked later, kept in mind now: rank points from your own play, not your teammate's. A loss costs more when you
  scored less of your alliance's points, and a win gives more when you scored more. So each match needs a per-robot
  contribution: scoring doesn't track which robot scored a piece yet, so the pieces will need a "last touched by" (the
  online match already tracks who touches pieces for ownership: `OnlineMatch` claims).

## 1. What VSim does (looked at 2026-12-05)

**Tech.** A web page (Three.js for drawing, the Rapier physics engine compiled to WebAssembly in a worker). It
installs as a web app. Its own endpoints: `/rooms` (the public room list: code, host, seats taken, watching,
playing), `/ranked/<game>/count` (searching / playing), `/__geo` (country and region, used to pick a server and for its
age rules). Each room is a WebSocket to a game server, and a room on a slow server moves itself to a faster one
before the match.

**Multiplayer physics (from its code and release notes).** The server runs the match. Each client sends only its
inputs, numbered by tick (sticks and buttons, a few ticks at a time, every 4 ticks, with its ping). It gets snapshots
back. It runs its own robot ahead of the server (prediction, up to 240 ticks), keeps 128 ticks of history, and when a
snapshot disagrees it rewinds and re-simulates ("rollback", "resim", "corrections", "server refusals"). Other robots
are drawn smoothly between snapshots. Robots are presets with a handful of bodies each (drive, lift, claw), and game
pieces are mostly scripted: a ring on a stake or in an intake follows a set path (`stake_rollbacks`, "welds"). That
is why a server can afford to run every match, and why 100 people can watch a match without slowing it.

**Matchmaking.** Two ways in:
- **Rooms:** one screen with a room list (seat pips red/red/blue/blue, In match/Waiting, Watch, Join), Create room
  and Join with code. A room's host has 30 s to start once all are ready, then the host passes on. Idle rooms close.
- **Ranked:** unlocked after 5 online matches (signed in). Press Find match, accept within 15 s, and the room has no
  host: everyone readies up, the match starts 5 s after, and a driver who isn't ready loses. 3 placement matches,
  then ranks Bronze / Steel / Gold / Cobalt / Prism / Worlds (3 divisions each). A win earns points ("OSS"), a loss
  costs them, and 100 moves a division. Parties come by invite link (always on the same alliance). Rematch within
  30 s. You see the opponents' names and robots only once the match starts.

**Setup.** One screen: your name and team, Red/Blue, the robot (a preset with a picture, speed, turn rate and lift
time, Change robot), match loads, rules, and a big top-down field map where you drag the robot (heading
arrows and Preload chips under it), then Start. Everything you need is on one screen and nothing is hidden.

**Cosmetics economy.**
- **Bolts:** earned by playing any mode while signed in, with no daily limit. Power Hours (Friday 6-9 PM Eastern)
  give double, and the menu counts down to them.
- **Shop:** spend Bolts on **Drops** (crates: common, rare, epic, legendary, mythic, opened with an animation). A Drop
  opens a costume and "can climb" a rarity while opening.
- **Treasure Token:** rare, from online wins (5x in Power Hours). For 14 days you can claim any item free.
- **Locker:** put costumes on. Everyone in the match sees them. There's a Plastic tab (colour or fade, finish,
  pattern, glow, your own text), auras, props and per-robot skins with "mastery" levels, plus reward codes.
- **Other:** replay library, replays saved as videos, skills leaderboards with flagged runs, mean messages
  swapped out, and a COPPA-style age split.

**What it lacks:** players can't drive their own robot, and the pieces aren't really simulated. Protobot has both,
and that is the thing to keep.

## 2. Multiplayer physics: what to take

VSim's server-runs-everything model works because its robots are 5-10 simple bodies. A Protobot robot is a real
build (hundreds of parts, gear trains, chains, strings) in PhysX inside Unity. Running every match on a server would
mean a headless Unity server per match (paid hosting: Unity Multiplay / Edgegap, per-match CPU), and the server would
have to load each player's whole build.

Recommendation: **keep the current model** (each computer simulates its own robot and the pieces it owns, others
follow by state, `OnlineMatch`), and take VSim's smoothing ideas:
- Send inputs alongside state, so the others' robots are moved by their driver's sticks between states (prediction)
  instead of only by speed. This needs the robot's response, which we have, because each computer loads every robot.
- Hold drawn poses back by a small, ping-based delay and blend in corrections over ~100 ms instead of snapping.
- Rooms on a slow relay: Relay already picks a region. Show each player's ping in the room and warn above 150 ms.
- Spectators: relay states only, never claim pieces (cheap, as VSim's "watching" count).

## 3. Phase A: simpler matches (first, as the owner asked)

The goal is one screen to get into a match and one screen to set up.

1. **Play > Online** (replaces Multiplayer's page tabs):
   - Big **Quick match** button: finds an open public room for the game you chose, or makes one.
   - Room list as VSim's: seat pips, In match/Waiting, Watch, Join.
   - Create room and Join with code. Nothing else on the screen: name and team top right, account in Profile.
2. **The room** (one screen):
   - Four seats (two red, two blue). Click a seat to sit there.
   - Your robot card: picture, size, weight, speed from the Mechanism check (`MechanismCheck`), and Change
     robot (your builds, recent first, with pictures; plus **Sample robots**).
   - Ready. Host Start, with the host passing on after 30 s. Chat later.
   - Host options folded under one Rules button (autonomous on/off, match loads).
3. **Robot setup** (after Start, the same for offline): the current setup panel cut down to VSim's shape.
   - The field map big in the middle; drag the robot, turn with the wheel or `<` `>`.
   - Preload chips and a Start button.
   - Legal or not shown as one colored line (the rules in its tip).
   - Everything else (front axis, exact numbers, Line up/Measure, saved starts, alignment tool) behind one
     Advanced button, and kept out of online matches.
   - A timer (60 s, then you start where you are).
4. **Sample robots:** let people play without building anything: the demo robot, the Clawbot and the drives,
   marked as samples.
5. **Ranked later** (Phase E): UGS Matchmaker can put players into Multiplayer Services sessions (the same sessions
   we use).

## 4. Phase B: private replays

**Done in build 143** (not released): the private switch, cloaked leaderboard replays (drawn as rough shapes), coarse
saved files, no saving from the leaderboard. Field view was left out.

The real leak isn't the camera: a replay file carries the whole build (ObjectData + custom parts), so anyone with
the file has the robot. Options per player (Profile > Replays, and asked before a skills run is posted):

- **Full:** as now.
- **Field view:** the replay is played from the audience side and the wall cameras only (no free camera, no zoom
  closer than about 4 ft), and the file carries the robot as a **coarse shape** (its outline at about 1/2" made
  from the parts' convex hulls, no parts list, no holes, no motors). It's still the robot's real size and motion, so
  the run can be judged.
- **Hidden (cloaked):** the same coarse shape, drawn with a cloak effect: the field behind it bent through it with
  a bright edge. It's a URP shader reading the camera's opaque copy (turned on only while a replay plays). The
  shape stays visible as a ripple, so the replay still shows what happened.

Score checking doesn't need the build (Cloud Code already checks the run's numbers), so private runs still count on
the leaderboard. Reports and moderation keep the full build server-side (`OnlineMatch.CustomPartsOf` style), so
cheating can still be checked by the developer.

## 5. Phase C: credits, shop, locker

**Done in build 145** (not released), with Phase D's cases (the owner chose: cases are the only way to get cosmetics
for now; the currency is **Gears**, earned only, never bought; every age earns and opens cases; a shop later).
Gears: 25 a match, 25 more for a win (10 for a tie), 50 for the first match of the day, 15 a skills run (the first 10
a day), at most 500 a day; written by `RecordMatch.js` / `SubmitSkillsRun.js` into the protected "locker" item.
30 items: hats (procedural models), auras, trails, underglows (`Online/Cosmetics.cs`, `Shaders/Glow.shader`). What a
robot wears is per player (not per build: `V2.Cosmetics.Loadout`) and goes in the `RobotPacket`. Not done: glow on
the structure, plastic finishes, name plates, the shop, events' Gears, the private-room farming cap. (Builds 146-155 did
the finishes/skins, name plates, the shop, charms; build 155 the farming cap (matches with exactly the same players pay
Gears 3 times a day: `RecordMatch.js` REPEAT_CAP, `others` from the app) and events' Gears (4+ players: champion 300,
runner-up 150, every other player who played a match 50: `Events.js` EVENT_GEARS, paid once when the event ends).)

- **Currency** ("Bolts" is VSim's; ours needs its own name), earned only by playing:
  - online match played, more for a win
  - skills run posted
  - events
  - first match of the day
  Written only by Cloud Code (`RecordMatch.js` / `SubmitSkillsRun.js` already check runs). Caps on private rooms
  with the same players, to stop farming. No real money.
- **Cosmetics** are attached to the robot but aren't parts:
  - no colliders, no weight
  - left out of size/inspection, the sandbox, prices, the parts list and CAD export
  - saved per robot in the build (`BuildData.cosmetics`) and sent in the match's `RobotPacket` by id, so everyone
    sees them
- **First kinds:**
  - **Glow:** an emission color on the structure, or an outline in a color
  - **Aura:** a ring of light round the footprint on the tiles, pulsing
  - **Floating hat:** above the robot's top, bobbing
  - **Trail:** behind the wheels
  - **Plastic finishes:** patterns, fades, text on polycarbonate pieces, using the existing `PlasticMaterials`
  - **Name plate:** team number style on the license plate (`LicensePlate`)
- **Locker:** your robot turning on a stand, tabs by kind, and Equip. The **Shop** shows today's items, Drops and
  the currency.

## 6. Phase D: Drops (case opening)

**Done in build 145** (not released): a Gear case (100, every item) and a Hat case (150), odds 60/25/10/4/1 on the
case, duplicates give 15/30/60/120/250 back, rolled by Cloud Code `Locker.js`, the strip plays what it rolled.

Crates in five rarities with the odds shown on the crate (needed for trust, and required in some countries). A
duplicate turns into currency. The roll happens in Cloud Code (never in the app), and the opening animation plays
what the server rolled. With only earned currency these are not gambling: nothing is bought with money and nothing
can be cashed out or traded. Keep it that way.

## 7. Phase E: ranked

UGS Matchmaker queues (1v1, 2v2) and a rating (the TrueSkill already in `DiscordStats.js` can be the hidden number;
shown ranks on top). Unlock after 5 online matches with an account, placements, ready timer, rematch and party links.

Build 157: builders earn 10 Gears every 5 minutes (120 a day) and the 120-Gear Workbench crate (2 colors, a skin)
is there so a day of building opens a crate.

Build 156: ranked is built but hidden (`RecordMatch.js` `RANKED_OPEN = false`, `Online/Ranked.cs` `Enabled = false`).
Until there are enough players it is ranked match play against anyone in a room (no Matchmaker queue): a match the
host marks ranked sends `ranked`, `allies`, `opponents` and this robot's `share` of its alliance's points.
- Ranks like Valorant's: Iron, Bronze, Silver, Gold, Platinum, Diamond, Master, Grandmaster (3 divisions each, 100 rank
  points a division) and Champion (2400+). Icons drawn in code (`Ranked.Icon`: shield, hex nut, gem, gear, winged
  star; 1-3 bars for the division), shown before a player's name (`Ranked.Beside`, player property "rank").
- A hidden rating (MMR, Elo from 1000, K 32, 64 while placing): the match's change is the win/loss expected from both
  alliances' average MMR, scaled 0.8-1.2x by your share of your alliance's points (your own play, not your teammate's),
  at least 5 either way. Rank points move toward where your MMR says you belong (`TargetPoints`), so you climb faster
  than the base gain while under it and slower while over it. 5 placement matches (placed at most Gold 3, 1500); a
  promotion shield (the first loss after a promotion can't demote you); never below Iron 1; Champion only demotes to
  Grandmaster 3. Kept in the protected item "rank" (DeleteMyData removes it).
- To open it: set both flags true, publish RecordMatch, and give the room a Ranked switch (only between accounts).

## 8. Phase F: drive team character

A character standing at your alliance station during matches (and in the Locker), customizable: body, colors, shirt
with team number, hats shared with the robot's, emotes (wave, cheer) on keys. It needs art: low-poly characters made
in Blender, rigged, with a few animations (idle, cheer, wave, sad).

## 9. Browser version

Not realistic with full-detail parts (the part meshes are ~730 MB, and builds are millions of triangles) and Unity's
WebGL PhysX. A viewer for replays in the browser could work later (shapes only, as Phase B's coarse shape).
