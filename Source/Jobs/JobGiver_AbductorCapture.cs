using RimWorld;
using Verse;
using Verse.AI;

namespace AmorTentaculum
{
    public class JobGiver_AbductorCapture : ThinkNode_JobGiver
    {

        private static float dangerRadius = 40f;
        public override float GetPriority(Pawn pawn)
        {
            return 5.9f;
        }

        protected override Job TryGiveJob(Pawn pawn)
        {
            // Bail immediately if this isn't an Abductor.
            if (pawn.kindDef != InternalDefOf.TentacleAbductor)
                return null;
            // Or if the Abductor is otherwise incapacitated.
            if (!pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation))
                return null;

            LogHelper.DebugLogMessage($"Entering TryGiveJob for JobGiver_AbductorCapture for pawn {pawn.Name}...", LogHelper.LogLevel.Trace);

            return DoCaptureJob(pawn);
        }

        public static Job DoCaptureJob(Pawn pawn)
        {
            JobDef captureJob = InternalDefOf.AT_AbductorCapture;
            Job result = null;

            // Start with a list of all downed, hostile pawns.
            List<Pawn> allDownedPawns = pawn.Map.mapPawns.SpawnedDownedPawns;
            if (allDownedPawns == null)
            {
                LogHelper.DebugLogMessage($"No downed pawns found. Aborting.", LogHelper.LogLevel.Trace);
                return null;
            }
            LogHelper.DebugLogMessage($"Found {allDownedPawns.Count} downed pawns. Evaluating for capture...", LogHelper.LogLevel.Trace);
            List<Pawn> candidates = new List<Pawn>();
            Pawn target;
            foreach (Pawn tempPawn in allDownedPawns)
            {
                if (!tempPawn.RaceProps.Humanlike)
                {
                    LogHelper.DebugLogMessage($"Rejecting pawn {tempPawn.Name} for capture because it's not humanlike.", LogHelper.LogLevel.Trace);
                    continue;
                }
                if (tempPawn.Faction == Faction.OfPlayer)
                {
                    LogHelper.DebugLogMessage($"Rejecting pawn {tempPawn.Name} for capture because it's part of the player faction.", LogHelper.LogLevel.Trace);
                    continue;
                }
                if (!tempPawn.HostileTo(pawn))
                {
                    LogHelper.DebugLogMessage($"Rejecting pawn {tempPawn.Name} for capture because it's not hostile to {pawn.Name}.", LogHelper.LogLevel.Trace);
                    continue;
                }
                if (tempPawn.IsShambler)
                {
                    LogHelper.DebugLogMessage($"Rejecting pawn {tempPawn.Name} for capture because it's a shambler.", LogHelper.LogLevel.Trace);
                    continue;
                }
                if (tempPawn.InBed())
                {
                    LogHelper.DebugLogMessage($"Rejecting pawn {tempPawn.Name} for capture because it's already in bed.", LogHelper.LogLevel.Trace);
                    continue;
                }
                if (tempPawn.IsPrisonerOfColony)
                {
                    LogHelper.DebugLogMessage($"Rejecting pawn {tempPawn.Name} for capture because it's already a prisoner.", LogHelper.LogLevel.Trace);
                    continue;
                }

                LogHelper.DebugLogMessage($"Pawn {tempPawn.Name} is a suitable candidate!", LogHelper.LogLevel.Trace);
                candidates.Add(tempPawn);
            }

            LogHelper.DebugLogMessage($"Found {candidates.Count} suitable candidates.", LogHelper.LogLevel.Trace);

            if (!candidates.TryRandomElement(out target))
                return null;

            if (!pawn.CanReserve(target, 1, -1, null, false))
            {
                LogHelper.DebugLogMessage($"{pawn.Name} is unable to reserve {target.Name} for capture.", LogHelper.LogLevel.Trace);
                return null;
            }

            var prisonerBed = RestUtility.FindBedFor(target, pawn, false, false, GuestStatus.Prisoner) ??
                RestUtility.FindBedFor(target, pawn, false, true, GuestStatus.Prisoner);
            if (prisonerBed == null)
            {
                LogHelper.DebugLogMessage($"No available prisoner bed for {target.Name}.", LogHelper.LogLevel.Trace);
                return null;
            }

            if (!pawn.CanReserve(prisonerBed, 1, -1, null, false))
            {
                LogHelper.DebugLogMessage($"{pawn.Name} cannot reserve the available prisoner bed for {target.Name}.", LogHelper.LogLevel.Trace);
                return null;
            }

            if (dangerIsNear(pawn, target, dangerRadius))
            {
                LogHelper.DebugLogMessage($"{pawn.Name} would encounter danger within configured {dangerRadius} cells of {target.Name}. Not dispatching the job.", LogHelper.LogLevel.Trace);
                return null;
            }

            LogHelper.DebugLogMessage($"Dispatching {pawn.Name} to capture {target.Name}...", LogHelper.LogLevel.Debug);

            try
            {
                result = JobMaker.MakeJob(captureJob, target, prisonerBed);
                return result;
            }
            catch (Exception ex)
            {
                LogHelper.DebugLogMessage($"Caught exception dispatching job: {ex.Message}", LogHelper.LogLevel.Error);
                return null;
            }
        }

        // Taken from the CaptureThem mod.
        private static bool dangerIsNear(Pawn p, Pawn t, float radius)
        {
            if (!t.Spawned)
            {
                return false;
            }

            var fogged = t.Position.Fogged(t.Map);
            var potentialTargetsFor = t.Map.attackTargetsCache.GetPotentialTargetsFor(p);
            foreach (var attackTarget in potentialTargetsFor)
            {
                if (!attackTarget.ThreatDisabled(p) &&
                    (fogged || !attackTarget.Thing.Position.Fogged(attackTarget.Thing.Map)) &&
                    t.Position.InHorDistOf(((Thing)attackTarget).Position, radius))
                {
                    return true;
                }
            }

            return false;
        }
    }


}
