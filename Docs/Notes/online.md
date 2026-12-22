# Online, accounts and privacy

Notes for whoever works on the code: matches, rooms, friends, events, Build together, voice, accounts, Cloud Code, usage, age and privacy rules. Moved word for word out of `CLAUDE.md` on 2026-12-21.
Add new entries at the end. Newer entries win over older ones.

- Build 123 (bug fix, a player's report on Discord): Build together refused to join or share with "A session for type:
  build is already registered" (Multiplayer Services keeps one session per type; a joiner whose connection to the host
  dropped stopped BuildTogether but never left, and the service's own Leave throws when the lobby is gone and keeps it).
  `MatchSessions.ClearStale(type)` (leave/delete, else drop it from the SessionManager's dictionary by reflection) runs
  before every share/join/host and after BuildTogether.OnRemoved. Test `bt_stale.sh` (two copies: the host's connection
  drops with its lobby left, then a new share is joined; fails with that exact message when ClearStale is off).
- Online play (`Scripts/Online`, namespace `Protobot.Online`; plan and phases in `Docs/Multiplayer concept.md`):
  packages Netcode for GameObjects 2.14 + Multiplayer Services 2.4 (sessions = Lobby + Relay). `OnlineServices`
  (UGS start, anonymous sign-in, `-profile <name>` for a second copy, the name in PlayerPrefs `V2.Online.Name`),
  `MatchSessions` (host/join by code or id, server list, session properties game/mode/hostname (String1-3) and
  build (Number1: other versions are refused), player properties name/team/ready/robot, NetworkManager made at
  runtime), `OnlineWindow`/`OnlineScreen` (home menu > Multiplayer (`GameUi.AddToLaunchWindow`, icon in `LaunchRestyle`), Play
  game > Multiplayer…, File > Multiplayer…): a full-screen page over a blurred picture (`Backgrounds`: a random
  `Resources/Online/Backgrounds` image, made 400 px wide and Gaussian-blurred on the CPU once, slow drift, `Shade`
  darker on the left) with glass panels (`OnlineWindow.Glass*`, `GlassDialog`); pages Server list / Skills
  leaderboard / Host a match / Match lobby (Copy invite); Back to menu presses the hidden "Splash Screen Button"; while
  open the main camera's culling mask is 0 (disabling the camera blacks out the interface too) and shortcuts pause
  (`TextInput.ShortcutsPaused`); the feedback toast gets its own canvas (order 60) so messages show over it. The
  background "Override field.jpg" is the sample intake robot on the full field (`cs/t_bg1-4.cs` re-render it). Linked (2026-11-14) to the Unity Cloud project "ProtobotRebuiltV2" (org LoganLampshade); Relay and Lobby
  work without any dashboard setup (`Application.cloudProjectId`; without it the window says so). `OnlineLaunch`:
  `-join CODE` on the command line joins that match at start (logs "[Online] -join ..." to Player.log; two-copy test:
  the editor hosts by `cs/t_host.cs`/`t_hostres.cs`, the built app runs with `-profile p2 -join CODE`, `t_hostsee.cs`
  lists the host's view). Connection approval carries each client's player id, so the host removes a player whose
  connection drops (closed/crashed app) from the session at once (`MatchSessions.Disconnected`).
- Online matches (`Online/OnlineMatch`, plan in `Docs/Multiplayer concept.md` §3): lobby Start match -> `HostStart`
  (seats: red Left/Bottom, blue Right/Top) -> every computer `SkillsGame.Open` (Match, `online`, setup hidden, no own
  preload) round its own robot, tags its parts `NetPart{robot, index}` and sends a `RobotPacket` (build, custom parts,
  front/center/footprint/start) -> all load the others' robots (`LoadRobots`, field frame, `BuildToField`) -> Loaded ->
  Go: `Sandbox.RobotOf/InputOf/LocalRobot`. Ownership (distributed authority, 2026-11-14): every keyed body has one
  owner seat; each computer simulates its own robot (instant driving, the host too) and the pieces it owns; the rest
  are kinematic on it, following the owner's `State` (30/s: key part pose + speeds as halves, field frame, carried on
  by speed up to 0.1 s, `FixedUpdate` MovePosition). Pieces go to whoever's robot (or owned piece) touches them
  (`Claims`/`Touching`, optimistic, `HostClaim` refuses while the owner's robot holds it; `Release` after 1 s untouched
  and slow; host owns the rest). Robot vs robot: the other robot is kinematic here, its owner gets the push. The host
  relays players' States, takes over a robot whose player stops answering for 2.5 s (switched off, pushable:
  `TakeOverDeparted`), checks robot moves (`Check`: >180 in/s or 18" jumps, logged and recorded). End: every computer
  `onlineClient`; host `HostEnding` waits still/5 s, `Collect` -> players send `Final` -> `Freeze` -> FinishNow ->
  `Everything` (all final poses) + Finish. `Sandbox` skips kinematic robots in `Turn`/`Omnis`/bogies. Ping label top
  left (`UnityTransport.GetCurrentRtt`). Match record `OnlineMatch.LastRecording` (5/s robot middles, checks, leaves).
  Named messages on "protobot.match" (reliable ones over 1 KB chunked). A body is keyed by its lowest-key part
  (`NodeKey`: robot:index:child path) and its pose sent as that part's (`Keyed` offset: body origins differ between
  a live build and a loaded copy). Pieces: "pin:i"/"cup:i"/"toggle:i", spawned ones announced (`Spawn`).
  `SkillsGame.online/onlineClient/onlineMayStart/onlineDrop`, `SpawnMatchLoad(kind, red, loader)`. `Sandbox.Toggle`
  refuses while a game hosts it. Reports (`Online/PlayerReports`: lobby rows and the HUD's Players… window; zip of
  report.md + match.csv + session.log to the Discord webhook through `BugReport.Post`, one per player per session).
  Vote kick (`MatchSessions.VoteKick`, player property "kick"; 3+ players, more than half of the others and 2 at
  least, never the host; kicked and removed players are banned from that session and removed again on rejoin).
  Testing (two copies): `OnlineLaunch` options `-open BUILD -join CODE -team red|blue`, `-host NAME -autostart`,
  `-testdrive POWER`, `-vote NAME|any`, `-logFile` per copy; editor scripts `cs/t_host.cs`, `t_hostready.cs`,
  `t_mstart.cs`, `t_join.cs`, `t_mstate.cs`, `t_rpos.cs`, `t_endrun.cs`, `t_gexit.cs`, `t_drop.cs`, `t_votep2.cs`,
  `t_players.cs`, `t_preport.cs` (makes a player report zip without sending); logs "[Match] following N of M", "robot r ends
  at", "pieces taken by touch". `umcp.py` pins every call to this project's editor (another Unity project may be open:
  never touch it). Build prompts ("check models"): bring this editor forward by its process id (WScript.Shell
  AppActivate) and check the window title before clicking Skip.
  Online setup (2026-11-14): every player places their own robot with the Match practice setup (alliance and Quadrant
  fixed by the lobby: `SkillsGame.online` rows), Ready (`onlineReady`, refused unless `Legal`; `TestAllowIllegal` for
  tests, set by `-autoready`) sends the packet; the host loads once all are in. Match scoring (`OverrideScoring.Evaluate(
  ..., match, redInMidfield, blueInMidfield, mineRed)`, SC3-SC6): red/blue halves for their Alliance anywhere, yellow by
  the Quadrant's Toggle or (Midfield Goal) the Alliance with more Robots in the Midfield, 8 per Robot in the Midfield;
  `SkillsScore.match/red/blue`, HUD "red – blue", reveal says who won. Holding (GG17, host `CheckHolding`): a robot
  touching an opponent that is trying to drive (State header byte) but stuck (frame speed < 3 in/s) against the field
  or another robot: red outline (`Highlights` "holding") and a count on every screen, warned past 3 s, disabled past 5
  (`Msg.Disable`: its owner's drive off for the match). Rejoin: the lobby isn't locked during a match (strangers turned
  away: `MatchSessions` OnJoined + `OnlineMatch.HasSeat`); a seated player's network connecting again gets `Msg.Rejoin`
  (plan, packets, spawned pieces, time) -> `BeginRejoin`/`GoRejoin` -> `RejoinReady` -> host gives their robot back,
  sends owners and `Sync` (exact poses). `MatchSessions.Join` retries on SessionConflict (the lobby drops a crashed
  player a few seconds late). The message handler registers per `CustomMessagingManager` (a new one each network start).
  Tested: 2v2 with four copies (all agree to 0.01"), holding -> disabled, rejoin mid-match, hosting twice in one run.
  The built app's screen can't be captured (computer use refuses it): swap roles to see the joining player's view. The match itself (robots over the network) is next; the user's rule for it: a player who leaves mid-match leaves
  their robot on the field switched off (no drive, can be pushed), the match goes on, Rejoin gives it back.
- Accounts, stats, skills leaderboard (2026-11-14, `Online/Accounts`; packages cloudsave 3.4.2, leaderboards 2.3.5,
  cloudcode 2.10.4, deployment 1.7.2): guests are anonymous players; Account page (Multiplayer > Account) adds a username
  and password to the same player (`AddUsernamePasswordAsync`) or signs in elsewhere; stats (matches, wins, losses, ties,
  points, skills runs/best) are Cloud Save protected data written only by Cloud Code scripts in `Assets/Protobot/Cloud`
  (`SubmitSkillsRun.js` checks size <= 18", 55-75 s, item points and counts add up, then posts to the `skills-override`
  leaderboard (`skills-override.lb`, keep best); `RecordMatch.js` (1 a minute); `GetStats.js`). `SkillsGame.Post` sends a
  legal skills run / an online match result at Finish. Cloud side (done 2026-11-14): scripts and leaderboard deployed
  from Services > Deployment (environment production; script parameters are set in each .js file's .meta `Parameters`
  because in-script params need the Cloud Code JS project initialised; scripts call Cloud Save/Leaderboards with
  `context.serviceToken`); Username & Password sign-in added in Project Settings > Services > Authentication; access
  policy "deny-player-leaderboard-writes" PATCHed to the environment's resource-policy (`cs/t_access.cs`) but NOT
  enforced yet (a direct player post still returns 200: open problem). Tests: `cs/t_cloudtest.cs`, `t_accounttest.cs`
  (throwaway account, deleted), `t_direct.cs`, `t_cleanup.cs` (removes a test player's score and stats).
- Voice (`Online/Voice`, Vivox 16.13): alliance channels in online matches (`OnlineMatch.Go` joins, `Cleanup` leaves),
  push to talk (keybind "VoiceTalk", T) / open mic / off (`V2.Voice.Mode`), a panel top left with a talking light and a
  local mute per player. Vivox was already provisioned for the project; tested with two copies (both on red's channel).
## Privacy, safety and compliance (Build 70, 2026-11-22)
- `PRIVACY.md`, `TERMS.md`, `CREDITS.md` at the repo root are the published texts; `Resources/Legal/*.txt` are the
  copies the app shows (`V2 Interface/LegalDocs`: Help menu, Account page, the age question), refreshed by Next Build
  Number / Gather Patch Notes. Changing them in a way players must agree to again: raise `AgeCheck.TermsVersion`.
- `Online/AgeCheck`: the neutral age question (month + year) and the terms, before any online use (`OnlineWindow.Open`,
  `MatchSessions.Host/Join` refuse until `Ready`, skills runs aren't posted until then). Keeps the birth "YYYY-MM"
  (PlayerPrefs `V2.Birth`, `V2.TermsAgreed`; never the day); `Age(birth)` is worked out each time (the birthday month counts
  as not yet), so voice switches on at 13 by itself. Accounts: the birthday is required at Create (`AgeCheck.Picker` on the
  Account page) and kept on the account by Cloud Code `Birth.js` (protected "birth", set once, can't change; `Accounts.Birth`
  loaded on sign-in and at start; old accounts get an "Add your birthday" row). `Under13` = the computer's or the account's
  answer, whichever is younger (unanswered = under 13). Under 13 (COPPA): no voice (`Voice.CanHear`, Vivox never joined),
  a made-up name (`OnlineServices.KidName`/`NewKidName`, the name field locked, "New"; the username is private), robot
  names "Robot" (`OnlineServices.Shared`), no shared replays; accounts are allowed. Usernames can't contain @ (emails).
  Tests: `-age-test adult|kid`; `cs/t_birth1.cs` + `t_birth2.cs` (throwaway profile), `t_priv_ui.cs` (screens).
- Can't-hear icon: player property `MatchSessions.VoiceKey` ("0" = can't hear: under 13 or voice off), `CanHear(player)`,
  `OnlineWindow.CantHearIcon` (`CantHearGraphic`, a crossed-out speaker) before the name in the lobby, the Players window
  and the voice panel (alliance partners who can't hear).
- `Online/NameFilter`: `Allowed` (refuse when typed: names, usernames, match names) / `Shown` (others' names through
  `MatchSessions.Get`, the server list, leaderboard, Vivox names). ROT13 lists; roots anywhere, short words whole only;
  entries with doubled letters match exactly ("Niger", "Bobs" pass). Test `cs/t_namefilter.cs` (43 names).
- Reports never carry the webhook: `BugReport.Send(kind, content, zip, name)` saves the zip as a Cloud Save player file
  and calls Cloud Code `SendReport.js`, which reads the webhook from Cloud Save private custom data "secrets" /
  "discordWebhook", rate-limits (3 per 10 min, 12 a day: protected "reportTimes"), posts with allowed_mentions none and
  deletes the file. Set the webhook: Tools > Protobot > Skills Leaderboard Moderation > Report webhook > Save on server
  (`LeaderboardModeration.SetWebhook`). `BugReport.Scrub` takes the user folder, user name and computer name out of logs.
- Delete my online data (Account page): Cloud Code `DeleteMyData.js` deletes the player's Cloud Save items and files,
  adds them to the public custom list "leaderboard"/"hidden" (the app hides their rows) and the private
  "moderation"/"deletions" queue (Leaderboards has no script delete: the moderation window's Finish deletions removes
  the scores by admin API), then the app calls `DeleteAccountAsync` and starts a new guest. Unity doesn't cascade a
  player deletion to other services. Tests `cs/t_privacy1-4.cs` (a throwaway profile: the editor's Play player is the
  user's own account "cranez": never delete or sign it out).
- Cloud Code deploys: the Deployment window failed to publish new scripts ("status 0"); `cs/t_cc_publish.cs` creates/updates
  and publishes through the admin API and shows the server's answer (PlayerPrefs "t_cc_names"). Admin Cloud Save custom
  paths: `/cloud-save/v1/data/projects/{p}/environments/{e}/custom/{id}/items` and `.../private/items`.
- Badges and the profile card (build 72, v2.0 Beta 1):
  - `Online/Badges`: a player's badges (only "beta" = Beta tester so far) are the protected Cloud Save item "badges"
    written by Cloud Code `Badges.js` (param `award`; only an account claims it: `Claim` sends the award only when `!Accounts.IsGuest`, a guest sees "Make an account to claim" on the award card and the profile card, and `CreateAccount`/sign-in claim it; "beta" earnable while its `BETA_OPEN` is true: set false and
    republish when the beta ends; badges given stay). The app counts focused time while `BuildInfo.Beta > 0`
    (PlayerPrefs `V2.Badges.BetaSeconds`); at `BetaSeconds` 600 it's earned on this computer (`V2.Badges.BetaEarned`,
    award card `ShowAward` with `Sounds.Fanfare`, canvas order 70) and `Claim()` gives it to whichever player is signed in
    (after `AgeCheck.Ready`; also 4 s after start, after every sign-in/sign-out/new guest: `OnlineServices.StartNow`,
    `Accounts`). Shown: player property `MatchSessions.BadgesKey` (lobby rows, the in-match Players window), session
    property `HostBadgesKey` (server list's host column, 260 px), `Badges.Beside(nameText, text)` (chips after a flexible
    name: the name gives its spare width to a spacer). `CachedKey` keeps the last known badges. `DeleteMyData` removes them
    with the other protected items. Publish Cloud Code with `cs/t_cc_publish.cs` (PlayerPrefs "t_cc_names", e.g. via
    `cs/t_cc_names_badges.cs`). Tests: `cs/t_badge1.cs` (Temp/badge.txt earn/read), `t_host.cs` + `t_showlobby.cs`,
    `t_leave.cs`.
  - `Online/ProfileCard`: bottom left of the home menu (own canvas one above the Launch Canvas, shown while its Splash
    Screen is): round initial, name, "Guest · Sign in or make an account" / "Signed in · username" (`V2.Profile.Username`
    kept for before sign-in), badges; click = `OnlineWindow.OpenProfile()` (the Multiplayer screen's Account page, now
    named Profile, with an avatar/name/badges header). Test `cs/t_profileclick.cs`.

- Lobby robots (v2.0 Beta 1): the lobby's "Choose robot…" opens a build (`OnlineScreen.ChooseRobot` -> BuildsManager.OpenBuild);
  `WatchRobot` (0.5 s, on build path/part count change) sets the player's RobotKey to `MatchSessions.RobotName()` (the
  open build's name, "" unless `SkillsGame.RobotProblem()` is null: parts and a Brain) and takes back Ready when it can't
  play. Ready refuses without a robot; Start (button and `OnlineMatch.HostStart`) waits for every player's robot and Ready.
  `Begin` checks the robot before closing the screen (a failure sends a problem packet: everyone back to the lobby, not
  ready). Back to menu leaves the lobby. `MatchSessions.Set` saves one at a time and re-applies changes made meanwhile
  (two saves at once undid one). A dropped connection is removed after 4 s unless the same player has a new connection
  (`RemoveQuietly`: a quick rejoin was removed). "allocation" errors are explained and the stale lobby left.
  Tests: `cs/t_mp1.cs` (host/load/state/ready/back), `t_mpstart.cs`, two copies with the built app `-profile p2 -age-test
  adult [-open BUILD] -join CODE -team blue`.
- Build 75: players online + usage. `Online/Presence` (heartbeat every 60 s once `AgeCheck.Ready`; focused, input in
  the last 5 min or a run/replay going) sends seconds per area (`Presence.Area`: Home menu, Building, Simulating, Game,
  Multiplayer, Code, Sketching, Replay) to Cloud Code `Presence.js` (private custom data "usage"/"presence" keyed by player
  id, the count in "presence-stats"/"count", recounted at most every 45 s, online = seen in 150 s); the answer
  `Presence.Online` shows above the home menu's profile card ("N players online", `ProfileCard.ShowOnline`,
  `ProfileCard.HomeShown`). `AgeCheck.TermsVersion` 2 (the Privacy Policy covers usage time: everyone agrees again).
  `DeleteMyData.js` removes usage/presence. Developer board `Editor/PlayersBoard` (Tools > Protobot > Players): Player
  Management admin API (`/player-identity/v1/projects/{p}/users`, paged by "next"; accounts = usernamePasswordLoginMetadata)
  + the usage/presence lists: players, accounts, guests, online, active today/week, time per area, per player name,
  account, total, today, top areas, last/first seen. Tests `cs/t_presence.cs`, `t_board.cs`, `t_board2.cs`.
  Build 79: the Discord server's "Players online" voice channel (top of the list, `setup_server.py online`) is renamed by
  `Presence.js` (count changed, at most once in 5 min; `leaving` from `Presence.OnApplicationQuit`; hourly UGS schedule +
  trigger "discord-online" running it with no player: presence-stats "scheduled" = the last hourly run). Bot token and
  channel id in Cloud Save private "secrets" (`cs/t_discord_online.cs`). Scheduler's shortest repeat is once an hour.
  Discord #skills-leaderboard (Build 79): Cloud Code `DiscordLeaderboard.js` edits one message with the top 10 of both
  skills boards (name filter ported to JS: `Tools/AgentTesting/lb_filter.py` copies NameFilter.cs's lists; 43/43 agree),
  run by Triggers on every score posted (com.unity.services.leaderboards.score-submitted.v1) and on the hourly schedule
  (`cs/t_discord_lb.cs` sets it up; `cs/t_presence_sched.cs` with t_ps "once" fires the hourly event in 2 minutes).
- Build 85 (2026-11-26): `Online/Notices` (top right cards, own canvas order 66, one at a time, held during a game run or
  an online match; ids seen in PlayerPrefs `V2.Notices.Seen`): "Update available" (`Updater.Live(build)`: Presence's
  heartbeat returns `latest` = GitHub's newest build, checked by Cloud Code at most once a minute; installed copies check
  Velopack and offer Update now / What's new / Later; others Download; also every 30 min without a heartbeat), and the
  developer's messages from Discord #player-messages (`!ask` with an answer box -> Cloud Code `Feedback.js` posts the
  answer there as a reply; `!notify`; `!test ...` only for "devPlayers"; see Tools/Discord/README.md). `DiscordPresence`
  (Discord Rich Presence through the local IPC pipe, app "Protobot Rebuilt V2" id 1575668358261506061; Settings >
  Preferences > Discord). Test options: `-update-live` (the live card at start). Tests: `cs/t_pid.cs`, `t_notice.cs`,
  `t_answer.cs`, `t_cap.cs`. Updater tested 2026-11-26: installed 1.9.40 -> 84 from GitHub, 84 -> 85 (1.2 MB delta) and
  the live card with a pretend 85.1 from a local folder.

- Events and tournaments (build 88, `Docs/Events concept.md` section 6): Cloud Code `Events` (Events.js: roster, start
  time, build timer, single-elimination bracket, match calls with no-shows/time-outs, results, champions; Cloud Save
  custom "events"), `Online/Events.cs` (`Events` client, `EventsRunner`: polling, "your match is up" cards via
  `Notices.Show`/`Withdraw`, the match flow through `MatchSessions`/`OnlineMatch.HostStart`, build timer bar),
  `Online/EventPages.cs` (OnlineScreen is partial: pages Events / EventHost / Event; `OnlineWindow.OpenEvent(code)`).
  Hooks: `OnlineMatch.Begin` -> `Events.MatchBegan`, `SkillsGame.Post` -> `Events.MatchFinished`. Test: `ev.sh`,
  `cs/t_ev.cs`, second copy `-event CODE -eventauto -autoready`; `cs/t_ev_cleanup.cs` wipes the store.

- Building together (build 104, phase E slice 1 of `Docs/Team features plan.md` section 7): `Online/BuildTogether`
  (File > Build together…: the host shares the open build as a private session (type "build", never listed); a joiner
  says hello, gets the whole build file + custom parts and a block of uids (`Timeline.UseIdsFrom`; joiners' parts start at
  2,000,001) and opens it as an unsaved copy; every timeline change (placed/moved/edited/deleted/undone part, by uid) goes
  to the host after 0.3 s (undo slides parts for 0.25 s), which applies others' and sends all on in its order; a computer
  skips its own echo unless someone else changed that part in between; others' changes go in without an undo step
  (`Timeline.Absorb`), so undo is per person; roster + each person's selection outlined in their color (Highlights
  "peerN")). `V2 Interface/BuildTogetherUi`: the window (Copy code, Stop sharing / Leave) and a bar under the top bar
  (code, people) that drops below the tool's options bar when they'd overlap (`ToolOptions.Panel`). Test: two copies,
  `Tools/AgentTesting/bt_test.sh [nobuild]` (`build_test.sh` makes a test app in Build/Test with the number kept,
  `cs/t_bt.cs` share/state/select/delete/leave, the test app's `-buildjoin CODE -buildpoke`, guest.log).
  Slice 2 (build 105): roles (`BuildTogether.Role` Owner = the host / Editor / Viewer; `JoinAs` and `DeleteLimitSetting`
  (5/10/25/50/any) are the owner's PlayerPrefs `V2.BuildTogether.JoinAs`/`DeleteLimit`, sent in the roster). A viewer's
  change is undone on their own computer the next frame (`TakeBack`: `StateSystem.Undo`, `takingBack` drops the undo's
  own LocalChange) and the host refuses it too (`Correct`: the parts as the host has them, a seat -1 set). An editor
  deleting more parts than the limit that aren't in their own uid block (`Mine`) is taken back and asks (`Msg.DeleteAsk`):
  the owner gets a dialog with the parts outlined red; Allow deletes them as the owner's own undo step, closing refuses
  (`Msg.Notice`). The host keeps each seat's parts as they were before its first change (`Remember`/`before`):
  `RollBack(seat)` saves a version, then puts them back for everyone. `SetRole`, `RemovePerson(seat, ban)` (`Msg.Removed`
  then `RemovePlayerAsync`; banned player ids are refused at Hello). Timeline entries from others carry `by` (shown in
  the Timeline tab, not saved). `ObjectElement.Load/ApplyExistence` skip destroyed parts (a part someone else deleted
  is destroyed here; undo hit it and stopped halfway). Window: role choice and a … menu per person (Undo their changes,
  Remove, Ban), the two settings. Test `Tools/AgentTesting/bt2_test.sh [nobuild]` (the test app's `-buildcmd FILE`:
  "N move / deletemany K / count / rejoin CODE"; t_bt.cs role/limit/joinas/rollback/remove/ban/dialogs/allow/refuse),
  `bt_shot.sh` (the owner's window). Not done: an owner's whole-build roll-back to a backup beyond Versions' Go back
  (which reloads everyone already), handing ownership over.

- Discord player stats (build 107, phase G; the owner chose: no hours played (the privacy policy keeps usage time to the
  developer), every account shown, a Profile switch to leave): `MatchPlan.id` (a Guid from `HostStart`,
  `OnlineMatch.MatchId`) and the player's alliance go with `Accounts.RecordMatch(mine, theirs, red)`; Cloud Code
  `RecordMatch.js` also keeps private custom "matches" items "m<match>_<player>" ({ match, player, at, red, mine, theirs },
  one per player: no write races). `DiscordStats.js` (no player: the hourly "discord-online" schedule's trigger
  "discord-stats-hourly"; `dry: "1"` returns the embed) groups them into matches and works out TrueSkill (two teams,
  ties pull together; shown mu - 3 sigma, 3+ matches), win rate (ties half, 5+) and OPR/DPR/CCWM (least squares with a
  0.1 ridge, 3+); shows accounts only (usage "account"), not `board: false` (Presence's `board` param from
  `Accounts.OnDiscordBoards`, PlayerPrefs `V2.Online.DiscordBoards`, Profile switch) or hidden/deleted players; names
  through the copied filter (`lb_filter.py` now writes every script it lists: it only wrote the last). One message in
  #player-stats (`setup_server.py stats`, secrets discordStatsChannel/Message by `cs/t_discord_stats.cs`).
  `DeleteMyData.js` deletes the player's match items. PRIVACY.md "Stats and leaderboard" says so (TermsVersion not
  raised: the owner's choice). Tests: `node Tools/AgentTesting/stats_test.js` (made-up players: OPR within 1 of their
  strength, ratings in order, guests/opted-out hidden, ties), the test app's `-recordtest MATCHID` (a throwaway
  `-profile`), `cs/t_stats_matches.cs` (PlayerPrefs "t_sm" = list / "delete mtest"), `cs/t_ps_once.cs` +
  `t_presence_sched.cs` (fires the hourly event in 2 minutes). Matches before build 107 have no alliance records.
  Also: badge chips don't stretch in height (`Badges.Chip` flexibleHeight 0: the Profile header was a tall purple bar).

- Build 142 (Phase A of `Docs/Arena plan.md`, NOT released: the owner holds it until more of the arena is done):
  - Play online page (`Online/OnlineRooms.cs`, OnlineScreen is partial; nav "Play online" replaced Server list / Host a
    match): room list (`RoomRow`: seat pips from session property "seats", WAITING / IN MATCH, Join or Why? for another
    version), Quick match (`MatchSessions.QuickMatch`: the fullest of 3 open public 2v2 Override rooms of this build, else
    hosts "<name>'s room"), Create room (`CreateRoomDialog`: mode, private, autonomous, password), Join with code.
  - The room (`Room()`; a Skills race keeps the old `Lobby()`): RED / BLUE columns of seat cards (quadrant, name, badges,
    can't-hear icon, robot, READY, "•••" Report / Vote kick / Remove; empty: Sit here), code box + Copy, host Rules popup
    (autonomous, private), bottom bar Your robot + Change robot (own build, or the sample "V5 Clawbot" =
    `Resources/Samples/V5 Clawbot.bytes`, written to persistentDataPath/Sample robots), Ready, Start match.
  - Seats: player property "seat" 0-3 (0-1 red, 2-3 blue; 1v1 0 and 2), `KeepSeat` takes a free one on a clash or a team
    change, the host writes "seats" ("1010"); `OnlineMatch.HostStart` gives seat 0/1/2/3 Quadrant Left/Bottom/Right/Top.
  - Setup online: More options hidden; 60 s timer (`OnlineMatch.SetupSeconds`, `SkillsGame.onlineSetupUntil`, the Ready
    button counts down: `GameUi.SetupCountdown`); at 0 an illegal start goes to the default, then without the Preload if it
    still can't touch, and Ready is pressed (`Ready(seat, timeUp)`). `SkillsGame.FitPreload` tries every Preload spot.
  - Fixed: the Preload never "touched" on the full-detail field (online matches use it): its meshes aren't readable, so
    `PreloadTouching` had no points; it now uses the light model's pin half (`GameField.PinHalfMesh`), else box faces.
    The controls card listed every robot's motors in an online match (`ControlsCard.IsMine`: `Sandbox.RobotOf`).
  - Tests: `Tools/AgentTesting/mp_flow.sh` (editor Quick match + sample + ready; test app `-quickmatch -sample -team blue
    -autoready`; `OnlineLaunch` `-quickmatch`, `-sample`), then `cs/_mpstart.cs` (start / game), `_mpchecks.cs`,
    `_preload.cs` (each spot), `_mproom.cs` (quick/sample/ready/leave/state), `_mpcap.cs`. Test rooms need a build number
    real players don't have (build 142 vs released 141). Not yet tried by hand: Sit here, Create room, Change robot popup.

- Build 143 (Phase B of `Docs/Arena plan.md`, NOT released): private replays. `Game/ReplayPrivacy` (Profile switch "Keep my
  robot private in replays", PlayerPrefs `V2.Replay.Private`; under 13 not shown). `ReplayFile.cloaked` (the whole robot
  kept, drawn cloaked: the leaderboard is never simplified) and `coarse` (no build/custom parts/program; each robot body
  only `ReplayObject.shape`: `ReplayShape` = 1/2" cells in the body's frame (up to 120 a side), enclosed cells filled, bits
  gzipped base64). `ReplayPrivacy.ShapeOf(body)` (from the viewer's body holders), `MeshOf` (shared corners, Taubin
  smoothing, cached by bits), `Coarse(full, bodies)`. A cloaked replay is drawn as those shapes too (the parts' own edges
  outlined every hole through the cloak; ~0.4 s on open). Cloak = `Assets/Protobot/Shaders/Cloak.shader` ("Protobot/Cloak",
  samples `_CameraOpaqueTexture` bent by the view-space normal, rim, ripple) through `Resources/Replays/Cloak.mat`
  (`cs/_cloakmat.cs` makes it); `ReplayPrivacy.CameraCopy(on)` sets the main camera's `requiresColorOption` only while a
  cloaked replay plays. `Accounts.StoreReplay` writes `cloaked` = the switch; `UpdateReplayPrivacy` re-saves the player's
  shared replays when it changes. `ReplayViewer.Open(replay, fromLeaderboard)`: no Save button for leaderboard replays;
  Save replay… writes `Coarse` when private/cloaked. Local Replays/ files stay whole. Tests `Tools/AgentTesting/priv.sh`
  (`cs/_private.cs`: open PATH cloak|full / coarse OUT / check PATH / state / shot / close), `cs/_privtoggle.cs` +
  `_privread.cs` (the switch and the player's shared replay's flag). Build 144: the cloak is lighter (tint 0.97, bend 0.01, edge
  0.3 at power 5, ripple 0.12: the user wanted it more see-through) and a private player's leaderboard replays leave
  out the program (`StoreReplay` clears `build.code` on the copy it uploads; the local one keeps it; `cs/_privcode.cs`).
  Not done: Field view mode.

- Build 183 (the user's list after Beta 3, released with build 187):
  - Scrolling: `Ui.Image` takes no clicks by default, so a ScrollRect on one only scrolled over children that did (the patch
    notes, Terms, Privacy and Credits didn't scroll at all). `ScrollRect.CatchScroll()` (Ui) makes the scroll area's own
    graphic take the mouse (or adds a clear Image); added after every `AddComponent<ScrollRect>()` (34). Test `cs/_b183.cs`
    (doc notes|terms|privacy|credits / scroll N: sends a wheel event where the mouse would be, says what took it).
  - Profile backgrounds are made at the shape they're shown at (`ProfileArt.Banner(item, aspect)`, `BannerView.Fit` on
    resize): a 256 x 96 picture was stretched across the wide profile header. Test `cs/_bannertest.cs` (wear ID / restore:
    keeps the player's real loadout in Temp/loadout_keep.txt).
  - The original's pop-ups (`ClassicRestyle`: the unsaved-changes question) stay in the Default theme's colors in every
    theme (`ThemeKeep`, `Theme.Borrow(Default)`): in light themes their white words and icons sat on light panels.
  - Plate and plastic bend lines at any angle (`PartBend` "bline:deg;" = `LineAngle`/`SetLineAngle`/`LineTurn`: the bend
    frame turned about the thin side; `Frame`/`Thickness`/`Width`/`PlateToward` use the turned bounds (`FrameBounds`),
    `Bent(..., turn)` bends a turned copy of the mesh and turns it back, `Carry(..., line)` takes frame points and gives
    part-space results, `DirectionsOn(part, toward)` for the tool). Bend panel: Line angle field + Across/45°/Along/-45°
    (before a plate's first bend; replaces Across/Lengthwise). Tests `cs/_linebend.cs` (make / bend LINE AT DEG N / cam /
    info), `cs/_bendline.cs` (the panel).
  - Friends (`Assets/Protobot/Cloud/Friends.js`, published v1; `Online/Friends.cs`, `Online/OnlineFriends.cs`): private
    custom data "friends" (a record per player: name, picture, background, account, friends, incoming, outgoing, blocked,
    inbox of invites / "wants to play", room code), "waiting" (the waiting list, 120 s after the last refresh),
    "usernames" (u_<lowercase username> -> id, 13+ accounts only). Actions me / request (to or user) / accept / decline /
    cancel / remove / block / unblock / invite (to, code, roomname) / play (tells friends online, once in 5 min) / profile
    (to: name, picture, background, badges, protected stats unless hidden, relation). The player's details go as one JSON
    parameter `me` (Cloud Code takes at most 10). Friends need an account; the waiting list and profiles don't. The app
    asks every 20 s while the Multiplayer screen is open / in a room / waiting, else 60 s; invites and "wants to play" are
    Notices cards (Join = `OnlineWindow.JoinRoom(code)`), a new player on the waiting list gives a card to players waiting,
    with "Tell me" on (`Friends.TellMe`) or their friends (90 s apart). Screens: Multiplayer > Friends (add by username,
    requests, friends with status / Join / Invite / •••, sent, blocked), `Page.Player` (a profile: banner, picture, badges,
    status, Add friend / Accept / Invite / Join / Remove / Block, 10 stat tiles; from a room seat's •••, the friends list,
    leaderboard names, Profile > See my profile as others do), the Play online page's "Looking to play" strip (join/leave
    the list, Tell my friends, Tell me). Profile switch "Show my match stats on my profile" (`Friends.HideStats`).
    DeleteMyData.js (v5) deletes the friends record, waiting entry and username. PRIVACY.md "Friends and profiles".
    Tests: offline `node Tools/AgentTesting/friends/friends_offline_test.js <full path to Friends.js>` (a fake Cloud Save: 24 checks), live with throwaway
    accounts made and deleted by REST (`python -I Tools/AgentTesting/friends/friends_live_test.py`: player-auth sign-up, cloud-code scripts/Friends, DeleteMyData, DELETE /v1/users/id),
    `cs/_friends.cs` (open / page NAME / me / card invite|play / state / close). Not tried with two real copies yet.

- Build 131 (2026-12-02, the owner's ask: most players were guests): `Online/AccountAsk` is a pop-up (a `Dialog`: "Make a
  free account", Not now / Make an account -> `OnlineLaunch.CloseLaunchWindow` + `OnlineWindow.OpenProfile`) after 10
  minutes of focused use (`After` 600 s), on every launch, once per launch, for guests only; it waits while a game runs,
  an online match, another Dialog/Popup, the sketcher, the Multiplayer screen, placing, typing or a mouse button is down.
  It was a Notices card after 3 min, once a week. The owner asked for the release notes not to mention it ("Bug fixes").
  Test `cs/t_accountask.cs` (state / ask / make / notnow; `After` set by reflection for the automatic path).
- Build 132 (2026-12-02, the owner's asks): voice chat. `Online/Voice` joins a channel per tag: `JoinAlliance` (match,
  "red"/"blue", with the top-left panel) and `JoinBuild` (Build together, "build": everyone in the shared build;
  `BuildTogether.Start` joins, `Stop` leaves); `Voice.UpdateMic` (push to talk / open mic, run every frame by the HUD)
  opens/closes the input device and keeps `Level` (the self participant's Vivox AudioEnergy, smoothed; `TestLevel`
  for tests), `MicOpen`, `Connected`, `Active`, `Toggle` (off <-> last on mode, PlayerPrefs `V2.Voice.LastOn`),
  `TalkingNow`. `Online/VoiceHud`: the mic button (a `ShapeGraphic` microphone: red slash when off, blue fill from the
  bottom by level x 1.6 while sending) + a key chip (push to talk key, click = Keyboard shortcuts) + "X is talking";
  in a match bottom right left of Players/Leave (grows left), in Build together bottom left beside the save
  indicator. `AutoSave` clears its notice when a game starts (it sat over the match's mic). Tested with two copies:
  Build together and a match (both on red) put both players in one Vivox channel; this PC's USB mic records digital
  silence (muted or blocked in Windows: Unity's Microphone peak 0.0000 too), so real speech and the live fill are
  untested here. Tests `cs/t_voice.cs` (state / open / ptt / off / toggle / level X / shot NAME), `_mic.cs` (records
  the default mic with Unity's Microphone: peak/rms).


- Cloud Code (2026-12-03): its JavaScript has no `URL` class: `new URL(next...)` threw as soon as a private custom list
  passed one page (20 items), which froze the Discord "Players online" channel and #player-stats from 2026-12-01 (the
  21st player). Read a next link's token with `AfterOf` (a regex; Presence.js, DiscordStats.js, DeleteMyData.js).
  Presence keeps a count failure in presence-stats/"error" (Cloud Code's log has no admin API here); `cs/_admget.cs`
  (Temp/admget.txt "GET|POST path[|json]", {p}/{e}) reads/writes admin APIs, `cs/_prespages.cs` pages "presence".
  Released as build 134 (v2.0.0-beta.2.134, Windows + Mac) the same day.
