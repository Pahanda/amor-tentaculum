using HarmonyLib;
using Verse;

namespace AmorTentaculum;

[StaticConstructorOnStartup]
internal static class AmorTentaculumHunterWeaponPatcher
{
    static AmorTentaculumHunterWeaponPatcher()
    {
        new Harmony("pahandabear.retentacled.hunter-weapon")
            .CreateClassProcessor(typeof(AmorTentaculumHunterWeaponDropPatch))
            .Patch();
    }
}

[HarmonyPatch(typeof(Pawn_EquipmentTracker), nameof(Pawn_EquipmentTracker.TryDropEquipment))]
internal static class AmorTentaculumHunterWeaponDropPatch
{
    [HarmonyPrefix]
    private static bool Prefix(
        ThingWithComps eq,
        ref ThingWithComps resultingEq,
        ref bool __result)
    {
        if (eq.def != HunterThingDefOf.AmorHunterSpitWeapon)
            return true;

        resultingEq = null!;
        __result = false;
        return false;
    }
}
