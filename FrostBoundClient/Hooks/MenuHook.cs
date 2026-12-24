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
        public static string s_PendingSquadInvite = "";
        public static int s_LastMultiplayerWorldSeed = 0;
        public static GameModeConfig s_LastMultiplayerGameMode = null;
        public static string s_ExperienceModeToHost = "Stalker";
        public static string s_GameModeModeToHost = "Sandbox";
        public static string s_ServerNameToHost = "Nameless";
        public static SavingFlag s_SavingFlag = SavingFlag.None;

        public enum SandboxMenuOverride
        {
            Original,
            Multiplayer,
            Multiplayer_Host,
            Access,
            Lobbies,
        }
        public enum SavesMenuOverride
        {
            Original,
            MultiplayerSaves,
            GameModes,
        }
        public enum SavingFlag
        {
            None,
            ToMenu,
            Quit,
        }

        public static Comps.TexasHoldEmPlay s_RaisBetHook;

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

        public static void OnHostPressed()
        {
            if(ModMain.Server == null || !ModMain.Server.m_IsReady)
            {
                DataStr.ServerConfigJSON CFG = new DataStr.ServerConfigJSON();
                CFG.Cheats = false;
                CFG.Seed = s_LastMultiplayerWorldSeed;
                CFG.ExperienceMode = s_ExperienceModeToHost;
                CFG.ServerName = s_ServerNameToHost;

                var password = hostPassword;
                hostPassword = "";
                if (!RoomMenu.Host(CFG.Load(), password)) return;
                SetMenuOverrideMode(SandboxMenuOverride.Multiplayer);
                //OpenSandbox();
            }
        }

        public static void OnServerNameConfirmed()
        {
            s_ServerNameToHost = InterfaceManager.GetPanel<Panel_Confirmation>().m_CurrentGroup.m_InputField.GetText();
            OnHostPressed();
        }

        public static void OnShutdownConfirmed()
        {
            RemovePleaseWait();

            if(ModMain.Server != null)
            {
                if (!ModMain.Server.SaveToFile())
                {
                    InterfaceManager.GetPanel<Panel_Confirmation>().AddConfirmation(Panel_Confirmation.ConfirmationType.ErrorMessage,
                        "Save failed. Server left running. Check disk space and logs, then retry.", Panel_Confirmation.ButtonLayout.Button_1,
                        Panel_Confirmation.Background.Transperent, null);
                    return;
                }
                ModMain.Server.DisconnectAllPlayers("Server shutdown", true);
                RoomMenu.Close();
                ModMain.Server.Dispose();
                ModMain.Server = null;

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
            DoOKMessage("FrostBound", "Save could not be confirmed. Exit cancelled. Please retry.");
        }

        private static void FinishExit(SavingFlag flag, bool gameplay)
        {
            CancelExit();
            SessionLabel = null;
            ModMain.s_MapEditor = false;
            DebugGUI.s_Open = false;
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

            if (gameplay) RemovePleaseWait();
            if (flag == SavingFlag.Quit)
            {
                Application.Quit();
                return;
            }
            Logger.Log("[Exit] Returning to menu");
            InterfaceManager.GetPanel<Panel_PauseMenu>().DoQuitGame();
            if (gameplay) SetMenuOverrideMode(SandboxMenuOverride.Original);
        }

        public static void OnDisconnectPressed()
        {
            RemovePleaseWait();
            Panel_Confirmation Con = InterfaceManager.GetPanel<Panel_Confirmation>();
            string TextLocID = "";
            string DisconnectLocID = "";

            if (ModMain.Client.m_IsReady)
            {
                if (ModMain.Server != null && ModMain.Server.m_IsReady)
                {
                    TextLocID = "GAMEPLAY_DisconnectConfirmationHost";
                }
                else
                {
                    TextLocID = "GAMEPLAY_DisconnectConfirmation";
                }
                DisconnectLocID = "GAMEPLAY_Disconnect";
            }
            else
            {
                TextLocID = "GAMEPLAY_CloseMapEditorConfirmation";
                DisconnectLocID = "GAMEPLAY_Quit";
            }
            InterfaceManager.GetPanel<Panel_Confirmation>().AddConfirmation(Panel_Confirmation.ConfirmationType.Confirm, TextLocID, Panel_Confirmation.ButtonLayout.Button_2, DisconnectLocID, "GAMEPLAY_Cancel", Panel_Confirmation.Background.Transperent, new Action(OnDisconnectConfirmed), null);
        }

        public static void OnDisconnected(string Reason = "Unknown")
        {
            RemovePleaseWait();

            Panel_Confirmation Con = InterfaceManager.GetPanel<Panel_Confirmation>();
            Con.AddConfirmation(Panel_Confirmation.ConfirmationType.ErrorMessage, $"Server shutdown\nReason: {Reason}", Panel_Confirmation.ButtonLayout.Button_1, Panel_Confirmation.Background.Transperent, new Action(OnDisconnectConfirmed), null);
        }

        public static void OnJoinConfirm()
        {
            string text = InterfaceManager.GetPanel<Panel_Confirmation>().m_CurrentGroup.m_InputField.GetText();
            try
            {
                var code = RoomTransport.Normalize(text);
                var row = RoomMenu.Lobbies.FirstOrDefault(x => x.Code == code);
                if (row != null) JoinLobby(row);
                else RoomMenu.Browse(code);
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
                Panel_Confirmation.ConfirmationType.Rename, "Lobby password (8-32 characters)", "",
                Panel_Confirmation.ButtonLayout.Button_2, "GAMEPLAY_Confirm", "GAMEPLAY_Cancel",
                Panel_Confirmation.Background.Transperent, new Action(() =>
                {
                    string value = InterfaceManager.GetPanel<Panel_Confirmation>().m_CurrentGroup.m_InputField.GetText();
                    if (string.IsNullOrWhiteSpace(value) || value.Length < 8 || value.Length > 32)
                        DoOKMessage("FrostBound", "Use 8-32 characters for the lobby password.");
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

        internal static void ShowLobbyList() => ShowPage(SandboxMenuOverride.Lobbies);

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
                RoomMenu.Browse();
            }
        }

        static void JoinByCode()
        {
            InterfaceManager.GetPanel<Panel_Confirmation>().AddConfirmation(Panel_Confirmation.ConfirmationType.Rename, "FrostBound - Room code", "", Panel_Confirmation.ButtonLayout.Button_2, "GAMEPLAY_Connect", "GAMEPLAY_Cancel", Panel_Confirmation.Background.Transperent, new Action(OnJoinConfirm), null);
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

        public static void OnMapEditorTools()
        {
            DebugGUI.Toggle();
        }

        public static void SendSquadName()
        {
            ClientSend.SendCreateSquadRequest(InterfaceManager.GetPanel<Panel_Confirmation>().m_CurrentGroup.m_InputField.GetText());
        }

        public static void OnCreateSquad()
        {
            InterfaceManager.TrySetPanelEnabled<Panel_PauseMenu>(false);
            RemovePleaseWait();
            InterfaceManager.GetPanel<Panel_Confirmation>().AddConfirmation(Panel_Confirmation.ConfirmationType.Rename, "Input name for squad", "", Panel_Confirmation.ButtonLayout.Button_2, "GAMEPLAY_Confirm", "GAMEPLAY_Cancel", Panel_Confirmation.Background.Transperent, new Action(SendSquadName), null);
        }

        public static void OnLeaveSquad()
        {
            InterfaceManager.TrySetPanelEnabled<Panel_PauseMenu>(false);
            ClientSend.SendLeaveSquadRequest();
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

        [HarmonyLib.HarmonyPatch(typeof(Panel_PauseMenu), "ConfigureMenu", null)]
        public class Panel_PauseMenu_ConfigureMenu
        {
            public static void Postfix(Panel_PauseMenu __instance)
            {
                if (ModMain.s_MapEditor)
                {
                    AddButton(__instance.m_BasicMenu, "MAP EDITOR", "Opens map editor tools", 0, new Action(OnMapEditorTools));
                }else if (ModMain.Client.m_IsReady && ModMain.Client.m_Config.m_GameMode == "Lobby")
                {
                    if (!PlayersManager.s_InSquad)
                    {
                        AddButton(__instance.m_BasicMenu, "Create Squad", "Create Squad", 1, new Action(OnCreateSquad));

                    }
                    else
                    {
                        AddButton(__instance.m_BasicMenu, "Leave Squad", "Leave Squad", 1, new Action(OnLeaveSquad));
                    }
                }
            }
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

        public static void SelectGameModeForHost()
        {
            if (ModMain.Server == null || !ModMain.Server.m_IsReady)
            {
                SetSavesOverrideMode(SavesMenuOverride.GameModes);
                Panel_Sandbox Panel = InterfaceManager.GetPanel<Panel_Sandbox>();
                if (Panel)
                {
                    Panel.OnClickLoad();
                }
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

                    AddButton(__instance.m_BasicMenu, "GAMEPLAY_Join", ModMain.Server?.m_IsReady == true ? "Return to your game" : "Browse lobbies or enter a room code", 1, new Action(OnJoinPressed));
                    //AddButton(__instance.m_BasicMenu, "GAMEPLAY_MapEditor", "GAMEPLAY_MapEditorDescription", 2, new Action(GoToMapEditor));
                    AddButton(__instance.m_BasicMenu, "GAMEPLAY_Options", "GAMEPLAY_OptionsMultiplayerDescription", 2, new Action(OnSettingsPressed));

                    __instance.m_BasicMenu.SetBackAction(new Action(OnMuliplayerBackPressed));
                }
                else if (s_CurrenetMenuOverride == SandboxMenuOverride.Access)
                {
                    var menu = __instance.m_BasicMenu;
                    menu.Reset();
                    menu.UpdateTitle("Lobby access", "", Vector3.zero);
                    AddButton(menu, "Public", "Anyone can join through Steam Relay.", 0,
                        new Action(OnToHostMenu), literal: true);
                    AddButton(menu, "Password protected", "Listed publicly. Only players with the password can join.", 1,
                        new Action(() => PasswordPrompt(value => { hostPassword = value; OnToHostMenu(); })), literal: true);
                    menu.SetBackAction(new Action(OnMuliplayerHostBackPressed));
                }
                else if (s_CurrenetMenuOverride == SandboxMenuOverride.Lobbies)
                {
                    var menu = __instance.m_BasicMenu;
                    menu.Reset();
                    menu.UpdateTitle(RoomMenu.Lobbies.Length == 0 ? "No active lobbies" : "FrostBound lobbies", "", Vector3.zero);
                    int order = 0;
                    foreach (var lobby in RoomMenu.Lobbies)
                    {
                        string access = lobby.Locked ? "Password" : "Open";
                        string title = string.IsNullOrWhiteSpace(lobby.Name) ? lobby.Code : lobby.Name;
                        AddButton(menu, $"{title}   {lobby.Players}/{RoomTransport.Capacity}   {access}",
                            $"Room {lobby.Code}   Steam Relay required.", order++,
                            new Action(() => JoinLobby(lobby)), lobby.Players >= RoomTransport.Capacity, true);
                    }
                    AddButton(menu, "Refresh", "Find active lobbies", order++, new Action(() => RoomMenu.Browse()), literal: true);
                    AddButton(menu, "Enter code", "Join with a room code", order, new Action(JoinByCode), literal: true);
                    menu.SetBackAction(new Action(OnMuliplayerHostBackPressed));
                }
                else if(s_CurrenetMenuOverride == SandboxMenuOverride.Multiplayer_Host)
                {
                    __instance.m_BasicMenu.Reset();
                    __instance.m_BasicMenu.UpdateTitle(BuildInfo.ModName, "", Vector3.zero);

                    AddButton(__instance.m_BasicMenu, "GAMEPLAY_NewGame", "GAMEPLAY_DescriptionNewSurvival", 0, new Action(SelectGameModeForHost));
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

        public static void GoToMapEditor()
        {
            InterfaceManager.TrySetPanelEnabled<Panel_OptionsMenu>(false);
            ModMain.s_MapEditor = true;
            ModMain.SetupSurvivalSettings("Stalker", -666, "CoastalRegion");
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
            Con.AddConfirmation(Panel_Confirmation.ConfirmationType.ErrorMessage, Localization.Get(title), "\n" + Localization.Get(txt), Panel_Confirmation.ButtonLayout.Button_1, Panel_Confirmation.Background.Transperent, null, null);
        }

        public static void OpenSandbox()
        {
            SetMenuOverrideMode(SandboxMenuOverride.Original);
            InterfaceManager.TrySetPanelEnabled<Panel_Sandbox>(true);
        }

        public static void AcceptSquadInvite()
        {
            ClientSend.SendAcceptSquadInvite(s_PendingSquadInvite);
            s_PendingSquadInvite = "";
        }

        public static void RefuseSquadInvite()
        {
            ClientSend.SendRefuseJoinSquad(s_PendingSquadInvite);
            s_PendingSquadInvite = "";
        }

        public static void DoInviteSquadMessage(string SquadName)
        {
            RemovePleaseWait();
            s_PendingSquadInvite = SquadName;
            InterfaceManager.GetPanel<Panel_Confirmation>().AddConfirmation(Panel_Confirmation.ConfirmationType.Confirm, $"Do you want to join squad {SquadName}?", Panel_Confirmation.ButtonLayout.Button_2, "GAMEPLAY_Join", "GAMEPLAY_Cancel", Panel_Confirmation.Background.Transperent, new Action(AcceptSquadInvite), null);
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_PickUnits), "Refresh", null)]
        public class Panel_PickUnits_Refresh
        {
            public static bool Prefix(Panel_PickUnits __instance)
            {
                if (s_RaisBetHook != null)
                {
                    __instance.m_Label_NumUnits.text = __instance.m_numUnits.ToString() + "/" + __instance.m_maxUnits.ToString();
                    __instance.m_GearIcon.mainTexture = Utils.GetInventoryIconTextureFromPrefabName("GEAR_CashBundle");
                    __instance.m_Label_Description.text = "How much to bet?";

                    if(s_RaisBetHook.m_Player)
                    {
                        int CurrentBet = s_RaisBetHook.m_Player.m_Bet;
                        int MaxBet = s_RaisBetHook.m_Player.m_Game.GetMaxBet();
                        if (__instance.m_numUnits+ CurrentBet <= MaxBet)
                        {
                            int MinBet = (MaxBet+1)-(__instance.m_numUnits + CurrentBet);
                            __instance.m_Label_Description.text +=  $"\n[FF0000]You need to bet at least {MinBet} more![-]";
                        }
                    }

                    Utils.GetComponentInChildren<UILabel>(__instance.m_Execute_Button).text = Localization.Get("Bet");
                    Utils.GetComponentInChildren<UILabel>(__instance.m_ExecuteAll_Button).text = Localization.Get("ALL-IN");
                    __instance.m_ExecuteAction = PickUnitsExecuteAction.Drop;
                    __instance.m_ButtonLegendContainer.BeginUpdate();
                    __instance.m_ButtonLegendContainer.UpdateButton("Inventory_Examine", Utils.GetComponentInChildren<UILabel>(__instance.m_ExecuteAll_Button).text, true, 2, false);
                    __instance.m_ButtonLegendContainer.UpdateButton("Inventory_Equip", Utils.GetComponentInChildren<UILabel>(__instance.m_Execute_Button).text, true, 1, false);
                    __instance.m_ButtonLegendContainer.UpdateButton("Escape", "GAMEPLAY_ButtonBack", true, 0, true);
                    __instance.m_ButtonLegendContainer.EndUpdate();
                    __instance.m_ButtonIncrease.SetActive(__instance.m_numUnits < __instance.m_maxUnits);
                    __instance.m_ButtonDecrease.SetActive(__instance.m_numUnits > 0);
                    return false;
                }

                return true;
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_PickUnits), "OnExecute", null)]
        public class Panel_PickUnits_OnExecute
        {
            public static bool Prefix(Panel_PickUnits __instance)
            {
                if (s_RaisBetHook != null)
                {
                    int CurrentBet = s_RaisBetHook.m_Player.m_Bet;
                    int MaxBet = s_RaisBetHook.m_Player.m_Game.GetMaxBet();
                    if (__instance.m_numUnits + CurrentBet <= MaxBet)
                    {
                        HUDMessage.AddMessage($"[FF0000]You need to bet at least {MaxBet+1}![-]", true, true);
                        GameAudioManager.PlayGUIError();
                    }
                    else
                    {
                        s_RaisBetHook.SendActionRaise(__instance.m_numUnits);
                    }

                    
                    s_RaisBetHook = null;
                    __instance.ExitInterface();
                    return false;
                }

                return true;
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_PickUnits), "OnExecuteAll", null)]
        public class Panel_PickUnits_OnExecuteAll
        {
            public static bool Prefix(Panel_PickUnits __instance)
            {
                if (s_RaisBetHook != null)
                {
                    s_RaisBetHook.SendActionAllIN();
                    s_RaisBetHook = null;
                    __instance.ExitInterface();
                    return false;
                }

                return true;
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_PickUnits), "ExitInterface", null)]
        public class Panel_PickUnits_ExitInterface
        {
            public static bool Prefix(Panel_PickUnits __instance)
            {
                s_RaisBetHook = null;

                return true;
            }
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

        [HarmonyLib.HarmonyPatch(typeof(Panel_Confirmation), "CancelConfirmation", null)]
        public class Panel_Confirmation_CancelConfirmation
        {
            public static void Prefix(Panel_Confirmation __instance)
            {
                if (!ModMain.IsMultiplayer()) { return; }

                if (!string.IsNullOrEmpty(s_PendingSquadInvite))
                {
                    RefuseSquadInvite();
                }
            }
        }
        // Let the game apply visibility and locking together, including when Tab closes.
        [HarmonyLib.HarmonyPatch(typeof(InterfaceManager), "ShouldEnableMousePointer")]
        private static class PlayerPanelMousePointer
        {
            private static void Postfix(ref bool __result)
            {
                __result = PlayerPanel.ShowPointer(__result);
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(Il2Cpp.InputManager), "ProcessInput")]
        private static class InputManager_ProcessInput
        {
            private static bool Prefix()
            {
                if (!ModMain.IsMultiplayer()) { return true; }

                if (CanvasUI.m_ChatIsOpen || PlayerPanel.Interactive)
                {
                    return false;
                }
                return true;
            }
        }
        [HarmonyLib.HarmonyPatch(typeof(Il2Cpp.InputManager), "GetPlayerMovement")]
        private static class InputManager_GetPlayerMovement
        {
            private static void Postfix(ref Vector2 __result)
            {
                if (CanvasUI.m_ChatIsOpen || PlayerPanel.Interactive)
                {
                    __result = Vector2.zero;
                }
            }
        }
        [HarmonyLib.HarmonyPatch(typeof(Il2Cpp.InputManager), "GetCameraMovementMouse")]
        private static class InputManager_GetCameraMovementMouset
        {
            private static void Postfix(ref Vector2 __result)
            {
                if (CanvasUI.m_ChatIsOpen || PlayerPanel.Interactive)
                {
                    __result = Vector2.zero;
                }
            }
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

                    if(Panel && Panel.GetNumUnlockedFeats() == 0)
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
                        Panel.AddConfirmation(Panel_Confirmation.ConfirmationType.ErrorMessage, "You can't use custom experience mode in multiplayer!", Panel_Confirmation.ButtonLayout.Button_1, Panel_Confirmation.Background.Transperent, null);
                    }

                    return false;
                }
                else
                {
                    s_ExperienceModeToHost = selectedMenuItem.m_SandboxConfig.name;
                    s_LastMultiplayerWorldSeed = 0;
                    __instance.Enable(false);
                    InterfaceManager.TrySetPanelEnabled<Panel_Sandbox>(true);

                    List<string> RandomNames = PlayersDataManager.GetPossibleSquadNames();
                    string SelectedName = RandomNames[UnityEngine.Random.Range(0, RandomNames.Count)];

                    InterfaceManager.GetPanel<Panel_Confirmation>().AddConfirmation(Panel_Confirmation.ConfirmationType.Rename, Localization.Get("GAMEPLAY_NameForServer"), SelectedName, Panel_Confirmation.ButtonLayout.Button_2, "GAMEPLAY_Confirm", "GAMEPLAY_Cancel", Panel_Confirmation.Background.Transperent, new Action(OnServerNameConfirmed), null);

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
                        string SaveName = ServerSaves[i].Save.ServerName;
                        if (string.IsNullOrEmpty(SaveName))
                        {
                            SaveName = ServerSaves[i].Seed.ToString();
                        }

                        __instance.m_BasicMenu.AddItem(ServerSaves[i].Seed.ToString(), i, i, SaveName, Localization.Get("GAMEPLAY_DescriptionLoadSurvival"), null, new Action(__instance.OnSlotClicked), Color.clear, Color.clear);
                    }

                    __instance.m_SaveSpaceInfo.gameObject.SetActive(false);

                    return false;
                }
                else if(s_CurrenetSavesOverride == SavesMenuOverride.GameModes)
                {
                    __instance.m_DetailObjects.m_Details.SetActive(false);
                    List<DataStr.GameRules> GameModes = FilesManager.GetGameRulesList();

                    for (int i = 0; i < GameModes.Count; i++)
                    {
                        __instance.m_BasicMenu.AddItem(GameModes[i].m_LocalizationID, i, i, Localization.Get(GameModes[i].m_LocalizationID), "", null, new Action(__instance.OnSlotClicked), Color.clear, Color.clear);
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
                    __instance.Enable(false);
                    s_LastMultiplayerWorldSeed = world.Seed;
                    OnHostPressed();

                    return false;
                }
                if (s_CurrenetSavesOverride == SavesMenuOverride.GameModes)
                {
                    List<DataStr.GameRules> GameModes = FilesManager.GetGameRulesList();

                    s_GameModeModeToHost = GameModes[index].m_GameMode;

                    __instance.Enable(false);
                    SelectExpForHost();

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

        [HarmonyLib.HarmonyPatch(typeof(Panel_ChooseSandbox), "ConfigureMenu")]
        public class Panel_ChooseSandbox_ConfigureMenu
        {
            public static void Postfix(Panel_ChooseSandbox __instance)
            {
                if (s_CurrenetSavesOverride == SavesMenuOverride.GameModes)
                {
                    __instance.m_BasicMenu.UpdateTitle(Localization.Get("GAMEPLAY_GameMode"), "GAMEPLAY_ChooseYour", __instance.m_TitleHeaderOffset);
                }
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
                if (s_CurrenetSavesOverride == SavesMenuOverride.GameModes)
                {
                    string selectedItemId = __instance.m_BasicMenu.GetSelectedItemId();
                    UtilsPanelChoose.ProcessMenu(__instance.m_BasicMenu, false, false, new Action(__instance.BackWithouSFX), __instance.m_MouseButtonRename, null, __instance.m_MouseButtonDelete, null);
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
            SessionLabel = $"{ModMain.Client.m_Config.m_ServerName}_{Seed}";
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
