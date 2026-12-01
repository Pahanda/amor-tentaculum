using HarmonyLib;
using Verse;

namespace AmorTentaculum;

[StaticConstructorOnStartup]
internal static class AmorTentaculumEggParentPatcher
{
    static AmorTentaculumEggParentPatcher()
    {
        new Harmony("pahandabear.retentacled.tentacle-egg-parent")
            .CreateClassProcessor(typeof(AmorTentaculumEggParentFilterPatch))
            .Patch();
    }
}

[HarmonyPatch(typeof(rjw.HediffDef_EnemyImplants), nameof(rjw.HediffDef_EnemyImplants.CanHaveParent))]
internal static class AmorTentaculumEggParentFilterPatch
{
    [HarmonyPrefix]
    private static bool Prefix(
        rjw.HediffDef_EnemyImplants __instance,
        string defName,
        ref bool __result)
    {
        string? eggDef = defName switch
        {
            "TentacleBroodMother" => "AmorLarvaEgg",
            "TentacleSpawner" => "AmorSquirmerEgg",
            _ => null
        };

        if (eggDef is null)
            return true;

        __result = __instance.defName == eggDef;
        return false;
    }
}
