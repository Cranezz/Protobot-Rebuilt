# Protobot Rebuilt V2, v2.0 Beta 2 (build 171)

Builds 168 to 171: things players asked for on Discord and GitHub. Shift+click to pick several parts, building on a
field, gears that spin on their shaft, a key hint panel and Notebook fixes.

## New
- **Pick several parts**: with a part selected, Shift+click adds or removes parts. Move, copy (Ctrl+C) or delete
  (Delete) exactly those parts.
- **Build on a field**: View > Field puts a game's field round your robot. Simulate runs on it with real game pieces.
- **Round inserts**: right-click a wheel, gear or sprocket > Round insert. It spins freely on its shaft, like an idler.
- **Key hints** (bottom left): the keys that work right now, for what you're holding or hovering. Over a hole, pick
  which screw and nut C puts in. Turn it off in Settings > Preferences > General > Key hints.
- **Quick screws**: Settings > Preferences > Building chooses the screw (button head, flat head, nylon) and nut C uses.
- **Free build rules**: Settings > Preferences > Building > Rules turns off the V5RC checks and the plastic limits.
- **Imports find their holes**: an imported model has every hole it finds selected at once.

## Changed
- Gears and cases are for accounts: guests see the Shop locked with a button to make a free account.
- Settings > Preferences has more tabs (General, Building, Camera, Parts list, Online) and scrolls.
- **Notebook**: Pictures, Exploded view, Drawings and Build instructions each keep their own angle, view, background
  and parts. Exploded view and Build instructions have their own Angle and Background buttons.
- Pasting a part with a skin keeps the skin only if you have one left; otherwise it gets its own colors.
- The old plain color skins are gone from the Shop (the Color tool paints any color for free).
- Skin previews in the part panel zoom in on long parts.
- Flat head and nylon screws snap into holes; a flat head sits down in the hole until it touches the metal.
- Undo and redo arrows point the right way, the parts panel's fold button is easier to see and reopens from the top
  right, and the view cube moves over when the Code panel is open.
- Help > Protobot V2 on GitHub.

## Fixed
- Drawings and build instructions showed pulled-apart parts from the Exploded view.
- Build instructions showed parts where they were first dropped instead of where they ended up.
- Holding Shift over parts selected and deselected them over and over, with a loud noise.
- The charm hint card was too big.
