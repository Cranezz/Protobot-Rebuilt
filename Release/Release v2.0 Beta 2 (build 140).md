# Protobot Rebuilt V2, v2.0 Beta 2 (build 140)

**Robots imported from CAD move as they should (both sides of a lift, on the right keys, parts sitting straight), importing no longer freezes, a drive check finds why one side is weaker, and more screws and nuts.**

## Fixes
- **Geared lifts in Simulate keep their gears in mesh**: on a double reverse four-bar (and other geared arms without wheels) the gears could slip past each other under load, so one side of the lift moved while the other didn't. Meshed gears now keep their ratio exactly.
- **An imported lift goes up on its first key**: when the lift's motor rides on the moving stage (a DR4B), U lowered it; now U lifts and J lowers, from Fusion and Inventor alike.
- **Imported motors, shaft collars and gears sit straight**: motors are squared onto their shafts and mounts, and anything with a square hole (collars, HS gears) is turned so its hole lines up with the square shaft (collars were 12-18° off).
- **Add to the build no longer freezes the app** when importing a robot from CAD: finding which parts touch took about 30 seconds on a 75-part lift, so Windows showed Protobot as not responding (it looked like a crash). It now takes about a second, the window says "Adding…" while it works, a second click doesn't add the robot twice, and if something goes wrong the window says so instead of doing nothing.
- **Uneven drive sides**: when one motor on a side turns its wheels the other way from the others, has no Left/Right side (it brakes the wheels while the others drive), runs at another speed or has another cartridge, or the sides have different numbers of motors, Simulate now says so when it starts, and Robot > Mechanism check lists every such problem on the Drivetrain card.
- **Lifts imported from CAD move**: a double reverse four-bar's corners now pivot, so the whole lift rises instead of only the lower arms turning, and its gears are no longer counted as jammed.
- **Both sides of a lift on one pair of keys**: when two motors lift the same lift (one on each side), they share U/J and one is reversed so the first key lifts both sides together. Before, each side got its own keys, or both motors pushed against each other and nothing moved.
- **Motors sit on their shafts**: a motor matched a little off its shaft's line is put on it.
- **Robots stand the right way up**: a robot that comes in on its side (a model first made in a Z-up program, read from Inventor) is turned upright by its wheels and shafts. **Up axis** still changes it by hand.
- **The same part recognized every time**: a part that wasn't recognized in one import could be skipped in the next one without being looked at (the V5 Claw's gear came in as a custom part, so the claw motor got no shaft).
- **Reports from the import window include the CAD file** you imported (switch it off in the report window if you'd rather not send it), so the developer can see what it was trying to bring in.
- **Parts that don't touch the rest of the robot** (a file without the spacers or standoffs that hold them) are listed in the Ready to drive window: they fall when simulated.

## New
- **More screws and nuts** (Hardware): #8-32 flat head screws (1/4" to 2"), nylon screws (1/4" to 1"), thin nylock, nylon and aluminum nuts. Screws are now grouped by head: button head, flat head, nylon and shoulder.
- **Kind** row under a chosen part's sizes: switch a spacer between its outside diameters (3/8", 5/16", 1/2", 1/4"...) or a screw between head types and keep the same length.

## Coming soon
- Mates read from SOLIDWORKS, Inventor and Fusion, and screws worked out from holes that line up. For now every import holds the parts where they touch in the file (wheels, gears and motors still turn on their shafts). The import window says so.

## Tested
- Fusion (the ProtobotExport script) and Inventor (a robot opened in Inventor, read through Protobot) bring in the same robot the same way: every part recognized, the lift driven by its keys in Simulate.
