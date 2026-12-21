# Protobot Rebuilt V2, v2.0 Beta 3 (build 195)

**Bug fixes: lifts in Simulate.**

- Lifts with many joints (four-bars, double reverse four-bars, six-bars) hold together in Simulate instead of coming apart at their pivots
- C-channels are hollow in Simulate: they were solid blocks, so arms jammed on a tower's open side and couldn't come back up
- A robot's own bars slide past each other instead of sticking, and a fast arm no longer goes through its stop
- A motor whose screws were placed twice in the same holes looked bolted on but spun itself around: doubled screws now hold
- Simulate and Robot > Mechanism check tell you when nothing holds a gear's axle or a motor, when two motors on one lift have different cartridges, and when the drive motors have no side
- Robot > Check for collisions lists parts placed twice in the same place
- Dragging a move arrow right after deleting or undoing its part no longer causes errors
