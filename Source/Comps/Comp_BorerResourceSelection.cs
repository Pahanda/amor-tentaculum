using System;
using System.Collections.Generic;
using System.Text;
using Verse;
using UnityEngine;

namespace AmorTentaculum
{

    // This is loosely based on the "Better Ground-Penetrating Scanner" mod from Sarg, but changed to control
    // the inherent Deep Drilling ability of the Amor Borer pawn type.
    public class CompProperties_BorerResourceSelection : CompProperties
    {
        public CompProperties_BorerResourceSelection() => compClass = typeof(Comp_BorerResourceSelection);
    }


    [StaticConstructorOnStartup]
    public class Comp_BorerResourceSelection : ThingComp
    {

        private static readonly Texture2D random = ContentFinder<Texture2D>.Get("UI/Icons/QuestionMark");
        private static readonly Texture2D disabled = ContentFinder<Texture2D>.Get("UI/Forbidden");

        public new CompProperties_BorerResourceSelection Props => props as CompProperties_BorerResourceSelection;
        public List<ThingDef> validDeepResources = null;
        public string targetResource = "random";
        public Command_Action command = null;

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            validDeepResources = DefDatabase<ThingDef>.AllDefsListForReading.FindAll(t => t.deepCommonality != 0);

            command = new Command_Action
            {
                action = () =>
                {
                    List<FloatMenuOption> options = new List<FloatMenuOption>();
                    for (int i = 0; i < validDeepResources.Count; i++)
                    {
                        ThingDef thingDef = validDeepResources[i];
                        FloatMenuOption floatMenuOption = new FloatMenuOption(thingDef.LabelCap, () =>
                        {
                            foreach (object selectedObject in Find.Selector.SelectedObjects)
                            {
                                if (selectedObject is Thing thing)
                                {
                                    Comp_BorerResourceSelection comp = thing.TryGetComp<Comp_BorerResourceSelection>();
                                    if (comp != null)
                                        comp.targetResource = thingDef.defName;
                                }
                            }

                        }, extraPartWidth: 29f, extraPartOnGUI: rect => Widgets.InfoCardButton(rect.x + 5f, rect.y + ((rect.height - 24f) / 2f), thingDef));
                        options.Add(floatMenuOption);
                    }

                    FloatMenuOption r = new FloatMenuOption($"{"BorerResourceTargetRandom".Translate()}", () =>
                    {
                        foreach (object selectedObject in Find.Selector.SelectedObjects)
                        {
                            if (selectedObject is Thing thing)
                            {
                                Comp_BorerResourceSelection comp = thing.TryGetComp<Comp_BorerResourceSelection>();
                                if (comp != null)
                                    comp.targetResource = "random";
                            }
                        }
                    }, extraPartWidth: 29f);
                    options.Add(r);

                    FloatMenuOption x = new FloatMenuOption($"{"BorerResourceTargetDisabled".Translate()}", () =>
                    {
                        foreach (object selectedObject in Find.Selector.SelectedObjects)
                        {
                            if (selectedObject is Thing thing)
                            {
                                Comp_BorerResourceSelection comp = thing.TryGetComp<Comp_BorerResourceSelection>();
                                if (comp != null)
                                    comp.targetResource = "disabled";
                            }
                        }
                    }, extraPartWidth: 29f);
                    options.Add(x);

                    Find.WindowStack.Add(new FloatMenu(options));
                }
            };
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo gizmo in base.CompGetGizmosExtra())
                yield return gizmo;

            if (targetResource == "random")
            {
                command.defaultLabel = $"{"CommandSelectBorerMiningResource".Translate()}: {"BorerResourceTargetRandom".Translate()}";
                command.icon = random;
            }
            else if (targetResource == "disabled" || targetResource == null)
            {
                command.defaultLabel = $"{"CommandSelectBorerMiningResource".Translate()}: {"BorerResourceTargetDisabled".Translate()}";
                command.icon = disabled;
            }
            else
            {
                try
                {
                    var def = DefDatabase<ThingDef>.GetNamed(targetResource);
                    command.defaultLabel = $"{"CommandSelectBorerMiningResource".Translate()}: {def.LabelCap}";
                    command.icon = def.uiIcon;
                    command.iconAngle = def.uiIconAngle;
                    command.iconOffset = def.uiIconOffset;
                } catch (Exception ex) {
                    LogHelper.DebugLogMessage($"Error in Borer gizmo construction: cannot find ThingDef for Target Resource '{targetResource}'. Defaulting to random.", LogHelper.LogLevel.Error);
                    command.defaultLabel = $"{"CommandSelectBorerMiningResource".Translate()}: {"BorerResourceTargetRandom".Translate()}";
                    command.icon = random;
                }
            }
            yield return command;
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref targetResource, "targetResource", "random");
        }
    }
}
