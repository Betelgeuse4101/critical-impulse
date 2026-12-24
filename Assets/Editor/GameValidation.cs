using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using CriticalImpulse.Domain;
using UnityEngine;
using Random = System.Random;

public static class GameValidation
{
    private const int MatchesPerLevel = 300;
    private const int MaxDecisions = 2000;

    public static void Run()
    {
        CheckContracts();
        CheckDamageRecipients();
        CheckModuleRules();
        ModuleInteractionChecks.Run();
        CheckOpponentPolicies();
        CheckMatches();
        CheckUnchangedTraces();
#if UNITY_EDITOR
        CheckImportedAssets();
#endif
        Debug.Log("GAME_VALIDATION_PASS");
    }

#if UNITY_EDITOR
    private static void CheckImportedAssets()
    {
        string[] sprites = { "generator", "stabilizer", "cell", "token",
            "module" };
        foreach (string sprite in sprites)
        {
            var texture = Resources.Load<Texture2D>("GameArt/" + sprite);
            Require(texture != null && texture.width >= 64 &&
                texture.height >= 64, "Missing texture: " + sprite);
        }

        string[] effects = { "ambience", "charge", "arc", "measure",
            "damage", "victory", "defeat", "module" };
        foreach (string effect in effects)
        {
            var audio = Resources.Load<AudioClip>("GameSounds/" + effect);
            Require(audio != null && audio.samples > 0,
                "Missing audio: " + effect);
        }
    }
#endif

    private static void CheckContracts()
    {
        Require(ModuleCatalog.All.Distinct().Count() == 10,
            "The catalog must list ten different modules.");
        foreach (ModuleId id in ModuleCatalog.All)
        {
            IModule module = ModuleCatalog.Get(id);
            Require(module.Id == id && module.Name.Length > 0
                && module.Description.Length > 0, "Incomplete module.");
        }

        Require(VoltForLevel(0, new Random(0)) is DistractedVolt
            && VoltForLevel(1, new Random(0)) is CalculatingVolt
            && VoltForLevel(2, new Random(0)) is ObsessedVolt,
            "The three configured difficulties must be available.");
    }

    private static void CheckModuleRules()
    {
        var idle = new DistractedVolt(new Random(5), 0);
        MatchEngine reader = NewMatch(idle, ModuleId.Oscilloscope);
        StepFeedback reading = reader.TryUseModule(reader.Player, 0);
        Require(reading?.ModuleUsed == true &&
            reader.ModuleReading(reader.Player).StartsWith(
            ModuleCatalog.Get(ModuleId.Oscilloscope).Name + ":"),
            "The reading must identify the module that disclosed the cell.");
        Require(reader.CellsRemaining == 6 &&
            reader.Player.Inventory.Count == 1,
            "A reading consumes one module and preserves the queue.");
        Require(!string.IsNullOrEmpty(
            reader.ModuleUnavailableReason(reader.Player, 0)),
            "An ordinary module cannot be used twice in one turn.");

        MatchEngine ground = NewMatch(idle, ModuleId.Grounder);
        TurnResolution drained = ground.TryUseModule(ground.Player, 0)
            ?.Resolution;
        Require(drained != null && drained.Grounded &&
            ground.CellsRemaining == 5 && ground.Player.Segments == 4 &&
            ground.Opponent.Segments == 4 &&
            ground.CurrentParticipant == ground.Opponent,
            "The grounder must discard one cell and pass the turn.");

        MatchEngine coil = NewMatch(idle, ModuleId.ResonanceCoil);
        Require(coil.TryUseModule(coil.Player, 0)?.ModuleUsed == true,
            "The available coil must be used.");
        TurnResolution doubled = FinishPlayerDeclaration(coil,
            ImpulseType.Critical, coil.Opponent);
        Require(doubled.DamageAmount == 2 && coil.Opponent.Segments == 2,
            "The coil must double critical damage.");

        MatchEngine key = NewMatch(idle, ModuleId.PhaseKey);
        Require(key.TryUseModule(key.Player, 0)?.ModuleUsed == true,
            "The available phase key must be used.");
        Require(key.TryUseModule(key.Player, 0) == null &&
            key.Player.Inventory.Count == 1 &&
            key.Player.Statistics.ModulesUsed == 1,
            "A second ordinary module must be rejected without being consumed.");
        TurnResolution rotated = FinishPlayerDeclaration(key,
            ImpulseType.Critical, key.Opponent);
        Require(rotated.Actual == ImpulseType.Critical &&
            key.CellsRemaining == 5 && key.CriticalRemaining == 1,
            "One rotation must preserve the initial pair of critical cells.");

        MatchEngine shield = NewMatch(new ObsessedVolt(), ModuleId.FaradayCage);
        TurnResolution protectedHit = FinishPlayerDeclaration(shield,
            ImpulseType.Critical, shield.Opponent);
        Require(protectedHit.Shielded && protectedHit.DamageAmount == 0 &&
            protectedHit.DamagedParticipant == null &&
            shield.Opponent.Segments == 4 &&
            shield.Opponent.Inventory.Count == 1,
            "Volt must use its cage to stop a critical hit.");

        MatchEngine noModules = NewMatch(idle);
        Require(noModules.Player.Inventory.Count == 0 &&
            noModules.Opponent.Inventory.Count == 0,
            "An empty protocol must deal no modules.");
        Require(noModules.TryUseModule(noModules.Player, 0) == null &&
            noModules.CellsRemaining == 6 &&
            noModules.Phase == MatchPhase.Declaration &&
            noModules.Player.Statistics.ModulesUsed == 0,
            "An empty slot must be rejected without changing the match.");
    }

