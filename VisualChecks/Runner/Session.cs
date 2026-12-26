using FrostBoundServer;
using NAudio.CoreAudioApi;
using System.Diagnostics;
using System.IO.Pipes;
using System.Security.Cryptography;
using static FrostBoundServer.DataStr;

namespace FrostBound.VisualChecks;

internal sealed partial class Session(string id, string output, Report report)
{
    readonly string lab = Path.Combine(Path.GetTempPath(), "FrostBound-Visual-" + id);
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly List<Player> games = [];
    string SessionDir => Path.Combine(lab, "Session");

    sealed record Player(string Role, string Directory, Process Process, ClientResult Result)
    {
        public string Qa => Path.Combine(Directory, "QA");
        public bool Has(string name) => File.Exists(Path.Combine(Qa, name));

        public void CheckStartup()
        {
            if (Has("isolated")) return;
            var log = Path.Combine(Directory, "MelonLoader", "Latest.log");
            if (!File.Exists(log)) return;
            using var stream = File.Open(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            while (reader.ReadLine() is { } line)
                if (line.Contains("[ERROR]")) throw new InvalidOperationException($"{Role} loader failed: {line}");
        }
    }

    void Log(string message)
    {
        Console.WriteLine(message);
        File.AppendAllText(Path.Combine(output, "host.log"), $"{DateTime.UtcNow:HH:mm:ss.fff} {message}\n");
    }

