using Il2Cpp;
using Il2CppTMPro;
using LiteNetLib.Utils;
using FrostBoundClient;
using FrostBoundServer;
using UnityEngine;
using static FrostBound.PlayersManager;
using static FrostBoundServer.DataStr;

namespace FrostBound
{
    public class ClientHandle
    {
        public static void Welcome(NetDataReader Reader)
        {
            int ID = Reader.GetInt();
            Logger.Log(ConsoleColor.Cyan, $"Server welcomes me with my ID: {ID}");
            ClientSend.Welcome();
            MenuHook.RemovePleaseWait();
            MenuHook.DoPleaseWait(ModText.Get("Please wait..."), ModText.Get("Getting data about server..."));
            //MenuHook.DoOKMessage("Connected!", Message);
        }

        public static void ApplyConfig(DataStr.ServerConfig CFG)
        {
            ModMain.Client.m_Config = CFG;
            Logger.Log(ConsoleColor.Cyan, "Server config");
            Logger.Log(ConsoleColor.Cyan, "ServerName: " + CFG.m_ServerName);
            Logger.Log(ConsoleColor.Cyan, "PlayersMax: " + CFG.m_MaxPlayers);
            Logger.Log(ConsoleColor.Cyan, "Seed: " + CFG.m_Seed);
            Logger.Log(ConsoleColor.Cyan, "ExperienceMode: " + CFG.m_ExperienceMode);
            Logger.Log(ConsoleColor.Cyan, "VoicePort: " + CFG.m_VoicePort);
            Logger.Log(ConsoleColor.Cyan, "SceneToSpawn: " + CFG.m_SceneToSpawn);
            Logger.Log(ConsoleColor.Cyan, "GameMode: " + CFG.m_GameMode);
            Logger.Log(ConsoleColor.Cyan, "CheatsAllowed: " + CFG.m_CheatsAllowed);

            if (CFG.m_CheatsAllowed)
            {
                if(uConsole.m_Instance == null)
                {
                    DebugConsole.ReimplementConsole();
                }
            }
        }

        public static void ApplyRules(DataStr.GameRules Rules)
        {
            ModMain.Client.m_Rules = Rules;
        }

        public static void ServerConfig(NetDataReader Reader)
        {
            var (CFG, Rules) = Reader.GetSession();

            ApplyConfig(CFG);
            ApplyRules(Rules);

            PlayersManager.DestoryPlayers();
            PlayersManager.InitilizePlayers(CFG.m_MaxPlayers);

            ModMain.Client.m_IsReady = true;
            ModMain.Client.ProcessAllDelayedPackages();
            MenuHook.RemovePleaseWait();
            ModMain.SetupSurvivalSettings(CFG.m_ExperienceMode, CFG.m_Seed, CFG.m_SceneToSpawn);
            PlayersManager.DeactivateAllSpectatingTargets();

            if (CFG.m_VoicePort != 0)
            {
                ModMain.Client.ConnectToServerVoice();
            }

            //GameObject SoundPlayerPrefab = AssetManager.GetAssetFromBundle<GameObject>("JoinServer");
            //if (SoundPlayerPrefab)
            //{
            //    GameObject SoundPlayer = GameObject.Instantiate(SoundPlayerPrefab);
            //    SoundPlayer.GetComponent<AudioSource>().Play();
            //    SceneManager.DontDestroyOnLoad(SoundPlayer);
            //    UnityEngine.Object.Destroy(SoundPlayer, 15);
            //}
            //else
            //{
            //    Logger.Log(ConsoleColor.Red, "Can't load cringe audio. JoinServer prefab not exist!");
            //}
        }

        public static void ServerConfigUpdated(NetDataReader Reader)
        {
            var (CFG, Rules) = Reader.GetSession();

            ApplyConfig(CFG);
            ApplyRules(Rules);
        }

        public static void ClientPosition(NetDataReader Reader)
        {
            int PlayerID = Reader.GetInt();
            Vector3 Position = Reader.GetVector3Unity();

            Comps.NetworkPlayer Player = PlayersManager.GetPlayer(PlayerID);
            if(Player)
            {
                Player.SetPosition(Position);
            }
        }

        public static void ClientRotation(NetDataReader Reader)
        {
            int PlayerID = Reader.GetInt();
            Quaternion Rotation = Reader.GetQuaternionUnity();

            Comps.NetworkPlayer Player = PlayersManager.GetPlayer(PlayerID);
            if (Player)
            {
                Player.SetRotation(Rotation);
            }
        }