    private static void CheckDamageRecipients()
    {
        MatchEngine match = NewMatch(new RecordingOpponent());
        Participant player = match.Player;
        Participant opponent = match.Opponent;
        Require(!ReferenceEquals(player, opponent),
            "Each side must have its own participant object.");

        Participant unknownTarget = NewMatch(new RecordingOpponent()).Opponent;
        Require(unknownTarget.Name == opponent.Name
            && !ReferenceEquals(unknownTarget, opponent),
            "Two matches may have different participants with the same name.");
        Reject<ArgumentOutOfRangeException>(() =>
            match.Declare(player, ImpulseType.Critical, unknownTarget));
        Require(match.Phase == MatchPhase.Declaration
            && match.DecisionParticipant == player && match.CellsRemaining == 6
            && player.Segments == 4 && opponent.Segments == 4,
            "An unregistered target must be rejected before the match changes.");

        match.Declare(player, ImpulseType.Critical, opponent);
        TurnResolution playerHit = match.AdvanceOpponent().Resolution;
        Require(playerHit != null && playerHit.Author == player
            && playerHit.Target == opponent
            && playerHit.DamagedParticipant == opponent
            && opponent.Segments == 3 && player.Segments == 4,
            "The player's critical hit must damage only its selected target.");

        match.AdvanceOpponent();
        TurnResolution opponentHit =
            match.Respond(player, ResponseChoice.Trust).Resolution;
        Require(opponentHit != null && opponentHit.Author == opponent
            && opponentHit.Target == player
            && opponentHit.DamagedParticipant == player
            && player.Segments == 3 && opponent.Segments == 3
            && player.Statistics.CriticalHitsTaken == 1
            && opponent.Statistics.CriticalHitsTaken == 1,
            "Either participant must take and record a hit when selected.");

        MatchEngine bluff = NewMatch(new DistractedVolt(new Random(5), 100));
        bluff.Declare(bluff.Player, ImpulseType.Stable, bluff.Opponent);
        TurnResolution exposed = bluff.AdvanceOpponent().Resolution;
        Require(exposed != null && exposed.Exposed
            && exposed.Author == bluff.Player
            && exposed.Target == bluff.Opponent
            && exposed.DamagedParticipant == bluff.Player
            && bluff.Player.Segments == 3
            && bluff.Opponent.Segments == 4
            && bluff.Opponent.Statistics.CorrectMeasurements == 1,
            "A measured bluff must penalize its author and credit the verifier.");
    }

    private static void CheckOpponentPolicies()
    {
        var medium = new CalculatingVolt();
        var hard = new ObsessedVolt();
        MatchEngine match = NewMatch(new RecordingOpponent());
        Participant self = match.Opponent;
        Participant other = match.Player;
        var lethal = new OpponentContext(self, other, 4, 2, 1, 4, 1, 2, 2,
            null, null, 0, Array.Empty<ModuleId>());
        Require(hard.ChooseResponse(lethal, ImpulseType.Stable,
            lethal.Self) == ResponseChoice.Measure,
            "Obsessed Volt should try to prevent a likely lethal bluff.");

        var certain = new OpponentContext(self, other, 2, 0, 3, 3, 1, 2, 2,
            null, null, 0,
            new[] { ModuleId.Oscilloscope, ModuleId.SpareSensor });
        Require(medium.ChooseModule(certain) == ModuleId.SpareSensor &&
            hard.ChooseModule(certain) == ModuleId.SpareSensor,
            "Both stronger levels should restore a spent token here.");
        Require(medium.ChooseTarget(certain) == certain.Self &&
            hard.ChooseTarget(certain) == certain.Self,
            "A guaranteed stable cell should preserve the turn.");

        CheckObsessedVoltDefence(hard);
        CheckModuleReactionPolicies(medium, hard);
    }

