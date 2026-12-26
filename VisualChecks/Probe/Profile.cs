using HarmonyLib;
using Il2Cpp;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using DataPath = Il2Cpp.PersistentDataPath;

namespace FrostBound.VisualChecks;

// Only ever loaded in the two temporary copies. Leave the installed profile,
// display and volume settings alone, including on startup and during saves.
internal static class Profile
{
    internal static readonly string Root = Path.GetFullPath("QA");
    internal static readonly string Lab = Path.GetFullPath("../");
    internal static readonly string Role = new DirectoryInfo(Root).Parent.Name;
    internal static readonly string Peer = Path.Combine(Lab, Role == "A" ? "B" : "A", "QA");
    static readonly string Saves = Path.Combine(Root, "Saves");
    static readonly string Local = Path.Combine(Root, "Local");
    static readonly Type Rooms = typeof(MenuHook).Assembly.GetType("FrostBound.RoomMenu", true);
    static readonly System.Reflection.FieldInfo Listener = AccessTools.Field(Rooms, "inviteListener");
    internal static bool Listening => Listener.GetValue(null) != null;
    internal static string Id { get; private set; }
    internal static bool Silent { get; private set; }
    internal static bool Viewer { get; private set; }

    [DllImport("kernel32.dll")] static extern int GetCurrentThreadId();
    [DllImport("user32.dll")] static extern IntPtr GetThreadDesktop(int thread);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool GetUserObjectInformation(IntPtr handle, int index, StringBuilder name, int bytes, out int required);

    internal static void Start()
    {
        Id = File.ReadAllText(Path.Combine(Lab, ".visual-check"));
        Viewer = Role == "A" && File.Exists(Path.Combine(Root, "live"));
        var desktop = new StringBuilder(128);
        if (!Guid.TryParseExact(Id, "N", out _) || Role is not ("A" or "B") ||
            !string.Equals(Path.TrimEndingDirectorySeparator(Lab), Path.Combine(Path.GetTempPath(), "FrostBound-Visual-" + Id), StringComparison.OrdinalIgnoreCase) ||
            !GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()), 2, desktop, desktop.Capacity * 2, out _) ||
            (Viewer ? Application.isBatchMode
                    : desktop.ToString() != "FrostBound-" + Id || !Application.isBatchMode) ||
            SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            throw new InvalidOperationException("VisualProbe requires the runner's private desktop, test folder and graphics device.");

        var patches = new HarmonyLib.Harmony("FrostBound.VisualChecks");
        Directory.CreateDirectory(Path.Combine(Saves, "Survival"));
        Directory.CreateDirectory(Path.Combine(Local, "Survival"));
        patches.Patch(AccessTools.Method(typeof(DataPath), "Init"), postfix: new HarmonyMethod(typeof(Profile), nameof(Redirect)));
        patches.Patch(AccessTools.Method(typeof(DataPath), "GetBaseFolderPath"), prefix: new HarmonyMethod(typeof(Profile), nameof(BaseFolder)));
        Redirect();
        Check();

        // uConsole bypasses PersistentDataPath and uses the real LocalLow
        // folder. Test copies neither import nor overwrite console history.
        var skip = new HarmonyMethod(typeof(Profile), nameof(SkipConsoleFile));
        foreach (var type in new[] { typeof(uConsoleHistory), typeof(uConsoleLog) })
        {
            patches.Patch(AccessTools.Method(type, "Restore"), prefix: skip);
            patches.Patch(AccessTools.Method(type, "Save"), prefix: skip);
        }

        // Wwise has an output independent of Unity's AudioListener. Stop output
        // before the boot sequence and again if the game reactivates audio.
        var silence = new HarmonyMethod(typeof(Profile), nameof(Silence));
        patches.Patch(AccessTools.Method(typeof(AkSoundEngineInitialization), "InitializeSoundEngine"), postfix: silence);
        patches.Patch(AccessTools.Method(typeof(AkSoundEngineController), "ActivateAudio"), postfix: silence);
        Silence();
        // An invite accepted during a run must not start a Steam lobby search.
        patches.Patch(AccessTools.Method(Rooms, "Browse"), prefix: new HarmonyMethod(typeof(Profile), nameof(BlockBrowse)));
        // Observe the exact boundary. On some runs MelonLoader receives its
        // quit notification first, so a zero exit code alone can hide the race.
        patches.Patch(AccessTools.Method(typeof(Il2CppTLD.Platform.SteamPlatformProvider), "Shutdown"),
            prefix: new HarmonyMethod(typeof(Profile), nameof(BeforeSteamShutdown)) { priority = Priority.Last });
        Log($"START {Role} pid={Environment.ProcessId} desktop={desktop} batch={Application.isBatchMode} graphics={SystemInfo.graphicsDeviceType}");
        Signal("isolated");
    }

    static bool SkipConsoleFile() => false;

    static void BeforeSteamShutdown() => Log($"BEFORE Steam shutdown listener={Listening}");

    static bool BlockBrowse()
    {
        Log("ERROR Unexpected Steam lobby search");
        return false;
    }

    static void Silence()
    {
        if (!AkSoundEngine.IsInitialized()) return;
        var volume = AkSoundEngine.SetOutputVolume(0, 0f);
        var suspend = AkSoundEngine.Suspend(true, false);
        Silent = volume == AKRESULT.AK_Success && suspend == AKRESULT.AK_Success;
        Log($"Wwise silent={Silent} volume={volume} suspend={suspend}");
    }

    static void Redirect()
    {
        DataPath.m_Path = Saves;
        DataPath.m_PathNoSync = Local;
        DataPath.m_PathSurvival = Path.Combine(Saves, "Survival");
        DataPath.m_PathNoSyncSurvival = Path.Combine(Local, "Survival");
    }

    static bool BaseFolder(ref string __result)
    {
        __result = Saves;
        return false;
    }

    internal static void Check()
    {
        if (DataPath.m_Path != Saves || DataPath.m_PathSurvival != Path.Combine(Saves, "Survival") ||
            DataPath.m_PathNoSync != Local || DataPath.m_PathNoSyncSurvival != Path.Combine(Local, "Survival"))
            throw new InvalidOperationException("Game profile escaped the test folder");
        Application.runInBackground = true;
        Application.targetFrameRate = Viewer ? 60 : 30;
        AudioListener.volume = 0;
        AudioListener.pause = true;
    }

    internal static void Log(string message) =>
        File.AppendAllText(Path.Combine(Root, "probe.log"), $"{DateTime.UtcNow:HH:mm:ss.fff} {message}\n");
    internal static void Signal(string name) => File.WriteAllText(Path.Combine(Root, name), "1");
    internal static bool PeerReady(string name) => File.Exists(Path.Combine(Peer, name));
}