        public static void ClientSceneNotification(NetDataReader Reader)
        {
            int PlayerID = Reader.GetInt();
            bool Present = Reader.GetBool();

            Comps.NetworkPlayer Player = PlayersManager.GetPlayer(PlayerID);
            if (Player)
            {
                bool PreviousState = Player.gameObject.activeSelf;
                
                if (Present)
                {
                    Player.SetVisibile(true);
                } else
                {
                    Player.SetVisibile(false);
                    StoveDoors.SetRemote(PlayerID, "");
                }

                if(Present != PreviousState)
                {
                    Logger.Log("(ClientSceneNotification) Player ID " + PlayerID + " Visible " + Present);
                }
            }
        }
        public static void ClientHoldingGear(NetDataReader Reader)
        {
            int PlayerID = Reader.GetInt();
            string GearName = Reader.GetString();
            int GearVariant = Reader.GetInt();
            Comps.NetworkPlayer Player = PlayersManager.GetPlayer(PlayerID);
            if (Player)
            {
                Player.SetGear(GearName, GearVariant);
            }
        }

        public static void ClientCrouch(NetDataReader Reader)
        {
            int PlayerID = Reader.GetInt();
            bool IsCrouching = Reader.GetBool();
            Comps.NetworkPlayer Player = PlayersManager.GetPlayer(PlayerID);
            if (Player)
            {
                Player.SetCrouching(IsCrouching);
            }
        }
        public static void ClientAction(NetDataReader Reader)
        {
            int PlayerID = Reader.GetInt();
            int Action = Reader.GetInt();
            Comps.NetworkPlayer Player = PlayersManager.GetPlayer(PlayerID);
            if (Player)
            {
                Player.SetAcation(Action);
                StoveDoors.SetRemote(PlayerID, Reader.AvailableBytes > 0 ? Reader.GetString(64) : "");
            }
        }
        public static void ClientFire(NetDataReader Reader)
        {
            int PlayerID = Reader.GetInt();
            Comps.NetworkPlayer Player = PlayersManager.GetPlayer(PlayerID);
            if (Player)
            {
                Player.DoFire();
            }
        }
        public static void ClientDamagesMe(NetDataReader Reader)
        {
            float Damage = Reader.GetFloat();
            int PlayerID = Reader.GetInt();
            Comps.PlayerDamageColider.DamageZone BodyPart = (Comps.PlayerDamageColider.DamageZone)Reader.GetInt();
            string MeleeName = Reader.GetString();
            PlayersManager.OtherPlayerDamageMe(Damage, PlayerID, BodyPart, MeleeName);
        }
        public static void ClientProjectile(NetDataReader Reader)
        {
            int ShooterID = Reader.GetInt();
            Vector3 Pos = Reader.GetVector3Unity();
            Quaternion Rot = Reader.GetQuaternionUnity();
            string ProjectileName = Reader.GetString();
            float ExtraFloat = Reader.GetFloat();
            bool PlayEffect = Reader.GetBool();
            FrostBound.Logger.Log($"ClientProjectile {ProjectileName}");
            WeaponsManager.HandleProjectileSync(ShooterID, Pos, Rot, ProjectileName, PlayEffect, ExtraFloat);
        }
        public static void ClientProjectileThrow(NetDataReader Reader)
        {
            int ShooterID = Reader.GetInt();
            Vector3 Pos = Reader.GetVector3Unity();
            Quaternion Rot = Reader.GetQuaternionUnity();
            string ProjectileName = Reader.GetString();
            Vector3 Velocity = Reader.GetVector3Unity();
            Vector3 AngularVelocity = Reader.GetVector3Unity();
            float Fuse = Reader.GetFloat();
            FrostBound.Logger.Log($"ClientProjectileThrow {ProjectileName}");
            WeaponsManager.HandleProjectileSync(ShooterID, Pos, Rot, ProjectileName, true, Velocity, AngularVelocity, Fuse);
        }
        public static void KillFeedMessage(NetDataReader Reader)
        {
            DataStr.KillFeedMessage Message = Reader.GetKillFeedMessage();
            FrostBound.Logger.Log("KillFeedMessage");
            FrostBound.Logger.Log("- m_Killer" + Message.m_Killer);
            FrostBound.Logger.Log("- m_Victim" + Message.m_Victim);
            FrostBound.Logger.Log("- m_Assist" + Message.m_Assist);
            FrostBound.Logger.Log("- m_DeathReason" + Message.m_DeathReason.ToString());
            FrostBound.Logger.Log("- m_Flags:");
            foreach (DataStr.KillFeedFlag Flag in Message.m_Flags)
            {
                FrostBound.Logger.Log("-- Flag: " + Flag.ToString());
            }
            CanvasUI.AddKillFeedMessage(Message);
        }
        public static void ClientName(NetDataReader Reader)
        {
            string ClientName = Reader.GetString();
            int ClientID = Reader.GetInt();
            Logger.Log(ConsoleColor.Cyan, "Player: " + ClientName+" with ID "+ClientID);
            PlayersManager.SetPlayerName(ClientID, ClientName);
        }
        public static void ClientRequestRespawn(NetDataReader Reader)
        {
            Vector3 Position = Reader.GetVector3Unity();
            Quaternion Rotation = Reader.GetQuaternionUnity();
            bool RespawnAnim = Reader.GetBool();

            PlayersManager.DeactivateAllSpectatingTargets();
            PlayersManager.RespawnOnPoint(Position, Rotation, RespawnAnim);
        }