    private static void CheckObsessedVoltDefence(IOpponent hard)
    {
        MatchEngine match = NewMatch(new RecordingOpponent());
        Participant self = match.Opponent;
        Participant other = match.Player;
        var danger = new OpponentContext(self, other, 4, 2, 2, 4, 1, 2, 2,
            null, null, 0, Array.Empty<ModuleId>(), potentialDamage: 2);
        Require(hard.ChooseResponse(danger, ImpulseType.Stable,
            danger.Self) == ResponseChoice.Measure,
            "The threatened Volt must account for the armed coil.");

        for (int segments = 1; segments <= 2; segments++)
        {
            var attacker = new OpponentContext(self, other, 4, 2, 4, segments,
                1, 2, 2, null, null, 0, Array.Empty<ModuleId>());
            bool counter = hard.ShouldReact(attacker,
                ModuleId.ProtectionAutomaton, ModuleId.FaradayCage,
                attacker.Other, pendingDamage: 2);
            Require(counter == (segments == 2),
                "Counter the cage only if it changes the lethal outcome.");
        }
    }

    private static void CheckModuleReactionPolicies(IOpponent medium, IOpponent hard)
    {
        MatchEngine match = NewMatch(new RecordingOpponent());
        Participant self = match.Opponent;
        Participant other = match.Player;
        var uncertain = new OpponentContext(self, other, 6, 3, 2, 2, 1, 0, 2,
            null, null, 0, Array.Empty<ModuleId>());
        var stable = new OpponentContext(self, other, 6, 0, 2, 2, 1, 2, 2,
            null, null, 0, Array.Empty<ModuleId>());
        var threshold = new OpponentContext(self, other, 5, 2, 2, 2, 1, 0, 2,
            null, null, 0, Array.Empty<ModuleId>());
        var lowRisk = new OpponentContext(self, other, 4, 1, 2, 2, 1, 0, 2,
            null, null, 0, Array.Empty<ModuleId>());
        var noRecovery = new OpponentContext(self, other, 4, 1, 2, 2, 1, 2, 2,
            null, null, 0, Array.Empty<ModuleId>());
        var highRisk = new OpponentContext(self, other, 4, 3, 2, 2, 1, 2, 2,
            null, null, 0, Array.Empty<ModuleId>());
        var unregistered = (ModuleId)(-1);

        (OpponentContext Context, ModuleId? Incoming, Participant Target,
            int Damage, bool Expected)[] counters =
        {
            (uncertain, ModuleId.Oscilloscope, null, 0, true),
            (stable, ModuleId.Oscilloscope, null, 0, false),
            (uncertain, ModuleId.Spectrometer, null, 0, true),
            (stable, ModuleId.Spectrometer, null, 0, false),
            (uncertain, ModuleId.ResonanceCoil, null, 0, true),
            (stable, ModuleId.ResonanceCoil, null, 0, false),
            (uncertain, ModuleId.SpareSensor, null, 0, true),
            (noRecovery, ModuleId.SpareSensor, null, 0, false),
            (uncertain, ModuleId.FaradayCage, other, 2, true),
            (uncertain, ModuleId.FaradayCage, other, 1, false),
            (threshold, ModuleId.VectorInverter, other, 1, true),
            (lowRisk, ModuleId.VectorInverter, other, 1, false),
            (lowRisk, ModuleId.VectorInverter, self, 1, true),
            (noRecovery, ModuleId.VectorInverter, self, 1, false),
            (threshold, ModuleId.VectorInverter, self, 1, false),
            (lowRisk, ModuleId.VectorInverter, null, 1, false),
            (uncertain, ModuleId.Grounder, null, 0, false),
            (uncertain, unregistered, null, 0, false),
            (uncertain, null, null, 0, false)
        };
        foreach (var counter in counters)
        {
            bool actual = hard.ShouldReact(counter.Context,
                ModuleId.ProtectionAutomaton, counter.Incoming, counter.Target,
                counter.Damage);
            Require(actual == counter.Expected,
                $"Unexpected Obsessed Volt counter for {counter.Incoming}.");
        }

        foreach (ModuleId module in ModuleCatalog.All)
        {
            bool expected = module == ModuleId.Oscilloscope
                || module == ModuleId.ResonanceCoil;
            Require(medium.ShouldReact(uncertain, ModuleId.ProtectionAutomaton,
                module, null, 0) == expected,
                $"Unexpected Calculating Volt counter for {module}.");
        }

        foreach (IOpponent volt in new[] { medium, hard })
        {
            Require(volt.ShouldReact(highRisk, ModuleId.FaradayCage, null, self, 1)
                && !volt.ShouldReact(highRisk, ModuleId.FaradayCage, null, self, 0),
                "The cage should be used only when there is pending damage.");
            Require(volt.ShouldReact(highRisk, ModuleId.VectorInverter, null, self, 1)
                && !volt.ShouldReact(highRisk, ModuleId.VectorInverter, null, other, 1)
                && !volt.ShouldReact(highRisk, ModuleId.VectorInverter, null, null, 1),
                "The inverter should be used only to change to a preferred target.");
            Require(!volt.ShouldReact(highRisk, unregistered, null, null, 0),
                "An unregistered reaction must not be used.");
        }
    }

