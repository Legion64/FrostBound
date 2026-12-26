using System.Diagnostics;
using System.IO.Pipes;
using System.Reflection;
using FrostBound.VisualChecks;
using FrostBoundClient;
using FrostBoundServer;
using HarmonyLib;
using Il2Cpp;
using Il2CppTLD.Gameplay;
using Il2CppTLD.Scenes;
using MelonLoader;
using UnityEngine;
using Client = FrostBound.Client;
using static FrostBound.VisualChecks.Profile;

[assembly: MelonInfo(typeof(VisualProbe), "FrostBound Visual Probe", "0.0.1", "Local checks")]
[assembly: MelonGame("Hinterland", "TheLongDark")]
[assembly: MelonPriority(-1000)]
[assembly: HarmonyDontPatchAll]

namespace FrostBound.VisualChecks;

public sealed class VisualProbe : MelonMod
{
    // Keep test entry points out of the shipping mod and its protocol.
    static readonly Type Main = typeof(Client).Assembly.GetType("FrostBound.ModMain", true);
    static readonly FieldInfo ClientField = Main.GetField("Client");
    static readonly Func<string> Scene = Main.GetMethod("GetCurrentSceneName").CreateDelegate<Func<string>>();
    static Client Player => (Client)ClientField.GetValue(null);

    enum Phase { Boot, Connect, Load, Meet, Capture, Live, Finish, Leave, Done }
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly Capture camera = new();
    readonly BowDemo archery = new();
    long Now => clock.ElapsedMilliseconds;
    Phase phase;
    long start, brightness, menu, returned;
    Task<string> invitation;
    int step, frames;
    float elapsed;
    bool sent, shot, ready;
    int thumbnailFrames;
    bool live;
    long nextCommand;
    int lastHour = -1;
    string request, command = "match", lastPose;

    void Enter(Phase next)
    {
        Log($"PHASE {next} at {Now} ms");
        phase = next;
        start = Now;
    }

    public override void OnInitializeMelon()
    {
        Profile.Start();
        live = File.Exists(Path.Combine(Root, "live"));
        MelonEvents.OnApplicationDefiniteQuit.Subscribe(() => Log($"SHUTDOWN listener={Listening}"), -100);
        ready = true;
    }

    public override void OnUpdate()
    {
        if (!ready || phase == Phase.Done) return;
        try
        {
            Check();
            if (File.Exists(Path.Combine(Root, "stop"))) throw new OperationCanceledException("Runner stopped");
            if (Now < 6000) return;
            if (!Silent) throw new InvalidOperationException("Wwise did not enter silent mode");
            if (phase >= Phase.Load && Application.isBatchMode)
            {
                // Without presentation Unity never completes the thumbnail's
                // end-of-frame wait. Abort only that picture in our isolated save.
                if (!SaveGameSystem.IsWaitingForScreenshot()) thumbnailFrames = 0;
                else if (++thumbnailFrames == 5)
                {
                    SaveGameSystem.AbortScreenshot();
                    Log("Skipped batch-mode save thumbnail");
                }
            }
            switch (phase)
            {
                case Phase.Boot: JoinFromMenu(); break;
                case Phase.Connect: Connect(); break;
                case Phase.Load: WaitForWorld(); break;
                case Phase.Meet: Meet(); break;
                case Phase.Capture: Exchange(); break;
                case Phase.Live: Demonstrate(); break;
                case Phase.Finish: Finish(); break;
                case Phase.Leave: WaitForExit(); break;
            }
        }
        catch (Exception e)
        {
            Log($"ERROR {phase} {e}");
            Quit();
        }
    }

