using System;
using System.Collections.Generic;
using System.Linq;

namespace CriticalImpulse.Domain
{
    public sealed class MatchEngine
    {
        public const int InventoryCapacity = 3;
        private const int StartingModules = 2;

        private readonly Random random;
        private readonly IOpponent opponent;
        private readonly ImpulseGenerator generator;
        private readonly List<ModuleId> enabledModules = new List<ModuleId>();
        private readonly Participant player;
        private readonly Participant volt;
        private readonly Participant[] participants;
        private readonly MatchState declarationState;
        private readonly MatchState responseState;
        private readonly MatchState moduleReactionState;
        private readonly MatchState trustReactionState;
        private readonly MatchState damageReactionState;
        private readonly MatchState finishedState =
            new MatchState(MatchPhase.Finished);
        private MatchState state;
        private DuelTurn turn;
        private Participant decisionParticipant;
        private PendingModuleUse pendingModule;

        private string stepModuleMessage;
        private bool stepModuleUsed;
        private bool stepMeasurementUsed;

        public MatchEngine(int startingSegments, int measurementTokens,
            int cellCount, int criticalCount, IOpponent opponent,
            Random random, IReadOnlyList<ModuleId> enabledModules = null)
        {
            if (startingSegments < 1)
                throw new ArgumentOutOfRangeException(nameof(startingSegments));
            if (measurementTokens < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(measurementTokens));
            if (cellCount < 2)
                throw new ArgumentOutOfRangeException(nameof(cellCount));
            if (criticalCount < 1 || criticalCount >= cellCount)
                throw new ArgumentOutOfRangeException(nameof(criticalCount));

            this.opponent = opponent
                ?? throw new ArgumentNullException(nameof(opponent));
            this.random = random
                ?? throw new ArgumentNullException(nameof(random));
            foreach (ModuleId id in enabledModules ?? ModuleCatalog.All)
            {
                ModuleCatalog.Get(id);
                if (!this.enabledModules.Contains(id))
                    this.enabledModules.Add(id);
            }

            player = new Participant("Игрок", startingSegments,
                measurementTokens, InventoryCapacity);
            volt = new Participant("Вольт", startingSegments,
                measurementTokens, InventoryCapacity);
            participants = new[] { player, volt };
            turn = new DuelTurn(player, volt);
            declarationState = new MatchState(MatchPhase.Declaration,
                AdvanceOpponentDeclaration, UseOrdinaryModule,
                moduleBlockedReason: OrdinaryModuleBlockedReason);
            responseState = new MatchState(MatchPhase.Response,
                AdvanceOpponentResponse, QueueModule);
            moduleReactionState = new MatchState(MatchPhase.ModuleReaction,
                AdvanceOpponentReaction, UseCounterModule,
                () => ResolvePendingModule());
            trustReactionState = new MatchState(MatchPhase.TrustReaction,
                AdvanceOpponentReaction, QueueModule, RevealCell);
            damageReactionState = new MatchState(MatchPhase.DamageReaction,
                AdvanceOpponentReaction, QueueModule, FinishTurn);
            Enter(declarationState, player);
            generator = new ImpulseGenerator(cellCount, criticalCount, random);
            for (int i = 0; i < StartingModules; i++)
            {
                foreach (Participant participant in participants)
                    AwardModule(participant);
            }
        }

        public Participant Player => player;
        public Participant Opponent => volt;
        public Participant CurrentParticipant => turn.Author;
        public Participant DecisionParticipant => decisionParticipant;
        public Participant CurrentTarget => turn.Target;
        public int CycleNumber => generator.CycleNumber;
        public int CellsRemaining => generator.Remaining;
        public int CriticalRemaining => generator.CriticalRemaining;
        public int StableRemaining => CellsRemaining - CriticalRemaining;
        public bool IsOver => state == finishedState;
        public MatchPhase Phase => state.Phase;
        public ImpulseType CurrentClaim => turn.Claim;
        public int PendingDamage => Phase == MatchPhase.DamageReaction
            ? turn.Damage : 0;
        public int CellsPlayed { get; private set; }
        public ModuleId? PendingModule => pendingModule?.Module.Id;

