using System.Text.Json;

namespace FrostBound.VisualChecks;

internal sealed class ClientResult
{
    public int Pid { get; init; }
    public int? ExitCode { get; set; }
    public int MuteSamples { get; set; }
    public float Peak { get; set; }
    public long SaveBytes { get; set; }
}

internal sealed class Report
{
    public bool Passed => Errors.Count == 0;
    public bool BothAlive { get; set; }
    public bool FocusTaken { get; set; }
    public int SavesChecked { get; set; }
    public bool SavesUnchanged { get; set; }
    public bool ConsoleUnchanged { get; set; }
    public double ElapsedSeconds { get; set; }
    public Dictionary<string, ClientResult> Clients { get; } = [];
    public Dictionary<string, Frames.Counts> Pixels { get; } = [];
    public List<string> Errors { get; } = [];

    public void ValidateRun(string output)
    {
        if (!BothAlive) Errors.Add("Two players never reached LakeRegion alive");
        if (FocusTaken) Errors.Add("A test game took foreground focus");
        if (!SavesUnchanged) Errors.Add("Could not confirm unchanged Survival and server saves");
        if (!ConsoleUnchanged) Errors.Add("Could not confirm unchanged game console files");
        foreach (string role in new[] { "A", "B" })
        {
            if (!Clients.TryGetValue(role, out var client))
            {
                Errors.Add(role + " never started");
                continue;
            }
            if (client.ExitCode != 0) Errors.Add($"{role} did not exit cleanly ({client.ExitCode})");
            if (client.SaveBytes <= 0) Errors.Add(role + " did not write sandbox1");
            if (client.Peak > 0) Errors.Add(role + " produced audio");
            string dir = Path.Combine(output, role);
            void CheckLog(string file, string[] expected, string[] forbidden)
            {
                string path = Path.Combine(dir, file);
                if (!File.Exists(path)) { Errors.Add($"{role}: missing {file}"); return; }
                string text = File.ReadAllText(path);
                foreach (var entry in expected)
                    if (!text.Contains(entry, StringComparison.Ordinal)) Errors.Add($"{role}/{file}: missing {entry}");
                foreach (var entry in forbidden)
                    if (text.Contains(entry, StringComparison.Ordinal)) Errors.Add($"{role}/{file}: found {entry}");
            }
            CheckLog("probe.log", ["batch=True", "Wwise silent=True", "ALIVE LakeRegion", "RETURNED MainMenu listener=True",
                "BEFORE Steam shutdown listener=False", "SHUTDOWN listener=False", ..Pose.Steps.Select(s => "SHOT " + s.Label + " ")],
                ["ERROR", "silent=False", "BEFORE Steam shutdown listener=True"]);
            CheckLog("loader.log", ["[Exit] Requesting save", "[Exit] Save completed, disconnecting", "[Exit] Returning to menu"],
                ["[ERROR]", "NullReferenceException", "[Exit] TimedOut", "[Exit] Failed"]);
            CheckLog("player.log", ["Completed async saving for sandbox1"], ["NullReferenceException", "Fatal error", "Crash!!!"]);
        }
    }

    public int Finish(string output, bool write)
    {
        foreach (var role in new[] { "A", "B" })
        {
            try { Frames.Verify(Path.Combine(output, role), role, this); }
            catch (Exception ex) { Errors.Add($"{role} image check failed: {ex.Message}"); }
        }
        if (write)
        {
            File.WriteAllText(Path.Combine(output, "result.json"), JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            Gallery.Write(output, this);
        }
        foreach (var message in Errors) Console.Error.WriteLine(message);
        Console.WriteLine($"{(Passed ? "PASS" : "FAIL")} — {(write ? "two-client run" : "image checks")} in {output}");
        return Passed ? 0 : 1;
    }
}
