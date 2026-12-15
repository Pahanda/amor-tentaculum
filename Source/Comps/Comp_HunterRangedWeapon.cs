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

        Thing weapon = ThingMaker.MakeThing(InternalDefOf.AmorHunterSpitWeapon);
        if (weapon is not ThingWithComps equippableWeapon)
        {
            Log.Error($"Hunter weapon {InternalDefOf.AmorHunterSpitWeapon.defName} does not support pawn equipment.");
            weapon.Destroy();
            return;
        }

        pawn.equipment.AddEquipment(equippableWeapon);
    }
}
