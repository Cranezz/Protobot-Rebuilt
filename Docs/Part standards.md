# Part standards

What every part in Protobot must do, by its role (`Assets/ProtobotRebuilt/Scripts/Builds/PartStandards.cs`). `PartChecker` (Tools > Protobot > Check Every Part, in Play mode) makes every part in every size and checks it; the latest results are in `Docs/Part check results.md`.

## Every part

- It can be made from its id and keeps that id (saved builds open it the same).
- It has a model that's drawn, can be clicked and is readable (the saw, the drill and the hole finder work on it), at its real size in inches.
- It has a weight (the parts list total and Simulate's masses).
- Every hole is where the model has an opening, sits on the part and isn't doubled.
- It is in the parts list, or left out by a written rule (pre-cut copies, full-length stock, templates, VEX IQ...).
- No lag: it's made in under 150 ms; models over 250,000 triangles and parts with over 400 holes are flagged.

## Structure (channels, angles, plates, rails, gussets, brackets)

- The frame of a robot or a classroom build: screws go through its holes (0.5" apart) into nuts or standoffs.
- Cut to length with the saw, drilled with the drill, plates bent with the bend tool.
- Shafts turn in its round holes (with or without a bearing).
- Checked: has holes; the saw can cut it.

## Screws and threaded fasteners

- Joins parts: goes through holes in line and threads into a nut, standoff or tapped hole.
- A joint (right-click) lets parts pivot on it; wheels, gears and sprockets can spin on it as an axle.
- Checked: the saw can cut it; acts as a screw with a known length.

## Nuts and nut retainers

- Takes a screw's thread (its hole is threaded); a retainer holds a nut in place.
- Checked: has holes; its hole is threaded.

## Spacers and washers

- Slides onto a screw or shaft to space parts apart (snaps onto the free stretch beside its neighbour).
- Checked: has holes; the saw can cut it; goes on a shaft or screw by its middle hole.

## Standoffs and couplers

- Threaded at both ends: holds two layers apart, a screw in each end.
- Drilled across or into its end, bent with the bend tool.
- Checked: has holes; the saw can cut it; threaded holes.

## Shafts

- Goes through bearings and into motors; gears, wheels and sprockets lock on it and turn with it.
- Cut with the saw, drilled across.
- Checked: the saw can cut it; acts as a shaft.

## Bearings, collars, lock bars and inserts

- Holds a shaft: a bearing lets it turn in a frame, a collar stops it sliding, a lock bar fixes it to the frame.
- Checked: has holes.

## Gears, sprockets, wheels and pulleys

- Goes on a shaft (locked, turns with it) or a screw (spins free) by its middle hole.
- Gears mesh with gears whose pitch circles touch; sprockets take a chain; wheels drive the robot in Simulate.
- Turns in Build when dragged or driven by a motor, and in Simulate.
- Checked: has holes; the saw can cut it; goes on a shaft or screw by its middle hole; gears and sprockets: teeth counted.

## Advanced Gear Kit mechanisms (bevel, worm, lead screw, rack, cam, crank, ratchet, winch)

- Turns or slides with its partner as VEX's kit does: bevels at right angles, a worm turns its wheel, a lead screw drives its nut, a rack its pinion, a cam lifts its follower.
- Classroom: shows each mechanism's ratio and motion when turned by hand in Build.
- Checked: has holes; the saw can cut it; the gear kit measures it; screws and worms: the thread's lead found.

## Motors

- Drives a shaft in its square socket: runs from its keys, the Devices window, robot code and in Simulate.
- Has a smart port for its cable; can't be cut.
- Checked: has holes; drives (MotorDrive); has a port; can't be cut.

## Sensors and 3-wire devices

- Mounts by its holes; its readings show in the Devices window and robot code (on its port).
- Can't be cut.
- Checked: has holes; is a device with readings; has a port; can't be cut.

## Brain, battery, radio, controller and other electronics

- The robot's control system: the Brain lists every device by port; the battery powers it in Simulate.
- Can't be cut.
- Checked: can't be cut.

## Pneumatics (cylinders, tanks, valves, fittings)

- Cylinders extend and retract (keys, robot code, Simulate) on air from the tanks through tubing.
- Fittings screw into ports; tubing runs between push-in ports.
- Checked: has holes; cylinders move.

## Hinges, joints, slides, claws and bumpers

- A part with pieces that move: hinges swing, slides run along their channel, the claw opens and closes.
- Can't be cut where its pieces move.
- Checked: has holes.

## Game elements and field parts

- Practice and scoring: pins, cups, goals and field pieces at their real size; pins and cups stack.

## Chains, bands, string, tubing, cables, zip ties (made by their tools)

- Made by its tool between parts (not from a model): it follows them and works in Simulate.

## Custom parts (imported models, polycarbonate)

- The team's own parts: imported models with their holes, plastic pieces drawn in the sketcher.

## Other parts

- A part with no role of its own yet: give it one in PartStandards.RoleOf.

