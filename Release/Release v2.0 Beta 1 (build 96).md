# v2.0 Beta 1 (build 96)

## Braking and tipping in Simulate
- **Robots stop like real ones.** Letting go of the sticks brakes the drive hard: the wheels hold and the robot stops in
  about a quarter of the distance it took before (from full speed it was still rolling at half speed a quarter of a
  second later). The wheels used to chatter between locked and spinning while braking.
- **Top-heavy robots tip.** The motors' push back on the chassis is now complete, so a robot whose centre of gravity is
  high and close to its rear wheels lifts its nose (or flips) when it launches harder than the advanced view's
  "Speeding up" number, and nose-dives when it brakes harder than its "Braking" number.
- Robot programs drive the same distances as before (a 24" drive_for lands within half an inch), and a robot standing
  still stays put.
