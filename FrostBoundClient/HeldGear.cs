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

internal enum HandLight { None, Match, Flare, Torch, Lantern, Flashlight }

internal readonly record struct HeldGear(string Name, int Variant)
{
    internal static readonly HeldGear Empty = new("", 0);
    internal BowPose Bow => Name == "GEAR_Bow" && Variant is (>= 1 and <= 3) or (>= 9 and <= 11)
        ? (BowPose)(Variant & 7) : BowPose.Empty;
    internal bool Hardened => Bow != BowPose.Empty && (Variant & 8) != 0;
    internal HandLight Light => Name switch
    {
        "GEAR_WoodMatches" or "GEAR_PackMatches" => HandLight.Match,
        "GEAR_FlareA" or "GEAR_BlueFlare" => HandLight.Flare,
        "GEAR_Torch" => HandLight.Torch,
        "GEAR_KeroseneLampB" or "GEAR_KeroseneLamp_Spelunkers" => HandLight.Lantern,
        "GEAR_Flashlight" or "GEAR_Flashlight_LongLasting" => HandLight.Flashlight,
        _ => HandLight.None
    };
    internal bool HighBeam => Light == HandLight.Flashlight && Variant == 2;
    internal bool Lit => (Light != HandLight.None && Variant == 1) || HighBeam;
    internal string BaseModel => Light switch
    {
        HandLight.Lantern => "GEAR_KeroseneLampB",
        HandLight.Flashlight => "GEAR_Flashlight",
        _ => Name
    };

    internal static string CleanName(string name) =>
        name.EndsWith("(Clone)", StringComparison.Ordinal) ? name[..^7].TrimEnd() : name;

    internal static bool Update(ref HeldGear previous, string name, bool burning, bool highBeam = false,
        BowPose bow = BowPose.Empty, bool hardened = false)
    {
        name = CleanName(name);
        int variant = name == "GEAR_Bow" ? (int)bow | (hardened && bow != BowPose.Empty ? 8 : 0)
            : burning ? (highBeam ? 2 : 1) : 0;
        var next = new HeldGear(name, variant);
        if (next == previous) return false;
        previous = next;
        return true;
    }

    internal static GearHandPose Pose(string name, GearHandPose configured) => name switch
    {
        "" => GearHandPose.None,
        "GEAR_Bow" => GearHandPose.Bow,
        "GEAR_KeroseneLampB" or "GEAR_KeroseneLamp_Spelunkers" => GearHandPose.Lantern,
        "GEAR_WoodMatches" or "GEAR_PackMatches" => GearHandPose.Matches,
        _ => configured == GearHandPose.None ? GearHandPose.GenericHold : configured
    };

    // Matches use both arms in MatchRig. Leave two-handed weapons and the
    // lantern to their authored clips.
    internal (float Upper, float Lower)? Arm(GearHandPose pose, float pitch) => Light switch
    {
        HandLight.Flare or HandLight.Torch => (42 - pitch * .3f, 120 - pitch * .45f),
        HandLight.Flashlight => (25 - pitch * .4f, 93 - pitch * .7f),
        _ when pose is GearHandPose.GenericHold or GearHandPose.Pistol => (15, 83),
        _ => null
    };

    // Camera angles wrap through 360. Only part of the look belongs to the spine.
    internal float SpineAngle(float pitch) => Light == HandLight.None ? pitch :
        Math.Clamp(MathF.IEEERemainder(pitch, 360f) * .4f, -22f, 26f);
}
