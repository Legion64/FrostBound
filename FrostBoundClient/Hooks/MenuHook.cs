using Il2Cpp;
using Il2CppSteamworks;
using Il2CppTLD.Gameplay;
using Il2CppTLD.Scenes;
using MelonLoader;
using FrostBoundClient;
using FrostBoundServer;
using System.Text;
using UnityEngine;

namespace FrostBound
{
    public class MenuHook
    {
        public static SandboxMenuOverride s_CurrenetMenuOverride = SandboxMenuOverride.Original;
        public static SavesMenuOverride s_CurrenetSavesOverride = SavesMenuOverride.Original;
        public static bool s_FrostBoundSettingsForced = false;
        public static int s_LastMultiplayerWorldSeed = 0;
        public static GameModeConfig s_LastMultiplayerGameMode = null;
        public static SavingFlag s_SavingFlag = SavingFlag.None;

        public enum SandboxMenuOverride
        {
            Original,
            Multiplayer,
            Multiplayer_Host,
            Access,
            Join,
        }
        public enum SavesMenuOverride
        {
            Original,
            MultiplayerSaves,
        }
        public enum SavingFlag
        {
            None,
            ToMenu,
            Quit,
        }


        public static void AddButton(BasicMenu Menu, string Text, string Description, int order, Action Exec = null, bool Locked = false, bool literal = false)
        {
            string label = literal ? Text : Text == "GAMEPLAY_Multiplayer" ? $"{BuildInfo.ModName}  •  {Localization.Get(Text)}" :
                Text == "GAMEPLAY_FrostBoundSettings" ? BuildInfo.ModName : Localization.Get(Text);
            string description = literal ? Description : Description == "GAMEPLAY_FrostBoundSettingsDescription"
                ? $"{BuildInfo.ModName} • {Localization.Get("GAMEPLAY_Options")}" : Localization.Get(Description);
            BasicMenu.BasicMenuItemModel basicMenuItemModel = new BasicMenu.BasicMenuItemModel("", order, order, label, description, "", Exec, Color.gray, Color.white);
            basicMenuItemModel.m_IsLocked = Locked;

            Menu.m_ItemModelList.Insert(order, basicMenuItemModel);

            foreach (IBasicMenuExtension basicMenuExtension in Menu.m_MenuExtensions)
            {
                basicMenuExtension.ItemAdded(basicMenuItemModel);
            }
        }

        public static void ShowMultiplayerSettings()
        {
            s_FrostBoundSettingsForced = true;
            GameAudioManager.PlayGUIButtonClick();
            Settings.ForceToShow();
        }

        public static void ShowServerSettings()
        {
            s_FrostBoundSettingsForced = true;
            GameAudioManager.PlayGUIButtonClick();
            Settings.ForceToShow(true);
        }

        public static void SetMenuOverrideMode(SandboxMenuOverride mode)
        {
            s_CurrenetMenuOverride = mode;
            Logger.Log("[UI] ChangeMenuItems s_CurrenetMenuOverride " + s_CurrenetMenuOverride);
        }

        public static void SetSavesOverrideMode(SavesMenuOverride mode)
        {
            s_CurrenetSavesOverride = mode;
            Logger.Log("[UI] ChangeMenuItems s_CurrenetSavesOverride " + s_CurrenetSavesOverride);
        }

        public static void UpdateSandboxMainWindow(GameObject Obj)
        {
            if (s_CurrenetMenuOverride == SandboxMenuOverride.Original) return;
            for (int i = 0; i < Obj.transform.childCount; i++)
            {
                Transform child = Obj.transform.GetChild(i);
                if (child && (child.name.EndsWith("Title_Texture") || child.name.EndsWith("_Update_Title")))
                    child.gameObject.SetActive(false);
            }
        }
        public static void OnMultiplayerPressed()
        {
            SetMenuOverrideMode(SandboxMenuOverride.Multiplayer);
            InterfaceManager.TrySetPanelEnabled<Panel_MainMenu>(false);
            InterfaceManager.TrySetPanelEnabled<Panel_Sandbox>(true);

            GameAudioManager.PlayGUIButtonClick();
        }

        public static void OnMuliplayerBackPressed()
        {
            SetMenuOverrideMode(SandboxMenuOverride.Original);
            InterfaceManager.TrySetPanelEnabled<Panel_MainMenu>(true);
            InterfaceManager.TrySetPanelEnabled<Panel_Sandbox>(false);
            GameAudioManager.PlayGUIButtonClick();
        }

        public static void OnMuliplayerHostBackPressed()
        {
            hostPassword = "";
            SetMenuOverrideMode(SandboxMenuOverride.Multiplayer);
            InterfaceManager.TrySetPanelEnabled<Panel_Sandbox>(false);
            InterfaceManager.TrySetPanelEnabled<Panel_Sandbox>(true);
            GameAudioManager.PlayGUIButtonClick();
        }

        public static void OnMultiplayerLoadPressed()
        {
            SetSavesOverrideMode(SavesMenuOverride.MultiplayerSaves);
            Panel_Sandbox Panel = InterfaceManager.GetPanel<Panel_Sandbox>();
            if (Panel)
            {
                Panel.OnClickLoad();
            }

            GameAudioManager.PlayGUIButtonClick();
        }

        private static Action? afterNamePrompt;