        public StepFeedback Declare(Participant author, ImpulseType claim,
            Participant target)
        {
            RequireDecision(author, MatchPhase.Declaration);
            return PlayStep(() => DeclareTurn(claim, target));
        }

        public StepFeedback Respond(Participant responder,
            ResponseChoice choice)
        {
            RequireDecision(responder, MatchPhase.Response);
            return PlayStep(() => RespondToClaim(choice));
        }

        private TurnResolution DeclareTurn(ImpulseType claim, Participant target)
        {
            RequireParticipant(target);
            if (claim != ImpulseType.Stable && claim != ImpulseType.Critical)
                throw new ArgumentOutOfRangeException(nameof(claim));
            turn.Declare(claim, target);
            Enter(responseState, turn.Counterpart);
            return null;
        }

        private TurnResolution RespondToClaim(ResponseChoice choice)
        {
            if (choice != ResponseChoice.Trust
                && choice != ResponseChoice.Measure)
                throw new ArgumentOutOfRangeException(nameof(choice));

            if (choice == ResponseChoice.Measure)
            {
                decisionParticipant.SpendMeasurement();
                stepMeasurementUsed = true;
            }

            turn.Respond(choice);
            if (choice == ResponseChoice.Trust
                && OpenReaction(trustReactionState, turn.Author))
                return null;

            return RevealCell();
        }

        private TurnResolution RevealCell()
        {
            turn.Reveal(generator.Current);
            ClearReadings();
            if (!turn.Exposed && turn.Damage > 0
                && OpenReaction(damageReactionState, turn.Target))
                return null;

            return ResolveTurn();
        }

        private TurnResolution FinishTurn()
        {
            ClearReadings();
            return ResolveTurn();
        }

        private TurnResolution ResolveTurn()
        {
            generator.Consume();
            Participant recipient = turn.DamageRecipient;
            int damage = recipient.TakeDamage(turn.Damage);
            var result = new TurnResolution(turn.Author, turn.Target,
                damage > 0 ? recipient : null, turn.Actual, turn.Response,
                turn.Exposed, damage, turn.Grounded, turn.Shielded);
            if (!turn.Grounded && !turn.Exposed)
                ApplyImpulseEffects(result);
            UpdateStatistics(result);

            if (Array.Exists(participants, participant => participant.Segments == 0))
            {
                Enter(finishedState, turn.Author);
                return result;
            }

            if (generator.Remaining == 0)
            {
                generator.Recharge();
                foreach (Participant participant in participants)
                    AwardModule(participant);
            }

            turn = result.RepeatTurn
                ? new DuelTurn(turn.Author, turn.Counterpart)
                : new DuelTurn(turn.Counterpart, turn.Author);
            Enter(declarationState, turn.Author);
            return result;
        }

        private void ApplyImpulseEffects(TurnResolution result)
        {
            bool targetsAuthor = turn.Target == turn.Author;
            if (turn.Actual == ImpulseType.Critical)
            {
                if (targetsAuthor && result.DamageAmount > 0)
                    result.AwardedModule = AwardModule(turn.Author);
                return;
            }

            if (targetsAuthor)
            {
                result.RepeatTurn = true;
                result.RestoredMeasurement = turn.Author.RestoreMeasurement();
            }
            else
            {
                turn.Target.BlockNextModule();
                result.BlockedOtherModule = true;
            }
        }

        private void UpdateStatistics(TurnResolution result)
        {
            CellsPlayed++;
            if (result.Grounded) return;
            if (result.Response == ResponseChoice.Trust
                && turn.Claim != result.Actual)
                turn.Author.Statistics.SuccessfulBluffs++;
            if (result.Exposed)
                turn.Counterpart.Statistics.CorrectMeasurements++;
            if (!result.Exposed && result.DamageAmount > 0)
                turn.Target.Statistics.CriticalHitsTaken++;
        }

        private StepFeedback PlayStep(Func<TurnResolution> action)
        {
            stepModuleMessage = string.Empty;
            stepModuleUsed = false;
            stepMeasurementUsed = false;

            TurnResolution resolution = action();
            return new StepFeedback(stepModuleMessage, stepModuleUsed,
                stepMeasurementUsed, resolution);
        }

        private void Enter(MatchState nextState, Participant participant)
        {
            state = nextState;
            decisionParticipant = participant;
        }