    void JoinFromMenu()
    {
        if (InterfaceManager.IsPanelEnabled<Panel_Boot>() && InterfaceManager.TryGetPanel<Panel_Boot>(out var boot))
        {
            boot.m_HoldLoadingUntilInputGiven = false;
            if (Now > 14500 && boot.m_SceneLoaded) boot.ReadyToActivateScene = true;
            return;
        }
        if (Scene() == "MainMenu" && GameManager.AreControlsLockedForIntro() && (MoviePlayer.IsPlaying() || MoviePlayer.IsPaused()))
        {
            MoviePlayer.Stop();
            return;
        }
        if (!GameManager.IsMainMenuActive()) return;
        if (InterfaceManager.IsBrightnessCalibrationActive() && InterfaceManager.TryGetPanel<Panel_OptionsMenu>(out var options))
        {
            if (brightness == 0) brightness = Now;
            if (Now - brightness > 2000 && Now - brightness < 4000)
            {
                brightness = Now - 4000;
                options.OnConfirmBrightnessSettings();
            }
            else if (Now - brightness > 6500 && Now - brightness < 8500)
            {
                brightness = Now - 8500;
                options.OnConfirmBrightness();
            }
            else if (Now - brightness > 12500) throw new TimeoutException("Brightness calibration");
            return;
        }
        if (!InterfaceManager.IsPanelEnabled<Panel_MainMenu>() || !InterfaceManager.TryGetPanel<Panel_MainMenu>(out var panel) ||
            panel.ProfileIsLoading() || !panel.HasFadedIn() || InterfaceManager.IsPanelEnabled<Panel_Confirmation>()) return;
        if (menu == 0)
        {
            menu = Now;
            Signal("menu");
        }
        if (Now - menu < 1000 || (!live && (!PeerReady("menu") || (Role == "B" && !PeerReady("connected"))))) return;
        if (!Path.GetFullPath(FilesManager.s_SaveDirectory).StartsWith(DataRoot(), StringComparison.OrdinalIgnoreCase) ||
            Player.m_IsReady || Player.m_Instance.IsRunning)
            throw new InvalidOperationException("Unsafe save directory or existing connection");
        SaveGameSystem.SetCurrentSaveInfo(Episode.One, SaveSlotType.SANDBOX, SaveGameSlots.GetUnusedGameId(), "sandbox1");
        MenuHook.OnMultiplayerPressed();
        int port = (int)AccessTools.Method(typeof(Client), "BindRoomClient").Invoke(Player, null);
        invitation = Invite(port);
        Enter(Phase.Connect);
    }

    static string DataRoot() => Path.Combine(Root, "Saves") + Path.DirectorySeparatorChar;

