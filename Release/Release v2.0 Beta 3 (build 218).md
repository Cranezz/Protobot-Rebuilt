# Protobot Rebuilt V2, v2.0 Beta 3 (build 218)

Mac updates, and fixes for what you reported: chains, lifts, inserts, string and exports.

## New
- **Protobot on Mac updates itself.** It tells you when a new version is out, then saves your build, updates and restarts, like on Windows.
  Mac users need to download this version by hand one last time, and keep Protobot in the Applications folder.
- **Take an insert out, or choose its color:** click a wheel, gear or sprocket with an insert, then Actions in the panel on the right. Insert
  now has None, and a plastic insert has a row of colors under it. Pick several wheels to change them all at once.

## Fixed
- **Chains stay on their sprockets** when you run them in Build, and parts zip-tied to a chain no longer disappear. A build
  where they did gets its zip ties back when you open it.
- **A lift pulled by its chain no longer stays down** in Simulate. It happened now and then with the first build you opened.
- **Lifts without slides hold together in Simulate.** Channels guided only by bearings and spacers fell apart sideways, and
  spacers used as stops passed through each other.
- **The sample chain lift no longer flies apart** in Simulate. A chain now pulls no harder than its motors can.
- **String runs in the pulley's groove** instead of over its edges. The turns pile up between the flanges like on a real one.
- **Cutting a flex wheel, gear or sprocket no longer leaves its insert floating.**
- **Changing only a color, hole, insert or string now counts as an unsaved change.** Protobot asks before you lose it, and
  Autosave and the recovery copy include it.
- **A recovered build shows its own name** right away instead of "untitled".
- **License plate numbers are included when you export your robot:** white letters in OBJ, raised letters in STL.

Thanks to everyone who reported these.
