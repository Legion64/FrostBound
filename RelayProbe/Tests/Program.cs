using System.Runtime.InteropServices;
using UnityEngine;
using RelayProbe;
using static RelayProbe.Steam;

var probe = new Probe();
void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    Console.WriteLine("OK " + name);
}
void Press(KeyCode key)
{
    Input.key = key;
    probe.OnUpdate();
}
Press(KeyCode.F8);
Press(KeyCode.F6);
Check(Opened == 0 && MelonLoader.Log.Last == null, "F8 leaves panel closed");
Press(KeyCode.Home);
Press(KeyCode.F6);
Check(ListenerClosed && Locked && Sends == 0 && MelonLoader.Log.Last.StartsWith("Local listener OK"), "local listener check");
ListenerClosed = false;
Opened = 0;
Press(KeyCode.F7);
Press(KeyCode.F10);
Check(Opened == 0, "self rejected");
GUIUtility.systemCopyBuffer = Partner.ToString();
Press(KeyCode.F9);
Check(Opened == 1 && Locked, "host ICE disabled");
Incoming(Partner+1);
Press(0);
Check(Closed == 1 && Accepted == 0, "unknown guest rejected");
Incoming(Partner);
Press(0);
Check(Accepted == 1, "expected guest accepted");
Press(KeyCode.Home);
Check(ListenerClosed && Closed == 2, "stop cleans up");
Press(KeyCode.Home);
foreach (var route in new[] { (0, 1u, Partner), (16, 0u, Partner), (17, 1u, Partner), (18, 1u, Partner), (16, 1u, Partner+1) })
{
    (Flags, Pop, Remote) = route;
    int before = Closed;
    Press(KeyCode.F10);
    Check(Locked && Closed == before+1 && Sends == 0, "blocked before sending " + route);
}
Remote = Partner;
Corrupt = true;
Press(KeyCode.F10);
Check(!MelonLoader.Log.Last.StartsWith("PASS") && Released == 1, "stale reply discarded");
Press(KeyCode.Home);
Press(KeyCode.Home);
Corrupt = false;
Press(KeyCode.F10);
Check(MelonLoader.Log.Last.StartsWith("PASS") && Released == 2, "relayed echo accepted and released");

#pragma warning disable CS9113 // Stub constructor parameters mirror the loader and GUI.
namespace MelonLoader
{
    public class MelonInfoAttribute(Type t,string n,string v,string a) : Attribute {}
    public class MelonGameAttribute(string a,string b) : Attribute {}
    public class Log { public static string Last; public void Msg(string s) => Last = s; }
    public class MelonMod
    {
        public Log LoggerInstance = new();
        public virtual void OnUpdate() {}
        public virtual void OnGUI() {}
        public virtual void OnDeinitializeMelon() {}
    }
}
namespace UnityEngine
{
    public enum KeyCode { None,F6,F7,F8,Home,F9,F10 }
    public static class Input { public static KeyCode key; public static bool GetKeyDown(KeyCode k) => k == key; }
    public static class GUIUtility { public static string systemCopyBuffer = ""; }
    public struct Rect(int x,int y,int w,int h) {}
    public static class GUI { public static void Box(Rect r,string s) {} }
}
namespace RelayProbe
{
    internal static unsafe class Steam
    {
        internal struct Info { public fixed byte Identity[136]; public uint Listener, RelayPop; public int State, Reason, Flags; }
        internal struct Option { public int Key, Type; public long Value; }
        internal const ulong Partner = 76561198000000001;
        internal static int Opened, Closed, Accepted, Sends, Released, Flags;
        internal static bool Locked, ListenerClosed, Corrupt;
        internal static ulong Remote;
        internal static uint Pop;
        static nint callback, response;
        internal static nint GetModuleHandle(string name) => 1;
        internal static nint SteamUser_v021() => 1;
        internal static nint SteamUtils_v010() => 1;
        internal static nint SteamNetworkingSockets() => 1;
        internal static nint SteamNetworkingUtils() => 1;
        internal static uint GetAppID(nint p) => 305620;
        internal static byte BLoggedOn(nint p) => 1;
        internal static ulong GetSteamID(nint p) => Partner - 1;
        internal static void InitRelayNetworkAccess(nint p) {}
        internal static int GetRelayNetworkStatus(nint p,nint status) => 100;
        internal static void SteamNetworkingIdentity_SetSteamID64(byte* id, ulong value) {}
        internal static ulong SteamNetworkingIdentity_GetSteamID64(byte* id) => Remote;
        internal static uint CreateListenSocketP2P(nint p,int port,int count,Option* options)
        {
            Opened++;
            Locked = count == 2 && options[0].Key == 104 && options[0].Type == 1 && options[0].Value == 0;
            callback = (nint)options[1].Value;
            return 42;
        }
        internal static uint ConnectP2P(nint p,byte* id,int port,int count,Option* opts)
            => CreateListenSocketP2P(p,port,count,opts) + 1;
        internal static void Incoming(ulong who)
        {
            Remote = who;
            uint handle = 44;
            ((delegate* unmanaged[Cdecl]<uint*, void>)callback)(&handle);
        }
        internal static int AcceptConnection(nint p,uint h) => ++Accepted;
        internal static void CloseConnection(nint p,uint h,int r,nint d,byte l) => Closed++;
        internal static void CloseListenSocket(nint p,uint h) => ListenerClosed = true;
        internal static byte GetConnectionInfo(nint p,uint h,Info* i)
        {
            i->Listener = h == 44 ? 42u : 0u;
            i->State = h == 44 ? 1 : 3;
            i->Flags = Flags;
            i->RelayPop = Pop;
            i->Reason = 0;
            return 1;
        }
        internal static int SendMessageToConnection(nint p,uint h,byte* data,uint size,int flags,nint num)
        {
            Sends++;
            response = Marshal.AllocHGlobal(32);
            Marshal.WriteIntPtr(response,response+16);
            Marshal.WriteInt32(response,8,13);
            new Span<byte>(data,13).CopyTo(new Span<byte>((void*)(response+16),13));
            Marshal.WriteByte(response,20,2);
            if (Corrupt) Marshal.WriteInt64(response,21,-1);
            return 1;
        }
        internal static int ReceiveMessagesOnConnection(nint p,uint h,nint* msg,int max)
        {
            *msg = response;
            response = 0;
            return *msg == 0 ? 0 : 1;
        }
        internal static void SteamNetworkingMessage_t_Release(nint msg) { Released++; Marshal.FreeHGlobal(msg); }
    }
}
