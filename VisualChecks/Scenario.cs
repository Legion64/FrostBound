namespace FrostBound.VisualChecks;

internal readonly record struct Pose(string Label, string Gear, int Variant, string Grip, bool PlayerView = false)
{
    internal static readonly Pose[] Steps =
    {
        new("flare-off", "GEAR_FlareA", 0, "GenericHold"),
        new("flare-on", "GEAR_FlareA", 1, "GenericHold", true),
        new("torch-off", "GEAR_Torch", 0, "GenericHold"),
        new("torch-on", "GEAR_Torch", 1, "GenericHold", true),
        new("torch-out", "GEAR_Torch", 0, "GenericHold", true),
        new("match-off", "GEAR_WoodMatches", 0, "Matches"),
        new("match-on", "GEAR_WoodMatches", 1, "Matches", true),
        new("lantern-off", "GEAR_KeroseneLampB", 0, "Lantern"),
        new("lantern-on", "GEAR_KeroseneLampB", 1, "Lantern"),
        new("flashlight-off", "GEAR_Flashlight", 0, "GenericHold"),
        new("flashlight-on", "GEAR_Flashlight", 1, "GenericHold"),
        new("flashlight-high", "GEAR_Flashlight", 2, "GenericHold"),
        new("empty", "", 0, "None", true)
    };

    // Extra live commands don't extend the automatic light sequence.
    static readonly Pose[] Preview =
    {
        new("rifle", "GEAR_Rifle", 0, "Rifle"),
        new("revolver", "GEAR_Revolver", 0, "Pistol"),
        new("bow", "GEAR_Bow", 0, "Bow"),
        new("bow-shot", "GEAR_Bow", 0, "Bow"),
        new("bow-loop", "GEAR_Bow", 0, "Bow"),
        new("flaregun", "GEAR_FlareGun", 0, "Pistol"),
        new("stone", "GEAR_Stone", 0, "GenericHold"),
        new("noisemaker", "GEAR_NoiseMaker", 0, "GenericHold"),
        new("spray", "GEAR_SprayPaintCan", 0, "GenericHold"),
        new("spray-glyph", "GEAR_SprayPaintCanGlyphA", 0, "GenericHold"),
        new("stim", "GEAR_EmergencyStim", 0, "GenericHold"),
        new("hatchet", "GEAR_Hatchet", 0, "GenericHold"),
        new("hatchet-improvised", "GEAR_HatchetImprovised", 0, "GenericHold"),
        new("knife", "GEAR_Knife", 0, "GenericHold"),
        new("knife-improvised", "GEAR_KnifeImprovised", 0, "GenericHold"),
        new("jeremiah-knife", "GEAR_JeremiahKnife", 0, "GenericHold"),
        new("scrap-knife", "GEAR_KnifeScrapMetal", 0, "GenericHold"),
        new("hammer", "GEAR_Hammer", 0, "GenericHold"),
        new("prybar", "GEAR_Prybar", 0, "GenericHold"),
        new("rabbit", "GEAR_RabbitCarcass", 0, "Pistol"),
        new("pack-matches", "GEAR_PackMatches", 1, "Matches"),
        new("blue-flare", "GEAR_BlueFlare", 1, "GenericHold"),
        new("long-flashlight", "GEAR_Flashlight_LongLasting", 1, "GenericHold"),
        new("spelunker", "GEAR_KeroseneLamp_Spelunkers", 1, "Lantern"),
    };

    // A remote observer has to see the unlit state before a strike. Keep
    // cycling until the operator changes the command, even while alt-tabbed.
    internal static Pose Live(string command, long milliseconds)
    {
        string label = command switch
        {
            "match" => milliseconds % 6500 < 1500 ? "match-off" : "match-on",
            "hold" => milliseconds < 1000 ? "match-off" : "match-on",
            _ => command
        };
        var pose = Array.Find(Steps, p => p.Label == label);
        return pose == default ? Array.Find(Preview, p => p.Label == label) : pose;
    }

    internal static void CheckLive()
    {
        foreach (var (command, elapsed, expected) in new (string, long, string)[]
        {
            ("match", 0, "match-off"), ("match", 1499, "match-off"), ("match", 1500, "match-on"),
            ("match", 6499, "match-on"), ("match", 6500, "match-off"), ("match", 8000, "match-on"),
            ("hold", 0, "match-off"), ("hold", 6500, "match-on"), ("empty", 0, "empty"),
            ("torch-on", 0, "torch-on")
        })
            if (Live(command, elapsed).Label != expected) throw new InvalidOperationException($"Invalid live pose {command} at {elapsed}");
        foreach (var pose in Preview)
            if (Live(pose.Label, 0) != pose) throw new InvalidOperationException($"Invalid preview command {pose.Label}");
        if (Live("invalid", 0) != default) throw new InvalidOperationException("Unknown command accepted");
    }
}
