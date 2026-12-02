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
            List<Pawn> candidates = new List<Pawn>();
            Pawn target;

            foreach (Pawn tempPawn in allFactionPawns)
            {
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
                else
                {
                    ResourceGene resourceGene = tempPawn.genes?.GetFirstGeneOfType<ResourceGene>();
                    if (resourceGene == null) continue;
                    if (resourceGene.AmountMissing == 0f) continue;
                }
                candidates.Add(tempPawn);
            }
            
            if (!candidates.TryRandomElement(out target))
                return null;

            Job job = unbirthAbility.GetJob(target, null);
            if (job != null)
                return job;
            else
                return null;
            
        }
    }
}