    static async Task<string> Invite(int port)
    {
        using var pipe = new NamedPipeClientStream(".", $"FrostBound-Visual-{Id}-{Role}",
            PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        await pipe.ConnectAsync(18000).ConfigureAwait(false);
        using var reader = new StreamReader(pipe);
        using var writer = new StreamWriter(pipe) { AutoFlush = true };
        await writer.WriteLineAsync(port.ToString()).ConfigureAwait(false);
        return await reader.ReadLineAsync().ConfigureAwait(false);
    }

    void Connect()
    {
        if (!invitation.IsCompleted) return;
        var reply = invitation.GetAwaiter().GetResult().Split(' ');
        invitation = null;
        Player.m_MyEndPoint = Player.m_Instance.Connect("127.0.0.1", int.Parse(reply[0]), reply[1]);
        Signal("connected");
        Enter(Phase.Load);
    }

    static Comps.NetworkPlayer Other() => PlayersManager.GetPlayer(1 - Player.GetMyId());

    void WaitForWorld()
    {
        if (Scene() != "LakeRegion") return;
        if (InterfaceManager.TryGetPanel<Panel_Loading>(out var loading) && loading.IsEnabled())
        {
            if (loading.HasFinishedLoading() && loading.HasFinishedHolding() && loading.m_LabelContinueAlpha > 0)
                loading.m_ContinueToGame = true;
            return;
        }
        if (!Player.m_IsReady || PlayersManager.s_Players.Count != 2 || Minimalizer.s_LoadingFlag ||
            !File.Exists(Path.Combine(Lab, "Session", "both")) || !GameManager.m_PlayerObject ||
            GameManager.s_IsGameplaySuspended || !InterfaceManager.IsPanelEnabled<Panel_HUD>()) return;
        var other = Other();
        if (!other || !other.gameObject.activeInHierarchy || !other.m_Animator) return;
        foreach (var avatar in PlayersManager.s_Players)
            avatar.m_Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        Log($"ALIVE LakeRegion id={Player.GetMyId()} remote={other.m_PlayerID}");
        Signal("ready");
        Enter(Phase.Meet);
    }

    void Meet()
    {
        if ((!live && !PeerReady("ready")) || Now - start < 4500 || GameManager.AreControlsLockedForIntro()) return;
        var point = new Vector3(60.96f, 7.72f, 317.28f);
        var position = Role == "A" ? point + Vector3.right * 3.4f : point;
        var direction = Role == "A" ? -Vector3.right : Vector3.right;
        GameManager.GetPlayerManagerComponent().TeleportPlayer(position, Quaternion.LookRotation(direction));
        Signal("meeting");
        Enter(live ? Phase.Live : Phase.Capture);
    }

    void Demonstrate()
    {
        if (!Player.m_IsReady)
        {
            if (Viewer) { Quit(); return; }
            throw new IOException("Local room disconnected");
        }
        bool exit = Viewer && Input.GetKeyDown(KeyCode.F10);
        if (!exit && Now < nextCommand) return;
        nextCommand = Now + 100;
        if (exit || File.Exists(Path.Combine(Root, "leave")))
        {
            ClientSend.SendHoldingGear("", 0);
            Signal("complete");
            Enter(Phase.Leave);
            MenuHook.OnDisconnectConfirmed(MenuHook.SavingFlag.ToMenu);
            return;
        }
        var sky = GameManager.GetUniStorm();
        if (sky && (int)(sky.m_NormalizedTime * 24) != lastHour)
        {
            lastHour = (int)(sky.m_NormalizedTime * 24);
            Log($"LIGHTING hour={lastHour} intensity={sky.GetTimeOfDayIntensity()}");
        }
        Capture.LiveScreenshot();
        if (Viewer)
        {
            UpdateViewerFlashlight();
            var data = Other().m_VisualData;
            string observed = $"{data.m_GearInHands} {data.m_GearVariant}";
            if (lastPose != observed) Log("RECEIVED " + observed);
            lastPose = observed;
            return;
        }
        string path = Path.Combine(Root, "command");
        if (File.Exists(path))
        {
            string message = File.ReadAllText(path).Trim();
            if (message != request)
            {
                request = message;
                string label = message.Split(' ')[0];
                if (Pose.Live(label, 0).Label != null)
                {
                    command = label;
                    start = Now;
                    lastPose = null;
                    Log("COMMAND " + command);
                    if (command is "bow-shot" or "bow-loop")
                        archery.Start(Now, command == "bow-loop" ? 8 : 1);
                }
            }
        }
        if (command is "bow-shot" or "bow-loop")
        {
            archery.Tick(Now, Other().transform.position);
            return;
        }
        if (archery.Active && !archery.Stop()) return;
        var pose = Pose.Live(command, Now - start);
        if (lastPose == pose.Label) return;
        ClientSend.SendHoldingGear(pose.Gear, pose.Variant);
        lastPose = pose.Label;
        Log("SENT " + pose.Label);
    }

    GearItem viewerLight;
    long switchOn, equipDeadline;
    string lastLight;

    // Only the playable preview receives an inventory item. Let normal
    // gameplay send its real state and leave subsequent input to the player.
    void UpdateViewerFlashlight()
    {
        string give = Path.Combine(Root, "give-flashlight");
        if (!viewerLight && !File.Exists(give)) return;
        try
        {
            var manager = GameManager.GetPlayerManagerComponent();
            if (File.Exists(give))
            {
                File.Delete(give);
                // The preview always starts on the first night of a new save.
                AuroraManager.m_ForceDisable = false;
                const string name = "GEAR_Flashlight";
                var inventory = GameManager.GetInventoryComponent();
                viewerLight = inventory.GearInInventory(name, 1);
                if (!viewerLight)
                {
                    viewerLight = GearItem.InstantiateGearItem(name);
                    if (!viewerLight) throw new InvalidOperationException("Flashlight prefab missing");
                    viewerLight.CompleteSpawnFromCONSOLE();
                    viewerLight.SetNormalizedHP(1f, false);
                    inventory.AddGear(viewerLight, true);
                }
                if (manager.m_ItemInHands != viewerLight) manager.EquipItem(viewerLight, false);
                switchOn = Now + 1600;
                equipDeadline = Now + 20000;
            }
            var lamp = viewerLight.m_FlashlightItem;
            var aurora = GameManager.GetAuroraManager();
            bool held = manager.m_ItemInHands == viewerLight;
            if (switchOn != 0 && Now > equipDeadline)
            {
                Log("Viewer flashlight timed out waiting for power or equip");
                switchOn = 0;
            }
            if (switchOn != 0 && held && Now >= switchOn && aurora && aurora.AuroraIsActive())
            {
                lamp.DoRecharge(Math.Max(24f, lamp.m_RechargeTime));
                if (lamp.GetNormalizedCharge() > 0)
                {
                    switchOn = 0;
                    if (lamp.m_State == FlashlightItem.State.Off) lamp.TurnOn();
                }
            }
            string status = $"held={held} state={lamp.m_State} charge={lamp.GetNormalizedCharge():F1} " +
                $"aurora={aurora && aurora.AuroraIsActive()} weather={GameManager.GetWeatherComponent().m_CurrentWeatherStage}";
            if (lastLight != status) Log("VIEWER " + status);
            lastLight = status;
        }
        catch (Exception e)
        {
            Log("Viewer flashlight failed " + e);
            viewerLight = null;
        }
    }

    void Exchange()
    {
        if (!PeerReady("meeting")) return;
        var other = Other();
        var pose = Pose.Steps[step];
        if (!Player.m_IsReady || !other || !other.gameObject.activeInHierarchy || Scene() != "LakeRegion")
            throw new InvalidOperationException("Lost the remote player");
        if (!sent)
        {
            var distance = Vector3.Distance(GameManager.GetPlayerTransform().position, other.transform.position);
            if (step == 0 && (Now - start < 3000 || distance < 2.6f || distance > 4.5f)) return;
            // The avatar pixel check needs a red jacket. Leave the random starting inventory intact.
            if (step == 0)
            {
                var clothes = PlayersManager.m_LocalPlayerData.m_ClothingData.GetCopy();
                clothes.m_Body = "GEAR_SkiJacket";
                clothes.m_BodyDamage = 0;
                ClientSend.SendClothing(clothes);
            }
            ClientSend.SendHoldingGear(pose.Gear, pose.Variant);
            start = Now;
            sent = true;
        }
        if (Now - start > 15000) throw new TimeoutException("Waiting for " + pose.Label);
        if (!shot)
        {
            if (other.m_VisualData.m_GearInHands != pose.Gear || other.m_VisualData.m_GearVariant != pose.Variant ||
                !other.m_Animator.isInitialized || Time.deltaTime <= 0 || Time.deltaTime > .16f)
            {
                elapsed = 0;
                frames = 0;
                return;
            }
            elapsed += Time.deltaTime;
            if (++frames < 15 || elapsed < 1) return;
            camera.Take(other, pose);
            Signal(pose.Label + ".done");
            shot = true;
        }
        // Both observers must finish the same state before either advances.
        if (!PeerReady(pose.Label + ".done")) return;
        sent = shot = false;
        elapsed = 0;
        frames = 0;
        if (++step == Pose.Steps.Length)
        {
            camera.Dispose();
            Signal("complete");
            Enter(Phase.Finish);
        }
    }

    void Finish()
    {
        if (!PeerReady("complete") || Now - start < (Role == "A" ? 4000 : 1400)) return;
        Enter(Phase.Leave);
        MenuHook.OnDisconnectConfirmed(MenuHook.SavingFlag.ToMenu);
    }

    void WaitForExit()
    {
        if (Now - start > 41000) throw new TimeoutException("Waiting for save and main menu");
        if (Player.m_IsReady || Scene() != "MainMenu" || Minimalizer.s_LoadingFlag ||
            InterfaceManager.IsPanelLoadingEnabledOrLoading() || !InterfaceManager.IsPanelEnabled<Panel_MainMenu>()) return;
        if (returned == 0) returned = Now;
        if (Now - returned < 4000) return;
        if (!Listening) throw new InvalidOperationException("Steam invite listener missing before quit");
        Log("RETURNED MainMenu listener=True");
        Quit();
    }

    void Quit()
    {
        Enter(Phase.Done);
        camera.Dispose();
        Application.Quit();
    }
}
