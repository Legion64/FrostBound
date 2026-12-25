using HarmonyLib;
using MelonLoader;

namespace FrostBound;

internal static class GamePatches
{
    // MelonLoader always calls UnpatchSelf on its own instance during unregister.
    // Keep a separate owner so only live unloads need to rebuild the game methods.
    private static readonly HarmonyLib.Harmony Owner = new("FrostBound.Gameplay");
    private static bool quitting;

    internal static void Install()
    {
        // Run before MelonLoader unregisters the assembly at priority zero.
        MelonEvents.OnApplicationDefiniteQuit.Subscribe(OnDefiniteQuit, -1);
        StartupDelegateCache.Run(ApplyPatches);
    }

    private static void ApplyPatches()
    {
        foreach (var type in MelonUtils.GetValidTypes(typeof(ModMain).Assembly))
        {
            if (!type.IsDefined(typeof(HarmonyPatch), false)) continue;
            // As in MelonLoader, one incompatible patch must not block the rest.
            try { Owner.CreateClassProcessor(type).Patch(); }
            catch (Exception ex) { MelonLogger.Error($"Failed to patch {type.FullName}: {ex}"); }
        }
    }

    private static void OnDefiniteQuit() => quitting = true;

    internal static void Unload()
    {
        if (quitting) return;
        MelonEvents.OnApplicationDefiniteQuit.Unsubscribe(OnDefiniteQuit);
        Owner.UnpatchSelf();
    }
}
