using HarmonyLib;
using RimWorld;
using Verse;

namespace AmorTentaculum;

[StaticConstructorOnStartup]
internal static class AmorTentaculumEnragePatcher
{
    static AmorTentaculumEnragePatcher()
    {
        new Harmony("pahandabear.retentacled.enrage")
            .CreateClassProcessor(typeof(AmorTentaculumEnrageOnDeathPatch))
            .Patch();
    }
}

[HarmonyPatch(typeof(TaleUtility), "Notify_PawnDied")]
internal static class AmorTentaculumEnrageOnDeathPatch
{
    [HarmonyPostfix]
    private static void Postfix(Pawn victim)
    {
        if (victim?.health == null)
            return;

        Pawn? consort = ConsortLinkUtility.GetConsort(victim);
        if (consort != null &&
            !consort.Dead &&
            !consort.Destroyed &&
            consort.health != null)
        {
            Pawn enrageSource = IsAmorTwin(consort) ? consort : victim;
            HediffDef? enrageDef = enrageSource.def == InternalDefOf.TentacleDefender
                ? InternalDefOf.DefenderEnrage
                : enrageSource.def == InternalDefOf.TentacleValkyrie
                    ? InternalDefOf.ValkyrieEnrage
                    : null;

            if (enrageDef != null)
            {
                Hediff? existing = consort.health.hediffSet.GetFirstHediffOfDef(enrageDef);
                if (existing != null)
                    consort.health.RemoveHediff(existing);

                consort.health.AddHediff(enrageDef);
            }
        }

        ConsortLinkUtility.RemoveLink(victim);
    }

    private static bool IsAmorTwin(Pawn pawn) =>
        pawn.def == InternalDefOf.TentacleDefender ||
        pawn.def == InternalDefOf.TentacleValkyrie;
}
