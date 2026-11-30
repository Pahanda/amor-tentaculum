using HarmonyLib;
using Verse;

namespace AmorTentaculum;

[StaticConstructorOnStartup]
internal static class AmorTentaculumBroodmotherEggPatcher
{
    static AmorTentaculumBroodmotherEggPatcher()
    {
        new Harmony("pahandabear.retentacled.broodmother-eggs")
            .CreateClassProcessor(typeof(AmorTentaculumBroodmotherEggFilterPatch))
            .Patch();
    }
}

[HarmonyPatch(typeof(rjw.HediffDef_EnemyImplants), nameof(rjw.HediffDef_EnemyImplants.CanHaveParent))]
internal static class AmorTentaculumBroodmotherEggFilterPatch
{
    [HarmonyPrefix]
    private static bool Prefix(
        rjw.HediffDef_EnemyImplants __instance,
        string defName,
        ref bool __result)
    {
        if (defName != "TentacleBroodMother")
            return true;

        __result = __instance.defName == "AmorLarvaEgg";
        return false;
    }
}
