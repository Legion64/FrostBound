using FrostBound;
using HarmonyLib;
using Il2Cpp;
using Il2CppTLD.PDID;
using UnityEngine;

namespace FrostBoundClient;

// Stove doors are transient player visuals. They must never become saved openables
// or put a spectator into the stove's local interaction state.
internal static class StoveDoors
{
    static WoodStove? local;
    static string localGuid = "";
    static readonly List<Door> doors = new();

    [HarmonyPatch(typeof(WoodStove), nameof(WoodStove.Open))]
    static class Open
    {
        static void Postfix(WoodStove __instance)
        {
            if (!ModMain.IsMultiplayer() || !__instance.m_Open) return;
            local = __instance;
            var id = __instance.Fire ? __instance.Fire.GetComponent<ObjectGuid>() : null;
            localGuid = id != null ? id.GetPDID() : "";
            if (string.IsNullOrEmpty(localGuid))
            {
                id = __instance.GetComponent<ObjectGuid>();
                localGuid = id != null ? id.GetPDID() : "";
            }
        }
    }

    internal static string LocalGuid => local != null && local.m_Open && !local.m_ClosePending ? localGuid : "";

    sealed class Door
    {
        internal readonly WoodStove Stove;
        internal readonly HashSet<int> Users = new();
        internal bool Showing;
        Transform? hinge;
        Quaternion closed;
        internal Door(WoodStove stove) => Stove = stove;

        internal void YieldToLocalPlayer()
        {
            Showing = false;
            hinge = null;
        }

        internal void RestoreClosed()
        {
            // The native close tween uses a relative rotation. After a limited
            // opening it overshoots by the difference from the full open angle.
            if (hinge != null) hinge.localRotation = closed;
            hinge = null;
        }

        internal void Animate(bool opening)
        {
            var anim = Stove.m_ObjectAnim;
            string name = opening ? "Open" : "Close";
            // Match the authored tween's casing and prefix for this stove model.
            if (anim.m_Events != null)
                foreach (var tween in anim.m_Events)
                    if (tween && tween.tweenName?.Contains(name, StringComparison.OrdinalIgnoreCase) == true)
                    {
                        name = tween.tweenName;
                        break;
                    }
            if (opening && anim.m_Target)
            {
                hinge = anim.m_Target.transform;
                closed = hinge.localRotation;
            }
            anim.TryPlay(name);
            Showing = opening;
        }

        internal void LimitOpening()
        {
            // Keep the native hinge axis and opening direction. Only the remote
            // preview is ajar, the local fire panel owns its full animation.
            const float maxAngle = 18f;
            if (hinge != null && Quaternion.Angle(closed, hinge.localRotation) > maxAngle)
                hinge.localRotation = Quaternion.RotateTowards(closed, hinge.localRotation, maxAngle);
        }
    }

    internal static void SetRemote(int player, string guid)
    {
        foreach (var door in doors) door.Users.Remove(player);
        if (string.IsNullOrEmpty(guid)) return;
        var obj = PdidTable.GetGameObject(guid);
        if (!obj) return;
        var stove = obj.GetComponentInParent<WoodStove>();
        if (!stove || !stove.m_ObjectAnim) return;
        var current = doors.Find(d => d.Stove == stove);
        if (current == null) doors.Add(current = new Door(stove));
        current.Users.Add(player);
    }

    internal static void LateUpdate()
    {
        for (int i = doors.Count - 1; i >= 0; --i)
        {
            var door = doors[i];
            var stove = door.Stove;
            if (!stove || !stove.m_ObjectAnim)
            {
                doors.RemoveAt(i);
                continue;
            }
            bool inUse = door.Users.Count != 0;
            // Local interaction owns the animation until its closing tween finishes.
            if (stove.m_Open || stove.m_ClosePending)
            {
                door.YieldToLocalPlayer();
                if (!inUse) doors.RemoveAt(i);
                continue;
            }
            var anim = stove.m_ObjectAnim;
            if (!anim.IsAnimating())
            {
                if (!door.Showing) door.RestoreClosed();
                if (door.Showing != inUse) door.Animate(inUse);
                else if (!inUse)
                {
                    doors.RemoveAt(i);
                    continue;
                }
            }
            door.LimitOpening();
        }
    }

    internal static void Reset()
    {
        local = null;
        localGuid = "";
        foreach (var door in doors)
            if (door.Showing && door.Stove && !door.Stove.m_Open && door.Stove.m_ObjectAnim)
                door.Animate(false);
        doors.Clear();
    }
}
