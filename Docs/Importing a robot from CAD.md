# Importing your robot from CAD

Protobot can take a robot you've been building in another CAD program and turn it into a Protobot build. You get
real VEX parts (C-channels, gears, shafts, motors...) in the right places, held together where they touch, with
shafts added where gears, wheels and motors turn, and a lift's pivots found so it moves. Parts Protobot doesn't know
come in as custom parts with their own shape.

> **Coming soon:** your CAD program's mates (SOLIDWORKS mates, Inventor constraints, Fusion joints) and screws worked
> out from holes that line up. For now every import is held as modelled: the parts that touch in your file stay
> together, the mates are read but not used yet.

Start in Protobot: **File > Import robot from CAD…**. A window asks which program you use. Pick it and follow the
steps below. The window shows the same steps.

## SOLIDWORKS (Windows)

Protobot reads your assembly through SOLIDWORKS itself (its mates: coming soon).

1. Open the robot's assembly (.SLDASM) in SOLIDWORKS. Leave SOLIDWORKS open.
2. In Protobot: File > Import robot from CAD… > **SOLIDWORKS** > **Read the open assembly**.
   You can also pick **Choose a .SLDASM…** and choose the file; Protobot opens it in SOLIDWORKS for you.
3. Wait while the parts are read (a progress bar shows the part it's on). The import window opens.
4. Check the summary (parts found), then click **Add to the build**.

## Inventor (Windows)

Same as SOLIDWORKS (Inventor's constraints and joints: coming soon).

1. Open the robot's assembly (.iam) in Inventor (you need to be signed in to Autodesk). Leave Inventor open.
2. In Protobot: File > Import robot from CAD… > **Inventor** > **Read the open assembly** (or **Choose an .iam…**).
3. Wait for the import window, check the summary, click **Add to the build**.

## Fusion (Windows or Mac)

Fusion files live in the cloud, so Protobot gives Fusion a small script that saves your robot for it.

**Once, the first time:**

1. In Protobot: File > Import robot from CAD… > **Fusion** > **Set up Fusion**.
2. Protobot asks to add a script called **ProtobotExport** to Fusion's scripts folder. Click **Add the script**.
   (Fusion must have been opened on this computer at least once.)

**Every time:**

1. Open the robot's design in Fusion.
2. In Fusion: **Utilities** tab > **Add-ins** > **Scripts and Add-ins…** (or press **Shift+S**).
3. Under **Scripts**, click **ProtobotExport**, then **Run**.
4. Fusion shows a progress bar, then "Saved for Protobot". Protobot picks the file up by itself and opens the import
   window (if Protobot isn't on that screen, it asks first: click **Import**).
5. Check the summary, click **Add to the build**.

Fusion's joints (rigid, revolute, slider...) will come in as Protobot's screws, pivots and slides: coming soon.

## Onshape, or any other program

These files don't carry mates: Protobot holds the parts where they touch.

1. Export the whole assembly as a **glTF/GLB**, **3MF** or **OBJ**.
   - Onshape: right-click the **Assembly** tab at the bottom > **Export…** > Format **glTF** > OK.
   - Other programs: File > Export (or Save As) > glTF, 3MF or OBJ. Export the assembly, not one part.
2. In Protobot: File > Import robot from CAD… > **Onshape or any other CAD file** > **Choose a file…**, pick it.
3. In the import window click **Up axis** if the robot is lying on its side (Protobot turns it upright by itself when
   its wheels or shafts say which way is up), then click **Add to the build**.

A STEP file? Open it in SOLIDWORKS, Inventor or Fusion and import from there, or save it as glTF.

## What your mates will become (coming soon)

| In your CAD | In Protobot |
| --- | --- |
| Fastened, lock, rigid joint, or mates that leave no movement | Screws and nuts through the holes the two parts share (the fewest that hold them). No holes lined up: the parts are held together as you modelled them. |
| Concentric + coincident on a pivot, hinge, revolute joint | A joint screw through the holes there (spacers in the gap are left out), or an axle when gears, wheels or a motor turn on that line |
| Revolute on a shaft | The shaft turns in its bearings; gears and wheels on it turn with it |
| Slider | C-channels sliding inside each other become a railless slide; anything else is held |
| Grounded / fixed | Stays fixed to the frame |
| No mates between two touching parts | Held together where they touch |

Shafts are added where gears or wheels turn and your CAD has no shaft (most teams don't draw them).

## Custom parts and reporting

Importing from CAD is in **early beta**. The import window shows every piece that came in as a custom part as a card
with a picture of it, its name, how many copies and its size.

- Parts Protobot doesn't have (your polycarbonate, 3D-printed or custom-made parts) are meant to come in this way.
- A VEX part that came in as a custom part is something to report: press **Report** on its card, or tick the box in
  the card's corner on several (or **Select all**) and press **Report selected**. You can add a note ("this is a
  2.75" omni wheel"). The report sends the pictures, the pieces' shapes, the import's log and the CAD file you
  imported, so the developer can import it the same way. Switch off **Include the CAD file I imported** to leave the
  file out (a very big file is left out by itself).
- Reporting doesn't change the import: **Add to the build** still brings everything in.

## Driving it

When the robot is added, Protobot sets its motors up so it drives straight away (only if none of them were set up):

- Motors whose gears turn wheels at the bottom of the robot are the drive, Left or Right by the side their wheels are
  on, reversed where needed so pushing forward drives forward. The front is the end your arm, claw or intake reaches
  toward.
- Every other motor gets its own pair of keys (U/J, I/K, O/L, Y/H, T/G...), arms and lifts first (their first key lifts),
  then intakes, then the rest (a claw); motors geared together share keys and turn the same way; arms, lifts and claws
  hold where they stop.
- An arm resting on the robot as drawn: lift it a little before driving, or it scrapes the floor.
- A window says what was set. **Drive it now** opens Simulate; **Swap front and back** if it drives backward. Change
  anything later in **Robot > Devices**.

## After importing

- Open the parts panel's **Inspect** tab: **Held from CAD** lists parts held together or pivoting without a real screw.
  Click it to see them, and put screws in when you can.
- Try it: **Simulate** (top bar) and drive the motors to check your lift or arm moves the way it should.
- Anything wrong? A joint can be changed with right-click > Joint on its screw, and every part can be moved, cut or
  replaced as usual.

## If something goes wrong

- **"Open the robot's assembly in SolidWorks/Inventor first":** open the assembly in that program and click it so
  its window is in front, or use Choose a .SLDASM… / Choose an .iam….
- **Inventor wouldn't start:** open Inventor once and sign in to your Autodesk account, then try again.
- **Fusion: ProtobotExport isn't in the list:** in Protobot click **Set up again** on the Fusion card, then close and
  reopen Fusion's Scripts and Add-ins window.
- **Fusion saved it but nothing happened in Protobot:** on the Fusion card click **Open a .pbcad…** and pick the newest
  file (it opens in the folder Fusion saves to).
- **Parts came in as custom parts:** they don't match a VEX part closely enough (a part you modelled yourself, or a
  heavily modified one). They still work; they're just not VEX parts.
- **The robot is lying on its side:** import again and change **Up axis** in the import window.
- **"Parts don't touch the rest of the robot":** your file leaves out what holds them (spacers, standoffs): they
  fall when simulated. Add what holds them in Protobot.
- **"Pieces were in the file more than once in the same place":** the export put every copy of a part in one spot;
  export the assembly again (in Onshape, export the Assembly tab, not a Part Studio).
- **Something else went wrong:** Help > Report a bug right after importing: the import's log goes with it.

## Coming soon

Mates and constraints from your CAD program, screws worked out from holes that line up, Onshape straight from your
account (with its mates), STEP files opened in Protobot, parts you drilled or cut on an
angle recognized, and four-bars and linkages in the mechanism check.