        private void RequireDecision(Participant participant, MatchPhase expected)
        {
            if (Phase != expected || decisionParticipant != participant)
                throw new InvalidOperationException(
                    "Действие недоступно на текущем этапе хода.");
        }

        private void RequireParticipant(Participant participant)
        {
            if (Array.IndexOf(participants, participant) < 0)
                throw new ArgumentOutOfRangeException(nameof(participant));
        }

        public string ModuleReading(Participant participant)
        {
            RequireParticipant(participant);
            if (participant.KnownCell.HasValue)
            {
                string cell = participant.KnownCell == ImpulseType.Critical
                    ? "критическая" : "стабильная";
                return $"{participant.CellReadingSource}: {cell} ячейка.";
            }

            return participant.KnownNextCritical.HasValue
                ? $"{participant.SpectrumReadingSource}: " +
                    $"{participant.KnownNextCritical} из " +
                    $"{participant.KnownNextCount} ближайших — критические."
                : string.Empty;
        }

        public string ModuleUnavailableReason(Participant participant, int index)
        {
            RequireParticipant(participant);
            return ModuleUnavailableReason(participant, index, out _);
        }

        private string ModuleUnavailableReason(Participant owner, int index,
            out LaboratoryModule module)
        {
            module = null;
            if (index < 0 || index >= owner.Inventory.Count)
                return "Пустой слот.";
            if (IsOver) return "Дуэль завершена.";

            module = ModuleCatalog.Find(owner.Inventory[index]);
            return decisionParticipant == owner
                ? ModuleUnavailableReason(owner, module, state)
                : ModulePhaseMessage(module);
        }

        private static string ModuleUnavailableReason(Participant owner,
            LaboratoryModule module, MatchState state)
        {
            if (module.Phase != state.Phase) return ModulePhaseMessage(module);

            string blocked = state.ModuleBlockedReason();
            return blocked.Length > 0
                ? blocked : module.UnavailableReason(owner);
        }

        private static string ModulePhaseMessage(IModule module) =>
            module.Phase == MatchPhase.Declaration
                ? "Применяется до заявления на своём ходу."
                : "Нет подходящего события.";

        private string OrdinaryModuleBlockedReason()
        {
            if (turn.OrdinaryBlocked)
                return "Обычные приборы заблокированы на этот ход.";
            return turn.OrdinaryUsed
                ? "Обычный прибор на этом ходу уже применялся." : string.Empty;
        }

        public StepFeedback TryUseModule(Participant owner, int index)
        {
            RequireParticipant(owner);
            string reason = ModuleUnavailableReason(owner, index, out var module);
            return reason.Length == 0
                ? PlayStep(() => ConsumeModule(owner, index, module)) : null;
        }

        public StepFeedback PassReaction(Participant participant)
        {
            RequireParticipant(participant);
            return PlayStep(() => SkipReaction(participant));
        }

        private TurnResolution ConsumeModule(Participant owner, int index,
            IModule module)
        {
            owner.RemoveModuleAt(index);
            stepModuleUsed = true;
            owner.Statistics.ModulesUsed++;
            return state.UseModule(module, owner);
        }

        private TurnResolution UseCounterModule(IModule module,
            Participant owner) => ResolvePendingModule(
                ApplyModule(module, owner).Cancelled ? module : null);

        private TurnResolution UseOrdinaryModule(IModule module, Participant owner)
        {
            turn.ConsumeOrdinaryAction();
            return QueueModule(module, owner);
        }

        private TurnResolution QueueModule(IModule module, Participant owner)
        {
            pendingModule = new PendingModuleUse(module, owner, state);
            if (!OpenReaction(moduleReactionState, turn.CounterpartOf(owner)))
                return ResolvePendingModule();

            stepModuleMessage = $"{owner.Name}: «{module.Name}».";
            return null;
        }

        private TurnResolution SkipReaction(Participant participant)
        {
            if (decisionParticipant != participant)
                throw new InvalidOperationException(
                    "Сейчас нет вашей реакции.");

            if (!state.IsReaction)
                throw new InvalidOperationException("Нет окна реакции.");

            return state.Resume();
        }

