using System;
using RimWorld;
using Verse;
using System.Collections.Generic;

namespace AmorTentaculum
{
    [DefOf]
    public static class InternalDefOf
    {
        static InternalDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(InternalDefOf));
        }

        public static HediffDef TentacleStorage;
        public static HediffDef FullOfTentacles;
        public static HediffDef AmorBroodMotherEggLabor;
        public static HediffDef AmorBroodMotherEggDelivery;
        public static HediffDef SelfRegenerating;
        public static HediffDef TentacleBreasts;
        public static HediffDef TentacleAnus;
        public static HediffDef TentaclePenis;
        public static HediffDef TentacleVagina;

        public static AbilityDef AbilityTentacleUnbirth;

        public static GeneDef HostTentacleNeed;


        // These are from base RJW, but we need to reference them.
        public static BodyPartGroupDef ChestBPG;
        public static BodyPartGroupDef AnusBPG;
        public static BodyPartGroupDef GenitalsBPG;

    }
}
