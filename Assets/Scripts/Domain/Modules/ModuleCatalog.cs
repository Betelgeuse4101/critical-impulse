using System;
using System.Collections.Generic;
using System.Linq;

namespace CriticalImpulse.Domain
{
    public static class ModuleCatalog
    {
        private const double CalculatingResonanceThreshold = 2.0 / 3;
        private const double ObsessedResonanceThreshold = 0.7;
        private const double FinishingResonanceThreshold = 0.55;
        private const double LowClaimRisk = 0.4;
        private const double HighClaimRisk = 0.65;

        private static readonly LaboratoryModule[] Modules =
        {
            new LaboratoryModule(ModuleId.Oscilloscope, "Осциллограф",
                "Показывает тип текущей ячейки только владельцу.",
                MatchPhase.Declaration, use => use.ReadCell(),
                tactics: new[]
                {
                    new ModuleTactics(typeof(CalculatingVolt), 2,
                        IsUncertain, counter: _ => true),
                    new ModuleTactics(typeof(ObsessedVolt), 4,
                        IsUncertain,
                        counter: reaction => IsUncertain(reaction.Opponent))
                }),
            new LaboratoryModule(ModuleId.Spectrometer, "Спектрометр",
                "Показывает число критических среди трёх ближайших ячеек.",
                MatchPhase.Declaration, use => use.ReadSpectrum(),
                tactics: new[]
                {
                    new ModuleTactics(typeof(CalculatingVolt), 1,
                        SpectrumAddsInformation),
                    new ModuleTactics(typeof(ObsessedVolt), 3,
                        SpectrumAddsInformation,
                        counter: reaction => reaction.Opponent.CellsRemaining > 3
                            && IsUncertain(reaction.Opponent)
                            && reaction.Opponent.SelfSegments <= 2)
                }),
            new LaboratoryModule(ModuleId.Grounder, "Заземлитель",
                "Расходует ячейку без последствий и завершает ход.",
                MatchPhase.Declaration, use => use.Ground(),
                tactics: new[] { new ModuleTactics(typeof(ObsessedVolt), 1,
                    ShouldGround) }),
            new LaboratoryModule(ModuleId.PhaseKey, "Фазовый ключ",
                "Переносит текущую ячейку в конец очереди.",
                MatchPhase.Declaration, use => use.Rotate()),
            new LaboratoryModule(ModuleId.FieldExciter, "Возбудитель поля",
                "Перемешивает оставшиеся ячейки генератора.",
                MatchPhase.Declaration, use => use.Shuffle()),
            new LaboratoryModule(ModuleId.FaradayCage, "Клетка Фарадея",
                "Поглощает один сегмент урона от критической ячейки.",
                MatchPhase.DamageReaction, use => use.Shield(),
                react: reaction => reaction.PendingDamage > 0,
                tactics: new[]
                {
                    new ModuleTactics(typeof(ObsessedVolt), counter: reaction =>
                        reaction.Opponent.OtherSegments == reaction.PendingDamage)
                }),
            new LaboratoryModule(ModuleId.VectorInverter,
                "Векторный инвертор",
                "Меняет цель на противоположную после доверия соперника.",
                MatchPhase.TrustReaction, use => use.Invert(),
                react: reaction => reaction.WouldChangeTarget(),
                tactics: new[] { new ModuleTactics(typeof(ObsessedVolt),
                    counter: ShouldCounterInverter) }),
            new LaboratoryModule(ModuleId.ProtectionAutomaton,
                "Автомат защиты",
                "Отменяет чужой модуль. Другой автомат ответить не может.",
                MatchPhase.ModuleReaction, use => use.Cancel(),
                react: reaction => reaction.ShouldCounterIncoming()),
            new LaboratoryModule(ModuleId.SpareSensor, "Запасной датчик",
                "Возвращает один потраченный жетон измерения.",
                MatchPhase.Declaration, use => use.RestoreToken(),
                owner => owner.Measurements == owner.MeasurementCapacity
                    ? "Запас жетонов полон." : string.Empty,
                tactics: new[]
                {
                    new ModuleTactics(typeof(CalculatingVolt), 4,
                        HasSpentMeasurement),
                    new ModuleTactics(typeof(ObsessedVolt), 2,
                        HasSpentMeasurement,
                        counter: reaction => reaction.Opponent.OtherMeasurements == 0
                            && reaction.Opponent.OtherSegments <= 2)
                }),
            new LaboratoryModule(ModuleId.ResonanceCoil, "Резонансная катушка",
                "Удваивает ближайший урон в этом ходу, включая штраф.",
                MatchPhase.Declaration, use => use.Amplify(),
                tactics: new[]
                {
                    new ModuleTactics(typeof(CalculatingVolt), 3,
                        context => context.CriticalChance >= CalculatingResonanceThreshold,
                        counter: _ => true),
                    new ModuleTactics(typeof(ObsessedVolt), 5, ShouldAmplify,
                        counter: reaction => reaction.Opponent.CriticalChance > 0
                            && reaction.Opponent.SelfSegments <= 2)
                })
        };

        private static readonly Dictionary<ModuleId, LaboratoryModule> ById =
            Modules.ToDictionary(module => module.Id);

        public static IReadOnlyList<ModuleId> All { get; } =
            Array.AsReadOnly(Array.ConvertAll(Modules, module => module.Id));

        public static IModule Get(ModuleId id) => Find(id);

        internal static bool TryFind(ModuleId id, out LaboratoryModule module) =>
            ById.TryGetValue(id, out module);

        internal static LaboratoryModule Find(ModuleId id)
        {
            if (!TryFind(id, out var module))
                throw new ArgumentOutOfRangeException(nameof(id));
            return module;
        }

        private static bool SpectrumAddsInformation(OpponentContext context) =>
            IsUncertain(context) && context.CellsRemaining > 3;

        private static bool IsUncertain(OpponentContext context)
        {
            double critical = context.CriticalChance;
            return critical > 0 && critical < 1;
        }

        private static bool HasSpentMeasurement(OpponentContext context) =>
            context.SelfMeasurements < context.MeasurementCapacity;

        private static bool ShouldGround(OpponentContext context)
        {
            double critical = context.CriticalChance;
            return critical >= LowClaimRisk && critical <= HighClaimRisk
                && context.SelfSegments == 1 && context.OtherSegments > 2
                && context.OtherMeasurements > 0;
        }

        private static bool ShouldAmplify(OpponentContext context)
        {
            double critical = context.CriticalChance;
            return context.OtherMeasurements == 0
                && (critical >= ObsessedResonanceThreshold
                    || (context.OtherSegments == 2
                        && critical >= FinishingResonanceThreshold));
        }

        private static bool ShouldCounterInverter(ModuleReaction reaction)
        {
            OpponentContext context = reaction.Opponent;
            double critical = context.CriticalChance;
            return reaction.PendingTarget == context.Other
                ? critical >= LowClaimRisk
                : reaction.PendingTarget == context.Self
                    && critical < LowClaimRisk
                    && context.OtherMeasurements < context.MeasurementCapacity;
        }
    }
}
