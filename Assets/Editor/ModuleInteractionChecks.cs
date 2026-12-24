using System;
using CriticalImpulse.Domain;

internal static class ModuleInteractionChecks
{
    public static void Run()
    {
        CancelCoil();
        CancelShield();
        InvertAfterTrust();
        InverterThenShieldKeepsFeedback();
        StableBlocksOrdinary();
        CriticalSelfAwardsModule();
        OpponentReadsOnlyItsOwnProbe();
        ArmedCoilIsPublicBeforeReveal();
        Console.WriteLine("MODULE_INTERACTIONS_PASS");
    }

    private static void CancelCoil()
    {
        var match = NewMatch(ModuleId.ResonanceCoil,
            ModuleId.ProtectionAutomaton);

        StepFeedback pendingCoil = match.TryUseModule(match.Player, 0);
        Require(match.Phase == MatchPhase.ModuleReaction
            && match.DecisionParticipant == match.Opponent
            && match.PendingModule == ModuleId.ResonanceCoil,
            "The automaton must react before the coil takes effect.");
        Require(pendingCoil?.ModuleUsed == true && pendingCoil.Resolution == null
            && pendingCoil.ModuleEventMessage.Contains(
                ModuleCatalog.Get(ModuleId.ResonanceCoil).Name),
            "The step must report the pending module before it takes effect.");
        StepFeedback counter = match.TryUseModule(match.Opponent, 0);
        Require(match.Phase == MatchPhase.Declaration
            && match.PendingModule == null
            && match.Player.Statistics.ModulesUsed == 1
            && match.Opponent.Statistics.ModulesUsed == 1
            && counter?.ModuleUsed == true
            && counter.ModuleEventMessage.StartsWith(
                ModuleCatalog.Get(ModuleId.ProtectionAutomaton).Name),
            "A counter must consume both modules and resume declaration.");

        match.Declare(match.Player, ImpulseType.Critical, match.Opponent);
        TurnResolution result = match.AdvanceOpponent().Resolution;
        Require(result.DamageAmount == 1 && match.Opponent.Segments == 3,
            "The cancelled coil must not double critical damage.");
    }

    private static void CancelShield()
    {
        var match = NewMatch(ModuleId.ProtectionAutomaton,
            ModuleId.FaradayCage);

        match.Declare(match.Player, ImpulseType.Critical, match.Opponent);
        Require(match.AdvanceOpponent().Resolution == null
            && match.Phase == MatchPhase.DamageReaction
            && match.PendingDamage == 1 && match.Opponent.Segments == 4,
            "The cage window must precede applying critical damage.");
        StepFeedback cage = match.TryUseModule(match.Opponent, 0);
        Require(cage?.ModuleUsed == true && match.Phase == MatchPhase.ModuleReaction
            && match.DecisionParticipant == match.Player
            && match.PendingModule == ModuleId.FaradayCage,
            "The automaton must be available against a reactive cage.");
        TurnResolution result = match.TryUseModule(match.Player, 0)?.Resolution;
        Require(result != null && result.DamageAmount == 1 && !result.Shielded
            && result.DamagedParticipant == match.Opponent
            && match.Opponent.Segments == 3 && match.CellsRemaining == 5,
            "Countering the cage must finalize the same cell exactly once.");
    }

    private static void InvertAfterTrust()
    {
        var match = NewMatch(ModuleId.VectorInverter,
            ModuleId.ProtectionAutomaton);

        match.Declare(match.Player, ImpulseType.Critical, match.Player);
        Require(match.AdvanceOpponent().Resolution == null
            && match.Phase == MatchPhase.TrustReaction
            && match.DecisionParticipant == match.Player,
            "The inverter must become available only after trust.");
        Require(match.TryUseModule(match.Player, 0)?.ModuleUsed == true,
            "The available inverter must be used.");
        TurnResolution result = match.PassReaction(match.Opponent).Resolution;
        Require(result.Target == match.Opponent
            && result.DamagedParticipant == match.Opponent
            && match.Player.Segments == 4
            && match.Opponent.Segments == 3,
            "The accepted inverter must swap the critical target.");
    }

