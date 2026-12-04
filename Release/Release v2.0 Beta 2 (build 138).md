# Protobot Rebuilt V2, v2.0 Beta 2 (build 138)

**Bring your robot in from CAD (early beta): File > Import robot from CAD… turns a SOLIDWORKS, Inventor, Fusion or Onshape robot into real Protobot parts, works out the screws and shafts, sets up the drive and motor keys, and lets you drive it straight away.**

> **Coming soon to CAD import:** Onshape straight from your account (with its mates) · STEP files opened in Protobot · parts you drilled or cut on an angle recognized · four-bars and linkages in the mechanism check. Importing from CAD is an early beta: check your robot after importing, and please report anything it gets wrong.

## Highlights
- **Import robot from CAD** (File menu): choose where your robot comes from.
  - **SOLIDWORKS and Inventor**: read straight from the program on your computer (the assembly open in it, or a file you choose), with its mates or constraints. Mates become screws, pivots and axles.
  - **Fusion**: Protobot adds a small script to Fusion once (Set up Fusion); then run ProtobotExport in Fusion and the robot comes in by itself. (New: tell us how it goes.)
  - **Onshape and anything else**: a glTF/GLB, 3MF or OBJ export. These files have no mates, so parts are held where they touch, or Protobot guesses the screws.
- **Every VEX part is recognized by its shape**, whatever its name in your file (VEX's own models, VEX-CAD, Onshape's VEX library, your own copies). Cut channels and shafts come in cut. Anything else (your polycarbonate, custom brackets) comes in as a custom part made from its own shape.
- **See what came in as custom parts**: the import window shows a picture of each one with its size. If a VEX part came in as a custom part, or something looks wrong, tick it (or tick several) and press **Report**: the pictures, shapes and the import's log are sent so the next version gets them right. Your robot is still imported either way.
- **Ready to drive**: after importing, Protobot finds the drivetrain (left and right motors, which way is forward: the end your arm, claw or intake reaches toward), gives other motors keys (arms and lifts first on U/J, then I/K, O/L…, arms hold where they stop) and offers **Drive it now**. **Swap front and back** if it drives the wrong way. Everything can be changed in Robot > Devices.
- **Shafts your file left out**: teams rarely draw shafts; wheels, gears and motors with nothing in their middle get one so they turn.
- **Mechanisms move**: arms, claws and lifts drawn resting on the robot aren't glued to it; a DR4B's arms swing together in Simulate.

## Fixes
- Pieces that were in the file twice in the same place (an export glitch) are kept once, with a note.
- Every step of an import goes into the app's log, which Help > Report a bug sends, so problems can be sorted out.
