using FrostBound;
using FrostBoundServer;
using HarmonyLib;
using Il2Cpp;
using Il2CppTLD.Gear;
using UnityEngine;

namespace FrostBoundClient;

internal static class WorkHook
{
    private static bool Examining(Panel_Inventory_Examine panel) =>
        panel && panel.m_ActionInProgressWindow && panel.m_ActionInProgressWindow.activeSelf &&
        (panel.IsReading() || panel.IsRepairing() || panel.IsHarvesting() || panel.IsCleaning() || panel.IsSharpening());

    private static bool ClearingIce()
    {
        var ice = InterfaceManager.GetPanel<Panel_IceFishingHoleClear>();
        return ice && ice.IsClearingIce();
    }

    internal static bool IsWorking()
    {
        if (Examining(InterfaceManager.GetPanel<Panel_Inventory_Examine>())) return true;
        var wood = InterfaceManager.GetPanel<Panel_BreakDown>();
        if (wood && wood.IsBreakingDown()) return true;
        var craft = InterfaceManager.GetPanel<Panel_Crafting>();
        if (craft && craft.IsAcceleratingTime()) return true;
        var body = InterfaceManager.GetPanel<Panel_BodyHarvest>();
        return (body && body.IsAcceleratingTime()) || ClearingIce();
    }

    private static float inventoryHours;

    internal static void DrawBreakdown()
    {
        if (Event.current.type != EventType.Repaint || !ModMain.IsMultiplayer() || Minimalizer.s_LoadingFlag) return;
        var panel = InterfaceManager.GetPanel<Panel_BreakDown>();
        if (!panel) return;
        var timer = WorkTiming.Breakdown(panel.IsBreakingDown(), panel.m_DurationHours, panel.m_SecondsToBreakDown,
            panel.m_TimeSpentBreakingDown, SleepHook.s_LastEveryoneIsSleeping);
        if (timer.Duration <= 0) return;
        float width = Mathf.Clamp(Screen.width * .2f, 180f, 420f);
        float x = (Screen.width - width) / 2, y = Screen.height * .72f;
        GUI.Box(new Rect(x, y, width, 32), timer.Countdown);
        GUI.DrawTexture(new Rect(x, y + 28, width * timer.Progress, 4), Texture2D.whiteTexture);
    }

    // Let the game choose the timer, skill modifiers, fade and original day length.
    // Only the world clock must return to the server rate before the next update.
    private static void SyncClock()
    {
        var clock = GameManager.GetTimeOfDayComponent();
        if (!clock) return;
        float scale = SleepHook.s_LastEveryoneIsSleeping ? 1f / DataStr.c_SpeedUpTimeScale : 1f;
        if (Math.Abs(clock.GetDayLengthScale() - scale) > 0.00001f)
            clock.SetDayLengthScale(scale);
    }

    [HarmonyPatch(typeof(Panel_Inventory_Examine), "AccelerateTimeOfDay")]
    private static class InventoryStart
    {
        static void Postfix(int minutes)
        {
            if (!ModMain.IsMultiplayer()) return;
            inventoryHours = minutes / 60f;
            SyncClock();
        }
    }

    [HarmonyPatch(typeof(Panel_Inventory_Examine), "StartRead")]
    private static class ReadStart
    {
        static void Postfix(int durationMinutes)
        {
            if (!ModMain.IsMultiplayer()) return;
            inventoryHours = durationMinutes / 60f;
            SyncClock();
        }
    }

    [HarmonyPatch(typeof(Panel_BreakDown), "OnBreakDown")]
    private static class BreakdownStart
    {
        static void Postfix(Panel_BreakDown __instance)
        {
            if (ModMain.IsMultiplayer() && __instance.IsBreakingDown()) SyncClock();
        }
    }

    [HarmonyPatch(typeof(CraftingOperation), "StartCrafting")]
    private static class CraftStart
    {
        static void Postfix(CraftingOperation __instance)
        {
            if (ModMain.IsMultiplayer() && __instance.InProgress) SyncClock();
        }
    }

    private static WorkTiming Prepare(float hours, float duration, float elapsed)
    {
        if (!GameManager.m_TimeOfDay || GameManager.m_IsPaused) return default;
        var timing = WorkTiming.Calculate(hours, duration, elapsed, SleepHook.s_LastEveryoneIsSleeping);
        if (timing.Duration > 0) SyncClock();
        return timing;
    }

