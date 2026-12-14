# Protobot Rebuilt V2, v2.0 Beta 3 (build 188)

A new game and two fixes for lifts: RECF's Pinnacle is playable, chain lifts with zip-tied stages work in Simulate, and
strung cascades slide.

## New
- **RECF Pinnacle (2026-27)** (Play > the season switch > Pinnacle; also View > Field while building): the REC
  Foundation's own game for V5 robots, played on VEX's Override field elements. The field is laid out as RECF's manual
  shows it: red, blue and neutral Goals in their places, the tall center Goal, the white tape lines, the upright Cups,
  the Cups by the walls with a Pin in the middle one, and the Pins lying in pairs and on the diagonals.
  - Solo Driving and Solo Coding (one minute each) and Match Practice (0:15 autonomous, then 1:45 of driving).
  - Your robot starts touching one of your Alliance's Loaders (they're outlined in setup). "Other Loader" moves it to
    the other one; turning it keeps it against the Loader.
  - Scoring as RECF's manual: your color's Pin halves on your Goals and the neutral Goals, yellow halves where that zone's
    Roller (the wall's Toggle) shows your color, Cups on Goals, the center Goal, and 21 points for ending a match parked
    at your Loader. In solo runs nothing scores until the robot has left its Loader.
  - Runs are kept on your computer (the online leaderboard stays Override).

## Fixed
- **Zip ties on chains:** a zip tie holding a part to a chain disappeared in Simulate and the part didn't move with the
  chain (GitHub issue #27). The tied part now rides the chain, so a stage or carriage tied to a chain lift goes up and
  down with it and holds where the chain stops.
- **Strung cascades:** C-channel stages that slide side by side, held together only by the rope between them (not
  screwed and not interlocked), now slide along each other in Simulate instead of falling apart. The rope between two
  stages is what tells Protobot they form a cascade.
