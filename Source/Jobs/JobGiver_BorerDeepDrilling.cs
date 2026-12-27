using RimWorld;
using Verse;
using Verse.AI;

namespace AmorTentaculum
{
    // This is taken from the "Tunnelers ARE Deep Drills" mod. We will be refining it further and adding
    // more functionality (including the ability to pick resource types, etc.).
    public class JobGiver_BorerDeepDrilling : ThinkNode_JobGiver
    {

        public override float GetPriority(Pawn pawn)
        {
            return 5.9f;
        }

        protected override Job TryGiveJob(Pawn pawn)
        {
            // Bail immediately if this isn't a Borer.
            if (pawn.kindDef != InternalDefOf.TentacleBorer)
                return null;
            // Or if the Borer is otherwise incapacitated.
            if (!pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation))
                return null;
            // Or if the Borer is not supposed to be drilling.
            Comp_BorerResourceSelection comp = pawn.GetComp<Comp_BorerResourceSelection>();
            if (comp.targetResource == "disabled")
                return null;

            return DoDrillingJob(pawn);
        }

        public static Job DoDrillingJob(Pawn pawn)
        {
            JobDef drillJob = InternalDefOf.AT_BorerDeepDrilling;
            Job result = null;
            Comp_BorerResourceSelection comp = pawn.GetComp<Comp_BorerResourceSelection>();
            if (comp.targetResource == null || comp.targetResource == "disabled")
            {
                LogHelper.DebugLogMessage($"Skipping Deep Drilling jobs for {pawn.Name} as it has been disabled.", LogHelper.LogLevel.Trace);
                return null;
            } else if (comp.targetResource == "random")
            {
                LogHelper.DebugLogMessage($"Looking for a random Deep Drilling job for {pawn.Name}...", LogHelper.LogLevel.Trace);
                if (pawn.Map.deepResourceGrid.ThingDefAt(pawn.Position) != null &&
                    !drillJob.GetModExtension<DefExtension_BorerDeepDrilling>().skippedResources.Contains(pawn.Map.deepResourceGrid.ThingDefAt(pawn.Position)))
                {
                    return JobMaker.MakeJob(drillJob, pawn.Position);
                }
                IEnumerable<IntVec3> source = pawn.Map.AllCells.Where((IntVec3 x) => pawn.CanReach(x, PathEndMode.OnCell, Danger.Deadly) &&
                    pawn.Map.deepResourceGrid.ThingDefAt(x) != null &&
                    !pawn.Map.deepResourceGrid.ThingDefAt(x).destroyOnDrop &&
                    x.InAllowedArea(pawn) &&
                    !drillJob.GetModExtension<DefExtension_BorerDeepDrilling>().skippedResources.Contains(pawn.Map.deepResourceGrid.ThingDefAt(x)));
                if (source.Any())
                {
                    result = JobMaker.MakeJob(drillJob, GenCollection.MinBy(source, (IntVec3 c) => c.DistanceTo(pawn.Position)));
                }
            } else
            {
                LogHelper.DebugLogMessage($"Looking for a {comp.targetResource} Deep Drilling job for {pawn.Name}...", LogHelper.LogLevel.Trace);
                ThingDef targetResource = ThingDef.Named(comp.targetResource);
                if (pawn.Map.deepResourceGrid.ThingDefAt(pawn.Position) != null &&
                    (comp.targetResource == "random" || pawn.Map.deepResourceGrid.ThingDefAt(pawn.Position) == targetResource) &&
                    !drillJob.GetModExtension<DefExtension_BorerDeepDrilling>().skippedResources.Contains(pawn.Map.deepResourceGrid.ThingDefAt(pawn.Position)))
                {
                    return JobMaker.MakeJob(drillJob, pawn.Position);
                }
                IEnumerable<IntVec3> source = pawn.Map.AllCells.Where((IntVec3 x) => pawn.CanReach(x, PathEndMode.OnCell, Danger.Deadly) &&
                    pawn.Map.deepResourceGrid.ThingDefAt(x) != null &&
                    (comp.targetResource == "random" || pawn.Map.deepResourceGrid.ThingDefAt(x) == targetResource) &&
                    !pawn.Map.deepResourceGrid.ThingDefAt(x).destroyOnDrop &&
                    x.InAllowedArea(pawn) &&
                    !drillJob.GetModExtension<DefExtension_BorerDeepDrilling>().skippedResources.Contains(pawn.Map.deepResourceGrid.ThingDefAt(x)));
                if (source.Any())
                {
                    result = JobMaker.MakeJob(drillJob, GenCollection.MinBy(source, (IntVec3 c) => c.DistanceTo(pawn.Position)));
                }
            }
            return result;
        }
    }

}
