using RimWorld;
using Verse;
using Verse.AI;

namespace AmorTentaculum
{
    public class JobGiver_SquirmerCrawlInside : ThinkNode_JobGiver
    {
        private const float MaxSeekDistance = 80f;

        protected override Job TryGiveJob(Pawn pawn)
        {
            LogHelper.DebugLogMessage("Attempting to find a target for SquirmerCrawlInside job.", "debug");

            // Bail on null maps.
            if (pawn.Map == null)
                return null;

            // Start with a list of all pawns.
            List<Pawn> allFactionPawns = pawn.Map.mapPawns.SpawnedPawnsInFaction(pawn.Faction);
            List<Pawn> candidates = new List<Pawn>();
            Pawn target;

            foreach (Pawn tempPawn in allFactionPawns)
            {
                LogHelper.DebugLogMessage("Possible Candidate: " + tempPawn.Name.ToStringFull, "debug");
                if (tempPawn.NonHumanlikeOrWildMan())
                    continue;
                if (tempPawn == pawn)
                    continue;
                if (!tempPawn.Position.InHorDistOf(pawn.Position, MaxSeekDistance))
                    continue;
                if (pawn.GetRoom(RegionType.Set_Passable) != tempPawn.GetRoom(RegionType.Set_Passable))
                    continue;
                if (tempPawn.IsForbidden(pawn))
                    continue;
                if (!tempPawn.CanCasuallyInteractNow(false))
                    continue;
                if (!tempPawn.health.hediffSet.HasHediff(InternalDefOf.TentacleStorage))
                    continue;
                if (tempPawn.health.hediffSet.HasHediff(InternalDefOf.FullOfTentacles))
                    continue;

                LogHelper.DebugLogMessage("Candidate accepted: " + tempPawn.Name.ToStringFull, "debug");
                candidates.Add(tempPawn);
            }
            
            LogHelper.DebugLogMessage("Picking random candidate from " + candidates.Count + " candidates.", "debug");
            if (!candidates.TryRandomElement(out target))
            {
                LogHelper.DebugLogMessage("No suitable target found.", "debug");
                return null;
            }

            LogHelper.DebugLogMessage("Candidate found, creating job.", "debug");
            return new Job(InternalDefOf.SquirmerCrawlInside, target)
            {
                locomotionUrgency = LocomotionUrgency.Walk,
                expiryInterval = 3000
            };
        }
    }
}
