using Il2Cpp;
using Il2CppTLD.PDID;
using FrostBound;

namespace FrostBoundClient
{
    public static class BreakDownHook
    {
        internal static string GetId(BreakDown item)
        {
            var guid = item.GetComponent<ObjectGuid>();
            string id = guid ? guid.GetPDID() : "";
            if (!string.IsNullOrWhiteSpace(id)) return id;
            var position = item.transform.position;
            return BreakdownIdentity.At(item.gameObject.name, position.x, position.y, position.z);
        }

        [HarmonyLib.HarmonyPatch(typeof(Panel_BreakDown), "Enable")]
        private static class Panel_BreakDown_Enable
        {
            private static void Postfix(Panel_BreakDown __instance, bool enable)
            {
                if (!ModMain.IsMultiplayer()) { return; }

                if (!enable)
                {
                    if (__instance.m_BreakDown && !__instance.m_BreakDown.gameObject.activeSelf)
                    {
                        ClientSend.SendBreakDown(GetId(__instance.m_BreakDown));
                        __instance.m_BreakDown = null;
                    }
                    ClientSend.SendFinishInteract();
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
            if (string.IsNullOrWhiteSpace(GUID)) return;
            if (GUID.StartsWith(BreakdownIdentity.Prefix, StringComparison.Ordinal))
            {
                // Use the game's scene registry, including when replaying a save
                // before the joining player has interacted with the furniture.
                foreach (var item in BreakDown.m_BreakDownObjects)
                {
                    if (!item || !item.gameObject.activeSelf || GetId(item) != GUID) continue;
                    item.DoBreakDown(false);
                    break;
                }
                return;
            }
            var obj = PdidTable.GetGameObject(GUID);
            var target = obj ? obj.GetComponent<BreakDown>() : null;
            if (target != null && target.gameObject.activeSelf) target.DoBreakDown(false);
        }

        public static void DoBreak(BreakDown BreakDown)
        {
            if (BreakDown != null)
            {
                HarvestableManagern_PerformInteraction.s_ByPass = true;
                try
                {
                    BreakDown.PerformInteraction();
                }
                finally
                {
                    HarvestableManagern_PerformInteraction.s_ByPass = false;
                    // Native interaction may show a warning without ever opening
                    // the panel. In that case there will be no close callback.
                    var panel = InterfaceManager.GetPanel<Panel_BreakDown>();
                    if (!panel || !panel.IsEnabled() || panel.m_BreakDown != BreakDown)
                        ClientSend.SendFinishInteract();
                }
            }
        }
    }
}
