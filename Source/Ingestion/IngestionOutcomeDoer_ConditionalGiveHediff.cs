using RimWorld;
using Verse;

namespace AmorTentaculum
{

    // Started life as a copy of the GiveHediff IngestionOutcomeDoer. Stripped out drug stuff (since this is for
    // other things) and bolted on a bunch of conditional logic to help determine what to do with an ingested
    // item based on what hediffs the pawn already has.
    //
    // Primarily intended for transformation eggs, but could certainly have other applications.
    public class IngestionOutcomeDoer_ConditionalGiveHediff : IngestionOutcomeDoer
    {
        public List<HediffSetConditional> conditionalSets;

        protected override void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
        {
            LogHelper.DebugLogMessage("Performing check for ingestion outcome conditional hediff.", LogHelper.LogLevel.Debug);
            foreach (HediffSetConditional conditionalSet in conditionalSets)
            {
                int hediffMatched = 0;
                int hediffMatches = conditionalSet.hediffConditionals.Count();
                int sexMatched = 0;
                int sexMatches = conditionalSet.genderConditionals.Count();

                // Check for sex matches.
                String pawnSex = rjw.GenderHelper.GetSex(pawn).ToString();
                foreach (String checkSex in conditionalSet.genderConditionals)
                {
                    if (checkSex == pawnSex)
                    {
                        sexMatched++;
                    }
                }

                bool sexBreakout = false;
                switch (conditionalSet.genderComparator)
                {
                    case "any":
                        if (sexMatched < 1)
                        {
                            sexBreakout = true;
                        }
                        break;
                    case "none":
                        if (sexMatched > 0)
                        {
                            sexBreakout = true;
                        }
                        break;
                    default:
                        break;
                }
                if (sexBreakout)
                {
                    LogHelper.DebugLogMessage("NOT applying conditional hediff to pawn (reason: tripped gender flags).", LogHelper.LogLevel.Trace);
                    continue;
                } else
                {
                }
                
                foreach (HediffDef checkHediff in conditionalSet.hediffConditionals)
                {
                    Hediff matchTest = pawn.health.hediffSet.GetFirstHediffOfDef(checkHediff);
                    if (matchTest != null)
                    {
                        hediffMatched++;
                    }
                }

                bool doApply = false;
                switch (conditionalSet.hediffComparator)
                {
                    case "all":
                        if (hediffMatched == hediffMatches)
                        {
                            doApply = true;
                        }
                        break;
                    case "none":
                        if (hediffMatched == 0)
                        {
                            doApply = true;
                        }
                        break;
                    case "atLeastOne":
                        if (hediffMatched >= 1)
                        {
                            doApply = true;
                        }
                        break;
                    case "atMostOne":
                        if (hediffMatched <= 1)
                        {
                            doApply = true;
                        }
                        break;
                    default:
                        break;
                }

                Hediff hediffToApply = HediffMaker.MakeHediff(conditionalSet.hediff, pawn);
                float effect = (!(conditionalSet.severity > 0f)) ? conditionalSet.hediff.initialSeverity : conditionalSet.severity;
                hediffToApply.Severity = effect;

                if (doApply)
                {
                    LogHelper.DebugLogMessage("Applying conditional hediff to pawn.", LogHelper.LogLevel.Trace);
                    pawn.health.AddHediff(hediffToApply);
                } else
                {
                    LogHelper.DebugLogMessage("NOT applying conditional hediff to pawn (reason: tripped hediff flags).", LogHelper.LogLevel.Trace);
                }

            }
            
        }

        public override IEnumerable<StatDrawEntry> SpecialDisplayStats(ThingDef parentDef)
        {
            if (!parentDef.IsDrug || !(chance >= 1f))
            {
                yield break;
            }
        }
    }
}
