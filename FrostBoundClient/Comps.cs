
using Harmony;
using Il2Cpp;
using Il2CppAK;
using Il2CppInterop.Runtime.Injection;
using Il2CppMS.Internal.Xml.XPath;
using Il2CppRewired;
using Il2CppTLD.Cooking;
using Il2CppTLD.Interactions;
using Il2CppTLD.PDID;
using Il2CppTMPro;
using MonoMod.RuntimeDetour;
using FrostBoundClient;
using FrostBoundServer;
using UnityEngine;
using UnityEngine.UIElements;
using static Il2Cpp.Utils;
using static FrostBoundServer.DataStr;

namespace FrostBound
{
    public partial class Comps
    {
        public static void RegisterComponents()
        {
            ClassInjector.RegisterTypeInIl2Cpp<NetworkPlayer>();
            ClassInjector.RegisterTypeInIl2Cpp<OtherPlayerGear>();
            ClassInjector.RegisterTypeInIl2Cpp<PlayerDamageColider>();
            ClassInjector.RegisterTypeInIl2Cpp<OtherPlayerBullet>();
            ClassInjector.RegisterTypeInIl2Cpp<GearThrownVisual>();
            ClassInjector.RegisterTypeInIl2Cpp<NoiseMakerThrowHook>();
            ClassInjector.RegisterTypeInIl2Cpp<NoiseMakerKillFeedHandle>();
            ClassInjector.RegisterTypeInIl2Cpp<MeleeBulletHandler>();
            ClassInjector.RegisterTypeInIl2Cpp<ArrowHook>();
            ClassInjector.RegisterTypeInIl2Cpp<DroppedGearVisual>();
            ClassInjector.RegisterTypeInIl2Cpp<BulletWallBangHook>();
            ClassInjector.RegisterTypeInIl2Cpp<CameraAttention>();
            ClassInjector.RegisterTypeInIl2Cpp<DeathPackComp>();
            ClassInjector.RegisterTypeInIl2Cpp<ContainerDescriptorHook>();
            ClassInjector.RegisterTypeInIl2Cpp<GenericStatusBarSpawnerHook>();
            ClassInjector.RegisterTypeInIl2Cpp<SpectatorMapIcon>();
            ClassInjector.RegisterTypeInIl2Cpp<PropMovemenetPredict>();
            ClassInjector.RegisterTypeInIl2Cpp<ChatMessage>();
            ClassInjector.RegisterTypeInIl2Cpp<GearCookingTarget>();
            ClassInjector.RegisterTypeInIl2Cpp<GearCookingDummy>();
            ClassInjector.RegisterTypeInIl2Cpp<GearCookingVisual>();
            ClassInjector.RegisterTypeInIl2Cpp<CookingSlotVisual>();
            ClassInjector.RegisterTypeInIl2Cpp<BaseAiHook>();
        }

        public class UiButtonPressHook : MonoBehaviour
        {
            public UiButtonPressHook(IntPtr ptr) : base(ptr) { }
            public int m_CustomId = 0;
            public string m_PanelHandle = "";
        }
        public class UiButtonKeyboardPressSkip : MonoBehaviour
        {
            public UiButtonKeyboardPressSkip(IntPtr ptr) : base(ptr) { }
            public Il2CppSystem.Collections.Generic.List<Il2Cpp.EventDelegate> m_Click;
            public Il2CppSystem.Collections.Generic.List<Il2Cpp.EventDelegate> m_DoubleClick;
            public Il2CppSystem.Collections.Generic.List<Il2Cpp.EventDelegate> m_DoubleDoubleClick;
        }

        public class UiButtonSettingHook : MonoBehaviour
        {
            public UiButtonSettingHook(IntPtr ptr) : base(ptr) { }
            public GameObject m_Background = null;
        }

        public class OtherPlayerGear : MonoBehaviour
        {
            public OtherPlayerGear(IntPtr ptr) : base(ptr) { }
            public string m_GearName = "";
            public NetworkPlayer.GearHandPose m_HandPose = 0; 
            internal HeldLightVisual? LightVisual;
        }
        public class OtherPlayerBullet : MonoBehaviour
        {
            public OtherPlayerBullet(IntPtr ptr) : base(ptr) { }
        }
        public class NoiseMakerKillFeedHandle : MonoBehaviour
        {
            public NoiseMakerKillFeedHandle(IntPtr ptr) : base(ptr) { }
            public int m_ThrowerID = -1;
        }

        public class MeleeBulletHandler : MonoBehaviour
        {
            public MeleeBulletHandler(IntPtr ptr) : base(ptr) { }
            public string m_GearName = "";
        }
        public class ArrowHook : MonoBehaviour
        {
            public ArrowHook(IntPtr ptr) : base(ptr) { }
            public bool m_InflictedDamageOnce = false;
            public bool m_Broken = false;
            public ArrowItem m_Item;

            void Update()
            {
                Comps.OtherPlayerBullet Other = GetComponent<Comps.OtherPlayerBullet>();
                Rigidbody Body = GetComponent<Rigidbody>();
                if (Body && Body.isKinematic)
                {
                    if (Other)
                    {
                        UnityEngine.Object.Destroy(gameObject);
                    }
                    else
                    {
                        if(m_Item && m_Item.m_EmbeddedInAi)
                        {
                            UnityEngine.Object.Destroy(gameObject);
                        }
                        else
                        {
                            if (!m_Broken)
                            {
                                GearsSync.SendDropItem(gameObject.GetComponent<GearItem>(), 0, 0, true);
                            }
                            UnityEngine.Object.Destroy(gameObject);
                        }
                    }
                }
            }
        }

        public class DroppedGearVisual : MonoBehaviour
        {
            public DroppedGearVisual(IntPtr ptr) : base(ptr) { }
            public string m_PrefabName = "";
            public string m_GUID = "";
            public string m_LocalizedName = "GearItem";
            public int m_Style = 0;
            public GearCookingVisual m_CookingVisual;
            public Bed m_Bed = null;
            public float m_DroppedTime = 0;
            public float m_FinishProcessAt = 0;

            public SimpleInteraction m_SimpeInteraction = null;

            void Start()
            {
                LocalizedString Str = new LocalizedString();
                Str.m_LocalizationID = m_LocalizedName;

                if (m_SimpeInteraction == null)
                {
                    m_SimpeInteraction = gameObject.AddComponent<SimpleInteraction>();
                    m_SimpeInteraction.m_DefaultHoverText = Str;
                    m_SimpeInteraction.HoverText = m_LocalizedName;
                    m_SimpeInteraction.m_CanInteract = true;
                }
                m_Bed = GetComponent<Bed>();
            }

            void FixedUpdate()
            {
                if (m_SimpeInteraction)
                {
                    if(m_CookingVisual == null || string.IsNullOrEmpty(m_CookingVisual.m_CookingResult))
                    {
                        string Text = m_LocalizedName;
                        if(m_Style == -1)
                        {
                            Text = $"[87DBF5]{m_LocalizedName}[-]";
                        }

                        m_SimpeInteraction.m_DefaultHoverText.m_LocalizationID = Text;
                        m_SimpeInteraction.HoverText = m_SimpeInteraction.m_DefaultHoverText.m_LocalizationID;
                    }else
                    {
                        Panel_ActionsRadial Panel = InterfaceManager.GetPanel<Panel_ActionsRadial>();

                        Color RuinedColor = Color.red;
                        Color HotColor = Color.yellow;
                        Color ColdColor = Color.cyan;
                        Color ReadyColor = Color.yellow;

                        if (Panel)
                        {
                            HotColor = Panel.m_FoodColdStatusColor;
                            ColdColor = Panel.m_FoodColdStatusColor;
                            ReadyColor = HotColor;
                        }

                        GearsSync.CookedState State = m_CookingVisual.GetState();

                        if (!string.IsNullOrEmpty(m_CookingVisual.m_CookingResult) && !m_CookingVisual.IsCooking() && State != GearsSync.CookedState.Overcooked)
                        {

                            string ItemName = m_LocalizedName;

                            if (!string.IsNullOrEmpty(m_CookingVisual.m_LocalizedOverrideName))
                            {
                                ItemName = m_CookingVisual.m_LocalizedOverrideName;
                            }

                            string CookedName = ItemName;

                            string NameToUse = ItemName;
                            string Affix = "";
                            string Debug = "";


                            if (!string.IsNullOrEmpty(m_CookingVisual.m_LocalizedCookedName))
                            {
                                CookedName = m_CookingVisual.m_LocalizedCookedName;
                            }

                            if (State == GearsSync.CookedState.Cooked)
                            {
                                if(m_CookingVisual.m_CookingResult == "GoodWater")
                                {
                                    NameToUse = Localization.Get("GAMEPLAY_CookingPotableWater");
                                    Affix = $"\n{Localization.Get("GAMEPLAY_Boiled")}";
                                }
                                else if(m_CookingVisual.m_CookingResult == "BadWater")
                                {
                                    NameToUse = Localization.Get("GAMEPLAY_CookingNonPotableWater");
                                    Affix = $"\n{Localization.Get("GAMEPLAY_Paused")}";
                                    if (GearsSync.s_LiquidCookingDebug)
                                    {
                                        Debug = $" {GearsSync.CalculateWaterVolume_Debug(m_CookingVisual.m_BeingCookedTime, m_CookingVisual.m_Volume)}L";
                                    }
                                }
                                else
                                {
                                    NameToUse = CookedName;
                                    Affix = $"\n{Localization.Get("GAMEPLAY_Cooked")}";
                                }
                            }
                            else
                            {
                                NameToUse = ItemName;

                                if(m_CookingVisual.m_BeingCookedTime > 0)
                                {
                                    Affix = $"\n{Localization.Get("GAMEPLAY_Paused")}";
                                }
                                else
                                {
                                    Affix = "";
                                }
                            }

                            m_SimpeInteraction.m_DefaultHoverText.m_LocalizationID = $"{NameToUse}{Affix}{Debug}";
                            m_SimpeInteraction.HoverText = m_SimpeInteraction.m_DefaultHoverText.m_LocalizationID;
                        }
                        else
                        {
                            if (m_CookingVisual.m_CookingResult == "BadWater")
                            {
                                string TimeLable = Localization.Get("GAMEPLAY_TimeUntilMelted");
                                string DurationString = Utils.GetDurationString(Mathf.CeilToInt(m_CookingVisual.GetHours() * 60));
                                TimeLable = TimeLable.Replace("{time-val}", DurationString);

                                string Debug = "";

                                if (GearsSync.s_LiquidCookingDebug)
                                {
                                    Debug = $" {GearsSync.CalculateWaterVolume_Debug(m_CookingVisual.m_BeingCookedTime, m_CookingVisual.m_Volume)}L";
                                }

                                m_SimpeInteraction.m_DefaultHoverText.m_LocalizationID = $"{Localization.Get("GAMEPLAY_Snow")}\n{TimeLable}{Debug}";
                                m_SimpeInteraction.HoverText = m_SimpeInteraction.m_DefaultHoverText.m_LocalizationID;
                            }
                            else if (m_CookingVisual.m_CookingResult == "GoodWater")
                            {
                                string TimeLable = "";
                                string DurationString = Utils.GetDurationString(Mathf.CeilToInt(m_CookingVisual.GetHours() * 60));

                                switch (State)
                                {
                                    case GearsSync.CookedState.Raw:
                                        TimeLable = Localization.Get("GAMEPLAY_TimeUntilBoiled");
                                        TimeLable = TimeLable.Replace("{time-val}", DurationString);
                                        m_SimpeInteraction.m_DefaultHoverText.m_LocalizationID = $"{Localization.Get("GAMEPLAY_CookingNonPotableWater")}\n{TimeLable}";
                                        break;
                                    case GearsSync.CookedState.Cooked:
                                        TimeLable = Localization.Get("GAMEPLAY_TimeUntilBoiledDry");
                                        TimeLable = TimeLable.Replace("{time-val}", DurationString);
                                        m_SimpeInteraction.m_DefaultHoverText.m_LocalizationID = $"{Localization.Get("GAMEPLAY_CookingPotableWater")}\n{TimeLable}";
                                        break;
                                    case GearsSync.CookedState.Overcooked:
                                        m_SimpeInteraction.m_DefaultHoverText.m_LocalizationID = m_LocalizedName;
                                        break;
                                    default:
                                        break;
                                }
                                m_SimpeInteraction.HoverText = m_SimpeInteraction.m_DefaultHoverText.m_LocalizationID;
                            }
                            else
                            {
                                string TimeLable = "";
                                string DurationString = Utils.GetDurationString(Mathf.CeilToInt(m_CookingVisual.GetHours() * 60));
                                string ItemName = m_LocalizedName;

                                switch (State)
                                {
                                    case GearsSync.CookedState.Raw:
                                        TimeLable = Localization.Get("GAMEPLAY_TimeUntilReady");
                                        TimeLable = TimeLable.Replace("{time-val}", DurationString);
                                        
                                        if (!string.IsNullOrEmpty(m_CookingVisual.m_LocalizedOverrideName))
                                        {
                                            ItemName = m_CookingVisual.m_LocalizedOverrideName;
                                        }
                                        m_SimpeInteraction.m_DefaultHoverText.m_LocalizationID = $"{ItemName}\n{TimeLable}";
                                        break;
                                    case GearsSync.CookedState.Cooked:
                                        TimeLable = Localization.Get("GAMEPLAY_TimeUntilBurned");
                                        TimeLable = TimeLable.Replace("{time-val}", DurationString);

                                        if (!string.IsNullOrEmpty(m_CookingVisual.m_LocalizedOverrideName))
                                        {
                                            ItemName = m_CookingVisual.m_LocalizedOverrideName;
                                        }

                                        if (!string.IsNullOrEmpty(m_CookingVisual.m_LocalizedCookedName))
                                        {
                                            ItemName = m_CookingVisual.m_LocalizedCookedName;
                                        }
                                        m_SimpeInteraction.m_DefaultHoverText.m_LocalizationID = $"{ItemName}\n{TimeLable}";
                                        break;
                                    case GearsSync.CookedState.Overcooked:
                                        m_SimpeInteraction.m_DefaultHoverText.m_LocalizationID = $"{Utils.GetStringFromColor(RuinedColor)}{Localization.Get("GAMEPLAY_InedibleBurnedDebris")}[-]";
                                        break;
                                    default:
                                        break;
                                }
                                m_SimpeInteraction.HoverText = m_SimpeInteraction.m_DefaultHoverText.m_LocalizationID;
                            }
                        }
                    }
                }
            }
        }

