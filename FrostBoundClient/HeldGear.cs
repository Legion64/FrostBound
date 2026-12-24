using GearHandPose = FrostBound.Comps.NetworkPlayer.GearHandPose;

namespace FrostBound;

public partial class Comps
{
    public partial class NetworkPlayer
    {
        public enum GearHandPose
        {
            None = 0, Pistol = 1, Rifle = 2, Lantern = 3, GenericHold = 4, Matches = 5, Bow = 6
        }
    }
}

internal readonly record struct HeldGear(string Name, int Variant)
{
    internal static readonly HeldGear Empty = new("", 0);
    internal bool IsFlare => Name is "GEAR_FlareA" or "GEAR_BlueFlare";
    internal bool Lit => IsFlare && Variant == 1;

    internal static bool Update(ref HeldGear previous, string name, bool burning)
    {
        var next = new HeldGear(name, burning ? 1 : 0);
        if (next == previous) return false;
        previous = next;
        return true;
    }

    internal static GearHandPose Pose(string name, GearHandPose configured) => name switch
    {
        "" => GearHandPose.None,
        "GEAR_Bow" => GearHandPose.Bow,
        "GEAR_WoodMatches" or "GEAR_PackMatches" => GearHandPose.Matches,
        _ => configured == GearHandPose.None ? GearHandPose.GenericHold : configured
    };
}
