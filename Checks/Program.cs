using System.Diagnostics;
using System.Xml.Linq;
using FrostBoundServer;
using static RegressionTests;
using static NetworkCheck;
using static Assertions;

var tests = new (string Name, Action Run)[]
{
    ("Client.WorkTiming", WorkTimingRules),
    ("Client.ClothingPackets", ClothingPackets),
    ("Client.ExitSaving", ExitSaving),
    ("Client.Running", Running),
    ("Client.MatchMotion", GameplayTests.MatchAnimation),
    ("Scenes.CabinIdentity", CabinIdentity),
    ("World.Wildlife", Wildlife),
    ("World.Persistence", Persistence),
    ("World.CharacterIdentity", CharacterIdentity),
    ("Inventory.Reservations", Reservations),
    ("Inventory.ConcurrentPickup", ConcurrentPickup),
    ("Inventory.DisconnectAndRejoin", DisconnectAndRejoin),
    ("Network.RosterAndTeleport", RosterAndTeleport),
    ("Network.SandboxPve", GameplayTests.SandboxPve),
    ("Network.CabinTeleport", GameplayTests.CabinTeleport),
    ("Network.RegionTeleport", GameplayTests.RegionTeleport),
    ("Network.FlareLight", GameplayTests.FlareLight),
    ("Network.MatchLight", GameplayTests.MatchLight),
    ("Network.TorchAndLantern", GameplayTests.TorchAndLantern),
    ("Network.Flashlight", GameplayTests.Flashlight),
    ("Network.StoveDoor", GameplayTests.StoveDoor),
    ("Network.HeldPoses", GameplayTests.HeldPoses),
    ("Network.Bow", GameplayTests.Bow),
    ("Time.BreakdownDisplay", GameplayTests.BreakdownDisplay),
    ("Client.TabPointer", GameplayTests.TabPointer),
    ("Network.ReliableDelivery", ReliableDelivery),
    ("Time.SharedSleep", SharedSleep),
    ("Steam.Invites", () => RoomCheck.Invites(Check)),
    ("Steam.InviteResolution", () => RoomCheck.InviteResolution(Check)),
    ("Steam.Room", () => RoomCheck.Run(Check))
};

static bool Matches(string name, string filter) =>
    name.Equals(filter, StringComparison.OrdinalIgnoreCase) ||
    name.StartsWith(filter + ".", StringComparison.OrdinalIgnoreCase);

if (args.Any(a => !tests.Any(t => Matches(t.Name, a))))
{
    Console.Error.WriteLine("Expected a suite or scenario: " + string.Join(", ", tests.Select(t => t.Name)));
    return 2;
}
var selected = tests.Where(t => args.Length == 0 || args.Any(a => Matches(t.Name, a))).ToArray();

var report = new XElement("testsuite", new XAttribute("name", "FrostBound"), new XAttribute("tests", selected.Length));
var summary = new List<string> { "### FrostBound integration tests", "", "| Scenario | Result | Seconds |", "|---|---|---:|" };
var failures = 0;
// FilesManager uses process-wide paths. Always run scenarios serially.
foreach (var (name, run) in selected)
{
    var timer = Stopwatch.StartNew();
    var test = new XElement("testcase", new XAttribute("classname", name.Split('.')[0]), new XAttribute("name", name));
    Console.WriteLine($"Starting {name}");
    try
    {
        using var files = new TestFiles();
        run();
    }
    catch (Exception ex)
    {
        failures++;
        Console.Error.WriteLine($"FAIL {name}: {ex}");
        if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true")
            Console.WriteLine($"::error title={name}::{ex.Message.Replace("%", "%25").Replace("\r", "%0D").Replace("\n", "%0A")}");
        test.Add(new XElement("failure", new XAttribute("message", ex.Message), ex.ToString()));
    }
    var result = test.Element("failure") == null ? "PASS" : "FAIL";
    test.SetAttributeValue("time", timer.Elapsed.TotalSeconds);
    report.Add(test);
    summary.Add($"| {name} | {result} | {timer.Elapsed.TotalSeconds:F2} |");
    Console.WriteLine(summary.Last());
}
report.SetAttributeValue("failures", failures);
Directory.CreateDirectory("Output");
report.Save("Output/integration-results.xml");
summary.Add($"\n**{selected.Length - failures}/{selected.Length} scenarios passed**");
Console.WriteLine(summary.Last());
if (Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") is string path)
    File.AppendAllLines(path, summary);
return failures == 0 ? 0 : 1;

static class Assertions
{
    public static void Check(bool valid, string name)
    {
        if (!valid) throw new InvalidOperationException(name);
        Console.WriteLine("PASS " + name);
    }
}

sealed class TestFiles : IDisposable
{
    readonly string root = Path.GetFullPath("checks-data/" + Guid.NewGuid().ToString("N"));
    readonly string saves = FilesManager.s_SaveDirectory;
    readonly string data = FilesManager.s_DataDirectory;

    public TestFiles()
    {
        FilesManager.s_DataDirectory = Path.GetFullPath("runtime/Mods/SkyModData");
        FilesManager.SetSavesFolder(root);
    }

    public void Dispose()
    {
        FilesManager.s_SaveDirectory = saves;
        FilesManager.s_DataDirectory = data;
        Directory.Delete(root, recursive: true);
    }
}
