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
        public static HediffDef TentacleBreasts;
        public static HediffDef TentacleAnus;
        public static HediffDef TentaclePenis;
        public static HediffDef TentacleVagina;
        public static HediffDef ValkyriePsychicStormDowned;
        public static HediffDef ValkyriePsychicStormTraitDowned;
        public static HediffDef AmorConsort;
        public static HediffDef DefenderEnrage;
        public static HediffDef ValkyrieEnrage;
        public static HediffDef AbductorVenom;

        public static AbilityDef AbilityTentacleUnbirth;

        public static GeneDef HostTentacleNeed;

        public static TraitDef TentacleLover;

        public static PawnKindDef TentacleSquirmer;
        public static PawnKindDef TentacleBorer;
        public static PawnKindDef TentacleAbductor;

        public static ThingDef AmorHunterSpitWeapon;
        public static ThingDef TentacleHunter;
        public static ThingDef TentacleDefender;
        public static ThingDef TentacleValkyrie;

        public static PawnRelationDef AmorConsortRelation;

        public static JobDef AT_BorerDeepDrilling;
        public static JobDef AT_AbductorCapture;
        public static JobDef AT_JobDef_AnimalResource;

        // These are from base RJW, but we need to reference them.
        public static BodyPartGroupDef ChestBPG;
        public static BodyPartGroupDef AnusBPG;
        public static BodyPartGroupDef GenitalsBPG;

        public static JobDef RapeEnemy;

        // These are from base Rimworld, but again, we need them.
        public static BodyPartDef Clavicle;
        public static BodyPartDef Sternum;
        public static BodyPartDef Ribcage;
        public static BodyPartDef Pelvis;
        public static BodyPartDef Spine;
        public static BodyPartDef Humerus;
        public static BodyPartDef Radius;
        public static BodyPartDef Finger;
        public static BodyPartDef Femur;
        public static BodyPartDef Tibia;
        public static BodyPartDef Foot;
        public static BodyPartDef Toe;
        public static BodyPartDef Stomach;
        public static BodyPartDef Kidney;
        public static BodyPartDef Liver;
        public static BodyPartDef Ear;
        public static BodyPartDef Nose;
        public static BodyPartDef Jaw;
        public static BodyPartDef Tongue;
        public static BodyPartDef Heart;
        public static BodyPartDef Brain;

        public static WorkGiverDef Mine;

        public static DamageDef Blunt;

        public static SoundDef PiercingSpine_Launch;


        public static TraitDef Masochist;

        public static EffecterDef? NearbyFactionBuffAnimalWarcallVisual =>
            DefDatabase<EffecterDef>.GetNamedSilentFail("NearbyFactionBuff_AnimalWarcallVisual");

    };
}
