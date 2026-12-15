using EBSGFramework;
using RimWorld;
using rjw;
using RJW_Genes;
using Verse;

namespace AmorTentaculum
{

    /*
    This is based off of a combination of VRE:Pigskin's Organ Regeneration comp and VPE's Protector's Regrow Limbs comp,
    as well as the vanilla (Anomaly) regen for Ghouls. It can handle several different types of regeneration and each part
    is configurable. It can also handle adding additional hediffs back once a part is restored as well as doing its best
    to guess a pawn's gender and adding RJW Genetically appropriate genitals.  Extremely versatile.

    It provides the following regeneration types:
      * Passive regeneration to existing wounds (including things like scars and the like).
      * Genital regeneration (makes best-guess attempt to determine which to re-add for the pawn).
      * Limb regeneration (includes entire skeletal system).
      * Organ regeneration (everything but the brain).
      * Permanent injury restoration (bad back, cataracts, dementia, etc.).

    All of these regen types have configurable intervals at which they tick as well as the healing power for each (except
    permanent injuries).

    Genital regenerations also have a special struct that allows the modder to add additional hediffs once the genitals 
    have been restored (at configurable severities).

    Organ regenerations have a similar struct (although organ hediffs can generally use `keepOnBodyPartRestoration` to work around this).

    Here is an example comp implementation attached to a hediff:

    <li Class="AmorTentaculum.HediffCompProperties_SelfRegeneration">

	  <passiveRegenInterval>20000~40000</passiveRegenInterval> <!-- 8 to 16 hours -->
	  <passiveRegenPower>0.1</passiveRegenPower>
	  <genitalsRegenInterval>20000~40000</genitalsRegenInterval> <!-- 8 to 16 hours -->
	  <genitalsRegenPower>0.2</genitalsRegenPower>
	  <limbRegenInterval>30000~60000</limbRegenInterval> <!-- 12 to 24 hours -->
	  <limbRegenPower>0.2</limbRegenPower>
	  <organRegenInterval>30000~60000</organRegenInterval> <!-- 12 to 24 hours -->
	  <organRegenPower>0.2</organRegenPower>
	  <permanentRegenInterval>900000~1800000</permanentRegenInterval> <!-- 15 to 30 days -->
				
	  <anusRestoredHediffSet>
		<li>
		  <hediff>TentacleLimbAnus</hediff>
		  <initialSeverity>1</initialSeverity>
		</li>
		<li>
		  <hediff>TentacleInfestedAnus</hediff>
		  <initialSeverity>0.5</initialSeverity>
		</li>
	  </anusRestoredHediffSet>

	  <genitalsRestoredHediffSet>
		<li>
		  <hediff>TentacleLimbVagina</hediff>
		  <initialSeverity>1</initialSeverity>
		</li>
		<li>
		  <hediff>AmorQueenSlimeProduction</hediff>
		  <initialSeverity>0.001</initialSeverity>
		</li>
		<li>
		  <hediff>TentacleInfestedVagina</hediff>
		  <initialSeverity>0.5</initialSeverity>
		</li>
	  </genitalsRestoredHediffSet>

	  <organReapplySets>
		<li>
		  <part>Stomach</part>
		  <reapplySet>
			<li>
			  <hediff>TentacleInfestedStomach</hediff>
			  <initialSeverity>0.5</initialSeverity>
			</li>
		  </reapplySet>
	    </li>
	  </organReapplySets>
				
	</li>


    */

    public class HediffCompProperties_SelfRegeneration : HediffCompProperties
    {

        public IntRange passiveRegenInterval = new IntRange(0, 0);
        public IntRange genitalsRegenInterval = new IntRange(0, 0);
        public IntRange limbRegenInterval = new IntRange(0, 0);
        public IntRange organRegenInterval = new IntRange(0, 0);
        public IntRange permanentRegenInterval = new IntRange(0, 0);
        public List<HediffReapplySet> chestRestoredHediffSet = new List<HediffReapplySet>();
        public List<HediffReapplySet> anusRestoredHediffSet = new List<HediffReapplySet>();
        public List<HediffReapplySet> genitalsRestoredHediffSet = new List<HediffReapplySet>();
        public List<OrganReapplySet> organReapplySets = new List<OrganReapplySet>();
        public List<BodyPartDef> additionalLimbParts = new List<BodyPartDef>();
        public List<BodyPartDef> additionalOrganParts = new List<BodyPartDef>();
        public float passiveRegenPower = 1f;
        public float organRegenPower = 1f;
        public float limbRegenPower = 1f;
        public float genitalsRegenPower = 1f;