        public static void ClientInjectedItem(NetDataReader Reader)
        {
            int PlayerID = Reader.GetInt();
            string GearName = Reader.GetString();
            int ObjectID = Reader.GetInt();
            Vector3 Position = Reader.GetVector3Unity();
            Quaternion Rotation = Reader.GetQuaternionUnity();

            PlayersManager.GetPlayer(PlayerID).AddInjectedItem(GearName, ObjectID, Position, Rotation);
        }
        public static void ClientRemoveInjectedItem(NetDataReader Reader)
        {
            int PlayerID = Reader.GetInt();
            string GearName = Reader.GetString();
            int DamageZone = Reader.GetInt();

            PlayersManager.GetPlayer(PlayerID).RemoveInjectedItem(GearName, (Comps.PlayerDamageColider.DamageZone)DamageZone);
        }

        public static void ClientGettingDamage(NetDataReader Reader)
        {
            int PlayerID = Reader.GetInt();

            PlayersManager.GetPlayer(PlayerID).DoGetDamage();
        }

        public static void ClientSendGear(NetDataReader Reader)
        {
            DataStr.GearDataVisual Visual = Reader.GetGearVisual();

            GearsSync.HandleGearDropped(Visual);
        }

        public static void ClientPickUpGear(NetDataReader Reader)
        {
            bool GotGear = Reader.GetBool();
            try
            {
                MenuHook.RemovePleaseWait();
                FireHook.FinishCookingAction();
            }
            catch (Exception ex) { Logger.Log(ConsoleColor.Red, $"Pickup UI: {ex.Message}"); }

            if (GotGear)
            {
                string GearName = Reader.GetString();
                string JSON = Reader.GetString();
                bool DropAround = Reader.GetBool();
                float TimeBeingCooked = Reader.GetFloat();
                string CookingResult = Reader.GetString();
                float Volume = Reader.GetFloat();
                int Style = Reader.GetInt();
                string GUID = Reader.GetString();
                string token = Reader.GetString();
                GearsSync.HandleGearPickUp(new GearsSync.GearPickedElement(GearName, JSON, DropAround, false, TimeBeingCooked, CookingResult, Volume, Style, GUID)
                    { Token = token, Scene = ModMain.GetCurrentSceneName() });
            }
            else
            {
                FrostBound.Logger.Log(ConsoleColor.Red, "ClientPickUpGear, gear no longer exist.");
                GearsSync.PickUpFailed();
            }
        }

        public static void ClientRemoveGear(NetDataReader Reader)
        {
            string GUID = Reader.GetString();

            GearsSync.HandleGearRemove(GUID);
        }

        public static void ClientOpenableInteraction(NetDataReader Reader)
        {
            string GUID = Reader.GetString();
            bool OpenState = Reader.GetBool();
            bool AllowAudio = Reader.GetBool();

            OpenablesSync.HandleOpenableSync(GUID, OpenState, AllowAudio);
        }

        public static void ClientClothing(NetDataReader Reader)
        {
            DataStr.ClothingData Data = Reader.GetClothingData();
            int FromID = Reader.GetInt();

            PlayersManager.GetPlayer(FromID).SetClothing(Data);
        }

        public static void ClientTryInteract(NetDataReader Reader)
        {
            bool Result = Reader.GetBool();
            PlayersManager.HandleTryInteract(Result);
        }