    // Share the random session key with just this user's two clients. Never
    // write the key to a command line, test result or log.
    async Task<int> Invite(Server server, string role, CancellationToken stop)
    {
        using var pipe = new NamedPipeServerStream($"FrostBound-Visual-{id}-{role}", PipeDirection.InOut, 1,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        await pipe.WaitForConnectionAsync(stop);
        using var reader = new StreamReader(pipe);
        using var writer = new StreamWriter(pipe) { AutoFlush = true };
        if (!ushort.TryParse(await reader.ReadLineAsync(stop), out var port) || port == 0)
            throw new InvalidDataException("Invalid client port");
        if (role == "A") server.ExpectRoomOwner(port);
        await writer.WriteLineAsync($"{server.m_Instance.LocalPort} {server.SessionKey}");
        return port;
    }

    void Start(GameDesktop desktop, string role)
    {
        string directory = Path.Combine(lab, role);
        var process = desktop.Start(directory);
        var result = new ClientResult { Pid = process.Id };
        games.Add(new Player(role, directory, process, result));
        report.Clients.Add(role, result);
        Log($"Started {role} on private desktop, PID {process.Id}");
    }

    void CheckDesktop(MMDeviceEnumerator devices)
    {
        int foreground = GameDesktop.ForegroundPid();
        foreach (var game in games)
            if (!game.Process.HasExited && game.Process.Id == foreground)
            {
                report.FocusTaken = true;
                throw new InvalidOperationException("Test game took foreground focus");
            }

        // The Unity listener and Wwise are silenced in the probe. Independently
        // mute only our live PIDs on Windows, including any new render sessions.
        foreach (var device in devices.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
        using (device)
        {
            var sessions = device.AudioSessionManager.Sessions;
            for (int i = 0; i < sessions.Count; i++)
            {
                using var audio = sessions[i];
                var pid = audio.GetProcessID;
                var game = games.Find(g => g.Process.Id == pid);
                if (game == null || game.Process.HasExited || audio.IsSystemSoundsSession) continue;
                if (!audio.SimpleAudioVolume.Mute) audio.SimpleAudioVolume.Mute = true;
                if (!audio.SimpleAudioVolume.Mute) throw new InvalidOperationException($"Could not mute {game.Role}");
                game.Result.MuteSamples++;
                game.Result.Peak = Math.Max(game.Result.Peak, audio.AudioMeterInformation.MasterPeakValue);
            }
        }
    }

    static string Signature(string file)
    {
        using var data = File.OpenRead(file);
        return $"{file} {File.GetLastWriteTimeUtc(file).Ticks} {Convert.ToHexString(SHA256.HashData(data))}";
    }

    static string[] ConsoleSignatures()
    {
        string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "LocalLow", "Hinterland", "TheLongDark");
        return new[] { "ConsoleLog", "ConsoleHistory" }.Select(name => Path.Combine(root, name)).Where(File.Exists).Select(Signature).ToArray();
    }

    static string[] SaveSignatures()
    {
        string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Hinterland", "TheLongDark");
        return new[] { "Survival", "ServerSaves" }.Select(dir => Path.Combine(root, dir))
            .Where(Directory.Exists).SelectMany(dir => Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
            .Order(StringComparer.Ordinal).Select(Signature).ToArray();
    }

    void ValidateLab()
    {
        if (!Guid.TryParseExact(id, "N", out _) || File.ReadAllText(Path.Combine(lab, ".visual-check")) != id ||
            !Path.GetFullPath(AppContext.BaseDirectory).StartsWith(Path.Combine(lab, "src") + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Use Run.ps1 to create a fresh test folder");
    }

    internal void Run()
    {
        ValidateLab();
        if (Process.GetProcessesByName("tld").Length != 0) throw new InvalidOperationException("Close the running game first");
        var before = SaveSignatures();
        var console = ConsoleSignatures();
        report.SavesChecked = before.Length;
        try
        {
            using var desktop = new GameDesktop(id);
            Directory.CreateDirectory(SessionDir);
            FilesManager.s_DataDirectory = Path.Combine(lab, "A", "Mods", "SkyModData");
            FilesManager.SetSavesFolder(SessionDir);
            using var server = new Server(new ServerConfig
            {
                m_WorldName = "Camp", m_ServerName = "Visual check", m_Seed = 23, m_MaxPlayers = 2,
                m_ExperienceMode = "Pilgrim", m_GameMode = "Sandbox", m_SceneToSpawn = "LakeRegion", m_VoicePort = 0
            });
            server.StartServer(0, maxPlayers: 2);
            using var stop = new CancellationTokenSource();
            using var devices = new MMDeviceEnumerator();
            var invites = new[] { Invite(server, "A", stop.Token), Invite(server, "B", stop.Token) };
            try
            {
                Start(desktop, "A");
                long nextCheck = 0;
                while (clock.Elapsed.TotalSeconds < 210)
                {
                    server.Update();
                    if (clock.ElapsedMilliseconds >= nextCheck)
                    {
                        nextCheck = clock.ElapsedMilliseconds + 100;
                        CheckDesktop(devices);
                        foreach (var task in invites)
                            if (task.IsFaulted) task.GetAwaiter().GetResult();
                        foreach (var game in games)
                        {
                            game.CheckStartup();
                            if (game.Process.HasExited && (game.Process.ExitCode != 0 || !game.Has("complete")))
                                throw new InvalidOperationException($"{game.Role} stopped early, exit {game.Process.ExitCode}");
                        }
                        if (games.Count == 1 && games[0].Has("isolated")) Start(desktop, "B");
                        if (!report.BothAlive && invites.All(t => t.IsCompletedSuccessfully) &&
                            Enumerable.Range(0, 2).All(i => server.GetClient(i) != null &&
                                server.m_PlayersData.GetPlayer(i) is { m_Scene: "LakeRegion", m_GamePlayState: PlayerData.GamePlayState.Alive }))
                        {
                            report.BothAlive = true;
                            Log("Two players alive in LakeRegion over loopback");
                            File.WriteAllText(Path.Combine(SessionDir, "both"), "1");
                        }
                        if (games.Count == 2 && games.All(g => g.Process.HasExited)) return;
                    }
                    Thread.Sleep(3);
                }
                throw new TimeoutException("Two-client run exceeded 210 seconds");
            }
            finally
            {
                stop.Cancel();
                foreach (var player in games)
                    if (!player.Process.HasExited) File.WriteAllText(Path.Combine(player.Qa, "stop"), "1");
                foreach (var player in games)
                    if (!player.Process.WaitForExit(player.Has("isolated") ? 15000 : 1500))
                        report.Errors.Add(player.Role + " did not exit normally");
            }
        }
        finally
        {
            // The job is closed before copying diagnostics, even on timeout.
            foreach (var game in games)
            {
                using var process = game.Process;
                if (process.WaitForExit(5000)) game.Result.ExitCode = process.ExitCode;
                var saved = new FileInfo(Path.Combine(game.Qa, "Saves", "Survival", "sandbox1"));
                game.Result.SaveBytes = saved.Exists ? saved.Length : 0;
                Log($"{game.Role} exit={game.Result.ExitCode} save={game.Result.SaveBytes} bytes muted={game.Result.MuteSamples} peak={game.Result.Peak}");
                var dest = Directory.CreateDirectory(Path.Combine(output, game.Role)).FullName;
                foreach (var file in Directory.EnumerateFiles(game.Qa).Where(p => Path.GetExtension(p) is ".log" or ".png"))
                    File.Copy(file, Path.Combine(dest, Path.GetFileName(file)));
                string loader = Path.Combine(game.Directory, "MelonLoader", "Latest.log");
                if (File.Exists(loader)) File.Copy(loader, Path.Combine(dest, "loader.log"));
            }
            report.SavesUnchanged = before.SequenceEqual(SaveSignatures());
            report.ConsoleUnchanged = console.SequenceEqual(ConsoleSignatures());
            report.ElapsedSeconds = Math.Round(clock.Elapsed.TotalSeconds, 2);
        }
    }
}
