using System.Collections.Generic;
using CriticalImpulse.Domain;

namespace CriticalImpulse.Presentation
{
    internal readonly struct DuelControls
    {
        private static readonly Dictionary<MatchPhase, DuelPanel> PlayerPanels =
            new Dictionary<MatchPhase, DuelPanel>
            {
                [MatchPhase.Declaration] = DuelPanel.Declaration,
                [MatchPhase.Response] = DuelPanel.Response
            };

        public DuelControls(MatchEngine match)
        {
            Panel = SelectPanel(match);
            CanMeasure = Panel == DuelPanel.Response &&
                match.Player.Measurements > 0;
        }

        public DuelPanel Panel { get; }
        public bool CanMeasure { get; }
        public bool PlayerDecides => Panel == DuelPanel.Declaration ||
            Panel == DuelPanel.Response || Panel == DuelPanel.Reaction;

        private static DuelPanel SelectPanel(MatchEngine match)
        {
            if (match.IsOver) return DuelPanel.Hidden;
            if (match.DecisionParticipant != match.Player)
                return DuelPanel.Opponent;

            return PlayerPanels.TryGetValue(match.Phase, out DuelPanel panel)
                ? panel : DuelPanel.Reaction;
        }
    }
}