        public static void ClientInVehicle(NetDataReader Reader)
        {
            int PlayerID = Reader.GetInt();
            bool InVechicle = Reader.GetBool();
            Comps.NetworkPlayer Player = PlayersManager.GetPlayer(PlayerID);
            if (Player)
            {
                Player.SetInVehicle(InVechicle);
            }
        }

        public static void ClientStatusMessage(NetDataReader Reader)
        {
            int PlayerID = Reader.GetInt();
            int Status = Reader.GetInt();

            if(Status == 0)
            {
                CanvasUI.AddLeaveMessage(PlayerID);
            }else if(Status == 1)
            {
                CanvasUI.AddJoinMessage(PlayerID);
            }
        }
        public static void ClientDeathPackAdded(NetDataReader Reader)
        {
            DataStr.DeathPack Pack = Reader.GetDeathPack();
            DeathPacksManager.HandleDeathPack(Pack.m_Prefab, Pack.m_Position.ConvertToUnity(), Pack.m_Rotation.ConvertToUnity(), Pack.m_GUID, Pack.m_Owner);
        }

        public static void ClientDeathPackRemoved(NetDataReader Reader)
        {
            string GUID = Reader.GetString();
            DeathPacksManager.HandleDeathPackRemoved(GUID);
        }
        public static void ClientContainerOpen(NetDataReader Reader)
        {
            string CompressedJSON = Reader.GetString();
            MenuHook.RemovePleaseWait();
            ContainersSync.HandleContainerOpen(CompressedJSON);
        }
        public static void ServerContainerDataArrived(NetDataReader Reader)
        {
            bool Result = Reader.GetBool();
            MenuHook.RemovePleaseWait();
            ContainersSync.HandleClosePanel();
        }

        public static void ClientContainerStateUpdated(NetDataReader Reader)
        {
            string GUID = Reader.GetString();
            int State = Reader.GetInt();

            ContainersSync.HandleStateUpdated(GUID, State);
        }

        public static void ClientRespawnAsSpectator(NetDataReader Reader)
        {
            PlayersManager.RespawnAsSpecator();
        }

        public static void ClientSpawnProp(NetDataReader Reader)
        {
            DataStr.PropData PropData = Reader.GetPropData();
            PropsManager.HandlePropSpawn(PropData);
        }

        public static void ClientMoveProp(NetDataReader Reader)
        {
            string GUID = Reader.GetString();
            Vector3 Position = Reader.GetVector3Unity();

            if (!Reader.GetBool())
            {
                PropsManager.HandlePropMoved(GUID, Position);
            }
            else // If predictable
            {
                PropsManager.HandlePropMoved(GUID, Position, Reader.GetVector3Unity(), Reader.GetVector3Unity());
            }
        }

        public static void ClientRemoveProp(NetDataReader Reader)
        {
            string PropGUID = Reader.GetString();
            PropsManager.HandlePropRemove(PropGUID);
        }

        public static void ClientTilt(NetDataReader Reader)
        {
            int PlayerID = Reader.GetInt();
            float Tilt = Reader.GetFloat();

            Comps.NetworkPlayer Player = PlayersManager.GetPlayer(PlayerID);
            if (Player)
            {
                Player.SetTilt(Tilt);
            }
        }

        public static void ClientBloodLosses(NetDataReader Reader)
        {
            int PlayerID = Reader.GetInt();
            int BloodLosses = Reader.GetInt();

            Comps.NetworkPlayer Player = s_Players[PlayerID];

            if (Player)
            {
                Player.m_BloodLosses = BloodLosses;
            }
        }

        public static void ClientReviveRequest(NetDataReader Reader)
        {
            int ReviverID = Reader.GetInt();

            if (GameManager.GetBrokenBody().HasAffliction)
            {
                PlayersManager.RevivedViaEmergencyStim(ReviverID);
            }
        }

        public static void ClientChatMessage(NetDataReader Reader)
        {
            int From = Reader.GetInt();
            string Message = Reader.GetString();

            CanvasUI.HandleChatMessage(From == -1 ? ModText.Get(Message) : Message, From);
        }

