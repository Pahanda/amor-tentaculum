using RimWorld;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace AmorTentaculum
{
    // Thanks to Scurvyez from the official RimWorld Discord for some assistance getting this to work.
    // Yes, it's the janky solution, and not the proper way to do Toils - but we need to pull in a LOT of
    // code from the underlying Jobs, and we don't want to reinvent (or copy) those wheels.
    public class JobDriver_AbductorCapture : JobDriver
    {
        // Grab some local copies, just to make the code more readable.
        private const TargetIndex VictimInd = TargetIndex.A;
        private const TargetIndex BedInd = TargetIndex.B;
        private Pawn Victim => job.GetTarget(VictimInd).Pawn;
        private Building_Bed PrisonerBed => job.GetTarget(BedInd).Thing as Building_Bed;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(Victim, job, 1, -1, null, errorOnFailed)
                && pawn.Reserve(PrisonerBed, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            // Global failure conditions.
            this.FailOnDespawnedNullOrForbidden(VictimInd);
            this.FailOnDespawnedNullOrForbidden(BedInd);

            // Path to the victim, failing if we can't.
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            // Give the victim a kiss (and poison them).
            Toil placateVictim = new()
            {
                initAction = () =>
                    {
                        Thing victim = job.GetTarget(VictimInd).Thing;
                        InternalDefOf.PiercingSpine_Launch.PlayOneShot(new TargetInfo(victim.Position, victim.Map, false));
                        FleckMaker.Static(victim.Position, victim.Map, FleckDefOf.Heart, 1f);
                        Victim.health.AddHediff(InternalDefOf.AbductorVenom);
                    },
                defaultCompleteMode = ToilCompleteMode.Instant
            };
            yield return placateVictim;

            // Queue up some actual Jobs.
            Toil dispatchJobs = new()
            {
                initAction = () =>
                {
                    Thing victim = job.GetTarget(VictimInd).Thing;
                    Thing bed = job.GetTarget(BedInd).Thing;

                    Job placateJob = JobMaker.MakeJob(InternalDefOf.RapeEnemy, victim);
                    Job captureJob = JobMaker.MakeJob(JobDefOf.Capture, victim, bed);

                    placateJob.count = 1;
                    captureJob.count = 1;

                    pawn.jobs.jobQueue.EnqueueFirst(captureJob);

                    pawn.jobs.StartJob(
                      placateJob,
                      JobCondition.Succeeded,
                      canReturnCurJobToPool: true,
                      resumeCurJobAfterwards: false);
                },
                defaultCompleteMode = ToilCompleteMode.Never
            };
            yield return dispatchJobs;
        }
    }
}
