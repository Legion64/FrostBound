using FrostBoundServer;
using NAudio.CoreAudioApi;
using static FrostBoundServer.DataStr;

namespace FrostBound.VisualChecks;

internal sealed partial class Session
{
    float previewHour = 1;
    void CheckScreenshot(string role, string qa, ref string? pendingShot)
    {
        string request = Path.Combine(output, role == "A" ? "viewer-shot" : "screenshot");
        if (pendingShot == null && File.Exists(request))
        {
            string id = File.ReadAllText(request);
            File.Delete(request);
            if (!Guid.TryParseExact(id, "N", out _)) return;
            File.WriteAllText(Path.Combine(qa, "screenshot"), "");
            pendingShot = id;
        }
        if (pendingShot == null) return;
        string image = Path.Combine(qa, "camera.png");
        string failed = Path.Combine(qa, "camera-failed");
        if (File.Exists(image))
        {
            string folder = Directory.CreateDirectory(Path.Combine(output, role)).FullName;
            string path = Path.Combine(folder, $"camera-{pendingShot}.png");
            File.Copy(image, path + ".tmp");
            File.Move(path + ".tmp", path);
            File.Delete(image);
            Log($"Saved {role}/camera-{pendingShot}.png");
        }
        else if (File.Exists(failed))
        {
            File.Delete(failed);
            Log($"Camera capture failed. See {role} probe log.");
        }
        else return;
        pendingShot = null;
    }

    // Set only the lighting clock in this disposable room. Let the normal
    // server tick advance elapsed time and deliver the clock to both games.
    void UpdateLighting(Timeline timeline)
    {
        timeline.m_TODInHours = previewHour;
        timeline.m_TODTimeNormalized = previewHour / 24f;
    }

    // Commands are data only. Never interpret a console command or path from
    // the operator. Publish the server's observed state, not just the request.
    void ForwardCommand(Player actor, ref string previous)
    {
        string path = Path.Combine(output, "command.txt");
        if (!File.Exists(path)) return;
        string request;
        try { request = File.ReadAllText(path).Trim(); }
        catch (IOException) { return; }
        if (request == previous) return;
        previous = request;
        var command = request.Split(' ')[0];
        if (Pose.Live(command, 0) == default) return;
        string file = Path.Combine(actor.Qa, "command");
        File.WriteAllText(file + ".tmp", request);
        File.Move(file + ".tmp", file, true);
        Log("Requested " + command);
    }

