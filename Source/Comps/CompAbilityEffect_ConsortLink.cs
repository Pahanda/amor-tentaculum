using System;
using RimWorld;
using Verse;

namespace AmorTentaculum
{
    public class CompProperties_AbilityConsortLink : CompProperties_AbilityEffect
    {
        public CompProperties_AbilityConsortLink()
        {
            compClass = typeof(CompAbilityEffect_ConsortLink);
        }
    }

    public class HediffCompProperties_ConsortLink : HediffCompProperties
    {
        public HediffCompProperties_ConsortLink()
        {
            compClass = typeof(HediffComp_ConsortLink);
        }
    }

    public class HediffComp_ConsortLink : HediffComp
    {
        private Pawn? consort;
        private bool relationSynchronized;

        public Pawn? Consort => consort;

        internal void SetConsort(Pawn consort)
        {
            this.consort = consort;
            relationSynchronized = false;
            UpdateSeverityForConsort();
        }

        internal void MarkRelationSynchronized()
        {
            relationSynchronized = true;
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);
            if (consort == null)
                return;

            if (!relationSynchronized)
            {
                ConsortLinkUtility.EnsureDirectRelation(Pawn, consort);
                relationSynchronized = true;
            }

            UpdateSeverityForConsort();
        }

        private void UpdateSeverityForConsort()
        {
            float severity = 0.001f;
            if (consort != null && !consort.Dead && !consort.Destroyed)
            {
                ThingDef buffSourceRace = Pawn.def;
                if (buffSourceRace != InternalDefOf.TentacleDefender &&
                    buffSourceRace != InternalDefOf.TentacleValkyrie)
                {
                    buffSourceRace = consort.def;
                }
                //THIS SEVERITY ALSO DECIDES MOODLET
                if (buffSourceRace == InternalDefOf.TentacleValkyrie)
                {
                    severity = 2f;
                }
                else if (buffSourceRace == InternalDefOf.TentacleDefender)
                {
                    severity = 1f;
                }
            }

            if (Math.Abs(parent.Severity - severity) > 0.001f)
                parent.Severity = severity;
        }

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_References.Look(ref consort, "consort");
            Scribe_Values.Look(ref relationSynchronized, "relationSynchronized");
        }
    }

    public static class ConsortLinkUtility
    {
        public static Pawn? GetConsort(Pawn pawn)
        {
            Hediff? consortHediff = pawn.health?.hediffSet.GetFirstHediffOfDef(InternalDefOf.AmorConsort);
            return consortHediff?.TryGetComp<HediffComp_ConsortLink>()?.Consort;
        }

        public static bool TryLink(Pawn first, Pawn second)
        {
            if (first == second || first.Dead || first.Destroyed || second.Dead || second.Destroyed)
                return false;

            HediffDef consortDef = InternalDefOf.AmorConsort;
            ClearLink(first, consortDef);
            ClearLink(second, consortDef);

            Hediff firstHediff = first.health.AddHediff(consortDef);
            Hediff secondHediff = second.health.AddHediff(consortDef);
            HediffComp_ConsortLink? firstLink = firstHediff.TryGetComp<HediffComp_ConsortLink>();
            HediffComp_ConsortLink? secondLink = secondHediff.TryGetComp<HediffComp_ConsortLink>();
            if (firstLink == null || secondLink == null)
            {
                LogHelper.DebugLogMessage($"Could not create mutual consort link between {first.LabelShort} and {second.LabelShort}: {consortDef.defName} is missing {nameof(HediffComp_ConsortLink)}.", LogHelper.LogLevel.Error);
                first.health.RemoveHediff(firstHediff);
                second.health.RemoveHediff(secondHediff);
                return false;
            }

            firstLink.SetConsort(second);
            secondLink.SetConsort(first);
            EnsureDirectRelation(first, second);
            firstLink.MarkRelationSynchronized();
            secondLink.MarkRelationSynchronized();
            return true;
        }

        public static void RemoveLink(Pawn pawn)
        {
            ClearLink(pawn, InternalDefOf.AmorConsort);
        }

        internal static void EnsureDirectRelation(Pawn first, Pawn second)
        {
            PawnRelationDef relationDef = InternalDefOf.AmorConsortRelation;
            if (!first.relations.DirectRelationExists(relationDef, second))
                first.relations.AddDirectRelation(relationDef, second);
        }

        private static void ClearLink(Pawn pawn, HediffDef consortDef)
        {
            Hediff? hediff = pawn.health?.hediffSet.GetFirstHediffOfDef(consortDef);
            if (hediff == null)
                return;

            Pawn? previousConsort = hediff.TryGetComp<HediffComp_ConsortLink>()?.Consort;
            if (previousConsort?.health != null)
            {
                PawnRelationDef relationDef = InternalDefOf.AmorConsortRelation;
                pawn.relations.TryRemoveDirectRelation(relationDef, previousConsort);
                previousConsort.relations.TryRemoveDirectRelation(relationDef, pawn);

                Hediff? reciprocal = previousConsort.health.hediffSet.GetFirstHediffOfDef(consortDef);
                if (reciprocal?.TryGetComp<HediffComp_ConsortLink>()?.Consort == pawn)
                    previousConsort.health.RemoveHediff(reciprocal);
            }

            pawn.health!.RemoveHediff(hediff);
        }

        public static bool IsOppositeTwin(Pawn first, Pawn second) =>
            (first.def == InternalDefOf.TentacleDefender && second.def == InternalDefOf.TentacleValkyrie) ||
            (first.def == InternalDefOf.TentacleValkyrie && second.def == InternalDefOf.TentacleDefender);
    }

    public class CompAbilityEffect_ConsortLink : CompAbilityEffect
    {
        public override bool CanCast =>
            base.CanCast && CanStartLink(parent.pawn);

        public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest)
        {
            return base.CanApplyOn(target, dest) &&
                CanStartLink(parent.pawn) &&
                target.Pawn is Pawn targetPawn &&
                IsAllowedTarget(targetPawn);
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);

            Pawn caster = parent.pawn;
            if (target.Pawn is not Pawn targetPawn ||
                !CanStartLink(caster) ||
                !IsAllowedTarget(targetPawn))
            {
                return;
            }

            if (!ConsortLinkUtility.TryLink(caster, targetPawn))
                LogHelper.DebugLogMessage($"Failed to link {caster.LabelShort} to consort {targetPawn.LabelShort}.", LogHelper.LogLevel.Error);
        }

        private bool CanStartLink(Pawn caster)
        {
            if (caster.Faction != Faction.OfPlayer || caster.Dead || caster.Destroyed)
                return false;

            Pawn? existingConsort = ConsortLinkUtility.GetConsort(caster);
            if (existingConsort != null && !existingConsort.Dead && !existingConsort.Destroyed)
                return false;

            if (caster.health?.hediffSet.GetFirstHediffOfDef(InternalDefOf.DefenderEnrage) != null)
            {
                return false;
            }

            return caster.health?.hediffSet.GetFirstHediffOfDef(InternalDefOf.ValkyrieEnrage) == null;
        }

        private bool IsAllowedTarget(Pawn target)
        {
            if (target == parent.pawn ||
                target.Dead ||
                target.Destroyed ||
                !target.Spawned ||
                target.Map != parent.pawn.Map)
            {
                return false;
            }

            bool isOppositeTwin = ConsortLinkUtility.IsOppositeTwin(parent.pawn, target);
            if (!isOppositeTwin &&
                (!target.RaceProps.Humanlike ||
                 target.def.HasModExtension<AmorTentaculumRaceExtension>()))
            {
                return false;
            }

            Pawn? existingConsort = ConsortLinkUtility.GetConsort(target);
            return existingConsort == null || existingConsort.Dead || existingConsort.Destroyed;
        }
    }
}