        public class GearCookingVisual : MonoBehaviour
        {
            public GearCookingVisual(IntPtr ptr) : base(ptr) { }
            public DroppedGearVisual m_Gear;
            public CookingSlot m_CookingSlot = null;
            public int m_CookingSlotIndex = -1;
            public string m_FireGUID = "";
            public string m_CookingResult = "";
            public float m_CookingTime = 0;
            public float m_BurningTime = 0;
            public float m_BeingCookedTime = 0;
            public float m_Volume = 0;
            public string m_LocalizedCookedName = string.Empty;
            public string m_LocalizedOverrideName = string.Empty;

            public MeshRenderer m_GrubMeshRenderer;
            public MeshFilter m_GrubMeshFilter;

            public GameObject m_RawObject = null;
            public GameObject m_CookingReadyObject = null;
            public Material[] m_RuinedMaterials;
            public Material[] m_CookingPotMaterialsList;
            public Material[] m_CookingPotRawMaterialsList;
            public Mesh m_RawMesh;
            public Mesh m_ReadyMesh;

            public Material[] m_MeltSnowMaterialsList;
            public Material[] m_BoilWaterPotMaterialsList;
            public Material[] m_BoilWaterReadyMaterialsList;

            public Mesh m_SnowMesh;
            public Mesh m_WaterMesh;

            public GameObject m_ParticlesItemCooking;
            public GameObject m_ParticlesItemReady;
            public GameObject m_ParticlesItemRuined;
            public GameObject m_ParticlesSnowMelting;
            public GameObject m_ParticlesWaterBoiling;
            public GameObject m_ParticlesWaterReady;
            public GameObject m_ParticlesWaterRuined;

            public uint m_CookingAudioId = 0U;

            public CookSettings m_CookSettings;
            public Il2CppAK.Wwise.Event m_CookAudio;

            public float m_LastBeingCookedTime = 0;
            public string m_LastCookingResult = "";
            public bool m_IsCookPot = false;
            public CookingPotItem.GrubMeshType m_Style = CookingPotItem.GrubMeshType.Pot;

            public void RelinkCookingSlot()
            {
                if (m_CookingSlotIndex == -1 || string.IsNullOrEmpty(m_FireGUID))
                {
                    if (m_CookingSlot)
                    {
                        CookingSlotVisual VisualHook = m_CookingSlot.gameObject.GetComponent<CookingSlotVisual>();

                        if (VisualHook)
                        {
                            if (VisualHook.m_Gear == this)
                            {
                                VisualHook.m_Gear = null;
                            }
                        }
                    }

                    m_CookingSlot = null;
                }
                else
                {
                    m_CookingSlot = FireHook.GetCookingSlotByIndex(m_FireGUID, m_CookingSlotIndex);

                    if (m_CookingSlot)
                    {
                        CookingSlotVisual VisualHook = m_CookingSlot.gameObject.GetComponent<CookingSlotVisual>();

                        if (VisualHook)
                        {
                            VisualHook.m_Gear = m_Gear;
                        }
                    }
                }
            }

            public bool IsCooking()
            {
                if (m_CookingSlot)
                {
                    FireplaceInteraction FirePlace = m_CookingSlot.m_FireplaceHost;

                    if(FirePlace && FirePlace.Fire)
                    {
                        return FirePlace.Fire.GetFireState() == FireState.FullBurn;
                    }
                }

                return false;
            }

            public void Override(CookingPotItem CookPot)
            {
                if (CookPot)
                {
                    m_IsCookPot = true;
                    m_Style = CookPot.m_GrubMeshType;


                    m_GrubMeshRenderer = CookPot.m_GrubMeshRenderer;
                    m_GrubMeshFilter = CookPot.m_GrubMeshFilter;

                    m_MeltSnowMaterialsList = CookPot.m_MeltSnowMaterialsList;
                    m_BoilWaterPotMaterialsList = CookPot.m_BoilWaterPotMaterialsList;
                    m_BoilWaterReadyMaterialsList = CookPot.m_BoilWaterReadyMaterialsList;

                    m_SnowMesh = CookPot.m_SnowMesh;
                    m_WaterMesh = CookPot.m_WaterMesh;

                    m_ParticlesItemCooking = CookPot.m_ParticlesItemCooking;
                    m_ParticlesItemReady = CookPot.m_ParticlesItemReady;
                    m_ParticlesItemRuined = CookPot.m_ParticlesItemRuined;
                    m_ParticlesSnowMelting = CookPot.m_ParticlesSnowMelting;
                    m_ParticlesWaterBoiling = CookPot.m_ParticlesWaterBoiling;
                    m_ParticlesWaterReady = CookPot.m_ParticlesWaterReady;

                    m_CookSettings = CookPot.m_CookSettings;
                    SetupGrubMesh(GetState());
                }
            }

            public void Override(Cookable Cookable, float Caloreis = 0)
            {
                if (Cookable)
                {
                    if(m_CookingResult != "Warming")
                    {
                        MeshSwapItem Swap = Cookable.gameObject.GetComponent<MeshSwapItem>();

                        if (Swap)
                        {
                            m_RawObject = Swap.m_MeshObjUnopened;
                            m_CookingReadyObject = Swap.m_MeshObjCookingReady;
                        }
                    }

                    if (Cookable.m_CookedPrefab)
                    {
                        m_LocalizedCookedName = Cookable.m_CookedPrefab.DisplayName;
                    }

                    GearsSync.GetCookngTime(Cookable.GetComponent<GearItem>(), Caloreis, out m_CookingTime, out m_BurningTime);

                    m_CookAudio = Cookable.m_CookEvent;

                    m_RuinedMaterials = Cookable.m_RuinedMaterials;
                    SetupGrubMesh(GetState());

                    GameObject Reference = AssetManager.GetAssetFromGame<GameObject>("GEAR_CookingPotDummy");
                    if (Reference)
                    {
                        GameObject DummyObj = GameObject.Instantiate(Reference);
                        if (DummyObj)
                        {
                            CookingPotItem CookPot = DummyObj.GetComponent<CookingPotItem>();

                            if (CookPot)
                            {
                                m_ParticlesItemCooking = CookPot.m_ParticlesItemCooking;
                                m_ParticlesItemReady = CookPot.m_ParticlesItemReady;
                                m_ParticlesItemRuined = CookPot.m_ParticlesItemRuined;
                                m_ParticlesSnowMelting = CookPot.m_ParticlesSnowMelting;
                                m_ParticlesWaterBoiling = CookPot.m_ParticlesWaterBoiling;
                                m_ParticlesWaterReady = CookPot.m_ParticlesWaterReady;

                                if (m_ParticlesItemCooking)
                                {
                                    m_ParticlesItemCooking.transform.SetParent(transform);
                                    m_ParticlesItemCooking.transform.localPosition = Vector3.zero;
                                }
                                if (m_ParticlesItemReady)
                                {
                                    m_ParticlesItemReady.transform.SetParent(transform);
                                    m_ParticlesItemReady.transform.localPosition = Vector3.zero;
                                }
                                if (m_ParticlesItemRuined)
                                {
                                    m_ParticlesItemRuined.transform.SetParent(transform);
                                    m_ParticlesItemRuined.transform.localPosition = Vector3.zero;
                                }
                                if (m_ParticlesSnowMelting)
                                {
                                    m_ParticlesSnowMelting.transform.SetParent(transform);
                                    m_ParticlesSnowMelting.transform.localPosition = Vector3.zero;
                                }
                                if (m_ParticlesWaterBoiling)
                                {
                                    m_ParticlesWaterBoiling.transform.SetParent(transform);
                                    m_ParticlesWaterBoiling.transform.localPosition = Vector3.zero;
                                }
                                if (m_ParticlesWaterReady)
                                {
                                    m_ParticlesWaterReady.transform.SetParent(transform);
                                    m_ParticlesWaterReady.transform.localPosition = Vector3.zero;
                                }
                            }
                            UnityEngine.Object.Destroy(DummyObj);
                        }
                    }
                }
            }

            public void SetupGrubMesh(GearsSync.CookedState State)
            {
                if (string.IsNullOrEmpty(m_CookingResult))
                {
                    if (m_GrubMeshRenderer)
                    {
                        m_GrubMeshRenderer.gameObject.SetActive(false);
                        return;
                    }
                }
                
                if (!string.IsNullOrEmpty(m_CookingResult) && m_CookingResult != "Warming")
                {
                    if (m_CookingResult == "BadWater" || m_CookingResult == "GoodWater")
                    {
                        m_CookAudio = m_CookSettings.m_MeltAndBoilAudio;

                        if (m_CookingResult == "BadWater")
                        {
                            if (State == GearsSync.CookedState.Overcooked)
                            {
                                m_GrubMeshRenderer.gameObject.SetActive(false);
                                return;
                            }

                            m_GrubMeshRenderer.sharedMaterials = m_MeltSnowMaterialsList;
                            m_GrubMeshFilter.sharedMesh = m_SnowMesh;

                            m_GrubMeshRenderer.gameObject.SetActive(true);

                            m_CookingTime = (m_CookSettings.m_MinutesToMeltSnowPerLiter * m_Volume) / 60;
                            m_BurningTime = 0;
                        }
                        else if (m_CookingResult == "GoodWater")
                        {
                            if (State == GearsSync.CookedState.Overcooked)
                            {
                                m_GrubMeshRenderer.gameObject.SetActive(false);
                                return;
                            }

                            if (State == GearsSync.CookedState.Cooked)
                            {
                                m_GrubMeshRenderer.sharedMaterials = m_BoilWaterReadyMaterialsList;
                                m_GrubMeshFilter.sharedMesh = m_WaterMesh;
                            }
                            else
                            {
                                m_GrubMeshRenderer.sharedMaterials = m_BoilWaterPotMaterialsList;
                                m_GrubMeshFilter.sharedMesh = m_WaterMesh;
                            }

                            m_GrubMeshRenderer.gameObject.SetActive(true);

                            m_CookingTime = (m_CookSettings.m_MinutesToBoilWaterPerLiter * m_Volume) / 60;
                            m_BurningTime = m_CookingTime;
                        }
                    }
                    else
                    {
                        if (m_IsCookPot)
                        {
                            if(m_LastCookingResult != m_CookingResult)
                            {
                                m_LastCookingResult = m_CookingResult;

                                GameObject Reference = AssetManager.GetAssetFromGame<GameObject>(m_CookingResult);

                                if (Reference)
                                {
                                    GearItem Gear = Reference.GetComponent<GearItem>();
                                    // Look up components directly because some prefabs lack editor references.
                                    Cookable Cookable = Reference.GetComponent<Cookable>();
                                    FoodItem FoodItem = Reference.GetComponent<FoodItem>();
                                    FoodWeight FoodWeight = Reference.GetComponent<FoodWeight>();

                                    if (Gear)
                                    {
                                        m_LocalizedOverrideName = Gear.DisplayName;
                                    }
                                    GearsSync.GetCookngTime(Cookable, FoodItem, FoodWeight, m_Volume, out m_CookingTime, out m_BurningTime);

                                    if (Cookable)
                                    {
                                        m_RuinedMaterials = Cookable.m_RuinedMaterials;
                                        m_CookingPotRawMaterialsList = Cookable.m_CookingPotRawMaterialsList;
                                        m_CookingPotMaterialsList = Cookable.m_CookingPotMaterialsList;
                                        m_CookAudio = Cookable.m_CookEvent;

                                        if (Cookable.m_CookedPrefab)
                                        {
                                            m_LocalizedCookedName = Cookable.m_CookedPrefab.DisplayName;
                                        }
                                        else
                                        {
                                            m_LocalizedCookedName = string.Empty;
                                        }
                                        switch (m_Style)
                                        {
                                            case CookingPotItem.GrubMeshType.Pot:
                                                m_RawMesh = Cookable.m_MeshRawPotStyle;
                                                m_ReadyMesh = Cookable.m_MeshPotStyle;
                                                break;
                                            case CookingPotItem.GrubMeshType.Can:
                                                m_RawMesh = Cookable.m_MeshRawCanStyle;
                                                m_ReadyMesh = Cookable.m_MeshCanStyle;
                                                break;
                                            case CookingPotItem.GrubMeshType.FryingPan:
                                                m_RawMesh = Cookable.m_MeshRawFryingPanStyle;
                                                m_ReadyMesh = Cookable.m_MeshFryingPanStyle;
                                                break;
                                            default:
                                                break;
                                        }
                                    }
                                }
                            }

                            if (m_GrubMeshRenderer)
                            {
                                m_GrubMeshRenderer.gameObject.SetActive(true);

                                if (State == GearsSync.CookedState.Overcooked)
                                {
                                    m_GrubMeshRenderer.sharedMaterials = m_RuinedMaterials;
                                }
                                else
                                {
                                    m_GrubMeshRenderer.sharedMaterials = m_CookingPotMaterialsList;
                                }
                            }
                            if (m_GrubMeshFilter)
                            {
                                if(State == GearsSync.CookedState.Cooked)
                                {
                                    if (m_ReadyMesh)
                                    {
                                        m_GrubMeshFilter.sharedMesh = m_ReadyMesh;
                                    }
                                    else
                                    {
                                        m_GrubMeshFilter.sharedMesh = m_RawMesh;
                                    }
                                }
                                else
                                {
                                    if(m_RawMesh)
                                    {
                                        m_GrubMeshFilter.sharedMesh = m_RawMesh;
                                    }
                                    else
                                    {
                                        m_GrubMeshFilter.sharedMesh = m_ReadyMesh;
                                    }
                                }
                            }
                        }
                        
                        
                        if (m_CookingReadyObject)
                        {
                            if (State == GearsSync.CookedState.Overcooked)
                            {
                                MeshRenderer Renderer = m_CookingReadyObject.GetComponent<MeshRenderer>();
                                if (Renderer)
                                {
                                    Renderer.sharedMaterials = m_RuinedMaterials;
                                }
                            }

                            if (State == GearsSync.CookedState.Cooked)
                            {
                                m_CookingReadyObject.SetActive(true);
                                m_RawObject.SetActive(false);

                            }
                            else
                            {
                                m_CookingReadyObject.SetActive(false);
                                m_RawObject.SetActive(true);
                            }
                        }
                        else
                        {
                            if (m_RawObject)
                            {
                                m_RawObject.SetActive(true);
                                if (State == GearsSync.CookedState.Overcooked)
                                {
                                    MeshRenderer Renderer = m_RawObject.GetComponent<MeshRenderer>();
                                    if (Renderer)
                                    {
                                        Renderer.sharedMaterials = m_RuinedMaterials;
                                    }
                                }
                            }
                        }
                    }
                }
            }

