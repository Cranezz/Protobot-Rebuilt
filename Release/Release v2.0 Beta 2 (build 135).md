# Protobot Rebuilt V2, v2.0 Beta 2 (build 135)

**Bug fixes for drivetrains in Simulate.**

## Fixes
- **Bouncing drivetrains**: a robot whose wheels spin on screws (joint screws) with washers or spacers on them no longer bounces, tilts and wanders when it drives in Simulate.
- **Wheels that weren't driven**: a screw through a part sitting in another part's hole (an insert in a gear or wheel) now goes through both, so those wheels are driven by their gears.
- **Steering**: Simulate now tells you when every drive motor is set to the same side (Left or Right). The robot can't turn like that: set the other side's motors in Devices.
