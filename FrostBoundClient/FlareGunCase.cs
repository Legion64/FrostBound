using FrostBound;
using Il2Cpp;

namespace FrostBoundClient;

internal static class FlareGunCase
{
    internal static GearItem? PendingCase;

    [HarmonyLib.HarmonyPatch(typeof(PlayerManager), "UseInventoryItem", new[] { typeof(GearItem), typeof(bool) })]
    private static class OpenCase
    {
        private static void Postfix(GearItem gi)
        {
            if (!gi || gi.name != "GEAR_FlareGunCase_hangar" || !ModMain.IsMultiplayer()) return;
            var bar = InterfaceManager.GetPanel<Panel_GenericProgressBar>();
            if (!bar) return;
            PendingCase = gi;
            bar.Launch(Localization.Get("GAMEPLAY_OpeningProgress"), 0.7f, 0f, 0f,
                "Play_CargoCrateOpen", null, true, true, null);
        }
    }

    internal static void FinishOpening()
    {
        if (PendingCase is null || !PendingCase) return;
        GameManager.GetPlayerManagerComponent().ConsumeUnitFromInventory(PendingCase.gameObject);
        InterfaceManager.GetPanel<Panel_Inventory>().Enable(false);
        GearsSync.HandleGearPickUp(new GearsSync.GearPickedElement("GEAR_FlareGun", "", true, false));
        GearsSync.HandleGearPickUp(new GearsSync.GearPickedElement("GEAR_FlareGunAmmoSingle", "", true, false));
    }
}
