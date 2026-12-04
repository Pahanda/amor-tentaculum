using RimWorld;
using System.Collections.Generic;
using Verse;

namespace AmorTentaculum
{

    // This comes from the base game HediffCompProperties_RandomizeStageWithInterval, which is a bit TOO integrated with
    // pregnancy and doesn't work unless you're inheriting the Hediff_Labor class type, which we don't want to do.

    public class HediffCompProperties_StageRandomizer : HediffCompProperties
    {

        public IntRange stageDurationRange;
        public string notifyMessage;
        public HediffCompProperties_StageRandomizer()
        {
            compClass = typeof(HediffComp_StageRandomizer);
        }

        /*
        public override IEnumerable<string> ConfigErrors(HediffDef parentDef)
        {
            if (ticks <= 0)
            {
                yield return "ticks must be a positive value";
            }
        }
        */
    }

    public class HediffComp_StageRandomizer : HediffComp
    {

        protected HediffCompProperties_StageRandomizer Props => (HediffCompProperties_StageRandomizer)props;

        private int nextRandomizationTick;


        public void Randomize()
        {
            int curStageIndex = parent.CurStageIndex;
            parent.Severity = parent.def.stages.RandomElement().minSeverity;
            int curStageIndex2 = parent.CurStageIndex;
            if (curStageIndex != curStageIndex2 && !Props.notifyMessage.NullOrEmpty() && PawnUtility.ShouldSendNotificationAbout(parent.pawn))
            {
                Messages.Message(Props.notifyMessage.Formatted(parent.pawn.Named("PAWN"), parent.def.stages[curStageIndex].label, parent.def.stages[curStageIndex2].label), parent.pawn, MessageTypeDefOf.NeutralEvent);
            }
        }

        public override void CompPostMake()
        {
            SetNextRandomizationTick();
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            if (Find.TickManager.TicksGame >= nextRandomizationTick)
            {
                Randomize();
                SetNextRandomizationTick();
            }
        }

        public void SetNextRandomizationTick()
        {
            nextRandomizationTick = Find.TickManager.TicksGame + Props.stageDurationRange.RandomInRange;
        }

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Values.Look(ref nextRandomizationTick, "nextRandomizationTick", 0);
        }

        public override string CompDebugString()
        {
            return $"ticks until randomization: {nextRandomizationTick - Find.TickManager.TicksGame}";
        }

    }
}