    internal void RunLive()
    {
        ValidateLab();
        using var desktop = new GameDesktop(id);
        Directory.CreateDirectory(SessionDir);
        FilesManager.s_DataDirectory = Path.Combine(lab, "B", "Mods", "SkyModData");
        FilesManager.SetSavesFolder(SessionDir);
        using var server = new Server(new ServerConfig
        {
            m_WorldName = "LocalPreview", m_ServerName = "Local preview", m_Seed = 23, m_MaxPlayers = 2,
            m_ExperienceMode = "Pilgrim", m_GameMode = "Sandbox", m_SceneToSpawn = "LakeRegion", m_VoicePort = 0
        });
        server.StartServer(0, maxPlayers: 2);
        server.m_Rules.m_Fatigue = server.m_Rules.m_Hunger = server.m_Rules.m_Thirst = server.m_Rules.m_Cold = false;
        server.m_Rules.m_CanUseTransitions = false;
        using var stop = new CancellationTokenSource();
        using var devices = new MMDeviceEnumerator();
        var actorInvite = Invite(server, "B", stop.Token);
        var viewerInvite = Invite(server, "A", stop.Token);
        File.WriteAllText(Path.Combine(lab, "B", "QA", "live"), "1");
        Start(desktop, "B");
        var actor = games.Single();
        string viewerDir = Path.Combine(lab, "A");
        string viewerQa = Path.Combine(viewerDir, "QA");
        File.WriteAllText(Path.Combine(viewerQa, "live"), "1");
        // Stagger loader initialization so the games do not contend for
        // startup resources. Only the background process is monitored for focus.
        while (!actor.Has("isolated"))
        {
            actor.CheckStartup();
            if (actor.Process.HasExited || clock.Elapsed.TotalMinutes > 2)
                throw new IOException("Background game failed to start");
            CheckDesktop(devices);
            Thread.Sleep(100);
        }
        using var viewer = desktop.Start(viewerDir, viewer: true);
        Log($"Interactive viewer PID {viewer.Id}");
        var active = Path.Combine(output, "active");
        string request = "", observed = "", lighting = "";
        string? viewerShot = null, actorShot = null, viewerHeld = null;
        bool powerFlashlight = false;
        int actorId = -1;
        try
        {
            File.WriteAllText(active, id);
            long nextCheck = 0;
            while (true)
            {
                UpdateLighting(server.m_Timeline);
                server.Update();
                Thread.Sleep(4);
                if (clock.ElapsedMilliseconds < nextCheck) continue;
                nextCheck = clock.ElapsedMilliseconds + 150;
                CheckDesktop(devices);
                actor.CheckStartup();
                if (viewer.HasExited)
                {
                    if (!report.BothAlive || viewer.ExitCode != 0) throw new IOException($"Viewer stopped, exit {viewer.ExitCode}");
                    break;
                }
                if (actor.Process.HasExited) throw new IOException("Background game stopped unexpectedly");
                if (viewerInvite.IsFaulted) viewerInvite.GetAwaiter().GetResult();
                if (actorInvite.IsFaulted) actorInvite.GetAwaiter().GetResult();
                if (File.Exists(Path.Combine(output, "stop"))) break;
                var lightFile = Path.Combine(output, "lighting.txt");
                string mode = File.Exists(lightFile) ? File.ReadAllText(lightFile).Trim() : "night";
                if (mode != lighting && mode is "day" or "night")
                {
                    lighting = mode;
                    previewHour = mode == "night" ? 1 : 12;
                    Log($"Lighting {mode} {previewHour:00}:00");
                }
                if (!report.BothAlive)
                {
                    if (clock.Elapsed.TotalMinutes > 15) throw new TimeoutException("Local preview connection timed out");
                    if (!actorInvite.IsCompletedSuccessfully || !viewerInvite.IsCompletedSuccessfully ||
                        !Enumerable.Range(0, 2).All(i => server.GetClient(i) != null &&
                            server.m_PlayersData.GetPlayer(i) is { m_Scene: "LakeRegion", m_GamePlayState: PlayerData.GamePlayState.Alive }))
                        continue;
                    report.BothAlive = true;
                    actorId = Enumerable.Range(0, 2).Single(i => server.GetClient(i).Port == actorInvite.Result);
                    File.WriteAllText(Path.Combine(SessionDir, "both"), "1");
                    Log("Both clients alive in LakeRegion");
                }
                if (server.m_Instance.ConnectedPeersCount < 2 || File.Exists(Path.Combine(viewerQa, "complete"))) break;
                ForwardCommand(actor, ref request);
                if (!actor.Has("meeting")) continue;
                CheckScreenshot("B", actor.Qa, ref actorShot);
                if (File.Exists(Path.Combine(viewerQa, "meeting")))
                {
                    CheckScreenshot("A", viewerQa, ref viewerShot);
                    string give = Path.Combine(output, "give-flashlight");
                    bool requested = File.Exists(give);
                    if (requested)
                    {
                        File.Delete(give);
                        powerFlashlight = true;
                        Log("Requested viewer flashlight under aurora");
                    }
                    if (powerFlashlight && lighting == "night" && !server.m_Weather.IsAurora())
                    {
                        // Start inside the aurora, past the weather transition.
                        server.m_Weather.SetNewWeatherSet(WeatherManager.WeatherType.ClearAurora, 2f);
                        server.m_Weather.UpdateEverySecond();
                        Log("Preview weather " + server.m_Weather.m_CurrentWeatherSetType);
                    }
                    if (requested)
                        File.WriteAllText(Path.Combine(viewerQa, "give-flashlight"), "1");
                    var hand = server.m_PlayersData.GetPlayer(1 - actorId).m_VisualData;
                    string current = $"{hand.m_GearInHands} {hand.m_GearVariant}";
                    if (viewerHeld != current) Log("Viewer holding " + current);
                    viewerHeld = current;
                }
                var held = server.m_PlayersData.GetPlayer(actorId).m_VisualData;
                string state = $"{held.m_GearInHands} {held.m_GearVariant}";
                if (observed == state) continue;
                observed = state;
                Log("Actor holding " + state);
            }
        }
        finally
        {
            File.Delete(active);
            stop.Cancel();
            if (!viewer.HasExited)
                File.WriteAllText(Path.Combine(viewerQa, File.Exists(Path.Combine(viewerQa, "meeting")) ? "leave" : "stop"), "1");
            if (!actor.Process.HasExited)
                File.WriteAllText(Path.Combine(actor.Qa, actor.Has("meeting") ? "leave" : "stop"), "1");
            var until = clock.Elapsed.TotalSeconds + 50;
            while ((!actor.Process.HasExited || !viewer.HasExited) && clock.Elapsed.TotalSeconds < until)
            {
                server.Update();
                Thread.Sleep(10);
            }
            Log($"Background game exited={actor.Process.HasExited} muted={actor.Result.MuteSamples} peak={actor.Result.Peak}");
            foreach (string role in new[] { "A", "B" })
            {
                var dest = Directory.CreateDirectory(Path.Combine(output, role));
                foreach (var file in Directory.EnumerateFiles(Path.Combine(lab, role, "QA"), "*.log"))
                    File.Copy(file, Path.Combine(dest.FullName, Path.GetFileName(file)));
                var loader = Path.Combine(lab, role, "MelonLoader", "Latest.log");
                if (File.Exists(loader)) File.Copy(loader, Path.Combine(dest.FullName, "loader.log"));
            }
            actor.Process.Dispose();
        }
    }
}