    private static void CheckMatches()
    {
        for (int level = 0; level < 3; level++)
        {
            int modules = 0;
            int voltWins = 0;
            for (int seed = 0; seed < MatchesPerLevel; seed++)
            {
                var input = new Random(seed + 1000);
                IOpponent volt = VoltForLevel(level, new Random(seed + 500));
                var match = new MatchEngine(4, 2, 6, 2,
                    volt, new Random(seed));
                PlayMatch(match, input);
                modules += match.Opponent.Statistics.ModulesUsed;
                if (match.Player.Segments == 0) voltWins++;
            }

            Require(modules > 0, "Volt did not use any laboratory modules.");
            Debug.Log($"OPPONENT_LEVEL {level} matches={MatchesPerLevel} " +
                $"voltWins={voltWins} voltModules={modules}");
        }
    }

    private static IOpponent VoltForLevel(int level, Random random)
    {
        if (level == 0) return new DistractedVolt(random, 20);
        if (level == 1) return new CalculatingVolt(random);
        return new ObsessedVolt(random);
    }

    internal static string TraceWithSharedRandom(int level)
    {
        var trace = new StringBuilder();
        for (int seed = 0; seed < 16; seed++)
        {
            var random = new Random(seed);
            var match = new MatchEngine(4, 2, 6, 2,
                VoltForLevel(level, random), random);
            RecordStep(trace, match, null);
            PlayMatch(match, new Random(seed + 1000),
                turn => RecordStep(trace, match, turn));
        }

        using var sha = SHA256.Create();
        byte[] digest = sha.ComputeHash(Encoding.UTF8.GetBytes(
            trace.ToString()));
        return BitConverter.ToString(digest).Replace("-", string.Empty);
    }

    private static void CheckUnchangedTraces()
    {
        string[] baseline =
        {
            "EFA3C531107D66ED70B26A460F555AF779C2294CB11FE0B3450B5CBA20E45BD3",
            "035FDEDCAC1A785266AEC8CFA52037F7BCD21F3313283FA66F1C4291AA2F5654",
            "17E0F1869305C5D3C68BD21D8734C7B45F08115FC50EA807DC06476735D4D9C7"
        };
        for (int level = 0; level < baseline.Length; level++)
            Require(TraceWithSharedRandom(level) == baseline[level],
                $"The gameplay trace changed on level {level}.");
        Debug.Log("GAMEPLAY_TRACE_PASS");
    }

    private static void RecordStep(StringBuilder trace, MatchEngine match,
        TurnResolution turn)
    {
        trace.Append($"{match.CycleNumber}/{match.CellsRemaining}/");
        trace.Append($"{match.CriticalRemaining}/{match.Phase}/");
        trace.Append(TraceParticipant(match, match.CurrentParticipant));
        trace.Append('/');
        trace.Append(TraceParticipant(match, match.DecisionParticipant));
        trace.Append('/');
        trace.Append($"{match.Player.Segments}/");
        trace.Append($"{match.Opponent.Segments}/");
        trace.Append($"{match.Player.Measurements}/");
        trace.Append($"{match.Opponent.Measurements}/");
        trace.Append($"{match.PendingModule}/{match.PendingDamage}/");
        if (match.Phase == MatchPhase.Response)
        {
            string target = match.CurrentTarget == match.CurrentParticipant
                ? "Self" : "Opponent";
            trace.Append($"{match.CurrentClaim}/{target}/");
        }
        trace.Append(string.Join(",", match.Player.Inventory));
        trace.Append('/');
        trace.Append(string.Join(",", match.Opponent.Inventory));
        if (turn != null)
        {
            string target = TraceParticipant(match, turn.Target);
            trace.Append($"/{turn.Actual}/{target}/{turn.Response}/");
            trace.Append($"{turn.DamageAmount}/{turn.Exposed}/");
            trace.Append($"{turn.Grounded}/{turn.Shielded}/{turn.RepeatTurn}/");
            trace.Append($"{turn.AwardedModule}/{turn.RestoredMeasurement}");
        }

        trace.Append('\n');
    }