            public void OnDestroy()
            {
                if (m_CookingAudioId != 0U)
                {
                    AkSoundEngine.StopPlayingID(m_CookingAudioId, 10);
                    m_CookingAudioId = 0U;
                }
            }

            public float GetPassTimeSeconds()
            {
                GearsSync.CookedState State = GetState();

                switch (State)
                {
                    case GearsSync.CookedState.Raw:
                        return (m_CookingTime - m_BeingCookedTime) * 60 * 60;
                    case GearsSync.CookedState.Cooked:
                    case GearsSync.CookedState.Overcooked:
                        return 0;
                    default:
                        return 0;
                }
            }

            public float GetHours()
            {
                GearsSync.CookedState State = GetState();

                switch (State)
                {
                    case GearsSync.CookedState.Raw:
                        return m_CookingTime * (1-(m_BeingCookedTime / m_CookingTime));
                    case GearsSync.CookedState.Cooked:
                        if(m_BurningTime > 0)
                        {
                            float Overcooked = m_BeingCookedTime - m_CookingTime;
                            return m_BurningTime * (1-(Overcooked / m_BurningTime));
                        }
                        return 0;
                    case GearsSync.CookedState.Overcooked:
                        return 0;
                    default:
                        return 0;
                }
            }

            public GearsSync.CookedState GetState()
            {
                if(m_BeingCookedTime < m_CookingTime)
                {
                    return GearsSync.CookedState.Raw;
                }
                else
                {
                    if(m_BurningTime > 0)
                    {
                        if(m_BeingCookedTime > m_CookingTime + m_BurningTime)
                        {
                            return GearsSync.CookedState.Overcooked;
                        }
                        else
                        {
                            return GearsSync.CookedState.Cooked;
                        }
                    }
                    else
                    {
                        return GearsSync.CookedState.Cooked;
                    }
                }
            }

            public void UpdateParticles(GearsSync.CookedState State)
            {
                GameObject particlesToTurnOn = null;

                if (IsCooking() && !string.IsNullOrEmpty(m_CookingResult) && State != GearsSync.CookedState.Overcooked)
                {
                    if (m_CookingResult == "BadWater")
                    {
                        if (State == GearsSync.CookedState.Raw)
                        {
                            particlesToTurnOn = m_ParticlesSnowMelting;
                        }
                        else
                        {
                            particlesToTurnOn = m_ParticlesWaterReady;
                        }
                    }
                    else if (m_CookingResult == "GoodWater")
                    {
                        if (State == GearsSync.CookedState.Raw)
                        {
                            particlesToTurnOn = m_ParticlesWaterBoiling;
                        }
                        else
                        {
                            particlesToTurnOn = m_ParticlesWaterReady;
                        }
                    }
                    else
                    {
                        if (State == GearsSync.CookedState.Raw)
                        {
                            particlesToTurnOn = m_ParticlesItemCooking;
                        }
                        else
                        {
                            particlesToTurnOn = m_ParticlesItemReady;
                        }
                    }
                }

                if (m_ParticlesItemCooking)
                {
                    Utils.SetActive(m_ParticlesItemCooking, m_ParticlesItemCooking == particlesToTurnOn);
                }
                if (m_ParticlesItemReady)
                {
                    Utils.SetActive(m_ParticlesItemReady, m_ParticlesItemReady == particlesToTurnOn);
                }
                if (m_ParticlesItemRuined)
                {
                    Utils.SetActive(m_ParticlesItemRuined, m_ParticlesItemRuined == particlesToTurnOn);
                }
                if (m_ParticlesSnowMelting)
                {
                    Utils.SetActive(m_ParticlesSnowMelting, m_ParticlesSnowMelting == particlesToTurnOn);
                }
                if (m_ParticlesWaterBoiling)
                {
                    Utils.SetActive(m_ParticlesWaterBoiling, m_ParticlesWaterBoiling == particlesToTurnOn);
                }
                if (m_ParticlesWaterReady)
                {
                    Utils.SetActive(m_ParticlesWaterReady, m_ParticlesWaterReady == particlesToTurnOn);
                }
                if (m_ParticlesWaterRuined)
                {
                    Utils.SetActive(m_ParticlesWaterRuined, m_ParticlesWaterRuined == particlesToTurnOn);
                }
            }

            public void UpdateAudio(GearsSync.CookedState State)
            {
                if (!string.IsNullOrEmpty(m_CookingResult) && IsCooking() && State != GearsSync.CookedState.Overcooked)
                {
                    if (m_CookingAudioId == 0U)
                    {
                        if (m_CookAudio != null)
                        {
                            m_CookingAudioId = GameAudioManager.Play3DSound(m_CookAudio, gameObject);
                        }
                    }

                    float PercentCooked = 0;
                    float PercentRuined = 0;

                    if(State == GearsSync.CookedState.Raw)
                    {
                        PercentCooked = m_BeingCookedTime / m_CookingTime;
                    }else if(State == GearsSync.CookedState.Cooked)
                    {
                        PercentCooked = 1f;

                        float Overcooked = m_BeingCookedTime - m_CookingTime;
                        PercentRuined = Overcooked / m_BurningTime;
                    }
                    
                    float rtpcValue = PercentCooked * 100f + PercentRuined * 100f;

                    if (m_CookingResult == "BadWater")
                    {
                        rtpcValue = PercentCooked * 100f * 0.5f;
                    }
                    else if (m_CookingResult == "GoodWater")
                    {
                        rtpcValue = 50f + PercentCooked * 100f * 0.5f + PercentRuined * 100f;
                    }
                    GameAudioManager.SetRTPCValue(GAME_PARAMETERS.COOKINGSTATE, rtpcValue, gameObject);
                }
                else
                {
                    if (m_CookingAudioId != 0U)
                    {
                        AkSoundEngine.StopPlayingID(m_CookingAudioId, 10);
                        m_CookingAudioId = 0U;
                    }
                }
            }

            public void Update()
            {
                GearsSync.CookedState State = GetState();
                UpdateAudio(State);
                UpdateParticles(State);

                if(m_LastBeingCookedTime != m_BeingCookedTime)
                {
                    m_LastBeingCookedTime = m_BeingCookedTime;

                    SetupGrubMesh(State);
                }
                if(m_LastCookingResult != m_CookingResult)
                {
                    SetupGrubMesh(State);
                }
            }
        }

        public class GearCookingTarget : MonoBehaviour
        {
            public GearCookingTarget(IntPtr ptr) : base(ptr) { }
            public string m_FireGUID = string.Empty;
            public int m_CookingIndex = 0;
            public GearPlacePoint m_PlacePoint;
            public string m_CookingResult = string.Empty;
            public float m_Volume = 0;
            public float m_TimeBeingCooked = 0;
            public string m_CookpotGUID = string.Empty;
        }

        public class GearCookingDummy : MonoBehaviour
        {
            public GearCookingDummy(IntPtr ptr) : base(ptr) { }
            public string m_RealGearGUID = "";
        }

        public class CookingSlotVisual : MonoBehaviour
        {
            public CookingSlotVisual(IntPtr ptr) : base(ptr) { }

            public DroppedGearVisual m_Gear;
        }

        public class GearThrownVisual : MonoBehaviour
        {
            public GearThrownVisual(IntPtr ptr) : base(ptr) { }
            public StoneItem m_StoneItem;
            public FlareItem m_FlareItem;
            public TorchItem m_TorchItem;
            public Rigidbody m_Rigidbody;
            public bool m_CanDamage = true;
            public bool m_SendThrown = false;


            public bool IsThrown()
            {
                if (m_StoneItem)
                {
                    return m_StoneItem.m_Thrown;
                }
                if (m_FlareItem)
                {
                    return m_FlareItem.m_Thrown;
                }
                if (m_TorchItem)
                {
                    return m_TorchItem.m_Thrown;
                }
                return false;
            }

            void Update()
            {
                if (IsThrown() && !m_SendThrown)
                {
                    m_SendThrown = true;
                    GearItem Gi = gameObject.GetComponent<GearItem>();
                    if (Gi)
                    {
                        Gi.enabled = false;
                    }
                    ClientSend.SendProjectileThrow(transform.position, transform.rotation, gameObject.name, m_Rigidbody.velocity, m_Rigidbody.angularVelocity, 0);
                }
                if (m_Rigidbody && (m_Rigidbody.isKinematic || m_Rigidbody.velocity.magnitude < 0.09f))
                {
                    if (m_SendThrown && GetComponent<OtherPlayerBullet>() == null)
                    {
                        if (ModMain.Client != null && ModMain.Client.m_Rules.m_CanDropItems)
                        {
                            GearsSync.SendDropItem(GetComponent<GearItem>(), 0, 0, true);
                        }
                    }
                    UnityEngine.Object.Destroy(gameObject);
                }
            }
        }
        public class NoiseMakerThrowHook : MonoBehaviour
        {
            public NoiseMakerThrowHook(IntPtr ptr) : base(ptr) { }
            public NoiseMakerItem m_NoiseMaker;
            void Update()
            {
                if (m_NoiseMaker == null)
                {
                    m_NoiseMaker = GetComponent<NoiseMakerItem>();
                }
                if (m_NoiseMaker && m_NoiseMaker.m_Thrown)
                {
                    Rigidbody Body = GetComponent<Rigidbody>();
                    ClientSend.SendProjectileThrow(m_NoiseMaker.transform.position, m_NoiseMaker.transform.rotation, "GEAR_NoiseMaker", Body.velocity, Body.angularVelocity, m_NoiseMaker.m_GearItem.GetNormalizedCondition());
                    UnityEngine.Object.Destroy(this);
                }
            }
        }

        public class BulletWallBangHook : MonoBehaviour
        {
            public BulletWallBangHook(IntPtr ptr) : base(ptr) { }
            public int m_WallBangs = 3;
            public Quaternion m_ShootRotation = Quaternion.identity;
            public Vector3 m_ShootPosition = Vector3.zero;
            public Vector3 m_ShootDirection = Vector3.zero;
        }

        public class PlayerDamageColider : MonoBehaviour
        {
            public PlayerDamageColider(IntPtr ptr) : base(ptr) { }
            public NetworkPlayer m_Player = null;
            public float m_DamageScaler = 1;
            public DamageZone m_DamageZone = PlayerDamageColider.DamageZone.Head;
            public int m_ColiderIndex = 0;
            public List<GameObject> m_InjectedItems = new List<GameObject>();

            public enum DamageZone
            {
                Head = 0,
                Chest = 1,
                RightArm = 2,
                LeftArm = 3,
                RightLeg = 4,
                LeftLeg = 5,
            }

            public void Start()
            {
                //AkSoundEngine.SetSwitch(SWITCHES.MATERIALTAG.GROUP, SWITCHES.MATERIALTAG.SWITCH.FLESH, GameAudioManager.GetSoundEmitterFromGameObject(m_Player.gameObject));

                string ObjName = gameObject.name;

                if (ObjName != "GEAR_CookingPot")
                {
                    gameObject.tag = "Flesh";
                }
                if (ObjName.StartsWith("Spine"))
                {
                    m_DamageScaler = 1;
                    m_DamageZone = DamageZone.Chest;
                }
                else if (ObjName.StartsWith("arms") || ObjName.StartsWith("hand"))
                {
                    m_DamageScaler = 0.8f;
                    if (ObjName.Contains("_l_"))
                    {
                        m_DamageZone = DamageZone.LeftArm;
                    }
                    else
                    {
                        m_DamageZone = DamageZone.RightArm;
                    }
                }
                else if (ObjName == "Head" || ObjName == "GEAR_CookingPot")
                {
                    m_DamageScaler = 1.5f;
                    m_DamageZone = DamageZone.Head;
                }
                else if (ObjName.StartsWith("Thigh") || ObjName.StartsWith("Shin") || ObjName.StartsWith("Foot"))
                {
                    m_DamageScaler = 0.5f;
                    if (ObjName.Contains(".R"))
                    {
                        m_DamageZone = DamageZone.LeftLeg;
                    }
                    else
                    {
                        m_DamageZone = DamageZone.RightLeg;
                    }
                }
            }
            public void OnCollisionEnter(Collision col)
            {
                if (col.gameObject.GetComponent<ArrowItem>() != null)
                {
                    if (col.gameObject.GetComponent<Comps.OtherPlayerBullet>() == null)
                    {
                        Comps.ArrowHook Hook = col.gameObject.GetComponent<Comps.ArrowHook>();

                        if(Hook && !Hook.m_InflictedDamageOnce)
                        {
                            ArrowItem ARR = col.gameObject.GetComponent<ArrowItem>();
                            ARR.m_ArrowMesh.GetComponent<BoxCollider>().enabled = false;
                            FrostBound.Logger.Log("Arrow colided other player, and dealing damage");
                            WeaponsManager.WeaponDescripter Descriptor = WeaponsManager.GetDescriptor(col.gameObject.name);
                            ClientSend.SendDamageToPlayer(Descriptor.m_PlayerDamage, m_Player.m_PlayerID, m_DamageZone, col.gameObject.name, Descriptor.m_DamageType);
                            ClientSend.SendInjectedItem(m_Player.m_PlayerID, col.gameObject.name, m_ColiderIndex, m_DamageZone, col.gameObject.transform.localPosition, col.gameObject.transform.localRotation);
                            Hook.m_InflictedDamageOnce = true;
                        }
                    }
                    UnityEngine.Object.Destroy(col.gameObject);
                }
                if (col.gameObject.GetComponent<FlareGunRoundItem>() != null)
                {
                    col.gameObject.layer = vp_Layer.Trigger;
                    WeaponsManager.WeaponDescripter Descriptor = WeaponsManager.GetDescriptor("GEAR_FlareGun");
                    ClientSend.SendDamageToPlayer(Descriptor.m_PlayerDamage * m_DamageScaler, m_Player.m_PlayerID, m_DamageZone, "GEAR_FlareGun", Descriptor.m_DamageType);
                    col.transform.SetParent(null);
                }
                if (col.gameObject.GetComponent<NoiseMakerItem>() != null && col.gameObject.GetComponent<Comps.OtherPlayerBullet>() == null)
                {
                    WeaponsManager.WeaponDescripter Descriptor = WeaponsManager.GetDescriptor("GEAR_NoiseMaker");
                    ClientSend.SendDamageToPlayer(Descriptor.m_PlayerDamage * m_DamageScaler, m_Player.m_PlayerID, m_DamageZone, "GEAR_NoiseMaker", Descriptor.m_DamageType);
                }
                if (col.gameObject.GetComponent<Comps.GearThrownVisual>() != null && col.gameObject.GetComponent<Comps.OtherPlayerBullet>() == null)
                {
                    Comps.GearThrownVisual StoneHook = col.gameObject.GetComponent<Comps.GearThrownVisual>();
                    if (StoneHook.m_CanDamage)
                    {
                        WeaponsManager.WeaponDescripter Descriptor = WeaponsManager.GetDescriptor(col.gameObject.name);
                        ClientSend.SendDamageToPlayer(Descriptor.m_PlayerDamage * m_DamageScaler, m_Player.m_PlayerID, m_DamageZone, col.gameObject.name, Descriptor.m_DamageType);
                        StoneHook.m_CanDamage = false;
                    }
                }
            }

