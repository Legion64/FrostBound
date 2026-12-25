using System.Runtime.InteropServices;
using HarmonyLib;
using MelonLoader;

namespace FrostBound;

// HarmonyX generates a new assembly per trampoline, even for identical native
// signatures. Share the delegate type only, never a delegate or its target.
internal static class StartupDelegateCache
{
    private sealed record Entry(Type ReturnType, Type[] Arguments, CallingConvention Convention, Type DelegateType);

    [ThreadStatic] private static List<Entry>? entries;

    internal static void Run(Action install)
    {
        var factory = typeof(DelegateTypeFactory).GetMethod(nameof(DelegateTypeFactory.CreateDelegateType),
            new[] { typeof(Type), typeof(Type[]), typeof(CallingConvention?) });
        if (factory == null || HarmonyLib.Harmony.GetPatchInfo(factory)?.Owners.Count > 0)
        {
            install();
            return;
        }

        var scope = new HarmonyLib.Harmony("FrostBound.Startup");
        try
        {
            try
            {
                scope.Patch(factory, new HarmonyMethod(typeof(StartupDelegateCache), nameof(Reuse)),
                    new HarmonyMethod(typeof(StartupDelegateCache), nameof(Remember)));
                entries = new();
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"Delegate cache unavailable, using normal Harmony startup: {ex.Message}");
            }
            install();
        }
        finally
        {
            entries = null;
            scope.Unpatch(factory, HarmonyPatchType.All, scope.Id);
        }
    }

    // Positional arguments correspond to return type, parameter types and calling convention.
    private static bool Reuse(Type __0, Type[] __1, CallingConvention? __2, ref Type __result, out bool __state)
    {
        __state = false;
        if (entries == null || !__2.HasValue) return true;
        foreach (var entry in entries)
        {
            if (entry.ReturnType != __0 || entry.Convention != __2 || !entry.Arguments.SequenceEqual(__1))
                continue;
            __result = entry.DelegateType;
            return false;
        }
        __state = true;
        return true;
    }

    private static void Remember(Type __0, Type[] __1, CallingConvention? __2, Type __result, bool __state)
    {
        if (__state && __2.HasValue && __result != null)
            entries?.Add(new Entry(__0, __1.ToArray(), __2.Value, __result));
    }
}
