using EBSGFramework;
using LudeonTK;
using RimWorld;
using rjw;
using RJW_Genes;
using Verse;

namespace AmorTentaculum
{

    // This is based off of a combination of VRE:Pigskin's Organ Regeneration comp and VPE's Protector's Regrow Limbs comp,
    // as well as the vanilla (Anomaly) regen for Ghouls. It can handle several different types of regeneration and each part
    // is configurable. It can also handle adding additional hediffs back once a part is restored as well as doing its best
    // to guess a pawn's gender and adding RJW Genetically appropriate genitals.  Extremely versatile.
    public class HediffCompProperties_SelfRegeneration : HediffCompProperties
    {

        public IntRange passiveRegenInterval = new IntRange(0, 0);
        public IntRange genitalsRegenInterval = new IntRange(0, 0);
        public IntRange limbRegenInterval = new IntRange(0, 0);
        public IntRange organRegenInterval = new IntRange(0, 0);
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

        public static List<BodyPartDef> validParts = new List<BodyPartDef>(); // { InternalDefOf.Brain, InternalDefOf.Liver , InternalDefOf.Kidney,InternalDefOf.Lung,InternalDefOf.Heart,InternalDefOf.Stomach};

        private int timeUntilPassiveRegenTick = -1;
        private int timeUntilGenitalsRegenTick = -1;
        private int timeUntilLimbRegenTick = -1;
        private int timeUntilOrganRegenTick = -1;

        private bool isRestoringChest = false;
        private bool isRestoringAnus = false;
        private bool isRestoringGenitals = false;

        private BodyPartRecord restoringOrgan = new BodyPartRecord();
        enum RegenerationType
        {
            Passive,
            Genital,
            Limb,
            Organ
        }

        private List<BodyPartDef> coreLimbBPs = new List<BodyPartDef>() { 
            BodyPartDefOf.Arm, BodyPartDefOf.Hand, BodyPartDefOf.Leg, BodyPartDefOf.Shoulder,
            InternalDefOf.Clavicle, InternalDefOf.Sternum, InternalDefOf.Ribcage, InternalDefOf.Pelvis, InternalDefOf.Spine,
            InternalDefOf.Humerus, InternalDefOf.Radius, InternalDefOf.Finger, InternalDefOf.Femur, InternalDefOf.Tibia,
            InternalDefOf.Foot, InternalDefOf.Toe};

        private List<BodyPartDef> coreOrganBPs = new List<BodyPartDef>() { BodyPartDefOf.Lung, BodyPartDefOf.Eye,
            InternalDefOf.Stomach, InternalDefOf.Kidney, InternalDefOf.Liver, InternalDefOf.Ear, InternalDefOf.Nose,
            InternalDefOf.Jaw, InternalDefOf.Tongue, InternalDefOf.Heart};

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Values.Look<int>(ref this.timeUntilPassiveRegenTick, "timeUntilPassiveRegenTick", 0, false);
            Scribe_Values.Look<int>(ref this.timeUntilGenitalsRegenTick, "timeUntilGenitalsRegenTick", 0, false);
            Scribe_Values.Look<int>(ref this.timeUntilLimbRegenTick, "timeUntilLimbRegenTick", 0, false);
            Scribe_Values.Look<int>(ref this.timeUntilOrganRegenTick, "timeUntilOrganRegenTick", 0, false);
        }