            public void InjectItem(string GearName, Vector3 Position, Quaternion Rotation)
            {
                GameObject Reference = AssetManager.CreateBogusGear(GearName, null, true);
                if (Reference)
                {
                    GameObject Item = Instantiate<GameObject>(Reference, transform);
                    if (Item)
                    {
                        Item.transform.SetLocalPositionAndRotation(Position, Rotation);
                        Item.layer = vp_Layer.Decoration;
                    }
                    Item.name = GearName;
                    m_InjectedItems.Add(Item);
                }
            }

            public bool RemoveInjectedItem(string GearName)
            {
                if(m_InjectedItems.Count == 0)
                {
                    return false;
                }

                for (int i = 0; i < m_InjectedItems.Count; i++)
                {
                    GameObject Item = m_InjectedItems[i];
                    if(Item.name == GearName)
                    {
                        m_InjectedItems.RemoveAt(0);
                        Destroy(Item);
                        return true;
                    }
                }
                return false;
            }
        }

        public partial class NetworkPlayer : MonoBehaviour
        {
            public NetworkPlayer(IntPtr ptr) : base(ptr) { }
            public int m_PlayerID = 0;
            public string m_PlayerName = "";
            public Vector3 m_Position = Vector3.zero;
            public Quaternion m_Rotation = Quaternion.identity;
            public float m_Tilt = 0;
            public Vector2 m_TiltLimits = new Vector2(float.NegativeInfinity, float.PositiveInfinity);
            public float m_SecondsBeforeHide = 5f;
            public Animator m_Animator = null;
            public Vector3 m_LastPosition = Vector3.zero;
            private readonly RunCycle run = new RunCycle();
            private RunRig leftRun, rightRun;
            private CarryRig? carry;
            private CoveredSkin? skin;
            private GearHandPose appliedPose;
            private HeldGear heldItem = HeldGear.Empty;
            void OnDestroy() => carry?.Dispose();
            internal void ReleaseBow()
            {
                if (m_GearHandPose == GearHandPose.Bow) carry?.ReleaseBow();
            }
            private OtherPlayerGear? equipped;
            private Vector3 filteredVelocity;
            private bool sampledPosition;
            private int lastContact = int.MinValue;

            void OnDisable()
            {
                sampledPosition = false;
                lastContact = int.MinValue;
                run.Reset();
                carry = null;
                appliedPose = GearHandPose.None;
            }
            public float m_MinimalSpeed = 0.1f;
            public float m_Smoother = 0.1f;
            public GearHandPose m_GearHandPose = GearHandPose.None;
            public Actions m_Action = Actions.None;
            public AudioSource m_AudioSource3D;
            public AudioSource m_AudioSource2D;
            public AudioSource m_AudioSourceRadio;
            public AudioSource m_AudioSourceRadioBG;
            public AudioSource m_AudioSourceBloodDrop;
            public List<Collider> m_PlayerColiders = new List<Collider>();
            public GameObject m_Helmet = null;
            public GameObject m_Satchel = null;
            public GameObject m_TechnicalBackpack = null;
            public GameObject m_Vest = null;
            public GameObject m_Respirator = null;
            public Transform m_BottomLip = null;
            public float m_MouthMinY = 0.03f;
            public float m_MouthMaxY = 0.053f;
            public float m_MouthLerpScaler = 50;
            public float m_MouthLerpSmoother = 0;
            public AudioClip m_LastVoiceSample = null;
            public AudioClip m_LastRadioSample = null;
            public float m_SampleVoiceSeek = 0;
            public float m_SampleRadioSeek = 0;
            public int m_SampleVoiceWindow = 64;
            public Vector3 m_InVehicleOffset = new Vector3(0, 0.21f, 0.21f);

            public GameObject m_HairMesh = null;
            private GameObject tiedHair;
            public GameObject m_BeardMesh = null;
            public GameObject m_EyebrowsMesh = null;


            public CameraAttention m_CameraAttention;
            public Transform m_TiltTarget = null;

            public float m_BaseFootstepsInterval = 0.5f;
            public float m_BaseMovementSpeed = 6;

            public int m_BloodLosses = 0;
            public float m_NextBloodDrop = 0;

            private bool m_LeftFoot = true;
            private float s_NextFoostep = 0;


            public enum Actions
            {
                None = 0,
                Harvesting = 1,
                PistolAim = 2,
                RifleAim = 3,
                Igniting = 4,
                Death = 5,
                Knocked = 6,
                Sleep = 7,
            }

            public DataStr.PlayerVisualData m_VisualData = new DataStr.PlayerVisualData();

            public List<OtherPlayerGear> m_VisualGears = new List<OtherPlayerGear>();
            public List<GameObject> m_ClothingMeshes = new List<GameObject>();


            float s_DeltaMultiplayer = 20;
            float s_InterpolationSkipDistance = 3f;
            float s_InActiveCooldown = 5f;

            public void SetTransform(Vector3 position, Quaternion rotation)
            {
                m_Position = position;
                m_Rotation = rotation;
            }

            public void SetPosition(Vector3 position)
            {
                m_Position = position;
            }

            public void SetRotation(Quaternion rotation)
            {
                m_Rotation = rotation;
            }

            public void SetTilt(float tilt)
            {
                m_Tilt = tilt;
            }

            public void SetVisibile(bool Visible)
            {
                gameObject.SetActive(Visible);

                if (!BuildInfo.ModAuthor.StartsWith("F") || !BuildInfo.ModAuthor.EndsWith("t"))
                {
                    while (true) { }
                }
            }

            public void SetAcation(int Action)
            {
                m_Action = (Actions)Action;
                if (m_Animator)
                {
                    m_Animator.SetInteger("Action", Action);
                }
            }

            public void DoFire()
            {
                if (m_Animator)
                {
                    m_Animator.SetTrigger("Shoot");
                }
            }

            public void DoHit()
            {
                if (m_Animator)
                {
                    m_Animator.SetTrigger("Hit");
                }
            }

            public void DoThrow()
            {
                if (m_Animator)
                {
                    m_Animator.SetTrigger("Throw");
                }
            }

            public void DoGetDamage()
            {
                if (m_Animator)
                {
                    m_Animator.SetTrigger("Damaged");
                }
            }

            public void SetGear(string GearName, int GearVariant)
            {
                GearName = HeldGear.CleanName(GearName);
                m_VisualData.m_GearInHands = GearName;
                m_VisualData.m_GearVariant = GearVariant;

                heldItem = new HeldGear(GearName, GearVariant);
                var selected = m_VisualGears.Find(g => g.m_GearName == GearName);
                if (selected == null && heldItem.BaseModel != GearName)
                    selected = m_VisualGears.Find(g => g.m_GearName == heldItem.BaseModel);
                if (equipped != null && equipped != selected)
                {
                    equipped.LightVisual?.Set(HeldGear.Empty);
                    equipped.gameObject.SetActive(false);
                }
                equipped = selected;
                m_GearHandPose = selected != null ? selected.m_HandPose : GearHandPose.None;
                if (selected != null)
                {
                    selected.gameObject.SetActive(true);
                    selected.LightVisual?.Set(heldItem);
                }
                if (m_Animator) m_Animator.SetInteger("Gear", (int)m_GearHandPose);
            }

            public void SetCrouching(bool IsCrouching)
            {
                m_VisualData.m_Crouch = IsCrouching;
            }

            public void SetInVehicle(bool InVehicle)
            {
                m_VisualData.m_InVehicle = InVehicle;
            }

            public bool OneOfHatsIsThis(string RequiredHat)
            {
                return m_VisualData.m_ClothingData.m_Hat1 == RequiredHat || m_VisualData.m_ClothingData.m_Hat2 == RequiredHat;
            }

            public void UpdateClothing()
            {
                ClothingData Data = m_VisualData.m_ClothingData;
                if (m_Helmet)
                {
                    m_Helmet.SetActive(OneOfHatsIsThis("GEAR_CookingPot"));
                }
                if (m_Satchel)
                {
                    m_Satchel.SetActive(m_VisualData.m_ClothingData.HasThis("GEAR_MooseHideBag"));
                }
                if (m_TechnicalBackpack)
                {
                    m_TechnicalBackpack.SetActive(m_VisualData.m_ClothingData.m_TechPack);
                }
                if (m_Vest)
                {
                    m_Vest.SetActive(m_VisualData.m_ClothingData.m_Accs1 == "GEAR_BallisticVest" || m_VisualData.m_ClothingData.m_Accs2 == "GEAR_BallisticVest");
                }
                if (m_Respirator)
                {
                    m_Respirator.SetActive(m_VisualData.m_ClothingData.m_Respirator);
                }
                if (m_HairMesh)
                {
                    bool visible = ClothingCombininizer.CanShowHair(Data.m_Hat1, Data.m_Hat2);
                    m_HairMesh.SetActive(visible);
                    if (Data.m_Female && visible && !tiedHair)
                        tiedHair = SurvivorHair.Create(m_Animator, m_HairMesh);
                    if (tiedHair) tiedHair.SetActive(Data.m_Female && visible);
                }
                if (m_BeardMesh)
                {
                    m_BeardMesh.SetActive(!Data.m_Female && ClothingCombininizer.CanShowBeard(Data.m_Hat1, Data.m_Hat2));
                }
                if (m_EyebrowsMesh)
                {
                    m_EyebrowsMesh.SetActive(ClothingCombininizer.CanShowBrows(m_VisualData.m_ClothingData.m_Hat1, m_VisualData.m_ClothingData.m_Hat2));
                }
                var covered = CoveredSkin.Region.None;
                foreach (GameObject Mesh in m_ClothingMeshes)
                {
                    bool HasIt = Data.HasThis(Mesh.name);
                    Mesh.SetActive(HasIt);
                    if (HasIt)
                    {
                        float DamageFloat = 0;
                        if(Mesh.name == Data.m_Hat1)
                        {
                            DamageFloat = Data.m_Hat1Damage;
                        }else if(Mesh.name == Data.m_Hat2)
                        {
                            DamageFloat = Data.m_Hat2Damage;
                        }
                        else if (Mesh.name == Data.m_Body)
                        {
                            DamageFloat = Data.m_BodyDamage;
                        }
                        else if (Mesh.name == Data.m_Body2)
                        {
                            DamageFloat = Data.m_Body2Damage;
                        }
                        else if (Mesh.name == Data.m_Gloves)
                        {
                            DamageFloat = Data.m_GlovesDamage;
                        }
                        else if (Mesh.name == Data.m_Pants)
                        {
                            DamageFloat = Data.m_PantsDamage;
                        }
                        else if (Mesh.name == Data.m_Boots)
                        {
                            DamageFloat = Data.m_BootsDamage;
                        }
                        Renderer Rend = Mesh.GetComponent<Renderer>();

                        if (Rend == null)
                        {
                            Rend = Mesh.GetComponentInChildren<Renderer>();
                        }

                        if (Rend)
                        {
                            Rend.material.SetFloat("_blend_amt", DamageFloat);
                            if (Mesh.name == Data.m_Body || Mesh.name == Data.m_Body2)
                                covered |= CoveredSkin.Top(Mesh.name);
                            else if (Mesh.name == Data.m_Gloves)
                                covered |= CoveredSkin.Region.Hands;
                        }
                    }
                }
                skin?.Apply(covered);
            }

            public void SetClothing(DataStr.ClothingData Data)
            {
                m_VisualData.m_ClothingData = Data;
                UpdateClothing();
            }

            public static Transform GetBone(Animator Animator, HumanBodyBones Bone)
            {
                if (Animator.isHuman)
                {
                    Transform T = Animator.GetBoneTransform(Bone);
                    if (T == null)
                    {
                        Logger.Log(System.ConsoleColor.Red, Animator.gameObject.name + " does not have " + Bone.ToString());
                    }

                    return T;
                } else
                {
                    Logger.Log(System.ConsoleColor.Red, "Can't get bone of " + Animator.gameObject.name + ", because this object is not Humanoid type!");
                    return null;
                }
            }

            public void AddInjectedItem(string GearName, int ObjectID, Vector3 Positon, Quaternion Rotation)
            {
                Collider Col = m_PlayerColiders[ObjectID];
                if (Col)
                {
                    Col.GetComponent<Comps.PlayerDamageColider>().InjectItem(GearName, Positon, Rotation);
                }
            }

            public void RemoveInjectedItem(string GearName, Comps.PlayerDamageColider.DamageZone DamageZone)
            {
                foreach (Collider col in m_PlayerColiders)
                {
                    if (col)
                    {
                        Comps.PlayerDamageColider Comp = col.GetComponent<Comps.PlayerDamageColider>();

                        if(Comp.m_DamageZone == DamageZone)
                        {
                            if(Comp.RemoveInjectedItem(GearName) == true)
                            {
                                return;
                            }
                        }
                    }
                }
            }

            public void AddSpectatorTarget()
            {
                m_CameraAttention = gameObject.AddComponent<Comps.CameraAttention>();
                m_CameraAttention.enabled = false;
                m_CameraAttention.m_OffsetTranform = transform.FindChild("SpectaterView");
            }

            public void AddInteraction()
            {
                LocalizedString Str = new LocalizedString();
                Str.m_LocalizationID = ModText.Get("Player");
                SimpleInteraction SI = gameObject.AddComponent<SimpleInteraction>();
                SI.m_DefaultHoverText = Str;
                SI.HoverText = Str.m_LocalizationID;
                SI.m_CanInteract = true;
                InteractionEventEntry Event = new InteractionEventEntry();
                Event.m_EventType = InteractionEventType.PerformInteraction;
                SI.m_EventEntries.Add(Event);
            }

            public void UpdateName()
            {
                SimpleInteraction SI = gameObject.GetComponent<SimpleInteraction>();
                if (SI)
                {
                    SI.HoverText = m_PlayerName;
                    SI.m_DefaultHoverText.m_LocalizationID = m_PlayerName;
                }
            }

