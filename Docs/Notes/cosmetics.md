# Gears, cases, skins, charms

Notes for whoever works on the code: the Shop, Inventory, Locker.js, skins, charms, earning Gears. Moved word for word out of `CLAUDE.md` on 2026-12-21.
Add new entries at the end. Newer entries win over older ones.

- Build 145 (Phases C/D of `Docs/Arena plan.md`, NOT released): Gears, cases, Locker. Cloud Code `Locker.js` (action "get"
  -> {gears, owned, cases}; "open" box=gear|hat -> rolls the rarity by `ODDS` 60/25/10/4/1 then an item of it, a duplicate
  gives `DUPLICATE` 15/30/60/120/250 back) and `earnGears` in `RecordMatch.js`/`SubmitSkillsRun.js` (match 25, win +25,
  tie +10, first match of the day +50, skills 15 for the first 10 a day, 500 a day; result `gears: {earned, gears}`), all in
  the protected item "locker" {gears, owned, day, earnedToday, skillsToday, firstMatchDay, opened} (DeleteMyData's
  deleteProtectedItems removes it). `Online/Cosmetics.cs`: Kind Hat/Aura/Trail/Glow, Rarity, `All` (30 items, the same ids
  as Locker.js: `cs/_lockercheck.cs` compares ids, rarities, odds, refunds, case prices), `Cases`, Owned/Gears (cached in
  PlayerPrefs `V2.Cosmetics.Owned`/`Gears`), `Loadout` (one per kind, per player, PlayerPrefs `V2.Cosmetics.Loadout`, not per
  build), `Refresh`, `Open`, `Earned`, `GlowFor` (`Shaders/Glow.shader` "Protobot/Glow": additive, across/radial, pulse,
  rainbow; `Resources/Cosmetics/Glow.mat` by `cs/_glowmat.cs`), `Lit` (URP Lit, metallic capped 0.35: full metal draws
  black with no reflections; `glow` = emission), `MakeHat` (procedural meshes; child "Spin" turns). `Online/CosmeticRig.cs`
  (`Show(robot, parts, loadout)`: plain renderers on its own root following the robot's biggest part (sim-aware via
  `Sandbox.SimPoint`), hat over the top, aura ring, underglow disc, TrailRenderer flat on the floor; the `Driver` shows the
  local loadout on the local robot in games and Simulate, not replays). Online: `RobotPacket.cosmetics`, `LoadRobots` shows
  each other player's. `Online/LockerPage.cs` (OnlineScreen partial, nav "Locker"): Gears chip, preview (RobotPicture
  turntable, rig `PreviewRig` -50), wearing rows, tabs Cases (odds, Open -> `Reveal` strip of 44 tiles eased 5 s onto the
  server's roll, Wear it / Open another / Done) and one per kind (owned bright, unowned dimmed). Earned Gears: Announce
  after a match, appended to the skills message. Tests `Tools/AgentTesting/lock.sh` (`cs/_locker.cs`: page / tab / open /
  wear / state / shot / closedialogs / close), `cs/_trailinfo.cs`, `cs/_simgo.cs` (start/stop Simulate), `t_gamectl.cs`
  sticks. Not tested: two copies seeing each other's cosmetics, Gears from a real match.

- Build 146 (the owner's asks, NOT released): the shop and the case opening redone, three new kinds. `Cosmetics.Kind` adds
  Neon (an additive fresnel overlay of every non-fastener part, `Shaders/Neon.shader` via `NeonFor`), Finish (a patterned
  overlay on POLY pieces, else plates: `Shaders/Finish.shader`, patterns 0-9 in inches, `FinishFor`/`FitFinish`) and Plate
  (`Online/NamePlate.Make`: your name on both faces of each LicensePlate, else a floating banner); overlays re-draw the
  part's mesh with polygon offset and follow it (sim-aware) in `CosmeticRig`. 59 items. Cases (`Case.odds`, `art`, `tier`):
  tiered Bronze/Silver/Gold/Diamond 100/250/600/1500 (odds 60/25/10/4/1, 30/40/20/8/2, 0/30/45/20/5, 0/0/40/45/15) and
  themed hat/neon/finish/plate 150; Locker.js rolls by the case's odds (an empty rarity falls back down, then up), published
  v2. `Online/LockerOpening.cs`: the `Reveal` coroutine (crate drop, charge, burst, a 50-tile strip, landing, result card;
  skippable), `CaseFx` textures, `CaseArt.Crate` (512 px renders of a crate: panels, gold caps/feet/latch, glowing seam,
  emblem; body and lid apart for the burst). `Online/LockerShop.cs`: the Shop tab over the whole page (`GearsChip`, pill
  `TabBar` with owned counts, featured hero = `Cases[DayOfYear % 8]`, card rows, `ShopMotion` rays/bob/sweep, `ShopCard`
  hover). `Thumbnails.RenderView(..., size)`. Sounds `CaseCharge/CaseBurst/CaseJackpot`. Tests: `lock.sh` (`cs/_locker.cs`
  adds tab neon|finish|plate, fake CASE ITEM [dup], record NAME SECS, frame, done, scroll N), `cs/_closelaunch.cs` (the
  home menu covers the Multiplayer screen in screenshots), `cs/_lockercheck.cs` (ids, odds per case), `cs/_cosmats.cs`.
  Preview video and stills: C:/Dev/ProtobotRebuiltV2/Video/out ("Shop and case opening (build 146).mp4").

- Build 147 (the owner's asks, NOT released; first step of skins/charms/crates): selecting a part outlines it in the strong
  blue (OutlineSettings color 0) and what it's grouped with in the lighter blue (color 1) (`GroupOutlineSelectionResponse`;
  the scene's Primary Selection Manager had no outline of its own for the part). `V2 Interface/PartProperties` (self-made,
  bottom right while one part is selected in the Transform tool, not while placing/simulating/in a game/history): name,
  kind, weight, size, its areas (materials, same ones merged: where colors and skins will go), and its actions =
  `PartMenu.OptionsFor(saved, point)` (the right-click menu's list, shared); × hides it until another part is selected;
  `PartProperties.BottomInset` pushes the parts panel's bottom up. The Paint (color) tool is off the rail (its old key lands
  on Transform): the owner wants colors to come from cases (plain colors in bulk, patterns = the finishes) and applied in
  the properties panel per area; not built yet. Test `cs/_selpart.cs` (Temp/selpart.txt: id prefix or "none").

- Build 148 (skins and crates, NOT released): `Online/PartSkins` (self-made): a part's skins are its "skins:" token (area
  index, item id, original material per slot); `Apply/Remove(part, areas, skin)` (one undo step, refused when none are
  left), `Used(id)`/`Left(id)` = `Cosmetics.CountOf` - parts wearing it; `LateUpdate` re-applies on token changes (plain
  colors on a Lit copy, patterns through `Shaders/Finish.shader` with bounds set per material; it now casts shadows).
  Skins = `Kind.Finish` items (`Cosmetics.IsSkin`; plain colors "color.*", `IsPlainColor`); counts in Locker.js's
  locker.counts (`Cosmetics.Counts`, PlayerPrefs `V2.Cosmetics.Counts`), a skin rolled again adds to its count (no refund).
  `PartProperties.SkinTray` (an area's Change: owned skins with counts, This area / All N areas, Take off, Open the Shop).
  Cases add "color" (60, 80/20 common/rare) and crates (`Case.slotKinds/slotOdds`, `IsCrate`): "pit" 350 (color, color,
  skin, any) and "champion" 1100 (6 slots); Locker.js v3 answers `items` (one per slot) and `counts`. `LockerOpening.Reveal`:
  a crate deals face-down cards and turns them over best last (same skin merged into one card), a skin shows "+N";
  `LockerShop` has a Crates row (badge "N ITEMS", odds bar = the best slot's). Finishes no longer draw on the robot from
  the loadout (`CosmeticRig`). Tests `cs/_skin.cs`, `_skinsave.cs`, `_lockercheck.cs`, `lock.sh "fake CRATE ID ID ..."`.
- Build 149 (colorful menus, NOT released): `V2 Interface/Chunky` (`Make`: a face Image over a darker "Lip" that it sinks onto
  while pressed, `ChunkyPress`; `Nav`: a menu row with a colored icon tile, filled when chosen; `StyleOf(label)` = each page's
  color and icon on every screen; white 64 px glyphs from inside distances: Trophy, Calendar, Person, Chest, Back, Robot,
  Picture, Gear, plus LaunchRestyle's now-internal Play/People/Replay/Chat). Used by `OnlineWindow.NavButton`,
  `PageStyle.NavButton`, the shop's `OpenButton` (green, returns its holder), the case opening's buttons, the room's
  Ready/Start and the Play page's Set up the field. `LaunchRestyle.Tile`: the home menu rows' icons on colored tiles.
  Headings 34 bold. `lock.sh "show PAGE"` (OnlineScreen.Page) for screenshots.
- Build 150 (the owner's asks, NOT released): charms (`Online/PartCharms`: token "charms" = "id@x,y,z|..." in the part's
  frame, 3 per build (`MaxPerBuild`), each owned charm once; `BeginPlacing(item)` = a see-through ghost following
  `Under(screen)` (top-face hits move out to the part's nearest side, `HangPoint`), click hangs (one undo step,
  `CharmElement`), Esc/right-click cancels; drawn swinging (verlet pendulum); procedural `Model(item)`; `Cosmetics.Kind.Charm`,
  8 items, case "charm" 150; Locker.js v4). Parts list Hardware > Charms (`PartsCatalog`, action "charm:<id>",
  `StrandIcons.For` = the Locker picture; the family row uses its first charm's). Home menu rows are whole colored
  buttons (`LaunchRestyle.Tile`: "Row Fill" face + lip behind each row, white bold text, the icon on a lighter square).
  `PartProperties` redone: hero card (`Portrait`: a render of the part's current renderers in its own frame, cached by
  materials/meshes; glow of its main color; chips), tabs Style / Actions (PlayerPrefs `V2.Props.Tab`): Style = area
  swatches + palette (Original first, colors, patterns, counts) + charms tiles; Actions = `Chunky.Nav` tiles with
  `Icons.For(label)` glyphs. Tests `cs/_charm.cs` (own / hang / place / stop / catalog / cam), `_charmunder.cs`,
  `_proptab.cs` (Temp/proptab.txt 0|1), `_selpart.cs`, `lock.sh "shot NAME"`.

- Build 151 (the owner's review of 150, NOT released): `PartProperties` palette tiles are renders of the part wearing the
  skin (`Portrait(part, slots, item, original, size)`, `PartSkins.MaterialFor` = the material a skin puts on an area,
  also used by `PartSkins.Show`; made a few a frame in LateUpdate from `pending`, cached by `PortraitKey`); Actions: the
  cartridge options become one button stepping `MotorDrive.Cartridges`, at most 4 big buttons, `Secondary` words fold
  under More. Home rows' icon tiles fit inside the face (`LaunchRestyle.Tile`). `CosmeticRig.Drawable` takes disabled
  renderers while simulating (neon drew nothing in Simulate). Pictures: `cs/_dressup.cs` (skins + 3 charms on the open
  build), `_overlays.cs`, `_notnow.cs`, `_homerow.cs`.

- Build 152 (NOT released): the owner wanted the original home menu back: `LaunchRestyle.Tile`/`TileColors` (builds 149-151's
  colored rows and icon tiles) removed; the rows are the original's again.

- Build 153 (NOT released): the Locker's item tabs show `LockerPage.NoRobotCard` over the empty stand when no build is
  open (Open a robot… = `ChooseRobot`, Use the sample robot = `UseSample`; `WatchLockerRobot` rebuilds the page once a
  part loads). Name plates are 3D (`NamePlate.Make`: one mesh, sub-mesh 0 the face finish, 1 the edge; `ShapeOf(id, w, h)`
  per style: outline, raised rim, bolts, text box; `Depth` 0.03 slab, text `Lift` 0.012; Earcut caps, mitred `Inset`).

- Build 154 (NOT released): on license plates a plate style replaces the plate: `CosmeticRig.PlateOn` makes both panels
  the plate's full size, `depth` = half its thickness + 0.03 (`NamePlate.Make(..., depth)`), and the plate's own renderers
  go ShadowsOnly (still "enabled" for the overlay check; their sim copies via `Sandbox.CopiesOf`), put back by `Restore`
  (run at once in Clear/ClearAll: Destroy waits for the frame's end). Plate text uses `Theme.Bold` and its shared
  material (an outline's material copy kept a stale dynamic atlas: stray glyphs), and plate materials set
  `_OffsetFactor/_OffsetUnits` 0 (Finish.shader's polygon offset, for overlays, pulled the face over the text at an
  angle). Pictures: `cs/_platepics.cs` (Temp/platepics.txt setup SAMPLE / plates / style ID|none / render NAME YAW PITCH
  DIST [W H] [robot]: renders the main camera to Temp/NAME.png, no screen needed).

- Build 155 (NOT released): skins Zebra (Epic) and Tiger (Rare) = Finish.shader pattern 10 (animal stripes); Gears
  farming cap: `RecordMatch.js` (v6) takes `others` (the other players' ids, sent by `Accounts.RecordMatch` from
  `MatchSessions.Current`) and pays a group of the same players `REPEAT_CAP` 3 times a day (locker.met {day, groups});
  the answer's `gears.repeat` makes `Cosmetics.Earned` say so. Events' Gears: `Events.js` (v4) `EventGearsOf` in Finish
  (4+ players: 300 / 150 / 50 to everyone who played a non-bye match, `ev.gears`), paid once by `AddChampion` ->
  `PayEventGears`; `EventPages.YourPart` shows "You earned N Gears". Locker.js v5. Tests: offline with a fake Cloud Save
  (node, see the build 155 notes in Docs/Arena plan.md), live with the test app `-batchmode -nographics -profile NAME
  -age-test adult -recordtest ID` (now sends others "testotherA,testotherB": the 4th run pays 0, repeat true);
  `cs/_skinpics.cs` (a skin on the open build's metal for pictures, no counts used).

- Build 156 (NOT released): playtime Gears (`Presence.js` param `gears` "1" from `Presence.Beat`: 5 per 5 minutes of
  heartbeat time, `PLAY_DAY_CAP` 60 a day, protected "playtime" {day, seconds, paid}; old apps without the param get
  none), bot matches (`Accounts.RecordMatch(..., bots: true)` -> RecordMatch.js `bots` "1": `BOT_SHARE` 0.4 of a match's
  Gears, one a minute, no stats), Gears writes use Cloud Save writeLock and retry on 409/412 (`earnGears` /
  `earnGearsOnce`, Locker.js `read` keeps `lock`; a failed read used to write a blank locker). Ranked, built and hidden
  (`Online/Ranked.cs` `Enabled` false, RecordMatch.js `RANKED_OPEN` false; design in `Docs/Arena plan.md` section 7):
  tiers Iron..Grandmaster x 3 divisions + Champion, `Ranked.Icon` / `Beside` (player property "rank" beside names in the
  room, Players window, lobby, own Profile name), MMR + rank points + placements in protected "rank", `RankStep`
  exported for node tests. Icon sheet: `cs/_rankicons.cs` (Temp/rankicons.png, works in Edit mode).
- Build 157 (NOT released, the owner: builders should get a taste of crates): playtime Gears 10 per 5 minutes, 120 a day
  (Presence.js `PLAY_GEARS`/`PLAY_DAY_CAP`), Workbench crate "workbench" 120 Gears (color, color, skin; Locker.js and
  `Cosmetics.Cases`): an hour a day opens one. `Cosmetics.In(crate)` = the union of its slots' items (counts/previews).
- Build 158 (NOT released): home menu (the owner's layout, `LaunchRestyle.Arrange`): Play (the Create New row relabelled:
  closes the menu into build mode), Open file, Multiplayer, Inventory / Shop (`OnlineWindow.OpenLocker(shop)`,
  `OnlineScreen.SetLockerTab`); Play game hidden, Watch a replay removed (GameUi no longer makes it); Report a bug /
  Patch notes / Credits in "Corner Links" (screen bottom right, shown with the menu); Join the Discord is the window's
  sibling kept under its bottom edge (`PlaceDiscord`: the window masks its children); recent builds come up under the
  last row. Dev badge "dev" (`Badges.Dev`, orange chip): Badges.js gives it to Cloud Save private custom
  "secrets"/"devAccounts" (player ids, commas; set to the owner's account "cranez"); Locker.js tops those players'
  Gears up to `DEV_GEARS` 1,000,000 on every read/open. Find an account's id: `cs/_findacct.cs` (Temp/findacct_q.txt).

- Build 159 (NOT released, the owner's list): tooltips fit their words (`Tooltip`: title no wrap, key chip hidden without
  a shortcut, width up to 420). Custom parts carry `CustomPartData.origin` ("" made here / "build" / "cad" / "others":
  `AddFromBuild(part, origin)`; CadImporter "cad", replays/online/Build together "others" never saved to the library);
  the parts list's Custom tab shows only `CustomParts.Listed` (218 CAD-test parts were moved to Recently deleted).
  Parts list category "Charms" (`PartsCatalog.Charms`: owned charms, a Shop tile (action "shop"), "Not yours yet";
  pills 5 a row, `V2.PartsCategory4`). Cups in games: a solid hull on `Sandbox.CupSolidLayer` 21 (touches only the robot)
  and the hollow wedges on `CupWallLayer` 22 (everything else); `Sandbox.ElementMask` = 18|21|22 for queries (a C-channel
  corner tunnelled through the thin wedges and the cup stayed stuck on the drivetrain). Test `Tools/AgentTesting/pinround.sh`
  (ROUTE env, `cs/_pinfix.cs`, `_pindiag.cs`).

- Build 160 (released 2026-12-06 with builds 142-159, "The Cosmetic update"): playtest fixes: the part panel's skin tiles
  were never made (TMP `outlineWidth` on a text just made threw: avoid it on new texts); `SceneBuild.GenerateBuild` looks
  at the build when the saved camera is far from every part (the demo robot sample's camera was 216" off); recent builds
  keep one spelling per file (`BuildsListUI.Same`); `BuildsManager.PathToFileName` splits on "/" too (the top bar showed
  whole paths, every path on a Mac); the Shop's Gears chip grows with the number. `CosmeticRig` anchors on the biggest part no
  shaft turns (`GearTrain` rotors not fixed to the frame): the Clawbot's hat followed its arm. Playtest helpers: `cs/_recent.cs`
  (click a recent build), `_btn.cs` (click any button by label), `_tile.cs` (parts list tile), `_grid.cs`, `_camstate.cs`,
  `_ptpath.cs` (points autosave at Temp/pt). Thumbnail per big release: `Release/Thumbnails/` (the owner's wish).

- Build 166 (NOT released, the owner's asks): the Color (Paint) tool is back on the rail (key 3; build 147 had taken it
  off): teams paint plain colors for free. The Color case now gives colors no paint can (`Cosmetics.IsColor` = "color."
  ids; `IsPlainColor` = those with pattern 0): metal flake (Finish.shader 11), pearl / chameleon color shift (12), brushed
  metal (13), candy (14), glitter (15); new skins Fire/Mint fade, Wood grain (16), Diamond plate (17), Two-tone (18). The
  old plain colors are `Item.retired` (owned ones still work; `Of` hides them from players with none; Locker.js `RETIRED`,
  v9). Charms are counted like skins (a duplicate adds one, Locker.js `SKIN_KINDS`); a build shows as many of each charm
  as its opener owns (`PartCharms.Allowance`: per part, which charms show, in uid order; other players' robots in an
  online match show theirs; hidden ones stay in the file and are dimmed in the part panel), `PartCharms.Left(id)`;
  the parts list's Charms tab lists only owned charms with "Own N · M left" and the Shop. Tools > Protobot > Players:
  Inventory on a row shows that player's Locker (Gears, items by kind with counts and rarity). Tests `cs/_skingrid.cs`
  (a plate per skin; render with `_r6.cs`), `_charmown.cs` (set/hang/state), `_invtest.cs` (player id / read),
  `_lockercheck.cs` (knows RETIRED).

- Build 191 (the owner: "more skins for everything"): 64 case items (Locker.js v12 published 2026-12-18; 254 items):
  12 skins (Finish.shader patterns 29-38: plaid, leopard, fish scales, low poly, ripples (moving), rusted paint, flames
  (moving), neon grid (moving), cracked ice, chevrons; plus pink camo, red carbon on old patterns), 4 colors, 5 hats
  (`MakeHat`: chef, santa, cowboy, viking, flying saucer (spins); its `Part` takes a turn now), 4 each of auras, trails,
  underglows and neon (Heartbeat = pulse), 5 name plates (new patterns), 4 charms (`PartCharms.Model`: mushroom, wrench,
  ghost, ringed planet), 6 themes (`ThemeCatalog`), 7 profile pictures, 5 backgrounds. Fixed: the Mythic Crystal charm's
  case label was missing (it drew nothing). Pictures: `cs/_newitems.cs` (Play; Temp/newitems.txt hats|charms|skins|plates|
  clear -> Temp/newitems_<what>.png), ids checked by `cs/_lockercheck.cs`.

- Build 219 (issue #62, Gears alone; Cloud Code published 2026-12-31: SubmitSkillsRun v11, RecordMatch v9, Locker v13): solo play already paid (15 a run, playtime), but only a
  tooltip said so and guests were never told runs pay accounts. Three daily goals (UTC day) that a skills run meets, 50
  each, once a day: `score` (above 0), `program` (Programming Skills above 0), `best` (beats that kind's best; a first run
  has none). Paid by `SubmitSkillsRun.js` inside the 500 a day (protected locker.goals {day, done}); a run pays only 55 s
  after the last paid one (locker.lastRun), so the most a made-up run can get is 300 a day. The server can't tell a real
  score or program from a made-up one: that's why goals are capped, not trusted. Stats that can't be read are no longer
  written over. `solo` in the answers of SubmitSkillsRun.js and Locker.js "get" (`Solo()` and `SOLO_*` are the same in both:
  change both; names in `Cosmetics.GoalName`) -> `Cosmetics.Solo`, null with older scripts: the app then hides the goals.
  Publish SubmitSkillsRun.js first, then Locker.js (goals show once Locker.js tells them). App: `Online/EarnGears.cs` (Shop >
  Earn Gears, a strip under the featured case, the empty Inventory's "How to earn Gears"), the skills run message ("+65
  Gears with a daily goal"). No streaks, countdowns or reminders on purpose. Test: `node
  Tools/AgentTesting/solo_gears_test.js` (fake Cloud Save: caps, clashes, failed reads, guests).
- Build 220 (the owner: daily quests to get people into multiplayer; the Players director's list): two quests a UTC day, paid by
  `RecordMatch.js` inside the 500 a day: `match` 50 (the first-match bonus there always was, now shown; locker.firstMatchDay) and
  `three` 75 (locker.quests {day, matches, done}; matches past REPEAT_CAP, bot matches and matches with nobody else don't count).
  No "other groups" or "win" quest on purpose: few people are online. `QUESTS` and `Quests()` are the same in RecordMatch.js and
  Locker.js; the answers' `together` -> `Cosmetics.Together`, names in `Cosmetics.QuestName`. Shown on Earn Gears and as one
  strip on Play online (`QuestStrip`); nothing for guests. Tests: `node Tools/AgentTesting/solo_gears_test.js` (17), live with a
  throwaway account `cs/_livequests.cs` (395 Gears for 3 runs + 3 lost matches, then deletes it). Before publishing, save the live
  scripts with `cs/t_cc_backup.cs`; the editor needs Unity Hub running when it starts, or it isn't signed in and everything says 404.