    private static void StableBlocksOrdinary()
    {
        var match = NewMatch(ModuleId.Oscilloscope,
            ModuleId.Oscilloscope, stableFirst: true);

        match.Declare(match.Player, ImpulseType.Stable, match.Opponent);
        TurnResolution result = match.AdvanceOpponent().Resolution;
        Require(result.Actual == ImpulseType.Stable
            && result.BlockedOtherModule
            && match.CurrentParticipant == match.Opponent
            && match.ModuleUnavailableReason(match.Opponent, 0).Length > 0,
            "A stable cell must block the opponent's ordinary module.");
    }

    private static void InverterThenShieldKeepsFeedback()
    {
        var match = NewMatch(ModuleId.VectorInverter, ModuleId.FaradayCage);
        match.Declare(match.Player, ImpulseType.Critical, match.Player);
        match.AdvanceOpponent();
        StepFeedback inverter = match.TryUseModule(match.Player, 0);
        Require(inverter?.ModuleUsed == true && inverter.Resolution == null
            && match.Phase == MatchPhase.DamageReaction
            && match.DecisionParticipant == match.Opponent,
            "The new target must be offered a cage before damage.");
        Require(inverter.ModuleEventMessage.Contains(
                ModuleCatalog.Get(ModuleId.VectorInverter).Name)
            && match.PendingModule == null && match.PendingDamage == 1,
            "An inverter event must survive the transition to the cage.");
        StepFeedback reaction = match.PassReaction(match.Opponent);
        Require(reaction.Resolution.DamagedParticipant == match.Opponent
            && match.Phase == MatchPhase.Declaration
            && match.PendingModule == null && match.PendingDamage == 0,
            "A resolved reaction must clear the pending module and damage.");
    }

    private static void OpponentReadsOnlyItsOwnProbe()
    {
        var volt = new RecordingOpponent();
        var match = new MatchEngine(4, 2, 6, 2, volt,
            new FixedSetup(false), new[] { ModuleId.Oscilloscope });
        Require(match.TryUseModule(match.Player, 0)?.ModuleUsed == true,
            "The available oscilloscope must be used.");
        match.Declare(match.Player, ImpulseType.Critical, match.Opponent);
        match.AdvanceOpponent();
        Require(!volt.ResponseContext.OwnKnownCell.HasValue,
            "The opponent must never receive the player's oscilloscope data.");

        match.AdvanceOpponent();
        match.AdvanceOpponent();
        Require(volt.ReadBeforePlaying == null
            && volt.ClaimContext.OwnKnownCell == ImpulseType.Critical
            && volt.ClaimContext.AvailableModules.Count == 0,
            "The opponent's reading must be applied before planning.");

        match.Respond(match.Player, ResponseChoice.Trust);
        match.Declare(match.Player, ImpulseType.Stable, match.Player);
        match.AdvanceOpponent();
        Require(!volt.ResponseContext.OwnKnownCell.HasValue,
            "An oscilloscope reading must expire after a cell is consumed.");
    }

    private static void ArmedCoilIsPublicBeforeReveal()
    {
        var volt = new RecordingOpponent();
        var match = new MatchEngine(4, 2, 6, 2, volt,
            new FixedSetup(false), new[] { ModuleId.ResonanceCoil });
        Require(match.TryUseModule(match.Player, 0)?.ModuleUsed == true,
            "The available coil must be used.");
        match.Declare(match.Player, ImpulseType.Stable, match.Opponent);
        var turn = match.AdvanceOpponent().Resolution;
        Require(volt.ResponseContext.PotentialDamage == 2
            && !volt.ResponseContext.OwnKnownCell.HasValue
            && volt.ResponseContext.CriticalRemaining == 2
            && turn.DamageAmount == 2,
            "The public coil must expose possible damage before reveal.");
    }

    private static void CriticalSelfAwardsModule()
    {
        var match = NewMatch(ModuleId.SpareSensor, ModuleId.SpareSensor);
        match.Declare(match.Player, ImpulseType.Critical, match.Player);
        TurnResolution result = match.AdvanceOpponent().Resolution;
        Require(result.DamageAmount == 1
            && result.AwardedModule == ModuleId.SpareSensor
            && match.Player.Inventory.Count == 3,
            "Self-inflicted critical damage should award one module.");
    }

    private static MatchEngine NewMatch(ModuleId player, ModuleId volt,
        bool stableFirst = false) => new MatchEngine(4, 2, 6, 2,
            new DistractedVolt(new Random(5), 0),
            new FixedSetup(stableFirst), new[] { player, volt });

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

}