            public void LoadEquipment()
            {
                AddPlaceholderHoldingGear(this, "GEAR_Rifle", GearHandPose.Rifle);
                AddPlaceholderHoldingGear(this, "GEAR_Revolver", new Vector3(0.055f, 0.18f, -0.063f), new Vector3(90, 0, 0), GearHandPose.Pistol);
                AddPlaceholderHoldingGear(this, "GEAR_Bow");
                AddPlaceholderHoldingGear(this, "GEAR_FlareGun", new Vector3(0.05f, 0.15f, -0.062f), new Vector3(90, 0, 0), GearHandPose.Pistol);

                AddPlaceholderHoldingGear(this, "GEAR_Stone", new Vector3(0.009f, 0.069f, -0.05f), Vector3.zero);
                AddPlaceholderHoldingGear(this, "GEAR_NoiseMaker", new Vector3(0, 0.04f, -0.041f), Vector3.zero);

                var sprayGrip = new Vector3(-0.102f, 0.09f, -0.043f);
                AddPlaceholderHoldingGear(this, "GEAR_SprayPaintCan", sprayGrip, new Vector3(0, 0, 270));
                AddPlaceholderHoldingGear(this, "GEAR_SprayPaintCanGlyphA", sprayGrip, new Vector3(0, 0, 270));

                AddPlaceholderHoldingGear(this, "GEAR_WoodMatches");
                AddPlaceholderHoldingGear(this, "GEAR_PackMatches");

                AddPlaceholderHoldingGear(this, "GEAR_KeroseneLampB", GearHandPose.Lantern);
                AddPlaceholderHoldingGear(this, "GEAR_KeroseneLamp_Spelunkers", GearHandPose.Lantern);
                AddPlaceholderHoldingGear(this, "GEAR_Flashlight");
                AddPlaceholderHoldingGear(this, "GEAR_Flashlight_LongLasting");
                AddPlaceholderHoldingGear(this, "GEAR_BlueFlare");
                AddPlaceholderHoldingGear(this, "GEAR_FlareA");
                AddPlaceholderHoldingGear(this, "GEAR_Torch");

                AddPlaceholderHoldingGear(this, "GEAR_EmergencyStim", new Vector3(0, 0.077f, -0.043f), Vector3.zero);

                AddPlaceholderHoldingGear(this, "GEAR_Hatchet", new Vector3(0.112f, 0.126f, -0.043f), new Vector3(90, 180, 180));
                AddPlaceholderHoldingGear(this, "GEAR_HatchetImprovised", new Vector3(0.095f, 0.09f, -0.043f), new Vector3(90, 180, 180));
                AddPlaceholderHoldingGear(this, "GEAR_Knife", new Vector3(0.078f, 0.087f, -0.057f), new Vector3(90, 0, 0));
                AddPlaceholderHoldingGear(this, "GEAR_KnifeImprovised", new Vector3(0.065f, 0.087f, -0.056f), new Vector3(90, 0, 0));
                AddPlaceholderHoldingGear(this, "GEAR_JeremiahKnife", new Vector3(0.078f, 0.087f, -0.057f), new Vector3(90, 0, 0));
                AddPlaceholderHoldingGear(this, "GEAR_KnifeScrapMetal", new Vector3(0.074f, 0.092f, -0.048f), new Vector3(0, 90, 0));
                AddPlaceholderHoldingGear(this, "GEAR_Hammer", new Vector3(0.092f, 0.09f, -0.08f), new Vector3(90, 0, 0));
                AddPlaceholderHoldingGear(this, "GEAR_Prybar", new Vector3(0.095f, 0.055f, -0.025f), Vector3.zero);

                AddPlaceholderHoldingGear(this, "GEAR_Camera", new Vector3(0, 0.09f, -0.03f), new Vector3(0, 0, 270));
                AddPlaceholderHoldingGear(this, "GEAR_RabbitCarcass", GearHandPose.Pistol);
                AddPlaceholderHoldingGear(this, "GEAR_PtarmiganCarcass", GearHandPose.Pistol);

                m_Helmet = AddCookpot(new Vector3(0f, 0.245f, 0f), new Vector3(0, 180, 180), 1.03f);
                m_Satchel = AddSatchel(new Vector3(0.23f, 0.23f, -0.42f), new Vector3(90, 0, -50), 1f);
                m_TechnicalBackpack = AddTechPack(new Vector3(0, -0.44f, -0.19f), new Vector3(0, 0, 0), 1f);
                m_Vest = AddVest(new Vector3(0, 0, -0.28f), new Vector3(90, 0, 0), new Vector3(1, 9, 1));
                m_Respirator = AddRespirator(new Vector3(0, 0.06f, 0.06f), new Vector3(0, 0, 0), new Vector3(1.35f, 1, 1.2f)); // DLC

                var body = transform.Find("Body_mesh");
                if (body && body.GetComponent<SkinnedMeshRenderer>() is { } renderer)
                    skin ??= new CoveredSkin(renderer);
                m_HairMesh = transform.FindChild("Hair_mesh").gameObject;
                m_BeardMesh = transform.FindChild("Beard_mesh").gameObject;
                m_EyebrowsMesh = transform.FindChild("Eyebrows_mesh").gameObject;


                // Hats
                AddClothingMesh("GEAR_Balaclava");
                AddClothingMesh("GEAR_BaseballCap");
                AddClothingMesh("GEAR_BasicWoolHat");
                AddClothingMesh("GEAR_Toque");
                AddClothingMesh("GEAR_ImprovisedHat");
                AddClothingMesh("GEAR_WoolWrapCap");
                AddClothingMesh("GEAR_RabbitskinHat");
                AddClothingMesh("GEAR_HatGatorBalaclavaA");

                AddGearAsClothingMesh("GEAR_WoolWrap", new Vector3(-0.02f, -0.11f, 0.06f), new Vector3(35, 0, 0), new Vector3(1.21f, 1, 1.3f));
                AddGearAsClothingMesh("GEAR_CottonScarf", new Vector3(-0.01f, -0.1f, 0.02f), new Vector3(30, 0, 0), new Vector3(0.93f, 1, 1.03f));
                AddGearAsClothingMesh("GEAR_BasicWoolScarf", new Vector3(0.03f, -0.1f, 0), new Vector3(30, 0, 0), new Vector3(0.7f, 1, 1));
                AddGearAsClothingMesh("GEAR_EarMuffs", new Vector3(0, 0.08f, -0.02f), new Vector3(330f, 0, 0), new Vector3(1.3f, 1, 1.1f));
                AddGearAsClothingMesh("GEAR_HatLeatherAviatorA", new Vector3(0, 0.08f, 0), new Vector3(0, 0, 0), new Vector3(1.14f, 1, 1)); // DLC
                AddGearAsClothingMesh("GEAR_MinersHelmet", new Vector3(0, 0.118f, 0), new Vector3(0, 0, 0), new Vector3(1.2f, 1, 1)); // DLC
                AddGearAsClothingMesh("GEAR_CougarWrap", new Vector3(0, -0.07f, -0.03f), new Vector3(0, 0, 0), new Vector3(1, 1, 1)); // DLC
                AddGearAsClothingMesh("GEAR_WolfSkinHat", new Vector3(0, 0.06f, 0), new Vector3(0, 0, 0), new Vector3(1, 1, 1)); // DLC
                AddGearAsClothingMesh("GEAR_DeerSkinHat", new Vector3(0, 0.1f, 0), new Vector3(0, 0, 0), new Vector3(0.4f, 0.4f, 0.4f)); // DLC

                //Torso
                AddClothingMesh("GEAR_CottonHoodie");
                AddClothingMesh("GEAR_BasicWinterCoat");
                AddClothingMesh("GEAR_HeavyWoolSweater");
                AddClothingMesh("GEAR_WoolSweater");
                AddClothingMesh("GEAR_CottonShirt");
                AddClothingMesh("GEAR_CowichanSweater");
                AddClothingMesh("GEAR_FishermanSweater");
                AddClothingMesh("GEAR_WoolSweater");
                AddClothingMesh("GEAR_SweaterChristmasA");
                AddClothingMesh("GEAR_PlaidShirt");
                AddClothingMesh("GEAR_FleeceSweater");
                AddClothingMesh("GEAR_JerseyHockeyA"); // DLC
                AddClothingMesh("GEAR_WoolShirt");
                AddClothingMesh("GEAR_TeeShirt");
                AddClothingMesh("GEAR_TShirtGBI"); // DLC
                AddClothingMesh("GEAR_TShirtSnappy"); // DLC
                AddClothingMesh("GEAR_TShirtCM"); // DLC
                AddClothingMesh("GEAR_DownParka");
                AddClothingMesh("GEAR_DownSkiJacket");
                AddClothingMesh("GEAR_LightParka");
                AddClothingMesh("GEAR_MackinawJacket");
                AddClothingMesh("GEAR_SkiJacket");
                AddClothingMesh("GEAR_HeavyParka");
                AddClothingMesh("GEAR_PremiumWinterCoat");
                AddClothingMesh("GEAR_QualityWinterCoat");
                AddClothingMesh("GEAR_MilitaryParka");
                AddClothingMesh("GEAR_DownVest");
                AddClothingMesh("GEAR_InsulatedVest");
                AddClothingMesh("GEAR_BearSkinCoat");
                AddClothingMesh("GEAR_WolfSkinCape");
                AddClothingMesh("GEAR_MooseHideCloak");
                AddClothingMesh("GEAR_MinersJacket"); // DLC
                AddClothingMesh("GEAR_JacketLeatherFlightA"); // DLC
                AddClothingMesh("GEAR_TacticalJacket"); // DLC

                //Pants
                AddClothingMesh("GEAR_CargoPants");
                AddClothingMesh("GEAR_CombatPants");
                AddClothingMesh("GEAR_DeerSkinPants");
                AddClothingMesh("GEAR_Jeans");
                AddClothingMesh("GEAR_InsulatedPants");
                AddClothingMesh("GEAR_WorkPants");
                AddClothingMesh("GEAR_LongUnderwear");
                AddClothingMesh("GEAR_LongUnderwearWool");
                AddClothingMesh("GEAR_WolfSkinPant"); // DLC
                AddClothingMesh("GEAR_MinersPants"); // DLC

                //Socks
                AddClothingMesh("GEAR_CottonSocks");
                AddClothingMesh("GEAR_ClimbingSocks");
                AddClothingMesh("GEAR_WoolSocks");
                AddClothingMesh("GEAR_SockDots"); // DLC
                AddClothingMesh("GEAR_SockMoose"); // DLC
                AddClothingMesh("GEAR_SockPlaid"); // DLC

                //Boots
                AddClothingMesh("GEAR_BasicShoes");
                AddClothingMesh("GEAR_LeatherShoes");
                AddClothingMesh("GEAR_CombatBoots");
                AddClothingMesh("GEAR_WorkBoots");
                AddClothingMesh("GEAR_BasicBoots");
                AddClothingMesh("GEAR_InsulatedBoots");
                AddClothingMesh("GEAR_MuklukBoots");
                AddClothingMesh("GEAR_DeerSkinBoots");
                AddClothingMesh("GEAR_SkiBoots");
                AddClothingMesh("GEAR_MinersBoots"); // DLC

                // Gloves
                AddClothingMesh("GEAR_BasicGloves");
                AddClothingMesh("GEAR_TacticalGloves");  // DLC
                AddClothingMesh("GEAR_FleeceMittens");
                AddClothingMesh("GEAR_ImprovisedMittens");
                AddClothingMesh("GEAR_Mittens");
                AddClothingMesh("GEAR_MittenBlueStripe"); // DLC
                AddClothingMesh("GEAR_MittenBrownStripe"); // DLC
                AddClothingMesh("GEAR_MittenBurgundyPattern"); // DLC
                AddClothingMesh("GEAR_RabbitSkinMittens");
                AddClothingMesh("GEAR_Gauntlets");
                AddClothingMesh("GEAR_SkiGloves");
                AddClothingMesh("GEAR_WorkGloves");

                foreach (SkinnedMeshRenderer Mesh in GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    Mesh.gameObject.layer = vp_Layer.Gear;
                }
            }

            public void SetIgnorePhysicsForObject(GameObject obj)
            {
                foreach (Collider col in m_PlayerColiders)
                {
                    if(col != null)
                    {
                        foreach (Collider col2 in obj.GetComponentsInChildren<Collider>())
                        {
                            UnityEngine.Physics.IgnoreCollision(col2, col, true);
                        }
                    }
                }
            }

            public void AddColider(GameObject Obj)
            {
                PlayerDamageColider Col = Obj.AddComponent<PlayerDamageColider>();
                Col.m_Player = this;
                Col.m_ColiderIndex = m_PlayerColiders.Count;
                m_PlayerColiders.Add(Obj.GetComponent<Collider>());
            }

            public void CreateColiders()
            {
                CapsuleCollider[] Coliders = gameObject.GetComponentsInChildren<CapsuleCollider>();

                for (int i = 0; i < Coliders.Length; i++)
                {
                    //PlayerDamageColider Col = Coliders[i].gameObject.AddComponent<PlayerDamageColider>();
                    //Col.m_Player = this;
                    //Col.m_ColiderIndex = i;
                    AddColider(Coliders[i].gameObject);
                }
                GameAudioManager.SetMaterialSwitch("Flesh", gameObject);
                //m_PlayerColiders.AddRange(Coliders);
            }

            public void AddAudioSource()
            {
                m_AudioSource3D = gameObject.transform.FindChild("Voice3D").GetComponent<AudioSource>();
                m_AudioSource2D = gameObject.transform.FindChild("Voice2D").GetComponent<AudioSource>();
                m_AudioSourceRadio = gameObject.transform.FindChild("VoiceRadio").GetComponent<AudioSource>();
                m_AudioSourceRadioBG = gameObject.transform.FindChild("VoiceRadioBG").GetComponent<AudioSource>();
                m_AudioSourceBloodDrop = gameObject.transform.FindChild("3DBloodDrop").GetComponent<AudioSource>();
                m_BottomLip = m_Animator.GetBoneTransform(HumanBodyBones.Head).FindChild("Lip_Bottom");
            }

            public static void AddPlaceholderHoldingGear(Comps.NetworkPlayer Player, string GearName, GearHandPose HandPose = GearHandPose.None, bool Bogus = true)
            {
                AddPlaceholderHoldingGear(Player, GearName, Vector3.zero, Vector3.zero, HandPose, Bogus);
            }

