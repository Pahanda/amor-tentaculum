using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace AmorTentaculum
{
    public class CompProperties_AbilityValkyriePsychicStorm : CompProperties_AbilityEffect
    {
        public float noEffectWeight = 20f;
        public float stunWeight = 25f;
        public float berserkWeight = 15f;
        public float downedWeight = 20f;
        public float brainDamageWeight = 15f;
        public float masochistWeight = 10f;
        public float tentacleLoverWeight = 10f;
        public int stunDurationTicks = 180;
        public int maxBrainDamage = 3;

        public CompProperties_AbilityValkyriePsychicStorm()
        {
            compClass = typeof(CompAbilityEffect_ValkyriePsychicStorm);
        }

        public override IEnumerable<string> ConfigErrors(AbilityDef parentDef)
        {
            foreach (string error in base.ConfigErrors(parentDef))
                yield return error;

            if (parentDef.EffectRadius <= 0f ||
                float.IsNaN(parentDef.EffectRadius) ||
                float.IsInfinity(parentDef.EffectRadius))
            {
                yield return "Ability_EffectRadius must be a positive, finite value.";
            }
            if (noEffectWeight < 0f || float.IsNaN(noEffectWeight) || float.IsInfinity(noEffectWeight))
                yield return $"{nameof(noEffectWeight)} must be a non-negative, finite value.";
            if (stunWeight < 0f || float.IsNaN(stunWeight) || float.IsInfinity(stunWeight))
                yield return $"{nameof(stunWeight)} must be a non-negative, finite value.";
            if (berserkWeight < 0f || float.IsNaN(berserkWeight) || float.IsInfinity(berserkWeight))
                yield return $"{nameof(berserkWeight)} must be a non-negative, finite value.";
            if (downedWeight < 0f || float.IsNaN(downedWeight) || float.IsInfinity(downedWeight))
                yield return $"{nameof(downedWeight)} must be a non-negative, finite value.";
            if (brainDamageWeight < 0f || float.IsNaN(brainDamageWeight) || float.IsInfinity(brainDamageWeight))
                yield return $"{nameof(brainDamageWeight)} must be a non-negative, finite value.";
            if (masochistWeight < 0f || float.IsNaN(masochistWeight) || float.IsInfinity(masochistWeight))
                yield return $"{nameof(masochistWeight)} must be a non-negative, finite value.";
            if (tentacleLoverWeight < 0f || float.IsNaN(tentacleLoverWeight) || float.IsInfinity(tentacleLoverWeight))
                yield return $"{nameof(tentacleLoverWeight)} must be a non-negative, finite value.";
            if (stunDurationTicks <= 0)
                yield return $"{nameof(stunDurationTicks)} must be positive.";
            if (maxBrainDamage <= 0)
                yield return $"{nameof(maxBrainDamage)} must be positive.";
            double totalWeight = (double)noEffectWeight +
                stunWeight +
                berserkWeight +
                downedWeight +
                brainDamageWeight +
                masochistWeight +
                tentacleLoverWeight;
            if (totalWeight <= 0d)
                yield return "At least one outcome weight must be greater than zero.";
        }
    }

    public class CompAbilityEffect_ValkyriePsychicStorm : CompAbilityEffect
    {
        private const float MaximumSensitivityFactor = 3f;
        private const double NonHumanlikeEffectivenessMultiplier = 0.5d;
        private const float BrainDamageArmorPenetration = 100f;

        public new CompProperties_AbilityValkyriePsychicStorm Props =>
            (CompProperties_AbilityValkyriePsychicStorm)props;

        public override void DrawEffectPreview(LocalTargetInfo target)
        {
            Pawn caster = parent.pawn;
            if (!target.IsValid || !caster.Spawned)
                return;

            List<IntVec3> affectedCells = GenRadial.RadialCellsAround(
                    target.Cell,
                    parent.def.EffectRadius,
                    useCenter: true)
                .Where(cell => cell.InBounds(caster.Map))
                .ToList();
            GenDraw.DrawFieldEdges(affectedCells);
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);

            Pawn caster = parent.pawn;
            if (caster.Destroyed ||
                caster.Dead ||
                !caster.Spawned ||
                !target.Cell.IsValid)
            {
                return;
            }

            Map map = caster.Map;
            IntVec3 center = target.Cell;
            EffecterDef? activationEffecter = InternalDefOf.NearbyFactionBuffAnimalWarcallVisual;
            if (activationEffecter != null)
            {
                Effecter effecter = new Effecter(activationEffecter);
                effecter.Trigger(new TargetInfo(center, map), TargetInfo.Invalid);
                effecter.Cleanup();
            }

            HediffDef downedHediff = InternalDefOf.ValkyriePsychicStormDowned;
            HediffDef traitChangedDownedHediff = InternalDefOf.ValkyriePsychicStormTraitDowned;
            BodyPartDef brainPart = InternalDefOf.Brain;
            DamageDef brainDamageType = InternalDefOf.Blunt;
            TraitDef masochistTrait = InternalDefOf.Masochist;
            TraitDef tentacleLoverTrait = InternalDefOf.TentacleLover;

            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned.ToList())
            {
                if (pawn == caster ||
                    pawn.Dead ||
                    pawn.Destroyed ||
                    pawn.Position.DistanceTo(center) > parent.def.EffectRadius)
                {
                    continue;
                }

                ApplyOutcome(
                    caster,
                    pawn,
                    downedHediff,
                    traitChangedDownedHediff,
                    brainPart,
                    brainDamageType,
                    masochistTrait,
                    tentacleLoverTrait);
            }
        }

        private void ApplyOutcome(
            Pawn caster,
            Pawn target,
            HediffDef downedHediff,
            HediffDef traitChangedDownedHediff,
            BodyPartDef brainPart,
            DamageDef brainDamageType,
            TraitDef masochistTrait,
            TraitDef tentacleLoverTrait)
        {
            float sensitivity = target.GetStatValue(StatDefOf.PsychicSensitivity);
            if (float.IsNaN(sensitivity))
            {
                LogHelper.DebugLogMessage($"Psychic Storm could not resolve {target.LabelShort}: PsychicSensitivity was NaN.", LogHelper.LogLevel.Error);
                return;
            }
            // OUTCOME CALCULATION
            double scaledSensitivity = Math.Max(0d, Math.Min(MaximumSensitivityFactor, sensitivity)) *
                (target.RaceProps.Humanlike ? 1d : NonHumanlikeEffectivenessMultiplier);
            // higher psychic sensitivity favors more severe outcomes
            double scaledSensitivitySquared = scaledSensitivity * scaledSensitivity;
            double scaledSensitivityCubed = scaledSensitivitySquared * scaledSensitivity;
            double stunWeight = target.Downed || target.stances?.stunner == null
                ? 0d
                : Props.stunWeight * scaledSensitivity;
            double berserkWeight = target.Downed || target.mindState == null
                ? 0d
                : Props.berserkWeight * scaledSensitivitySquared;
            double downedWeight = target.Downed
                ? 0d
                : Props.downedWeight * scaledSensitivitySquared;
            BodyPartRecord? brain = target.health.hediffSet.GetNotMissingParts()
                .FirstOrDefault(part => part.def == brainPart);
            double brainDamageWeight = target.Downed || brain == null
                ? 0d
                : Props.brainDamageWeight * scaledSensitivityCubed;
            TraitSet? traits = target.story?.traits;
            double masochistWeight = !target.Downed && CanGainTrait(traits, masochistTrait)
                ? Props.masochistWeight * scaledSensitivityCubed
                : 0d;
            double tentacleLoverWeight = !target.Downed && CanGainTrait(traits, tentacleLoverTrait)
                ? Props.tentacleLoverWeight * scaledSensitivityCubed
                : 0d;

            double downOutcomeWeight = downedWeight +
                brainDamageWeight +
                masochistWeight +
                tentacleLoverWeight;
            double totalWeight = Props.noEffectWeight + stunWeight + berserkWeight + downOutcomeWeight;
            if (totalWeight <= 0d)
                return;

            double roll = Rand.Value * totalWeight;
            if (roll < Props.noEffectWeight)
                return;
            roll -= Props.noEffectWeight;

            if (roll < stunWeight)
            {
                target.stances!.stunner!.StunFor(
                    Props.stunDurationTicks,
                    caster,
                    addBattleLog: false,
                    showMote: true);
                return;
            }
            roll -= stunWeight;

            if (roll < berserkWeight)
            {
                MentalStateDef berserkState = target.RaceProps.IsMechanoid
                    ? MentalStateDefOf.BerserkMechanoid
                    : MentalStateDefOf.Berserk;
                CompAbilityEffect_GiveMentalState.TryGiveMentalState(
                    berserkState,
                    target,
                    parent.def,
                    StatDefOf.PsychicSensitivity,
                    caster,
                    forced: true);
                return;
            }
            roll -= berserkWeight;

            if (roll >= downOutcomeWeight)
                return;

            double downRoll = Rand.Value * downOutcomeWeight;
            if (downRoll < downedWeight)
            {
                AddDownedHediff(target, downedHediff, traitChangedDownedHediff);
                return;
            }
            downRoll -= downedWeight;

            if (downRoll < brainDamageWeight)
            {
                AddDownedHediff(target, downedHediff, traitChangedDownedHediff);
                int damage = Rand.Range(1, Props.maxBrainDamage + 1);
                target.TakeDamage(new DamageInfo(
                    brainDamageType,
                    damage,
                    BrainDamageArmorPenetration,
                    -1f,
                    caster,
                    brain,
                    null,
                    DamageInfo.SourceCategory.ThingOrUnknown,
                    null));
                return;
            }
            downRoll -= brainDamageWeight;

            if (downRoll < masochistWeight)
            {
                AddDownedHediff(target, traitChangedDownedHediff, downedHediff);
                traits!.GainTrait(new Trait(masochistTrait, 0));
                return;
            }
            downRoll -= masochistWeight;

            if (downRoll < tentacleLoverWeight)
            {
                AddDownedHediff(target, traitChangedDownedHediff, downedHediff);
                traits!.GainTrait(new Trait(tentacleLoverTrait, 0));
            }
        }

        private static void AddDownedHediff(Pawn target, HediffDef hediffToAdd, HediffDef otherStormHediff)
        {
            Hediff? existingHediff = target.health.hediffSet.GetFirstHediffOfDef(hediffToAdd);
            if (existingHediff != null)
                target.health.RemoveHediff(existingHediff);

            Hediff? otherExistingHediff = target.health.hediffSet.GetFirstHediffOfDef(otherStormHediff);
            if (otherExistingHediff != null)
                target.health.RemoveHediff(otherExistingHediff);

            target.health.AddHediff(hediffToAdd);
        }

        private static bool CanGainTrait(TraitSet? traits, TraitDef candidate)
        {
            if (traits == null || traits.HasTrait(candidate))
                return false;

            foreach (Trait existing in traits.allTraits)
            {
                if (candidate.conflictingTraits?.Contains(existing.def) == true ||
                    existing.def.conflictingTraits?.Contains(candidate) == true)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
