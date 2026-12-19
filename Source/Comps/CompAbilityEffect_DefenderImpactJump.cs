using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace AmorTentaculum
{
    public class CompProperties_AbilityDefenderStomp : CompProperties_AbilityEffect
    {
        public float radius = 3f;
        public int stunDurationTicks = 180;
        public float explosionRadius = 3f;
        public int explosionDamageAmount = 20;
        public SoundDef? soundExplode;

        public CompProperties_AbilityDefenderStomp()
        {
            compClass = typeof(CompAbilityEffect_DefenderStomp);
        }

        public override IEnumerable<string> ConfigErrors(AbilityDef parentDef)
        {
            foreach (string error in base.ConfigErrors(parentDef))
                yield return error;

            if (radius <= 0f || float.IsNaN(radius) || float.IsInfinity(radius))
                yield return $"{nameof(radius)} must be a positive, finite value.";
            if (stunDurationTicks <= 0)
                yield return $"{nameof(stunDurationTicks)} must be positive.";
            if (explosionRadius <= 0f || float.IsNaN(explosionRadius) || float.IsInfinity(explosionRadius))
                yield return $"{nameof(explosionRadius)} must be a positive, finite value.";
            if (explosionDamageAmount <= 0)
                yield return $"{nameof(explosionDamageAmount)} must be positive.";
            if (soundExplode == null)
                yield return $"{nameof(soundExplode)} must be defined.";
        }
    }

    public class CompAbilityEffect_DefenderStomp :
        CompAbilityEffect,
        ICompAbilityEffectOnJumpCompleted
    {
        public new CompProperties_AbilityDefenderStomp Props =>
            (CompProperties_AbilityDefenderStomp)props;

        public void OnJumpCompleted(IntVec3 origin, LocalTargetInfo target)
        {
            Pawn caster = parent.pawn;
            if (caster.Destroyed ||
                caster.Dead ||
                !caster.Spawned ||
                caster.Faction == null ||
                !target.Cell.IsValid)
            {
                return;
            }

            Map map = caster.Map;
            IntVec3 landingCell = target.Cell;
            GenExplosion.DoExplosion(
                landingCell,
                map,
                Props.explosionRadius,
                DamageDefOf.Blunt,
                caster,
                Props.explosionDamageAmount,
                explosionSound: Props.soundExplode,
                ignoredThings: new List<Thing> { caster });

            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                if (pawn == caster ||
                    pawn.Dead ||
                    pawn.Destroyed ||
                    !pawn.HostileTo(caster.Faction) ||
                    pawn.Position.DistanceTo(landingCell) > Props.radius)
                {
                    continue;
                }

                pawn.stances?.stunner?.StunFor(
                    Props.stunDurationTicks,
                    caster,
                    addBattleLog: false,
                    showMote: true);
            }
        }
    }
}
