using Verse;

namespace AmorTentaculum
{
    
    public class HediffSetConditional
    {
        public HediffDef hediff;
        public float severity = -1f;
        public List<HediffDef> hediffConditionals = new List<HediffDef>();
        public String hediffComparator;
        public List<String> genderConditionals = new List<String>();
        public String genderComparator;

    }

    public class HediffReapplySet
    {
        public HediffDef hediff;
        public float initialSeverity = -1f;
    }

    public class MessageSetConditional
    {
        public float threshold = -1f;
        public String thresholdComparator;
        public bool refire = false;
        public MessageTypeDef messageType;
        public LetterDef letterType;

        [MustTranslate]
        public string message;
        [MustTranslate]
        public string letterLabel;
        [MustTranslate]
        public string letterText;
    }
}
