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
            // Bail immediately if this isn't a Squirmer.
            if (pawn.kindDef != InternalDefOf.TentacleSquirmer)
                return null;

            LogHelper.DebugLogMessage($"Entering TryGiveJob for JobGiver_SquirmerCrawlInside for pawn {pawn.Name}...", LogHelper.LogLevel.Trace);

            // Make sure the pawn has the proper ability.
            Ability unbirthAbility = new Ability();
            if (pawn.abilities == null)
            {
                LogHelper.DebugLogMessage($"Pawn {pawn.Name} cannot crawl inside anything because it has no abilities.", LogHelper.LogLevel.Trace);
                return null;
            }
            foreach (Ability tempAbility in pawn.abilities.abilities)
            {
                if (tempAbility.def == InternalDefOf.AbilityTentacleUnbirth)
                    unbirthAbility = tempAbility;
            }

            if (unbirthAbility.def == null)
            {
                LogHelper.DebugLogMessage($"Pawn {pawn.Name} cannot crawl inside anything because it does not have the unbirth ability.", LogHelper.LogLevel.Trace);
                return null;
            }

            if (pawn.health.Downed)
            {
                LogHelper.DebugLogMessage($"Pawn {pawn.Name} cannot crawl inside anything because it is downed.", LogHelper.LogLevel.Trace);
                return null;
            }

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
                // LogHelper.DebugLogMessage($"Evaluating pawn {tempPawn.Name} for suitability as a target...", LogHelper.LogLevel.Trace);
                // Various conditionals that make for unsuitable candidates.
                if (tempPawn.NonHumanlikeOrWildMan())
                {
                    LogHelper.DebugLogMessage($"Rejecting pawn {tempPawn.Name} for tentacle ingestion because it's not a normal human.", LogHelper.LogLevel.Trace);
                    continue;
                }
                if (tempPawn == pawn)
                {
                    LogHelper.DebugLogMessage($"Rejecting pawn {tempPawn.Name} for tentacle ingestion because it's itself!", LogHelper.LogLevel.Trace);
                    continue;
                }
                if (!tempPawn.Position.InHorDistOf(pawn.Position, MaxSeekDistance))
                {
                    LogHelper.DebugLogMessage($"Rejecting pawn {tempPawn.Name} for tentacle ingestion because it's too far away.", LogHelper.LogLevel.Trace);
                    continue;
                }
                /*
                if (pawn.GetRoom(RegionType.Set_Passable) != tempPawn.GetRoom(RegionType.Set_Passable))
                {
                    LogHelper.DebugLogMessage($"Rejecting pawn {tempPawn.Name} for tentacle ingestion because it's unreachable.", LogHelper.LogLevel.Trace);
                    continue;
                }
                if (tempPawn.IsForbidden(pawn)) {
                    LogHelper.DebugLogMessage($"Rejecting pawn {tempPawn.Name} for tentacle ingestion because it's forbidden.", LogHelper.LogLevel.Trace);
                    continue; 
                }
                if (!tempPawn.CanCasuallyInteractNow(false))
                {
                    LogHelper.DebugLogMessage($"Rejecting pawn {tempPawn.Name} for tentacle ingestion because it's not casually interactable.", LogHelper.LogLevel.Trace);
                    continue;
                }
                */
                if (!tempPawn.health.hediffSet.HasHediff(InternalDefOf.TentacleStorage))
                {
                    LogHelper.DebugLogMessage($"Rejecting pawn {tempPawn.Name} for tentacle ingestion because it does not have the Tentacle Storage hediff.", LogHelper.LogLevel.Trace);
                    continue;
                }
                if (tempPawn.health.hediffSet.HasHediff(InternalDefOf.FullOfTentacles))
                {
                    LogHelper.DebugLogMessage($"Rejecting pawn {tempPawn.Name} for tentacle ingestion because it's already overstuffed.", LogHelper.LogLevel.Trace);
                    continue;
                }
                if (tempPawn.genes == null)
                {
                    LogHelper.DebugLogMessage($"Rejecting pawn {tempPawn.Name} for tentacle ingestion because it has no genes to parse.", LogHelper.LogLevel.Trace);
                    continue;
                }

                ResourceGene resourceGene = tempPawn.genes?.GetFirstGeneOfType<ResourceGene>();
                if (resourceGene == null)
                {
                    LogHelper.DebugLogMessage($"Rejecting pawn {tempPawn.Name} for tentacle ingestion because it has no resource genes.", LogHelper.LogLevel.Trace);
                    continue;
                }
                float missing = (float)Math.Round(resourceGene.AmountMissing, 2) * 100;
                LogHelper.DebugLogMessage($"Pawn {tempPawn.Name} has a ResourceGene {resourceGene.def.label} with {missing} amount missing.", LogHelper.LogLevel.Trace);
                if (missing < 1.05f)
                {
                    LogHelper.DebugLogMessage($"Rejecting pawn {tempPawn.Name} for tentacle ingestion because we don't want to overstuff it.", LogHelper.LogLevel.Trace);
                    continue;
                }

                LogHelper.DebugLogMessage($"Pawn {tempPawn.Name} is a suitable candidate!", LogHelper.LogLevel.Trace);
                candidates.Add(tempPawn);
            }

            LogHelper.DebugLogMessage($"Found {candidates.Count} suitable candidates.", LogHelper.LogLevel.Trace);

            if (!candidates.TryRandomElement(out target))
                return null;

            LogHelper.DebugLogMessage($"Dispatching {pawn.Name} to crawl inside {target.Name}...", LogHelper.LogLevel.Debug);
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