    private static void Charge(WorkTiming timing, float elapsed)
    {
        float hours = timing.ExtraHours(elapsed);
        if (!(hours > 0) || ModMain.Client == null || !ModMain.Client.m_IsReady) return;
        var rules = ModMain.Client.m_Rules;
        var hunger = GameManager.GetHungerComponent();
        var thirst = GameManager.GetThirstComponent();
        var fatigue = GameManager.GetFatigueComponent();
        if (rules.m_Hunger && hunger)
            hunger.AddReserveCalories(-hours * hunger.GetCurrentCalorieBurnPerHour());
        if (rules.m_Thirst && thirst)
            thirst.AddThirst(hours * thirst.m_ThirstIncreasePerDay / 24f);
        // The HUD total is derived from the previous frame's fatigue delta, which
        // includes our own charge. Only the activity rate is safe to integrate.
        if (rules.m_Fatigue && fatigue)
            fatigue.AddFatigue(hours * fatigue.m_CurrentFatigueBurnPerHour);
    }

    [HarmonyPatch(typeof(Panel_BreakDown), "Update")]
    private static class Breakdown
    {
        static void Prefix(Panel_BreakDown __instance, out WorkTiming __state)
        {
            __state = default;
            if (!ModMain.IsMultiplayer() || !__instance.IsBreakingDown()) return;
            __state = Prepare(__instance.m_DurationHours, __instance.m_SecondsToBreakDown, __instance.m_TimeSpentBreakingDown);
            if (__state.Duration <= 0 || __state.Duration == __instance.m_SecondsToBreakDown) return;
            __instance.m_SecondsToBreakDown = __state.Duration;
            __instance.m_TimeSpentBreakingDown = __state.Elapsed;
        }

        static void Postfix(Panel_BreakDown __instance, WorkTiming __state)
        {
            if (__state.Duration > 0) Charge(__state, __instance.m_TimeSpentBreakingDown);
            // Solo breakdown can leave the panel's half-black overlay in place
            // when the shared clock never accelerated. Respect other fades.
            if (__state.Duration > 0 && !__instance.IsBreakingDown() && !Minimalizer.s_LoadingFlag &&
                !CameraFade.IsFading && Mathf.Approximately(CameraFade.CurrentAlpha, .5f))
                CameraFade.FadeTo(0f, .5f);
            if (__state.NeedsRestore(__instance.m_SecondsToBreakDown))
            {
                __instance.m_TimeSpentBreakingDown = __state.NativeElapsed(__instance.m_TimeSpentBreakingDown);
                __instance.m_SecondsToBreakDown = __state.NativeDuration;
            }
        }
    }

    [HarmonyPatch(typeof(CraftingOperation), "Update")]
    private static class Craft
    {
        static void Prefix(CraftingOperation __instance, out WorkTiming __state)
        {
            __state = default;
            if (!ModMain.IsMultiplayer() || !__instance.InProgress) return;
            __state = Prepare(__instance.m_HoursToSpendCrafting, __instance.m_RealTimeDuration, __instance.m_RealTimeElapsed);
            if (__state.Duration <= 0 || __state.Duration == __instance.m_RealTimeDuration) return;
            __instance.m_RealTimeDuration = __state.Duration;
            __instance.m_RealTimeElapsed = __state.Elapsed;
        }

        static void Postfix(CraftingOperation __instance, WorkTiming __state)
        {
            if (__state.Duration > 0) Charge(__state, __instance.m_RealTimeElapsed);
            if (__state.NeedsRestore(__instance.m_RealTimeDuration))
            {
                __instance.m_RealTimeElapsed = __state.NativeElapsed(__instance.m_RealTimeElapsed);
                __instance.m_RealTimeDuration = __state.NativeDuration;
            }
        }
    }

