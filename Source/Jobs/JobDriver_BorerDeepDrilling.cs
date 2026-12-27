using RimWorld;
using Verse;
using Verse.AI;
using System;

namespace AmorTentaculum
{
    // This is taken from the "Tunnelers ARE Deep Drills" mod. We will be refining it further and adding
    // more functionality (including the ability to pick resource types, etc.).
    public class JobDriver_BorerDeepDrilling : JobDriver
    {
        public override void SetInitialPosture()
        {
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            // TODO: Configurable multipliers.
            float speedMultiplier = 1f;
            // LoadedModManager.GetMod<AmorTentaculumMod>().GetSettings<AmorTentaculumModSettings>().BoringTimeMultiplier

            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
            Toil toil = Toils_General.Wait((int)(3500f * speedMultiplier));
            toil.WithEffect(EffecterDefOf.FillingInCrater, TargetIndex.A);
            yield return toil;
            yield return Toils_General.Do(SubstractAndSpawnResourceWorkSpeedMultiplied);
        }

        private void SubstractAndSpawnResource()
        {
            if (Map.deepResourceGrid.ThingDefAt(pawn.Position) == null || Map.deepResourceGrid.CountAt(pawn.Position) <= 0)
            {
                return;
            }

            // TODO: Configurable multipliers.
            float yieldMultiplier = 1f;
            // LoadedModManager.GetMod<AmorTentaculumMod>().GetSettings<AmorTentaculumModSettings>().BoringYieldMultiplier

            for (int i = 0; i < (int)MathF.Ceiling((float)(Map.deepResourceGrid.ThingDefAt(pawn.Position).deepCountPerPortion / 4) * yieldMultiplier); i++)
            {
                if (Map.deepResourceGrid.ThingDefAt(pawn.Position) != null && Map.deepResourceGrid.CountAt(pawn.Position) > 0)
                {
                    GenPlace.TryPlaceThing(ThingMaker.MakeThing(Map.deepResourceGrid.ThingDefAt(pawn.Position)), pawn.Position, pawn.Map, ThingPlaceMode.Near);
                    Map.deepResourceGrid.SetAt(pawn.Position, Map.deepResourceGrid.ThingDefAt(pawn.Position), Map.deepResourceGrid.CountAt(pawn.Position) - 1);
                }
                if (Map.deepResourceGrid.ThingDefAt(pawn.Position) == null || Map.deepResourceGrid.CountAt(pawn.Position) <= 0)
                {
                    break;
                }
            }
        }

        private void SubstractAndSpawnResourceWorkSpeedMultiplied()
        {
            for (float num = 0f; num < pawn.GetStatValue(StatDefOf.WorkSpeedGlobal) - pawn.GetStatValue(StatDefOf.WorkSpeedGlobal) % 1f; num++)
            {
                SubstractAndSpawnResource();
            }
            if (Rand.Chance(pawn.GetStatValue(StatDefOf.WorkSpeedGlobal) % 1f))
            {
                SubstractAndSpawnResource();
            }
        }

        private void TryToRepeatJob()
        {
            if (Map.deepResourceGrid.ThingDefAt(pawn.Position) != null && pawn.needs.energy != null && pawn.needs.energy.CurLevel > (float)(int)Math.Round((float)pawn.RaceProps.maxMechEnergy * pawn.GetMechControlGroup().mechRechargeThresholds.min))
            {
                pawn.jobs.StartJob(JobMaker.MakeJob(job.def, pawn.Position), JobCondition.InterruptForced);
            }
        }
    }
}
