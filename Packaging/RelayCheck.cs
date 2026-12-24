using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

internal enum RelayState
{
    Checking = 10, Ready, Offline, NoSession, NoGame, Unsupported, Unavailable, Timeout, InGame, Unknown
}

internal static class RelayCheck
{
    // Do not load arbitrary code from a user-selected folder. This is the
    // Valve-signed x64 Steam API shipped with the supported TLD 2.61 build.
    const string SteamHash = "1DB3FD414039D3E5815A5721925DD2E0A3A9F2549603C6CAB7C49B84966A1AF3";
    const string Api = "steam_api64.dll";

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr LoadLibraryEx(string path, IntPtr file, uint flags);
    [DllImport(Api)] static extern byte SteamAPI_IsSteamRunning();
    [DllImport(Api)] static extern byte SteamAPI_Init();
    [DllImport(Api)] static extern void SteamAPI_Shutdown();
    [DllImport(Api)] static extern void SteamAPI_RunCallbacks();
    [DllImport(Api)] static extern IntPtr SteamAPI_SteamUser_v021();
    [DllImport(Api)] static extern byte SteamAPI_ISteamUser_BLoggedOn(IntPtr user);
    [DllImport(Api)] static extern IntPtr SteamAPI_SteamUtils_v010();
    [DllImport(Api)] static extern uint SteamAPI_ISteamUtils_GetAppID(IntPtr utils);
    [DllImport(Api)] static extern IntPtr SteamAPI_SteamNetworkingUtils_SteamAPI_v004();
    [DllImport(Api)] static extern void SteamAPI_ISteamNetworkingUtils_InitRelayNetworkAccess(IntPtr network);
    [DllImport(Api)] static extern int SteamAPI_ISteamNetworkingUtils_GetRelayNetworkStatus(IntPtr network, IntPtr details);

    // Runs in a short-lived child only. Never create an app ID file, change
    // the game's Steam state, create a lobby, or connect to another player.
    internal static RelayState Probe(string folder, string stopName)
    {
        try
        {
            string root = Path.GetFullPath(folder);
            if (!File.Exists(Path.Combine(root, "tld.exe"))) return RelayState.NoGame;
            if (Process.GetProcessesByName("tld").Length != 0) return RelayState.InGame;
            string dll = Path.Combine(root, @"tld_Data\Plugins\x86_64", Api);
            if (!File.Exists(dll)) return RelayState.Unsupported;
            using (var file = File.OpenRead(dll))
            using (var hash = SHA256.Create())
            {
                if (BitConverter.ToString(hash.ComputeHash(file)).Replace("-", "") != SteamHash)
                    return RelayState.Unsupported;
                if (LoadLibraryEx(dll, IntPtr.Zero, 0x800) == IntPtr.Zero) return RelayState.Unsupported;
            }
            if (SteamAPI_IsSteamRunning() == 0) return RelayState.Offline;
            string id = Path.Combine(root, "steam_appid.txt");
            if (!File.Exists(id) || new FileInfo(id).Length > 32 || File.ReadAllText(id).Trim() != "305620")
                return RelayState.NoSession;
            using (var stop = EventWaitHandle.OpenExisting(stopName))
            {
                if (stop.WaitOne(0)) return RelayState.Unknown;
                Directory.SetCurrentDirectory(root);
                if (SteamAPI_Init() == 0) return RelayState.NoSession;
                try
                {
                    IntPtr utils = SteamAPI_SteamUtils_v010(), user = SteamAPI_SteamUser_v021();
                    if (utils == IntPtr.Zero || user == IntPtr.Zero || SteamAPI_ISteamUtils_GetAppID(utils) != 305620)
                        return RelayState.NoSession;
                    if (SteamAPI_ISteamUser_BLoggedOn(user) == 0) return RelayState.Offline;
                    IntPtr network = SteamAPI_SteamNetworkingUtils_SteamAPI_v004();
                    if (network == IntPtr.Zero) return RelayState.Unsupported;
                    SteamAPI_ISteamNetworkingUtils_InitRelayNetworkAccess(network);
                    var clock = Stopwatch.StartNew();
                    while (clock.ElapsedMilliseconds < 15000)
                    {
                        SteamAPI_RunCallbacks();
                        if (SteamAPI_ISteamUser_BLoggedOn(user) == 0) return RelayState.Offline;
                        RelayState state = Classify(SteamAPI_ISteamNetworkingUtils_GetRelayNetworkStatus(network,IntPtr.Zero));
                        if (state != RelayState.Checking) return state;
                        if (stop.WaitOne(120)) return RelayState.Unknown;
                    }
                    return RelayState.Timeout;
                }
                finally { SteamAPI_Shutdown(); }
            }
        }
        catch (Exception) { return RelayState.Unknown; }
    }

