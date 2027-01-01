using Verse;
using UnityEngine;
using RimWorld;

namespace AmorTentaculum
{
    // This takes some elements from VEF's "AnimalProduct" comp, but has a player selection option.
    // Because it's coming from there, we've kept the VEF_AnimalProductIntervalFactor and
    // VEF_AnimalProductYield stat affectors, that a modder can apply to a pawn.
    public class CompProperties_ResourceProductionSelection : CompProperties
    {
        public CompProperties_ResourceProductionSelection() => compClass = typeof(Comp_ResourceProductionSelection);
        public ResourceProductionSet productionSet = new ResourceProductionSet();
    }

    [StaticConstructorOnStartup]
    public class Comp_ResourceProductionSelection : CompHasGatherableBodyResource
    {

        private static readonly Texture2D disabled = ContentFinder<Texture2D>.Get("UI/Forbidden");

        public CompProperties_ResourceProductionSelection Props => props as CompProperties_ResourceProductionSelection;
        private string currentResource = "uninitialized";
        private ThingDef currentResourceDef = null;
        private int currentProductionDays = -1;
        private int currentProductionAmount = -1;
        public Command_Action command = null;

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);

            if (currentResource != "uninitialized" && currentResource != "disabled")
            {
                LogHelper.DebugLogMessage($"Loading saved resource production for pawn {this.parent?.LabelCap}. Target: {currentResourceDef?.defName}, Days: {currentProductionDays}, Amount: {currentProductionAmount}, Fullness: {fullness.ToStringPercent()}", LogHelper.LogLevel.Trace);
            }
            else if (currentResource == "disabled")
            {
                LogHelper.DebugLogMessage($"Loading saved resource production for pawn {this.parent?.LabelCap}. Production is disabled.", LogHelper.LogLevel.Trace);
            } else
            {
                // First spawn or no saved data. Our default production target is the first in the provided list.  So let's start with that.
                try
                {
                    ResourceProduction defaultSet = Props.productionSet.products[0];
                    if (defaultSet == null)
                    {
                        LogHelper.DebugLogMessage($"Cannot default production target for pawn {this.parent?.LabelCap} (did you forget to provide one?).", LogHelper.LogLevel.Error);
                    }
                    else
                    {
                        LogHelper.DebugLogMessage($"Loading default production target for pawn {this.parent?.LabelCap}. Target: {defaultSet.targetDef.defName}, Days: {defaultSet.days}, Amount: {defaultSet.amount}", LogHelper.LogLevel.Trace);
                        currentResourceDef = defaultSet.targetDef;
                        currentResource = currentResourceDef.defName;
                        currentProductionDays = defaultSet.days;
                        currentProductionAmount = defaultSet.amount;
                    }

                }
                catch (Exception ex)
                {
                    LogHelper.DebugLogMessage($"Error loading initial default production target (did you forget to provide one?): {ex.Message}", LogHelper.LogLevel.Error);
                }
            }