    private static string TraceParticipant(MatchEngine match,
        Participant participant)
    {
        if (participant == match.Player) return "Player";
        Require(participant == match.Opponent,
            "The trace encountered an unregistered participant.");
        return "Opponent";
    }

    private static void PlayMatch(MatchEngine match, Random input,
        Action<TurnResolution> observe = null)
    {
        int decisions = 0;
        int resolutions = 0;
        while (!match.IsOver && decisions < MaxDecisions)
        {
            StepFeedback feedback = match.DecisionParticipant == match.Opponent
                ? match.AdvanceOpponent()
                : ChoosePlayerAction(match, input);
            TurnResolution turn = feedback.Resolution;
            decisions++;
            if (turn != null) resolutions++;
            observe?.Invoke(turn);
            Require(match.CriticalRemaining >= 0 &&
                match.StableRemaining >= 0 && match.CellsRemaining <= 6,
                "The remaining queue composition is invalid.");
            int playerMeasurements = match.Player.Measurements;
            int opponentMeasurements = match.Opponent.Measurements;
            Require(playerMeasurements >= 0 && playerMeasurements <= 2 &&
                opponentMeasurements >= 0 && opponentMeasurements <= 2,
                "The measurement count is invalid.");
            Require(match.Player.Inventory.Count <= 3 &&
                match.Opponent.Inventory.Count <= 3,
                "An inventory exceeded its capacity.");
        }

        Require(match.IsOver && match.Phase == MatchPhase.Finished,
            "The match never reached its result.");
        int playerSegments = match.Player.Segments;
        int opponentSegments = match.Opponent.Segments;
        Require(match.CellsPlayed == resolutions &&
            playerSegments >= 0 && opponentSegments >= 0 &&
            (playerSegments == 0) != (opponentSegments == 0),
            "The result, damage and played-cell count are inconsistent.");
        int played = match.CellsPlayed;
        Reject<InvalidOperationException>(() => match.AdvanceOpponent());
        Require(match.CellsPlayed == played,
            "A finished match accepted another move.");
    }

    private static StepFeedback ChoosePlayerAction(
        MatchEngine match, Random random)
    {
        Participant player = match.Player;
        int inventoryCount = player.Inventory.Count;
        for (int i = 0; i < inventoryCount; i++)
        {
            if (string.IsNullOrEmpty(
                match.ModuleUnavailableReason(player, i)) &&
                random.Next(3) != 0)
                return match.TryUseModule(player, i)
                    ?? throw new InvalidOperationException(
                        "A module marked available was rejected.");
        }

        if (match.Phase == MatchPhase.Declaration)
            return match.Declare(player, (ImpulseType)random.Next(2),
                random.Next(2) == 0 ? player : match.Opponent);
        if (match.Phase == MatchPhase.Response)
            return match.Respond(player, player.Measurements > 0 &&
                random.Next(2) == 0 ? ResponseChoice.Measure :
                ResponseChoice.Trust);
        return match.PassReaction(player);
    }

    private static MatchEngine NewMatch(IOpponent volt, params ModuleId[] ids)
        => new MatchEngine(4, 2, 6, 2, volt, new KeepOrderRandom(), ids);

    private static TurnResolution FinishPlayerDeclaration(
        MatchEngine match, ImpulseType claim, Participant target)
    {
        TurnResolution turn = match.Declare(match.Player, claim, target)
            .Resolution;
        for (int i = 0; turn == null && i < 5; i++)
        {
            StepFeedback feedback = match.DecisionParticipant == match.Opponent
                ? match.AdvanceOpponent()
                : match.PassReaction(match.Player);
            turn = feedback.Resolution;
        }

        Require(turn != null, "The declaration did not resolve.");
        return turn;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Reject<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }

        throw new InvalidOperationException("An invalid action was accepted.");
    }
}
