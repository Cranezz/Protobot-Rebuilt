# Protobot Rebuilt V2, v2.0 Beta 2 (build 130)

**Mechanisms teams asked for: standoff winches, ratchets, mecanum strafing, slip gears, differentials, pneumatic shifting, and a collision check. Plus fixes for Build together, the saw and Global snapping.**

## Highlights
- **Standoff winches**: standoffs screwed into a gear or sprocket round its shaft wind string like a drum. Click one with the String tool and the string goes round the ring. Sample Builds > Standoff Winch and Ratchet.
- **Ratchets on regular gears**: a screw or standoff riding a gear's teeth on an arm that pivots on a joint screw works as a pawl. The gear turns one way and locks the other, in the build and in Simulate.
- **Mecanum strafing**: mecanum drives slide sideways in Simulate (A/D in split arcade, the right stick in arcade, both sticks sideways in tank). Sample Builds > Mecanum Drive.
- **Slip gears**: take teeth off a gear with the saw (Gear teeth) and it only drives while its teeth are in mesh, as catapults and punchers use.
- **Differential**: VEX's differential works. The case turns at the average of its two sides, in the build and in Simulate.
- **Pneumatic shifting (PTO)**: a cylinder can slide a shaft with its gears in and out of mesh, so one motor can be shared between two jobs.
- **Check for collisions** (Robot menu): lists parts placed through each other, deepest first; click one to see it.
- **Coast mode for motors**: in Devices the stopping button now steps Brake > Hold > Coast. A coasting winch lets its load back down.

## Fixes
- **Build together**: the window was empty under its warning box (no Start sharing, no Join). It's back.
- **Saw**: the cut angle can be typed up to 90° (a cut along the part, like splitting a C-channel into angles); past 90° or below 0° tilts it the other way. It stopped at 89°.
- **Transform, Global mode**: with Snap on, the part's middle (or the selected hole) now lands on the world grid, instead of moving in steps from wherever it started.
- **Mac**: if macOS says the app "is damaged", the release page and a note in the Mac zip give the one Terminal command that opens it (the app isn't signed by Apple yet).