        private TurnResolution ResolvePendingModule(IModule counter = null)
        {
            PendingModuleUse pending = pendingModule;
            Enter(pending.PreviousState, pending.Owner);
            pendingModule = null;
            stepModuleMessage = counter == null
                ? $"{pending.Owner.Name}: «{pending.Module.Name}»."
                : $"{counter.Name} отменил прибор «{pending.Module.Name}».";
            if (counter == null) ApplyModule(pending.Module, pending.Owner);

            return turn.Grounded ? FinishTurn() : state.Resume();
        }

        private ModuleUse ApplyModule(IModule module, Participant owner)
        {
            var use = new ModuleUse(generator, owner, turn, module.Name);
            module.Apply(use);
            if (use.QueueChanged) ClearReadings();
            return use;
        }

        private bool OpenReaction(MatchState reaction, Participant participant)
        {
            if (!AvailableModules(participant, reaction).Any()) return false;

            Enter(reaction, participant);
            return true;
        }

        private static IEnumerable<(LaboratoryModule Module, int Index)>
            AvailableModules(Participant participant, MatchState state)
        {
            for (int i = 0; i < participant.Inventory.Count; i++)
            {
                LaboratoryModule module =
                    ModuleCatalog.Find(participant.Inventory[i]);
                if (ModuleUnavailableReason(participant, module, state)
                    .Length == 0)
                    yield return (module, i);
            }
        }

        private ModuleId? AwardModule(Participant owner)
        {
            if (!owner.CanReceiveModule || enabledModules.Count == 0)
                return null;
            ModuleId id = enabledModules[random.Next(enabledModules.Count)];
            owner.ReceiveModule(id);
            return id;
        }

        private void ClearReadings()
        {
            foreach (Participant participant in participants)
                participant.ClearReading();
        }

        public StepFeedback AdvanceOpponent()
        {
            if (IsOver || decisionParticipant != volt)
                throw new InvalidOperationException("Сейчас не ход Вольта.");

            return PlayStep(state.AdvanceOpponent);
        }

        private TurnResolution AdvanceOpponentDeclaration()
        {
            var slots = AvailableModules(volt, declarationState).ToArray();
            var available = slots.Select(slot => slot.Module.Id)
                .Distinct().ToArray();
            OpponentContext context = CreateOpponentContext(available);
            ModuleId? chosen = opponent.ChooseModule(context);
            var selected = Array.Find(slots, slot => slot.Module.Id == chosen);
            if (selected.Module != null)
                return ConsumeModule(volt, selected.Index, selected.Module);

            return DeclareTurn(opponent.ChooseClaim(context),
                opponent.ChooseTarget(context));
        }

        private TurnResolution AdvanceOpponentResponse()
        {
            if (volt.Measurements == 0)
                return RespondToClaim(ResponseChoice.Trust);

            var context = CreateOpponentContext(Array.Empty<ModuleId>());
            return RespondToClaim(opponent.ChooseResponse(context,
                CurrentClaim, CurrentTarget));
        }

        private TurnResolution AdvanceOpponentReaction()
        {
            MatchState interrupted = pendingModule?.PreviousState ?? state;
            bool declared = interrupted != declarationState;
            int damage = interrupted == damageReactionState
                ? turn.Damage : turn.PotentialDamage;
            Participant target = declared ? CurrentTarget : null;
            OpponentContext context =
                CreateOpponentContext(Array.Empty<ModuleId>());
            var considered = new HashSet<ModuleId>();
            foreach (var slot in AvailableModules(volt, state))
            {
                ModuleId reaction = slot.Module.Id;
                if (considered.Add(reaction) && opponent.ShouldReact(context,
                    reaction, PendingModule, target, declared ? damage : 0))
                    return ConsumeModule(volt, slot.Index, slot.Module);
            }

            return state.Resume();
        }

        private OpponentContext CreateOpponentContext(
            IReadOnlyList<ModuleId> available)
        {
            Participant other = turn.CounterpartOf(volt);
            return new OpponentContext(volt, other,
                CellsRemaining, CriticalRemaining, volt.Segments, other.Segments,
                volt.Measurements, other.Measurements, volt.MeasurementCapacity,
                volt.KnownCell,
                volt.KnownNextCritical, volt.KnownNextCount, available,
                turn.PotentialDamage);
        }
    }
}