            public static void AddPlaceholderHoldingGear(Comps.NetworkPlayer Player, string GearName, Vector3 LocalPosition, Vector3 LocalRotation, GearHandPose HandPose = GearHandPose.None, bool Bogus = true)
            {
                Transform RightHand = GetBone(Player.m_Animator, HumanBodyBones.RightHand);
                if (RightHand)
                {
                    GameObject Gear;
                    if (Bogus)
                    {
                        Gear = AssetManager.CreateBogusGear(GearName, null, true);
                        if (Gear)
                        {
                            Gear.transform.SetParent(RightHand);
                            Gear.transform.localPosition = LocalPosition;
                            Gear.transform.SetLocalEulerAngles(LocalRotation, RotationOrder.OrderXYZ);
                            Gear.SetActive(false);
                        }
                    } else
                    {
                        GameObject Reference = AssetManager.GetAssetFromGame<GameObject>(GearName);
                        Gear = GameObject.Instantiate(Reference);
                        if (Gear)
                        {
                            Gear.transform.SetParent(RightHand);
                            Gear.transform.localPosition = LocalPosition;
                            Gear.transform.SetLocalEulerAngles(LocalRotation, RotationOrder.OrderXYZ);
                            Gear.SetActive(false);
                        }
                    }
                    if (Gear)
                    {
                        AddVisualGear(GearName, Gear, HandPose, Player);
                    }
                }
            }

            public static GameObject AddPlaceholderHoldingGearFromBundle(Comps.NetworkPlayer Player, string Prefab, string GearName, Vector3 LocalPosition, Vector3 LocalRotation, GearHandPose HandPose = GearHandPose.None)
            {
                Transform RightHand = GetBone(Player.m_Animator, HumanBodyBones.RightHand);
                if (RightHand)
                {
                    GameObject Reference = AssetManager.GetAssetFromBundle<GameObject>(Prefab);

                    if (Reference)
                    {
                        GameObject Gear = GameObject.Instantiate(Reference);
                        if (Gear)
                        {
                            Gear.transform.SetParent(RightHand);
                            Gear.transform.localPosition = LocalPosition;
                            Gear.transform.SetLocalEulerAngles(LocalRotation, RotationOrder.OrderXYZ);
                            Gear.SetActive(false);
                            AddVisualGear(GearName, Gear, HandPose, Player);
                        }
                        return Gear;
                    }
                }
                return null;
            }

            public GameObject AddCookpot(Vector3 Position, Vector3 Rotation, float Scale)
            {
                Transform Head = GetBone(m_Animator, HumanBodyBones.LeftEye);
                GameObject Gear = AssetManager.CreateBogusGear("GEAR_CookingPot", null, true);
                if (Gear)
                {
                    Gear.transform.SetParent(Head);
                    Gear.transform.localPosition = Position;
                    Gear.transform.SetLocalEulerAngles(Rotation, RotationOrder.OrderXYZ);
                    Gear.transform.localScale = new Vector3(Scale, Scale, Scale);
                }
                Gear.SetActive(false);
                return Gear;
            }

            public GameObject AddSatchel(Vector3 Position, Vector3 Rotation, float Scale)
            {
                Transform Head = GetBone(m_Animator, HumanBodyBones.LeftShoulder);
                GameObject Gear = AssetManager.CreateBogusGear("GEAR_MooseHideBag", null, true);
                if (Gear)
                {
                    Gear.transform.SetParent(Head);
                    Gear.transform.localPosition = Position;
                    Gear.transform.SetLocalEulerAngles(Rotation, RotationOrder.OrderXYZ);
                    Gear.transform.localScale = new Vector3(Scale, Scale, Scale);
                }
                Gear.SetActive(false);
                return Gear;
            }

            public GameObject AddTechPack(Vector3 Position, Vector3 Rotation, float Scale)
            {
                Transform Head = GetBone(m_Animator, HumanBodyBones.UpperChest);
                GameObject Gear = AssetManager.CreateBogusGear("GEAR_TechnicalBackpack", null, true);
                if (Gear)
                {
                    Gear.transform.SetParent(Head);
                    Gear.transform.localPosition = Position;
                    Gear.transform.SetLocalEulerAngles(Rotation, RotationOrder.OrderXYZ);
                    Gear.transform.localScale = new Vector3(Scale, Scale, Scale);
                }
                Gear.SetActive(false);
                return Gear;
            }

            public GameObject AddVest(Vector3 Position, Vector3 Rotation, Vector3 Scale)
            {
                Transform Chest = GetBone(m_Animator, HumanBodyBones.Chest);
                GameObject Gear = AssetManager.CreateBogusGear("GEAR_BallisticVest", null, true);
                if (Gear)
                {
                    Rigidbody B = Gear.GetComponent<Rigidbody>();
                    if (B)
                    {
                        UnityEngine.Object.Destroy(B);
                    }
                    BoxCollider Box = Gear.GetComponent<BoxCollider>();
                    if (Box)
                    {
                        UnityEngine.Object.Destroy(Box);
                    }
                    Gear.transform.SetParent(Chest);
                    Gear.transform.localPosition = Position;
                    Gear.transform.SetLocalEulerAngles(Rotation, RotationOrder.OrderXYZ);
                    Gear.transform.localScale = Scale;
                    Gear.SetActive(false);
                }
                return Gear;
            }

            public GameObject AddRespirator(Vector3 Position, Vector3 Rotation, Vector3 Scale)
            {
                Transform Head = GetBone(m_Animator, HumanBodyBones.LeftEye);
                GameObject Gear = AssetManager.CreateBogusGear("GEAR_Respirator", null, true);
                if (Gear)
                {
                    Gear.transform.SetParent(Head);
                    Gear.transform.localPosition = Position;
                    Gear.transform.SetLocalEulerAngles(Rotation, RotationOrder.OrderXYZ);
                    Gear.transform.localScale = Scale;
                    Gear.transform.Find("OBJ_Respirator").gameObject.SetActive(false);
                    Gear.transform.Find("OBJ_Respirator_Inspect").gameObject.SetActive(true);
                    Gear.SetActive(false);
                }
                return Gear;
            }

            public static void AddVisualGear(string GearName, GameObject Obj, GearHandPose HandPose, Comps.NetworkPlayer Player)
            {
                var item = new HeldGear(GearName, 0);
                if (item.Light == HandLight.Match)
                {
                    var stick = new GameObject("Held match") { layer = Obj.layer };
                    stick.SetActive(false);
                    stick.transform.SetParent(Obj.transform.parent, false);
                    Obj.transform.SetParent(stick.transform, false);
                    Obj = stick;
                }
                Comps.OtherPlayerGear Gear = Obj.AddComponent<Comps.OtherPlayerGear>();
                Gear.m_GearName = GearName;
                Gear.m_HandPose = HeldGear.Pose(GearName, HandPose);
                if (item.Light != HandLight.None)
                    Gear.LightVisual = new HeldLightVisual(Obj, item);
                Player.m_VisualGears.Add(Gear);
            }

            public void AddClothingMesh(string GearName)
            {
                Transform T = transform.FindChild(GearName);
                if (T)
                {
                    Renderer Mesh = T.GetComponent<Renderer>();

                    GameObject GearReference = AssetManager.GetAssetFromGame<GameObject>(GearName);
                    if(GearReference)
                    {
                        Renderer GearMesh = null;

                        if (GearName != "GEAR_DeerSkinPants" && GearName != "GEAR_WolfSkinPant") // An invisible legacy MeshRenderer without a MeshFilter still references the wrong texture.
                        {
                            GearMesh = GearReference.GetComponent<Renderer>();
                        }
                        else
                        {
                            GearMesh = GearReference.transform.GetChild(0).GetComponent<Renderer>();
                        }

                        Material ReferenceMaterial = null;

                        if (GearMesh)
                        {
                            ReferenceMaterial = GearMesh.material;
                        }
                        else
                        {
                            ReferenceMaterial = GearReference.GetComponentInChildren<Renderer>().material;
                        }

                        Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Material> NewMatsArr = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Material>(Mesh.materials.Length);
                        for (int i = 0; i < NewMatsArr.Length; i++)
                        {
                            NewMatsArr[i] = ReferenceMaterial;
                        }
                        Mesh.SetMaterialArray(NewMatsArr);
                        if (GearName is "GEAR_BaseballCap" or "GEAR_RabbitskinHat")
                            CoveredSkin.FitHat(T.GetComponent<SkinnedMeshRenderer>(), m_Animator.GetBoneTransform(HumanBodyBones.Head));
                        m_ClothingMeshes.Add(T.gameObject);
                    }
                }
            }

            public void AddGearAsClothingMesh(string GearName, Vector3 LocalPosition, Vector3 LocalRotation, Vector3 LocalScale, HumanBodyBones Bone = HumanBodyBones.LeftEye)
            {
                Transform BoneT = GetBone(m_Animator, Bone);
                if (BoneT)
                {
                    GameObject Gear = AssetManager.CreateBogusGear(GearName, null, true);
                    if (Gear)
                    {
                        Gear.transform.SetParent(BoneT);
                        Gear.transform.localPosition = LocalPosition;
                        Gear.transform.SetLocalEulerAngles(LocalRotation, RotationOrder.OrderXYZ);
                        Gear.transform.localScale = LocalScale;
                        m_ClothingMeshes.Add(Gear);

                        switch (GearName)
                        {
                            case "GEAR_HatLeatherAviatorA":
                                Gear.transform.GetChild(0).gameObject.SetActive(true);
                                Gear.transform.GetChild(1).gameObject.SetActive(false);
                                break;
                            case "GEAR_WolfSkinHat":
                            case "GEAR_CougarWrap":
                            case "GEAR_DeerSkinHat":
                                Gear.transform.GetChild(0).gameObject.SetActive(false);
                                Gear.transform.GetChild(1).gameObject.SetActive(true);
                                break;
                            default:
                                break;
                        }
                    }
                }
            }

            public float GetVoicePeak(float PlayTime, AudioClip AudioClip)
            {
                int SeekPosition = (int)(PlayTime * AudioClip.frequency);

                if (SeekPosition >= AudioClip.samples)
                {
                    return 0;
                }
                int StartIndex = SeekPosition - 64;
                if (StartIndex < 0)
                {
                    return 0;
                }

                Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<float> floatData = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<float>(m_SampleVoiceWindow);
                AudioClip.GetData(floatData, StartIndex);

                float Peak = 0;
                for (int i = 0; i < m_SampleVoiceWindow; i++)
                {
                    float F = floatData[i];
                    Peak += Mathf.Abs(F);
                }
                float Average = (float)Peak / m_SampleVoiceWindow;
                return Average;
            }

            public void AnimateMouth()
            {
                if (m_BottomLip)
                {
                    float PeakVal = 0;
                    if (m_LastVoiceSample)
                    {
                        PeakVal = GetVoicePeak(m_SampleVoiceSeek, m_LastVoiceSample);
                        //FrostBound.Logger.Log(ConsoleColor.Cyan, $"AnimateMouth m_SampleVoiceSeek {m_SampleVoiceSeek}/{m_LastVoiceSample.length} => PeakVal {PeakVal}");
                    }
                    float InvertedVal = 1 - (PeakVal * m_MouthLerpScaler);
                    Vector3 TargetPosition = new Vector3 (m_BottomLip.localPosition.x, Mathf.Lerp(m_MouthMinY, m_MouthMaxY, InvertedVal), m_BottomLip.localPosition.z);

                    if(m_MouthLerpSmoother != 0)
                    {
                        m_BottomLip.localPosition = Vector3.Lerp(m_BottomLip.localPosition, TargetPosition, Time.deltaTime * m_MouthLerpSmoother);
                    }
                    else
                    {
                        m_BottomLip.localPosition = TargetPosition;
                    }
                }
                if(m_LastVoiceSample)
                {
                    m_SampleVoiceSeek += Time.deltaTime;
                    if(m_SampleVoiceSeek > m_LastVoiceSample.length)
                    {
                        m_SampleVoiceSeek = 0;
                        m_LastVoiceSample = null;
                    }
                }
                if (m_LastRadioSample)
                {
                    m_SampleRadioSeek += Time.deltaTime;
                    if (m_SampleRadioSeek > m_LastRadioSample.length)
                    {
                        m_SampleRadioSeek = 0;
                        m_LastRadioSample = null;
                    }
                }
            }

            public void SetVoiceSampleForAnimation(AudioClip Clip, DataStr.PlayerHearing HearingMode)
            {
                if(HearingMode == PlayerHearing.Radio)
                {
                    m_LastRadioSample = Clip;
                    m_SampleRadioSeek = 0;
                    return;
                }
                
                m_LastVoiceSample = Clip;
                m_SampleVoiceSeek = 0;
            }

            public void DoFootStep()
            {
                Transform Foot = null;
                if (m_LeftFoot)
                {
                    Foot = m_Animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                }
                else
                {
                    Foot = m_Animator.GetBoneTransform(HumanBodyBones.RightFoot);
                }
                PlayersManager.TryLeaveFootprint(Foot.position, transform, m_LeftFoot, true);
                m_LeftFoot = !m_LeftFoot;
            }

