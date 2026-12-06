using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Protobot.Builds {
    /// <summary>V2 (build 134, the user's ask: a standard for every part that goes into Protobot, so each one works for
    /// every user the way it's meant to, competition or classroom): what each kind of part is for (its role), what
    /// people use it for, and the checks that prove the app does it. PartChecker makes every part and runs its role's
    /// checks; `Docs/Part standards.md` is this table written out.</summary>
    public static class PartStandards {
        public enum Role {
            Structure, Screw, Nut, Spacer, Standoff, Shaft, AxleHolder, Rotor, Kit, Motor, Sensor, Electronics,
            Pneumatic, Moving, GameElement, Strand, Custom, Other,
        }

        public class Standard {
            public Role role;
            public string title;
            public string[] uses;       // what it's for (each use backed by a check where the app can test it)
            public bool needsHoles;     // has holes other parts go through or into
            public bool cuttable;       // the saw may cut it
        }

        public static readonly Dictionary<Role, Standard> All = new() {
            [Role.Structure] = new Standard {
                role = Role.Structure, title = "Structure (channels, angles, plates, rails, gussets, brackets)", needsHoles = true, cuttable = true,
                uses = new[] {
                    "The frame of a robot or a classroom build: screws go through its holes (0.5\" apart) into nuts or standoffs.",
                    "Cut to length with the saw, drilled with the drill, plates bent with the bend tool.",
                    "Shafts turn in its round holes (with or without a bearing).",
                },
            },
            [Role.Screw] = new Standard {
                role = Role.Screw, title = "Screws and threaded fasteners", cuttable = true,
                uses = new[] {
                    "Joins parts: goes through holes in line and threads into a nut, standoff or tapped hole.",
                    "A joint (right-click) lets parts pivot on it; wheels, gears and sprockets can spin on it as an axle.",
                },
            },
            [Role.Nut] = new Standard {
                role = Role.Nut, title = "Nuts and nut retainers", needsHoles = true,
                uses = new[] { "Takes a screw's thread (its hole is threaded); a retainer holds a nut in place." },
            },
            [Role.Spacer] = new Standard {
                role = Role.Spacer, title = "Spacers and washers", needsHoles = true, cuttable = true,
                uses = new[] { "Slides onto a screw or shaft to space parts apart (snaps onto the free stretch beside its neighbour)." },
            },
            [Role.Standoff] = new Standard {
                role = Role.Standoff, title = "Standoffs and couplers", needsHoles = true, cuttable = true,
                uses = new[] { "Threaded at both ends: holds two layers apart, a screw in each end.", "Drilled across or into its end, bent with the bend tool." },
            },
            [Role.Shaft] = new Standard {
                role = Role.Shaft, title = "Shafts", cuttable = true,
                uses = new[] { "Goes through bearings and into motors; gears, wheels and sprockets lock on it and turn with it.", "Cut with the saw, drilled across." },
            },
            [Role.AxleHolder] = new Standard {
                role = Role.AxleHolder, title = "Bearings, collars, lock bars and inserts", needsHoles = true,
                uses = new[] { "Holds a shaft: a bearing lets it turn in a frame, a collar stops it sliding, a lock bar fixes it to the frame." },
            },
            [Role.Rotor] = new Standard {
                role = Role.Rotor, title = "Gears, sprockets, wheels and pulleys", needsHoles = true, cuttable = true,
                uses = new[] {
                    "Goes on a shaft (locked, turns with it) or a screw (spins free) by its middle hole.",
                    "Gears mesh with gears whose pitch circles touch; sprockets take a chain; wheels drive the robot in Simulate.",
                    "Turns in Build when dragged or driven by a motor, and in Simulate.",
                },
            },
            [Role.Kit] = new Standard {
                role = Role.Kit, title = "Advanced Gear Kit mechanisms (bevel, worm, lead screw, rack, cam, crank, ratchet, winch)", needsHoles = true, cuttable = true,
                uses = new[] {
                    "Turns or slides with its partner as VEX's kit does: bevels at right angles, a worm turns its wheel, a lead screw drives its nut, a rack its pinion, a cam lifts its follower.",
                    "Classroom: shows each mechanism's ratio and motion when turned by hand in Build.",
                },
            },
            [Role.Motor] = new Standard {
                role = Role.Motor, title = "Motors", needsHoles = true,
                uses = new[] { "Drives a shaft in its square socket: runs from its keys, the Devices window, robot code and in Simulate.", "Has a smart port for its cable; can't be cut." },
            },
            [Role.Sensor] = new Standard {
                role = Role.Sensor, title = "Sensors and 3-wire devices", needsHoles = true,
                uses = new[] { "Mounts by its holes; its readings show in the Devices window and robot code (on its port).", "Can't be cut." },
            },
            [Role.Electronics] = new Standard {
                role = Role.Electronics, title = "Brain, battery, radio, controller and other electronics", needsHoles = false,
                uses = new[] { "The robot's control system: the Brain lists every device by port; the battery powers it in Simulate.", "Can't be cut." },
            },
            [Role.Pneumatic] = new Standard {
                role = Role.Pneumatic, title = "Pneumatics (cylinders, tanks, valves, fittings)", needsHoles = true,
                uses = new[] { "Cylinders extend and retract (keys, robot code, Simulate) on air from the tanks through tubing.", "Fittings screw into ports; tubing runs between push-in ports." },
            },
            [Role.Moving] = new Standard {
                role = Role.Moving, title = "Hinges, joints, slides, claws and bumpers", needsHoles = true,
                uses = new[] { "A part with pieces that move: hinges swing, slides run along their channel, the claw opens and closes.", "Can't be cut where its pieces move." },
            },
            [Role.GameElement] = new Standard {
                role = Role.GameElement, title = "Game elements and field parts",
                uses = new[] { "Practice and scoring: pins, cups, goals and field pieces at their real size; pins and cups stack." },
            },
            [Role.Strand] = new Standard {
                role = Role.Strand, title = "Chains, bands, string, tubing, cables, zip ties (made by their tools)",
                uses = new[] { "Made by its tool between parts (not from a model): it follows them and works in Simulate." },
            },
            [Role.Custom] = new Standard {
                role = Role.Custom, title = "Custom parts (imported models, polycarbonate)",
                uses = new[] { "The team's own parts: imported models with their holes, plastic pieces drawn in the sketcher." },
            },
            [Role.Other] = new Standard {
                role = Role.Other, title = "Other parts", needsHoles = false,
                uses = new[] { "A part with no role of its own yet: give it one in PartStandards.RoleOf." },
            },
        };

        private static bool Has(string s, params string[] words) => words.Any(w => s.IndexOf(w, System.StringComparison.OrdinalIgnoreCase) >= 0);

        /// <summary>A part's role from its id (and the part, once made).</summary>
        public static Role RoleOf(string id, GameObject part = null) {
            id ??= "";
            var type = id.Split('-')[0];
            var rest = id.Length > type.Length ? id.Substring(type.Length + 1) : "";
            switch (type) {
                case "CHAN": case "BAND": case "PTUB": case "WIRE": case "STRG": case "ZIPT": case "BNDR": return Role.Strand;
                case "CUST": case "POLY": return Role.Custom;
                case "BLOK": case "CGOL": case "FELD": case "LOAD": case "LGOL": case "PUBA": case "RING": case "DISC": case "SAKE": return Role.GameElement;
            }
            if (type.StartsWith("OV")) return Role.GameElement;
            if (Has(rest, "Link") && Has(rest, "Chain", "Tread")) return Role.Strand;   // chain and tread links: the chain tool lays them
            if (Motion.GearKit.Kind(id) != Motion.KitKind.None) return Role.Kit;
            if (type == "MOTR" || (type == "VXV5ELECTRONICS" && Has(rest, "Motor") && !Has(rest, "Cartridge"))) return Role.Motor;
            if (type == "PNMT" || type == "TANK" || type == "VXPNEUMATICS") return Role.Pneumatic;
            if (part != null && Devices.V5Brain.KindOf(part) is Devices.DeviceKind kind && kind != Devices.DeviceKind.Motor) return Role.Sensor;
            if (type == "SNSR" || type == "SWCH" || type == "VXSENSORS") return Role.Sensor;
            if (type == "BTCL" || Has(rest, "Battery Clip", "Brain Mount")) return Role.Structure;   // plastic clips and mounts that hold electronics
            if (type == "BRAN" || type == "BTRY" || type == "RDIO" || type == "VXV5ELECTRONICS") return Role.Electronics;
            if (Has(rest, "Bracket", "Mount", "Plate Stock")) return Role.Structure;   // gearbox brackets, motor mounts...
            if (type == "SCRW" || (part != null && part.GetComponent<Screw>() != null)) return Role.Screw;
            if (type == "NUT" || type == "HexNR" || (type == "VXHARDWARE" && Has(rest, "Nut") && !Has(rest, "Retainer Plate"))) return Role.Nut;
            if (Has(rest, "Retainer") || ((type == "GSET" || type == "VXGUSSETSVEX") && Has(rest, "Coupler"))) return Role.Structure;   // they hold standoffs or join channels end to end
            if (type == "SNDF" || type == "VXSTANDOFFVEX" || Has(rest, "Standoff", "Coupler")) return Role.Standoff;
            if (type == "SPCR" || type == "WSHR" || type == "VXSPACERS" || type == "RSSP" || Has(rest, "Spacer", "Washer")) return Role.Spacer;
            if (type == "SHFT" || (Has(rest, "Shaft") && !Has(rest, "Collar", "Insert", "Bearing", "Lock", "Coupler", "Adapter", "Spacer"))) return Role.Shaft;
            if (type == "BRNG" || type == "BLCK" || type == "CLMP" || type == "LKBR" || type == "VXBALLBEARINGS" || Has(rest, "Bearing", "Collar", "Lock Bar", "Insert", "Clamp")) return Role.AxleHolder;
            if (type == "GEAR" || type == "SPKT" || type == "OMNI" || type == "TWHL" || type == "FWHL" || type == "MECN" || type == "VXGEARS" || type == "VXSPROCKETS"
                || type == "VXWHEELS" || Has(rest, "Pulley", "Sprocket", "Wheel", "Gear")) return Role.Rotor;
            if (type == "VXHINGES" || type == "LMTK" || type == "VXSLIDEASSEMBLYP" || type == "RBMP" || Has(rest, "Hinge", "Claw", "Universal Joint", "Slide", "Bumper", "Truck")) return Role.Moving;
            if (type == "CCHL" || type == "ANGL" || type == "RAIL" || type == "RAILS" || type == "UCHL" || type == "PLTE" || type == "BSPT" || type == "GSET"
                || type.StartsWith("VXANGLE") || type == "VXBRACKETS" || type == "VXCCHANNELSTOCK" || type == "VXCHASSISRAILS" || type == "VXGUSSETSVEX"
                || type == "VXMISCELLANEOUS" || type == "VXPLATESTOCK" || type == "VXSEGMENTEDANGLE" || type == "VXSLOTTEDANGLE" || type == "VXSTRUCTUREPARTS"
                || type == "VXHARDWARE") return Role.Structure;
            if (type == "VXMOTIONPARTS" || type == "VXSHAFTPARTS" || type == "VXHIGHSTRENGTHSH") return Role.AxleHolder;
            return Role.Other;
        }

        /// <summary>Why a part isn't in the parts list on purpose (null: it should be). The catalog's rules (CLAUDE.md,
        /// "Catalog rule"): each part once; pre-cut or pre-drilled copies (the saw and drill make them), full-length
        /// stock (cut from), reference and template models, "threads shown" copies, VEX IQ parts, VEX's screws and nuts
        /// (the original's carry the screw/nut behaviour), parts the original already has, older game fields.</summary>
        public static string LeftOutReason(string id) {
            var u = (id ?? "").ToUpperInvariant();
            var type = u.Split('-')[0];
            if (type == "CUST" || type == "POLY") return "custom parts are the team's own";
            if (Regex.IsMatch(u, @"\bIQ\b|VEX IQ")) return "a VEX IQ part";
            if (Has(u, "THREADS SHOWN", "THREADED VERSION")) return "a \"threads shown\" copy of a part listed";
            if (Has(u, "TEMPLATE", "REFERENCE", "SIZING TOOL", "CROSS SECTION")) return "a template or reference model";
            if (Has(u, "HALF CUT", "HALF-CUT", "CUT ", "DRILLED", "SHAVED", "PRE-CUT", "MODIFIED")) return "pre-cut or pre-drilled (the saw and drill make it)";
            if (type == "VXCCHANNELSTOCK" || type == "VXANGLESTOCK" || type == "VXPLATESTOCK" || Has(u, "STOCK")) return "full-length stock the channels are cut from";
            if (Has(u, "ANTI-STATIC", "ANTI STATIC")) return "the same model as the wheel listed";
            if (type == "FELD" || type == "PUBA" || type == "RING" || type == "DISC" || type == "SAKE" || type == "BLOK" || type == "CGOL" || type == "LGOL" || type == "LOAD")
                return "an older game's field part";
            if (type == "OVFL") return "the field is loaded by the game, not placed";
            // V2 (build 134): what the checker's first run found unlisted, each looked at by hand. Parts made by a tool:
            if (type == "BAND") return "made with the rubber band tool (Motion > Rubber bands & tubing)";
            if (type == "CHAN") return "made with the Chain tool (Motion > Sprockets & chain > Chain)";
            if (type == "PTUB") return "made with the tubing tool (Pneumatics > Tubing)";
            if (type == "WIRE") return "made with the wiring tool (Electronics > Wiring)";
            if (type == "STRG") return "made with the String tool (Motion > String, winches and pulleys)";
            if (type == "ZIPT") return "made with the zip tie tool (Hardware > Zip ties)";
            if (type == "BNDR") return "made with the band roller tool (Motion > Rubber bands & tubing)";
            if (type.StartsWith("VXCHAIN") && Has(u, "LINK")) return "a chain link: the Chain tool lays them";
            // VEX-CAD's copy of a part the original has (with its behaviour), listed as the original's:
            if (type == "VXHARDWARE" && Regex.IsMatch(u, @"(HEX|STAR) SCREW$")) return "VEX's screw model: the original's screws (Hardware > Screws) carry the screw behaviour";
            if (type == "VXHARDWARE" && Has(u, "RUBBER BUMPER")) return "the original's rubber bumper (RBMP) is listed";
            if (u == "VXHARDWARE-RUBBER LINK BENT") return "the bent copy: the Bend tool bends the rubber link";
            if (u == "VXBALLBEARINGS-SET SCREW") return "part of a shaft collar (its set screw hole takes a screw)";
            if (type == "VXHINGES") return Has(u, "PIN") ? "part of the hinge (the hinge turns on its own pin)" : "only the 5 hole hinge is listed (one hinge part, both leaves and the pin)";
            if (u == "VXHIGHSTRENGTHSH-24\" HS SHAFT" || u == "VXSHAFTPARTS-12\" SHAFT") return "shafts come by length (Motion > Shafts) and the saw cuts them";
            if (u == "VXSTANDOFFVEX-7/8\" STANDOFF") return "standoffs come by length (Hardware > Standoffs)";
            if (u.StartsWith("VXSHAFTPARTS-SHAFT COLLAR")) return "the original's shaft collar is listed";
            if (type == "VXMOTIONPARTS" && Has(u, "INSERT", "SHAFT ADAPTER")) return "inserts are put in wheels' and gears' middle holes by themselves (silver on a shaft, bronze on a screw)";
            if (type == "VXPNEUMATICS" && Has(u, "PISTON")) return "the cylinders (Pneumatics > Cylinders) are listed, with their moving rods";
            if (u == "VXPNEUMATICS-V5 PNEUMATIC AIR RESERVOIR") return "the V5 tank (TANK-V5) is listed";
            if (type == "VXSENSORS" && Has(u, "CORTEX BUMPER", "LINE TRACKER", "POTENTIOMETER")) return "the original's 3-wire sensor is listed";
            if (type == "VXV5ELECTRONICS" && Has(u, "-BATTERY", "-BRAIN", "-RADIO") && !Has(u, "CLIP", "MOUNT", "CABLE")) return "the original's Brain, Battery and Radio are listed";
            if (type == "VXWHEELS" && Has(u, "OMNI WHEEL", "TRACTION WHEEL", "MECANUM WHEEL") && !u.StartsWith("VXWHEELS-2\" MECANUM")) return "the original's wheel of that size is listed";
            if (type == "VXWHEELS" && Has(u, "FLEX WHEEL") && Regex.IsMatch(u, @"WIDE$")) return "a narrower flex wheel: the full-width one is listed and the saw cuts it";
            if (u == "VXADVANCEDGEARS-RACK GEAR") return "the gear kit's rack (MCMS) is listed";
            if (u == "VXBRACKETS-RACK GEARBOX BRACKET") return "the same as VXADVANCEDGEARS-Rack Gearbox Bracket (listed)";
            if (u == "VXGUSSETSVEX-ANGLE CORNER") return "the original's angle corner (GSET) is listed";
            if (type == "VXSEGMENTEDANGLE" && Has(u, "(25)")) return "the 35 hole one is listed and the saw cuts it";
            if (type == "VXCHAIN9P" && Has(u, "FLAP")) return "not supported yet: VEX's rubber chain flaps (Intake flaps puts zip ties on a chain instead)";
            return null;
        }
    }
}