        public HediffCompProperties_SelfRegeneration()
        {
            compClass = typeof(HediffComp_SelfRegeneration);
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

    public class HediffComp_SelfRegeneration : HediffComp
    {
        protected HediffCompProperties_SelfRegeneration Props => (HediffCompProperties_SelfRegeneration)props;
                
        private int timeUntilPassiveRegenTick = -1;
        private int timeUntilGenitalsRegenTick = -1;
        private int timeUntilLimbRegenTick = -1;
        private int timeUntilOrganRegenTick = -1;
        private int timeUntilPermanentRegenTick = -1;

        private bool isRestoringChest = false;
        private bool isRestoringAnus = false;
        private bool isRestoringGenitals = false;

        private BodyPartRecord restoringOrgan = new BodyPartRecord();
        enum RegenerationType
        {
            Passive,
            Genital,
            Limb,
            Organ,
            Permanent,
        }

        private List<BodyPartDef> baseLimbBPs = new List<BodyPartDef>() { 
            BodyPartDefOf.Arm, BodyPartDefOf.Hand, BodyPartDefOf.Leg, BodyPartDefOf.Shoulder,
            InternalDefOf.Clavicle, InternalDefOf.Sternum, InternalDefOf.Ribcage, InternalDefOf.Pelvis, InternalDefOf.Spine,
            InternalDefOf.Humerus, InternalDefOf.Radius, InternalDefOf.Finger, InternalDefOf.Femur, InternalDefOf.Tibia,
            InternalDefOf.Foot, InternalDefOf.Toe};

        private List<BodyPartDef> coreLimbBPs = new List<BodyPartDef>();

        private List<BodyPartDef> baseOrganBPs = new List<BodyPartDef>() { BodyPartDefOf.Lung, BodyPartDefOf.Eye,
            InternalDefOf.Stomach, InternalDefOf.Kidney, InternalDefOf.Liver, InternalDefOf.Ear, InternalDefOf.Nose,
            InternalDefOf.Jaw, InternalDefOf.Tongue, InternalDefOf.Heart};

        private List<BodyPartDef> coreOrganBPs = new List<BodyPartDef>();

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Values.Look<int>(ref this.timeUntilPassiveRegenTick, "timeUntilPassiveRegenTick", 0, false);
            Scribe_Values.Look<int>(ref this.timeUntilGenitalsRegenTick, "timeUntilGenitalsRegenTick", 0, false);
            Scribe_Values.Look<int>(ref this.timeUntilLimbRegenTick, "timeUntilLimbRegenTick", 0, false);
            Scribe_Values.Look<int>(ref this.timeUntilOrganRegenTick, "timeUntilOrganRegenTick", 0, false);
            Scribe_Values.Look<int>(ref this.timeUntilPermanentRegenTick, "timeUntilPermanentRegenTick", 0, false);
            // Only save this if we have to.
            if (restoringOrgan.def != null)
            {
                Scribe_BodyParts.Look(ref this.restoringOrgan, "restoringOrgan", new BodyPartRecord());
            }
        }

        public override void CompPostMake()
        {
            RebuildCoreBPs();
            SetAllHealingTicks();
        }

        private void RebuildCoreBPs()
        {
            coreLimbBPs = Enumerable.Union(baseLimbBPs, Props.additionalLimbParts).ToList();
            coreOrganBPs = Enumerable.Union(baseOrganBPs, Props.additionalOrganParts).ToList();
        }
        private void SetAllHealingTicks()
        {
            foreach (RegenerationType type in Enum.GetValues(typeof(RegenerationType)))
                SetNextHealingTicks(type);
        }

        private void SetNextHealingTicks(RegenerationType type)
        {
            IntRange zero = new IntRange(0, 0);
            if (type == RegenerationType.Passive)
            {
                timeUntilPassiveRegenTick = Props.passiveRegenInterval == zero ? -1 : Props.passiveRegenInterval.RandomInRange;
            }
            else if (type == RegenerationType.Genital)
            {
                timeUntilGenitalsRegenTick = Props.genitalsRegenInterval == zero ? -1 : Props.genitalsRegenInterval.RandomInRange;
            }
            else if (type == RegenerationType.Limb)
            {
                timeUntilLimbRegenTick = Props.limbRegenInterval == zero ? -1 : Props.limbRegenInterval.RandomInRange;
            }
            else if (type == RegenerationType.Organ)
            {
                timeUntilOrganRegenTick = Props.organRegenInterval == zero ? -1 : Props.organRegenInterval.RandomInRange;
            } else if (type == RegenerationType.Permanent)
            {
                timeUntilPermanentRegenTick = Props.permanentRegenInterval == zero ? -1 : Props.permanentRegenInterval.RandomInRange;
            }
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);

            // This is normal on first load; there's no need to persist this in save files. We have everything
            // we need to rebuild it (and it's already part of CompPostMake), so just fire it if we have to.
            if (coreLimbBPs.Count == 0 || coreOrganBPs.Count == 0)
                RebuildCoreBPs();

            Pawn pawn = parent.pawn;
            bool healedOnce = false;

            // Passive Healing
            if (timeUntilPassiveRegenTick != -1)
            {
                
                timeUntilPassiveRegenTick--;

                if (timeUntilPassiveRegenTick == 0)
                {
                    var injuredHediffs = pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>().ToList();
                    if (injuredHediffs.Any())
                    {
                        foreach (Hediff_Injury injury in injuredHediffs)
                        {
                            if (injury.def != RimWorld.HediffDefOf.Misc)
                            {
                                LogHelper.DebugLogMessage($"Passively healing {injury.def} for {Props.passiveRegenPower}...", LogHelper.LogLevel.Trace);
                                injury.Heal(Props.passiveRegenPower);
                                pawn.health.hediffSet.Notify_Regenerated(Props.passiveRegenPower);
                                healedOnce = true;
                                break;
                            }
                        }
                    }
                    SetNextHealingTicks(RegenerationType.Passive);
                }
            }
            
            // Genital Regeneration
            if (timeUntilGenitalsRegenTick != -1)
            {
                timeUntilGenitalsRegenTick--;

                if (timeUntilGenitalsRegenTick == 0)
                {
                    // Start by looking for regeneration-specific injuries to tick down.
                    var currentInjuries = pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>().Where(x => x.def == RimWorld.HediffDefOf.Misc && (x.sourceBodyPartGroup == InternalDefOf.GenitalsBPG || x.sourceBodyPartGroup == InternalDefOf.ChestBPG || x.sourceBodyPartGroup == InternalDefOf.GenitalsBPG)).ToList();
                    if (currentInjuries.Count > 0)
                    {
                        foreach (Hediff_Injury injury in currentInjuries)
                        {
                            float regenAmt = Math.Min(Props.limbRegenPower, injury.Severity);
                            injury.Heal(regenAmt);
                            LogHelper.DebugLogMessage($"Ticking genital regeneration injury {injury.def.defName} in part {injury.Part.def.defName} for {regenAmt}.", LogHelper.LogLevel.Trace);
                            pawn.health.hediffSet.Notify_Regenerated(regenAmt);

                            healedOnce = true;
                            // Only tick one regeneration at a time. This is for humans.
                            break;
                        }
                    }

                    // If we can restore a genital BPG, do so.
                    var nonMissingParts = pawn.health.hediffSet.GetNotMissingParts().ToList();
                    var missingParts = pawn.def.race.body.AllParts.Where(x => pawn.health.hediffSet.PartIsMissing(x)
                        && nonMissingParts.Contains(x.parent) && !pawn.health.hediffSet.AncestorHasDirectlyAddedParts(x) && (
                        x.IsInGroup(InternalDefOf.AnusBPG) || x.IsInGroup(InternalDefOf.ChestBPG) || x.IsInGroup(InternalDefOf.GenitalsBPG))).ToList();
                    if (missingParts.Any())
                    {
                        LogHelper.DebugLogMessage("Found " + missingParts.Count + " missing genital parts for pawn " + pawn.LabelShort, LogHelper.LogLevel.Trace);
                        // We're only restoring one (at random) at a time.
                        var missingPart = missingParts.RandomElement();

                        if (missingPart.IsInGroup(InternalDefOf.GenitalsBPG))
                        {
                            isRestoringGenitals = true;
                            LogHelper.DebugLogMessage("Restoring genitals for pawn " + pawn.LabelShort, LogHelper.LogLevel.Trace);
                        }
                        else if (missingPart.IsInGroup(InternalDefOf.AnusBPG))
                        {
                            isRestoringAnus = true;
                            LogHelper.DebugLogMessage("Restoring anus for pawn " + pawn.LabelShort, LogHelper.LogLevel.Trace);
                        }
                        else if (missingPart.IsInGroup(InternalDefOf.ChestBPG))
                        {
                            isRestoringChest = true;
                            LogHelper.DebugLogMessage("Restoring chest for pawn " + pawn.LabelShort, LogHelper.LogLevel.Trace);
                        }

                        pawn.health.RestorePart(missingPart);
                        Hediff regenHediff = pawn.health.AddHediff(RimWorld.HediffDefOf.Misc, missingPart);
                        float partHealth = pawn.health.hediffSet.GetPartHealth(missingPart);
                        regenHediff.Severity = Math.Max(partHealth - 1f, partHealth * 0.9f);
                        pawn.health.hediffSet.Notify_Regenerated(partHealth - regenHediff.Severity);
                        LogHelper.DebugLogMessage($"Restoring missing genital part {missingPart.def.defName} for {partHealth - regenHediff.Severity}.", LogHelper.LogLevel.Debug);
                        healedOnce = true;
                    } 
                    else
                    {
                        // No genital BPGs to restore, but have we already done one?
                        if (isRestoringChest)
                        {
                            var chestRestorationHediffs = pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>().Where(x => x.def == RimWorld.HediffDefOf.Misc && x.Part.IsInGroup(InternalDefOf.ChestBPG)).ToList();

                            if (chestRestorationHediffs.Count() < 1)
                            {
                                BodyPartRecord chestBPR = Genital_Helper.get_breastsBPR(pawn);
                                HediffDef breasts = GenitaliaUtility.GetBreastsForGene(GenitaliaUtility.GetGenitaliaTypeGeneForPawn(pawn));
                                Hediff newBreasts = HediffMaker.MakeHediff(breasts, pawn, chestBPR);
                                pawn.health.AddHediff(newBreasts);
                                LogHelper.DebugLogMessage("Restoring genetic breasts for pawn " + pawn.LabelShort, LogHelper.LogLevel.Debug);

                                if (Props.chestRestoredHediffSet.Count() > 0) {
                                    foreach (HediffReapplySet reapply in Props.chestRestoredHediffSet)
                                    {
                                        Hediff newHediff = HediffMaker.MakeHediff(reapply.hediff, pawn, chestBPR);
                                        newHediff.Severity = reapply.initialSeverity;
                                        LogHelper.DebugLogMessage("Creating hediff " + newHediff.def.defName + " with initial severity " + newHediff.Severity, LogHelper.LogLevel.Debug);
                                        pawn.health.AddHediff(newHediff);

                                    }
                                }
                                healedOnce = true;
                                isRestoringChest = false;
                            }
                        }

                        if (isRestoringAnus)
                        {
                            var anusRestorationHediffs = pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>().Where(x => x.def == RimWorld.HediffDefOf.Misc && x.Part.IsInGroup(InternalDefOf.AnusBPG)).ToList();

                            if (anusRestorationHediffs.Count() < 1)
                            {
                                BodyPartRecord anusBPR = Genital_Helper.get_anusBPR(pawn);
                                HediffDef anus = GenitaliaUtility.GetAnusForGene(GenitaliaUtility.GetGenitaliaTypeGeneForPawn(pawn));
                                Hediff newAnus = HediffMaker.MakeHediff(anus, pawn, anusBPR);
                                pawn.health.AddHediff(newAnus);
                                LogHelper.DebugLogMessage("Restoring genetic anus for pawn " + pawn.LabelShort, LogHelper.LogLevel.Debug);

                                if (Props.anusRestoredHediffSet.Count() > 0)
                                {
                                    foreach (HediffReapplySet reapply in Props.anusRestoredHediffSet)
                                    {
                                        Hediff newHediff = HediffMaker.MakeHediff(reapply.hediff, pawn, anusBPR);
                                        newHediff.Severity = reapply.initialSeverity;
                                        LogHelper.DebugLogMessage("Creating hediff " + newHediff.def.defName + " with initial severity " + newHediff.Severity, LogHelper.LogLevel.Debug);
                                        pawn.health.AddHediff(newHediff);

                                    }
                                }
                                healedOnce = true;
                                isRestoringAnus = false;
                            }
                        }

                        if (isRestoringGenitals)
                        {
                            var genitalsRestorationHediffs = pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>().Where(x => x.def == RimWorld.HediffDefOf.Misc && x.Part.IsInGroup(InternalDefOf.GenitalsBPG)).ToList();

                            if (genitalsRestorationHediffs.Count() < 1)
                            {
                                BodyPartRecord genitalsBPR = Genital_Helper.get_genitalsBPR(pawn);

                                // Because RJW's gender detection depends on the presence of the body parts - and they very explicitly
                                // DO NOT EXIST at this point - we're going to have to guess, based on the vanilla gender.
                                Gender pawnGender = pawn.gender;
                                HediffDef genitals = new HediffDef();

                                // We'll start by grabbing racial versions from the RJW Genes utility. If there aren't any set, it will
                                // return generic ones - which is just fine.
                                if (pawnGender == Gender.Male)
                                {
                                    genitals = GenitaliaUtility.GetPenisForGene(GenitaliaUtility.GetGenitaliaTypeGeneForPawn(pawn));
                                } else if (pawnGender == Gender.Female)
                                {
                                    genitals = GenitaliaUtility.GetVaginaForGene(GenitaliaUtility.GetGenitaliaTypeGeneForPawn(pawn));
                                } else
                                {
                                    LogHelper.DebugLogMessage("Unable to find gender for pawn " + pawn.LabelShort + "! Genital restoration will not be possible.", LogHelper.LogLevel.Warning);
                                }

                                if (genitals.defName != null)
                                {
                                    Hediff newGenitals = HediffMaker.MakeHediff(genitals, pawn, genitalsBPR);
                                    pawn.health.AddHediff(newGenitals);
                                    LogHelper.DebugLogMessage("Restoring genetic genitals (" + genitals.defName + ") for pawn " + pawn.LabelShort, LogHelper.LogLevel.Debug);

                                    if (Props.genitalsRestoredHediffSet.Count() > 0)
                                    {
                                        foreach (HediffReapplySet reapply in Props.genitalsRestoredHediffSet)
                                        {
                                            Hediff newHediff = HediffMaker.MakeHediff(reapply.hediff, pawn, genitalsBPR);
                                            newHediff.Severity = reapply.initialSeverity;
                                            LogHelper.DebugLogMessage("Creating hediff " + newHediff.def.defName + " with initial severity " + newHediff.Severity, LogHelper.LogLevel.Debug);
                                            pawn.health.AddHediff(newHediff);
                                        }
                                    }
                                    healedOnce = true;
                                    isRestoringGenitals = false;
                                }
                            }
                        }
                    }
                    SetNextHealingTicks(RegenerationType.Genital);
                }

            }

            // Limb Regeneration
            if (timeUntilLimbRegenTick != -1)
            {
                timeUntilLimbRegenTick--;

                if (timeUntilLimbRegenTick == 0)
                {
                    // Start by looking for regeneration-specific injuries to tick down.
                    var currentInjuries = pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>().Where(x => x.def == RimWorld.HediffDefOf.Misc && coreLimbBPs.Contains(x.Part.def)).ToList();
                    if (currentInjuries.Count > 0)
                    {
                        foreach (Hediff_Injury injury in currentInjuries)
                        {
                            float regenAmt = Math.Min(Props.limbRegenPower, injury.Severity);
                            injury.Heal(regenAmt);
                            LogHelper.DebugLogMessage($"Ticking limb regeneration injury {injury.def.defName} in part {injury.Part.def.defName} for {regenAmt}.", LogHelper.LogLevel.Trace);
                            pawn.health.hediffSet.Notify_Regenerated(regenAmt);

                            healedOnce = true;
                            // Only tick one regeneration at a time. This is for humans.
                            break;
                        }
                    }
                    else
                    {
                        // If there's nothing to regenerate, look for missing body parts and filter to limb-specific ones.
                        var currentMissingParts = pawn.health.hediffSet.hediffs.OfType<Hediff_MissingPart>().Where(x => x.def != RimWorld.HediffDefOf.Misc && coreLimbBPs.Contains(x.Part.def)).ToList();
                        if (currentMissingParts.Count > 0)
                        {
                            Hediff_MissingPart missingPart = currentMissingParts.RandomElement();
                            // Make sure there are no missing parent parts.
                            int i = 0;
                            while (pawn.health.hediffSet.GetFirstHediffMatchingPart<Hediff_MissingPart>(missingPart.Part.parent) != null ||
                                pawn.health.hediffSet.GetFirstHediffMatchingPart<Hediff_AddedPart>(missingPart.Part.parent) != null)
                            {
                                // Get a new one?
                                missingPart = currentMissingParts.RandomElement();
                                i++;
                                if (i > currentMissingParts.Count)
                                {
                                    LogHelper.DebugLogMessage($"Unable to find random non-orphaned limb after {i} tries. Bionic replacement?", LogHelper.LogLevel.Info);
                                    break;
                                }
                            }

                            // Only if we actually found a valid one (this handles bionics).
                            if (i <= currentMissingParts.Count)
                            {

                                BodyPartRecord part = missingPart.Part;
                                pawn.health.RemoveHediff(missingPart);
                                Hediff regenHediff = pawn.health.AddHediff(RimWorld.HediffDefOf.Misc, part);
                                float partHealth = pawn.health.hediffSet.GetPartHealth(part);
                                regenHediff.Severity = Math.Max(partHealth - 1f, partHealth * 0.9f);
                                pawn.health.hediffSet.Notify_Regenerated(partHealth - regenHediff.Severity);
                                LogHelper.DebugLogMessage($"Restoring missing limb {missingPart.def.defName} in part {missingPart.Part.def.defName} for {partHealth - regenHediff.Severity}.", LogHelper.LogLevel.Debug);

                                healedOnce = true;
                            }
                        }
                    }
                    SetNextHealingTicks(RegenerationType.Limb);
                }
            }

            // Organ Regeneration
            if (timeUntilOrganRegenTick != -1)
            {
                timeUntilOrganRegenTick--;

                if (timeUntilOrganRegenTick == 0)
                {
                    // Start by looking for regeneration-specific injuries to tick down.
                    var currentInjuries = pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>().Where(x => x.def == RimWorld.HediffDefOf.Misc && coreOrganBPs.Contains(x.Part.def)).ToList();

                    if (currentInjuries.Count > 0)
                    {
                        foreach (Hediff_Injury injury in currentInjuries)
                        {
                            float regenAmt = Math.Min(Props.organRegenPower, injury.Severity);
                            injury.Heal(regenAmt);
                            LogHelper.DebugLogMessage($"Ticking organ regeneration injury {injury.def.defName} in part {injury.Part.def.defName} for {regenAmt}.", LogHelper.LogLevel.Trace);
                            pawn.health.hediffSet.Notify_Regenerated(regenAmt);

                            healedOnce = true;
                            // Only tick one regeneration at a time. This is for humans.
                            break;
                        }
                    }
                    else
                    {
                        // If there's nothing to regenerate, look for missing organs (that aren't regenerating) and filter to organ-specific ones.
                        var currentMissingParts = pawn.health.hediffSet.hediffs.OfType<Hediff_MissingPart>().Where(x => x.def != RimWorld.HediffDefOf.Misc && coreOrganBPs.Contains(x.Part.def)).ToList();

                        if (currentMissingParts.Count > 0)
                        {
                            Hediff_MissingPart missingPart = currentMissingParts.RandomElement();
                            // Make sure there are no missing parent parts.
                            int i = 0;
                            while (pawn.health.hediffSet.GetFirstHediffMatchingPart<Hediff_MissingPart>(missingPart.Part.parent) != null ||
                                pawn.health.hediffSet.GetFirstHediffMatchingPart<Hediff_AddedPart>(missingPart.Part.parent) != null)
                            {
                                // Get a new one?
                                missingPart = currentMissingParts.RandomElement();
                                i++;
                                if (i > currentMissingParts.Count)
                                {
                                    LogHelper.DebugLogMessage($"Unable to find random non-orphaned organ after {i} tries.", LogHelper.LogLevel.Warning);
                                    break;
                                }
                            }

                            BodyPartRecord part = missingPart.Part;
                            pawn.health.RemoveHediff(missingPart);
                            Hediff regenHediff = pawn.health.AddHediff(RimWorld.HediffDefOf.Misc, part);
                            float partHealth = pawn.health.hediffSet.GetPartHealth(part);
                            regenHediff.Severity = Math.Max(partHealth - 1f, partHealth * 0.9f);
                            pawn.health.hediffSet.Notify_Regenerated(partHealth - regenHediff.Severity);
                            LogHelper.DebugLogMessage($"Restoring missing organ {missingPart.def.defName} in part {missingPart.Part.def.defName} for {partHealth - regenHediff.Severity}.", LogHelper.LogLevel.Debug);

                            restoringOrgan = part;
                            healedOnce = true;
                        }
                        else
                        {
                            // No organs to restore, but have we already finished one?
                            if (restoringOrgan.def != null)
                            {
                                LogHelper.DebugLogMessage($"Caught that {restoringOrgan.def.defName} has been restored. Checking for organ hediff reapplies.", LogHelper.LogLevel.Trace);
                                foreach (OrganReapplySet organ in Props.organReapplySets)
                                {
                                    // And if we have, do we have some aditional hediffs to restore?
                                    if (restoringOrgan.def == organ.part)
                                    {
                                        foreach (HediffReapplySet reapply in organ.reapplySet)
                                        {
                                            // Only reapply if the pawn doesn't already have the hediff (some organ hediffs persist).
                                            if (!pawn.HasHediff(reapply.hediff)) 
                                            {
                                                Hediff newHediff = HediffMaker.MakeHediff(reapply.hediff, pawn, restoringOrgan);
                                                newHediff.Severity = reapply.initialSeverity;
                                                LogHelper.DebugLogMessage("Creating hediff " + newHediff.def.defName + " with initial severity " + newHediff.Severity, LogHelper.LogLevel.Debug);
                                                pawn.health.AddHediff(newHediff); 
                                            } else
                                            {
                                                LogHelper.DebugLogMessage("Skipping reapply hediff " + reapply.hediff.defName + " as the pawn already has it.", LogHelper.LogLevel.Trace);
                                            }
                                        }
                                    }
                                    healedOnce = true;
                                    restoringOrgan = new BodyPartRecord();
                                }
                            }
                        }
                    }
                    SetNextHealingTicks(RegenerationType.Organ);
                }
            }

            // Permanent Wounds
            if (timeUntilPermanentRegenTick != -1)
            {
                timeUntilPermanentRegenTick--;

                if (timeUntilPermanentRegenTick == 0)
                {
                    // Essentially duplicates healer mech serum (which has some priorities).
                    // TODO: The underlying code has the ability to exclude certain conditions. We may need to 
                    // make use of that if our code accidentally heals things it shouldn't be.
                    if (HealthUtility.TryGetWorstHealthCondition(pawn, out var _, out var _))
                    {
                        TaggedString taggedString = HealthUtility.FixWorstHealthCondition(pawn);
                        if (PawnUtility.ShouldSendNotificationAbout(pawn))
                        {
                            LogHelper.DebugLogMessage("Cured worst health condition.", LogHelper.LogLevel.Trace);
                            Messages.Message(taggedString, pawn, MessageTypeDefOf.PositiveEvent);
                        }
                        healedOnce = true;
                    }
                    SetNextHealingTicks(RegenerationType.Permanent);
                }
            }
                    
            if (healedOnce)
            {
                FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.HealingCross);
            }
        }
    }
}