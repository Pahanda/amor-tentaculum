using System;
using System.Collections.Generic;
using EBSGFramework;
using RimWorld;
using Verse;

namespace AmorTentaculum;

public class CompProperties_AbilityLaunchProjectileBurstWithSpread : CompProperties_AbilityLaunchProjectileBurst
{
    public int spreadRadius = 6;

    public CompProperties_AbilityLaunchProjectileBurstWithSpread()
    {
        compClass = typeof(CompAbilityEffect_LaunchProjectileBurstWithSpread);
    }

    public override IEnumerable<string> ConfigErrors(AbilityDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef))
            yield return error;

        if (spreadRadius < 0)
            yield return $"{nameof(spreadRadius)} must be non-negative.";
    }
}

public class CompAbilityEffect_LaunchProjectileBurstWithSpread : CompAbilityEffect_LaunchProjectileBurst
{
    public new CompProperties_AbilityLaunchProjectileBurstWithSpread Props =>
        (CompProperties_AbilityLaunchProjectileBurstWithSpread)base.Props;

    public override void LaunchProjectile(LocalTargetInfo target)
    {
        if (Props.spreadRadius > 0 && target.Cell.IsValid)
        {
            IntVec3 center = target.Cell;
            float angle = Rand.Range(0f, MathF.PI * 2f);
            float distance = MathF.Sqrt(Rand.Value) * Props.spreadRadius;
            Map map = parent.pawn.Map;

            target = new IntVec3(
                Math.Clamp(center.x + (int)MathF.Round(MathF.Cos(angle) * distance), 0, map.Size.x - 1),
                0,
                Math.Clamp(center.z + (int)MathF.Round(MathF.Sin(angle) * distance), 0, map.Size.z - 1));
        }

        base.LaunchProjectile(target);
    }
}