        internal static void ContinueHosting()
        {
            if (afterNamePrompt == null || InterfaceManager.IsPanelEnabled<Panel_Confirmation>()) return;
            var next = afterNamePrompt;
            afterNamePrompt = null;
            if (s_CurrenetMenuOverride == SandboxMenuOverride.Multiplayer_Host &&
                ModMain.Server?.m_IsReady != true && ModMain.Client?.m_IsReady != true)
                next();
        }

        private static void AskName(string title, string suggestion, Action<string> accept)
        {
            InterfaceManager.GetPanel<Panel_Confirmation>().AddConfirmation(
                Panel_Confirmation.ConfirmationType.Rename, ModText.Get(title), suggestion,
                Panel_Confirmation.ButtonLayout.Button_2, "GAMEPLAY_Confirm", "GAMEPLAY_Cancel",
                Panel_Confirmation.Background.Transperent, new Action(() =>
                {
                    var input = InterfaceManager.GetPanel<Panel_Confirmation>().m_CurrentGroup.m_InputField;
                    string name = RoomTransport.Title(input.GetText());
                    // Both steps reuse the same native Rename dialog. Let it close
                    // before presenting another prompt or starting a Steam lobby.
                    afterNamePrompt = name.Length == 0
                        ? () => AskName(title, suggestion, accept)
                        : () => accept(name);
                }), null);
        }

        private static string SuggestedName()
        {
            var names = PlayersDataManager.GetServerNames();
            return names[UnityEngine.Random.Range(0, names.Count)];
        }

        private static void AskServerName(string worldName, string experience, int seed = 0,
            string previousName = "", Panel_ChooseSandbox? picker = null)
        {
            string suggestion = RoomTransport.Title(previousName);
            AskName("GAMEPLAY_NameForServer", suggestion.Length > 0 ? suggestion : SuggestedName(), serverName =>
            {
                if (picker != null) picker.Enable(false);
                var config = new DataStr.ServerConfigJSON
                {
                    Seed = seed, ExperienceMode = experience, ServerName = serverName, Cheats = false
                }.Load();
                config.m_WorldName = worldName;
                if (!RoomMenu.Host(config, hostPassword)) return;
                hostPassword = "";
                SetMenuOverrideMode(SandboxMenuOverride.Multiplayer);
            });
        }

        private static bool TryShutdownServer()
        {
            if (!ModMain.Server.SaveToFile())
            {
                InterfaceManager.GetPanel<Panel_Confirmation>().AddConfirmation(Panel_Confirmation.ConfirmationType.ErrorMessage,
                    ModText.Get("Save failed. Server left running. Check disk space and logs, then retry."), Panel_Confirmation.ButtonLayout.Button_1,
                    Panel_Confirmation.Background.Transperent, null);
                return false;
            }
            ModMain.Server.DisconnectAllPlayers("Server shutdown", true);
            RoomMenu.Close();
            ModMain.Server = null;
            return true;
        }

        public static void OnShutdownConfirmed()
        {
            RemovePleaseWait();
            if (ModMain.Server != null && TryShutdownServer())
            {
                DoOKMessage("", "GAMEPLAY_ShutdownServerDone");

                InterfaceManager.TrySetPanelEnabled<Panel_Sandbox>(false);
                InterfaceManager.TrySetPanelEnabled<Panel_Sandbox>(true);
            }
        }

        public static void OnShutdownPressed()
        {
            if(ModMain.Server == null || !ModMain.Server.m_IsReady)
            {
                return;
            }
            
            RemovePleaseWait();
            InterfaceManager.GetPanel<Panel_Confirmation>().AddConfirmation(Panel_Confirmation.ConfirmationType.Confirm, Localization.Get("GAMEPLAY_ShutdownServerConfirmation"), Panel_Confirmation.ButtonLayout.Button_2, "GAMEPLAY_ShutdownServer", "GAMEPLAY_Cancel", Panel_Confirmation.Background.Transperent, new Action(OnShutdownConfirmed), null);
        }

        // A parameterless overload lets this method bind to a delegate.
        public static void OnDisconnectConfirmed()
        {
            OnDisconnectConfirmed(SavingFlag.ToMenu);
        }

        private static readonly ExitSave Exit = new();

        public static void OnDisconnectConfirmed(SavingFlag Flag)
        {
            if (s_SavingFlag != SavingFlag.None) return;
            if (!ModMain.IsGameplayScene())
            {
                FinishExit(SavingFlag.ToMenu, false);
                return;
            }

            if (!Exit.Begin(Environment.TickCount64)) return;
            s_SavingFlag = Flag;
            RemovePleaseWait();
            DoPleaseWait(Localization.Get("GAMEPLAY_Autosave"), Localization.Get("GAMEPLAY_Saving"));
            Logger.Log("[Exit] Waiting for save");
        }

        internal static void CancelExit()
        {
            Exit.Cancel();
            s_SavingFlag = SavingFlag.None;
        }

