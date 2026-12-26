using Il2Cpp;
using UnityEngine;
using static FrostBound.VisualChecks.Profile;

namespace FrostBound.VisualChecks;

// Only run on a disposable actor. Use the game's equip, draw and release
// methods so the other game sees exactly the normal multiplayer messages.
internal sealed class BowDemo
{
    GearItem gear;
    Quaternion previous;
    string state;
    long press, release, next, ready;
    int remaining;
    bool stopping;
    internal bool Active => gear;

    internal void Start(long now, int shots)
    {
        var player = GameManager.GetPlayerManagerComponent();
        var inventory = GameManager.GetInventoryComponent();
        GearItem Give(string name)
        {
            var item = GearItem.InstantiateGearItem(name);
            if (!item) throw new InvalidOperationException("Missing preview gear " + name);
            item.CompleteSpawnFromCONSOLE();
            item.SetNormalizedHP(1, false);
            inventory.AddGear(item, true);
            return item;
        }
        if (!gear)
        {
            var root = GameManager.GetPlayerTransform();
            previous = root.rotation;
            player.TeleportPlayer(root.position, Quaternion.LookRotation(Vector3.forward));
            gear = inventory.GearInInventory("GEAR_Bow", 1);
            if (!gear) gear = Give("GEAR_Bow");
        }
        for (int i = 0; i < shots; i++) Give("GEAR_Arrow");
        if (player.m_ItemInHands != gear) player.EquipItem(gear, false);
        stopping = false;
        remaining = shots;
        press = release = ready = 0;
        next = now + 1800;
        Log("BOW equip shots=" + shots);
    }

    internal void Tick(long now, Vector3 observer)
    {
        var bow = gear.m_BowItem;
        string current = $"{bow.m_BowState} arrow={bow.m_GearArrow?.name} nocked={bow.IsArrowNocked()}";
        if (state != current) Log("BOW " + current);
        state = current;
        if (remaining == 0 || now < next) return;
        if (bow.m_BowState == BowState.Ready && bow.m_GearArrow && press == 0)
        {
            if (ready == 0) ready = now + 650;
            if (now < ready) return;
            press = now;
            bow.PressFire();
            Log("BOW press");
        }
        else if (bow.m_BowState == BowState.Aim)
        {
            if (release == 0) release = now + 1700;
            if (now < release) return;
            var root = GameManager.GetPlayerTransform();
            var offset = observer - root.position;
            if (Vector3.Dot(offset, root.forward) > 0 && Vector3.Cross(offset, root.forward).magnitude < 1.2f)
            {
                bow.CancelItemInHandsAction();
                Log("BOW cancelled with observer in path");
            }
            else
            {
                bow.ReleaseFire();
                remaining--;
                Log("BOW release left=" + remaining);
            }
            press = release = ready = 0;
            next = now + 2900;
        }
        else if (press != 0 && now - press > 5000)
        {
            Log("BOW draw did not settle");
            remaining = 0;
        }
    }

    internal bool Stop()
    {
        var player = GameManager.GetPlayerManagerComponent();
        if (!stopping)
        {
            stopping = true;
            gear.m_BowItem.CancelItemInHandsAction();
            player.UnequipItemInHands();
        }
        if (player.m_ItemInHands == gear) return false;
        player.TeleportPlayer(GameManager.GetPlayerTransform().position, previous);
        gear = null;
        return true;
    }
}
