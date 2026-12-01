**Title:** Protobot Rebuilt V2: build, simulate, code and drive your V5 robot (free beta)

Hey everyone,

Some of you might remember Protobot, the free V5 robot builder (BreadSoup's Protobot Rebuilt). I've spent the last while rebuilding it into V2, and it's out now as a free beta. I wanted to put together a proper post here showing what it can do, so I built something everyone knows: the V5 Clawbot, straight from VEX's build instructions.

![Building the Clawbot](1-build.jpg)

**Building**

It's still Protobot at heart. You pick parts and snap them together hole to hole, and everything is in inches. Some of what's new:

- The parts are VEX's own CAD models at full detail, so metal looks like the real thing. Channels and angles come off full-length sticks and you cut them to length.
- A saw, a drill and a bend tool, so you can cut, drill and bend parts the same way you would in the shop.
- Gears, sprockets, chains, rubber bands, string, pneumatics, zip ties and V5 cables.
- A polycarb sketcher that works a lot like SolidWorks. It checks your plastic against the size rules.
- An Inspect tab that checks the robot against the game manual: the 18" size limit, motor watts, one brain, license plates and so on. The Clawbot passes everything except license plates, because I didn't add any.

The V5 Claw wasn't in the parts list before, so I added it for this build from VEX's CAD. It's in Motion > Claw, hinges & bumpers, and it actually works: the claw motor turns the 12T, the gear sectors swing the fingers open and closed on their real linkage, and you can also open or close it from the right-click menu. The battery snaps into V5 Battery Clips like in VEX's instructions (or you can zip tie it on).

![Holding a pin in the simulator](2-simulate.jpg)

**Simulating**

Hit Simulate and the robot gets real physics: motor torque curves for each cartridge, gear ratios, wheel grip, and the weight of every part. On the Clawbot the 100 rpm arm motor drives the 12T into the 84T to lift the arm, and the claw closes on a pin and squeezes it hard enough to carry it up. If a motor can't hold the load, you'll see it stall. The Devices panel on the right lists every port, so you can check speeds, positions, current and the battery while it runs.

**Coding**

You can write code in the app with VEXcode Python, VEXcode C++, PROS, or Blocks. LemLib and EZ-Template both work, along with odometry, the inertial sensor, GPS, and the vision and AI vision sensors. It runs on the simulated robot, and a tuning graph shows your PID while it goes. If you'd rather use VS Code, you can open the program there and it syncs back.

![Driving Skills on the Override field](3-play.jpg)

**Playing**

There's the full Override field. You can do driving skills, programming skills or match practice, and your robot is placed in a legal start for you. Scores get counted with the real rules, and there's a skills leaderboard with replays. You can also play 2v2 matches online with voice chat, or run small tournaments.

![Exploded view in the Notebook](4-notebook.jpg)

**Notebook**

The Notebook tab is for engineering notebook stuff: clean pictures of the robot or just the drivetrain, exploded views like the one above, dimensioned drawings, step-by-step build instructions (pictures, a PDF, or a video), a parts list with costs, and a 3D model export. The robot's history is saved too, so you can scroll back through how it was built or go back to an older version.

**Working together**

Building together lets your teammates join your robot with a code and edit it with you live. You can see where everyone is looking and pointing.

**Getting it**

Download (Windows, plus a Mac version I haven't been able to test much yet):
https://github.com/Cranezz/Protobot-Rebuilt/releases/latest

It updates itself when a new version comes out. The Clawbot from this post is in the Sample Builds folder if you want to drive it yourself.

It's a beta, so things will break. Help > Report a bug in the app sends me the details. There's also a Discord where I post updates and answer questions: https://discord.gg/Q7dfw9DqXD

Credit to BreadSoup for the original Protobot Rebuilt this is built on, and to VEX for the part and field models.

If there's a part you need that's missing, or something that doesn't act like the real robot, let me know. That's the feedback I'm looking for most. Thanks!