        internal static void UpdateExit()
        {
            if (s_SavingFlag == SavingFlag.None) return;
            try
            {
                var step = Exit.Tick(Environment.TickCount64,
                    GameManager.m_PendingSave || SaveGameSystem.IsAsyncSaveRunning());
                switch (step)
                {
                    case ExitSave.Step.Wait:
                        return;
                    case ExitSave.Step.Request:
                        Logger.Log("[Exit] Requesting save");
                        GameManager.ForceSaveGame();
                        return;
                    case ExitSave.Step.Leave:
                        Logger.Log("[Exit] Save completed, disconnecting");
                        FinishExit(s_SavingFlag, true);
                        return;
                    default:
                        Logger.Log("[Exit] " + step);
                        break;
                }
            }
            catch (Exception ex)
            {
                Logger.Log("[Exit] " + ex);
                if (s_SavingFlag == SavingFlag.None) throw;
            }
            CancelExit();
            RemovePleaseWait();
            DoOKMessage("FrostBound", ModText.Get("Save could not be confirmed. Exit cancelled. Please retry."));
        }

        private static void FinishExit(SavingFlag flag, bool gameplay)
        {
            CancelExit();
            if (gameplay) RemovePleaseWait();
            if (flag == SavingFlag.ToMenu && ModMain.Server?.m_IsReady == true && !TryShutdownServer())
                return;

            SessionLabel = null;
            PlayersManager.DestoryPlayers();
            if (ModMain.Client != null && ModMain.Client.m_IsReady)
            {
                ModMain.Client.m_Instance.DisconnectAll();
                ModMain.Client.Dispose();
                ModMain.Client = new Client();
            }
            if (ModMain.ClientVoice != null)
            {
                ModMain.ClientVoice.m_Instance.DisconnectAll();
                ModMain.ClientVoice.Dispose();
                ModMain.ClientVoice = null;
            }

            if (flag == SavingFlag.Quit)
            {
                Application.Quit();
                return;
            }
            Logger.Log("[Exit] Returning to menu");
            InterfaceManager.GetPanel<Panel_PauseMenu>().DoQuitGame();
            if (gameplay)
            {
                // Survival has no story mission to resume. The game's pause menu
                // can enqueue this placeholder and then dereference a missing mission.
                if (!GameManager.IsStoryMode() && InterfaceManager.TryGetPanel<Panel_Loading>(out var loading) &&
                    loading.m_LoadingMainMenu && loading.m_CommandToRunAfterLoad == "mission_jump null false")
                    loading.m_CommandToRunAfterLoad = "";
                SetMenuOverrideMode(SandboxMenuOverride.Original);
            }
        }

        public static void OnDisconnectPressed()
        {
            RemovePleaseWait();
            string TextLocID = "";
            string DisconnectLocID = "";

            if (ModMain.Server != null && ModMain.Server.m_IsReady)
            {
                TextLocID = "GAMEPLAY_ShutdownServerConfirmation";
                DisconnectLocID = "GAMEPLAY_ShutdownServer";
            }
            else
            {
                TextLocID = "GAMEPLAY_DisconnectConfirmation";
                DisconnectLocID = "GAMEPLAY_Disconnect";
            }
            InterfaceManager.GetPanel<Panel_Confirmation>().AddConfirmation(Panel_Confirmation.ConfirmationType.Confirm, TextLocID, Panel_Confirmation.ButtonLayout.Button_2, DisconnectLocID, "GAMEPLAY_Cancel", Panel_Confirmation.Background.Transperent, new Action(OnDisconnectConfirmed), null);
        }

        public static void OnDisconnected(string Reason = "Unknown")
        {
            RemovePleaseWait();

            Panel_Confirmation Con = InterfaceManager.GetPanel<Panel_Confirmation>();
            Con.AddConfirmation(Panel_Confirmation.ConfirmationType.ErrorMessage, ModText.Format("Server shutdown\nReason: {0}", ModText.Get(Reason)), Panel_Confirmation.ButtonLayout.Button_1, Panel_Confirmation.Background.Transperent, new Action(OnDisconnectConfirmed), null);
        }

        public static void OnJoinConfirm()
        {
            string text = InterfaceManager.GetPanel<Panel_Confirmation>().m_CurrentGroup.m_InputField.GetText();
            try
            {
                var code = RoomTransport.Normalize(text);
                RoomMenu.Browse(code);
            }
            catch (ArgumentException ex) { DoOKMessage("FrostBound", ex.Message); }
        }

        static string hostPassword = "";

        static UIInput? passwordInput;
        static UIInput.InputType previousInputType;

        internal static void RestorePasswordInput()
        {
            if (passwordInput == null || passwordInput.gameObject.activeInHierarchy) return;
            passwordInput.value = "";
            passwordInput.inputType = previousInputType;
            passwordInput = null;
        }

        static void PasswordPrompt(Action<string> accept)
        {
            InterfaceManager.GetPanel<Panel_Confirmation>().AddConfirmation(
                Panel_Confirmation.ConfirmationType.Rename, ModText.Get("Lobby password (8-32 characters)"), "",
                Panel_Confirmation.ButtonLayout.Button_2, "GAMEPLAY_Confirm", "GAMEPLAY_Cancel",
                Panel_Confirmation.Background.Transperent, new Action(() =>
                {
                    string value = InterfaceManager.GetPanel<Panel_Confirmation>().m_CurrentGroup.m_InputField.GetText();
                    if (string.IsNullOrWhiteSpace(value) || value.Length < 8 || value.Length > 32)
                        DoOKMessage("FrostBound", ModText.Get("Use 8-32 characters for the lobby password."));
                    else accept(value);
                }), null);
            var field = InterfaceManager.GetPanel<Panel_Confirmation>().m_CurrentGroup?.m_InputField;
            if (field != null && field.m_Input != null)
            {
                passwordInput = field.m_Input;
                previousInputType = passwordInput.inputType;
                passwordInput.inputType = UIInput.InputType.Password;
            }
        }