            // Set up gizmo.
            command = new Command_Action
            {
                action = () =>
                {
                    List<FloatMenuOption> options = new List<FloatMenuOption>();
                    foreach (ResourceProduction resourceSet in Props.productionSet.products)
                    {
                        ThingDef thingDef = resourceSet.targetDef;

                        FloatMenuOption floatMenuOption = new FloatMenuOption(thingDef.LabelCap, () =>
                        {
                            foreach (object selectedObject in Find.Selector.SelectedObjects)
                            {
                                if (selectedObject is Thing thing)
                                {
                                    LogHelper.DebugLogMessage($"Changed production target for pawn {thing.LabelCap} to {thingDef.defName}. Days: {resourceSet.days}, Amount: {resourceSet.amount}", LogHelper.LogLevel.Trace);
                                    currentResource = thingDef.defName;
                                    currentResourceDef = thingDef;
                                    currentProductionAmount = resourceSet.amount;
                                    currentProductionDays = resourceSet.days;
                                    fullness = 0f;
                                }
                            }
                        }, extraPartWidth: 29f, extraPartOnGUI: rect => Widgets.InfoCardButton(rect.x + 5f, rect.y + ((rect.height - 24f) / 2f), thingDef));
                        options.Add(floatMenuOption);
                    }

                    FloatMenuOption x = new FloatMenuOption($"{"ResourceProductSelectionDisabled".Translate()}", () =>
                    {
                        foreach (object selectedObject in Find.Selector.SelectedObjects)
                        {
                            if (selectedObject is Thing thing)
                            {
                                currentResource = "disabled";
                                currentResourceDef = null;
                                currentProductionAmount = -1;
                                currentProductionDays = -1;
                                LogHelper.DebugLogMessage($"Disabled production target for pawn {thing.LabelCap}.", LogHelper.LogLevel.Trace);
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

            // This is only valid for player-controlled pawns!
            if (!(this.parent?.Faction != Faction.OfPlayerSilentFail))
            {
                if (currentResource == "disabled" || currentResource == "uninitialized" || currentResource == null)
                {
                    command.defaultLabel = $"{"CommandSelectResourceProduction".Translate()}: {"ResourceProductSelectionDisabled".Translate()}";
                    command.icon = disabled;
                }
                else
                {
                    try
                    {
                        var def = DefDatabase<ThingDef>.GetNamed(currentResource);
                        command.defaultLabel = $"{"CommandSelectResourceProduction".Translate()}: {def.LabelCap}";
                        command.icon = def.uiIcon;
                        command.iconAngle = def.uiIconAngle;
                        command.iconOffset = def.uiIconOffset;
                    }
                    catch
                    {
                        LogHelper.DebugLogMessage($"Error in resource gizmo construction: cannot find ThingDef for Target Resource '{currentResource}'. Defaulting to disabled.", LogHelper.LogLevel.Error);
                        command.defaultLabel = $"{"CommandSelectResourceProduction".Translate()}: {"ResourceProductSelectionDisabled".Translate()}";
                        command.icon = disabled;
                    }
                }
                yield return command;
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref currentResource, "currentResource", "uninitialized");
            Scribe_Defs.Look<ThingDef>(ref currentResourceDef, "currentResourceDef");
            Scribe_Values.Look(ref currentProductionAmount, "currentProductionAmount", -1);
            Scribe_Values.Look(ref currentProductionDays, "currentProductionDays", -1);
        }

        protected override int GatherResourcesIntervalDays
        {
            get
            {
                if (currentResource == "disabled" || this.parent?.Faction != Faction.OfPlayerSilentFail)
                {
                    return 0;
                }
                else
                {
                    return Math.Max((int)(currentProductionDays * parent.GetStatValue(VEF.AnimalBehaviours.InternalDefOf.VEF_AnimalProductIntervalFactor)), 1);
                }
            }
        }

        protected override int ResourceAmount
        {
            get
            {
                if (currentResource == "disabled" || this.parent?.Faction != Faction.OfPlayerSilentFail)
                {
                    return 0;
                }
                else
                {
                    return Math.Max((int)(currentProductionDays * parent.GetStatValue(VEF.AnimalBehaviours.InternalDefOf.VEF_AnimalProductYieldFactor)), 1);
                }
            }
        }

        protected override ThingDef ResourceDef
        {
            get
            {
                return this.currentResourceDef;
            }
        }

        protected override string SaveKey
        {
            get
            {
                return "resourceGrowth";
            }
        }

        public override void CompTick()
        {
            if (Active)
            {
                // Only tick this for tame animals. Skip otherwise.
                if (this.parent?.Faction == Faction.OfPlayerSilentFail) {
                    
                    /*
                    if (Rand.Chance(0.0001f)) {
                        LogHelper.DebugLogMessage($"TICK: Resource production for pawn {this.parent?.LabelCap} is progressing. Target: {currentResourceDef?.defName}, Days: {currentProductionDays}, Amount: {currentProductionAmount}, Fullness: {fullness.ToStringPercent()}", LogHelper.LogLevel.Trace);
                    }
                    */

                    float num = 1f / (float)(currentProductionDays * 60000);
                    if (parent is Pawn pawn)
                    {
                        num *= PawnUtility.BodyResourceGrowthSpeed(pawn);
                    }

                    fullness += num;
                    if (fullness > 1f)
                    {
                        fullness = 1f;
                    } 
                }
            }
        }

        public override string CompInspectStringExtra()
        {
            if (!this.Active)
            {
                return null;
            }
            if (this.parent?.Faction != Faction.OfPlayerSilentFail)
            {
                return null;
            }
            if (currentResource != "disabled")
            {
                // The def should already be localized for the player, so no translation required.
                return $"{"ResourceProductionLabel".Translate()} {currentResourceDef.LabelCap}: {base.Fullness.ToStringPercent()}";
            }
            else return null;
        }

        public void InformGathered(Pawn doer)
        {
            // No additional resources here, so this is back to basically a copy of CompShearable.
            if (!this.Active)
            {
                LogHelper.DebugLogMessage($"{doer.Name} gathered body resources while not Active: {this.parent}", LogHelper.LogLevel.Error);
            }
            if (!Rand.Chance(doer.GetStatValue(StatDefOf.AnimalGatherYield, true)))
            {
                MoteMaker.ThrowText((doer.DrawPos + this.parent.DrawPos) / 2f, this.parent.Map, "TextMote_ProductWasted".Translate(), 3.65f);
            }
            else
            {
                int i = GenMath.RoundRandom((float)this.currentProductionAmount * this.fullness);
                while (i > 0)
                {
                    int num = Mathf.Clamp(i, 1, this.currentResourceDef.stackLimit);
                    i -= num;
                    Thing thing = ThingMaker.MakeThing(this.currentResourceDef, null);
                    thing.stackCount = num;
                    GenPlace.TryPlaceThing(thing, doer.Position, doer.Map, ThingPlaceMode.Near, null, null, default(Rot4));
                }
            }
            this.fullness = 0f;
        }
    }
}
