using HarmonyLib;
using Verse;

namespace AmorTentaculum;

[StaticConstructorOnStartup]
internal static class AmorTentaculumHunterAnimalPatcher
{
    static AmorTentaculumHunterAnimalPatcher()
    {
        new Harmony("pahandabear.retentacled.hunter-animal")
            .CreateClassProcessor(typeof(AmorTentaculumHunterAnimalPatch))
            .Patch();
    }
}

[HarmonyPatch(typeof(RaceProperties), nameof(RaceProperties.Animal), MethodType.Getter)]
internal static class AmorTentaculumHunterAnimalPatch
{
    [HarmonyPostfix]
    private static void Postfix(RaceProperties __instance, ref bool __result)
    {
        if (__instance == HunterThingDefOf.TentacleHunter.race)
            __result = true;
    }
}
