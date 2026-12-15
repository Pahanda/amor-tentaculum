using System;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Noise;

namespace AmorTentaculum
{

    // This comes from the base game HediffCompProperties_Disappears, which is a bit TOO integrated with
    // pregnancy and doesn't work unless you're inheriting the Hediff_Labor class type, which we don't want to do.

    public class HediffCompProperties_ExpiresAtTickRange : HediffCompProperties
    {

        public IntRange hediffDurationRange;
        public bool showRemainingTime = true;
        public bool canUseDecimalsShortForm = false;
        public HediffCompProperties_ExpiresAtTickRange()
        {
            compClass = typeof(HediffComp_ExpiresAtTickRange);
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

    public class HediffComp_ExpiresAtTickRange : HediffComp
    {

        protected HediffCompProperties_ExpiresAtTickRange Props => (HediffCompProperties_ExpiresAtTickRange)props;

        public int disappearsAfterTicks;
        public int ticksToDisappear;

        public int seed;

        public override bool CompShouldRemove
        {
            get
            {
                return (base.CompShouldRemove || ticksToDisappear <= 0);
            }
        }

        public float Progress => 1f - (float)ticksToDisappear / (float)Math.Max(1, disappearsAfterTicks);

        public int EffectiveTicksToDisappear => ticksToDisappear / TicksLostPerTick;

        public float NoisyProgress => AddNoiseToProgress(Progress, seed);

        public virtual int TicksLostPerTick => 1;

        public override string CompLabelInBracketsExtra
        {
            get
            {
                if (Props.showRemainingTime)
                {
                    if (EffectiveTicksToDisappear < 2500)
                    {
                        return EffectiveTicksToDisappear.ToStringSecondsFromTicks("F0");
                    }
                    return EffectiveTicksToDisappear.ToStringTicksToPeriod(allowSeconds: true, shortForm: true, canUseDecimals: true, allowYears: true, Props.canUseDecimalsShortForm);
                }
                return base.CompLabelInBracketsExtra;
            }
        }

        private static float AddNoiseToProgress(float progress, int seed)
        {
            float num = (float)Perlin.GetValue(progress, 0.0, 0.0, 9.0, seed);
            float num2 = 0.25f * (1f - progress);
            return Mathf.Clamp01(progress + num2 * num);
        }

        public override void CompPostMake()
        {
            base.CompPostMake();
            disappearsAfterTicks = Props.hediffDurationRange.RandomInRange;
            seed = Rand.Int;
            ticksToDisappear = disappearsAfterTicks;
            LogHelper.DebugLogMessage("Created time-expiring hediff with duration " + disappearsAfterTicks, LogHelper.LogLevel.Debug);
        }

        public void ResetElapsedTicks()
        {
            ticksToDisappear = disappearsAfterTicks;
        }

        public void SetDuration(int ticks)
        {
            disappearsAfterTicks = ticks;
            ticksToDisappear = ticks;
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            ticksToDisappear -= TicksLostPerTick;
        }

        public override void CompPostMerged(Hediff other)
        {
            base.CompPostMerged(other);
            HediffComp_ExpiresAtTickRange hediffComp_ExpiresAtTickRange = other.TryGetComp<HediffComp_ExpiresAtTickRange>();
            if (hediffComp_ExpiresAtTickRange != null && hediffComp_ExpiresAtTickRange.ticksToDisappear > ticksToDisappear)
            {
                ticksToDisappear = hediffComp_ExpiresAtTickRange.ticksToDisappear;
            }
        }

        public override void CompExposeData()
        {
            Scribe_Values.Look(ref ticksToDisappear, "ticksToDisappear", 0);
            Scribe_Values.Look(ref disappearsAfterTicks, "disappearsAfterTicks", 0);
            Scribe_Values.Look(ref seed, "seed", 0);
        }

        public override string CompDebugString()
        {
            return "ticksToDisappear: " + ticksToDisappear;
        }

        public override void CopyFrom(HediffComp other)
        {
            if (other is HediffComp_ExpiresAtTickRange hediffComp_ExpiresAtTickRange)
            {
                ticksToDisappear = hediffComp_ExpiresAtTickRange.ticksToDisappear;
                disappearsAfterTicks = hediffComp_ExpiresAtTickRange.disappearsAfterTicks;
            }
        }

    }
}