        public override void CompPostMake()
        {
            coreLimbBPs.AddRange(Props.additionalLimbParts);
            coreOrganBPs.AddRange(Props.additionalOrganParts);
            SetAllHealingTicks();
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
            }
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);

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
                                LogHelper.DebugLogMessage($"Passively healing {injury.def} for {Props.passiveRegenPower}...", "debug");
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
                    
                    var nonMissingParts = pawn.health.hediffSet.GetNotMissingParts().ToList();
                    var missingParts = pawn.def.race.body.AllParts.Where(x => pawn.health.hediffSet.PartIsMissing(x)
                        && nonMissingParts.Contains(x.parent) && !pawn.health.hediffSet.AncestorHasDirectlyAddedParts(x) && (
                        x.IsInGroup(InternalDefOf.AnusBPG) || x.IsInGroup(InternalDefOf.ChestBPG) || x.IsInGroup(InternalDefOf.GenitalsBPG))).ToList();
                    
                    // If we can restore a genital BPG, do so.
                    if (missingParts.Any())
                    {
                        LogHelper.DebugLogMessage("Found " + missingParts.Count + " missing genital parts for pawn " + pawn.LabelShort, "debug");
                        var missingPart = missingParts.RandomElement();

                        if (missingPart.IsInGroup(InternalDefOf.GenitalsBPG))
                        {
                            isRestoringGenitals = true;
                            LogHelper.DebugLogMessage("Restoring genitals for pawn " + pawn.LabelShort, "debug");
                        }
                        else if (missingPart.IsInGroup(InternalDefOf.AnusBPG))
                        {
                            isRestoringAnus = true;
                            LogHelper.DebugLogMessage("Restoring anus for pawn " + pawn.LabelShort, "debug");
                        }
                        else if (missingPart.IsInGroup(InternalDefOf.ChestBPG))
                        {
                            isRestoringChest = true;
                            LogHelper.DebugLogMessage("Restoring chest for pawn " + pawn.LabelShort, "debug");
                        }

                        var currentMissingHediffs = pawn.health.hediffSet.hediffs.OfType<Hediff_MissingPart>().ToList();
                        pawn.health.RestorePart(missingPart);
                        var currentMissingHediffs2 = pawn.health.hediffSet.hediffs.OfType<Hediff_MissingPart>().ToList();
                        var removedMissingPartHediff = currentMissingHediffs.Where(x => !currentMissingHediffs2.Contains(x));
                        foreach (var missingPartHediff in removedMissingPartHediff)
                        {
                            Hediff regenHediff = pawn.health.AddHediff(RimWorld.HediffDefOf.Misc, missingPartHediff.Part);
                            float partHealth = pawn.health.hediffSet.GetPartHealth(missingPartHediff.Part);
                            regenHediff.Severity = Math.Max(partHealth - 1f, partHealth * 0.9f);
                            pawn.health.hediffSet.Notify_Regenerated(partHealth - regenHediff.Severity);
                            LogHelper.DebugLogMessage($"Restoring missing genitals {missingPart.def.defName} for {partHealth - regenHediff.Severity}.", "debug");
                        }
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
                                LogHelper.DebugLogMessage("Restoring genetic breasts for pawn " + pawn.LabelShort, "debug");

                                if (Props.chestRestoredHediffSet.Count() > 0) {
                                    foreach (HediffReapplySet reapply in Props.chestRestoredHediffSet)
                                    {
                                        Hediff newHediff = HediffMaker.MakeHediff(reapply.hediff, pawn, chestBPR);
                                        newHediff.Severity = reapply.initialSeverity;
                                        LogHelper.DebugLogMessage("Creating hediff " + newHediff.Label + " with initial severity " + newHediff.Severity, "debug");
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
                                LogHelper.DebugLogMessage("Restoring genetic anus for pawn " + pawn.LabelShort, "debug");

                                if (Props.anusRestoredHediffSet.Count() > 0)
                                {
                                    foreach (HediffReapplySet reapply in Props.anusRestoredHediffSet)
                                    {
                                        Hediff newHediff = HediffMaker.MakeHediff(reapply.hediff, pawn, anusBPR);
                                        newHediff.Severity = reapply.initialSeverity;
                                        LogHelper.DebugLogMessage("Creating hediff " + newHediff.Label + " with initial severity " + newHediff.Severity, "debug");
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
                                    LogHelper.DebugLogMessage("Unable to find gender for pawn " + pawn.LabelShort + "! Genital restoration will not be possible.");
                                }

                                if (genitals.defName != null)
                                {
                                    Hediff newGenitals = HediffMaker.MakeHediff(genitals, pawn, genitalsBPR);
                                    pawn.health.AddHediff(newGenitals);
                                    LogHelper.DebugLogMessage("Restoring genetic genitals (" + genitals.defName + ") for pawn " + pawn.LabelShort, "debug");

                                    if (Props.genitalsRestoredHediffSet.Count() > 0)
                                    {
                                        foreach (HediffReapplySet reapply in Props.genitalsRestoredHediffSet)
                                        {
                                            Hediff newHediff = HediffMaker.MakeHediff(reapply.hediff, pawn, genitalsBPR);
                                            newHediff.Severity = reapply.initialSeverity;
                                            LogHelper.DebugLogMessage("Creating hediff " + newHediff.def.defName + " with initial severity " + newHediff.Severity, "debug");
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
                    var currentInjuries = pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>().ToList();
                    if (currentInjuries.Count > 0)
                    {
                        foreach (Hediff_Injury injury in currentInjuries)
                        {
                            if (injury.def == RimWorld.HediffDefOf.Misc)
                            {
                                if (coreLimbBPs.Contains(injury.Part.def))
                                {
                                    float regenAmt = Math.Min(Props.limbRegenPower, injury.Severity);
                                    injury.Heal(regenAmt);
                                    LogHelper.DebugLogMessage($"Healing limb regeneration injury {injury.def.defName} in part {injury.Part.def.defName} for {regenAmt}.", "debug");
                                    pawn.health.hediffSet.Notify_Regenerated(regenAmt);

                                    healedOnce = true;
                                    // Only tick one regeneration at a time. This is for humans.
                                    break;
                                }
                            }
                        }
                    }
                    else
                    {
                        // If there's nothing to regenerate, look for missing body parts and filter to limb-specific ones.
                        var currentMissingParts = pawn.health.hediffSet.hediffs.OfType<Hediff_MissingPart>().ToList();
                        if (currentMissingParts.Count > 0)
                        {
                            foreach (Hediff_MissingPart missingPart in currentMissingParts)
                            {
                                if (coreLimbBPs.Contains(missingPart.Part.def))
                                {
                                    // Make sure there are no missing parent parts.
                                    if (pawn.health.hediffSet.GetFirstHediffMatchingPart<Hediff_MissingPart>(missingPart.Part.parent) == null &&
                                        pawn.health.hediffSet.GetFirstHediffMatchingPart<Hediff_AddedPart>(missingPart.Part.parent) == null)
                                    {
                                        BodyPartRecord part = missingPart.Part;
                                        pawn.health.RemoveHediff(missingPart);
                                        Hediff regenHediff = pawn.health.AddHediff(RimWorld.HediffDefOf.Misc, part);
                                        float partHealth = pawn.health.hediffSet.GetPartHealth(part);
                                        regenHediff.Severity = Math.Max(partHealth - 1f, partHealth * 0.9f);
                                        pawn.health.hediffSet.Notify_Regenerated(partHealth - regenHediff.Severity);
                                        LogHelper.DebugLogMessage($"Restoring missing limb {missingPart.def.defName} in part {missingPart.Part.def.defName} for {partHealth - regenHediff.Severity}.", "debug");

                                        healedOnce = true;
                                        // Only restore one limb at a time. This isn't for ghouls...
                                        break;
                                    }
                                }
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
                    var currentInjuries = pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>().ToList();
                    if (currentInjuries.Count > 0)
                    {
                        foreach (Hediff_Injury injury in currentInjuries)
                        {
                            if (injury.def == RimWorld.HediffDefOf.Misc)
                            {
                                if (coreOrganBPs.Contains(injury.Part.def))
                                {
                                    float regenAmt = Math.Min(Props.organRegenPower, injury.Severity);
                                    injury.Heal(regenAmt);
                                    LogHelper.DebugLogMessage($"Healing organ regeneration injury {injury.def.defName} in part {injury.Part.def.defName} for {regenAmt}.", "debug");
                                    pawn.health.hediffSet.Notify_Regenerated(regenAmt);

                                    healedOnce = true;
                                    // Only tick one regeneration at a time. This is for humans.
                                    break;
                                }
                            }
                        }
                    }
                    else
                    {
                        // If there's nothing to regenerate, look for missing body parts and filter to limb-specific ones.
                        var currentMissingParts = pawn.health.hediffSet.hediffs.OfType<Hediff_MissingPart>().ToList();
                        if (currentMissingParts.Count > 0)
                        {
                            foreach (Hediff_MissingPart missingPart in currentMissingParts)
                            {
                                if (coreOrganBPs.Contains(missingPart.Part.def))
                                {
                                    // Make sure there are no missing parent parts.
                                    if (pawn.health.hediffSet.GetFirstHediffMatchingPart<Hediff_MissingPart>(missingPart.Part.parent) == null &&
                                        pawn.health.hediffSet.GetFirstHediffMatchingPart<Hediff_AddedPart>(missingPart.Part.parent) == null)
                                    {
                                        BodyPartRecord part = missingPart.Part;
                                        pawn.health.RemoveHediff(missingPart);
                                        Hediff regenHediff = pawn.health.AddHediff(RimWorld.HediffDefOf.Misc, part);
                                        float partHealth = pawn.health.hediffSet.GetPartHealth(part);
                                        regenHediff.Severity = Math.Max(partHealth - 1f, partHealth * 0.9f);
                                        pawn.health.hediffSet.Notify_Regenerated(partHealth - regenHediff.Severity);
                                        LogHelper.DebugLogMessage($"Restoring missing organ {missingPart.def.defName} in part {missingPart.Part.def.defName} for {partHealth - regenHediff.Severity}.", "debug");

                                        restoringOrgan = part;

                                        healedOnce = true;
                                        // Only restore one organ at a time. This isn't for ghouls...
                                        break;
                                    }
                                }
                            }
                        }
                        else
                        {
                            // No organs to restore, but have we already finished one?
                            if (restoringOrgan.def != null)
                            {
                                foreach (OrganReapplySet organ in Props.organReapplySets)
                                {
                                    // And if we have, do we have some aditional hediffs to restore?
                                    if (restoringOrgan.def == organ.part)
                                    {
                                        foreach (HediffReapplySet reapply in organ.reapplySet)
                                        {

                                            Hediff regenHediff = pawn.health.AddHediff(RimWorld.HediffDefOf.Misc, restoringOrgan);
                                            Hediff newHediff = HediffMaker.MakeHediff(reapply.hediff, pawn, restoringOrgan);
                                            newHediff.Severity = reapply.initialSeverity;
                                            LogHelper.DebugLogMessage("Creating hediff " + newHediff.Label + " with initial severity " + newHediff.Severity, "debug");
                                            pawn.health.AddHediff(newHediff);
                                        }
                                    }
                                    healedOnce = true;
                                    restoringOrgan = new BodyPartRecord();
                                }
                            }
                        }
                        SetNextHealingTicks(RegenerationType.Genital);
                    }

                }

                // Permanent Wounds
                // HediffComp_HealPermanentWounds.TryHealRandomPermanentWound(pawn, LabelCap);

                if (healedOnce)
                {
                    FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.HealingCross);
                }
            }
            /*
            if (Find.TickManager.TicksGame % GenDate.TicksPerHour == 0)
            {
                var injuredHediffs = pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>().ToList();
                LogHelper.DebugLogMessage("Found " + injuredHediffs.Count + " injuries for pawn " + pawn.LabelShort, "debug");
                if (injuredHediffs.Any())
                {
                    injuredHediffs.RandomElement().Heal(Props.healAmount);
                    healedOnce = true;
                }
                else
                {
                    var nonMissingParts = pawn.health.hediffSet.GetNotMissingParts().ToList();
                    var missingParts = pawn.def.race.body.AllParts.Where(x => pawn.health.hediffSet.PartIsMissing(x)
                        && nonMissingParts.Contains(x.parent) && !pawn.health.hediffSet.AncestorHasDirectlyAddedParts(x)).ToList();
                    LogHelper.DebugLogMessage("Found " + missingParts.Count + " missing parts for pawn " + pawn.LabelShort, "debug");
                    if (missingParts.Any())
                    {
                        var missingPart = missingParts.RandomElement();
                        var currentMissingHediffs = pawn.health.hediffSet.hediffs.OfType<Hediff_MissingPart>().ToList();
                        pawn.health.RestorePart(missingPart);
                        var currentMissingHediffs2 = pawn.health.hediffSet.hediffs.OfType<Hediff_MissingPart>().ToList();
                        var removedMissingPartHediff = currentMissingHediffs.Where(x => !currentMissingHediffs2.Contains(x));
                        foreach (var missingPartHediff in removedMissingPartHediff)
                        {
                            var regeneratingHediff = HediffMaker.MakeHediff(InternalDefOf.RegeneratingGenitals, pawn, missingPartHediff.Part);
                            regeneratingHediff.Severity = missingPartHediff.Part.def.GetMaxHealth(pawn) - 1;
                            pawn.health.AddHediff(regeneratingHediff);
                        }
                        healedOnce = true;
                    }
                }
                if (healedOnce)
                {
                    FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.HealingCross);
                }
            }

            if (tickCounter >= rate)
            {


                if (pawn.health != null)
                {
                    List<Hediff_Injury> injuries = GetInjuries(pawn);

                    if (injuries.Count > 0)
                    {


                        Hediff_Injury injury = injuries.RandomElement();
                        injury.Severity = injury.Severity - Props.healAmount;


                    }
                    else
                    {
                        BodyPartRecord bodyPartRecord = FindFirstMissingBodyPart(pawn);
                        if (bodyPartRecord != null)
                        {

                            pawn.health.RestorePart(bodyPartRecord);
                            int num = (int)pawn.health.hediffSet.GetPartHealth(bodyPartRecord) - 1;
                            DamageInfo damageInfo = new DamageInfo(DamageDefOf.Cut, (float)num, 999f, -1f, null, bodyPartRecord, null, DamageInfo.SourceCategory.ThingOrUnknown, null, true, true);
                            damageInfo.SetAllowDamagePropagation(false);
                            pawn.TakeDamage(damageInfo);



                        }

                    }
                }
                rate = Props.rateInTicks.RandomInRange;
                tickCounter = 0;
            }
            */





        }

        public List<Hediff_Injury> GetInjuries(Pawn pawn)
        {
            List<Hediff_Injury> injuries = new List<Hediff_Injury>();
            for (int i = 0; i < pawn.health.hediffSet.hediffs.Count; i++)
            {
                Hediff_Injury hediff_Injury = pawn.health.hediffSet.hediffs[i] as Hediff_Injury;
                if (hediff_Injury != null && validParts.Contains(hediff_Injury.Part.def))
                {
                    injuries.Add(hediff_Injury);
                }

            }
            return injuries;
        }

        public static BodyPartRecord FindFirstMissingBodyPart(Pawn pawn)
        {
            BodyPartRecord bodyPartRecord = null;
            foreach (Hediff_MissingPart missingPartsCommonAncestor in pawn.health.hediffSet.GetMissingPartsCommonAncestors())
            {
                if (!pawn.health.hediffSet.PartOrAnyAncestorHasDirectlyAddedParts(missingPartsCommonAncestor.Part) && (bodyPartRecord == null || missingPartsCommonAncestor.Part.coverageAbsWithChildren > bodyPartRecord.coverageAbsWithChildren) && validParts.Contains(missingPartsCommonAncestor.Part.def))
                {
                    bodyPartRecord = missingPartsCommonAncestor.Part;
                }
            }
            return bodyPartRecord;
        }

    }
}