using RimWorld;
using System.Diagnostics;
using Verse;
using Verse.AI;

namespace AmorTentaculum
{
    public class JobDriver_SquirmerCrawlInside : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            LogHelper.DebugLogMessage("Reserving target for SquirmerCrawlInside job.", "debug");
            return true;
        }

        [DebuggerHidden]
        protected override IEnumerable<Toil> MakeNewToils()
        {
            LogHelper.DebugLogMessage("Starting SquirmerCrawlInside job.", "debug");
            this.FailOn(() => !job.ability.CanCast && !job.ability.Casting);
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOnNotCasualInterruptible(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_Interpersonal.WaitToBeAbleToInteract(this.pawn);
            Toil gotoTarget = Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            gotoTarget.socialMode = RandomSocialMode.Off;
            Toil wait = Toils_General.WaitWith(TargetIndex.A, 100, false, true);
            wait.socialMode = RandomSocialMode.Off;
            yield return Toils_Combat.CastVerb(TargetIndex.A);
        }
    }
}