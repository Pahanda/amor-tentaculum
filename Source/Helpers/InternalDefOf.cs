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

        public static AbilityDef AbilityTentacleUnbirth;

        public static GeneDef HostTentacleNeed;

    }
}