    internal static RelayState Classify(int status)
    {
        if (status == 100) return RelayState.Ready;
        if (status <= -100) return RelayState.Unavailable;
        return RelayState.Checking;
    }

    internal static RelayState Run(string root, CancellationToken cancel)
    {
        if (String.IsNullOrEmpty(root)) return RelayState.NoGame;
        try
        {
            string name = @"Local\FrostBoundRelay-" + Guid.NewGuid().ToString("N");
            using (var stop = new EventWaitHandle(false, EventResetMode.ManualReset, name))
            using (cancel.Register(delegate { stop.Set(); }))
            {
                if (cancel.IsCancellationRequested) return RelayState.Unknown;
                var info = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,
                    "--check-sdr \"" + Path.Combine(root, "tld.exe") + "\" " + name) {
                    WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory,
                    UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden
                };
                using (var child = Process.Start(info))
                {
                    var timer = Stopwatch.StartNew();
                    while (!child.WaitForExit(100))
                    {
                        if (!cancel.IsCancellationRequested && timer.ElapsedMilliseconds < 19000) continue;
                        stop.Set();
                        if (!child.WaitForExit(1000)) child.Kill();
                        return RelayState.Timeout;
                    }
                    return Enum.IsDefined(typeof(RelayState),child.ExitCode) ?
                        (RelayState)child.ExitCode : RelayState.Unknown;
                }
            }
        }
        catch (Exception) { return RelayState.Unknown; }
    }

    internal static string Label(RelayState state)
    {
        switch (state)
        {
            case RelayState.Checking: return "Steam Relay  ·  Checking…";
            case RelayState.Ready: return "Steam Relay  ·  Ready";
            case RelayState.Offline: return "Steam Relay  ·  Steam offline";
            case RelayState.NoSession: return "Steam Relay  ·  Session unavailable. Check in game.";
            case RelayState.NoGame: return "Select the game folder to check Steam Relay.";
            case RelayState.InGame: return "Steam Relay  ·  Check in game with Insert";
            case RelayState.Unsupported: return "Steam Relay  ·  Unsupported Steam library";
            case RelayState.Unavailable: return "Steam Relay  ·  Unavailable";
            case RelayState.Timeout: return "Steam Relay  ·  Check timed out";
            default: return "Steam Relay  ·  Could not verify";
        }
    }
}

sealed partial class Launcher
{
    RelayState relay = RelayState.Checking;
    CancellationTokenSource relayCheck;
    async void CheckRelay()
    {
        if (relayCheck != null) relayCheck.Cancel();
        var current = relayCheck = new CancellationTokenSource();
        string selected = root;
        relay = RelayState.Checking;
        Invalidate();
        try
        {
            var result = await Task.Run(() => RelayCheck.Run(selected, current.Token));
            if (!IsDisposed && !current.IsCancellationRequested) { relay = result; Invalidate(); }
        }
        finally
        {
            if (relayCheck == current) relayCheck = null;
            current.Dispose();
        }
    }
}
