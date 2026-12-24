using Il2Cpp;
using Il2CppEasyRoads3Dv3;
using Il2CppTLD.PDID;
using FrostBound;
using FrostBoundServer;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace FrostBoundClient
{
    public static class BreakDownHook
    {
        [HarmonyLib.HarmonyPatch(typeof(Panel_BreakDown), "Enable")]
        private static class Panel_BreakDown_Enable
        {
            private static void Postfix(Panel_BreakDown __instance, bool enable)
            {
                if (!ModMain.IsMultiplayer()) { return; }

                if (!enable)
                {
                    ClientSend.SendFinishInteract();

                    if (__instance.m_BreakDown && !__instance.m_BreakDown.gameObject.active)
                    {
                        ObjectGuid ObjGUID = __instance.m_BreakDown.gameObject.GetComponent<ObjectGuid>();

                        if (ObjGUID != null)
                        {
                            ClientSend.SendBreakDown(ObjGUID.GetPDID());
                        }
                        __instance.m_BreakDown = null;
                    }
                }
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(BreakDown), "PerformInteraction")]
        private static class HarvestableManagern_PerformInteraction
        {
            public static bool s_ByPass = false;
            private static bool Prefix(BreakDown __instance)
            {
                if (!ModMain.IsMultiplayer() || s_ByPass) { return true; }

                PlayersManager.TryInteract(__instance);
                return false;
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(BreakDown), "DeserializeAll")]
        private static class HarvestableManagern_DeserializeAll
        {
            private static bool Prefix()
            {
                if (!ModMain.IsMultiplayer()) { return true; }

                return false;
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(BreakDown), "SerializeAll")]
        private static class HarvestableManagern_SerializeAll
        {
            private static bool Prefix()
            {
                if (!ModMain.IsMultiplayer()) { return true; }
                return false;
            }
        }

        public static void HandleRemove(string GUID)
        {
            GameObject Obj = PdidTable.GetGameObject(GUID);
            if (Obj != null)
            {
                BreakDown BreakDown = Obj.GetComponent<BreakDown>();

                if (BreakDown != null)
                {
                    BreakDown.DoBreakDown(false);
                }
            }
        }

        public static void DoBreak(BreakDown BreakDown)
        {
            if (BreakDown != null)
            {
                HarvestableManagern_PerformInteraction.s_ByPass = true;
                BreakDown.PerformInteraction();
                HarvestableManagern_PerformInteraction.s_ByPass = false;
            }
        }
    }
}
