using System.Linq;
using UnityEngine;

namespace Protobot.Game {
    // V2: a competition game the app can play: its field models (Assets/Protobot/Field/<game>, full detail and light)
    // and its timing. Kept in Resources/Games so a built app can load the fields. Made by
    // Tools > Protobot > Build Game Definitions (Editor/GameDefinitionBuilder).
    [CreateAssetMenu(menuName = "Protobot/Game Definition")]
    public class GameDefinition : ScriptableObject {
        public string title = "Override";
        public string season = "2026-27";
        public string program = "V5RC";
        [Tooltip("The full-detail field (drawn on Medium and above).")]
        public GameObject field;
        [Tooltip("The light field: drawn on Very Low and Low, and always the source of the collision shapes.")]
        public GameObject fieldLight;
        public float skillsSeconds = 60f;
        [Tooltip("V2 (build 141): where it comes in the Play page's list (the current season first).")]
        public int order;

        public string Name => $"{program} {title} ({season})";

        /// <summary>V2 (build 141, issue #11): High Stakes (2024-25): its own pieces, start rules and scoring.</summary>
        public bool HighStakes => title == "High Stakes";

        /// <summary>V2 (build 188): RECF's Pinnacle (2026-27): Override's field elements laid out its way, its own start
        /// rules and scoring (GameField.Pinnacle, SkillsGame.Pinnacle).</summary>
        public bool Pinnacle => title == "Pinnacle";

        /// <summary>The games, current season first.</summary>
        public static GameDefinition[] All() => Resources.LoadAll<GameDefinition>("Games").OrderBy(g => g.order).ThenBy(g => g.title).ToArray();

        /// <summary>V2 (build 141): the current season's VEX game (online matches, the leaderboard and events play it).</summary>
        public static GameDefinition Current => All().FirstOrDefault(g => !g.HighStakes && !g.Pinnacle);
    }
}