        internal static void JoinLobby(RoomTransport.Lobby lobby)
        {
            if (lobby.Locked) PasswordPrompt(password => RoomMenu.Join(lobby, password));
            else RoomMenu.Join(lobby);
        }

        static void ShowPage(SandboxMenuOverride mode)
        {
            SetMenuOverrideMode(mode);
            InterfaceManager.TrySetPanelEnabled<Panel_Sandbox>(false);
            InterfaceManager.TrySetPanelEnabled<Panel_Sandbox>(true);
        }

        internal static void ShowJoinMenu() => ShowPage(SandboxMenuOverride.Join);

        static void SelectAccess()
        {
            hostPassword = "";
            ShowPage(SandboxMenuOverride.Access);
        }

        public static void OnJoinPressed()
        {
            GameAudioManager.PlayGUIButtonClick();
            if (ModMain.Client != null && ModMain.Client.m_IsReady)
            {
                RemovePleaseWait();
                DoOKMessage("", "GAMEPLAY_AlreadyConnected");
            }
            else
            {
                if (ModMain.Server?.m_IsReady == true) { RoomMenu.RejoinHost(); return; }
                ShowJoinMenu();
            }
        }

        internal static void JoinByCode()
        {
            InterfaceManager.GetPanel<Panel_Confirmation>().AddConfirmation(Panel_Confirmation.ConfirmationType.Rename, "FrostBound - " + ModText.Get("Room code"), "", Panel_Confirmation.ButtonLayout.Button_2, "GAMEPLAY_Connect", "GAMEPLAY_Cancel", Panel_Confirmation.Background.Transperent, new Action(OnJoinConfirm), null);
        }

