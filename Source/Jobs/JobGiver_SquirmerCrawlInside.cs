using EBSGFramework;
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

            LogHelper.DebugLogMessage("Entering TryGiveJob for JobGiver_SquirmerCrawlInside", LogHelper.LogLevel.Trace);

            // Make sure the pawn has the proper ability.
            Ability unbirthAbility = new Ability();
            if (pawn.abilities == null)
                return null;
            foreach (Ability tempAbility in pawn.abilities.abilities)
            {
                if (tempAbility.def == InternalDefOf.AbilityTentacleUnbirth)
                    unbirthAbility = tempAbility;
            }

            if (unbirthAbility == null)
                return null;

            // Bail on null maps.
            if (pawn.Map == null)
                return null;

            // Start with a list of all pawns.
            List<Pawn> allFactionPawns = pawn.Map.mapPawns.SpawnedPawnsInFaction(pawn.Faction);
            if (allFactionPawns == null)
                return null;
            List<Pawn> candidates = new List<Pawn>();
            Pawn target;

            foreach (Pawn tempPawn in allFactionPawns)
            {
                LogHelper.DebugLogMessage($"Evaluating pawn {tempPawn.Name} for suitability as a target...", LogHelper.LogLevel.Trace);
                // Various conditionals that make for unsuitable candidates.
                if (tempPawn.NonHumanlikeOrWildMan()) continue;
                if (tempPawn == pawn) continue;
                if (!tempPawn.Position.InHorDistOf(pawn.Position, MaxSeekDistance)) continue;
                if (pawn.GetRoom(RegionType.Set_Passable) != tempPawn.GetRoom(RegionType.Set_Passable)) continue;
                if (tempPawn.IsForbidden(pawn)) continue;
                if (!tempPawn.CanCasuallyInteractNow(false)) continue;
                if (!tempPawn.health.hediffSet.HasHediff(InternalDefOf.TentacleStorage)) continue;
                if (tempPawn.health.hediffSet.HasHediff(InternalDefOf.FullOfTentacles)) continue;
                if (tempPawn.genes == null) continue;

                ResourceGene resourceGene = tempPawn.genes?.GetFirstGeneOfType<ResourceGene>();
                if (resourceGene == null) continue;
                float missing = (float)Math.Round(resourceGene.AmountMissing, 2) * 100;
                LogHelper.DebugLogMessage($"Pawn {tempPawn.Name} has a ResourceGene {resourceGene.def.label} with {missing} amount missing.", LogHelper.LogLevel.Trace);
                if (missing < 1.05f) continue;

                LogHelper.DebugLogMessage($"Pawn {tempPawn.Name} is a suitable candidate.", LogHelper.LogLevel.Trace);
                candidates.Add(tempPawn);
            }

            LogHelper.DebugLogMessage($"Found {candidates.Count} suitable candidates.", LogHelper.LogLevel.Trace);

            if (!candidates.TryRandomElement(out target))
                return null;

            LogHelper.DebugLogMessage("Dispatching Squirmer to crawl inside " + target.Name, LogHelper.LogLevel.Debug);
            try
            {
                Job job = unbirthAbility.GetJob(target, null);
                if (job != null)
                    return job;
                else
                    return null;
            }
            catch (Exception ex)
            {
                LogHelper.DebugLogMessage($"Error while trying to dispatch job for target {target.Name}: {ex.Message}", LogHelper.LogLevel.Error);
                return null;

            }
        }
    }
}