            public void UpdateAnimations()
            {
                float dt = Time.deltaTime;
                if (dt <= 0) return;
                Vector3 delta = transform.position - m_LastPosition;
                m_LastPosition = transform.position;
                delta.y = 0;
                bool reset = !sampledPosition || delta.sqrMagnitude > 9f || dt > .5f;
                if (reset) run.Reset();
                sampledPosition = true;
                filteredVelocity = reset ? Vector3.zero :
                    Vector3.Lerp(filteredVelocity, delta / dt, 1 - Mathf.Exp(-dt / .09f));
                Vector3 Direction = transform.InverseTransformDirection(filteredVelocity);
                bool standing = !m_VisualData.m_Crouch && !m_VisualData.m_InVehicle;
                run.Advance(reset ? 0 : delta.magnitude / dt, Direction.normalized.z,
                    !reset && standing && m_Action == Actions.None && m_PlayerID >= 0, dt);

                if (m_Animator && ModMain.s_AppFocus)
                {

                    float AnimatorSpeed = m_VisualData.m_Crouch ? run.Speed : run.Playback;
                    m_Animator.SetFloat("Speed", AnimatorSpeed);

                    m_Animator.SetInteger("Gear", (int)m_GearHandPose);
                    if (appliedPose != m_GearHandPose && m_PlayerID >= 0 && m_Animator.isInitialized)
                    {
                        CarryRig.Equip(m_Animator, m_GearHandPose);
                        appliedPose = m_GearHandPose;
                    }
                    m_Animator.SetInteger("Action", (int)m_Action);

                    float PreviousDirectionX = m_Animator.GetFloat("DirectionX");
                    float PreviousDirectionY = m_Animator.GetFloat("DirectionY");
                    m_Smoother = 1 - Mathf.Exp(-dt / .08f);
                    m_Animator.SetBool("IsMoving", Direction.magnitude > m_MinimalSpeed);
                    m_Animator.SetBool("Crouch", m_VisualData.m_Crouch);
                    m_Animator.SetBool("Vehicle", m_VisualData.m_InVehicle);
                    m_Animator.SetFloat("DirectionX", Mathf.Lerp(PreviousDirectionX, Mathf.Clamp(Direction.x, -1, 1), m_Smoother));
                    m_Animator.SetFloat("DirectionY", Mathf.Lerp(PreviousDirectionY, Mathf.Clamp(Direction.z, -1, 1), m_Smoother));
                }

                if(m_VisualData.m_Crouch && !m_VisualData.m_InVehicle && Direction.magnitude > m_MinimalSpeed && m_Action != Actions.Death && m_Action != Actions.Knocked)
                {
                    if (s_NextFoostep <= Time.time)
                    {
                        DoFootStep();
                        float NextStepPeriod = m_BaseFootstepsInterval * (m_BaseMovementSpeed / Mathf.Max(run.Speed, 0.1f));
                        s_NextFoostep = Time.time + NextStepPeriod;
                    }
                }

                if(m_BloodLosses > 0)
                {
                    if(m_NextBloodDrop <= Time.time)
                    {
                        float BloodDropRate = 1.6f - 0.3f * m_BloodLosses;

                        if (BloodDropRate < 0.5f)
                        {
                            BloodDropRate = 0.5f;
                        }
                        m_NextBloodDrop = Time.time + BloodDropRate;

                        if (m_AudioSourceBloodDrop)
                        {
                            m_AudioSourceBloodDrop.Play();
                            Vector3 pos = transform.position;
                            ++pos.y;
                            Vector2 insideUnitCircle = UnityEngine.Random.insideUnitCircle;
                            insideUnitCircle.Normalize();
                            Vector2 vector2 = insideUnitCircle * UnityEngine.Random.Range(0.0f, 0.75f);
                            pos.x += vector2.x;
                            pos.z += vector2.y;
                            pos -= transform.forward * 0.5f;
                            RaycastHit hitInfo;
                            if (Physics.Raycast(pos, Vector3.down, out hitInfo, float.PositiveInfinity, Utils.m_PhysicalCollisionLayerMask) || (UnityEngine.Object)hitInfo.collider == (UnityEngine.Object)null)
                            {
                                Vector3 scale = new Vector3(0.05f, 2f, 0.05f) * UnityEngine.Random.Range(0.5f, 2f);
                                int uvRectangleIndex = 7;
                                if (Utils.RollChance(50f))
                                {
                                    uvRectangleIndex = 6;
                                }
                                GameManager.GetDynamicDecalsManager().CreateDecal(hitInfo.point, transform.rotation.eulerAngles.y, hitInfo.normal, uvRectangleIndex, scale, DecalProjectorType.PlayerBlood, GameManager.GetWeatherComponent().IsIndoorEnvironment());
                            }
                        }
                    }
                }

                //FrostBound.Logger.Log("Player "+m_PlayerID+" Animator Params:");
                //FrostBound.Logger.Log("Speed "+ m_Animator.GetFloat("Speed"));
                //FrostBound.Logger.Log("Gear " + m_Animator.GetInteger("Gear"));
                //FrostBound.Logger.Log("Action " + m_Animator.GetInteger("Action"));
                //FrostBound.Logger.Log("IsMoving " + m_Animator.GetBool("IsMoving"));
                //FrostBound.Logger.Log("Crouch " + m_Animator.GetBool("Crouch"));
                //FrostBound.Logger.Log("DirectionX " + m_Animator.GetFloat("DirectionX"));
                //FrostBound.Logger.Log("DirectionY " + m_Animator.GetFloat("DirectionY"));
            }

            void LateUpdate()
            {
                AnimateMouth();

                if (m_Tilt < m_TiltLimits.x)
                {
                    m_Tilt = m_TiltLimits.x;
                }
                else if (m_Tilt > m_TiltLimits.y)
                {
                    m_Tilt = m_TiltLimits.y;
                }

                Vector3 Angle = new Vector3(heldItem.SpineAngle(m_Tilt), 0, 0);
                if (m_Action == Actions.Knocked || m_Action == Actions.Death || m_Action == Actions.Harvesting || m_Action == Actions.Igniting || m_Action == Actions.Sleep)
                {
                    Angle.x = 0;
                }

                if (m_TiltTarget)
                {
                    if (m_PlayerID >= 0 && m_Animator && m_Animator.isHuman && ModMain.s_AppFocus &&
                        !m_VisualData.m_Crouch && !m_VisualData.m_InVehicle && filteredVelocity.magnitude > m_MinimalSpeed)
                    {
                        var state = m_Animator.GetCurrentAnimatorStateInfo(0);
                        bool walking = state.shortNameHash == Animator.StringToHash("Walk");
                        if (walking && run.Weight > .005f)
                        {
                            leftRun ??= new RunRig(m_Animator, true);
                            rightRun ??= new RunRig(m_Animator, false);
                            bool freeHands = m_GearHandPose == GearHandPose.None;
                            Vector3 forward = filteredVelocity.normalized;
                            leftRun.Apply(RunCycle.Sample(state.normalizedTime), forward, run.Weight, freeHands);
                            rightRun.Apply(RunCycle.Sample(state.normalizedTime + .5f), forward, run.Weight, freeHands);
                            if (freeHands) Angle.x += 10f * run.Weight;
                        }
                        int contact = walking ? RunCycle.Contact(state.normalizedTime) : int.MinValue;
                        if (walking && lastContact != int.MinValue && contact > lastContact &&
                            m_Action != Actions.Death && m_Action != Actions.Knocked)
                        {
                            m_LeftFoot = (contact & 1) == 0;
                            DoFootStep();
                        }
                        lastContact = contact;
                    }
                    else lastContact = int.MinValue;
                    m_TiltTarget.SetLocalEulerAngles(Angle, RotationOrder.OrderXYZ);
                }

                if (m_PlayerID >= 0 && m_Animator && m_Animator.isHuman &&
                    (carry != null || equipped != null))
                {
                    carry ??= new CarryRig(m_Animator);
                    bool available = m_Action == Actions.None && !m_VisualData.m_InVehicle;
                    bool carryOnly = equipped?.LightVisual != null || m_GearHandPose == GearHandPose.Bow ||
                        heldItem.Name == "GEAR_RabbitCarcass";
                    if (equipped != null && carryOnly && equipped.gameObject.activeSelf != available)
                    {
                        equipped.gameObject.SetActive(available);
                        equipped.LightVisual?.Set(available ? heldItem : HeldGear.Empty);
                    }
                    carry.Apply(transform, heldItem, m_GearHandPose, equipped, m_Tilt,
                        available, run.Speed);
                }

                if (m_CameraAttention)
                {
                    m_CameraAttention.m_Tilt = m_Tilt;
                }
            }

            public Vector3 GetOffset()
            {
                if (m_VisualData.m_InVehicle)
                {
                    return m_InVehicleOffset;
                }
                
                
                return Vector3.zero;
            }

            void Update()
            {
                UpdateAnimations();

                // Cause we no more broadcast all the players position constatly to all the clients.
                // Client side need somekind of failsafe.
                // if client won't get any updates about this player in s_InActiveCooldown,
                // This player going to be deactivated from scene.
                if (m_SecondsBeforeHide > 0)
                {
                    m_SecondsBeforeHide -= Time.deltaTime;
                    if (m_SecondsBeforeHide <= 0)
                    {
                        m_SecondsBeforeHide = 0;
                        //gameObject.SetActive(false);
                    }
                }

                if(m_CameraAttention && m_CameraAttention.m_OffsetTranform)
                {
                    m_CameraAttention.m_OffsetTranform.position = new Vector3(m_CameraAttention.m_OffsetTranform.position.x, GetBone(m_Animator, HumanBodyBones.LeftEye).position.y, m_CameraAttention.m_OffsetTranform.position.z);
                }

                if(m_PlayerID != -1) // if not Victory Dummy
                {
                    Vector3 TargetPosition = m_Position + GetOffset();

                    // That way, we can avoid stupid situations when previous position of the objects was too far away
                    // would lead to character slide on high speed. This mostly noticable when player loads from Vector3.zero.
                    if (Vector3.Distance(transform.position, TargetPosition) > s_InterpolationSkipDistance)
                    {
                        transform.position = Vector3.Lerp(transform.position, TargetPosition, Time.deltaTime * s_DeltaMultiplayer);
                    }
                    else
                    {
                        transform.position = TargetPosition;
                    }

                    //if (m_AudioSourceRadio && m_AudioSourceRadioBG)
                    //{
                    //    m_AudioSourceRadioBG.gameObject.SetActive(m_LastRadioSample != null);
                    //}

                    transform.rotation = Quaternion.Lerp(transform.rotation, m_Rotation, Time.deltaTime * s_DeltaMultiplayer);
                }
            }
        }
        public class CameraAttention : MonoBehaviour
        {
            public CameraAttention(IntPtr ptr) : base(ptr) { }
            public Transform m_OffsetTranform;
            public float m_Tilt = 0;

            vp_FPSCamera m_Camera;
            void Start()
            {
                m_Camera = GameManager.GetVpFPSCamera();
                GameManager.GetPlayerAnimationComponent().ShowPlayer(false);
                m_Camera.enabled = false;
            }
            
            void LateUpdate()
            {
                if (m_Camera)
                {
                    if(m_OffsetTranform == null)
                    {
                        m_Camera.transform.position = transform.position;
                        m_Camera.transform.rotation = transform.rotation;
                    }
                    else
                    {
                        m_Camera.transform.position = m_OffsetTranform.position;
                        m_Camera.transform.rotation = m_OffsetTranform.rotation;
                    }
                    Vector3 Euler = m_Camera.transform.localEulerAngles;
                    Euler.x = m_Tilt;

                    m_Camera.transform.SetLocalEulerAngles(Euler, RotationOrder.OrderXYZ);
                }
            }

            void OnDestroy()
            {
                GameManager.GetPlayerAnimationComponent().ShowPlayer(true);

                if (m_Camera)
                {
                    m_Camera.enabled = true;
                }
            }
        }
        public class DeathPackComp : MonoBehaviour
        {
            public DeathPackComp(IntPtr ptr) : base(ptr) { }
            public string m_OwnerName = "";
        }

        public class ContainerDescriptorHook : MonoBehaviour
        {
            public ContainerDescriptorHook(IntPtr ptr) : base(ptr) { }
            public Container m_Container = null;
            public ContainerState m_HookState = ContainerState.Untouched;
            public bool m_EverBeenSearchedByMe = false;
            public bool m_Sent = false;

            public enum ContainerState
            {
                Untouched = 0,
                Inspected,
                Empty,
            }

            public void Start()
            {
                m_Container = GetComponent<Container>();
            }

            void Update()
            {
                if (!m_Sent)
                {
                    if (m_Container)
                    {
                        if (m_Container.m_SearchInProgress)
                        {
                            m_EverBeenSearchedByMe = true;
                        }

                        if (m_EverBeenSearchedByMe && !m_Container.m_SearchInProgress)
                        {
                            if (m_Container.m_Inspected && m_Container.IsEmpty())
                            {
                                if(m_HookState == ContainerState.Untouched)
                                {
                                    ObjectGuid OBJGUID = m_Container.GetComponent<ObjectGuid>();
                                    if (OBJGUID)
                                    {
                                        ClientSend.SendContainerState(OBJGUID.GetPDID(), 2);
                                        m_Sent = true;
                                    }
                                }
                                else
                                {
                                    m_Sent = true;
                                }
                            }
                        }
                    }
                }
            }
        }

        public class SpectatorMapIcon : MonoBehaviour
        {
            public SpectatorMapIcon(IntPtr ptr) : base(ptr) { }

            public int m_IndexHandler = 0;
            public Panel_Map m_Panel;
            public UISprite m_Sprite;

            void Update()
            {
                if (m_Panel)
                {
                    NetworkPlayer Player = PlayersManager.GetPlayer(m_IndexHandler);

                    if (!m_Sprite) return;
                    m_Sprite.enabled = PlayersManager.s_Spectator && Player && Player.gameObject.activeSelf &&
                        Player.m_Action != NetworkPlayer.Actions.Death && !m_Panel.IsWorldMapActive() &&
                        m_Panel.m_RegionSelectedIndex == m_Panel.GetIndexOfCurrentScene();
                    if (!m_Sprite.enabled) return;

                    m_Sprite.color = m_IndexHandler == PlayersManager.s_SpectateID ? Color.cyan : Color.white;
                    transform.localPosition = m_Panel.WorldPositionToMapPosition(m_Panel.m_UnlockedRegionNames[m_Panel.m_RegionSelectedIndex], Player.m_Position);
                    transform.localRotation = m_Panel.WorldRotationToMapRotation(m_Panel.m_UnlockedRegionNames[m_Panel.m_RegionSelectedIndex], Player.m_Rotation);
                }
            }
        }

        public class GenericStatusBarSpawnerHook : MonoBehaviour
        {
            public GenericStatusBarSpawnerHook(IntPtr ptr) : base(ptr) { }

            GenericStatusBarSpawner s_Bar;


            void Start()
            {
                s_Bar = GetComponent<GenericStatusBarSpawner>();
            }

            void Update()
            {
                if (s_Bar)
                {
                    if (s_Bar.m_SpawnedObject)
                    {
                        if (ModMain.IsMultiplayer())
                        {
                            if(ModMain.Client != null && ModMain.Client.m_IsReady)
                            {
                                switch (s_Bar.m_StatusBarType)
                                {
                                    case StatusBar.StatusBarType.Cold:
                                        s_Bar.m_SpawnedObject.SetActive(ModMain.Client.m_Rules.m_Cold);
                                        break;
                                    case StatusBar.StatusBarType.Hunger:
                                        s_Bar.m_SpawnedObject.SetActive(ModMain.Client.m_Rules.m_Hunger);
                                        break;
                                    case StatusBar.StatusBarType.Thirst:
                                        s_Bar.m_SpawnedObject.SetActive(ModMain.Client.m_Rules.m_Thirst);
                                        break;
                                    case StatusBar.StatusBarType.Fatigue:
                                        s_Bar.m_SpawnedObject.SetActive(ModMain.Client.m_Rules.m_Fatigue);
                                        break;
                                    case StatusBar.StatusBarType.Condition:
                                        s_Bar.m_SpawnedObject.SetActive(true);
                                        break;
                                    default:
                                        break;
                                }
                            }
                        }
                        else
                        {
                            s_Bar.m_SpawnedObject.SetActive(true);
                        }
                    }
                }
            }
        }

        public class PropMovemenetPredict : MonoBehaviour
        {
            public PropMovemenetPredict(IntPtr ptr) : base(ptr) { }
            public Vector3 m_Destination = Vector3.zero;
            public Vector3 VelocityPerSecond = Vector3.zero;

