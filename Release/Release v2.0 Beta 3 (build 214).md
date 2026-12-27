# Protobot Rebuilt V2, v2.0 Beta 3 (build 214)

Fixes for what you reported: chains, inserts, string and exports.

## Fixed
- **Chains stay on their sprockets** when you run them in Build, and parts zip-tied to a chain no longer disappear. A build
  where they did gets its zip ties back when you open it.
- **A lift pulled by its chain no longer stays down** in Simulate. It happened now and then with the first build you opened.
- **String runs in the pulley's groove** instead of over its edges. The turns pile up between the flanges like on a real one.
- **Cutting a flex wheel, gear or sprocket no longer leaves its insert floating.**
- **Changing only a color, hole, insert or string now counts as an unsaved change.** Protobot asks before you lose it, and
  Autosave and the recovery copy include it.
- **License plate numbers are included when you export your robot:** white letters in OBJ, raised letters in STL.

## New
- **Take an insert out, or choose its color:** click a wheel, gear or sprocket with an insert, then Actions in the panel on the right. Insert
  now has None, and a plastic insert has a row of colors under it. Pick several wheels to change them all at once.

Thanks to everyone who reported these.