        public static void ServerUpdateInGameTime(NetDataReader Reader)
        {
            float ElapsedInGameHours = Reader.GetFloat();
            float NormalizedTOD = Reader.GetFloat();
            bool EveryoneIsSleeping = Reader.GetBool();
            int PlayersReady = Reader.GetInt();
            int TotalPlayers = Reader.GetInt();

            UniStormWeatherSystem Uni = GameManager.GetUniStorm();

            if (Uni)
            {
                Uni.SetElapsedHours(ElapsedInGameHours);
                Uni.SetNormalizedTime(NormalizedTOD);
            }

            if(ModMain.Client != null && ModMain.Client.m_IsReady)
            {
                ModMain.Client.m_LastServerTime = ElapsedInGameHours;
            }

            SleepHook.SetEveryoneIsSleeping(EveryoneIsSleeping);

            if (SleepHook.s_LastPlayersReadyForAccelerate != PlayersReady)
            {
                SleepHook.s_LastPlayersReadyForAccelerate = PlayersReady;

                Panel_HUD Panel = InterfaceManager.GetPanel<Panel_HUD>();
                if (Panel)
                {
                    HUDMessage.HUDMessageInfo msg = new HUDMessage.HUDMessageInfo();
                    msg.m_Text = $"{PlayersReady} / {TotalPlayers} {Localization.Get("GAMEPLAY_PlayersReady_Accelerate")}";
                    HUDMessage.ShowMessage(Panel, msg);
                }
            }
        }

        public static void ClientStartFire(NetDataReader Reader)
        {
            string GUID = Reader.GetString();
            float MaxBurnTime = Reader.GetFloat();
            float ElapsedBurnTime = Reader.GetFloat();
            float FuelHeatIncress = Reader.GetFloat();
            float Heat = Reader.GetFloat();
            float InnerRadius = Reader.GetFloat();
            float OutterRadius = Reader.GetFloat();
            int State = Reader.GetInt();
            bool IsDynamic = Reader.GetBool();

            if (IsDynamic)
            {
                Vector3 Position = Reader.GetVector3Unity();
                Quaternion Rotation = Reader.GetQuaternionUnity();

                FireHook.CreateCampfire(GUID, Position, Rotation);
            }
            FireHook.HandleFireSync(GUID, MaxBurnTime, ElapsedBurnTime, FuelHeatIncress, Heat, InnerRadius, OutterRadius, (FireState)State);
        }
        public static void ClientAddFuel(NetDataReader Reader)
        {
            string GUID = Reader.GetString();

            FireHook.HandleAddFuel(GUID);
        }

        public static void ClientTakeTorch(NetDataReader Reader)
        {
            bool Allowed = Reader.GetBool();

            if (Allowed)
            {
                FireHook.TakeTorch();
            }
            else
            {
                FireHook.TakeTorchFailed();
            }
        }

        public static void ClientDismantleCampfire(NetDataReader Reader)
        {
            string GUID = Reader.GetString();

            FireHook.HandleRemoveFire(GUID);
        }

        public static void ClientCharcoalCollect(NetDataReader Reader)
        {
            int Charcoal = Reader.GetInt();
            MenuHook.RemovePleaseWait();

            if(Charcoal > 0)
            {
                FireHook.HandleCharcoal(Charcoal);
            }
            else
            {
                GameAudioManager.PlayGUIError();
                HUDMessage.AddMessage(ModText.Get("No charcoal to collect"), true, true);
            }
        }
        public static void ClientRequestFreeCookingSlot(NetDataReader Reader)
        {
            int SlotIndex = Reader.GetInt();
            MenuHook.RemovePleaseWait();

            if (SlotIndex != -1)
            {
                FireHook.HandleFreeCookingSlot(SlotIndex);
            }
            else
            {
                GameAudioManager.PlayGUIError();

                if (FireHook.s_AnySlotsMode)
                {
                    HUDMessage.AddMessage(ModText.Get("There no free cooking slots left!"), true, true);
                }
                else
                {
                    HUDMessage.AddMessage(ModText.Get("This cooking slot is already in use!"), true, true);
                }
                FireHook.FinishCookingAction();
            }
        }

        public static void ClientGearCookingInteration(NetDataReader Reader)
        {
            string GearGUID = Reader.GetString();
            string FireGUID = Reader.GetString();

            MenuHook.RemovePleaseWait();
            FireHook.HandleCookingInteraction(GearGUID, FireGUID);
        }

        public static void ServerGearBeingCookedProgress(NetDataReader Reader)
        {
            string GearGUID = Reader.GetString();
            float Progress = Reader.GetFloat();

            GearsSync.HandleGearCooking(GearGUID, Progress);
        }

