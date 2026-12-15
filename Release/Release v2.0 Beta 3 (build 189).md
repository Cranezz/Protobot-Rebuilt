# Protobot Rebuilt V2, v2.0 Beta 3 (build 189)

Bug fixes from your reports.

## Fixed
- **Moving a drivetrain leaves nothing behind:** dragging a part of a robot moves the shafts that turn in it too, with
  the wheels, gears, collars and spacers on them (they stayed where they were unless collars held the shaft on both
  sides; GitHub issue #30). Copy/paste, Save group, Put flush and the selection outline take them as well. A wheel or
  gear picked up on its own still slides along its shaft.
- **Alignment tools:** in a game's setup the robot is stopped by the alignment tool's real shape, not the box around it,
  so it fits into a goal or Loader aligner's notch (#31). Back up and Line up see the tool's exact faces too.
- **Can't edit after Simulate:** with the String tool (or another tool with its own clicks) still open when Simulate
  started, parts couldn't be selected after Stop until Protobot was restarted (#29).
- **Chain + rope cascade lifts in Simulate:** a railless cascade driven by chains zip-tied to its first stage, with ropes
  over the stages, shook itself apart, threw the robot across the floor and its ropes came undone (#29). Now it lifts
  smoothly (each stage twice as far as the one below, as a real cascade), holds at the top and comes back down.
  A rope whose first stretch lies flat across the stages is followed exactly, a chain never pushes harder than its
  motors can, and a loose standoff goes with the stage whose holes it sits in.

## Changed
- **Motor stopping mode at hand:** a motor's right-click menu has Brake / Hold its position / Coast when stopped, and the
  part panel a "When stopped" button that steps through them (also on its Devices card). It works while simulating too.