    [HarmonyPatch(typeof(Panel_Inventory_Examine), "UpdateActionProgressBar")]
    private static class Inventory
    {
        static void Prefix(Panel_Inventory_Examine __instance, out WorkTiming __state)
        {
            __state = default;
            if (!ModMain.IsMultiplayer() || !Examining(__instance)) return;
            __state = Prepare(inventoryHours, __instance.m_ProgressBarTimeSeconds, __instance.m_ElapsedProgressBarSeconds);
            if (__state.Duration <= 0 || __state.Duration == __instance.m_ProgressBarTimeSeconds) return;
            __instance.m_ProgressBarTimeSeconds = __state.Duration;
            __instance.m_ElapsedProgressBarSeconds = __state.Elapsed;
        }

        static void Postfix(Panel_Inventory_Examine __instance, WorkTiming __state)
        {
            if (__state.Duration > 0) Charge(__state, __instance.m_ElapsedProgressBarSeconds);
            if (__state.NeedsRestore(__instance.m_ProgressBarTimeSeconds))
            {
                __instance.m_ElapsedProgressBarSeconds = __state.NativeElapsed(__instance.m_ElapsedProgressBarSeconds);
                __instance.m_ProgressBarTimeSeconds = __state.NativeDuration;
            }
        }
    }

    [HarmonyPatch(typeof(Panel_BodyHarvest), "UpdateHarvest")]
    private static class Carcass
    {
        static void Prefix(Panel_BodyHarvest __instance, out WorkTiming __state)
        {
            __state = default;
            if (!ModMain.IsMultiplayer() || !__instance.IsAcceleratingTime()) return;
            float old = __instance.m_TotalHarvestTimeSeconds;
            __state = Prepare(__instance.m_HarvestTimeMinutes / 60f, old, __instance.m_HarvestTimeSeconds);
            if (__state.Duration <= 0 || __state.Duration == old) return;
            if (__instance.m_TimeForToolToBreak > 0 && __instance.m_TimeForToolToBreak <= old)
                __instance.m_TimeForToolToBreak *= __state.Duration / old;
            __instance.m_TotalHarvestTimeSeconds = __state.Duration;
            __instance.m_HarvestTimeSeconds = __state.Elapsed;
        }

        static void Postfix(Panel_BodyHarvest __instance, WorkTiming __state)
        {
            if (__state.Duration > 0) Charge(__state, __instance.m_HarvestTimeSeconds);
            if (__state.NeedsRestore(__instance.m_TotalHarvestTimeSeconds))
            {
                __instance.m_HarvestTimeSeconds = __state.NativeElapsed(__instance.m_HarvestTimeSeconds);
                if (__instance.m_TimeForToolToBreak > 0 && __instance.m_TimeForToolToBreak <= __state.Duration)
                    __instance.m_TimeForToolToBreak *= __state.NativeDuration / __state.Duration;
                __instance.m_TotalHarvestTimeSeconds = __state.NativeDuration;
            }
        }
    }

    [HarmonyPatch(typeof(Panel_GenericProgressBar), "Update")]
    private static class Ice
    {
        static void Prefix(Panel_GenericProgressBar __instance, out WorkTiming __state)
        {
            __state = default;
            if (!ModMain.IsMultiplayer() || !__instance.m_TimeAccelerated || __instance.IsPaused() || !ClearingIce()) return;
            var tool = InterfaceManager.GetPanel<Panel_IceFishingHoleClear>().m_ToolUsed;
            if (!tool || !tool.m_IceFishingHoleClearItem) return;
            __state = Prepare(tool.m_IceFishingHoleClearItem.m_NumGameMinutesToClear / 60f,
                __instance.m_ProgressBarDurationSeconds, __instance.m_ProgressBarElapsedSeconds);
            if (__state.Duration <= 0 || __state.Duration == __instance.m_ProgressBarDurationSeconds) return;
            __instance.m_ProgressBarDurationSeconds = __state.Duration;
            __instance.m_ProgressBarElapsedSeconds = __state.Elapsed;
        }

        static void Postfix(Panel_GenericProgressBar __instance, WorkTiming __state)
        {
            if (__state.Duration > 0) Charge(__state, __instance.m_ProgressBarElapsedSeconds);
            if (__state.NeedsRestore(__instance.m_ProgressBarDurationSeconds))
            {
                __instance.m_ProgressBarElapsedSeconds = __state.NativeElapsed(__instance.m_ProgressBarElapsedSeconds);
                __instance.m_ProgressBarDurationSeconds = __state.NativeDuration;
            }
        }
    }
}