        public static void OnSettingsPressed()
        {
            Panel_Sandbox Panel = InterfaceManager.GetPanel<Panel_Sandbox>();
            Panel.OnClickOptions();
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_MainMenu), "ConfigureMenu", null)]
        public class Panel_MainMenu_ConfigureMenu
        {
            public static void Postfix(Panel_MainMenu __instance)
            {
                AddButton(__instance.m_BasicMenu, "GAMEPLAY_Multiplayer", "GAMEPLAY_MultiplayerDescription", __instance.m_BasicMenu.m_ItemModelList.Count-1, new Action(OnMultiplayerPressed));

                if (!ModMain.s_MenuEverLoaded)
                {
                    ModMain.s_MenuEverLoaded = true;
                }
            }
        }

        public static bool HaveWorldMaps()
        {
            Panel_SelectWorldMap Panel = InterfaceManager.GetPanel<Panel_SelectWorldMap>();
            if (Panel)
            {
                return Panel.ShouldBePartOfFlow();
            }
            return false;
        }

        public static void SelectExpForHost()
        {
            if(ModMain.Server == null || !ModMain.Server.m_IsReady)
            {
                Panel_SelectExperience Panel = InterfaceManager.GetPanel<Panel_SelectExperience>();
                if (Panel)
                {
                    Panel.Enable(true);
                }
                InterfaceManager.TrySetPanelEnabled<Panel_Sandbox>(false);
            }
        }

        public static void OnToHostMenu()
        {
            SetMenuOverrideMode(SandboxMenuOverride.Multiplayer_Host);
            InterfaceManager.TrySetPanelEnabled<Panel_Sandbox>(false);
            InterfaceManager.TrySetPanelEnabled<Panel_Sandbox>(true);
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_Sandbox), "ConfigureMenu", null)]
        public class Panel_Sandbox_ConfigureMenu
        {
            public static void Postfix(Panel_Sandbox __instance)
            {
                if (s_CurrenetMenuOverride == SandboxMenuOverride.Multiplayer)
                {
                    __instance.m_BasicMenu.Reset();
                    __instance.m_BasicMenu.UpdateTitle(BuildInfo.ModName, "", Vector3.zero);

                    if(ModMain.Server != null && ModMain.Server.m_IsReady)
                    {
                        AddButton(__instance.m_BasicMenu, "GAMEPLAY_ShutdownServer", "GAMEPLAY_ShutdownServerDescription", 0, new Action(OnShutdownPressed));
                    }
                    else
                    {
                        AddButton(__instance.m_BasicMenu, "GAMEPLAY_Host", "GAMEPLAY_HostDescription", 0, new Action(SelectAccess));
                    }

                    AddButton(__instance.m_BasicMenu, "GAMEPLAY_Join", ModMain.Server?.m_IsReady == true ? ModText.Get("Return to your game") : ModText.Get("Browse lobbies or enter a room code"), 1, new Action(OnJoinPressed));
                    AddButton(__instance.m_BasicMenu, "GAMEPLAY_Options", "GAMEPLAY_OptionsMultiplayerDescription", 2, new Action(OnSettingsPressed));

                    __instance.m_BasicMenu.SetBackAction(new Action(OnMuliplayerBackPressed));
                }
                else if (s_CurrenetMenuOverride == SandboxMenuOverride.Access)
                {
                    var menu = __instance.m_BasicMenu;
                    menu.Reset();
                    menu.UpdateTitle(ModText.Get("Lobby access"), "", Vector3.zero);
                    AddButton(menu, ModText.Get("Public"), ModText.Get("Anyone can join through Steam Relay."), 0,
                        new Action(OnToHostMenu), literal: true);
                    AddButton(menu, ModText.Get("Password protected"), ModText.Get("Listed publicly. Only players with the password can join."), 1,
                        new Action(() => PasswordPrompt(value => { hostPassword = value; OnToHostMenu(); })), literal: true);
                    menu.SetBackAction(new Action(OnMuliplayerHostBackPressed));
                }
                else if (s_CurrenetMenuOverride == SandboxMenuOverride.Join)
                {
                    var menu = __instance.m_BasicMenu;
                    menu.Reset();
                    menu.UpdateTitle(Localization.Get("GAMEPLAY_Join"), "", Vector3.zero);
                    AddButton(menu, ModText.Get("Server browser"), ModText.Get("Find open and password-protected games on Steam."), 0,
                        new Action(() => RoomMenu.Browse()), literal: true);
                    AddButton(menu, ModText.Get("Enter code"), ModText.Get("Join with a room code."), 1, new Action(JoinByCode), literal: true);
                    menu.SetBackAction(new Action(OnMuliplayerHostBackPressed));
                }
                else if(s_CurrenetMenuOverride == SandboxMenuOverride.Multiplayer_Host)
                {
                    __instance.m_BasicMenu.Reset();
                    __instance.m_BasicMenu.UpdateTitle(BuildInfo.ModName, "", Vector3.zero);

                    AddButton(__instance.m_BasicMenu, "GAMEPLAY_NewGame", "GAMEPLAY_DescriptionNewSurvival", 0, new Action(SelectExpForHost));
                    AddButton(__instance.m_BasicMenu, "GAMEPLAY_LoadGame", "GAMEPLAY_DescriptionLoadSurvival", 1, new Action(OnMultiplayerLoadPressed));

                    __instance.m_BasicMenu.SetBackAction(new Action(OnMuliplayerHostBackPressed));
                }
            }
        }
        [HarmonyLib.HarmonyPatch(typeof(Panel_OptionsMenu), "ExitOptions", null)]
        public class Panel_OptionsMenu_CloseSelf
        {
            public static void Postfix(Panel_OptionsMenu __instance)
            {
                if (!ModMain.IsGameplayScene())
                {
                    SetMenuOverrideMode(s_CurrenetMenuOverride);
                }
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_OptionsMenu), "ConfigureMenu", null)]
        public class Panel_OptionsMenu_ConfigureMenu
        {
            public static void Postfix(Panel_OptionsMenu __instance)
            {
                AddButton(__instance.m_BasicMenu, "GAMEPLAY_FrostBoundSettings", "GAMEPLAY_FrostBoundSettingsDescription", 6, new Action(ShowMultiplayerSettings));
                //AddButton(__instance.m_BasicMenu, "Server Setting Test", "Server Setting Test", 7, new Action(ShowServerSettings));
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_OptionsMenu), "OnCancel", null)]
        public class Panel_OptionsMenu_OnCancel
        {
            public static void Postfix(Panel_OptionsMenu __instance)
            {
                if (s_FrostBoundSettingsForced)
                {
                    s_FrostBoundSettingsForced = false;
                    Settings.BackFromForcedMenu();
                }
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_Boot), "Update")]
        internal static class Panel_Boot_Update
        {
            private static void Prefix(Panel_Boot __instance)
            {
                if (!ModMain.s_ModBooted)
                {
                    ModMain.s_ModBooted = true;
                    ModMain.OnGameBoot();
                }
            }
        }

        public static void DoPleaseWait(string title, string text)
        {
            Panel_Confirmation Con = InterfaceManager.GetPanel<Panel_Confirmation>();
            if (Con == null)
            {
                return;
            }
            Con.AddConfirmation(Panel_Confirmation.ConfirmationType.Waiting, title, "\n" + text, Panel_Confirmation.ButtonLayout.Button_0, Panel_Confirmation.Background.Transperent, null, null);
        }
        public static void RemovePleaseWait()
        {
            Panel_Confirmation Con = InterfaceManager.GetPanel<Panel_Confirmation>();
            if (Con == null)
            {
                return;
            }
            int count = Con.m_ConfirmationRequests?.Count ?? 0;
            for (int i = 0; i < count; i++)
                Con.CancelConfirmation(Panel_Confirmation.ConfirmationType.Waiting);
        }

        public static void DoOKMessage(string title, string txt)
        {
            Panel_Confirmation Con = InterfaceManager.GetPanel<Panel_Confirmation>();
            if (Con == null)
            {
                return;
            }
            Con.AddConfirmation(Panel_Confirmation.ConfirmationType.ErrorMessage, ModText.Get(Localization.Get(title)), "\n" + ModText.Get(Localization.Get(txt)), Panel_Confirmation.ButtonLayout.Button_1, Panel_Confirmation.Background.Transperent, null, null);
        }

        public static void OpenSandbox()
        {
            SetMenuOverrideMode(SandboxMenuOverride.Original);
            InterfaceManager.TrySetPanelEnabled<Panel_Sandbox>(true);
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_PauseMenu), "OnQuitGame", null)]
        public class Panel_PauseMenu_OnQuitGame
        {
            public static bool Prefix(Panel_PauseMenu __instance)
            {
                if (!ModMain.IsMultiplayer()) { return true; }

                OnDisconnectPressed();

                return false;
            }
        }

        // Let the game apply visibility and locking together, including when Tab closes.
        [HarmonyLib.HarmonyPatch(typeof(InterfaceManager), "ShouldEnableMousePointer")]
        private static class PlayerPanelMousePointer
        {
            private static void Postfix(ref bool __result)
            {
                __result = ServerBrowser.Visible || PlayerPanel.ShowPointer(__result);
            }
        }

        // The browser is drawn by OnGUI with the native Sandbox panel closed.
        // It must capture input even before a multiplayer client connects.
        private static bool CapturesInput => ServerBrowser.Visible ||
            (ModMain.IsMultiplayer() && (CanvasUI.m_ChatIsOpen || PlayerPanel.Interactive));

        [HarmonyLib.HarmonyPatch(typeof(Il2Cpp.InputManager), "ProcessInput")]
        private static class InputManager_ProcessInput
        {
            private static bool Prefix() => !CapturesInput;
        }
        [HarmonyLib.HarmonyPatch(typeof(Il2Cpp.InputManager), "GetPlayerMovement")]
        private static class InputManager_GetPlayerMovement
        {
            private static void Postfix(ref Vector2 __result)
            {
                if (CapturesInput)
                {
                    __result = Vector2.zero;
                }
            }
        }
        [HarmonyLib.HarmonyPatch(typeof(Il2Cpp.InputManager), "GetCameraMovementMouse")]
        private static class InputManager_GetCameraMovementMouse
        {
            private static void Postfix(ref Vector2 __result)
            {
                if (CapturesInput)
                {
                    __result = Vector2.zero;
                }
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(Il2Cpp.InputManager), "GetCameraMovementGamepad")]
        private static class InputManager_GetCameraMovementGamepad
        {
            private static void Postfix(ref Vector2 __result)
            {
                if (CapturesInput) __result = Vector2.zero;
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(vp_FPSCamera), "UpdateMouseLook")]
        private static class BrowserCamera
        {
            private static bool Prefix() => !ServerBrowser.Visible;
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_SelectWorldMap), "OnClickBack", null)]
        public class Panel_SelectWorldMap_OnClickBack
        {
            public static bool Prefix(Panel_SelectWorldMap __instance)
            {
                if (!ModMain.IsMultiplayer()) { return true; }

                if(ModMain.Client != null && ModMain.Client.m_IsReady)
                {
                    __instance.Enable(false);
                    InterfaceManager.TrySetPanelEnabled<Panel_MainMenu>(true);
                    InterfaceManager.TrySetPanelEnabled<Panel_SelectExperience>(false);
                    InterfaceManager.TrySetPanelEnabled<Panel_Sandbox>(false);
                    OnDisconnectConfirmed();
                    return false;
                }
                return true;
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_SelectRegion_Map), "OnClickBack", null)]
        public class Panel_SelectRegion_Map_OnClickBack
        {
            public static bool Prefix(Panel_SelectRegion_Map __instance)
            {
                if (!ModMain.IsMultiplayer()) { return true; }

                if (ModMain.Client != null && ModMain.Client.m_IsReady)
                {
                    if (!HaveWorldMaps() && __instance.m_PreviousSelectedItem == null)
                    {
                        __instance.Enable(false);
                        InterfaceManager.TrySetPanelEnabled<Panel_MainMenu>(true);
                        InterfaceManager.TrySetPanelEnabled<Panel_SelectExperience>(false);
                        InterfaceManager.TrySetPanelEnabled<Panel_Sandbox>(false);
                        OnDisconnectConfirmed();
                        return false;
                    }
                }

                return true;
            }
        }

        // The native survivor callback can queue this prompt before our postfix
        // launches the sandbox. Multiplayer saves already have a session label.
        [HarmonyLib.HarmonyPatch(typeof(Panel_MainMenu), "ShowNameSaveSlotPopup")]
        private static class MultiplayerSlotName
        {
            private static bool Prefix() => !SavingSession;
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_SelectSurvivor), "OnSelectSurvivor")]
        public class Panel_SelectSurvivor_OnSelectSurvivor
        {
            public static void Postfix(Panel_SelectSurvivor __instance, VoicePersona voicePersona)
            {
                if (!ModMain.IsMultiplayer()) { return; }

                if (ModMain.Client != null && ModMain.Client.m_IsReady)
                {
                    FrostBound.Logger.Log($"OnSelectSurvivor {voicePersona}");

                    GameManager.GetExperienceModeManagerComponent().SetGameModeConfig(s_LastMultiplayerGameMode);

                    Panel_MainMenu Panel = InterfaceManager.GetPanel<Panel_MainMenu>();

                    if (Panel && !Panel.ShouldShowFeatSelection())
                    {
                        GameManager.m_Instance.LaunchSandbox();
                        GameManager.m_SceneTransitionData.m_GameRandomSeed = s_LastMultiplayerWorldSeed;
                        SetMenuOverrideMode(SandboxMenuOverride.Original);
                    }
                }
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_SelectSurvivor), "OnClickBack")]
        public class Panel_SelectSurvivor_OnClickBack
        {
            public static bool Prefix(Panel_SelectSurvivor __instance)
            {
                if (!ModMain.IsMultiplayer()) { return true; }

                if (ModMain.Client != null && ModMain.Client.m_IsReady)
                {
                    if (s_LastMultiplayerGameMode && s_LastMultiplayerGameMode.m_StartRegionSelectionBlocked)
                    {
                        __instance.Enable(false);
                        InterfaceManager.TrySetPanelEnabled<Panel_MainMenu>(true);
                        InterfaceManager.TrySetPanelEnabled<Panel_SelectExperience>(false);
                        InterfaceManager.TrySetPanelEnabled<Panel_Sandbox>(false);
                        OnDisconnectConfirmed();
                        return false;
                    }
                }

                return true;
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_MainMenu), "OnSelectFeatsContinue")]
        public class Panel_MainMenu_OnSelectFeatsContinue
        {
            public static bool Prefix(Panel_MainMenu __instance)
            {
                if (!ModMain.IsMultiplayer()) { return true; }

                if (ModMain.Client != null && ModMain.Client.m_IsReady)
                {
                    GameManager.m_Instance.LaunchSandbox();
                    GameManager.m_SceneTransitionData.m_GameRandomSeed = s_LastMultiplayerWorldSeed;
                    SetMenuOverrideMode(SandboxMenuOverride.Original);
                    return false;
                }

                return true;
            }
        }
        [HarmonyLib.HarmonyPatch(typeof(Panel_SelectExperience), "OnExperienceClicked")]
        public class Panel_SelectExperience_OnExperienceClicked
        {
            public static bool Prefix(Panel_SelectExperience __instance)
            {
                if (!ModMain.IsMultiplayer()) { return true; }

                if(s_CurrenetMenuOverride == SandboxMenuOverride.Original)
                {
                    return true;
                }

                Panel_SelectExperience.XPModeMenuItem selectedMenuItem = __instance.GetSelectedMenuItem();

                if (selectedMenuItem.m_SandboxConfig.m_XPMode.m_ModeType == ExperienceModeType.Custom)
                {
                    Panel_Confirmation Panel = InterfaceManager.GetPanel<Panel_Confirmation>();

                    if (Panel)
                    {
                        Panel.AddConfirmation(Panel_Confirmation.ConfirmationType.ErrorMessage, ModText.Get("You can't use custom experience mode in multiplayer!"), Panel_Confirmation.ButtonLayout.Button_1, Panel_Confirmation.Background.Transperent, null);
                    }

                    return false;
                }
                else
                {
                    string experience = selectedMenuItem.m_SandboxConfig.name;
                    __instance.Enable(false);
                    InterfaceManager.TrySetPanelEnabled<Panel_Sandbox>(true);

                    AskName("World save name", SuggestedName(), world => AskServerName(world, experience));

                    return false;
                }
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_Sandbox), "Update")]
        public class Panel_Sandbox_Update
        {
            public static void Postfix(Panel_Sandbox __instance)
            {
                UpdateSandboxMainWindow(__instance.m_MainWindow);
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_Sandbox), "Enable")]
        public class Panel_Sandbox_Enable
        {
            public static void Postfix(Panel_Sandbox __instance, bool enable)
            {
                if (enable)
                {
                    UpdateSandboxMainWindow(__instance.m_MainWindow);
                }
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_ChooseSandbox), "Enable")]
        public class Panel_ChooseSandbox_Enable
        {
            public static void Postfix(Panel_ChooseSandbox __instance, bool enable)
            {
                if (enable)
                {
                    if(s_CurrenetMenuOverride != SandboxMenuOverride.Original)
                    {
                        __instance.m_BasicMenu.EnableConfirm(true, "GAMEPLAY_Select");
                    }
                }
                else
                {
                    SetSavesOverrideMode(SavesMenuOverride.Original);
                }
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_ChooseSandbox), "AddSavesOfTypeToMenu")]
        public class Panel_ChooseSandbox_AddSavesOfTypeToMenu
        {
            public static bool Prefix(Panel_ChooseSandbox __instance)
            {
                if (s_CurrenetSavesOverride == SavesMenuOverride.MultiplayerSaves)
                {
                    __instance.m_DetailObjects.m_Details.SetActive(false);
                    List<FilesManager.SaveDataAndSeed> ServerSaves = FilesManager.GetServerSavesList();

                    for (int i = 0; i < ServerSaves.Count; i++)
                    {
                        string SaveName = ServerSaves[i].Save.GetWorldName(ServerSaves[i].Seed);

                        __instance.m_BasicMenu.AddItem(ServerSaves[i].Seed.ToString(), i, i, SaveName, Localization.Get("GAMEPLAY_DescriptionLoadSurvival"), null, new Action(__instance.OnSlotClicked), Color.clear, Color.clear);
                    }

                    __instance.m_SaveSpaceInfo.gameObject.SetActive(false);

                    return false;
                }
                return true;
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_ChooseSandbox), "OnLoadSlotClicked")]
        public class Panel_ChooseSandbox_OnLoadSlotClicked
        {
            public static bool Prefix(Panel_ChooseSandbox __instance, int index)
            {
                if (s_CurrenetSavesOverride == SavesMenuOverride.MultiplayerSaves)
                {
                    List<FilesManager.SaveDataAndSeed> ServerSaves = FilesManager.GetServerSavesList();
                    string selected = __instance.m_BasicMenu.GetSelectedItemId();
                    var world = ServerSaves.FirstOrDefault(x => x.Seed.ToString() == selected);
                    if (world == null) return false;
                    AskServerName(world.Save.GetWorldName(world.Seed), world.Save.ExperienceMode,
                        world.Seed, world.Save.ServerName, __instance);

                    return false;
                }
                return true;
            }
        }
        [HarmonyLib.HarmonyPatch(typeof(Panel_ChooseSandbox), "OnSelectionUpdate")]
        public class Panel_ChooseSandbox_OnSelectionUpdate
        {
            public static bool Prefix(Panel_ChooseSandbox __instance, string name, int value, int itemIndex)
            {
                if (s_CurrenetSavesOverride != SavesMenuOverride.Original)
                {
                    return false;
                }
                return true;
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_ChooseSandbox), "OnDelete")]
        public class Panel_ChooseSandbox_OnDelete
        {
            public static bool Prefix(Panel_ChooseSandbox __instance)
            {
                if (s_CurrenetSavesOverride == SavesMenuOverride.MultiplayerSaves)
                {
                    InterfaceManager.GetPanel<Panel_Confirmation>().AddConfirmation(Panel_Confirmation.ConfirmationType.Confirm, Localization.Get("GAMEPLAY_DeleteSaveSlotMessage"), Panel_Confirmation.ButtonLayout.Button_2, "GAMEPLAY_Delete", "GAMEPLAY_Cancel", Panel_Confirmation.Background.Transperent, new Action(__instance.DeleteSaveSlot), null);
                    return false;
                }
                return true;
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_ChooseSandbox), "DeleteSaveSlot")]
        public class Panel_ChooseSandbox_DeleteSaveSlot
        {
            public static bool Prefix(Panel_ChooseSandbox __instance)
            {
                if (s_CurrenetSavesOverride == SavesMenuOverride.MultiplayerSaves)
                {
                    string selectedItemIndexNextId = __instance.m_BasicMenu.GetSelectedItemIndexNextId();
                    FilesManager.DeleteSave(__instance.m_BasicMenu.GetSelectedItemId());
                    __instance.ConfigureMenu();
                    __instance.m_BasicMenu.SetItemSelected(__instance.m_BasicMenu.GetSelectedItemIndexFromId(selectedItemIndexNextId));
                    __instance.m_BasicMenu.Refresh();

                    return false;
                }
                return true;
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_ChooseSandbox), "ProcessMenu")]
        public class Panel_ChooseSandbox_ProcessMenu
        {
            public static bool Prefix(Panel_ChooseSandbox __instance)
            {
                if (s_CurrenetSavesOverride == SavesMenuOverride.MultiplayerSaves)
                {
                    string selectedItemId = __instance.m_BasicMenu.GetSelectedItemId();
                    UtilsPanelChoose.ProcessMenu(__instance.m_BasicMenu, false, true, new Action(__instance.BackWithouSFX), __instance.m_MouseButtonRename, null, __instance.m_MouseButtonDelete, new Action(__instance.OnDelete));
                    return false;
                }
                return true;
            }
        }

        internal static string SessionLabel;
        internal static bool SavingSession => !string.IsNullOrEmpty(SessionLabel) &&
            (ModMain.Client?.m_IsReady == true || s_SavingFlag != SavingFlag.None);

        [HarmonyLib.HarmonyPatch(typeof(SaveGameSystem), "SaveInfoData", new Type[] { typeof(SlotData) })]
        public class SaveGameSystem_SaveInfoData
        {
            public static void Postfix(SlotData __0)
            {
                if (SavingSession && __0 != null && !string.IsNullOrEmpty(__0.m_InternalName))
                    SaveGameSlots.SetSlotDisplayName(__0.m_InternalName, SessionLabel);
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(SaveGameSystem), "SaveGame")]
        public class SaveGameSystem_SaveGame
        {
            public static void Postfix(string name)
            {
                if (SavingSession && !string.IsNullOrEmpty(name))
                    SaveGameSlots.SetUserDefinedSlotName(name, SessionLabel);
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(SaveGameSystem), "SaveCompletedInternal")]
        public class SaveGameSystem_SaveCompletedInternal
        {
            public static void Postfix(bool __0)
            {
                // Finish the transition from OnUpdate, outside the game's save callback.
                Exit.Complete(__0);
            }
        }

        public static int FindSaveForSeed(int Seed)
        {
            FrostBound.Logger.Log($"Looking for save with seed {Seed}");
            SessionLabel = ModMain.Client.m_Config.CharacterLabel(Seed);
            SaveGameSlotHelper.RefreshSaveSlots(SaveSlotType.SANDBOX, true);
            int numSaveSlots = SaveGameSlotHelper.GetNumSaveSlots(SaveSlotType.SANDBOX);

            for (int i = 0; i < numSaveSlots; i++)
            {
                SaveSlotInfo saveSlotInfo = SaveGameSlotHelper.GetSaveSlotInfo(SaveSlotType.SANDBOX, i);
                if(saveSlotInfo != null)
                {
                    if(FilesManager.MatchesCharacter(saveSlotInfo.m_UserDefinedName, SessionLabel))
                    {
                        return i;
                    }
                }
            }
            return -1;
        }
    }
}
