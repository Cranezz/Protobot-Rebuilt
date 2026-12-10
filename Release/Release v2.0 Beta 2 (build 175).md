# Protobot Rebuilt V2, v2.0 Beta 2 (build 175)

A redesigned Bend tool, plastic you can bend and send to a laser cutter, and more ways to put holes where you need them.
Most of it was asked for on Discord and GitHub.

## New
- **A new Bend tool**, laid out like a bend in SolidWorks or Fusion. Hover a part to see where the bend line goes, click,
  and a panel opens with OK and Cancel: the bend's position (measured from either end), the angle (with 45°, 90°, 135°
  and 180° buttons), the inside radius (Tight, 1x, 2x, 4x), and which end keeps still. In the view a dimension shows
  how far the bend is from the end and an arc shows the angle: drag them, or click a value to type it. The part's ends
  are marked "fixed" and "moves". Click a bend that's already there to change it, or use the list of the part's bends to
  edit or delete one. Enter is OK, Esc cancels.
- **Bend plastic pieces** like plates, across or lengthwise. A drawing on the piece follows the bend.
- **Export plastic for cutting** (Robot > Export plastic for cutting…, or Export for cutting… in the plastic sheets
  window): the build's pieces laid out on your sheets as SVG or DXF files, in inches or millimeters, ready for a laser
  cutter or CNC router.
- **Drill a hole anywhere on a face**: the Drill tool now drills a new hole on a part's flat face (offset holes in a
  C-channel, for example). It snaps in 1/16" steps from the nearest hole; hold Shift to place it freely.
- **Swing onto a hole**: right-click a part held by one screw > Swing onto a hole, then click a hole. The part turns on
  its screw until one of its holes lines up with that hole.

## Fixed
- The 3/8" OD nylon spacers were as wide as the 1/2" OD ones: they're now VEX's 3/8" models (builds that already have
  the old ones keep them).