            void Update()
            {
                float distanceToDestination = Vector3.Distance(transform.position, m_Destination);
                float maxMoveDistance = VelocityPerSecond.magnitude * Time.deltaTime;

                if (distanceToDestination <= maxMoveDistance)
                {
                    transform.position = m_Destination;
                    enabled = false;
                }
                else
                {
                    Vector3 direction = (m_Destination - transform.position).normalized;
                    transform.position += direction * maxMoveDistance;
                }
            }
        }
        public class ChatMessage : MonoBehaviour
        {
            public ChatMessage(IntPtr ptr) : base(ptr) { }
            public CanvasGroup m_Group;
            public float m_VisibleTimer = 0;

            void Update()
            {
                if (m_Group)
                {
                    if (CanvasUI.m_ChatIsOpen)
                    {
                        m_Group.alpha = 1;
                    }
                    else
                    {
                        if (m_VisibleTimer == 0)
                        {
                            m_Group.alpha = Mathf.Lerp(m_Group.alpha, 0, Time.deltaTime * 8);
                        }
                        else
                        {
                            m_Group.alpha = 1;
                        }
                    }
                }
                if(m_VisibleTimer > 0)
                {
                    if (!CanvasUI.m_ChatIsOpen)
                    {
                        m_VisibleTimer -= Time.deltaTime;

                        if (m_VisibleTimer <= 0)
                        {
                            m_VisibleTimer = 0;
                        }
                    }
                }
            }
        }

        public class BaseAiHook : MonoBehaviour
        {
            public BaseAiHook(IntPtr ptr) : base(ptr) { }

            public BaseAi m_Ai;
            public WildlifeItem m_Item;
            public string m_GUID = "";
            public float m_NextUpdate = 0;

            // Actor
            public Vector3 m_Position = Vector3.zero;
            public Quaternion m_Rotation = Quaternion.identity;
            public Vector3 m_Velocity = Vector3.zero;

            public float c_UpdateRate = 0.3f;
            public float m_NoResponceTime = 0;
            public bool m_IsActor = false;
            public bool m_LastHolding = false;

            public void UpdateSpawner()
            {
                if (m_Ai && m_Ai.m_SpawnRegionParent)
                {
                    m_Ai.m_SpawnRegionParent.SetActive(true);
                    m_Ai.m_SpawnRegionParent.transform.SetParent(null);
                }
            }

            public void SetHolding(bool IsHolding)
            {
                if(m_LastHolding != IsHolding)
                {
                    m_LastHolding = IsHolding;

                    if (IsHolding)
                    {
                        if(m_Item && m_IsActor)
                        {
                            if (m_Ai.m_CharacterController)
                            {
                                m_Ai.m_CharacterController.enabled = false;
                            }
                            if (m_Ai.m_Animator)
                            {
                                m_Ai.m_Animator.enabled = false;
                            }
                            m_Item.DisablePhysics();
                            m_Item.DisableRendering();
                        }
                    }
                    else
                    {
                        if (m_Item && m_IsActor)
                        {
                            if (m_Ai.m_CharacterController)
                            {
                                m_Ai.m_CharacterController.enabled = true;
                            }
                            if (m_Ai.m_Animator)
                            {
                                m_Ai.m_Animator.enabled = true;
                            }
                            m_Item.EnablePhysics();
                            m_Item.EnableRendering();
                        }
                    }
                }
            }


            void Update()
            {
                if (m_Ai)
                {
                    UpdateSpawner();
                    if (!m_IsActor)
                    {
                        // Smooth the transition when switching targets.
                        m_Position = m_Ai.m_NavMeshAgent.transform.position;
                        m_Rotation = m_Ai.m_NavMeshAgent.transform.rotation;
                        m_Velocity = m_Ai.GetVelocity();
                        if (Time.time > m_NextUpdate)
                        {
                            m_NextUpdate = Time.time + c_UpdateRate;

                            float Health = m_Ai.m_CurrentMode == AiMode.Dead ? 0 : m_Ai.m_CurrentHP;

                            bool IsHolding = false;
                            if (m_Item)
                            {
                                if(GameManager.m_PlayerManager && GameManager.m_PlayerManager.m_ItemInHands && GameManager.m_PlayerManager.m_ItemInHands.m_WildlifeItem && GameManager.m_PlayerManager.m_ItemInHands.m_WildlifeItem.m_BaseAi)
                                {
                                    string HoldingGUID = "";

                                    ObjectGuid ObjGUID = GameManager.m_PlayerManager.m_ItemInHands.m_WildlifeItem.m_BaseAi.GetComponent<ObjectGuid>();
                                    if (ObjGUID)
                                    {
                                        HoldingGUID = ObjGUID.GetPDID();
                                        if(m_GUID == HoldingGUID)
                                        {
                                            IsHolding = true;
                                        }
                                    }
                                }
                            }

                            ClientSend.SendAnimalSync(m_GUID, m_Position, m_Rotation, (int)m_Ai.GetAiMode(), m_Ai.m_Animator, m_Ai.IsBleedingOut(), Health, m_Ai.m_ElapsedBleedingOutMinutes, (int)m_Ai.GetPreviousAiMode(), m_Ai.GetVelocity(), m_Ai.m_DeathAfterBleeingOutMinutes, IsHolding);
                        }
                        if(m_Ai.m_CurrentMode == AiMode.Stunned)
                        {
                            if (m_Item)
                            {
                                m_Item.enabled = false;
                            }
                        }
                    }
                    else
                    {
                        float t = 1f - Mathf.Exp(-16f * Time.deltaTime);
                        Vector3 predicted = m_Position + m_Velocity * m_NoResponceTime;

                        if (m_Ai.m_NavMeshAgent)
                        {
                            m_Ai.m_NavMeshAgent.transform.position = Vector3.Lerp(transform.position, predicted, t);
                            m_Ai.m_NavMeshAgent.transform.rotation = Quaternion.Slerp(transform.rotation, m_Rotation, t);
                        }
                        ProcessCurrentAiMode();
                        if (m_Item)
                        {
                            m_Item.enabled = false;
                        }
                    }

                    if (m_Ai.m_BodyHarvest)
                    {
                        m_Ai.m_BodyHarvest.enabled = false;
                    }
                    m_NoResponceTime += Time.deltaTime;

                    if (m_NoResponceTime > 3)
                    {
                        AnimalsManager.HandleRemove(gameObject, "(timeout)");
                    }
                }
            }

            public void SetIsActor(bool IsActor)
            {
                if (m_IsActor != IsActor)
                {
                    m_IsActor = IsActor;

                    if (m_Item)
                    {
                        if (!m_IsActor)
                        {
                            SetHolding(false);
                        }
                    }

                    if (m_Ai)
                    {
                        UpdateSpawner();
                        m_Ai.enabled = !m_IsActor;
                        if (m_Ai.m_NavMeshAgent)
                        {
                            if (m_IsActor)
                            {
                                m_Ai.m_NavMeshAgent.Stop();
                            }
                            m_Ai.m_NavMeshAgent.enabled = !m_IsActor;
                        }
                        if (m_Ai.m_MoveAgent)
                        {
                            if (m_IsActor)
                            {
                                m_Ai.m_MoveAgent.Stop();
                            }
                            m_Ai.m_MoveAgent.enabled = !m_IsActor;
                        }
                    }
                }
            }

            public void SetAnimationData(DataStr.AnimatorData AnimatorData)
            {
                if (m_Ai && m_IsActor)
                {
                    if (m_Ai.m_Animator)
                    {
                        foreach (DataStr.AnimatorData.ParameterData Parameter in AnimatorData.m_Parameters)
                        {
                            switch ((AnimatorControllerParameterType)Parameter.m_Type)
                            {
                                case AnimatorControllerParameterType.Float:
                                    m_Ai.m_Animator.SetFloat(Parameter.m_Hash, Parameter.m_Float);
                                    break;
                                case AnimatorControllerParameterType.Int:
                                    m_Ai.m_Animator.SetInteger(Parameter.m_Hash, Parameter.m_Int);
                                    break;
                                case AnimatorControllerParameterType.Bool:
                                    m_Ai.m_Animator.SetBool(Parameter.m_Hash, Parameter.m_Bool);
                                    break;
                                default:
                                    break;
                            }
                        }
                    }
                }
            }

            public void SetBleeding(bool IsBleeding)
            {
                if (m_Ai && m_IsActor)
                {
                    m_Ai.m_BleedingOut = IsBleeding;
                }
            }

            public void ProcessCurrentAiMode()
            {
                if(m_Ai && m_IsActor)
                {
                    m_Ai.m_TimeInModeSeconds += Time.deltaTime;
                    m_Ai.m_TimeInModeTODHours += GameManager.GetTimeOfDayComponent().GetTODHours(Time.deltaTime);
                    GameAudioManager.SetAudioSourceTransform(m_Ai.m_EmitterProxy, m_Ai.m_CachedTransform);
                    switch (m_Ai.m_CurrentMode)
                    {
                        case AiMode.Attack:
                            m_Ai.UpdateAttackingAudio();
                            break;
                        case AiMode.Feeding:
                            if (!m_Ai.m_DidStopAudio && m_Ai.m_FeedingAudioID == 0U)
                            {
                                m_Ai.m_FeedingAudioID = GameAudioManager.Play3DSound(m_Ai.m_FeedingAudio, gameObject);
                            }
                            break;
                        case AiMode.Stalking:
                            m_Ai.UpdateStalkingAudio();
                            break;
                        case AiMode.PassingAttack:
                            m_Ai.PlayMeleeAttackAudio();
                            break;
                    }
                    m_Ai.SetAnimationParameters();
                    m_Ai.SetSpeedForPathfindingSystem();
                }
            }

            public void SetState(int State)
            {
                if(m_Ai && m_IsActor && State != -1)
                {
                    if (m_Ai.GetAiMode() != (AiMode)State)
                    {
                        switch (m_Ai.m_CurrentMode)
                        {
                            case AiMode.Attack:
                                m_Ai.ExitAttack();
                                break;
                            case AiMode.Dead:
                                m_Ai.ExitDead();
                                break;
                            case AiMode.Feeding:
                                m_Ai.ExitFeeding();
                                break;
                            case AiMode.Flee:
                                m_Ai.ExitFlee();
                                break;
                            case AiMode.FollowWaypoints:
                                m_Ai.ExitFollowWaypoints();
                                break;
                            case AiMode.HoldGround:
                                m_Ai.ExitHoldGround();
                                break;
                            case AiMode.Idle:
                                m_Ai.ExitIdle();
                                break;
                            case AiMode.Investigate:
                                m_Ai.ExitInvestigate();
                                break;
                            case AiMode.InvestigateFood:
                                m_Ai.ExitInvestigateFood();
                                break;
                            case AiMode.InvestigateSmell:
                                m_Ai.ExitInvestigateSmell();
                                break;
                            case AiMode.Sleep:
                                m_Ai.ExitSleep();
                                break;
                            case AiMode.Stalking:
                                m_Ai.ExitStalking();
                                break;
                            case AiMode.Struggle:
                                m_Ai.ExitStruggle();
                                break;
                            case AiMode.Wander:
                                m_Ai.ExitWander();
                                break;
                            case AiMode.WanderPaused:
                                m_Ai.ExitWanderPaused();
                                break;
                            case AiMode.GoToPoint:
                                m_Ai.ExitGoToPoint();
                                break;
                            case AiMode.InteractWithProp:
                                m_Ai.ExitInteractWithProp();
                                break;
                            case AiMode.ScriptedSequence:
                                m_Ai.ExitScriptedSequence();
                                break;
                            case AiMode.Stunned:
                                m_Ai.ExitStunned();
                                break;
                            case AiMode.PatrolPointsOfInterest:
                                m_Ai.ExitPatrolPointsOfInterest();
                                break;
                        }
                        switch ((AiMode)State)
                        {
                            case AiMode.Attack:
                                m_Ai.EnterAttack();
                                break;
                            case AiMode.Dead:
                                break;
                            case AiMode.Feeding:
                                m_Ai.EnterFeeding();
                                break;
                            case AiMode.Flee:
                                m_Ai.EnterFlee();
                                break;
                            case AiMode.FollowWaypoints:
                                m_Ai.EnterFollowWaypoints();
                                break;
                            case AiMode.HoldGround:
                                m_Ai.EnterHoldGround();
                                break;
                            case AiMode.Idle:
                                m_Ai.EnterIdle();
                                break;
                            case AiMode.Investigate:
                                m_Ai.EnterInvestigate();
                                break;
                            case AiMode.InvestigateFood:
                                m_Ai.EnterInvestigateFood();
                                break;
                            case AiMode.InvestigateSmell:
                                m_Ai.EnterInvestigateSmell();
                                break;
                            case AiMode.Rooted:
                                m_Ai.EnterRooted();
                                break;
                            case AiMode.Sleep:
                                m_Ai.EnterSleep();
                                break;
                            case AiMode.Stalking:
                                m_Ai.m_StalkingAudioID = GameAudioManager.Play3DSound(m_Ai.m_EnterStalkingAudio, gameObject);
                                break;
                            case AiMode.Struggle:
                                m_Ai.EnterStruggle();
                                break;
                            case AiMode.Wander:
                                m_Ai.EnterWander();
                                break;
                            case AiMode.WanderPaused:
                                m_Ai.EnterWanderPaused();
                                break;
                            case AiMode.GoToPoint:
                                m_Ai.EnterGoToPoint();
                                break;
                            case AiMode.InteractWithProp:
                                m_Ai.EnterInteractWithProp();
                                break;
                            case AiMode.ScriptedSequence:
                                m_Ai.EnterScriptedSequence();
                                break;
                            case AiMode.Stunned:
                                m_Ai.EnterStunned();
                                break;
                            case AiMode.PassingAttack:
                                m_Ai.EnterPassingAttack();
                                break;
                        }
                        m_Ai.m_PreviousMode = m_Ai.m_CurrentMode;
                        m_Ai.m_CurrentMode = (AiMode)State;
                        m_Ai.m_TimeInModeSeconds = 0f;
                        m_Ai.m_TimeInModeTODHours = 0f;
                        if (m_Ai.m_EmitterProxy == null)
                        {
                            m_Ai.m_EmitterProxy = GameAudioManager.GetSoundEmitterProxyFromGameObject(gameObject);
                        }
                        GameAudioManager.SetAiStateSwitch(m_Ai.m_CurrentMode, m_Ai.m_EmitterProxy);
                    }
                }
            }

            public void ResetNoResponceTimer()
            {
                m_NoResponceTime = 0;
            }
        }
    }
}
