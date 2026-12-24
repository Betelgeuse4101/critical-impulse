using System;

namespace CriticalImpulse.Domain
{
    internal sealed class DuelTurn
    {
        public DuelTurn(Participant author, Participant counterpart)
        {
            Author = author;
            Counterpart = counterpart;
            Target = author;
            OrdinaryBlocked = author.TakeModuleBlock();
        }

        public Participant Author { get; }
        public Participant Counterpart { get; }
        public ImpulseType Claim { get; private set; }
        public Participant Target { get; private set; }
        public ResponseChoice Response { get; private set; }
        public ImpulseType Actual { get; private set; }
        public int Damage { get; private set; }
        public int PotentialDamage { get; private set; } = 1;
        public bool Exposed { get; private set; }
        public bool Grounded { get; private set; }
        public bool Shielded { get; private set; }
        public bool OrdinaryBlocked { get; }
        public bool OrdinaryUsed { get; private set; }
        public Participant DamageRecipient => Exposed ? Author : Target;

        public void Declare(ImpulseType claim, Participant target)
        {
            Claim = claim;
            Target = target;
        }

        public void Respond(ResponseChoice choice) => Response = choice;

        public void Reveal(ImpulseType actual)
        {
            Actual = actual;
            Exposed = Response == ResponseChoice.Measure && Actual != Claim;
            if (Exposed || Actual == ImpulseType.Critical)
                Damage = PotentialDamage;
        }

        public void Ground(ImpulseType actual)
        {
            Actual = actual;
            Grounded = true;
        }

        public void Shield()
        {
            Damage--;
            Shielded = true;
        }

        public Participant CounterpartOf(Participant participant)
        {
            if (participant == Author) return Counterpart;
            if (participant == Counterpart) return Author;

            throw new ArgumentOutOfRangeException(nameof(participant));
        }

        public void Invert() => Target = CounterpartOf(Target);

        public void Amplify() => PotentialDamage = 2;
        public void ConsumeOrdinaryAction() => OrdinaryUsed = true;
    }
}
