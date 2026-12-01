using UnityEngine;

namespace Protobot.Motion {
    /// <summary>V2 (V5 Claw): which of a VEX part's sub-meshes are moving pieces (by name, "" = the part itself), from its
    /// model's material names "&lt;color&gt;#&lt;piece&gt;" (Editor/VexPartImporter). Motion/ClawMotion moves the claw's.</summary>
    public class PartPieces : MonoBehaviour {
        public string[] pieces;
    }
}
