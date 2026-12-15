using RimWorld;
using Verse;

namespace AmorTentaculum;

public class CompProperties_HunterRangedWeapon : CompProperties
{
    public CompProperties_HunterRangedWeapon()
    {
        compClass = typeof(CompHunterRangedWeapon);
    }
}

public class CompHunterRangedWeapon : ThingComp
{
    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);

        if (parent is not Pawn pawn || pawn.equipment == null || pawn.equipment.Primary != null)
            return;

        Thing weapon = ThingMaker.MakeThing(HunterThingDefOf.AmorHunterSpitWeapon);
        if (weapon is not ThingWithComps equippableWeapon)
        {
            Log.Error($"Hunter weapon {HunterThingDefOf.AmorHunterSpitWeapon.defName} does not support pawn equipment.");
            weapon.Destroy();
            return;
        }

        pawn.equipment.AddEquipment(equippableWeapon);
    }
}

[DefOf]
public static class HunterThingDefOf
{
    public static ThingDef AmorHunterSpitWeapon = null!;
    public static ThingDef TentacleHunter = null!;

    static HunterThingDefOf()
    {
        DefOfHelper.EnsureInitializedInCtor(typeof(HunterThingDefOf));
    }
}
