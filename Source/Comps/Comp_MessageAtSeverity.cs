using RimWorld;
using System.Collections.Generic;
using Verse;

namespace AmorTentaculum
{

    public class HediffCompProperties_MessageAtSeverity : HediffCompProperties
    {

        public List<MessageSetConditional> messageConditionals = new List<MessageSetConditional>();

        public HediffCompProperties_MessageAtSeverity()
        {
            compClass = typeof(HediffComp_MessageAtSeverity);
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

    public class HediffComp_MessageAtSeverity : HediffComp
    {

        private List<bool> fired = new List<bool>();

        protected HediffCompProperties_MessageAtSeverity Props => (HediffCompProperties_MessageAtSeverity)props;

        public override void CompPostMake()
        {
            base.CompPostMake();
            if (Props.messageConditionals.Count == 0)
            {
                LogHelper.DebugLogMessage("HediffComp_MessageAtSeverity has no messageConditionals defined.", LogHelper.LogLevel.Error);
            }
            foreach (MessageSetConditional condition in Props.messageConditionals)
            {
                fired.Add(false);
            }
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            // Do we even care?
            if (PawnUtility.ShouldSendNotificationAbout(Pawn))
            {
                //  Check our conditionals.
                int i = 0;
                foreach (MessageSetConditional condition in Props.messageConditionals)
                {
                    float severity = parent.Severity;
                    bool hasFired = fired[i];
                    bool shouldRefire = condition.refire;

                    if (!hasFired || shouldRefire)
                    {
                        switch (condition.thresholdComparator)
                        {
                            case "gt":
                                if (severity > condition.threshold)
                                {
                                    FireMessage(i);
                                    fired[i] = true;
                                }
                                break;
                            case "lt":
                                if (severity < condition.threshold)
                                {
                                    FireMessage(i);
                                    fired[i] = true;
                                }
                                break;
                            default:
                                break;
                        }
                    }

                    i++;
                }
            }
        }

        private void FireMessage(int index)
        {
            MessageSetConditional condition = Props.messageConditionals[index];

            if (condition.messageType != null)
                Messages.Message(condition.message.Formatted(Pawn), Pawn, condition.messageType);
             
            if (condition.letterType != null)
                Find.LetterStack.ReceiveLetter(condition.letterLabel.Formatted(Pawn), GetLetterText(index), condition.letterType, Pawn);
        }

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Collections.Look(ref fired, "fired", LookMode.Value);
        }

        private TaggedString GetLetterText(int index)
        {
            return Props.messageConditionals[index].letterText.Formatted(Pawn);
        }

    }
}