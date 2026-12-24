using System.Collections;
using CriticalImpulse.Domain;
using UnityEngine;

namespace CriticalImpulse.Presentation
{
    internal sealed class DuelPlayback
    {
        private const float DamagePause = 0.18f;

        private readonly GameTableView table;
        private readonly DuelTableView view;
        private readonly GameAudio sound;
        private string moduleEvent = string.Empty;

        public DuelPlayback(GameTableView table, DuelTableView view,
            GameAudio sound)
        {
            this.table = table;
            this.view = view;
            this.sound = sound;
        }

        public void Start()
        {
            moduleEvent = string.Empty;
            sound.StartDuel();
        }

        public void Stop() => sound.StopDuel();

        public void ShowFeedback(StepFeedback feedback)
        {
            if (feedback.ModuleUsed) sound.Module();
            if (feedback.MeasurementUsed) sound.Measurement();
            if (string.IsNullOrEmpty(feedback.ModuleEventMessage)) return;

            moduleEvent = feedback.ModuleEventMessage;
            view.ShowModuleEvent(moduleEvent);
        }

        public IEnumerator Play(MatchEngine match, TurnResolution result)
        {
            view.LockInput(match);
            view.ShowResolution(result, moduleEvent);
            moduleEvent = string.Empty;

            Participant target = result.Target;
            bool critical = result.Actual == ImpulseType.Critical;
            bool blocked = result.Exposed || result.Grounded ||
                (result.Shielded && result.DamageAmount == 0);
            Color tint = blocked || !critical ? UiStyle.Muted
                : table.ParticipantColor(target);
            sound.Charge();
            yield return table.PhysicsView.Play(table.GeneratorOrigin,
                table.Destination(target), tint, blocked, table.SetCharge,
                () => sound.Arc(critical && !blocked));

            if (result.DamagedParticipant == null) yield break;
            table.FlashDamage(result.DamagedParticipant, result.DamageAmount);
            sound.Damage();
            yield return new WaitForSecondsRealtime(DamagePause);
        }

        public void ShowResult(MatchEngine match)
        {
            bool playerWon = match.Opponent.Segments == 0;
            view.ShowResult(match, playerWon);
            sound.Result(playerWon);
        }
    }
}
