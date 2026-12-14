using RimWorld;
using System.Collections;
using Verse;
using Verse.AI;

namespace AmorTentaculum
{

    // This is based on the Mining job that the Groundrunner from Alpha Animals uses.
    public class JobGiver_BorerMining : ThinkNode
    {
        public override ThinkResult TryIssueJobPackage(Pawn pawn, JobIssueParams jobParams)
        {
            // Bail immediately if this isn't a Borer.
            if (pawn.kindDef != InternalDefOf.TentacleBorer)
                return ThinkResult.NoJob;

            LogHelper.DebugLogMessage($"Entering TryIssueJobPackage for JobGiver_BorerMining for pawn {pawn.Name}...", LogHelper.LogLevel.Trace);

            int num = -999;
            TargetInfo targetInfo = TargetInfo.Invalid;
            WorkGiver_Scanner workGiver_Scanner = null;
            WorkGiver workGiver = InternalDefOf.Mine.Worker;

            // Quick param validation.
            if (workGiver.def.priorityInType != num  && targetInfo.IsValid || pawn.Map == null)
            {
                LogHelper.DebugLogMessage($"Bailing on Borer Mining because of invalid conditions.", LogHelper.LogLevel.Warning);
                return ThinkResult.NoJob;
            }

            if (workGiver.MissingRequiredCapacity(pawn) == null && !workGiver.ShouldSkip(pawn))
            {
                LogHelper.DebugLogMessage($"Looking for a valid mining job for pawn {pawn.Name}.", LogHelper.LogLevel.Trace);

                try
                {
                    // Start by looking for a basic mining job that doesn't require a scan.
                    Job basicMining = workGiver.NonScanJob(pawn);
                    if (basicMining != null)
                    {
                        LogHelper.DebugLogMessage($"Found basic (non-scan) mining job; dispatching pawn {pawn.Name} to dig...", LogHelper.LogLevel.Trace);
                        return new ThinkResult(basicMining, this, new JobTag?(workGiver.def.tagToGive), false);
                    }

                    WorkGiver_Scanner scanner = workGiver as WorkGiver_Scanner;
                    if (scanner != null)
                    {
                        if (scanner.def.scanThings)
                        {
                            Predicate<Thing> predicate = (Thing t) => !t.IsForbidden(pawn) && scanner.HasJobOnThing(pawn, t, false);
                            IEnumerable<Thing> workThings = scanner.PotentialWorkThingsGlobal(pawn);
                            Thing thing;
                            if (scanner.Prioritized)
                            {
                                IEnumerable<Thing> workThings_Copy = workThings;
                                if (workThings_Copy == null)
                                {
                                    workThings_Copy = pawn.Map.listerThings.ThingsMatching(scanner.PotentialWorkThingRequest);
                                }
                                if (scanner.AllowUnreachable)
                                {
                                    IntVec3 position = pawn.Position;
                                    IEnumerable<Thing> searchSet = workThings_Copy;
                                    Predicate<Thing> validator = predicate;
                                    thing = GenClosest.ClosestThing_Global(position, searchSet, 99999f, validator, (Thing x) => scanner.GetPriority(pawn, x));
                                }
                                else
                                {
                                    IntVec3 position = pawn.Position;
                                    Map map = pawn.Map;
                                    IEnumerable<Thing> searchSet = workThings_Copy;
                                    PathEndMode pathEndMode = scanner.PathEndMode;
                                    TraverseParms traverseParams = TraverseParms.For(pawn, scanner.MaxPathDanger(pawn), TraverseMode.ByPawn, false);
                                    Predicate<Thing> validator = predicate;
                                    thing = GenClosest.ClosestThing_Global_Reachable(position, map, searchSet, pathEndMode, traverseParams, 9999f, validator, (Thing x) => scanner.GetPriority(pawn, x));
                                }
                            }

                            else if (scanner.AllowUnreachable)
                            {
                                IEnumerable<Thing> workThings_Copy2 = workThings;
                                if (workThings_Copy2 == null)
                                {
                                    workThings_Copy2 = pawn.Map.listerThings.ThingsMatching(scanner.PotentialWorkThingRequest);
                                }
                                IntVec3 position = pawn.Position;
                                IEnumerable<Thing> searchSet = workThings_Copy2;
                                Predicate<Thing> validator = predicate;
                                thing = GenClosest.ClosestThing_Global(position, searchSet, 99999f, validator, null);
                            }
                            else
                            {
                                IntVec3 position = pawn.Position;
                                Map map = pawn.Map;
                                ThingRequest potentialWorkThingRequest = scanner.PotentialWorkThingRequest;
                                PathEndMode pathEndMode = scanner.PathEndMode;
                                TraverseParms traverseParams = TraverseParms.For(pawn, scanner.MaxPathDanger(pawn), TraverseMode.ByPawn, false);
                                Predicate<Thing> validator = predicate;
                                bool forceGlobalSearch = workThings != null;
                                thing = GenClosest.ClosestThingReachable(position, map, potentialWorkThingRequest, pathEndMode, traverseParams, 9999f, validator, workThings, 0, scanner.MaxRegionsToScanBeforeGlobalSearch, forceGlobalSearch, RegionType.Set_Passable, false);
                            }
                            if (thing != null)
                            {
                                targetInfo = thing;
                                workGiver_Scanner = scanner;
                            }
                            if (scanner.def.scanCells)
                            {
                                IntVec3 position2 = pawn.Position;
                                float num2 = 99999f;
                                float num3 = -3.40282347E+38f;
                                bool prioritized = scanner.Prioritized;
                                bool allowUnreachable = scanner.AllowUnreachable;
                                Danger maxDanger = scanner.MaxPathDanger(pawn);
                                foreach (IntVec3 current in scanner.PotentialWorkCellsGlobal(pawn))
                                {
                                    bool flag = false;
                                    float num4 = (float)(current - position2).LengthHorizontalSquared;
                                    float num5 = 0f;
                                    if (prioritized)
                                    {
                                        if (!current.IsForbidden(pawn) && scanner.HasJobOnCell(pawn, current, false))
                                        {
                                            if (!allowUnreachable && !pawn.CanReach(current, scanner.PathEndMode, maxDanger, false, false, TraverseMode.ByPawn))
                                            {
                                                continue;
                                            }
                                            num5 = scanner.GetPriority(pawn, current);
                                            if (num5 > num3 || (num5 == num3 && num4 < num2))
                                            {
                                                flag = true;
                                            }
                                        }
                                    }
                                    else if (num4 < num2 && !current.IsForbidden(pawn) && scanner.HasJobOnCell(pawn, current, false))
                                    {
                                        if (!allowUnreachable && !pawn.CanReach(current, scanner.PathEndMode, maxDanger, false, false, TraverseMode.ByPawn))
                                        {
                                            continue;
                                        }
                                        flag = true;
                                    }
                                    if (flag)
                                    {
                                        targetInfo = new TargetInfo(current, pawn.Map, false);
                                        workGiver_Scanner = scanner;
                                        num2 = num4;
                                        num3 = num5;
                                    }
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    LogHelper.DebugLogMessage($"Caught exception in JobGiver for pawn {pawn.Name} in WorkGiver {workGiver.def.defName}: {ex.ToString()}", LogHelper.LogLevel.Error);
                }
                finally { }
                if (targetInfo.IsValid)
                {
                    Job scannedMiningJob;
                    if (targetInfo.HasThing)
                    {
                        LogHelper.DebugLogMessage($"Dispatching Borer to mine target Thing {targetInfo.Thing.def}...", LogHelper.LogLevel.Trace);
                        scannedMiningJob = workGiver_Scanner.JobOnThing(pawn, targetInfo.Thing, false);
                    }
                    else
                    {
                        LogHelper.DebugLogMessage($"Dispatching Borer to mine target Cell {targetInfo.Cell}...", LogHelper.LogLevel.Trace);
                        scannedMiningJob = workGiver_Scanner.JobOnCell(pawn, targetInfo.Cell, false);
                    }
                    if (scannedMiningJob != null)
                    {
                        return new ThinkResult(scannedMiningJob, this, new JobTag?(workGiver.def.tagToGive), false);
                    }
                    LogHelper.DebugLogMessage($"{workGiver_Scanner} provided target {targetInfo} but yielded no actual job for pawn {pawn.Name}. The CanGiveJob and JobOnX methods may not be synchronized.", LogHelper.LogLevel.Error);
                }
                num = workGiver.def.priorityInType;

            } else
            {
                LogHelper.DebugLogMessage($"Bailing on Borer Mining because pawn {pawn.Name} cannot use the WorkGiver. There may not be any valid mining jobs.", LogHelper.LogLevel.Info);
                return ThinkResult.NoJob;
            }

            return ThinkResult.NoJob;
        }
    }

}
