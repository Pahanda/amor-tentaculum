using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using EBSGFramework;
using HarmonyLib;
using RimWorld;
using Verse;

namespace AmorTentaculum;

[StaticConstructorOnStartup]
internal static class AmorTentaculumIdeologyPatcher
{
    static AmorTentaculumIdeologyPatcher()
    {
        Harmony harmony = new("pahandabear.retentacled.ideology");
        harmony.CreateClassProcessor(typeof(EBSGVaporizePawnIdeologyNullGuardPatch)).Patch();

        if (ModsConfig.IdeologyActive)
        {
            harmony.CreateClassProcessor(typeof(AmorTentaculumPawnDiedPatch)).Patch();
            harmony.CreateClassProcessor(typeof(AmorTentaculumVaporizedPawnDeathPatch)).Patch();
        }
    }
}

[HarmonyPatch(typeof(TaleUtility), "Notify_PawnDied")]
internal static class AmorTentaculumPawnDiedPatch
{
    [HarmonyPostfix]
    private static void Postfix(Pawn victim, DamageInfo? dinfo)
    {
        AmorTentaculumIdeologyUtility.RecordTentaclePawnKilled(victim, dinfo?.Instigator as Pawn);
    }
}

[HarmonyPatch(typeof(CompAbilityEffect_InstantKill), nameof(CompAbilityEffect_InstantKill.Apply))]
internal static class AmorTentaculumVaporizedPawnDeathPatch
{
    [HarmonyPostfix]
    private static void Postfix(CompAbilityEffect_InstantKill __instance, LocalTargetInfo target)
    {
        if (__instance.parent?.def?.defName != "TentacleIngest" || !__instance.Props.deleteCorpse)
        {
            return;
        }

        if (target.Thing is not Pawn victim || !victim.Dead)
        {
            return;
        }

        AmorTentaculumIdeologyUtility.RecordTentaclePawnKilled(victim, __instance.parent.pawn);
    }
}

[HarmonyPatch(typeof(EBSGUtilities), nameof(EBSGUtilities.VaporizePawn))]
internal static class EBSGVaporizePawnIdeologyNullGuardPatch
{
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = instructions.ToList();
        MethodInfo? notifyMemberCorpseDestroyed = AccessTools.Method(
            typeof(Ideo),
            nameof(Ideo.Notify_MemberCorpseDestroyed),
            new[] { typeof(Pawn) });
        MethodInfo? nullSafeNotify = AccessTools.Method(
            typeof(EBSGVaporizePawnIdeologyNullGuardPatch),
            nameof(NotifyMemberCorpseDestroyed));

        if (notifyMemberCorpseDestroyed == null || nullSafeNotify == null)
        {
            LogHelper.DebugLogMessage(
                "Could not resolve EBSG's ideology notification methods.",
                LogHelper.LogLevel.Error);
            return code;
        }

        int replacements = 0;
        foreach (CodeInstruction instruction in code)
        {
            if (instruction.operand is MethodInfo method && method == notifyMemberCorpseDestroyed)
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = nullSafeNotify;
                replacements++;
            }
        }

        if (replacements == 0)
        {
            LogHelper.DebugLogMessage(
                "Could not locate EBSG's Ideo.Notify_MemberCorpseDestroyed call to make it null-safe.",
                LogHelper.LogLevel.Error);
        }

        return code;
    }

    private static void NotifyMemberCorpseDestroyed(Ideo? ideology, Pawn pawn)
    {
        ideology?.Notify_MemberCorpseDestroyed(pawn);
    }
}

internal static class AmorTentaculumIdeologyUtility
{
    public static void RecordTentaclePawnKilled(Pawn victim, Pawn? killer)
    {
        if (victim?.def?.HasModExtension<AmorTentaculumRaceExtension>() != true || killer == null)
        {
            return;
        }

        HistoryEventDef? eventDef = DefDatabase<HistoryEventDef>.GetNamedSilentFail("AmorTentaculumCreatureKilled");
        if (eventDef == null)
        {
            LogHelper.DebugLogMessage(
                "Amor Tentaculum ideology history event is missing.",
                LogHelper.LogLevel.Error);
            return;
        }

        Find.HistoryEventsManager.RecordEvent(
            new HistoryEvent(eventDef, new SignalArgs(killer.Named(HistoryEventArgsNames.Doer))),
            true);
    }
}