        public static void ServerWaterRefund(NetDataReader Reader)
        {
            float Volume = Reader.GetFloat();
            bool GoodWater = Reader.GetBool();

            if (GameManager.GetInventoryComponent())
            {
                if (GoodWater)
                {
                    GameManager.GetInventoryComponent().AddToWaterSupply(new Il2CppTLD.IntBackedUnit.ItemLiquidVolume(FireHook.ConvertVolumeToUnits(Volume)), LiquidQuality.Potable);
                }
                else
                {
                    GameManager.GetInventoryComponent().AddToWaterSupply(new Il2CppTLD.IntBackedUnit.ItemLiquidVolume(FireHook.ConvertVolumeToUnits(Volume)), LiquidQuality.NonPotable);
                }
            }
        }

        public static void ServerWeather(NetDataReader Reader)
        {
            DataStr.WeatherSyncData Data = Reader.GetWeather();

            WeatherHook.HandleWeatherSync(Data);
        }

        public static void ClientHarvest(NetDataReader Reader)
        {
            string GUID = Reader.GetString();

            HarvestHook.HandleRemove(GUID);
        }

        public static void ClientBreakDown(NetDataReader Reader)
        {
            string GUID = Reader.GetString();

            BreakDownHook.HandleRemove(GUID);
        }

        public static void ClientWaterSourceInteraction(NetDataReader Reader)
        {
            bool Result = Reader.GetBool();
            string GUID = Reader.GetString();
            float Current = Reader.GetFloat();
            bool IsGood = Reader.GetBool();

            if (Result)
            {
                WaterSourceSync.HandleWaterSource(GUID, Current, IsGood);
            }
            else
            {
                HUDMessage.AddMessage(ModText.Get("Interaction blocked by other player!"), true, true);
                GameAudioManager.PlayGUIError();
            }
        }

        public static void ServerAnimalControlRequest(NetDataReader Reader)
        {
            string PrefabName = Reader.GetString();
            string GUID = Reader.GetString();
            string SpawnerGUID = Reader.GetString();
            Vector3 Position = Reader.GetVector3Unity();
            Quaternion Rotation = Reader.GetQuaternionUnity();
            int AiState = Reader.GetInt();
            bool IsBleeding = Reader.GetBool();
            float Health = Reader.GetFloat();
            float BleedingMinutes = Reader.GetFloat();
            int PreviousState = Reader.GetInt();
            Vector3 SpawnPos = Reader.GetVector3Unity();

            AnimalsManager.HandleControlRequest(PrefabName, GUID, SpawnerGUID, Position, Rotation, AiState, IsBleeding, Health, BleedingMinutes, PreviousState, SpawnPos);
        }
        public static void ClientAnimalControlReply(NetDataReader Reader)
        {
            string PrefabName = Reader.GetString();
            string GUID = Reader.GetString();
            string SpawnerGUID = Reader.GetString();
            Vector3 Position = Reader.GetVector3Unity();
            Quaternion Rotation = Reader.GetQuaternionUnity();
            DataStr.AnimatorData AnimatorData = Reader.GetAnimatorData();
            bool IsBleeding = Reader.GetBool();
            int AiState = Reader.GetInt();
            int PreviousState = Reader.GetInt();
            Vector3 Velocity = Reader.GetVector3Unity();
            bool IsBeingHeld = Reader.GetBool();

            AnimalsManager.HandleSync(PrefabName, GUID, SpawnerGUID, Position, Rotation, AnimatorData, IsBleeding, AiState, PreviousState, Velocity, IsBeingHeld);
        }
        public static void ServerAnimalRemoved(NetDataReader Reader)
        {
            string GUID = Reader.GetString();

            AnimalsManager.HandleRemove(GUID, "(by server)");
        }
        public static void ClientAnimalDamage(NetDataReader Reader)
        {
            string GUID = Reader.GetString();
            float Damage = Reader.GetFloat();
            float BleedingMinutes = Reader.GetFloat();
            int DamageSource = Reader.GetInt();
            string Colider = Reader.GetString();

            AnimalsManager.HandleDamage(GUID, Damage, BleedingMinutes, DamageSource, Colider);
        }
        public static void ClientAnimalAddArrow(NetDataReader Reader)
        {
            string GUID = Reader.GetString();
            AnimalEntity.ArrowData Arow = Reader.GetArrowData();

            AnimalsManager.HandleArrow(GUID, Arow);
        }
        public static void ClientAnimalCorpse(NetDataReader Reader)
        {
            string PrefabName = Reader.GetString();
            string GUID = Reader.GetString();
            Vector3 Position = Reader.GetVector3Unity();
            Quaternion Rotation = Reader.GetQuaternionUnity();

            AnimalsManager.HandleCorpse(GUID, PrefabName, Position, Rotation);
        }
    }
}
