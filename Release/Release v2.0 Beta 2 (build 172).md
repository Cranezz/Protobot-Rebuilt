# Protobot Rebuilt V2, v2.0 Beta 2 (build 172)

Four things players asked for on Discord and GitHub: drawing on plastic pieces, painting every part of a kind at once,
and two fixes.

## New
- **Draw on polycarbonate pieces**: in the plastic editor's Make piece step, Drawing > Draw on it. A small set of
  tools like Paint: Marker, Line, Fill and Eraser, four sizes, 14 colors (More… for any color) and Clear. Fill stops
  at lines, holes and the piece's edge; hold Shift for a straight marker line. What you draw shows on the piece in the
  robot (through clear plastic too), and editing the piece later keeps the drawing.
- **Paint every one alike**: the Color tool has "This part" and "Every one alike". Click metal to paint all the metal,
  a plastic piece to paint every piece, or any other part to paint every part of that color. One undo step.

## Fixed
- A lift gear sawn through its middle lost its shaft hole, so it fell off its shaft and stopped meshing.
- Exported OBJ models made aluminum white in Blender and other programs: colors now come out as they look in the app.
