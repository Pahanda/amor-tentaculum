using RimWorld;
using rjw;
using rjw.Modules.Interactions;
using RJW_Genes;
using System.Collections.Generic;
using System.ComponentModel.Design;
using Verse;
using static rjw.Dialog_Sexcard;

namespace AmorTentaculum
{

    // This is based off of a combination of VRE:Pigskin's Organ Regeneration comp and VPE's Protector's Regrow Limbs comp,
    // but specifically rewritten for RJW genitals. It attempts to restore the Breast, Anus, or Genitals body part group,
    // and then the parts that should be part of it.
    public class HediffCompProperties_SelfRegeneration : HediffCompProperties
    {

        public IntRange passiveRegenInterval = new IntRange(0, 0);
        public IntRange genitalRegenInterval = new IntRange(0, 0);
        public IntRange limbRegenInterval = new IntRange(0, 0);
        public IntRange organRegenInterval = new IntRange(0, 0);
        public List<HediffReapplySet> chestRestoredHediffSet = new List<HediffReapplySet>();
        public List<HediffReapplySet> anusRestoredHediffSet = new List<HediffReapplySet>();
        public List<HediffReapplySet> genitalsRestoredHediffSet = new List<HediffReapplySet>();

        public float healAmount = 1f;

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
        private int timeUntilGenitalRegenTick = -1;
        private int timeUntilLimbRegenTick = -1;
        private int timeUntilOrganRegenTick = -1;

        private bool isRestoringChest = false;
        private bool isRestoringAnus = false;
        private bool isRestoringGenitals = false;

        enum RegenerationType
        {
            Passive,
            Genital,
            Limb,
            Organ
        }

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Values.Look<int>(ref this.timeUntilPassiveRegenTick, "timeUntilPassiveRegenTick", 0, false);
            Scribe_Values.Look<int>(ref this.timeUntilGenitalRegenTick, "timeUntilGenitalRegenTick", 0, false);
            Scribe_Values.Look<int>(ref this.timeUntilLimbRegenTick, "timeUntilLimbRegenTick", 0, false);
            Scribe_Values.Look<int>(ref this.timeUntilOrganRegenTick, "timeUntilOrganRegenTick", 0, false);
        }

        public override void CompPostMake()
        {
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
                timeUntilGenitalRegenTick = Props.genitalRegenInterval == zero ? -1 : Props.genitalRegenInterval.RandomInRange;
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
                    var injuredHediffs = pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>().Where(x => x.def != InternalDefOf.SelfRegenerating).ToList();
                    if (injuredHediffs.Any())
                    {
                        LogHelper.DebugLogMessage("Found " + injuredHediffs.Count + " injuries for pawn " + pawn.LabelShort, "debug");
                        injuredHediffs.RandomElement().Heal(Props.healAmount);
                        healedOnce = true;
                    }
                    SetNextHealingTicks(RegenerationType.Passive);
                }
            }
            
            // Genital Regeneration
            if (timeUntilGenitalRegenTick != -1)
            {
                timeUntilGenitalRegenTick--;

                if (timeUntilGenitalRegenTick == 0)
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
                        LogHelper.DebugLogMessage("Base body part restored.", "debug");
                        foreach (var missingPartHediff in removedMissingPartHediff)
                        {
                            var regeneratingHediff = HediffMaker.MakeHediff(InternalDefOf.SelfRegenerating, pawn, missingPartHediff.Part);
                            regeneratingHediff.Severity = missingPartHediff.Part.def.GetMaxHealth(pawn) - 1;
                            pawn.health.AddHediff(regeneratingHediff);
                            LogHelper.DebugLogMessage("Child body part restored.", "debug");
                        }
                        healedOnce = true;
                    } 
                    else
                    {
                        // No genital BPGs to restore, but have we already done one?
                        if (isRestoringChest)
                        {
                            var chestRestorationHediffs = pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>().Where(x => x.def == InternalDefOf.SelfRegenerating && x.Part.IsInGroup(InternalDefOf.ChestBPG)).ToList();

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
                            var anusRestorationHediffs = pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>().Where(x => x.def == InternalDefOf.SelfRegenerating && x.Part.IsInGroup(InternalDefOf.AnusBPG)).ToList();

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
                            var genitalsRestorationHediffs = pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>().Where(x => x.def == InternalDefOf.SelfRegenerating && x.Part.IsInGroup(InternalDefOf.GenitalsBPG)).ToList();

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

            if (healedOnce)
            {
                FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.HealingCross);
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