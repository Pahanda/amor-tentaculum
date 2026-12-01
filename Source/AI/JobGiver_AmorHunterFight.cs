using RimWorld;
using Verse;
using Verse.AI;

namespace AmorTentaculum;

public class JobGiver_AmorHunterFight : JobGiver_AIFightEnemies
{
    protected override bool TryFindShootingPosition(Pawn pawn, out IntVec3 dest, Verb? verbToUse = null)
    {
        dest = pawn.Position;
        return true;
    }

    protected override Thing? FindAttackTarget(Pawn pawn)
    {
        Verb? verb = pawn.TryGetAttackVerb(null, !pawn.IsColonist);
        if (verb == null || verb.verbProps.IsMeleeAttack)
            return null;

        const TargetScanFlags targetScanFlags =
            TargetScanFlags.NeedLOSToAll |
            TargetScanFlags.NeedThreat |
            TargetScanFlags.NeedAutoTargetable;
        IAttackTarget? target = AttackTargetFinder.BestShootTargetFromCurrentPosition(
            pawn,
            targetScanFlags,
            maxDistance: targetAcquireRadius);
        return target as Thing;
    }
}
