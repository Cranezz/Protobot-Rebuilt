# Protobot Rebuilt V2, v2.0 Beta 2 (build 142)

**Not released yet.** Simpler online matches: one page to get into a match, one screen to set up.

## New
- **Play online** (the Multiplayer screen's first page):
  - **Quick match** puts you in an open room, or makes one if there isn't one.
  - The room list shows each room's seats (red, red, blue, blue), whether it's waiting or in a match, and Join.
  - **Create room** (2v2 or 1v1, private, autonomous on or off, an optional password) and **Join with code**.
- **The room**: Red and Blue alliance columns with a seat each. Click **Sit here** to change seats. Your robot is at the bottom: **Change robot** picks one of your builds or the sample **V5 Clawbot**, so you can play without building anything. The host's **Rules** button holds autonomous and private.
- **A cleaner look**: bigger text throughout, Quick match / Create room / Join with code as big tiles, larger room rows, and the four seats fill the room page (your seat shows a picture of your robot).
- **Setting up online**: 60 seconds, counted down on the Ready button. When time's up you're readied where you are, or at the default start if yours isn't legal. Extra options are left out online.

## Fixed
- The Preload was always "not touching the robot" on the full-detail field, so online players couldn't Ready with it.
- In an online match the controls card listed every robot's motors, not just yours.

## Tested
- Two copies of the app: Quick match made a room and the second copy joined it; both took the V5 Clawbot, readied and started; the Preload was legal at the start; the timer readied the host and the match ran.
- Not tried by hand yet: Sit here, Create room, the Change robot menu.
